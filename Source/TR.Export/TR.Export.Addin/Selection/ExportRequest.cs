using Autodesk.AutoCAD.DatabaseServices;

namespace TR.Export.Addin.Selection;

/// <summary>What the user chose to export in TREXPORT.</summary>
internal abstract record ExportRequest
{
    private ExportRequest()
    {
    }

    /// <summary>Export these entities (existing or prompted selection); the service filters them.</summary>
    public sealed record Selected(ObjectId[] Ids) : ExportRequest;

    /// <summary>Export every allowed entity; the service selects them.</summary>
    public sealed record All : ExportRequest;

    /// <summary>The user cancelled, or selected nothing.</summary>
    public sealed record None : ExportRequest;
}
