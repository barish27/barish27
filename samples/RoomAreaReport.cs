// Complete sample: collect all rooms, summarise area by level, show in a TaskDialog.
// Drop this file into a Class Library (.NET Framework 4.8, x64) that references
// RevitAPI.dll and RevitAPIUI.dll (Copy Local = false).

using System.Linq;
using System.Text;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Architecture;
using Autodesk.Revit.UI;

namespace RevitApiSamples
{
    [Transaction(TransactionMode.ReadOnly)]
    public class RoomAreaReport : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData,
                              ref string message,
                              ElementSet elements)
        {
            Document doc = commandData.Application.ActiveUIDocument.Document;

            var rooms = new FilteredElementCollector(doc)
                .OfClass(typeof(SpatialElement))
                .OfCategory(BuiltInCategory.OST_Rooms)
                .Cast<Room>()
                .Where(r => r.Area > 0) // placed rooms only
                .OrderBy(r => r.Level?.Name)
                .ThenBy(r => r.Number)
                .ToList();

            if (rooms.Count == 0)
            {
                TaskDialog.Show("Room Report", "No placed rooms found.");
                return Result.Succeeded;
            }

            var sb = new StringBuilder();
            string currentLevel = null;
            double levelTotal   = 0;
            double grandTotal   = 0;

            foreach (Room room in rooms)
            {
                string levelName = room.Level?.Name ?? "(No Level)";
                double areaSqM   = UnitUtils.ConvertFromInternalUnits(
                    room.Area, UnitTypeId.SquareMeters);

                if (levelName != currentLevel)
                {
                    if (currentLevel != null)
                        sb.AppendLine($"  Subtotal: {levelTotal:F2} m²\n");

                    sb.AppendLine($"── {levelName} ──");
                    currentLevel = levelName;
                    levelTotal   = 0;
                }

                sb.AppendLine($"  {room.Number,-8} {room.Name,-30} {areaSqM,8:F2} m²");
                levelTotal += areaSqM;
                grandTotal += areaSqM;
            }

            sb.AppendLine($"  Subtotal: {levelTotal:F2} m²");
            sb.AppendLine();
            sb.AppendLine($"Grand Total: {grandTotal:F2} m²  ({rooms.Count} rooms)");

            var td = new TaskDialog("Room Area Report");
            td.MainInstruction = $"{doc.Title} — Room Summary";
            td.MainContent     = sb.ToString();
            td.Show();

            return Result.Succeeded;
        }
    }
}
