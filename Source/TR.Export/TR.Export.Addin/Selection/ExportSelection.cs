using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Runtime;

namespace TR.Export.Addin.Selection;

/// <summary>
/// Asks what TREXPORT exports:
/// <list type="bullet">
/// <item>objects selected before the command started (pickfirst) are used without prompting;</item>
/// <item>otherwise "Export [Select/All] &lt;Select&gt;:": Select opens a selection prompt that only accepts the
/// allowed entity types, All leaves the selection to the export service.</item>
/// </list>
/// </summary>
internal static class ExportSelection
{
    private const string SelectKeyword = "Select";
    private const string AllKeyword = "All";

    public static ExportRequest GetRequest(Editor editor, IReadOnlyList<Type> allowedEntityTypes)
    {
        var implied = editor.SelectImplied();
        if (implied.Status == PromptStatus.OK)
        {
            return new ExportRequest.Selected(implied.Value.GetObjectIds());
        }

        return PromptForMode(editor) switch
        {
            SelectKeyword => PromptForEntities(editor, allowedEntityTypes),
            AllKeyword => new ExportRequest.All(),
            _ => new ExportRequest.None(),
        };
    }

    /// <summary>Returns the chosen keyword, or null when cancelled. Enter chooses Select.</summary>
    private static string? PromptForMode(Editor editor)
    {
        var options = new PromptKeywordOptions($"\nExport [{SelectKeyword}/{AllKeyword}]", $"{SelectKeyword} {AllKeyword}")
        {
            AllowNone = true,
        };
        options.Keywords.Default = SelectKeyword;

        var result = editor.GetKeywords(options);
        return result.Status switch
        {
            PromptStatus.OK => result.StringResult,
            PromptStatus.None => SelectKeyword,
            _ => null,
        };
    }

    private static ExportRequest PromptForEntities(Editor editor, IReadOnlyList<Type> allowedEntityTypes)
    {
        var options = new PromptSelectionOptions { MessageForAdding = "\nSelect objects to export: " };
        var result = editor.GetSelection(options, CreateFilter(allowedEntityTypes));

        return result.Status == PromptStatus.OK
            ? new ExportRequest.Selected(result.Value.GetObjectIds())
            : new ExportRequest.None();
    }

    /// <summary>
    /// Selection filter on the DXF names of the allowed types. Coarser than the service's class check:
    /// 2D and 3D polylines and polyface meshes all share the DXF name POLYLINE, so the service filters again.
    /// </summary>
    private static SelectionFilter CreateFilter(IReadOnlyList<Type> allowedEntityTypes)
    {
        var dxfNames = allowedEntityTypes
            .Select(type => RXObject.GetClass(type).DxfName)
            .Where(name => !string.IsNullOrEmpty(name))
            .Distinct(StringComparer.OrdinalIgnoreCase);

        return new SelectionFilter([new TypedValue((int)DxfCode.Start, string.Join(",", dxfNames))]);
    }
}
