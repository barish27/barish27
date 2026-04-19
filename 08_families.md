# 08 – Families

## Key Concepts

| Term | Meaning |
|------|---------|
| `Family` | The family definition (RFA file loaded into the project) |
| `FamilySymbol` (= type) | A specific configured type within that family |
| `FamilyInstance` | A placed instance of a symbol in the model |

## Loading a Family

```csharp
using (Transaction t = new Transaction(doc, "Load Family"))
{
    t.Start();

    Family fam;
    bool loaded = doc.LoadFamily(@"C:\Families\Structural Column.rfa", out fam);

    if (!loaded)
    {
        // Already loaded — find it
        fam = new FilteredElementCollector(doc)
            .OfClass(typeof(Family))
            .Cast<Family>()
            .FirstOrDefault(f => f.Name == "Structural Column");
    }

    t.Commit();
}
```

### Load with IFamilyLoadOptions (control overwrite)

```csharp
public class OverwriteLoader : IFamilyLoadOptions
{
    public bool OnFamilyFound(bool familyInUse, out bool overwriteParameterValues)
    {
        overwriteParameterValues = true;
        return true; // overwrite
    }
    public bool OnSharedFamilyFound(Family sf, bool familyInUse,
        out FamilySource src, out bool overwrite)
    {
        src = FamilySource.Family;
        overwrite = true;
        return true;
    }
}

doc.LoadFamily(@"C:\Families\Column.rfa", new OverwriteLoader(), out Family fam);
```

## Finding and Activating a Symbol

```csharp
// Get all symbols in a family
ISet<ElementId> symbolIds = fam.GetFamilySymbolIds();
FamilySymbol symbol = doc.GetElement(symbolIds.First()) as FamilySymbol;

// Or query directly
FamilySymbol col = new FilteredElementCollector(doc)
    .OfClass(typeof(FamilySymbol))
    .OfCategory(BuiltInCategory.OST_StructuralColumns)
    .Cast<FamilySymbol>()
    .FirstOrDefault(s => s.Name == "W-Flange" && s.FamilyName == "W-Wide Flange");

// MUST activate before placing
if (!col.IsActive)
{
    using (Transaction t = new Transaction(doc, "Activate"))
    {
        t.Start();
        col.Activate();
        t.Commit();
    }
}
```

## Placing Instances

```csharp
using (Transaction t = new Transaction(doc, "Place Family"))
{
    t.Start();

    // Point-based (columns, furniture, equipment …)
    FamilyInstance inst = doc.Create.NewFamilyInstance(
        new XYZ(5, 5, 0),
        symbol,
        level,
        Autodesk.Revit.DB.Structure.StructuralType.Column);

    // Face-based (light fixtures, wall-mounted items …)
    Reference face = /* picked or computed face reference */;
    FamilyInstance faceInst = doc.Create.NewFamilyInstance(
        face, new XYZ(0.5, 0.5, 0), XYZ.BasisX, symbol);

    // Line-based (beams, railings, ducts …)
    Line beam = Line.CreateBound(new XYZ(0,0,3), new XYZ(10,0,3));
    FamilyInstance beamInst = doc.Create.NewFamilyInstance(
        beam, symbol, level,
        Autodesk.Revit.DB.Structure.StructuralType.Beam);

    t.Commit();
}
```

## Rotating a Placed Instance

```csharp
using (Transaction t = new Transaction(doc, "Rotate"))
{
    t.Start();

    Line axis = Line.CreateUnbound(inst.Location is LocationPoint lp ?
        lp.Point : XYZ.Zero, XYZ.BasisZ);

    ElementTransformUtils.RotateElement(doc, inst.Id, axis, Math.PI / 2); // 90°

    t.Commit();
}
```

## Reading/Writing Type Parameters

```csharp
// Change a type parameter on the symbol (affects ALL instances of that type)
using (Transaction t = new Transaction(doc, "Resize Type"))
{
    t.Start();
    symbol.get_Parameter(BuiltInParameter.FAMILY_LEVEL_PARAM)?.Set(level.Id);
    t.Commit();
}
```

## Editing a Family (in-process)

```csharp
// Open the family for editing
Document famDoc = doc.EditFamily(fam);

// Make changes to famDoc (create reference planes, types, parameters …)
using (Transaction ft = new Transaction(famDoc, "Edit Family"))
{
    ft.Start();
    // … changes …
    ft.Commit();
}

// Load back into the project
famDoc.LoadFamily(doc, new OverwriteLoader());
famDoc.Close(false);
```

## Creating a Family Type Programmatically

```csharp
Document famDoc = /* opened family document */;
FamilyManager fm = famDoc.FamilyManager;

using (Transaction t = new Transaction(famDoc, "New Type"))
{
    t.Start();

    FamilyType newType = fm.NewType("600x600");

    FamilyParameter widthParam = fm.get_Parameter("Width");
    fm.Set(widthParam, UnitUtils.ConvertToInternalUnits(600, UnitTypeId.Millimeters));

    t.Commit();
}
```

## Listing Families in the Project

```csharp
var allFamilies = new FilteredElementCollector(doc)
    .OfClass(typeof(Family))
    .Cast<Family>()
    .OrderBy(f => f.FamilyCategory?.Name)
    .ThenBy(f => f.Name);

foreach (Family f in allFamilies)
{
    int typeCount = f.GetFamilySymbolIds().Count;
    Debug.WriteLine($"{f.FamilyCategory?.Name} | {f.Name} | {typeCount} types");
}
```

## Next

[09_events_updaters.md](09_events_updaters.md) — Events and dynamic model update.
