# 09 – Events & Dynamic Model Updaters

## Application Events

Subscribe in `IExternalApplication.OnStartup`:

```csharp
public Result OnStartup(UIControlledApplication app)
{
    // Document events
    app.ControlledApplication.DocumentOpened       += OnDocOpened;
    app.ControlledApplication.DocumentSaving       += OnDocSaving;
    app.ControlledApplication.DocumentChanged      += OnDocChanged;
    app.ControlledApplication.DocumentSynchronizingWithCentral += OnSync;

    // View events
    app.ViewActivated += OnViewActivated;

    // UI events
    app.Idling += OnIdling; // runs when Revit is idle

    return Result.Succeeded;
}

public Result OnShutdown(UIControlledApplication app)
{
    app.ControlledApplication.DocumentOpened  -= OnDocOpened;
    app.ControlledApplication.DocumentChanged -= OnDocChanged;
    // … unsubscribe all
    return Result.Succeeded;
}
```

### DocumentChanged — react to model edits

```csharp
private void OnDocChanged(object sender, DocumentChangedEventArgs e)
{
    ICollection<ElementId> added    = e.GetAddedElementIds();
    ICollection<ElementId> deleted  = e.GetDeletedElementIds();
    ICollection<ElementId> modified = e.GetModifiedElementIds();

    // DocumentChanged fires OUTSIDE a transaction — read-only here
    foreach (ElementId id in added)
    {
        Element elem = e.GetDocument().GetElement(id);
        Debug.WriteLine($"Added: {elem?.GetType().Name} {id}");
    }
}
```

### DocumentSaving — validate before save

```csharp
private void OnDocSaving(object sender, DocumentSavingEventArgs e)
{
    // e.Cancel() — stop the save
    // Read-only; cannot modify the model here
    Document doc = (Document)sender;
    int wallCount = new FilteredElementCollector(doc)
        .OfClass(typeof(Wall))
        .GetElementCount();

    if (wallCount == 0)
    {
        e.Cancel();
        TaskDialog.Show("Warning", "No walls found — save cancelled.");
    }
}
```

### Idling — perform deferred work on the main thread

```csharp
private Queue<Action<UIApplication>> _pendingWork = new Queue<Action<UIApplication>>();

private void OnIdling(object sender, IdlingEventArgs e)
{
    UIApplication uiApp = (UIApplication)sender;

    if (_pendingWork.Count > 0)
    {
        Action<UIApplication> work = _pendingWork.Dequeue();
        work(uiApp);
    }

    // Keep firing while work remains
    if (_pendingWork.Count > 0)
        e.SetRaiseWithoutDelay();
}
```

## IUpdater — Dynamic Model Update (DMU)

DMU lets your code run automatically whenever specific elements are modified, **inside the same transaction**.

### Step 1 — Implement IUpdater

```csharp
public class WallHeightUpdater : IUpdater
{
    private static readonly UpdaterId _updaterId = new UpdaterId(
        new AddInId(new Guid("YOUR-ADDIN-GUID")),
        new Guid("YOUR-UPDATER-GUID"));

    public void Execute(UpdaterData data)
    {
        Document doc = data.GetDocument();

        foreach (ElementId id in data.GetModifiedElementIds()
            .Concat(data.GetAddedElementIds()))
        {
            Wall wall = doc.GetElement(id) as Wall;
            if (wall == null) continue;

            // Example: enforce minimum wall height of 3 m
            Parameter h = wall.get_Parameter(BuiltInParameter.WALL_USER_HEIGHT_PARAM);
            double min = UnitUtils.ConvertToInternalUnits(3000, UnitTypeId.Millimeters);
            if (h != null && !h.IsReadOnly && h.AsDouble() < min)
                h.Set(min);
        }
    }

    public UpdaterId GetUpdaterId() => _updaterId;
    public ChangePriority GetChangePriority() => ChangePriority.Structure;
    public string GetUpdaterName() => "Wall Height Enforcer";
    public string GetAdditionalInformation() => "Enforces min wall height of 3 m";
}
```

### Step 2 — Register in OnStartup

```csharp
public Result OnStartup(UIControlledApplication app)
{
    var updater = new WallHeightUpdater();
    UpdaterRegistry.RegisterUpdater(updater, isOptional: true);

    // Trigger when walls are added or modified
    ElementClassFilter wallFilter = new ElementClassFilter(typeof(Wall));
    UpdaterRegistry.AddTrigger(
        updater.GetUpdaterId(),
        wallFilter,
        Element.GetChangeTypeElementAddition());
    UpdaterRegistry.AddTrigger(
        updater.GetUpdaterId(),
        wallFilter,
        Element.GetChangeTypeAny());

    return Result.Succeeded;
}
```

### Step 3 — Unregister in OnShutdown

```csharp
public Result OnShutdown(UIControlledApplication app)
{
    UpdaterRegistry.UnregisterUpdater(updater.GetUpdaterId());
    return Result.Succeeded;
}
```

### Change Types

```csharp
Element.GetChangeTypeAny()             // any change to the element
Element.GetChangeTypeElementAddition() // element added
Element.GetChangeTypeElementDeletion() // element deleted
Element.GetChangeTypeGeometry()        // geometry changed
Element.GetChangeTypeParameter(new ElementId(BuiltInParameter.WALL_USER_HEIGHT_PARAM))
```

## External Events (Thread-safe Revit Access)

Use when you need to modify the model from a non-Revit thread (e.g. a WPF window).

```csharp
// Step 1 — implement IExternalEventHandler
public class CreateWallHandler : IExternalEventHandler
{
    public Line WallLine { get; set; }

    public void Execute(UIApplication app)
    {
        Document doc = app.ActiveUIDocument.Document;
        using (Transaction t = new Transaction(doc, "Create Wall"))
        {
            t.Start();
            Wall.Create(doc, WallLine, /* ... */ );
            t.Commit();
        }
    }

    public string GetName() => "CreateWallHandler";
}

// Step 2 — create and raise from your UI thread
var handler = new CreateWallHandler();
ExternalEvent exEvent = ExternalEvent.Create(handler);

// In your WPF button click:
handler.WallLine = Line.CreateBound(new XYZ(0,0,0), new XYZ(10,0,0));
exEvent.Raise(); // queues execution for next Revit idle cycle
```

## Next

[10_ui_ribbon.md](10_ui_ribbon.md) — Building a custom ribbon tab with buttons and dialogs.
