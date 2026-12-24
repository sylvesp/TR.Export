using Autodesk.AutoCAD.ApplicationServices;

namespace TR.Export.Addin.Contracts;

public interface IDrawingSummaryService
{
    /// <summary>Returns a short text summary of the Civil 3D objects in the document.</summary>
    string GetSummary(Document document);
}
