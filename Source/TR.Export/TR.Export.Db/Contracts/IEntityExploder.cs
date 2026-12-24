using Autodesk.AutoCAD.DatabaseServices;

namespace TR.Export.Db.Contracts;

/// <summary>
/// Breaks a compound entity (e.g. a block reference) into simpler entities in world coordinates.
/// The geometry factory converts the pieces with the registered converters (exploding nested pieces again)
/// and merges them into one geometry.
/// </summary>
public interface IEntityExploder
{
    /// <summary>The entity type this exploder handles, including derived types.</summary>
    Type EntityType { get; }

    /// <summary>
    /// Explodes one level. The pieces are only valid until the result is disposed, which removes them again;
    /// the drawing is left unchanged.
    /// </summary>
    ExplodedEntities Explode(Entity entity);
}

/// <summary>Temporary pieces of an exploded entity. Dispose to remove them (the transaction holding them is aborted).</summary>
public sealed class ExplodedEntities(Transaction transaction, IReadOnlyList<Entity> entities) : IDisposable
{
    /// <summary>The visible pieces, in world coordinates.</summary>
    public IReadOnlyList<Entity> Entities => entities;

    public void Dispose()
    {
        transaction.Abort();
        transaction.Dispose();
    }
}
