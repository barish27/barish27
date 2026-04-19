# 05 – Creating Elements

All creation calls must be inside a transaction.

## Walls

```csharp
using (Transaction t = new Transaction(doc, "Create Wall"))
{
    t.Start();

    // Find levels
    Level level1 = new FilteredElementCollector(doc)
        .OfClass(typeof(Level))
        .Cast<Level>()
        .First(l => l.Name == "Level 1");

    // Define wall centerline
    Line wallLine = Line.CreateBound(new XYZ(0, 0, 0), new XYZ(20, 0, 0));

    // Get a wall type
    WallType wt = new FilteredElementCollector(doc)
        .OfClass(typeof(WallType))
        .Cast<WallType>()
        .First(); // pick by name in production

    // Create — height in feet, structural = false
    Wall wall = Wall.Create(doc, wallLine, wt.Id, level1.Id,
        height:     UnitUtils.ConvertToInternalUnits(3000, UnitTypeId.Millimeters),
        offset:     0,
        flip:       false,
        structural: false);

    t.Commit();
}
```

## Floors

```csharp
using (Transaction t = new Transaction(doc, "Create Floor"))
{
    t.Start();

    // Build a closed profile
    CurveArray profile = new CurveArray();
    profile.Append(Line.CreateBound(new XYZ(0,  0, 0), new XYZ(10, 0, 0)));
    profile.Append(Line.CreateBound(new XYZ(10, 0, 0), new XYZ(10, 8, 0)));
    profile.Append(Line.CreateBound(new XYZ(10, 8, 0), new XYZ(0,  8, 0)));
    profile.Append(Line.CreateBound(new XYZ(0,  8, 0), new XYZ(0,  0, 0)));

    FloorType ft = new FilteredElementCollector(doc)
        .OfClass(typeof(FloorType))
        .Cast<FloorType>()
        .First();

    Floor floor = doc.Create.NewFloor(profile, ft, level, structural: false);

    t.Commit();
}

// Revit 2022+ preferred API (CurveLoop-based)
CurveLoop loop = CurveLoop.Create(new List<Curve> { line1, line2, line3, line4 });
Floor floor2 = Floor.Create(doc, new List<CurveLoop> { loop }, ft.Id, level.Id);
```

## Columns (Structural and Architectural)

```csharp
using (Transaction t = new Transaction(doc, "Create Column"))
{
    t.Start();

    FamilySymbol colType = new FilteredElementCollector(doc)
        .OfClass(typeof(FamilySymbol))
        .OfCategory(BuiltInCategory.OST_Columns) // architectural
        // .OfCategory(BuiltInCategory.OST_StructuralColumns) // structural
        .Cast<FamilySymbol>()
        .First();

    if (!colType.IsActive)
        colType.Activate(); // must activate before placing

    XYZ insertPt = new XYZ(5, 5, 0);
    FamilyInstance col = doc.Create.NewFamilyInstance(
        insertPt, colType, level,
        Autodesk.Revit.DB.Structure.StructuralType.NonStructural);

    t.Commit();
}
```

## Doors and Windows (hosted on walls)

```csharp
using (Transaction t = new Transaction(doc, "Add Door"))
{
    t.Start();

    FamilySymbol doorType = new FilteredElementCollector(doc)
        .OfClass(typeof(FamilySymbol))
        .OfCategory(BuiltInCategory.OST_Doors)
        .Cast<FamilySymbol>()
        .First();

    if (!doorType.IsActive)
        doorType.Activate();

    // Midpoint of the wall
    LocationCurve lc = wall.Location as LocationCurve;
    XYZ midPt = lc.Curve.Evaluate(0.5, true);

    FamilyInstance door = doc.Create.NewFamilyInstance(
        midPt, doorType, wall,
        Autodesk.Revit.DB.Structure.StructuralType.NonStructural);

    t.Commit();
}
```

## Rooms

```csharp
using (Transaction t = new Transaction(doc, "Create Room"))
{
    t.Start();

    // Place a room at a point (must be inside an enclosed boundary)
    UV roomPt = new UV(5, 5);
    Room room = doc.Create.NewRoom(level, roomPt);
    room.Name   = "Office";
    room.Number = "101";

    t.Commit();
}
```

## Lines and Model Text

```csharp
using (Transaction t = new Transaction(doc, "Model Curves"))
{
    t.Start();

    SketchPlane sp = SketchPlane.Create(doc,
        Plane.CreateByNormalAndOrigin(XYZ.BasisZ, XYZ.Zero));

    // Model line
    ModelCurve mc = doc.Create.NewModelCurve(
        Line.CreateBound(new XYZ(0,0,0), new XYZ(5,0,0)), sp);

    t.Commit();
}
```

## Copying and Mirroring Elements

```csharp
using (Transaction t = new Transaction(doc, "Copy"))
{
    t.Start();

    // Copy one element by offset
    ICollection<ElementId> copied = ElementTransformUtils.CopyElement(
        doc, wall.Id, new XYZ(0, 5, 0));

    // Copy multiple
    IList<ElementId> ids = new List<ElementId> { wall.Id, floor.Id };
    ICollection<ElementId> copies = ElementTransformUtils.CopyElements(
        doc, ids, new XYZ(10, 0, 0));

    // Mirror across the YZ plane
    Plane mirror = Plane.CreateByNormalAndOrigin(XYZ.BasisX, new XYZ(5,0,0));
    ElementTransformUtils.MirrorElements(doc, ids, mirror, mirrorCopies: true);

    t.Commit();
}
```

## Next

[06_selection_filtering.md](06_selection_filtering.md) — Advanced filtering and UI selection.
