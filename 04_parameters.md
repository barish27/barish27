# 04 – Parameters

Parameters are key-value pairs stored on elements. Three kinds exist:

| Kind | Scope | Defined by |
|------|-------|------------|
| Built-in | Every element type | Autodesk (enum `BuiltInParameter`) |
| Shared | Cross-project, exportable to schedules | You (`.txt` shared parameter file) |
| Project | This project only | You (via Manage > Project Parameters) |

## Reading Built-in Parameters

```csharp
Wall wall = doc.GetElement(id) as Wall;

// Option 1 — direct typed accessor
double height = wall.get_Parameter(BuiltInParameter.WALL_USER_HEIGHT_PARAM)
                    .AsDouble(); // in feet

// Option 2 — by name (fragile, locale-dependent — avoid in production)
Parameter p = wall.LookupParameter("Unconnected Height");

// Option 3 — iterate all parameters
foreach (Parameter param in wall.Parameters)
{
    string name = param.Definition.Name;
    StorageType st = param.StorageType; // Double, Integer, String, ElementId
}
```

## StorageType and Reading Values

```csharp
Parameter p = element.get_Parameter(BuiltInParameter.ALL_MODEL_MARK);

switch (p.StorageType)
{
    case StorageType.Double:
        double d = p.AsDouble();
        // Convert from internal feet to mm:
        double mm = UnitUtils.ConvertFromInternalUnits(d, UnitTypeId.Millimeters);
        break;

    case StorageType.Integer:
        int i = p.AsInteger();
        // For Yes/No params: 0 = No, 1 = Yes
        break;

    case StorageType.String:
        string s = p.AsString();
        break;

    case StorageType.ElementId:
        ElementId eid = p.AsElementId();
        break;
}

// Human-readable string regardless of type:
string display = p.AsValueString();
```

## Writing Parameters

```csharp
using (Transaction t = new Transaction(doc, "Set Parameter"))
{
    t.Start();

    Parameter mark = element.get_Parameter(BuiltInParameter.ALL_MODEL_MARK);
    if (!mark.IsReadOnly)
        mark.Set("W-001");

    Parameter height = wall.get_Parameter(BuiltInParameter.WALL_USER_HEIGHT_PARAM);
    double newHeightFt = UnitUtils.ConvertToInternalUnits(3000, UnitTypeId.Millimeters);
    height.Set(newHeightFt);

    t.Commit();
}
```

## Shared Parameters

### Step 1 — Create / Open a shared parameter file

```csharp
using (Transaction t = new Transaction(doc, "Add Shared Param"))
{
    t.Start();

    Application app = doc.Application;
    app.SharedParametersFilename = @"C:\SharedParams\MyParams.txt";
    DefinitionFile defFile = app.OpenSharedParameterFile();

    // Create group if it doesn't exist
    DefinitionGroup group = defFile.Groups.get_Item("MyGroup")
                         ?? defFile.Groups.Create("MyGroup");

    // Create the parameter definition
    ExternalDefinitionCreationOptions opts =
        new ExternalDefinitionCreationOptions("FireRating", SpecTypeId.String.Text);
    ExternalDefinition def = group.Definitions.Create(opts) as ExternalDefinition;

    // Bind to a category
    CategorySet cats = app.Create.NewCategorySet();
    cats.Insert(doc.Settings.Categories.get_Item(BuiltInCategory.OST_Walls));

    InstanceBinding binding = app.Create.NewInstanceBinding(cats);
    doc.ParameterBindings.Insert(def, binding, BuiltInParameterGroup.PG_DATA);

    t.Commit();
}
```

### Step 2 — Read/Write it like any parameter

```csharp
Parameter fr = wall.LookupParameter("FireRating");
fr.Set("2HR");
```

## Type Parameters vs Instance Parameters

```csharp
// Instance parameter — lives on the element
wall.get_Parameter(BuiltInParameter.ALL_MODEL_MARK).Set("W-01");

// Type parameter — lives on the element type
WallType wt = doc.GetElement(wall.GetTypeId()) as WallType;
wt.get_Parameter(BuiltInParameter.ALL_MODEL_TYPE_MARK).Set("WT-ExteriorBrick");
```

## Useful BuiltInParameters

```csharp
BuiltInParameter.ALL_MODEL_MARK           // "Mark" field
BuiltInParameter.ALL_MODEL_DESCRIPTION    // "Description"
BuiltInParameter.ALL_MODEL_TYPE_COMMENTS  // "Type Comments"
BuiltInParameter.WALL_USER_HEIGHT_PARAM   // Wall unconnected height
BuiltInParameter.WALL_BASE_CONSTRAINT     // Base level ElementId
BuiltInParameter.ROOM_NUMBER              // Room number string
BuiltInParameter.ROOM_AREA                // Room area in sq ft
BuiltInParameter.ELEM_CATEGORY_PARAM      // Category name
BuiltInParameter.PHASE_CREATED            // Phase when created
```

## Filtering by Parameter Value

```csharp
// All walls with height > 4 m
double minHeight = UnitUtils.ConvertToInternalUnits(4000, UnitTypeId.Millimeters);

var rule = ParameterFilterRuleFactory.CreateGreaterOrEqualRule(
    new ElementId(BuiltInParameter.WALL_USER_HEIGHT_PARAM),
    minHeight, 1e-6);

var filter = new ElementParameterFilter(rule);

var tallWalls = new FilteredElementCollector(doc)
    .OfClass(typeof(Wall))
    .WherePasses(filter)
    .Cast<Wall>()
    .ToList();
```

## Next

[05_creation.md](05_creation.md) — Creating walls, floors, and columns.
