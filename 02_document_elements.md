# 02 – Documents, Transactions & Elements

## The Object Hierarchy

```
UIApplication
  └─ UIDocument          ← active document + selection
       └─ Document       ← the Revit model (RVT file)
            ├─ Elements  ← walls, floors, rooms, views …
            └─ Settings, PhaseArray, Units …
```

## Opening and Accessing Documents

```csharp
UIApplication uiApp = commandData.Application;
UIDocument    uiDoc = uiApp.ActiveUIDocument;
Document      doc   = uiDoc.Document;

// All open documents
foreach (Document d in uiApp.Application.Documents)
    Debug.WriteLine(d.PathName);

// Open a file programmatically (without showing it)
OpenOptions opts = new OpenOptions { DetachFromCentralOption =
    DetachFromCentralOption.DetachAndPreserveWorksets };
Document linked = uiApp.Application.OpenDocumentFile(
    ModelPathUtils.ConvertUserVisiblePathToModelPath(@"C:\model.rvt"), opts);
```

## Transactions

**Every write to the model must happen inside an open transaction.**

```csharp
using (Transaction t = new Transaction(doc, "My Change"))
{
    t.Start();
    // ... modify the model ...
    t.Commit();   // or t.RollBack() on error
}
```

### Transaction Groups

Group multiple transactions so they undo as one unit:

```csharp
using (TransactionGroup tg = new TransactionGroup(doc, "Batch Change"))
{
    tg.Start();

    using (Transaction t1 = new Transaction(doc, "Step 1"))
    { t1.Start(); /* … */ t1.Commit(); }

    using (Transaction t2 = new Transaction(doc, "Step 2"))
    { t2.Start(); /* … */ t2.Commit(); }

    tg.Assimilate(); // merges into one undo entry
}
```

### Sub-Transactions

Lightweight checkpoints inside one transaction:

```csharp
using (Transaction t = new Transaction(doc, "Parent"))
{
    t.Start();

    using (SubTransaction st = new SubTransaction(doc))
    {
        st.Start();
        // … tentative change …
        st.RollBack(); // undo just this sub-step, keep outer transaction
    }

    t.Commit();
}
```

## FilteredElementCollector

The primary query API. **Always** pass a document; optionally scope to a view.

```csharp
// All walls in the document
IList<Element> walls = new FilteredElementCollector(doc)
    .OfClass(typeof(Wall))
    .ToElements();

// Walls visible in the active view
IList<Element> visibleWalls = new FilteredElementCollector(doc, uiDoc.ActiveView.Id)
    .OfClass(typeof(Wall))
    .ToElements();

// By category
IList<Element> doors = new FilteredElementCollector(doc)
    .OfCategory(BuiltInCategory.OST_Doors)
    .WhereElementIsNotElementType()
    .ToElements();

// Cast directly — avoids extra allocation
IEnumerable<Wall> typedWalls = new FilteredElementCollector(doc)
    .OfClass(typeof(Wall))
    .Cast<Wall>();
```

### Quick Filter vs Slow Filter

| Type | Examples | Speed |
|------|----------|-------|
| Quick (native) | `OfClass`, `OfCategory`, `WherePasses(BoundingBoxIntersectsFilter)` | Fast — runs in Revit's native layer |
| Slow (managed) | `WherePasses(ElementParameterFilter)`, LINQ `.Where(...)` | Slower — each element crosses into .NET |

Always apply quick filters first, then slow ones.

## Getting an Element by Id

```csharp
ElementId id = new ElementId(12345);
Element   e  = doc.GetElement(id);
Wall      w  = doc.GetElement(id) as Wall;
```

## Element Properties

```csharp
Element e = /* ... */;

e.Id          // ElementId (integer handle)
e.UniqueId    // stable string GUID (survives worksharing sync)
e.Name        // display name
e.Category    // Category object  (null for some system elements)
e.GetTypeId() // ElementId of its type (e.g. WallType)

// Location
if (e.Location is LocationCurve lc)
    Line line = lc.Curve as Line; // wall axis

if (e.Location is LocationPoint lp)
    XYZ point = lp.Point;        // column base point
```

## Modifying Elements

```csharp
using (Transaction t = new Transaction(doc, "Move Wall"))
{
    t.Start();

    Wall wall = doc.GetElement(wallId) as Wall;
    LocationCurve lc = wall.Location as LocationCurve;

    // Move by offset vector
    XYZ delta = new XYZ(5, 0, 0); // 5 feet in X
    ElementTransformUtils.MoveElement(doc, wall.Id, delta);

    // Or replace the curve directly
    lc.Curve = Line.CreateBound(newStart, newEnd);

    t.Commit();
}
```

## Deleting Elements

```csharp
using (Transaction t = new Transaction(doc, "Delete"))
{
    t.Start();
    ICollection<ElementId> deleted = doc.Delete(elementId);
    // deleted contains the element AND any dependents Revit removed
    t.Commit();
}
```

## Saving

```csharp
// Save in place
doc.Save();

// Save As
SaveAsOptions opts = new SaveAsOptions { OverwriteExistingFile = true };
doc.SaveAs(@"C:\output\model_v2.rvt", opts);
```

## Next

[03_geometry.md](03_geometry.md) — XYZ, curves, solids, and bounding boxes.
