using Autodesk.AutoCAD.DatabaseServices;
using TR.Export.ArcGis.Models;
using TR.Export.Db.Contracts;

namespace TR.Export.Db.Services;

/// <summary>
/// Picks the registered converter whose entity type matches the entity, then projects the converted geometry
/// (drawing coordinates) to the target layer's spatial reference.
/// Compound entities (block references) are exploded, nested ones included; their pieces are converted and merged
/// into one polyline with a path per piece. Pieces of a type nothing is registered for (text, hatches, …) are skipped.
/// </summary>
internal sealed class GeometryFactory : IGeometryFactory
{
    private readonly IGeometryConverter[] _converters;
    private readonly IEntityExploder[] _exploders;

    public GeometryFactory(IEnumerable<IGeometryConverter> converters, IEnumerable<IEntityExploder> exploders)
    {
        _converters = [.. converters];
        _exploders = [.. exploders];
        SupportedEntityTypes = [.. _converters.Select(c => c.EntityType), .. _exploders.Select(e => e.EntityType)];
    }

    public IReadOnlyList<Type> SupportedEntityTypes { get; }

    public Geometry Create(Entity entity, GeometryContext context)
    {
        ArgumentNullException.ThrowIfNull(entity);

        // Every geometry is a polyline (lines layer); closed curves are sent as closed paths.
        // Polygons are out of scope for now: to export closed curves as polygons, turn the single path of a closed
        // curve into a ring with PolygonRing.FromClosedPath here and configure the polygons layer.
        var geometry = Convert(entity, context);
        return GeometryTransform.Apply(geometry, context.Projection.Project, context.Projection.Target);
    }

    private Geometry Convert(Entity entity, GeometryContext context)
    {
        if (Find(_exploders, entity) is { } exploder)
        {
            return new PolylineGeometry(ExplodedPaths(exploder, entity, context));
        }

        var converter = Find(_converters, entity)
            ?? throw new NotSupportedException($"No geometry converter for {entity.GetType().Name}.");
        return converter.Convert(entity, context);
    }

    /// <summary>The paths of all supported pieces; collected before the pieces are removed again.</summary>
    private List<IReadOnlyList<Coordinate>> ExplodedPaths(IEntityExploder exploder, Entity entity, GeometryContext context)
    {
        using var exploded = exploder.Explode(entity);
        return [.. exploded.Entities.Where(IsSupported).SelectMany(piece => PathsOf(piece, context))];
    }

    /// <summary>Converters produce polylines; paths with fewer than two points (e.g. a zero-length line) are dropped.</summary>
    private IEnumerable<IReadOnlyList<Coordinate>> PathsOf(Entity piece, GeometryContext context) =>
        Convert(piece, context) is PolylineGeometry polyline
            ? polyline.Paths.Where(path => path.Count >= 2)
            : throw new NotSupportedException($"Cannot merge the geometry of {piece.GetType().Name} into a block.");

    private bool IsSupported(Entity entity) => Find(_exploders, entity) is not null || Find(_converters, entity) is not null;

    private static T? Find<T>(IEnumerable<T> candidates, Entity entity) where T : class =>
        candidates.FirstOrDefault(candidate => EntityTypeOf(candidate).IsInstanceOfType(entity));

    private static Type EntityTypeOf<T>(T candidate) => candidate switch
    {
        IGeometryConverter converter => converter.EntityType,
        IEntityExploder exploder => exploder.EntityType,
        _ => throw new ArgumentOutOfRangeException(nameof(candidate)),
    };
}
