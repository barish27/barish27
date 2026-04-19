# 03 – Geometry

Revit uses **decimal feet** internally for all lengths. 1 foot = 304.8 mm.

```csharp
// Unit conversion helpers (Revit 2021+)
double mm   = UnitUtils.ConvertToInternalUnits(1000, UnitTypeId.Millimeters); // → feet
double feet = UnitUtils.ConvertFromInternalUnits(1.0,  UnitTypeId.Millimeters);
```

## XYZ — Points and Vectors

```csharp
XYZ origin = XYZ.Zero;               // (0, 0, 0)
XYZ p      = new XYZ(10, 5, 3);      // x, y, z in feet
XYZ v      = new XYZ(1, 0, 0);       // direction vector (not normalized)

// Math
XYZ sum    = p + v;
XYZ diff   = p - origin;
double len = diff.GetLength();
XYZ unit   = diff.Normalize();
double dot = v.DotProduct(new XYZ(0, 1, 0));
XYZ cross  = v.CrossProduct(new XYZ(0, 1, 0));
double dist = p.DistanceTo(origin);

// Equality (floating-point safe)
bool equal = p.IsAlmostEqualTo(new XYZ(10, 5, 3), 1e-9);
```

## Curves

All curves are **bounded** (have a start/end) or **unbound**.

```csharp
// Line — two endpoints
Line line = Line.CreateBound(new XYZ(0,0,0), new XYZ(10,0,0));

// Unbound line (infinite, for intersection math)
Line axisX = Line.CreateUnbound(XYZ.Zero, XYZ.BasisX);

// Arc — center, radius, start/end angle (radians)
Arc arc = Arc.Create(new XYZ(5,5,0), 3.0,
    0, Math.PI,          // 0° → 180°
    XYZ.BasisX, XYZ.BasisY);

// NurbSpline through points
IList<XYZ> pts = new List<XYZ> {
    new XYZ(0,0,0), new XYZ(5,3,0), new XYZ(10,0,0) };
NurbSpline spline = NurbSpline.CreateCurve(pts);

// Curve properties
XYZ start  = line.GetEndPoint(0);
XYZ end    = line.GetEndPoint(1);
double len = line.Length;
XYZ mid    = line.Evaluate(0.5, true);  // normalized param → midpoint
```

### Curve Intersection

```csharp
IntersectionResultArray results;
SetComparisonResult res = line1.Intersect(line2, out results);

if (res == SetComparisonResult.Overlap && results != null)
{
    XYZ intersection = results.get_Item(0).XYZPoint;
}
```

## Transform

A `Transform` encodes rotation + translation.

```csharp
Transform t = Transform.CreateTranslation(new XYZ(5, 0, 0));
Transform r = Transform.CreateRotation(XYZ.BasisZ, Math.PI / 4); // 45° around Z

// Compose: first rotate, then translate
Transform combined = t.Multiply(r);

// Apply to a point
XYZ moved = combined.OfPoint(new XYZ(1, 0, 0));

// Apply to a curve
Curve transformed = line.CreateTransformed(combined);
```

## BoundingBoxXYZ

```csharp
BoundingBoxXYZ bb = element.get_BoundingBox(null); // null = model coords
if (bb != null)
{
    XYZ min    = bb.Min;
    XYZ max    = bb.Max;
    XYZ center = (min + max) / 2;
    double width = max.X - min.X;
}

// Bounding box in a specific view
BoundingBoxXYZ bbView = element.get_BoundingBox(view);
```

### BoundingBoxIntersectsFilter (fast spatial query)

```csharp
BoundingBoxXYZ region = new BoundingBoxXYZ();
region.Min = new XYZ(0, 0, 0);
region.Max = new XYZ(30, 30, 10);

var elems = new FilteredElementCollector(doc)
    .WherePasses(new BoundingBoxIntersectsFilter(new Outline(region.Min, region.Max)))
    .ToElements();
```

## Solid Geometry

```csharp
Options geomOpts = new Options
{
    ComputeReferences = true,
    DetailLevel = ViewDetailLevel.Fine
};

GeometryElement geomElem = element.get_Geometry(geomOpts);

foreach (GeometryObject obj in geomElem)
{
    if (obj is Solid solid && solid.Volume > 1e-6)
    {
        foreach (Face face in solid.Faces)
        {
            // PlanarFace, CylindricalFace, RuledFace …
            if (face is PlanarFace pf)
            {
                XYZ normal = pf.FaceNormal;
                double area = pf.Area; // sq feet
            }
        }

        foreach (Edge edge in solid.Edges)
        {
            Curve edgeCurve = edge.AsCurve();
        }
    }

    if (obj is GeometryInstance inst)
    {
        // Family instance geometry — transform into project coordinates
        GeometryElement instGeom = inst.GetInstanceGeometry();
    }
}
```

### Boolean Operations on Solids

```csharp
Solid union      = BooleanOperationsUtils.ExecuteBooleanOperation(
    solidA, solidB, BooleanOperationsType.Union);
Solid intersect  = BooleanOperationsUtils.ExecuteBooleanOperation(
    solidA, solidB, BooleanOperationsType.Intersect);
Solid difference = BooleanOperationsUtils.ExecuteBooleanOperation(
    solidA, solidB, BooleanOperationsType.Difference);
```

### Create Solids from Profiles

```csharp
// Extrusion
CurveLoop profile = new CurveLoop();
profile.Append(Line.CreateBound(new XYZ(0,0,0), new XYZ(10,0,0)));
profile.Append(Line.CreateBound(new XYZ(10,0,0), new XYZ(10,5,0)));
profile.Append(Line.CreateBound(new XYZ(10,5,0), new XYZ(0,5,0)));
profile.Append(Line.CreateBound(new XYZ(0,5,0), new XYZ(0,0,0)));

Solid extrusion = GeometryCreationUtilities.CreateExtrusionGeometry(
    new List<CurveLoop> { profile },
    XYZ.BasisZ,   // direction
    3.0);         // height in feet
```

## Plane

```csharp
Plane hPlane = Plane.CreateByNormalAndOrigin(XYZ.BasisZ, XYZ.Zero); // XY plane
Plane vPlane = Plane.CreateByThreePoints(p1, p2, p3);

// Project a point onto a plane
UV uv;
double dist;
hPlane.Project(point, out uv, out dist);
```

## Next

[04_parameters.md](04_parameters.md) — Reading and writing parameters.
