# 10 – UI: Ribbon, Buttons & Dialogs

## Building a Ribbon in OnStartup

```csharp
public Result OnStartup(UIControlledApplication app)
{
    // Create a custom tab (skip if adding to existing tab)
    app.CreateRibbonTab("MyAddin");

    // Create a panel on that tab
    RibbonPanel panel = app.CreateRibbonPanel("MyAddin", "Tools");

    // ── Push Button ────────────────────────────────────────────────
    string dll = Assembly.GetExecutingAssembly().Location;

    PushButtonData btnData = new PushButtonData(
        "CmdHello",                    // internal name (unique)
        "Hello\nRevit",                // display label (\n = two lines)
        dll,
        "MyAddin.HelloCommand");       // full class name

    btnData.ToolTip     = "Shows a greeting dialog.";
    btnData.LargeImage  = LoadImage("Resources/hello_32.png");  // 32×32 px
    btnData.Image       = LoadImage("Resources/hello_16.png");  // 16×16 px

    PushButton btn = panel.AddItem(btnData) as PushButton;

    // ── Split Button (dropdown of commands) ────────────────────────
    SplitButtonData splitData = new SplitButtonData("SplitTools", "Multi");
    SplitButton split = panel.AddItem(splitData) as SplitButton;
    split.AddPushButton(btnData);
    split.AddPushButton(new PushButtonData("Cmd2", "Command 2", dll, "MyAddin.Cmd2"));

    // ── Pulldown Button ────────────────────────────────────────────
    PulldownButtonData pullData = new PulldownButtonData("PullTools", "More");
    PulldownButton pull = panel.AddItem(pullData) as PulldownButton;
    pull.AddPushButton(btnData);

    // ── Radio Button Group ─────────────────────────────────────────
    RadioButtonGroupData rbgData = new RadioButtonGroupData("ViewMode");
    RadioButtonGroup rbg = panel.AddItem(rbgData) as RadioButtonGroup;
    rbg.AddItem(new ToggleButtonData("Plan", "Plan", dll, "MyAddin.PlanMode"));
    rbg.AddItem(new ToggleButtonData("Section", "Section", dll, "MyAddin.SectionMode"));

    // ── Text Box ───────────────────────────────────────────────────
    TextBoxData tbData = new TextBoxData("SearchBox");
    tbData.PromptText  = "Search…";
    tbData.ShowImageAsButton = true;
    tbData.Image       = LoadImage("Resources/search_16.png");
    TextBox tb = panel.AddItem(tbData) as TextBox;
    tb.EnterPressed += OnSearchEnter;

    // ── Separator + Slide Out ──────────────────────────────────────
    panel.AddSeparator();
    panel.AddSlideOut(); // items below here are hidden until expanded

    return Result.Succeeded;
}

private BitmapImage LoadImage(string relativePath)
{
    Uri uri = new Uri(Path.Combine(
        Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location),
        relativePath));
    return new BitmapImage(uri);
}
```

## Availability — Enable/Disable Buttons Contextually

```csharp
public class WallCommandAvailability : IExternalCommandAvailability
{
    public bool IsCommandAvailable(UIApplication app, CategorySet cats)
    {
        // Enable only when a wall is selected
        UIDocument uiDoc = app.ActiveUIDocument;
        if (uiDoc == null) return false;

        return uiDoc.Selection.GetElementIds()
            .Select(id => uiDoc.Document.GetElement(id))
            .Any(e => e is Wall);
    }
}

// Attach to button
btn.AvailabilityClassName = typeof(WallCommandAvailability).FullName;
```

## TaskDialog

```csharp
// Simple message
TaskDialog.Show("Title", "Message body");

// Richer dialog
TaskDialog td = new TaskDialog("Confirm Delete");
td.MainInstruction = "Delete selected walls?";
td.MainContent     = $"{count} walls will be permanently removed.";
td.CommonButtons   = TaskDialogCommonButtons.Yes | TaskDialogCommonButtons.No;
td.DefaultButton   = TaskDialogResult.No;
td.AddCommandLink(TaskDialogCommandLinkId.CommandLink1, "Delete and export log");

TaskDialogResult res = td.Show();
if (res == TaskDialogResult.Yes || res == TaskDialogResult.CommandLink1)
{
    // proceed
}
```

## WPF Window (Modeless)

```csharp
// In your command
public Result Execute(ExternalCommandData data, ref string msg, ElementSet elems)
{
    var win = new MyWpfWindow(data.Application);
    win.Show(); // modeless — returns immediately
    return Result.Succeeded;
}
```

```xml
<!-- MyWpfWindow.xaml (add to project, Build Action = Page) -->
<Window x:Class="MyAddin.MyWpfWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        Title="My Tool" Height="300" Width="400"
        WindowStartupLocation="CenterScreen">
    <StackPanel Margin="10">
        <TextBox x:Name="InputBox" Margin="0,0,0,5"/>
        <Button Content="Apply" Click="OnApply"/>
    </StackPanel>
</Window>
```

```csharp
// Code-behind
private UIApplication _uiApp;
private ExternalEvent  _event;
private MyHandler      _handler;

public MyWpfWindow(UIApplication uiApp)
{
    InitializeComponent();
    _uiApp   = uiApp;
    _handler = new MyHandler();
    _event   = ExternalEvent.Create(_handler);
}

private void OnApply(object sender, RoutedEventArgs e)
{
    _handler.InputValue = InputBox.Text;
    _event.Raise(); // safe — posts work to Revit's main thread
}
```

## ProgressBar via IProgressMonitor

For long-running operations:

```csharp
using (ProgressMonitor pm = context.GetProgressMonitor())
{
    pm.SetTitle("Processing elements…");
    pm.StartProgress();
    pm.SetMaxProgress(elements.Count);

    foreach (Element e in elements)
    {
        pm.IncrementProgress();
        if (pm.IsCancelled) break;
        // process e
    }

    pm.StopProgress();
}
```

## Context Menus (Right-Click)

```csharp
// In OnStartup
app.AddContextMenuSeparator(ContextMenu.View);
app.AddContextMenuItem(new ContextMenuItemData(
    "My Context Action",
    typeof(MyContextCommand).FullName,
    Assembly.GetExecutingAssembly().Location));
```

## Summary

You now have the full foundation:

1. **Basics** — manifest, `IExternalCommand`, `IExternalApplication`
2. **Documents & Transactions** — open, modify, save models safely
3. **Geometry** — XYZ, curves, transforms, solids
4. **Parameters** — read/write built-in, shared, and project parameters
5. **Creation** — walls, floors, columns, rooms
6. **Filtering & Selection** — fast queries, UI picking
7. **Views & Sheets** — plans, 3D, sheets, annotations, exports
8. **Families** — load, place, edit RFA families
9. **Events & DMU** — react to model changes automatically
10. **UI** — ribbon, dialogs, WPF, external events

See the [samples/](samples/) folder for complete, runnable examples.
