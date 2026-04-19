// Sample: export all doors (number, room, width, height, fire rating) to a CSV file.
// Demonstrates FilteredElementCollector, built-in parameters, and file I/O.

using System.Collections.Generic;
using System.IO;
using System.Linq;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace RevitApiSamples
{
    [Transaction(TransactionMode.ReadOnly)]
    public class ExportElementDataCsv : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData,
                              ref string message,
                              ElementSet elements)
        {
            Document doc = commandData.Application.ActiveUIDocument.Document;

            string outputPath = Path.Combine(
                System.Environment.GetFolderPath(System.Environment.SpecialFolder.Desktop),
                $"{doc.Title}_doors.csv");

            var doors = new FilteredElementCollector(doc)
                .OfCategory(BuiltInCategory.OST_Doors)
                .WhereElementIsNotElementType()
                .Cast<FamilyInstance>()
                .ToList();

            var rows = new List<string> { "Mark,Family,Type,Width(mm),Height(mm),Fire Rating,From Room,To Room" };

            foreach (FamilyInstance door in doors.OrderBy(d =>
                d.get_Parameter(BuiltInParameter.ALL_MODEL_MARK)?.AsString()))
            {
                string mark = door.get_Parameter(BuiltInParameter.ALL_MODEL_MARK)?.AsString() ?? "";
                string fam  = door.Symbol?.FamilyName ?? "";
                string type = door.Symbol?.Name ?? "";

                double w = door.Symbol?.get_Parameter(BuiltInParameter.DOOR_WIDTH)?.AsDouble() ?? 0;
                double h = door.Symbol?.get_Parameter(BuiltInParameter.DOOR_HEIGHT)?.AsDouble() ?? 0;
                double wMm = UnitUtils.ConvertFromInternalUnits(w, UnitTypeId.Millimeters);
                double hMm = UnitUtils.ConvertFromInternalUnits(h, UnitTypeId.Millimeters);

                string fr   = door.get_Parameter(BuiltInParameter.FIRE_RATING)?.AsString() ?? "";
                string from = door.FromRoom?.Name ?? "";
                string to   = door.ToRoom?.Name   ?? "";

                rows.Add($"{Esc(mark)},{Esc(fam)},{Esc(type)},{wMm:F0},{hMm:F0},{Esc(fr)},{Esc(from)},{Esc(to)}");
            }

            File.WriteAllLines(outputPath, rows, System.Text.Encoding.UTF8);

            TaskDialog.Show("Export Complete",
                $"{doors.Count} doors exported to:\n{outputPath}");

            return Result.Succeeded;
        }

        private static string Esc(string s) =>
            s.Contains(',') || s.Contains('"') ? $"\"{s.Replace("\"", "\"\"")}\"" : s;
    }
}
