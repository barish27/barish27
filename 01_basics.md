# 01 – Basics: Architecture & Your First Plugin

## How Revit Loads Add-ins

Revit reads `.addin` manifest files from two locations at startup:

```
%APPDATA%\Autodesk\Revit\Addins\<year>\   ← per-user
%PROGRAMDATA%\Autodesk\Revit\Addins\<year>\ ← all users
```

Each manifest points to your DLL and declares an entry-point class.

## The Three Entry Points

| Interface | Purpose |
|-----------|---------|
| `IExternalCommand` | One-shot command triggered by a button |
| `IExternalApplication` | Runs on Revit startup/shutdown; builds UI |
| `IExternalDBApplication` | DB-level app, no UI thread needed |

## Project Setup (Visual Studio)

1. Create a **Class Library (.NET Framework 4.8)**.
2. Add references:
   - `RevitAPI.dll`
   - `RevitAPIUI.dll`
   Both found in `C:\Program Files\Autodesk\Revit <year>\`
3. Set **Copy Local = false** for both references.
4. Target **x64** platform.

## Minimal IExternalCommand

```csharp
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace MyAddin
{
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public class HelloCommand : IExternalCommand
    {
        public Result Execute(
            ExternalCommandData commandData,
            ref string message,
            ElementSet elements)
        {
            UIApplication uiApp = commandData.Application;
            UIDocument   uiDoc  = uiApp.ActiveUIDocument;
            Document     doc    = uiDoc.Document;

            TaskDialog.Show("Info",
                $"Active document: {doc.Title}\n" +
                $"Element count:   {new FilteredElementCollector(doc).GetElementCount()}");

            return Result.Succeeded;
        }
    }
}
```

### TransactionMode choices

| Value | When to use |
|-------|-------------|
| `Manual` | You open/commit transactions yourself — **always prefer this** |
| `ReadOnly` | No model changes at all |
| `Automatic` | Revit wraps everything in one transaction (legacy, avoid) |

## The .addin Manifest

```xml
<?xml version="1.0" encoding="utf-8"?>
<RevitAddIns>
  <AddIn Type="Command">
    <Name>Hello Revit</Name>
    <Assembly>C:\path\to\MyAddin.dll</Assembly>
    <FullClassName>MyAddin.HelloCommand</FullClassName>
    <ClientId>YOUR-GUID-HERE</ClientId>  <!-- generate with Tools > Create GUID -->
    <VendorId>MYCO</VendorId>
    <VendorDescription>My Company</VendorDescription>
  </AddIn>
</RevitAddIns>
```

Generate a fresh GUID for every add-in. Duplicate GUIDs cause silent load failures.

## Minimal IExternalApplication

```csharp
using Autodesk.Revit.UI;

namespace MyAddin
{
    public class App : IExternalApplication
    {
        public Result OnStartup(UIControlledApplication app)
        {
            // Create ribbon tab/panel/button here (see 10_ui_ribbon.md)
            return Result.Succeeded;
        }

        public Result OnShutdown(UIControlledApplication app)
        {
            return Result.Succeeded;
        }
    }
}
```

Manifest entry for an application:

```xml
<AddIn Type="Application">
  <Name>My App</Name>
  <Assembly>C:\path\to\MyAddin.dll</Assembly>
  <FullClassName>MyAddin.App</FullClassName>
  <ClientId>ANOTHER-UNIQUE-GUID</ClientId>
</AddIn>
```

## Debugging

1. Set the project's **Debug > Start external program** to `Revit.exe`.
2. Add-in DLL is locked while Revit runs — use **Add-in Manager** (free Autodesk tool) to reload without restarting.
3. Use `TaskDialog` for quick output; attach `System.Diagnostics.Debugger.Launch()` for a breakpoint.

## Key Namespaces

```
Autodesk.Revit.DB          – core document/element model
Autodesk.Revit.DB.Structure
Autodesk.Revit.DB.Mechanical
Autodesk.Revit.UI          – UI, dialogs, ribbon
Autodesk.Revit.UI.Selection
Autodesk.Revit.ApplicationServices
```

## Next

[02_document_elements.md](02_document_elements.md) — Documents, transactions, and querying elements.
