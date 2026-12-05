# One shared toggle with a dropdown

Date: 2026-12-05. Branch refactor/tree-structure. Step 4.9 of the organisation plan, held there, planned here.

## What the owner sees

Five toggles open a dropdown under them: the add button of a card, the colour swatch of a Color value,
the colour stop of a ramp, the swap button of a prefab slot and the gear of the tempo strip.
They open, close and sit the same way. Only the look of the toggle differs: a text with a plus, a colour, an icon.

## Today

`ToggleButtonPopup` is a `UserControl` that hides a `ToggleButton` and a `Popup`. Every look of the inner toggle
needs a property that passes it through: `Caption`, `ToggleTheme`, `IconKey`, `IconBrush`. The four other pairs
cannot use it: they need a colour as `Background`, an icon as content, a free popup width or an end alignment.
So four views write the pair by hand, about eight lines each, and the add button uses the control.

| Pair | File | Toggle | Popup | Frame |
|---|---|---|---|---|
| Add of a card | `CMiX.UI/Controls/Collection/ListCard.axaml:39` | `ToggleButtonPopup`, theme `ToggleButtonPopupSurface` | width matches the button | `DropdownFrame` |
| Colour swatch | `CMiX.UI/Controls/ColorPicker/SelectorColor.axaml:16` | `popupToggle`, theme `ToggleButtonColor`, `Background` | `colorPickerPopup`, free width | `DropdownFrame` |
| Ramp stop | `CMiX.UI/Themes/ControlThemes/EditorRamp.axaml:61` | `PART_Color`, theme `ToggleButtonColor` | `PART_Popup`, free width | `DropdownFrame` |
| Slot swap | `CMiX.Studio.Avalonia/Views/Lists/ListPrefabSlot.axaml:63` | `swapToggle`, theme `ToggleButtonIconBoxed`, an icon, `IsEnabled` | free width | `DropdownFrame` |
| Tempo gear | `CMiX.Studio.Avalonia/Views/Panels/PanelTempo.axaml:63` | `sourceSettingsToggle`, theme `ToggleButtonIconBoxed`, an icon, `IsVisible`, a tooltip | `PopupAnchoring.Alignment="End"` | `PopupFrame` |

The rules of the pair are shared already: `TogglePopup.Toggle` places the popup `UnderButton`, keeps `IsOpen` and
`IsChecked` in step, adds the class `dropdown`, and `PopupWiringGuardTests` fails on a popup without it.

## The shape without switches

`ToggleButtonPopup` becomes a `ToggleButton`. It owns one `Popup` as its logical child, built by the shared part in
`CMiX.UI/Popups`, and it adds one property: `PopupContent`. The look of the toggle is its own `Theme`, `Content`,
`Background`, `Width`, `IsEnabled`, `ToolTip`: nothing passes through. The per-use options of the popup rules
(`PopupWidth.MatchesButton`, `PopupAnchoring.Alignment`, `PopupTitle.Text`, `PopupClose.*`) are set on the toggle
and the popup binds them.

Pattern: Avalonia `Button.Flyout` and `DropDownButton`. A flyout is attached to the button that opens it, it is not
a part of the button's template. This keeps the three toggle themes as they are.

```csharp
// today
public partial class ToggleButtonPopup : UserControl, ICaptioned
{
    PopupContent, Caption, IconKey, IconBrush, ToggleTheme, ClosesOnPointerAway, PointerAwayDistance
}

// after
public class ToggleButtonPopup : ToggleButton
{
    protected override Type StyleKeyOverride => typeof(ToggleButton);
    public static readonly StyledProperty<Control?> PopupContentProperty = LogicalPanelContent.Register<ToggleButtonPopup>(...);
    public static readonly StyledProperty<string?> IconKeyProperty ...;   // the kind icon of ToggleButtonPopupSurface
    public static readonly StyledProperty<IBrush?> IconBrushProperty ...;
    public ToggleButtonPopup() { _popup = TogglePopup.DropdownOf(this); }  // assigns the field, binds the options
    public void Open() => IsChecked = true;
}
```

