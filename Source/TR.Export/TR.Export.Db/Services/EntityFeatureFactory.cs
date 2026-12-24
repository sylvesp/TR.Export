using Autodesk.AutoCAD.DatabaseServices;
using TR.Export.ArcGis.Contracts;
using TR.Export.ArcGis.Models;
using TR.Export.Db.Contracts;
using AcColor = Autodesk.AutoCAD.Colors.Color;

namespace TR.Export.Db.Services;

internal sealed class EntityFeatureFactory(IContentHashService contentHashService, IGeometryFactory geometryFactory)
    : IEntityFeatureFactory
{
    private const string ModelName = "Model";

    public EntityFeature Create(Entity entity, GeometryContext context)
    {
        ArgumentNullException.ThrowIfNull(entity);
        ArgumentNullException.ThrowIfNull(context);

        var drawingName = DrawingFile.Name(entity.Database);
        var feature = new EntityFeature
        {
            Uid = DeterministicGuid.Create($"{drawingName}:{entity.Handle}"),
            Handle = entity.Handle.Value,
            Origin = drawingName,
            Model = ModelName,
            Level = entity.Layer,
            LineStyle = entity.Linetype,
            Color = ToRgbHex(ResolveColor(entity)),
            Weight = (int)entity.LineWeight,
            Geometry = geometryFactory.Create(entity, context),
            ContentHash = string.Empty,
        };

        return feature with { ContentHash = contentHashService.ComputeHash(feature) };
    }

    /// <summary>The entity's color, or its layer's color when the entity's color is ByLayer.</summary>
    private static AcColor ResolveColor(Entity entity)
    {
        if (!entity.Color.IsByLayer)
        {
            return entity.Color;
        }

        var layer = (LayerTableRecord)entity.LayerId.GetObject(OpenMode.ForRead);
        return layer.Color;
    }

    /// <summary>#RRGGBB; works for ACI and true colors alike.</summary>
    private static string ToRgbHex(AcColor color) => $"#{color.Red:X2}{color.Green:X2}{color.Blue:X2}";
}
