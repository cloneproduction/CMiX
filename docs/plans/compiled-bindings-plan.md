# Plan: The build finds a wrong name in a view, and three small binding fixes

## Purpose

An operator at Dataland clicks a Text during a show. Today the project then counts as changed, and Undo gets an empty step.
This plan corrects that. It also makes the build stop on a wrong name in a view. Today such a name gives an empty field, and
the operator finds it.

It comes from the audit of the bindings (findings 1 to 4), 2026-12-28.

Status: done on 2026-12-28. The seven steps are committed.

## What was tried

Each claim was run on 2026-12-28 in a scratch copy of commit `8f60ce2d2`. The trials are not in the repository.

| Claim | Proof |
|---|---|
| A click on a new Text writes `#FFFFFFFF` over `#ffffffff`, with one undo step. | A run: undo goes from 0 to 1, and the saved project differs. |
| With step 1, nothing is written. | The same run: undo stays 0. 219 items inspected two times keep the same project. |
| Each new row of a filled tree gives false warnings. | A run: 28 lines. With step 3: 0. |
| The three fixes break no test that they touch. | 552 UI tests and 2094 Studio tests pass. |
| The build check can be on for the whole Studio, with a mark on 82 of the 266 views. | A build with 0 errors. |
| No view breaks when it runs with the check on. | The Studio suite: 5026 pass, 3 fail. The 3 are name rules that my trial code broke. |
| A wrong name stops the build. | `{Binding Skeww}` in the `Wave` view gives an error with its file and its line. |

## Decision on the design

**The color box.** The box compares texts, so `White` and `#FFFFFFFF` are different for it. After step 1 it holds the text, and it
writes only when the color is different. The default color of a Text stays as it is: it needs no change.

**The build check.** It is on for the Studio, and a view that is not ready carries `x:CompileBindings="False"`. A new view gets the
check by itself. The mark is in the view, so no list needs maintenance. A search of the mark gives the views that are left.

Pattern: compiled bindings. Reference: https://docs.avaloniaui.net/docs/data-binding/compiled-bindings ("Disabling compiled bindings is
not recommended"). They are the default from Avalonia 12, so this also prepares that update.

## Names

| Name | Change | Reason |
|---|---|---|
| `SelectorColor.Hex` | New property | The color as text. The word is in `HexToBrushConverter`. Other candidates: `ColorText`, `HexText`. |
| `SelectorColor.SelectedColor` | Keeps its name | The popup, the wheel and the paste use it. |
| `HexToColorConverter`, key `HexToColor` | Removed | The color box was its only user. |
| `BindingIntegrityTests` | Keeps its name, gets one test | It already looks for these warnings, but in an empty project. |
| Prefixes `CoreRendering`, `CoreTransformation`, `CoreAssets`, `CoreMesh` | New, in AXAML only | Four namespaces of CMiX.Core have no prefix yet. The form is the one of `CoreModulation`. |

## Phase 1: The three fixes

### Step 1. The color box (complexity 3)

```xml
<!-- before -->
SelectedColor="{Binding Value, Converter={StaticResource HexToColor}, Mode=TwoWay}"
<!-- after -->
Hex="{Binding Value}"
```

```csharp
// new, in SelectorColor
private void WriteHex()
{
    if (Color.TryParse(Hex, out var color) && color == SelectedColor)
        return;

    SetCurrentValue(HexProperty, ValueText.Format(SelectedColor));
}
```

The picker in the popup binds to `SelectedColor` of the box. A text that is no color leaves the last color in the box, and nothing
is written. **The next pick** writes the new color, as today.

Tests: a box with `#ffffffff`, `#FFFFFF`, `White` and `#80ff0000` writes nothing, also at the second show. A pick, a paste and a step
of the wheel write one time. A click on a Text gives no undo step and no change to save. A text that is no color, then a pick,
writes the pick.

### Step 2. The limits of a number field (complexity 1)

```csharp
// before
AvaloniaProperty.Register<DragValue, double>(nameof(Maximum), 10000.0, defaultBindingMode: BindingMode.TwoWay);
// after: the same for Minimum, SmallChange and LargeChange
AvaloniaProperty.Register<DragValue, double>(nameof(Maximum), 10000.0);
```

The four `Mode=OneWay` in `EditorInteger2` and `SettingsAutoSave` are then not needed. They go.

Test: a change of each limit in the control does not write the source.

### Step 3. The rows of the tree (complexity 2)

```csharp
// before
var control = new EntryTree();
// after: the row does not read the data of its panel before it gets its own
var control = new EntryTree { DataContext = null };
```

Test: the main window with a filled project gives no warning of a wrong name. It fails without the fix.

## Phase 2: The build check

### Step 4. The types of the filters (complexity 2)

The 67 views of `Views/Texturing/Filters` name their type. Nothing changes when they run.

```xml
<!-- before -->
<ViewsTexturing:PanelFilter x:Class="CMiX.Studio.Avalonia.Views.Wave" ...>
<!-- after -->
<ViewsTexturing:PanelFilter x:Class="CMiX.Studio.Avalonia.Views.Wave" ...
    xmlns:Filters="clr-namespace:CMiX.Core.Texturing.Filters;assembly=CMiX.Core"
    x:DataType="Filters:Wave">
```

### Step 5. The types of the other simple views (complexity 2)

The same for 75 views: the sources, the modifiers, the modulators, the entities, the lights, the cameras and others.

### Step 6. The check is on (complexity 3)

```xml
<!-- before, CMiX.Studio.Avalonia.csproj -->
<AvaloniaUseCompiledBindingsByDefault>false</AvaloniaUseCompiledBindingsByDefault>
<!-- after -->
<AvaloniaUseCompiledBindingsByDefault>true</AvaloniaUseCompiledBindingsByDefault>
```

- The 82 views that are left get `x:CompileBindings="False"`.
- The 11 views that have `x:CompileBindings="True"` lose it: it is now the default.
- `Transform2D` keeps the mark. It also shows a `TransformTexture`, which has another type (finding 6, later).

Test: a wrong name in one filter view stops the build. The step tries it and takes it back.

### Step 7. The working rule (complexity 1)

`CLAUDE.md`, "Names in XAML", before:

> Names in XAML: a binding to a wrong name gives no error. The tests `CommandBindingTests` and `RepositoryBindingTests` catch some
> of them. Add a test for each new binding to a command.

After:

> Names in XAML: a view names its type with `x:DataType`, and a binding to a wrong name stops the build. A view with
> `x:CompileBindings="False"`, and CMiX.UI, give no error: add a test for each new binding to a command there. Do not add the mark
> to a new view.

## What the owner checks in the Studio

1. Open a saved project, click a Text: Undo stays grey.
2. Pick a color in the popup, step it with Ctrl and the wheel, paste one, then Undo each.
3. Drag the number fields of a filter to their limits.
4. Add, move and remove layers in the tree.
5. Open some filters and modulators: each field shows its value.

## What stays for later

- The 82 marked views. Each one is a small step of its own, when a task touches it.
- CMiX.UI: the check was not tried there.
- Findings 5 and 6: the slider that cuts a value, and the view with two transforms.

## Tests at the end

Each step runs its own tests (tier 1). No suite runs at the end: the owner asked for the relevant tests only.

No saved file, no preset and no message changes. `SyncProtocol.Version` stays.
