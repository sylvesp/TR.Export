using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using TR.Export.ArcGis.Models;

namespace TR.Export.Db.Services.GeometryConverters;

/// <summary>
/// Densifies any curve (used for splines): the curve is cut into equal parameter spans, and each span is halved
/// while the curve's midpoint lies farther than the tolerance from the span's chord.
/// The initial spans keep S-bends from slipping through (their midpoint can lie on the chord).
/// </summary>
internal sealed class AdaptiveCurveSampler(Curve curve, double tolerance)
{
    /// <summary>Limits halving per initial span (at most 2^16 chords), e.g. for a tolerance too small to reach.</summary>
    private const int MaxDepth = 16;

    private readonly PathBuilder _path = new();

    public PolylineGeometry Sample(int initialSpans)
    {
        var previous = PointAt(curve.StartParam);
        _path.Add(previous.Point);
        for (var index = 1; index <= initialSpans; index++)
        {
            var next = PointAt(ParameterOfSpanEnd(index, initialSpans));
            AddSpan(previous, next, 0);
            previous = next;
        }

        return _path.ToGeometry();
    }

    private void AddSpan(CurvePoint start, CurvePoint end, int depth)
    {
        var middle = PointAt((start.Parameter + end.Parameter) / 2);
        if (depth < MaxDepth && DistanceToChord(middle.Point, start.Point, end.Point) > tolerance)
        {
            AddSpan(start, middle, depth + 1);
            AddSpan(middle, end, depth + 1);
            return;
        }

        _path.Add(end.Point);
    }

    /// <summary>The last span ends exactly at EndParam, without rounding error.</summary>
    private double ParameterOfSpanEnd(int index, int spanCount) =>
        index == spanCount
            ? curve.EndParam
            : curve.StartParam + ((curve.EndParam - curve.StartParam) * index / spanCount);

    private CurvePoint PointAt(double parameter) => new(parameter, curve.GetPointAtParameter(parameter));

    private static double DistanceToChord(Point3d point, Point3d chordStart, Point3d chordEnd)
    {
        var chord = chordEnd - chordStart;
        var lengthSquared = chord.DotProduct(chord);
        if (lengthSquared == 0)
        {
            return point.DistanceTo(chordStart);
        }

        var along = Math.Clamp((point - chordStart).DotProduct(chord) / lengthSquared, 0, 1);
        return point.DistanceTo(chordStart + (chord * along));
    }

    private readonly record struct CurvePoint(double Parameter, Point3d Point);
}
