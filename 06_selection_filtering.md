# 06 – Selection & Filtering

## Getting the Current Selection

```csharp
Selection sel = uiDoc.Selection;

// Currently selected element ids
ICollection<ElementId> ids = sel.GetElementIds();

// Set selection programmatically
sel.SetElementIds(new List<ElementId> { wall.Id, floor.Id });

// Clear selection
sel.SetElementIds(new List<ElementId>());
```

## Asking the User to Pick Elements

```csharp
// Pick one element
Reference pickedRef = sel.PickObject(ObjectType.Element, "Pick a wall");
Element picked = doc.GetElement(pickedRef);

// Pick multiple elements
IList<Reference> refs = sel.PickObjects(ObjectType.Element, "Pick walls");

// Pick with a filter — only walls
IList<Reference> wallRefs = sel.PickObjects(
    ObjectType.Element,
    new WallSelectionFilter(),
    "Pick walls only");

// Pick a point on screen
XYZ point = sel.PickPoint("Click a location");

// Pick an edge/face on an element
Reference faceRef = sel.PickObject(ObjectType.Face, "Pick a face");
```

### ISelectionFilter

```csharp
public class WallSelectionFilter : ISelectionFilter
{
    public bool AllowElement(Element e) => e is Wall;
    public bool AllowReference(Reference r, XYZ pt) => true;
}
```

## FilteredElementCollector — Advanced Patterns

### Logical Filters

```csharp
// AND: walls that are also structural
var andFilter = new LogicalAndFilter(
    new ElementClassFilter(typeof(Wall)),
    new ElementStructuralTypeFilter(
        Autodesk.Revit.DB.Structure.StructuralType.Bearing));

// OR: walls OR floors
var orFilter = new LogicalOrFilter(
    new ElementClassFilter(typeof(Wall)),
    new ElementClassFilter(typeof(Floor)));

var elems = new FilteredElementCollector(doc)
    .WherePasses(orFilter)
    .ToElements();
```

### Exclusion Filter

```csharp
// Everything except these ids
var exclude = new ExclusionFilter(new List<ElementId> { id1, id2 });
var others = new FilteredElementCollector(doc).WherePasses(exclude).ToElements();
```

### Category Multi-filter

```csharp
IList<BuiltInCategory> cats = new List<BuiltInCategory>
{
    BuiltInCategory.OST_Walls,
    BuiltInCategory.OST_Floors,
    BuiltInCategory.OST_Roofs
};
var multiCat = new ElementMulticategoryFilter(cats);
var enclosure = new FilteredElementCollector(doc).WherePasses(multiCat).ToElements();
```

### Level Filter

```csharp
ElementLevelFilter lvlFilter = new ElementLevelFilter(level.Id);
var elemsOnLevel = new FilteredElementCollector(doc)
    .OfClass(typeof(Wall))
    .WherePasses(lvlFilter)
    .ToElements();
```

### BoundingBox Spatial Filters

```csharp
Outline region = new Outline(new XYZ(0,0,0), new XYZ(30,30,10));

// Intersects the box
var intersects = new FilteredElementCollector(doc)
    .WherePasses(new BoundingBoxIntersectsFilter(region))
    .ToElements();

// Entirely inside the box
var inside = new FilteredElementCollector(doc)
    .WherePasses(new BoundingBoxIsInsideFilter(region))
    .ToElements();
```

### ElementParameterFilter (slow filter — apply last)

```csharp
// Walls whose Base Constraint level id matches
FilterRule rule = ParameterFilterRuleFactory.CreateEqualsRule(
    new ElementId(BuiltInParameter.WALL_BASE_CONSTRAINT),
    level.Id);

var wallsOnLevel = new FilteredElementCollector(doc)
    .OfClass(typeof(Wall))                          // quick first
    .WherePasses(new ElementParameterFilter(rule))  // slow last
    .Cast<Wall>()
    .ToList();
```

### String rules

```csharp
FilterRule startsWithRule = ParameterFilterRuleFactory.CreateBeginsWithRule(
    new ElementId(BuiltInParameter.ALL_MODEL_MARK), "W-");

FilterRule containsRule = ParameterFilterRuleFactory.CreateContainsRule(
    new ElementId(BuiltInParameter.ALL_MODEL_MARK), "EXT", caseSensitive: false);
```

## View Filters (Visibility/Graphics Overrides)

```csharp
using (Transaction t = new Transaction(doc, "Add View Filter"))
{
    t.Start();

    // Collect categories to include in filter
    IList<ElementId> catIds = new List<ElementId>
        { new ElementId(BuiltInCategory.OST_Walls) };

    // Build filter rules
    var rules = new List<FilterRule>
    {
        ParameterFilterRuleFactory.CreateEqualsRule(
            new ElementId(BuiltInParameter.WALL_BASE_CONSTRAINT), level.Id)
    };

    // Create a ParameterFilterElement (stored in the project)
    ParameterFilterElement pfe = ParameterFilterElement.Create(
        doc, "Ground Floor Walls", catIds,
        new ElementParameterFilter(rules));

    // Apply to view
    view.AddFilter(pfe.Id);

    // Override graphics
    OverrideGraphicSettings ogs = new OverrideGraphicSettings();
    ogs.SetSurfaceForegroundPatternColor(new Color(255, 0, 0));
    view.SetFilterOverrides(pfe.Id, ogs);

    t.Commit();
}
```

## Next

[07_views_sheets.md](07_views_sheets.md) — Views, sheets, and annotations.