```csharp
// CMiX.UI/Popups/TogglePopup.cs, the shared part: the one place that builds the popup of a toggle
public static Popup DropdownOf(ToggleButton toggle)
{
    var frame = new DropdownFrame { Content = new ContentPresenter { [!ContentPresenter.ContentProperty] = toggle[!ToggleButtonPopup.PopupContentProperty] } };
    var popup = new Popup { Child = frame };
    SetToggle(popup, toggle);
    popup[!PopupWidth.MatchesButtonProperty] = toggle[!PopupWidth.MatchesButtonProperty];
    popup[!PopupAnchoring.AlignmentProperty] = toggle[!PopupAnchoring.AlignmentProperty];
    popup[!PopupClose.ClosesOnPointerAwayProperty] = toggle[!PopupClose.ClosesOnPointerAwayProperty];
    popup[!PopupClose.PointerAwayDistanceProperty] = toggle[!PopupClose.PointerAwayDistanceProperty];
    frame[!PopupTitle.TextProperty] = toggle[!PopupTitle.TextProperty];
    ((ISetLogicalParent)popup).SetParent(toggle);
    return popup;
}
```

```xml
<!-- the slot swap, today: 18 lines -->
<Panel x:Name="swapHost" DockPanel.Dock="Left">
    <ToggleButton x:Name="swapToggle" ... Theme="{DynamicResource ToggleButtonIconBoxed}" IsEnabled="...">
        <ui:AppIcon IconKey="Swap" />
    </ToggleButton>
    <Popup ui:TogglePopup.Toggle="{Binding ElementName=swapToggle}">
        <ui:DropdownFrame><ui:ListPickerSearch ... /></ui:DropdownFrame>
    </Popup>
</Panel>

<!-- after: 8 lines -->
<ui:ToggleButtonPopup x:Name="swapToggle" DockPanel.Dock="Left" ... Theme="{DynamicResource ToggleButtonIconBoxed}" IsEnabled="..."
    ui:PopupWidth.MatchesButton="False">
    <ui:AppIcon IconKey="Swap" />
    <ui:ToggleButtonPopup.PopupContent><ui:ListPickerSearch ... /></ui:ToggleButtonPopup.PopupContent>
</ui:ToggleButtonPopup>
```

```xml
<!-- the add button of a card, today -->
<ui:ToggleButtonPopup x:Name="addToggle" Caption="{Binding ...}" ToggleTheme="{StaticResource ToggleButtonPopupSurface}" ... />
<!-- after -->
<ui:ToggleButtonPopup x:Name="addToggle" Content="{Binding ...}" Theme="{StaticResource ToggleButtonPopupSurface}" ... />
```

What changes for the user: nothing. Every pair keeps its toggle theme, its place, its width and its close rule.
The tempo gear moves from `PopupFrame` to `DropdownFrame`: it loses a tip it never shows; its Tab loop comes from
`ui:EditCycle.IsLoop="True"` on `PanelClockSourceSettings`.

## Decisions

| | Decision | Reason |
|---|---|---|
| D1 | The popup is built in code by `TogglePopup.DropdownOf` in `CMiX.UI/Popups`, not in a template | The three toggle themes stay as they are; `PopupWiringGuardTests` allows `new Popup` only under `Popups/` |
| D2 | `Caption` and `ToggleTheme` go; `Content` and `Theme` take their place | A `ToggleButton` has them; a pass-through property is a switch |
| D3 | `IconKey` and `IconBrush` stay on the control | `ToggleButtonPopupSurface` reads them for the kind icon of the add button; the theme reads `TemplateBinding` instead of `$parent[ui:ToggleButtonPopup]` |
| D4 | The width of the popup follows the button by default (`PopupWidth.MatchesButton` true), as today for the add buttons; the four other pairs set it false | Six users keep their look without a change |
| D5 | The popup is a visual child and a logical child of the toggle: the constructor adds it to `LogicalChildren`, and `OnApplyTemplate` adds it to `VisualChildren` (the template apply takes the visual children), as the `Panel` holds it today | A popup that is only a logical child stops the route of its events: a Click or a key in the dropdown no longer reaches the toggle or the window (measured 2026-12-05: today 1, 1, 1 on toggle, host, window; logical child only 0, 0, 0). The tests find the popup with `GetLogicalDescendants().OfType<Popup>()`, and the content finds its resources and DataContext |
| D6 | `StyleKeyOverride` is `ToggleButton` | A `ToggleButtonPopup` with no `Theme` looks like a plain toggle; `Theme` picks the look |
| D7 | The x:Names `popupToggle`, `swapToggle`, `sourceSettingsToggle`, `PART_Color` move onto the `ToggleButtonPopup` | The tests that find a `ToggleButton` by that name keep working; the names of the popups (`colorPickerPopup`, `PART_Popup`) go |
| D8 | A new guard: a `<Popup` with `TogglePopup.Toggle` in a view is a finding | After this plan the pair is written once; the ComboBox and the menus keep their own popups in their themes |
| D9 | The toggle ignores a press and a key that come from inside its popup (`IsInPopup` in the four input overrides), as Avalonia's `ComboBox` does | The popup is a visual child of the toggle now, so an unhandled press or key in the dropdown would bubble to the toggle and close it (measured 2026-12-05) |

