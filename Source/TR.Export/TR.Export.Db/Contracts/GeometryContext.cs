namespace TR.Export.Db.Contracts;

/// <summary>Drawing-wide values the geometry factory and converters need. Create once per drawing and run.</summary>
/// <param name="ChordTolerance">
/// Maximum distance between a curve and its straight-segment approximation, in drawing units (±1 US survey foot).
/// </param>
/// <param name="Projection">Projects the converted geometry to the target layer's spatial reference.</param>
public sealed record GeometryContext(double ChordTolerance, ICoordinateProjection Projection);
