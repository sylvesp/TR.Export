using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.Civil.ApplicationServices;
using TR.Export.Addin.Contracts;

namespace TR.Export.Addin.Services;

internal sealed class DrawingSummaryService : IDrawingSummaryService
{
    public string GetSummary(Document document)
    {
        var civilDoc = CivilDocument.GetCivilDocument(document.Database);
        return $"TR.Export.Addin: {document.Name}" +
               $"\n  Alignments: {civilDoc.GetAlignmentIds().Count}" +
               $"\n  Surfaces:   {civilDoc.GetSurfaceIds().Count}" +
               $"\n  Corridors:  {civilDoc.CorridorCollection.Count}";
    }
}
