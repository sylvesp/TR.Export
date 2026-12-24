using Autodesk.AutoCAD.DatabaseServices;
using TR.Export.Db.Contracts;

namespace TR.Export.Db.Services.GeometryConverters;

/// <summary>
/// Explodes a block reference one level into world-coordinate entities, using the "explode in a transaction, then
/// abort" technique:
/// <list type="number">
/// <item><see cref="Entity.Explode"/> returns transformed copies that are not in the database.</item>
/// <item>The copies are appended to the reference's owner space in a nested transaction, so every converter can
/// treat them like drawing entities (2D/3D polylines read their vertices by ObjectId, which only resident entities
/// have).</item>
/// <item>Disposing the result aborts that transaction: the copies are removed and the drawing is unchanged.</item>
/// </list>
/// Nested block references come back as block references and are exploded again by the geometry factory.
/// Needs an open transaction with the document locked (both hold inside an AutoCAD command).
/// </summary>
internal sealed class BlockReferenceExploder : IEntityExploder
{
    public Type EntityType => typeof(BlockReference);

    public ExplodedEntities Explode(Entity entity)
    {
        var transaction = entity.Database.TransactionManager.StartTransaction();
        try
        {
            return new ExplodedEntities(transaction, ExplodeIntoOwnerSpace(entity, transaction));
        }
        catch
        {
            transaction.Dispose(); // aborts
            throw;
        }
    }

    /// <summary>
    /// Appends every piece (so the transaction owns them all and removes them on abort) and returns the visible ones.
    /// The DBObjectCollection itself is not disposed: it only lists the pieces, which now belong to the transaction.
    /// </summary>
    private static List<Entity> ExplodeIntoOwnerSpace(Entity entity, Transaction transaction)
    {
        var pieces = new DBObjectCollection();
        entity.Explode(pieces);

        var ownerSpace = (BlockTableRecord)transaction.GetObject(entity.OwnerId, OpenMode.ForWrite);
        var visiblePieces = new List<Entity>();
        foreach (Entity piece in pieces)
        {
            ownerSpace.AppendEntity(piece);
            transaction.AddNewlyCreatedDBObject(piece, true);
            if (IsExported(piece))
            {
                visiblePieces.Add(piece);
            }
        }

        return visiblePieces;
    }

    /// <summary>
    /// Visible pieces, except ellipses: they are <b>not supported</b>. Exploding a block scaled differently in X and Y
    /// turns its circles and arcs into ellipses; those are skipped on purpose and are missing from the feature.
    /// </summary>
    private static bool IsExported(Entity piece) => piece.Visible && piece is not Ellipse;
}