`DropdownOf` is a new word. Candidates: `TogglePopup.DropdownOf(toggle)`, `TogglePopup.Attach(toggle)`,
`DropdownPopup.For(toggle)`. The owner picks one before phase 1.

## Phases

### Phase 1: the control

| Step | Cx | Change | Tests |
|---|---|---|---|
| 1.1 | 3 | `TogglePopup.DropdownOf(toggle)` in `CMiX.UI/Popups/TogglePopup.cs`: builds the popup with a `DropdownFrame` and a `ContentPresenter`, sets `Toggle`, binds the per-use options of the toggle to the popup and the title to the frame, makes the popup a logical child of the toggle. `TogglePopup.ClosesOnPointerAway` and `PointerAwayDistance` attached properties go when nothing else uses them: the toggle sets `PopupClose.*` | `TogglePopupTests` (new cases: the popup is a logical child; the width option follows the toggle; the alignment follows; the title reaches the frame) |
| 1.2 | 3 | `ToggleButtonPopup : ToggleButton`: `PopupContent`, `IconKey`, `IconBrush`, `Open()`; the constructor assigns the popup from `DropdownOf`. `Caption`, `ToggleTheme`, `ClosesOnPointerAway`, `PointerAwayDistance` go. `ToggleButtonPopup.axaml` is removed. `ToggleButtonPopupSurface` reads `TemplateBinding IconKey` and `IconBrush`. `ICaptioned` goes from the type; `CaptionContractTests` is checked first | `ToggleButtonPopupTests` (the `Shown` record loses `Toggle`: the button is the toggle), `ToggleButtonWheelTests`, `CornerPixelTests`, `OnStateLookTests`, `OutlineLookTests`, `UniformGridPositionedTests`, `PopupWiringGuardTests` |
| 1.3 | 2 | The six users of today: `ListCard.axaml` (`Content`, `Theme`, `PopupClose.*`), `PanelMainTabs`, `TabLayerEntity`, `TextureSlot`, `Mesh` (two), `Displace`: `Caption` becomes `Content`. `ListCardModifier` forwards `AddClosesOnPointerAway` and `AddPointerAwayDistance` as `PopupClose.*` on the toggle | `ListCardTests`, `ListCardModifierTests`, `ListCardModifierPopupTests`, `SectionEntityModifiersTests`, `ButtonsRemoveLookTests`, `SlotAddContentLookTests`, `PressReleaseTests` (`ShowToggleButtonPopup`): every `FindControl<ToggleButton>("popupToggle")` becomes the `ToggleButtonPopup` itself |

### Phase 2: the four pairs

