using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.EditorInput;

namespace TR.Export.Addin.Selection;

/// <summary>Asks before TREXPORTDELETE deletes the drawing's records; No is the default.</summary>
internal static class DeleteConfirmation
{
    private const string Yes = "Yes";
    private const string No = "No";

    /// <summary>True only when the user answers Yes; Esc, Enter and No all keep the records.</summary>
    public static bool Confirm(Document doc)
    {
        var drawingName = System.IO.Path.GetFileName(doc.Database.Filename);
        var options = new PromptKeywordOptions(
            $"\nDelete all records of {drawingName} from the feature service? [{Yes}/{No}] <{No}>: ")
        {
            AllowNone = true,
        };
        options.Keywords.Add(Yes);
        options.Keywords.Add(No);
        options.Keywords.Default = No;

        var answer = doc.Editor.GetKeywords(options);
        return answer.Status == PromptStatus.OK && answer.StringResult == Yes;
    }
}
