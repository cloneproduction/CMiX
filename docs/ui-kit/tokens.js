/* Made by tools/Update-Tokens.ps1 from CMiX.UI/Themes. Do not edit. */
window.CMIX_TOKENS = {
    "groups":  [
                   {
                       "id":  "0.1",
                       "name":  "Colors",
                       "source":  "CMiX.UI/Themes/Tokens/Colors.axaml",
                       "tokens":  [
                                      {
                                          "name":  "Shade",
                                          "type":  "Color",
                                          "raw":  "#FF000000",
                                          "css":  "#000000",
                                          "note":  "The black of a shadow and of a shade that darkens the surface under it."
                                      },
                                      {
                                          "name":  "CategoryComposable",
                                          "type":  "Color",
                                          "raw":  "#FFDC89D5",
                                          "css":  "#DC89D5",
                                          "note":  "The colors of the kinds of entry in the project tree, one for each TreeCategory. A composable takes a hue by its depth of nesting from a wheel of six (CategoryComposable0 to 5, 60 degrees apart), so a container and the containers in it never share a hue. The other kinds keep their own colour inside any container. CategoryComposable is the first hue of the wheel, for the places that ask for the kind by name. The tree reads them by the name Category + kind, and shows them as tones over the panel background."
                                      },
                                      {
                                          "name":  "CategoryComposable0",
                                          "type":  "Color",
                                          "raw":  "#FFDC89D5",
                                          "css":  "#DC89D5",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "CategoryComposable1",
                                          "type":  "Color",
                                          "raw":  "#FFF68675",
                                          "css":  "#F68675",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "CategoryComposable2",
                                          "type":  "Color",
                                          "raw":  "#FFCDA629",
                                          "css":  "#CDA629",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "CategoryComposable3",
                                          "type":  "Color",
                                          "raw":  "#FF62C37A",
                                          "css":  "#62C37A",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "CategoryComposable4",
                                          "type":  "Color",
                                          "raw":  "#FF00C0D7",
                                          "css":  "#00C0D7",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "CategoryComposable5",
                                          "type":  "Color",
                                          "raw":  "#FF8AA6FE",
                                          "css":  "#8AA6FE",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "CategoryEntity",
                                          "type":  "Color",
                                          "raw":  "#FFF275A0",
                                          "css":  "#F275A0",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "CategoryCamera",
                                          "type":  "Color",
                                          "raw":  "#FFF87B5C",
                                          "css":  "#F87B5C",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "CategoryLight",
                                          "type":  "Color",
                                          "raw":  "#FFE3CC36",
                                          "css":  "#E3CC36",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "CategoryTexture",
                                          "type":  "Color",
                                          "raw":  "#FF73BB43",
                                          "css":  "#73BB43",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "CategoryFilter",
                                          "type":  "Color",
                                          "raw":  "#FF2DC5A6",
                                          "css":  "#2DC5A6",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "CategoryModifier",
                                          "type":  "Color",
                                          "raw":  "#FF22B5E1",
                                          "css":  "#22B5E1",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "CategoryModulator",
                                          "type":  "Color",
                                          "raw":  "#FFAD8DFD",
                                          "css":  "#AD8DFD",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "Modulator",
                                          "type":  "StaticResource",
                                          "raw":  "CategoryModulator",
                                          "css":  "var(--CategoryModulator)",
                                          "note":  "The dot of a bound modulator. ThemeBrushes derives ModulatorHighlight from it."
                                      },
                                      {
                                          "name":  "WarningMuted",
                                          "type":  "Color",
                                          "raw":  "#FFB4685C",
                                          "css":  "#B4685C",
                                          "note":  "A muted warning tone, not a full red: the frame of a target that refuses a drop, the mark of a conflict. It is not StatusWarning, the line of a tooltip."
                                      },
                                      {
                                          "name":  "Text",
                                          "type":  "Color",
                                          "raw":  "#FFE6E6E6",
                                          "css":  "#E6E6E6",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "ActiveText",
                                          "type":  "Color",
                                          "raw":  "#FFFFFFFF",
                                          "css":  "#FFFFFF",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "Red",
                                          "type":  "Color",
                                          "raw":  "#FFE06C6C",
                                          "css":  "#E06C6C",
                                          "note":  "Plain colors with no role: the red, green and blue channels of a color, as the curves of ColorCurves."
                                      },
                                      {
                                          "name":  "Green",
                                          "type":  "Color",
                                          "raw":  "#FF6CC27A",
                                          "css":  "#6CC27A",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "Blue",
                                          "type":  "Color",
                                          "raw":  "#FF6C9CE0",
                                          "css":  "#6C9CE0",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "EntryRestBand",
                                          "type":  "Color",
                                          "raw":  "#0DFFFFFF",
                                          "css":  "#FFFFFF0D",
                                          "note":  "The entries of the tree, the lists, the menus and the cards. An entry is a white band with alpha over its surface."
                                      },
                                      {
                                          "name":  "EntryHover",
                                          "type":  "Color",
                                          "raw":  "#17FFFFFF",
                                          "css":  "#FFFFFF17",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "EntrySelected",
                                          "type":  "Color",
                                          "raw":  "#1FFFFFFF",
                                          "css":  "#FFFFFF1F",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "EntrySelectedHover",
                                          "type":  "Color",
                                          "raw":  "#29FFFFFF",
                                          "css":  "#FFFFFF29",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "TreeEntryDragged",
                                          "type":  "Color",
                                          "raw":  "#FF424242",
                                          "css":  "#424242",
                                          "note":  "The tree. An opaque surface is white at a strength over SurfaceSide. A band is white with alpha over what is under it."
                                      },
                                      {
                                          "name":  "TreeEntryDimmedBand",
                                          "type":  "Color",
                                          "raw":  "#05FFFFFF",
                                          "css":  "#FFFFFF05",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "TreeCardDropTarget",
                                          "type":  "Color",
                                          "raw":  "#FF292929",
                                          "css":  "#292929",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "SurfaceWindow",
                                          "type":  "Color",
                                          "raw":  "#FF161616",
                                          "css":  "#161616",
                                          "note":  "The values of Blender Dark Pro: editor_border, space.back, panel_back, wcol_tool.inner, wcol_text.inner, wcol_menu_back.inner, wcol_regular.outline, wcol_num.outline, wcol_menu_back.outline, panel_outline, panel_sub_back, wcol_regular.text, wcol_numslider.item."
                                      },
                                      {
                                          "name":  "SurfaceSide",
                                          "type":  "Color",
                                          "raw":  "#FF1E1E1E",
                                          "css":  "#1E1E1E",
                                          "note":  "The surface of a side panel and of the project tree. The palette of the entries mixes against it."
                                      },
                                      {
                                          "name":  "SurfacePanel",
                                          "type":  "Color",
                                          "raw":  "#FF1E1E1E",
                                          "css":  "#1E1E1E",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "SurfaceCard",
                                          "type":  "Color",
                                          "raw":  "#FF282828",
                                          "css":  "#282828",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "SurfaceToolbar",
                                          "type":  "Color",
                                          "raw":  "#FF282828",
                                          "css":  "#282828",
                                          "note":  "The fill of a toolbar: the toolbar of the project tree and a hint strip."
                                      },
                                      {
                                          "name":  "SurfaceRaised",
                                          "type":  "Color",
                                          "raw":  "#FF303030",
                                          "css":  "#303030",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "SurfaceInput",
                                          "type":  "Color",
                                          "raw":  "#FF1D1D1D",
                                          "css":  "#1D1D1D",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "SurfacePopup",
                                          "type":  "Color",
                                          "raw":  "#FF181818",
                                          "css":  "#181818",
                                          "note":  "The background of every popup: the card of a tooltip, the Add panel, a menu, a flyout and a drop down. Its outline is OutlinePopup."
                                      },
                                      {
                                          "name":  "SurfaceSubBand",
                                          "type":  "Color",
                                          "raw":  "#18000000",
                                          "css":  "#00000018",
                                          "note":  "The band of a panel inside a panel: the body of an expander and the fill of a list, a black with alpha over the surface."
                                      },
                                      {
                                          "name":  "SurfaceOn",
                                          "type":  "Color",
                                          "raw":  "#FF555555",
                                          "css":  "#555555",
                                          "note":  "The fill of a control that is on: a toggle, a checked button, a checked radio, a selected joined choice of a list."
                                      },
                                      {
                                          "name":  "SurfaceOpen",
                                          "type":  "Color",
                                          "raw":  "#FF555555",
                                          "css":  "#555555",
                                          "note":  "The fill of an open drop down and of an open menu title."
                                      },
                                      {
                                          "name":  "SurfaceSelected",
                                          "type":  "StaticResource",
                                          "raw":  "EntrySelected",
                                          "css":  "var(--EntrySelected)",
                                          "note":  "The fill of a selected entry of a list: the band of a selected entry."
                                      },
                                      {
                                          "name":  "OutlineWidget",
                                          "type":  "Color",
                                          "raw":  "#FF3D3D3D",
                                          "css":  "#3D3D3D",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "OutlineInput",
                                          "type":  "Color",
                                          "raw":  "#FF353535",
                                          "css":  "#353535",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "OutlinePopup",
                                          "type":  "Color",
                                          "raw":  "#FF3A3A3A",
                                          "css":  "#3A3A3A",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "OutlineTooltip",
                                          "type":  "Color",
                                          "raw":  "#FF242424",
                                          "css":  "#242424",
                                          "note":  "The outline of the card of a tooltip (Blender wcol_tooltip.outline)."
                                      },
                                      {
                                          "name":  "OutlinePanel",
                                          "type":  "Color",
                                          "raw":  "#11FFFFFF",
                                          "css":  "#FFFFFF11",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "OutlineActive",
                                          "type":  "Color",
                                          "raw":  "#73FFFFFF",
                                          "css":  "#FFFFFF73",
                                          "note":  "The frame of the thing the user acts on: the cursor entry of the tree, the active area."
                                      },
                                      {
                                          "name":  "OutlineHover",
                                          "type":  "Color",
                                          "raw":  "#26FFFFFF",
                                          "css":  "#FFFFFF26",
                                          "note":  "The frame of the area under the pointer."
                                      },
                                      {
                                          "name":  "Separator",
                                          "type":  "Color",
                                          "raw":  "#FF414141",
                                          "css":  "#414141",
                                          "note":  "The line that separates two areas."
                                      },
                                      {
                                          "name":  "TextQuiet",
                                          "type":  "Color",
                                          "raw":  "#FFCCCCCC",
                                          "css":  "#CCCCCC",
                                          "note":  "The text of an entry of the tree at rest: a step under Text, so the white of the cursor entry and of the selected entry stands out."
                                      },
                                      {
                                          "name":  "TextMuted",
                                          "type":  "Color",
                                          "raw":  "#FF989898",
                                          "css":  "#989898",
                                          "note":  "The text of a shortcut in a tooltip, a menu and a key cap. It has a contrast of 4.5:1 or more on SurfacePopup (WCAG AA)."
                                      },
                                      {
                                          "name":  "TextOn",
                                          "type":  "StaticResource",
                                          "raw":  "ActiveText",
                                          "css":  "var(--ActiveText)",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "IconMuted",
                                          "type":  "Color",
                                          "raw":  "#FF808080",
                                          "css":  "#808080",
                                          "note":  "A Category icon in a muted entry or card, a dimmed icon of the tree and the dot of a pending sync."
                                      },
                                      {
                                          "name":  "Accent",
                                          "type":  "Color",
                                          "raw":  "#FF5680C2",
                                          "css":  "#5680C2",
                                          "note":  "The one accent: the lines, such as the drop line."
                                      },
                                      {
                                          "name":  "AccentMuted",
                                          "type":  "Color",
                                          "raw":  "#FF4d6490",
                                          "css":  "#4D6490",
                                          "note":  "The fill of a checked check box. A control that is on reads SurfaceOn, a selected entry SurfaceSelected."
                                      },
                                      {
                                          "name":  "StatusDanger",
                                          "type":  "Color",
                                          "raw":  "#FFE97871",
                                          "css":  "#E97871",
                                          "note":  "The text of an entry of a menu that takes something away, such as Delete."
                                      },
                                      {
                                          "name":  "StatusWarning",
                                          "type":  "Color",
                                          "raw":  "#FFE2A355",
                                          "css":  "#E2A355",
                                          "note":  "The line of a tooltip that says why a control is disabled."
                                      },
                                      {
                                          "name":  "StatusSuccess",
                                          "type":  "Color",
                                          "raw":  "#FF6FC082",
                                          "css":  "#6FC082",
                                          "note":  "A good status, such as a connection that is up. With StatusDanger (a bad status) and StatusWarning (a status that needs attention), it is one of the three status colors. It has a contrast of 3:1 or more on every panel."
                                      },
                                      {
                                          "name":  "SoloOn",
                                          "type":  "StaticResource",
                                          "raw":  "StatusWarning",
                                          "css":  "var(--StatusWarning)",
                                          "note":  "The fill of a solo toggle that is on: a solo is a state that needs attention, so it has the warning color."
                                      },
                                      {
                                          "name":  "SliderFill",
                                          "type":  "Color",
                                          "raw":  "#FF555555",
                                          "css":  "#555555",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "CheckerLight",
                                          "type":  "Color",
                                          "raw":  "#FF2B2B2B",
                                          "css":  "#2B2B2B",
                                          "note":  "The two squares of the checkerboard behind a transparent image."
                                      },
                                      {
                                          "name":  "CheckerDark",
                                          "type":  "Color",
                                          "raw":  "#FF0F0F0F",
                                          "css":  "#0F0F0F",
                                          "note":  ""
                                      }
                                  ]
                   },
                   {
                       "id":  "0.2",
                       "name":  "Brushes",
                       "source":  "CMiX.UI/Themes/Tokens/Brushes.axaml",
                       "tokens":  [
                                      {
                                          "name":  "ShadeBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource Shade}, Opacity 0.2",
                                          "css":  "color-mix(in srgb, var(--Shade) 20%, transparent)",
                                          "note":  "The shade of the track of a scroll bar."
                                      },
                                      {
                                          "name":  "AccentBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource Accent}",
                                          "css":  "var(--Accent)",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "ModulatorBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource CategoryModulator}",
                                          "css":  "var(--CategoryModulator)",
                                          "note":  "The dot of the modulator assign button. ThemeBrushes derives ModulatorHighlightBrush."
                                      },
                                      {
                                          "name":  "CategoryEntityBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource CategoryEntity}",
                                          "css":  "var(--CategoryEntity)",
                                          "note":  "The kind colours of the list groups and the selected cards of the inspector."
                                      },
                                      {
                                          "name":  "CategoryCameraBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource CategoryCamera}",
                                          "css":  "var(--CategoryCamera)",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "CategoryLightBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource CategoryLight}",
                                          "css":  "var(--CategoryLight)",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "CategoryTextureBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource CategoryTexture}",
                                          "css":  "var(--CategoryTexture)",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "CategoryFilterBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource CategoryFilter}",
                                          "css":  "var(--CategoryFilter)",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "CategoryModifierBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource CategoryModifier}",
                                          "css":  "var(--CategoryModifier)",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "IconMutedBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource IconMuted}",
                                          "css":  "var(--IconMuted)",
                                          "note":  "A Category icon in a muted entry or card."
                                      },
                                      {
                                          "name":  "EntryRestBandBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource EntryRestBand}",
                                          "css":  "var(--EntryRestBand)",
                                          "note":  "The entries of the tree, the lists, the menus and the cards. EntryHoverBrush is with the state brushes."
                                      },
                                      {
                                          "name":  "EntrySelectedBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource EntrySelected}",
                                          "css":  "var(--EntrySelected)",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "EntrySelectedHoverBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource EntrySelectedHover}",
                                          "css":  "var(--EntrySelectedHover)",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "TreeEntryDraggedBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource TreeEntryDragged}",
                                          "css":  "var(--TreeEntryDragged)",
                                          "note":  "The tree."
                                      },
                                      {
                                          "name":  "TreeEntryDimmedBandBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource TreeEntryDimmedBand}",
                                          "css":  "var(--TreeEntryDimmedBand)",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "TreeCardDropTargetBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource TreeCardDropTarget}",
                                          "css":  "var(--TreeCardDropTarget)",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "EntryHoverBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource EntryHover}",
                                          "css":  "var(--EntryHover)",
                                          "note":  "The states of the controls. Surface controls (buttons, toggles, combo boxes) read SurfaceRaisedBrush at rest, SurfaceRaisedHoverBrush under the pointer and SurfaceRaisedPressedBrush while pressed. A value, a slider and a text box read SurfaceInputBrush and its Hover and Pressed brushes in the same way. ThemeBrushes derives the hover and pressed brushes of every role with HoverRules. The on state is SurfaceOnBrush, under the pointer too, with ActiveForegroundBrush text. Entries (the tree, list items, menu items, tabs): transparent, then EntryHover under the pointer, a white band with alpha."
                                      },
                                      {
                                          "name":  "WarningMutedBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource WarningMuted}",
                                          "css":  "var(--WarningMuted)",
                                          "note":  "A muted warning: the frame of a target that refuses a drop, the mark of a conflict."
                                      },
                                      {
                                          "name":  "ForegroundBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource Text}",
                                          "css":  "var(--Text)",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "ActiveForegroundBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource ActiveText}",
                                          "css":  "var(--ActiveText)",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "CheckerLightBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource CheckerLight}",
                                          "css":  "var(--CheckerLight)",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "CheckerDarkBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource CheckerDark}",
                                          "css":  "var(--CheckerDark)",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "ShortcutTextHoverBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource TextQuiet}",
                                          "css":  "var(--TextQuiet)",
                                          "note":  "The text of a shortcut on a hovered or selected menu entry (EntryHoverBrush)."
                                      },
                                      {
                                          "name":  "SurfaceWindowBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource SurfaceWindow}",
                                          "css":  "var(--SurfaceWindow)",
                                          "note":  "The roles of the theme. A style and a view read a role, never a grey."
                                      },
                                      {
                                          "name":  "SurfaceSideBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource SurfaceSide}",
                                          "css":  "var(--SurfaceSide)",
                                          "note":  "The surface of a side panel, the background of the project tree and the outline of a count."
                                      },
                                      {
                                          "name":  "SurfacePanelBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource SurfacePanel}",
                                          "css":  "var(--SurfacePanel)",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "SurfaceCardBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource SurfaceCard}",
                                          "css":  "var(--SurfaceCard)",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "SurfaceToolbarBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource SurfaceToolbar}",
                                          "css":  "var(--SurfaceToolbar)",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "SurfaceRaisedBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource SurfaceRaised}",
                                          "css":  "var(--SurfaceRaised)",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "SurfaceInputBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource SurfaceInput}",
                                          "css":  "var(--SurfaceInput)",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "SurfacePopupBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource SurfacePopup}",
                                          "css":  "var(--SurfacePopup)",
                                          "note":  "The background of every popup, flyout, drop down and context menu. PopupFrame and DropdownFrame read it."
                                      },
                                      {
                                          "name":  "SurfaceSubBandBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource SurfaceSubBand}",
                                          "css":  "var(--SurfaceSubBand)",
                                          "note":  "The band of a panel inside a panel: the body of an expander and the fill of a list."
                                      },
                                      {
                                          "name":  "SurfaceOnBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource SurfaceOn}",
                                          "css":  "var(--SurfaceOn)",
                                          "note":  "The on states. An on control keeps its fill under the pointer, so these roles have no hover brush."
                                      },
                                      {
                                          "name":  "SurfaceOpenBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource SurfaceOpen}",
                                          "css":  "var(--SurfaceOpen)",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "SurfaceSelectedBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource SurfaceSelected}",
                                          "css":  "var(--SurfaceSelected)",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "OutlineWidgetBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource OutlineWidget}",
                                          "css":  "var(--OutlineWidget)",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "OutlineInputBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource OutlineInput}",
                                          "css":  "var(--OutlineInput)",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "OutlinePopupBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource OutlinePopup}",
                                          "css":  "var(--OutlinePopup)",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "OutlineTooltipBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource OutlineTooltip}",
                                          "css":  "var(--OutlineTooltip)",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "OutlinePanelBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource OutlinePanel}",
                                          "css":  "var(--OutlinePanel)",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "OutlineActiveBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource OutlineActive}",
                                          "css":  "var(--OutlineActive)",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "OutlineHoverBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource OutlineHover}",
                                          "css":  "var(--OutlineHover)",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "SeparatorBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource Separator}",
                                          "css":  "var(--Separator)",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "TextBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource Text}",
                                          "css":  "var(--Text)",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "TextQuietBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource TextQuiet}",
                                          "css":  "var(--TextQuiet)",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "TextMutedBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource TextMuted}",
                                          "css":  "var(--TextMuted)",
                                          "note":  "The text of a shortcut, the words of a hint strip and quiet text on a popup, such as the title of a menu."
                                      },
                                      {
                                          "name":  "TextOnBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource TextOn}",
                                          "css":  "var(--TextOn)",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "RedBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource Red}",
                                          "css":  "var(--Red)",
                                          "note":  "The red, green and blue channels of a color."
                                      },
                                      {
                                          "name":  "GreenBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource Green}",
                                          "css":  "var(--Green)",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "BlueBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource Blue}",
                                          "css":  "var(--Blue)",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "AccentMutedBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource AccentMuted}",
                                          "css":  "var(--AccentMuted)",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "StatusDangerBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource StatusDanger}",
                                          "css":  "var(--StatusDanger)",
                                          "note":  "The text of a menu entry that takes something away, such as Delete, and the icon of an Error in the footer."
                                      },
                                      {
                                          "name":  "StatusWarningBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource StatusWarning}",
                                          "css":  "var(--StatusWarning)",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "StatusSuccessBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource StatusSuccess}",
                                          "css":  "var(--StatusSuccess)",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "SoloOnBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource SoloOn}",
                                          "css":  "var(--SoloOn)",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "SliderFillBrush",
                                          "type":  "SolidColorBrush",
                                          "raw":  "{DynamicResource SliderFill}",
                                          "css":  "var(--SliderFill)",
                                          "note":  ""
                                      }
                                  ]
                   },
                   {
                       "id":  "0.3",
                       "name":  "Geometry",
                       "source":  "CMiX.UI/Themes/Tokens/Geometry.axaml",
                       "tokens":  [
                                      {
                                          "name":  "CornerRadiusNone",
                                          "type":  "CornerRadius",
                                          "raw":  "0",
                                          "css":  "0",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "CornerRadiusAll",
                                          "type":  "CornerRadius",
                                          "raw":  "3",
                                          "css":  "3px",
                                          "note":  "The one radius of a control. BorderPositioned gives each place its corners."
                                      },
                                      {
                                          "name":  "ControlHeightMD",
                                          "type":  "Double",
                                          "raw":  "24",
                                          "css":  "24px",
                                          "note":  "Control heights"
                                      },
                                      {
                                          "name":  "IndicatorSize",
                                          "type":  "Double",
                                          "raw":  "8",
                                          "css":  "8px",
                                          "note":  "Sizes of small parts. They are not control heights, but they sit in the same scale."
                                      },
                                      {
                                          "name":  "SplitterSize",
                                          "type":  "Double",
                                          "raw":  "8",
                                          "css":  "8px",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "SplitterIndicatorSize",
                                          "type":  "Double",
                                          "raw":  "2",
                                          "css":  "2px",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "SplitterRowOverlap",
                                          "type":  "Thickness",
                                          "raw":  "0,-4",
                                          "css":  "-4px 0",
                                          "note":  "A horizontal splitter lies over the edge between two rows: half of its height in each row."
                                      },
                                      {
                                          "name":  "ScrollBarSize",
                                          "type":  "Double",
                                          "raw":  "8",
                                          "css":  "8px",
                                          "note":  "The room of a scroll bar: ScrollBarThickness plus the two sides of ScrollBarMargin. A test pins the sum."
                                      },
                                      {
                                          "name":  "ScrollBarThickness",
                                          "type":  "Double",
                                          "raw":  "4",
                                          "css":  "4px",
                                          "note":  "The width of the vertical bar itself."
                                      },
                                      {
                                          "name":  "ScrollBarMargin",
                                          "type":  "Thickness",
                                          "raw":  "2,4,2,4",
                                          "css":  "4px 2px 4px 2px",
                                          "note":  "The space at the two sides of a bar, and at its two ends: the bar stays off the outline of a list."
                                      },
                                      {
                                          "name":  "ScrollBarGutter",
                                          "type":  "Thickness",
                                          "raw":  "0,0,8,0",
                                          "css":  "0 8px 0 0",
                                          "note":  "The room that the content of an overlay scroll viewer leaves on the right for the bar: ScrollBarSize. The bar lies in this room, so the content has one width with a bar and without one."
                                      },
                                      {
                                          "name":  "SeparatorSize",
                                          "type":  "Double",
                                          "raw":  "0.5",
                                          "css":  "0.5px",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "PopupMinWidth",
                                          "type":  "Double",
                                          "raw":  "200",
                                          "css":  "200px",
                                          "note":  "The least width of the visible panel of every menu and popup, without the margin of the shadow. More content makes it wider. A popup can follow the width of its button instead: PopupWidth.MatchesButton."
                                      },
                                      {
                                          "name":  "PopupMaxWidth",
                                          "type":  "Double",
                                          "raw":  "400",
                                          "css":  "400px",
                                          "note":  "The most width of the visible panel of a menu or a dropdown (see PopupWidth). A longer entry ends with an ellipsis. A popup at CenterOfWindow has no most width."
                                      },
                                      {
                                          "name":  "DialogMinWidth",
                                          "type":  "Double",
                                          "raw":  "380",
                                          "css":  "380px",
                                          "note":  "The least width of the visible panel of a message dialog."
                                      },
                                      {
                                          "name":  "ColorWheelSize",
                                          "type":  "Double",
                                          "raw":  "200",
                                          "css":  "200px",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "ColorWheelSliderWidth",
                                          "type":  "Double",
                                          "raw":  "16",
                                          "css":  "16px",
                                          "note":  "The width of the brightness slider at the side of the color wheel."
                                      },
                                      {
                                          "name":  "TextAreaHeight2",
                                          "type":  "Double",
                                          "raw":  "40",
                                          "css":  "40px",
                                          "note":  "Multi line text boxes: two lines and four lines."
                                      },
                                      {
                                          "name":  "TextAreaHeight4",
                                          "type":  "Double",
                                          "raw":  "80",
                                          "css":  "80px",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "IconSize",
                                          "type":  "Double",
                                          "raw":  "16",
                                          "css":  "16px",
                                          "note":  "The one size of every icon of CMiX. ControlHeight sizes the box of a control, not the icon."
                                      },
                                      {
                                          "name":  "ControlHeightXS",
                                          "type":  "StaticResource",
                                          "raw":  "IconSize",
                                          "css":  "var(--IconSize)",
                                          "note":  "The box of an icon button, a toggle and a check mark: an alias of IconSize."
                                      },
                                      {
                                          "name":  "RampHandleOverhang",
                                          "type":  "Double",
                                          "raw":  "8",
                                          "css":  "8px",
                                          "note":  "Half of ControlHeightXS: the height of the tip of a ramp handle, inside the lower edge of the bar."
                                      },
                                      {
                                          "name":  "PaddingContent",
                                          "type":  "Thickness",
                                          "raw":  "4,0",
                                          "css":  "0 4px",
                                          "note":  "The space from the edge of a box of ControlHeightMD to its first part."
                                      },
                                      {
                                          "name":  "SpacingContent",
                                          "type":  "Double",
                                          "raw":  "4",
                                          "css":  "4px",
                                          "note":  "The space between two parts of a box."
                                      },
                                      {
                                          "name":  "PaddingText",
                                          "type":  "Thickness",
                                          "raw":  "1,0,1,2",
                                          "css":  "0 1px 2px 1px",
                                          "note":  "A text part: 1 free at the sides, and the bottom 2 lifts the text 1 up."
                                      },
                                      {
                                          "name":  "MarginHitArea",
                                          "type":  "Thickness",
                                          "raw":  "-4",
                                          "css":  "-4px",
                                          "note":  "Minus SpacingContent on every side: an icon button of ControlHeightMD inside a field takes IconSize of layout and keeps its hit area."
                                      },
                                      {
                                          "name":  "ListVisibleItems",
                                          "type":  "Int32",
                                          "raw":  "5",
                                          "css":  "5",
                                          "note":  "Lists and drop downs. The height of each is a number of entries of ControlHeightMD, plus the margins and the spaces around the entries. No other file holds one of these numbers. ListBoxCMiX: ListVisibleItems entries + the top and bottom of ListScrollMargin. ListBoxEditable: ListEditableVisibleItems entries + the spaces of SpacingItem + ListEditablePadding. ComboBox: ComboBoxVisibleItems entries. The preset list of a filter: PresetListVisibleEntries entries."
                                      },
                                      {
                                          "name":  "ListScrollMargin",
                                          "type":  "Thickness",
                                          "raw":  "4",
                                          "css":  "4px",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "ListEditableVisibleItems",
                                          "type":  "Int32",
                                          "raw":  "4",
                                          "css":  "4",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "ListEditablePadding",
                                          "type":  "Thickness",
                                          "raw":  "4",
                                          "css":  "4px",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "ComboBoxVisibleItems",
                                          "type":  "Int32",
                                          "raw":  "7",
                                          "css":  "7",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "PresetListVisibleEntries",
                                          "type":  "Int32",
                                          "raw":  "20",
                                          "css":  "20",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "ComboBoxDropDownWidth",
                                          "type":  "Double",
                                          "raw":  "266",
                                          "css":  "266px",
                                          "note":  "The least width of the list of ComboBoxWithButton."
                                      },
                                      {
                                          "name":  "SpacingXS",
                                          "type":  "Double",
                                          "raw":  "2",
                                          "css":  "2px",
                                          "note":  "Spacing scale for Margin/Padding"
                                      },
                                      {
                                          "name":  "SpacingSM",
                                          "type":  "Double",
                                          "raw":  "4",
                                          "css":  "4px",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "SpacingMD",
                                          "type":  "Double",
                                          "raw":  "8",
                                          "css":  "8px",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "SpacingLG",
                                          "type":  "Double",
                                          "raw":  "16",
                                          "css":  "16px",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "SpacingIcon",
                                          "type":  "Double",
                                          "raw":  "8",
                                          "css":  "8px",
                                          "note":  "The gap between an icon and the text after it."
                                      },
                                      {
                                          "name":  "SpacingItem",
                                          "type":  "Double",
                                          "raw":  "2",
                                          "css":  "2px",
                                          "note":  "The gap between two items of every stack: rows of a list, a tree, a menu, a drop down, and joined controls."
                                      },
                                      {
                                          "name":  "SpacingStitched",
                                          "type":  "Double",
                                          "raw":  "-1",
                                          "css":  "-1px",
                                          "note":  "Minus OutlineThickness: the fields of a group that is one value (a vector, a range) overlap by one line, so they share it. An attached dropdown lies on the bottom line of its toggle by the same value."
                                      },
                                      {
                                          "name":  "SpacingIcons",
                                          "type":  "Double",
                                          "raw":  "4",
                                          "css":  "4px",
                                          "note":  "The gap between two icon buttons at the end of an entry. Each button is a box of ControlHeightXS."
                                      },
                                      {
                                          "name":  "PaddingPanel",
                                          "type":  "Thickness",
                                          "raw":  "8",
                                          "css":  "8px",
                                          "note":  "The root of a panel, a tab or a settings page."
                                      },
                                      {
                                          "name":  "PaddingSection",
                                          "type":  "Thickness",
                                          "raw":  "8",
                                          "css":  "8px",
                                          "note":  "The content of a card: a section card, such as the body of an ExpanderIndented, and a popup card of text, such as a tooltip."
                                      },
                                      {
                                          "name":  "PaddingControl",
                                          "type":  "Thickness",
                                          "raw":  "7,0,7,2",
                                          "css":  "0 7px 2px 7px",
                                          "note":  "The text inside a control of height 24: a header, a menu item, a combo box item. The bottom 2 moves the text 1 up."
                                      },
                                      {
                                          "name":  "PaddingControlTight",
                                          "type":  "Thickness",
                                          "raw":  "4,0",
                                          "css":  "0 4px",
                                          "note":  "The text inside a small control: a key cap, a badge, a name field."
                                      },
                                      {
                                          "name":  "PaddingTight",
                                          "type":  "Thickness",
                                          "raw":  "4",
                                          "css":  "4px",
                                          "note":  "The space on every side inside a small box: a toolbar, a text area, the content of a tab, a line of text under the tree."
                                      },
                                      {
                                          "name":  "PaddingPopup",
                                          "type":  "Thickness",
                                          "raw":  "4",
                                          "css":  "4px",
                                          "note":  "The space inside every popup of entries: a menu, a context menu, a menu flyout, a drop down, the Add panel."
                                      },
                                      {
                                          "name":  "PaddingRule",
                                          "type":  "Thickness",
                                          "raw":  "0,4",
                                          "css":  "4px 0",
                                          "note":  "The space above and below a line that parts a menu or a tooltip."
                                      },
                                      {
                                          "name":  "PaddingCardGapHalf",
                                          "type":  "Thickness",
                                          "raw":  "0,4",
                                          "css":  "4px 0",
                                          "note":  "Half of SpacingMD above and below a card of a list and its add button, so the gap takes the press."
                                      },
                                      {
                                          "name":  "MarginGapHalfOut",
                                          "type":  "Thickness",
                                          "raw":  "0,-1",
                                          "css":  "-1px 0",
                                          "note":  "The hit area of a header goes into the half gap above and below it. The box does not move."
                                      },
                                      {
                                          "name":  "MarginGapHalfOutTop",
                                          "type":  "Thickness",
                                          "raw":  "0,-1,0,0",
                                          "css":  "-1px 0 0 0",
                                          "note":  "The hit area of the header of an open card goes into the half gap above it only."
                                      },
                                      {
                                          "name":  "GapStartSM",
                                          "type":  "Thickness",
                                          "raw":  "4,0,0,0",
                                          "css":  "0 0 0 4px",
                                          "note":  "A gap that a part takes with it when it hides, or the room of a control that lies over the content."
                                      },
                                      {
                                          "name":  "GapStartMD",
                                          "type":  "Thickness",
                                          "raw":  "8,0,0,0",
                                          "css":  "0 0 0 8px",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "GapEndSM",
                                          "type":  "Thickness",
                                          "raw":  "0,0,4,0",
                                          "css":  "0 4px 0 0",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "GapEndMD",
                                          "type":  "Thickness",
                                          "raw":  "0,0,8,0",
                                          "css":  "0 8px 0 0",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "MenuBarPadding",
                                          "type":  "Thickness",
                                          "raw":  "2,2,2,4",
                                          "css":  "2px 2px 4px 2px",
                                          "note":  "The space around the main menu bar: SpacingXS, and SpacingSM below it."
                                      },
                                      {
                                          "name":  "PaddingPanels",
                                          "type":  "Thickness",
                                          "raw":  "8",
                                          "css":  "8px",
                                          "note":  "The space of the window around the areas: SpacingMD, the same as the gap between two areas."
                                      },
                                      {
                                          "name":  "PaddingPanelSideContent",
                                          "type":  "Thickness",
                                          "raw":  "0,0,0,2",
                                          "css":  "0 0 2px 0",
                                          "note":  "The inner radius of a side panel at the bottom, so the content never covers its round bottom line. A test pins it."
                                      },
                                      {
                                          "name":  "OutlineThickness",
                                          "type":  "Thickness",
                                          "raw":  "1",
                                          "css":  "1px",
                                          "note":  "The one pixel line around a widget: a button, a toggle, a combo box, a text box, a value or a slider."
                                      },
                                      {
                                          "name":  "OutlineStrokeThickness",
                                          "type":  "Double",
                                          "raw":  "1",
                                          "css":  "1px",
                                          "note":  "The same line as a stroke of a shape."
                                      },
                                      {
                                          "name":  "SeparatorThicknessTop",
                                          "type":  "Thickness",
                                          "raw":  "0,1,0,0",
                                          "css":  "1px 0 0 0",
                                          "note":  "The one pixel separator line, drawn on one side of a control."
                                      },
                                      {
                                          "name":  "SeparatorThicknessBottom",
                                          "type":  "Thickness",
                                          "raw":  "0,0,0,1",
                                          "css":  "0 0 1px 0",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "TabUnderlineThickness",
                                          "type":  "Thickness",
                                          "raw":  "0,0,0,3",
                                          "css":  "0 0 3px 0",
                                          "note":  "The line under the selected tab."
                                      },
                                      {
                                          "name":  "TabGapThickness",
                                          "type":  "Thickness",
                                          "raw":  "0,2",
                                          "css":  "2px 0",
                                          "note":  "The gap between two tabs."
                                      },
                                      {
                                          "name":  "ShadowMargin",
                                          "type":  "Thickness",
                                          "raw":  "8",
                                          "css":  "8px",
                                          "note":  "The room of the shadow around a popup. The popup is this much larger than its visible panel on every side."
                                      },
                                      {
                                          "name":  "IconCellMargin",
                                          "type":  "Thickness",
                                          "raw":  "4,0",
                                          "css":  "0 4px",
                                          "note":  "The space at the two sides of an icon in its cell."
                                      },
                                      {
                                          "name":  "TipMaxWidth",
                                          "type":  "Double",
                                          "raw":  "260",
                                          "css":  "260px",
                                          "note":  "The widest line of a tooltip. A longer description wraps."
                                      },
                                      {
                                          "name":  "DialogTextMaxWidth",
                                          "type":  "Double",
                                          "raw":  "420",
                                          "css":  "420px",
                                          "note":  "The widest line of the title and of the text of a message dialog. A longer text wraps."
                                      },
                                      {
                                          "name":  "PreferencesWidth",
                                          "type":  "Double",
                                          "raw":  "640",
                                          "css":  "640px",
                                          "note":  "The size of the content of the Preferences window, without the frame of the popup. The pages scroll inside it."
                                      },
                                      {
                                          "name":  "PreferencesHeight",
                                          "type":  "Double",
                                          "raw":  "420",
                                          "css":  "420px",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "TabStripWidth",
                                          "type":  "Double",
                                          "raw":  "140",
                                          "css":  "140px",
                                          "note":  "The width of the strip of text tabs of a TabControlVertical with the class text."
                                      },
                                      {
                                          "name":  "AddPanelWidth",
                                          "type":  "Double",
                                          "raw":  "200",
                                          "css":  "200px",
                                          "note":  "The width of the list inside the Add panel, without the card around it."
                                      },
                                      {
                                          "name":  "PanelSyncPeersMinHeight",
                                          "type":  "Double",
                                          "raw":  "50",
                                          "css":  "50px",
                                          "note":  "The sync views. The least height of the list of peers, and the room for an error message, so the popup does not resize."
                                      },
                                      {
                                          "name":  "SettingsSyncErrorMinHeight",
                                          "type":  "Double",
                                          "raw":  "40",
                                          "css":  "40px",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "TempoTapMinWidth",
                                          "type":  "Double",
                                          "raw":  "64",
                                          "css":  "64px",
                                          "note":  "The tempo strip. The Tap slot and the two Nudge buttons have one width, so a change of source moves no control."
                                      },
                                      {
                                          "name":  "TreeKindSquareSize",
                                          "type":  "StaticResource",
                                          "raw":  "IconSize",
                                          "css":  "var(--IconSize)",
                                          "note":  "The square of a kind after the name of a collapsed entry, and the sign of a missing asset: the icon (IconSize) sits in it with the same margin on every side, so every kind shows the same way."
                                      },
                                      {
                                          "name":  "BadgeCountOutline",
                                          "type":  "Double",
                                          "raw":  "2.5",
                                          "css":  "2.5px",
                                          "note":  "The count on the icon of a badge or a group: its outline in the background under it, and the margin that puts it at the bottom right."
                                      },
                                      {
                                          "name":  "BadgeCountOffset",
                                          "type":  "Thickness",
                                          "raw":  "0,0,-4,-4",
                                          "css":  "0 -4px -4px 0",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "TreeSearchWidth",
                                          "type":  "Double",
                                          "raw":  "160",
                                          "css":  "160px",
                                          "note":  "The width of the search field of the tree, in the bar of the panel, at the right."
                                      },
                                      {
                                          "name":  "TreeDropLineThickness",
                                          "type":  "Double",
                                          "raw":  "1",
                                          "css":  "1px",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "TreeSelectionThickness",
                                          "type":  "Thickness",
                                          "raw":  "1",
                                          "css":  "1px",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "TreeToggleWidth",
                                          "type":  "Double",
                                          "raw":  "80",
                                          "css":  "80px",
                                          "note":  "The toggles at the right of an entry: four slots of ControlHeightXS, each SpacingIcons after the part before it. A test keeps it in step."
                                      },
                                      {
                                          "name":  "TreeIndent",
                                          "type":  "Double",
                                          "raw":  "20",
                                          "css":  "20px",
                                          "note":  "The tree. An entry is ControlHeightMD high. The corners are CornerRadiusAll."
                                      },
                                      {
                                          "name":  "ExpanderIndent",
                                          "type":  "Int32",
                                          "raw":  "4",
                                          "css":  "4",
                                          "note":  "The indentation of the toggle of an ExpanderIndented in a group of the inspector. It is an int, as the property."
                                      },
                                      {
                                          "name":  "TreeEntryGap",
                                          "type":  "StaticResource",
                                          "raw":  "SpacingItem",
                                          "css":  "var(--SpacingItem)",
                                          "note":  "An alias of SpacingItem between two entries of the tree. Each entry takes half of the gap above and below its box."
                                      },
                                      {
                                          "name":  "TreeMargin",
                                          "type":  "Thickness",
                                          "raw":  "8,8,0,8",
                                          "css":  "8px 0 8px 8px",
                                          "note":  "The space around the entries: SpacingMD at the left, top and bottom. The scroll bar gutter is at the right."
                                      },
                                      {
                                          "name":  "TreeDropOutlineThickness",
                                          "type":  "Double",
                                          "raw":  "1.5",
                                          "css":  "1.5px",
                                          "note":  "The outline of the current drop target, inside the card at its edge."
                                      },
                                      {
                                          "name":  "CursorFrameThickness",
                                          "type":  "Thickness",
                                          "raw":  "2",
                                          "css":  "2px",
                                          "note":  "The accent frame around the entries of the tree during a grab."
                                      },
                                      {
                                          "name":  "KeyCapBorderThickness",
                                          "type":  "Thickness",
                                          "raw":  "1",
                                          "css":  "1px",
                                          "note":  "A key cap (ContentControlKeyCap): the line around the key text, and the space between the line and the text."
                                      },
                                      {
                                          "name":  "KeyCapPadding",
                                          "type":  "Thickness",
                                          "raw":  "4,0",
                                          "css":  "0 4px",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "HintStripPadding",
                                          "type":  "Thickness",
                                          "raw":  "8,0",
                                          "css":  "0 8px",
                                          "note":  "A hint strip (KeyHintStrip): the space at its two sides (SpacingMD)."
                                      }
                                  ]
                   },
                   {
                       "id":  "0.4",
                       "name":  "Typography",
                       "source":  "CMiX.UI/Themes/Tokens/Typography.axaml",
                       "tokens":  [
                                      {
                                          "name":  "FontFamilyMono",
                                          "type":  "FontFamily",
                                          "raw":  "Cascadia Mono,Consolas,Menlo,monospace",
                                          "css":  "Cascadia Mono,Consolas,Menlo,monospace",
                                          "note":  "The font of a shortcut and of a command name in a tooltip."
                                      },
                                      {
                                          "name":  "FontSizeMD",
                                          "type":  "Double",
                                          "raw":  "12",
                                          "css":  "12px",
                                          "note":  "The size of the text: about half an entry of ControlHeightMD, rounded."
                                      },
                                      {
                                          "name":  "FontSizeXS",
                                          "type":  "Double",
                                          "raw":  "9",
                                          "css":  "9px",
                                          "note":  "The size of the count on the icon of a badge or a group."
                                      }
                                  ]
                   },
                   {
                       "id":  "0.5",
                       "name":  "Motion",
                       "source":  "CMiX.UI/Themes/ThemeMotion.cs",
                       "tokens":  [
                                      {
                                          "name":  "MotionDuration",
                                          "type":  "TimeSpan",
                                          "raw":  "160 ms",
                                          "css":  "160ms",
                                          "note":  "Motion.Duration"
                                      },
                                      {
                                          "name":  "MotionFadeDuration",
                                          "type":  "TimeSpan",
                                          "raw":  "120 ms",
                                          "css":  "120ms",
                                          "note":  "Motion.FadeDuration"
                                      },
                                      {
                                          "name":  "MotionEasing",
                                          "type":  "Easing",
                                          "raw":  "CubicEaseOut",
                                          "css":  "cubic-bezier(0.215, 0.61, 0.355, 1)",
                                          "note":  "Motion.Easing"
                                      }
                                  ]
                   },
                   {
                       "id":  "0.6",
                       "name":  "Opacity",
                       "source":  "CMiX.UI/Themes/Tokens/Opacity.axaml",
                       "tokens":  [
                                      {
                                          "name":  "OpacityDisabled",
                                          "type":  "Double",
                                          "raw":  "0.5",
                                          "css":  "0.5",
                                          "note":  "A disabled control."
                                      },
                                      {
                                          "name":  "OpacityPlaceholder",
                                          "type":  "Double",
                                          "raw":  "0.5",
                                          "css":  "0.5",
                                          "note":  "The text that shows while a box or a panel is empty."
                                      },
                                      {
                                          "name":  "OpacityShadow",
                                          "type":  "Double",
                                          "raw":  "0.5",
                                          "css":  "0.5",
                                          "note":  "The drop shadow of a window."
                                      },
                                      {
                                          "name":  "OpacityTextShadow",
                                          "type":  "Double",
                                          "raw":  "0.5",
                                          "css":  "0.5",
                                          "note":  "The shadow under the text of the UI (EffectTextShadow)."
                                      },
                                      {
                                          "name":  "OpacityDimmed",
                                          "type":  "Double",
                                          "raw":  "0.5",
                                          "css":  "0.5",
                                          "note":  "A part that the user sees but does not work on now: the header of a group in which no item is enabled, a curve that the editor shows but does not edit."
                                      },
                                      {
                                          "name":  "OpacityFlash",
                                          "type":  "Double",
                                          "raw":  "0.55",
                                          "css":  "0.55",
                                          "note":  "The accent colour over an entry at the start of its flash after a drop."
                                      },
                                      {
                                          "name":  "OpacityIconIdle",
                                          "type":  "Double",
                                          "raw":  "0.6",
                                          "css":  "0.6",
                                          "note":  "An icon has one of two opacities. OpacityIconIdle: a quiet icon. An icon only control that is not under the pointer and not on, a chevron, the arrow of a menu entry, the icon before a name. OpacityIconAction: the icon of a raised button, of a button of a field and of a drag handle. A flat button rests at OpacityIconIdle."
                                      },
                                      {
                                          "name":  "OpacityIconAction",
                                          "type":  "Double",
                                          "raw":  "0.9",
                                          "css":  "0.9",
                                          "note":  ""
                                      },
                                      {
                                          "name":  "OpacityIconLow",
                                          "type":  "Double",
                                          "raw":  "0.25",
                                          "css":  "0.25",
                                          "note":  "OpacityIconLow: a grip that shows only a hint, the resize grip of a list."
                                      },
                                      {
                                          "name":  "OpacityTreeDim",
                                          "type":  "Double",
                                          "raw":  "0.6",
                                          "css":  "0.6",
                                          "note":  "The cover of an entry of the tree that can not take a drag, and the half cover of a collapsed entry with a target deeper."
                                      },
                                      {
                                          "name":  "OpacityTreeHintCover",
                                          "type":  "Double",
                                          "raw":  "0.3",
                                          "css":  "0.3",
                                          "note":  ""
                                      }
                                  ]
                   },
                   {
                       "id":  "0.7",
                       "name":  "Hover",
                       "source":  "CMiX.UI/Themes/ThemeBrushes.cs",
                       "tokens":  [
                                      {
                                          "name":  "SurfaceRaisedHover",
                                          "type":  "Derived",
                                          "raw":  "HoverRules.Fill(SurfaceRaised)",
                                          "css":  "hsl(from var(--SurfaceRaised) h min(100, s * 1.15) min(100, l * 1.2))",
                                          "note":  "ThemeBrushes"
                                      },
                                      {
                                          "name":  "SurfaceRaisedHoverBrush",
                                          "type":  "Derived",
                                          "raw":  "SurfaceRaisedHover",
                                          "css":  "var(--SurfaceRaisedHover)",
                                          "note":  "ThemeBrushes"
                                      },
                                      {
                                          "name":  "SurfaceRaisedPressed",
                                          "type":  "Derived",
                                          "raw":  "HoverRules.Pressed(SurfaceRaised)",
                                          "css":  "hsl(from var(--SurfaceRaised) h min(100, s * 1.15) min(100, l * 0.85))",
                                          "note":  "ThemeBrushes"
                                      },
                                      {
                                          "name":  "SurfaceRaisedPressedBrush",
                                          "type":  "Derived",
                                          "raw":  "SurfaceRaisedPressed",
                                          "css":  "var(--SurfaceRaisedPressed)",
                                          "note":  "ThemeBrushes"
                                      },
                                      {
                                          "name":  "SurfaceInputHover",
                                          "type":  "Derived",
                                          "raw":  "HoverRules.Fill(SurfaceInput)",
                                          "css":  "hsl(from var(--SurfaceInput) h min(100, s * 1.15) min(100, l * 1.2))",
                                          "note":  "ThemeBrushes"
                                      },
                                      {
                                          "name":  "SurfaceInputHoverBrush",
                                          "type":  "Derived",
                                          "raw":  "SurfaceInputHover",
                                          "css":  "var(--SurfaceInputHover)",
                                          "note":  "ThemeBrushes"
                                      },
                                      {
                                          "name":  "SurfaceInputPressed",
                                          "type":  "Derived",
                                          "raw":  "HoverRules.Pressed(SurfaceInput)",
                                          "css":  "hsl(from var(--SurfaceInput) h min(100, s * 1.15) min(100, l * 0.85))",
                                          "note":  "ThemeBrushes"
                                      },
                                      {
                                          "name":  "SurfaceInputPressedBrush",
                                          "type":  "Derived",
                                          "raw":  "SurfaceInputPressed",
                                          "css":  "var(--SurfaceInputPressed)",
                                          "note":  "ThemeBrushes"
                                      },
                                      {
                                          "name":  "AccentHover",
                                          "type":  "Derived",
                                          "raw":  "HoverRules.Fill(Accent)",
                                          "css":  "hsl(from var(--Accent) h min(100, s * 1.15) min(100, l * 1.2))",
                                          "note":  "ThemeBrushes"
                                      },
                                      {
                                          "name":  "AccentHoverBrush",
                                          "type":  "Derived",
                                          "raw":  "AccentHover",
                                          "css":  "var(--AccentHover)",
                                          "note":  "ThemeBrushes"
                                      },
                                      {
                                          "name":  "AccentPressed",
                                          "type":  "Derived",
                                          "raw":  "HoverRules.Pressed(Accent)",
                                          "css":  "hsl(from var(--Accent) h min(100, s * 1.15) min(100, l * 0.85))",
                                          "note":  "ThemeBrushes"
                                      },
                                      {
                                          "name":  "AccentPressedBrush",
                                          "type":  "Derived",
                                          "raw":  "AccentPressed",
                                          "css":  "var(--AccentPressed)",
                                          "note":  "ThemeBrushes"
                                      },
                                      {
                                          "name":  "SliderFillHover",
                                          "type":  "Derived",
                                          "raw":  "HoverRules.Fill(SliderFill)",
                                          "css":  "hsl(from var(--SliderFill) h min(100, s * 1.15) min(100, l * 1.2))",
                                          "note":  "ThemeBrushes"
                                      },
                                      {
                                          "name":  "SliderFillHoverBrush",
                                          "type":  "Derived",
                                          "raw":  "SliderFillHover",
                                          "css":  "var(--SliderFillHover)",
                                          "note":  "ThemeBrushes"
                                      },
                                      {
                                          "name":  "SliderFillPressed",
                                          "type":  "Derived",
                                          "raw":  "HoverRules.Pressed(SliderFill)",
                                          "css":  "hsl(from var(--SliderFill) h min(100, s * 1.15) min(100, l * 0.85))",
                                          "note":  "ThemeBrushes"
                                      },
                                      {
                                          "name":  "SliderFillPressedBrush",
                                          "type":  "Derived",
                                          "raw":  "SliderFillPressed",
                                          "css":  "var(--SliderFillPressed)",
                                          "note":  "ThemeBrushes"
                                      },
                                      {
                                          "name":  "OutlineWidgetHover",
                                          "type":  "Derived",
                                          "raw":  "HoverRules.Outline(OutlineWidget)",
                                          "css":  "hsl(from var(--OutlineWidget) h min(100, s * 1.15) min(100, l * 1.15))",
                                          "note":  "ThemeBrushes"
                                      },
                                      {
                                          "name":  "OutlineWidgetHoverBrush",
                                          "type":  "Derived",
                                          "raw":  "OutlineWidgetHover",
                                          "css":  "var(--OutlineWidgetHover)",
                                          "note":  "ThemeBrushes"
                                      },
                                      {
                                          "name":  "OutlineInputHover",
                                          "type":  "Derived",
                                          "raw":  "HoverRules.Outline(OutlineInput)",
                                          "css":  "hsl(from var(--OutlineInput) h min(100, s * 1.15) min(100, l * 1.15))",
                                          "note":  "ThemeBrushes"
                                      },
                                      {
                                          "name":  "OutlineInputHoverBrush",
                                          "type":  "Derived",
                                          "raw":  "OutlineInputHover",
                                          "css":  "var(--OutlineInputHover)",
                                          "note":  "ThemeBrushes"
                                      },
                                      {
                                          "name":  "TextHover",
                                          "type":  "Derived",
                                          "raw":  "HoverRules.Text(Text)",
                                          "css":  "hsl(from var(--Text) h min(100, s * 1.15) min(100, l * 1.25))",
                                          "note":  "ThemeBrushes"
                                      },
                                      {
                                          "name":  "TextHoverBrush",
                                          "type":  "Derived",
                                          "raw":  "TextHover",
                                          "css":  "var(--TextHover)",
                                          "note":  "ThemeBrushes"
                                      },
                                      {
                                          "name":  "ModulatorHighlight",
                                          "type":  "Derived",
                                          "raw":  "HoverRules.Fill(Modulator)",
                                          "css":  "hsl(from var(--Modulator) h min(100, s * 1.15) min(100, l * 1.2))",
                                          "note":  "ThemeBrushes"
                                      },
                                      {
                                          "name":  "ModulatorHighlightBrush",
                                          "type":  "Derived",
                                          "raw":  "ModulatorHighlight",
                                          "css":  "var(--ModulatorHighlight)",
                                          "note":  "ThemeBrushes"
                                      }
                                  ]
                   }
               ],
    "skipped":  [
                    {
                        "name":  "CheckerboardBrush",
                        "type":  "DrawingBrush",
                        "source":  "Tokens\\Brushes.axaml"
                    }
                ]
};