| Step | Cx | Change | Tests |
|---|---|---|---|
| 2.1 | 2 | `SelectorColor.axaml`: `popupToggle` is a `ToggleButtonPopup` with `Theme="{DynamicResource ToggleButtonColor}"`, `Background`, `PopupWidth.MatchesButton="False"`, the `ColorPickerFull` as `PopupContent`; `colorPickerPopup` and the `Panel` go. The `OnPointerWheelChanged` check of `SelectorColor.axaml.cs` is read first: the popup is a logical child now, not a visual one | `SelectorColorPopupTests`, `SelectorColorWheelTests`, `ContextMenuTests`, `Support/SelectorColorHost`, `PressReleaseTests` (`ShowColorPicker`): the popup is found through the logical descendants of the toggle |
| 2.2 | 3 | `EditorRamp.axaml` (the theme): `PART_Color` is a `ToggleButtonPopup` with the `ColorPickerFull PART_Picker` as `PopupContent`; `PART_Popup` goes. `EditorRamp.cs` finds `PART_Color` as `ToggleButtonPopup`; `PART_Picker` is found through the name scope as today, else through `PopupContent` | `EditorRampTests` (`PART_Popup` lookups become the popup of `PART_Color`; the width 226 and the `dropdown-up` class stay), `PressReleaseTests` (`ShowRamp`) |
| 2.3 | 2 | `ListPrefabSlot.axaml`: `swapToggle` is a `ToggleButtonPopup` with the icon, `PopupWidth.MatchesButton="False"`, the `ListPickerSearch` as `PopupContent`; `swapHost` goes, `DockPanel.Dock="Left"` moves onto the toggle | `ListPrefabSlotSwapToggleTests` (`swapHost` lookups become `swapToggle`), `SwapListUndoTests`, `ButtonDuplicateTests`, `SlotAddContentLookTests`, `PressReleaseTests` (`ShowSlotSwap`) |
| 2.4 | 2 | `PanelTempo.axaml`: `sourceSettingsToggle` is a `ToggleButtonPopup` with `PopupAnchoring.Alignment="End"`, `PopupWidth.MatchesButton="False"`, `PanelClockSourceSettings` as `PopupContent` with `ui:EditCycle.IsLoop="True"`; the `Panel` and the `PopupFrame` go | `PanelTempoSettingsPopupTests` (the surface is found in the popup of the toggle; `BorderPositioned#border` Corners Top stays), `PressReleaseTests` (`ShowTempoSettings`), `EditCycleTests` |

### Phase 3: the rule

| Step | Cx | Change | Tests |
|---|---|---|---|
| 3.1 | 1 | `PopupWiringGuardTests`: a `<Popup` with `TogglePopup.Toggle` in a `.axaml` outside `Themes` is a finding (the scan of today, `Scan_EveryPopupInTheAxaml_IsOpenedWithTogglePopup`, turns into "no popup by hand": the count of popups outside `Themes` is zero). CLAUDE.md, Popups: "A toggle that opens a dropdown is a `ToggleButtonPopup`. Its content is `PopupContent`; the width, the alignment, the title and the close rule are the per-use options set on the toggle." | `PopupWiringGuardTests` |
| 3.2 | 1 | docs/DEVELOPMENT.md: the Toggles table (`ToggleButtonPopup` is a `ToggleButton`), the two sentences at the dropdown section; the organisation plan drops its line of 4.9; this plan is removed when the owner says the live check passed | none |

### Phase 4: the check

| Step | Cx | Change |
|---|---|---|
| 4.1 | 5 | The three suites once |
| 4.2 | 5 | The owner looks at: the add button of a card opens as wide as the button; the colour swatch opens its picker and the swatch shows the colour; a ramp stop opens its picker and the stop keeps its colour; the swap button of a slot is grey when the list is empty and opens the search; the gear of the tempo strip opens at the end of the strip, Tab loops inside it |

## Risks

- `LogicalPanelContent.Register` makes `PopupContent` a logical child of the toggle so its bindings apply in a closed
  tab. The popup child is a `ContentPresenter` that shows the same control: one control, two logical parents is not
  allowed. Step 1.1 shows the content through the presenter only, and the control is a logical child of the popup's
  frame, not of the toggle: the test `PopupContent_LogicalParent` of `ToggleButtonPopupTests` changes with it.
- `EditorRamp` finds `PART_Picker` in the name scope of its template. When the picker sits in `PopupContent`, it is still
  declared in the template, so the name scope holds it. Step 2.2 checks it with `EditorRampTests` before it removes the fallback.
- The `dropdown-up` class: `TogglePopup` does not set it today, `PopupAnchoring` does. Nothing changes there.
