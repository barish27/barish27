// Sample: select walls, renumber their Mark parameter sequentially (W-001, W-002 …).
// Demonstrates selection filter, transaction, and parameter writing.

using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;

namespace RevitApiSamples
{
    [Transaction(TransactionMode.Manual)]
    public class WallRenumber : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData,
                              ref string message,
                              ElementSet elements)
        {
            UIDocument uiDoc = commandData.Application.ActiveUIDocument;
            Document   doc   = uiDoc.Document;

            // Let user pick walls (or use current selection)
            IList<Reference> refs;
            try
            {
                refs = uiDoc.Selection.PickObjects(
                    ObjectType.Element,
                    new WallFilter(),
                    "Select walls to renumber, then press Finish");
            }
            catch (Autodesk.Revit.Exceptions.OperationCanceledException)
            {
                return Result.Cancelled;
            }

            List<Wall> walls = refs
                .Select(r => doc.GetElement(r) as Wall)
                .Where(w => w != null)
                .OrderBy(w => (w.Location as LocationCurve)?.Curve.GetEndPoint(0).X)
                .ToList();

            using (Transaction t = new Transaction(doc, "Renumber Walls"))
            {
                t.Start();

                for (int i = 0; i < walls.Count; i++)
                {
                    Parameter mark = walls[i].get_Parameter(BuiltInParameter.ALL_MODEL_MARK);
                    if (mark != null && !mark.IsReadOnly)
                        mark.Set($"W-{i + 1:D3}");
                }

                t.Commit();
            }

            TaskDialog.Show("Done", $"{walls.Count} walls renumbered.");
            return Result.Succeeded;
        }

        private class WallFilter : ISelectionFilter
        {
            public bool AllowElement(Element e)  => e is Wall;
            public bool AllowReference(Reference r, XYZ pt) => true;
        }
    }
}
