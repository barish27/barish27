# 07 – Views, Sheets & Annotations

## View Types

```
View (base)
 ├─ ViewPlan          – floor plan, ceiling plan, area plan
 ├─ ViewSection       – section, elevation
 ├─ View3D            – perspective, orthographic
 ├─ ViewDrafting      – 2D drafting view
 └─ ViewSheet         – drawing sheet
```

## Querying Views

```csharp
// All non-template views
var views = new FilteredElementCollector(doc)
    .OfClass(typeof(View))
    .Cast<View>()
    .Where(v => !v.IsTemplate)
    .ToList();

// Find by name
View plan = views.FirstOrDefault(v => v.Name == "Level 1");

// Active view
View active = uiDoc.ActiveView;
```

## Creating a Floor Plan View

```csharp
using (Transaction t = new Transaction(doc, "New Floor Plan"))
{
    t.Start();

    // Find a ViewFamilyType for Floor Plan
    ViewFamilyType vft = new FilteredElementCollector(doc)
        .OfClass(typeof(ViewFamilyType))
        .Cast<ViewFamilyType>()
        .First(vt => vt.ViewFamily == ViewFamily.FloorPlan);

    ViewPlan plan = ViewPlan.Create(doc, vft.Id, level.Id);
    plan.Name = "My Floor Plan";

    t.Commit();
}
```

## Creating a 3D View

```csharp
using (Transaction t = new Transaction(doc, "New 3D View"))
{
    t.Start();

    ViewFamilyType vft3d = new FilteredElementCollector(doc)
        .OfClass(typeof(ViewFamilyType))
        .Cast<ViewFamilyType>()
        .First(vt => vt.ViewFamily == ViewFamily.ThreeDimensional);

    View3D view3d = View3D.CreateIsometric(doc, vft3d.Id);
    view3d.Name  = "My 3D View";

    // Perspective
    View3D persp = View3D.CreatePerspective(doc, vft3d.Id);

    t.Commit();
}
```

## View Range

```csharp
PlanViewRange vr = planView.GetViewRange();
// Levels: TopClipPlane, CutPlane, BottomClipPlane, ViewDepth
vr.SetLevelId(PlanViewPlane.CutPlane, level.Id);
vr.SetOffset(PlanViewPlane.CutPlane,
    UnitUtils.ConvertToInternalUnits(1200, UnitTypeId.Millimeters));
planView.SetViewRange(vr);
```

## Crop Region

```csharp
// Enable crop
view.CropBoxActive  = true;
view.CropBoxVisible = true;

// Set crop rectangle
BoundingBoxXYZ crop = view.CropBox;
crop.Min = new XYZ(-5, -5, crop.Min.Z);
crop.Max = new XYZ(25, 20, crop.Max.Z);

using (Transaction t = new Transaction(doc, "Crop"))
{
    t.Start();
    view.CropBox = crop;
    t.Commit();
}
```

## Sheets

```csharp
// Create a sheet
using (Transaction t = new Transaction(doc, "New Sheet"))
{
    t.Start();

    // Find a title block family symbol
    FamilySymbol tb = new FilteredElementCollector(doc)
        .OfClass(typeof(FamilySymbol))
        .OfCategory(BuiltInCategory.OST_TitleBlocks)
        .Cast<FamilySymbol>()
        .FirstOrDefault();

    ViewSheet sheet = ViewSheet.Create(doc, tb?.Id ?? ElementId.InvalidElementId);
    sheet.Name       = "Ground Floor Plan";
    sheet.SheetNumber = "A101";

    // Place a view on the sheet
    XYZ center = new XYZ(0.5, 0.3, 0); // sheet coords in feet from origin
    Viewport.Create(doc, sheet.Id, plan.Id, center);

    t.Commit();
}

// List all sheets
var sheets = new FilteredElementCollector(doc)
    .OfClass(typeof(ViewSheet))
    .Cast<ViewSheet>()
    .ToList();
```

## Annotations

### Text Note

```csharp
using (Transaction t = new Transaction(doc, "Text"))
{
    t.Start();

    TextNoteType tnt = new FilteredElementCollector(doc)
        .OfClass(typeof(TextNoteType))
        .Cast<TextNoteType>()
        .First();

    TextNoteOptions opts = new TextNoteOptions
    {
        TypeId = tnt.Id,
        HorizontalAlignment = HorizontalTextAlignment.Left
    };

    TextNote note = TextNote.Create(doc, view.Id, new XYZ(5, 5, 0),
        "Hello from API", opts);

    t.Commit();
}
```

### Dimensions

```csharp
using (Transaction t = new Transaction(doc, "Dimension"))
{
    t.Start();

    // References to dimensioned faces
    ReferenceArray refs = new ReferenceArray();
    refs.Append(wall1.GetReferenceByName("CL")); // "CL" = centerline ref
    refs.Append(wall2.GetReferenceByName("CL"));

    Line dimLine = Line.CreateBound(new XYZ(0, -2, 0), new XYZ(20, -2, 0));
    Dimension dim = doc.Create.NewDimension(view, dimLine, refs);

    t.Commit();
}
```

### Tags

```csharp
using (Transaction t = new Transaction(doc, "Tag"))
{
    t.Start();

    IndependentTag tag = IndependentTag.Create(
        doc,
        view.Id,
        new Reference(room),
        addLeader: false,
        TagMode.TM_ADDBY_CATEGORY,
        TagOrientation.Horizontal,
        room.Location is LocationPoint lp ? lp.Point : XYZ.Zero);

    t.Commit();
}
```

## View Graphics Overrides

```csharp
using (Transaction t = new Transaction(doc, "Override"))
{
    t.Start();

    OverrideGraphicSettings ogs = new OverrideGraphicSettings();
    ogs.SetSurfaceForegroundPatternColor(new Color(200, 0, 0));
    ogs.SetProjectionLineColor(new Color(200, 0, 0));
    ogs.SetProjectionLineWeight(5);
    ogs.SetSurfaceTransparency(50); // 0–100

    view.SetElementOverrides(element.Id, ogs);

    // Reset overrides
    view.SetElementOverrides(element.Id, new OverrideGraphicSettings());

    t.Commit();
}
```

## Export to PDF / DWG

```csharp
// DWG export
DWGExportOptions dwgOpts = new DWGExportOptions();
ICollection<ElementId> viewIds = new List<ElementId> { view.Id };
doc.Export(@"C:\output", "export.dwg", viewIds, dwgOpts);

// PDF (Revit 2022+)
PDFExportOptions pdfOpts = new PDFExportOptions
{
    FileName = "MySheet",
    Combine  = true
};
doc.Export(@"C:\output", viewIds, pdfOpts);
```

## Next

[08_families.md](08_families.md) — Loading, placing, and editing families.
