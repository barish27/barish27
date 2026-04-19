# Learn Revit API

A practical, code-first guide to the Autodesk Revit API using C#.

## Contents

| File | Topic |
|------|-------|
| [01_basics.md](01_basics.md) | Architecture, references, your first plugin |
| [02_document_elements.md](02_document_elements.md) | Documents, transactions, collecting elements |
| [03_geometry.md](03_geometry.md) | Points, curves, solids, bounding boxes |
| [04_parameters.md](04_parameters.md) | Built-in, shared, and project parameters |
| [05_creation.md](05_creation.md) | Creating walls, floors, columns, families |
| [06_selection_filtering.md](06_selection_filtering.md) | Filters, rules, and UI selection |
| [07_views_sheets.md](07_views_sheets.md) | Views, viewports, sheets, annotations |
| [08_families.md](08_families.md) | Loading, placing, and modifying families |
| [09_events_updaters.md](09_events_updaters.md) | Events, IUpdater, dynamic model update |
| [10_ui_ribbon.md](10_ui_ribbon.md) | Custom ribbon panels, buttons, dialogs |
| [samples/](samples/) | Complete runnable code samples |

## Prerequisites

- Autodesk Revit 2022+ installed
- Visual Studio 2019+ or Rider
- .NET Framework 4.8 (Revit 2022–2024) or .NET 8 (Revit 2025+)
- NuGet: `Revit_All_Main_Versions_API_x64` or reference DLLs directly from `C:\Program Files\Autodesk\Revit <year>\`

## Quick Start

```csharp
// Minimum viable Revit add-in
[Transaction(TransactionMode.Manual)]
public class HelloRevit : IExternalCommand
{
    public Result Execute(ExternalCommandData data, ref string msg, ElementSet elements)
    {
        TaskDialog.Show("Hello", "Revit API works!");
        return Result.Succeeded;
    }
}
```

Register it in a `.addin` manifest (see [01_basics.md](01_basics.md)).
