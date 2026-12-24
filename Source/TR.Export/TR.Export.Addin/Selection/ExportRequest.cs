using Autodesk.AutoCAD.DatabaseServices;

namespace TR.Export.Addin.Selection;

/// <summary>What to do: export a selection or everything (TREXPORT), or delete the drawing's records.</summary>
internal abstract record ExportRequest
{
    private ExportRequest()
    {
    }

    /// <summary>Export these entities (existing or prompted selection); the service filters them.</summary>
    public sealed record Selected(ObjectId[] Ids) : ExportRequest;

    /// <summary>Export every allowed entity; the service selects them.</summary>
    public sealed record All : ExportRequest;

    /// <summary>Delete every record of the drawing from the feature service.</summary>
    public sealed record DeleteAll : ExportRequest;

    /// <summary>The user cancelled, or selected nothing.</summary>
    public sealed record None : ExportRequest;
}
