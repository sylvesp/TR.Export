using Microsoft.Extensions.DependencyInjection;
using TR.Export.Db.Contracts;
using TR.Export.Db.Services;
using TR.Export.Db.Services.GeometryConverters;

namespace TR.Export.Db;

/// <summary>
/// Initialization of the TR.Export.Db layer: registers its services in the host's container.
/// Called from the add-in's composition root, so the implementations can stay internal to this project.
/// </summary>
public static class DbServiceRegistration
{
    public static IServiceCollection AddTRExportDb(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        // One converter per exportable entity type; the factory and the entity filter use all registered converters.
        services.AddSingleton<IGeometryConverter, LineGeometryConverter>();
        services.AddSingleton<IGeometryConverter, ArcGeometryConverter>();
        services.AddSingleton<IGeometryConverter, CircleGeometryConverter>();
        services.AddSingleton<IGeometryConverter, SplineGeometryConverter>();
        services.AddSingleton<IGeometryConverter, PolylineGeometryConverter>();
        services.AddSingleton<IGeometryConverter, Polyline2dGeometryConverter>();
        services.AddSingleton<IGeometryConverter, Polyline3dGeometryConverter>();
        services.AddSingleton<IGeometryConverter, FeatureLineGeometryConverter>();
        // Compound entities: exploded, and the pieces converted with the converters above.
        services.AddSingleton<IEntityExploder, BlockReferenceExploder>();
        services.AddSingleton<IGeometryFactory, GeometryFactory>();

        services.AddSingleton<IExportEntityFilter, ExportEntityFilter>();
        services.AddSingleton<IEntityFeatureFactory, EntityFeatureFactory>();
        // Transient: it depends on the transient feature service client (typed HttpClient).
        services.AddTransient<ITRExportService, TRExportService>();

        return services;
    }
}
