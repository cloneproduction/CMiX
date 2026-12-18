// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.ColorRamp;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Texts;
using CMiX.UI.KeyHints;
using CMiX.UI.Panels;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Popups.Input;
using CMiX.UI.Positioning;
using CMiX.UI.Entries;

namespace CMiX.UI.Gallery
{
    // Shows every kind of control in its states: idle, hover, pressed, on and on with the pointer over it.
    // The keyboard states (cursor, disabled, panel focus frame, key caps) have their own sections.
    // The states are forced with pseudo classes, so they can be compared side by side.
    public partial class MainWindow : Window
    {
        private enum State { Idle, Hover, Pressed, On, OnHover }

        // The roles that a switcher of a state token can take.
        private static readonly string[] Surfaces =
        {
            "SurfaceWindowBrush", "SurfaceSideBrush", "SurfacePanelBrush", "SurfaceCardBrush", "SurfaceToolbarBrush", "SurfaceInputBrush",
            "SurfaceRaisedBrush", "SurfaceRaisedHoverBrush", "SurfaceRaisedPressedBrush", "SurfaceOnBrush", "SurfaceSelectedBrush", "EntryHoverBrush",
        };

        private static readonly State[] States = { State.Idle, State.Hover, State.Pressed, State.On, State.OnHover };

        private sealed record Sample(string Name, Func<Control> Make, bool CanBeOn);

        // The brushes of the theme before a switcher replaces one.
        private readonly Dictionary<string, IBrush> surfaceBrushes = Surfaces.ToDictionary(key => key, Brush);

        public MainWindow()
        {
            InitializeComponent();

            Bind(idleBox, "SurfaceRaisedBrush");
            Bind(hoverBox, "SurfaceRaisedHoverBrush");
            Bind(pressedBox, "SurfaceRaisedPressedBrush");
            Bind(entryBox, "EntryHoverBrush");

            sections.Children.Add(TextFields());
            sections.Children.Add(Chevrons());
            sections.Children.Add(Stacked());
            sections.Children.Add(Section("Surface controls", "surface", SurfaceSamples()));
            sections.Children.Add(Section("Pickers: every ComboBox and popup toggle (On is open)", "pickers", PickerSamples()));
            sections.Children.Add(Section("Entries", "entry", EntrySamples()));
            sections.Children.Add(Tabs());
            sections.Children.Add(Section("Icon only (the rule is already this one)", "icon", IconSamples()));
            sections.Children.Add(KeyboardStates());
            sections.Children.Add(PanelFocus());
            sections.Children.Add(KeyCaps());
            sections.Children.Add(HintStrips());
            sections.Children.Add(RampEditor());
            sections.Children.Add(CurveEditorTone());
            sections.Children.Add(CurveEditorTime());
        }

        // The switcher starts at the role itself, so the Gallery shows the theme as it is.
        private void Bind(ComboBox box, string resource)
        {
            box.ItemsSource = Surfaces;
            box.SelectedItem = resource;
            box.SelectionChanged += (_, _) => Application.Current!.Resources[resource] = surfaceBrushes[(string)box.SelectedItem!];
        }

        private static IBrush Brush(string key) => (IBrush)Application.Current!.FindResource(key)!;

        private static ControlTheme Theme(string key) => (ControlTheme)Application.Current!.FindResource(key)!;

        // ------------------------------------------------------------------ samples

        private static IEnumerable<Sample> SurfaceSamples()
        {
            yield return new("Button", () => new Button { Content = "Button", Width = 120 }, false);
            yield return new("ToggleButton", () => new ToggleButton { Content = "Toggle", Width = 120 }, true);
            yield return new("ToggleButtonBox", () => new ToggleButton { Theme = Theme("ToggleButtonBox") }, true);
            yield return new("ComboBox", () => new ComboBox { ItemsSource = new[] { "Item A", "Item B" }, SelectedIndex = 0, Width = 120 }, false);
            yield return new("DragValue", () => new DragValue { Minimum = 0, Maximum = 1, Value = 0.5, Width = 140 }, false);
            yield return new("SliderCMiX", () => new SliderCMiX { Minimum = 0, Maximum = 1, Value = 0.4, Width = 140 }, false);
        }

        // Each control that opens a list or a popup, with the place in the Studio that uses it.
        private static IEnumerable<Sample> PickerSamples()
        {
            var texts = new[] { "Item A", "Item B" };
            var icons = new[] { "Folder", "Settings", "Menu" };

            yield return new("ComboBox (default)", () => new ComboBox { ItemsSource = texts, SelectedIndex = 0, Width = 120 }, true);
            yield return new("ComboBoxWithButton (SelectorPrefab)", () => new ComboBox { Theme = Theme("ComboBoxWithButton"), ItemsSource = texts, SelectedIndex = 0 }, true);
            yield return new("ComboBoxIcon (PanelSide, clock source)", () => new ComboBox
            {
                Theme = Theme("ComboBoxIcon"),
                ItemsSource = icons,
                SelectedIndex = 0,
                SelectionBoxItemTemplate = new FuncDataTemplate<string>((key, _) => new AppIcon { IconKey = key }),
            }, true);
            yield return new("ToggleButtonComboBox (SelectorPreset)", () => new ToggleButton { Theme = Theme("ToggleButtonComboBox"), Content = "Preset", Width = 120 }, true);
            yield return new("ToggleButtonIconBoxed (clock settings, swap)", () => new ToggleButton
            {
                Theme = Theme("ToggleButtonIconBoxed"),
                Width = 24,
                Height = 24,
                Content = new AppIcon { IconKey = "Settings" },
            }, true);
            yield return new("ToggleButtonPopupSurface (add of a ListCard)", () =>
            {
                var toggle = new ToggleButton { Theme = Theme("ToggleButtonPopupSurface"), Content = "Add", Width = 120 };
                ContentIconLead.SetIconKey(toggle, "Add");
                return toggle;
            }, true);
            yield return new("ToggleButtonColor (SelectorColor)", () => new ToggleButton { Theme = Theme("ToggleButtonColor"), Background = Brushes.OrangeRed, Width = 120, Height = 24 }, true);
        }

        private static IEnumerable<Sample> EntrySamples()
        {
            yield return new("List entry", () => new ListBox { ItemsSource = new[] { "Entry" }, Width = 140, Height = 34 }, true);
            yield return new("Combo item", () => new ComboBoxItem { Content = "Item", Width = 140 }, true);
        }

        private static IEnumerable<Sample> IconSamples()
        {
            yield return new("Eye", () => new ToggleButton { Theme = Theme("ToggleButtonVisibility") }, true);
            yield return new("Close", () => new CMiX.UI.Controls.Buttons.ButtonIcon { IconKey = "Close" }, false);
        }

        // ------------------------------------------------------------------ layout

        private Control Section(string title, string kind, IEnumerable<Sample> samples)
        {
            var grid = new Grid { Margin = new Thickness(8) };
            grid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(130)));
            foreach (var _ in States)
                grid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(135)));

            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            for (var column = 0; column < States.Length; column++)
                grid.Children.Add(At(Header(States[column].ToString()), 0, column + 1));

            var row = 1;
            foreach (var sample in samples)
            {
                grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                var name = Header(sample.Name);
                name.TextWrapping = TextWrapping.Wrap;
                grid.Children.Add(At(name, row, 0));

                for (var column = 0; column < States.Length; column++)
                {
                    var state = States[column];
                    if ((state is State.On or State.OnHover) && !sample.CanBeOn)
                        continue;

                    var control = sample.Make();
                    grid.Children.Add(At(Cell(control, state), row, column + 1));
                }
                row++;
            }

            return Frame(title, kind, grid);
        }

        private Control Tabs()
        {
            var strip = new TabControl { Theme = Theme("TabControlMain"), Width = 220, Height = 70, HorizontalAlignment = HorizontalAlignment.Left };
            foreach (var icon in new[] { "Settings", "Menu", "Folder" })
            {
                strip.Items.Add(new TabItem
                {
                    Theme = Theme("TabItemHorizontal"),
                    Header = new AppIcon { IconKey = icon, Size = 16 },
                });
            }

            var passes = 0;
            void OnLayout(object? sender, EventArgs e)
            {
                var second = strip.GetVisualDescendants().OfType<TabItem>().ElementAtOrDefault(1);
                if (second != null)
                    foreach (var part in second.GetSelfAndVisualDescendants().OfType<Control>())
                        ((IPseudoClasses)part.Classes).Set(":pointerover", true);
                if (++passes >= 8)
                    strip.LayoutUpdated -= OnLayout;
            }

            strip.LayoutUpdated += OnLayout;

            var holder = new StackPanel { Spacing = 4, Margin = new Thickness(8) };
            holder.Children.Add(Header("Selected, hovered (second), idle (third)"));
            holder.Children.Add(strip);
            return Frame("Tab strip with icons", "tabs", holder);
        }

        // Expanders on top of each other, with some controls in each, to judge the contrast between the levels.
        private Control Stacked()
        {
            Control Controls() => new StackPanel
            {
                Spacing = 4,
                Margin = new Thickness(8),
                Children =
                {
                    new DragValue { Minimum = 0, Maximum = 1, Value = 0.5, Caption = "Value" },
                    new Button { Content = "Button", HorizontalAlignment = HorizontalAlignment.Left, Width = 120 },
                }
            };

            Control Level(string header, params Control[] inner)
            {
                var content = new StackPanel();
                content.Children.Add(Controls());
                foreach (var control in inner)
                    content.Children.Add(control);
                return new ExpanderIndented { Header = header, IsExpanded = true, Content = content };
            }

            var stacked = Level("Level 1", Level("Level 2", Level("Level 3")));
            stacked.Width = 420;
            // The panels of the application lie on the surface of a card.
            return Frame("Expanders on top of each other", "stacked", new Border { Background = Brush("SurfaceCardBrush"), Padding = new Thickness(8), Child = stacked });
        }

        // The input fields side by side, one column each, in the states idle, hover, focus, pressed and disabled.
        private Control TextFields()
        {
            var kinds = new (string Name, Func<Control> Make, bool HasPress)[]
            {
                ("TextBox", () => new TextBox { Text = "Text", Width = 160 }, false),
                ("TextBoxSearch", () => new CMiX.UI.Search.TextBoxSearch { ShowsClear = true, Text = "blur", Width = 160 }, false),
                ("DragValue", () => new DragValue { Minimum = 0, Maximum = 1, Value = 0.5, Caption = "Value", Width = 160 }, true),
                ("SliderCMiX", () => new SliderCMiX { Minimum = 0, Maximum = 1, Value = 0, Caption = "Value", Width = 160 }, true),
                ("TextBoxKeyGesture", () => new TextBoxKeyGesture { Width = 160 }, false),
            };
            var states = new (string Name, string[] PseudoClasses)[]
            {
                ("Idle", Array.Empty<string>()),
                ("Hover", new[] { ":pointerover" }),
                ("Focus", new[] { ":focus", ":focus-within" }),
                ("Pressed", new[] { ":pressed" }),
                ("Disabled", Array.Empty<string>()),
            };

            var grid = new Grid { Margin = new Thickness(8) };
            grid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(80)));
            foreach (var _ in kinds)
                grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));

            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            for (var column = 0; column < kinds.Length; column++)
                grid.Children.Add(At(Header(kinds[column].Name), 0, column + 1));

            for (var row = 0; row < states.Length; row++)
            {
                grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                grid.Children.Add(At(Header(states[row].Name), row + 1, 0));
                for (var column = 0; column < kinds.Length; column++)
                {
                    var state = states[row].Name;
                    if (state == "Pressed" && !kinds[column].HasPress)
                        continue;

                    var control = kinds[column].Make();
                    control.VerticalAlignment = VerticalAlignment.Center;
                    if (states[row].PseudoClasses.Length > 0)
                        Force(control, states[row].PseudoClasses);
                    if (state == "Focus")
                        ForceFramePressed(control);
                    if (state == "Disabled")
                        control.IsEnabled = false;
                    grid.Children.Add(At(control, row + 1, column + 1));
                }
            }

            var narrow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, Margin = new Thickness(8) };
            foreach (var width in new double[] { 160, 60, 40 })
            {
                var pair = new StackPanel { Spacing = 4 };
                pair.Children.Add(Header($"Width {width}"));
                pair.Children.Add(new SliderCMiX { Minimum = 0, Maximum = 2000, Value = 1234.5, Width = width, HorizontalAlignment = HorizontalAlignment.Left });
                pair.Children.Add(new DragValue { Minimum = 0, Maximum = 2000, Value = 1234.5, Width = width, HorizontalAlignment = HorizontalAlignment.Left });
                narrow.Children.Add(pair);
            }

            var holder = new StackPanel { Spacing = 4 };
            holder.Children.Add(grid);
            holder.Children.Add(Header("Narrow: the slider (top) and the DragValue (bottom)"));
            holder.Children.Add(narrow);
            return Frame("Text fields", "textfields", holder);
        }

        // Every control that opens has the same chevron. Each kind is shown closed, then open.
        private Control Chevrons()
        {
            Control Content() => new TextBlock { Text = "Content", Margin = new Thickness(8) };

            Control Kind(string name, Func<bool, Control> make)
            {
                var holder = new StackPanel { Spacing = 4, Width = 190 };
                holder.Children.Add(Header(name));
                holder.Children.Add(make(false));
                holder.Children.Add(make(true));
                return holder;
            }

            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, Margin = new Thickness(8) };
            row.Children.Add(Kind("Expander", open => new Expander { Header = "Header", Content = Content(), IsExpanded = open }));
            row.Children.Add(Kind("ExpanderItem", open => ExpanderItem(Content(), open)));
            row.Children.Add(Kind("ExpanderIndented", open => new ExpanderIndented { Header = "Header", Content = Content(), IsExpanded = open }));
            row.Children.Add(Kind("ComboBox", open => new ComboBox { ItemsSource = new[] { "Item A" }, SelectedIndex = 0, Width = 150, IsDropDownOpen = false }));
            return Frame("Chevrons", "chevrons", row);
        }

        // The header of an ExpanderItem is an EntryContent: it draws the chevron cell, as an entry of the tree.
        private static Expander ExpanderItem(Control content, bool open)
        {
            var card = new Expander { Theme = Theme("ExpanderItem"), Content = content, IsExpanded = open };
            card.Header = new EntryContent { Text = "Header", IsReadOnly = true, HasDisclosureCell = true, CanOpen = true, [!EntryContent.IsOpenProperty] = card[!Expander.IsExpandedProperty] };
            return card;
        }

        private Control Frame(string title, string kind, Control content)
        {
            var host = new Border
            {
                Background = Brush("SurfacePanelBrush"),
                CornerRadius = new CornerRadius(4),
                Child = content,
            };

            var frame = new StackPanel { Spacing = 6 };
            frame.Children.Add(new TextBlock { Text = title, FontWeight = FontWeight.SemiBold });
            frame.Children.Add(host);
            return frame;
        }

        private static TextBlock Header(string text) =>
            new() { Text = text, Opacity = 0.7, VerticalAlignment = VerticalAlignment.Center };

        private static Control At(Control control, int row, int column)
        {
            control.Margin = new Thickness(5, 3);
            Grid.SetRow(control, row);
            Grid.SetColumn(control, column);
            return control;
        }

        // ------------------------------------------------------------------ keyboard states

        private enum KeyState { Idle, Hover, Cursor, CursorSelected, CursorUnfocused, Disabled }

        private static readonly (KeyState State, string Header)[] KeyStates =
        {
            (KeyState.Idle, "Idle"),
            (KeyState.Hover, "Hover"),
            (KeyState.Cursor, "Cursor"),
            (KeyState.CursorSelected, "Cursor + selected"),
            (KeyState.CursorUnfocused, "Cursor, list unfocused"),
            (KeyState.Disabled, "Disabled"),
        };

        // The states of the arrow keys on a list entry and a menu entry. In a menu, the cursor is the entry of the arrow keys.
        private Control KeyboardStates()
        {
            var grid = new Grid { Margin = new Thickness(8) };
            grid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(100)));
            foreach (var _ in KeyStates)
                grid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(150)));

            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            for (var column = 0; column < KeyStates.Length; column++)
                grid.Children.Add(At(Header(KeyStates[column].Header), 0, column + 1));

            var kinds = new (string Name, Func<KeyState, Control?> Make)[] { ("List entry", ListEntry), ("Menu entry", MenuEntry) };
            for (var row = 0; row < kinds.Length; row++)
            {
                grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                grid.Children.Add(At(Header(kinds[row].Name), row + 1, 0));
                for (var column = 0; column < KeyStates.Length; column++)
                    if (kinds[row].Make(KeyStates[column].State) is { } control)
                        grid.Children.Add(At(control, row + 1, column + 1));
            }

            var holder = new StackPanel { Spacing = 4 };
            holder.Children.Add(grid);
            holder.Children.Add(new TextBlock
            {
                Text = "The tree entry is in the Studio. This section shows the list entry and the menu entry only.",
                Opacity = 0.7,
                Margin = new Thickness(8, 0, 8, 8),
            });
            return Frame("Keyboard states", "keyboard", holder);
        }

        // A list entry (the theme of the type ListBoxItem). A list entry has no cursor.
        private static Control? ListEntry(KeyState state)
        {
            if (state is KeyState.Cursor or KeyState.CursorSelected or KeyState.CursorUnfocused)
                return null;

            var item = new ListBoxItem { Content = "Entry" };
            var list = new ListBox { Width = 140, Height = 34, HorizontalAlignment = HorizontalAlignment.Left };
            list.Items.Add(item);

            switch (state)
            {
                case KeyState.Hover:
                    Force(item, ":pointerover");
                    break;
                case KeyState.Disabled:
                    item.IsEnabled = false;
                    break;
            }

            return list;
        }

        // A context menu entry with a shortcut. A menu has no selection and no unfocused cursor.
        private static Control? MenuEntry(KeyState state)
        {
            if (state is KeyState.CursorSelected or KeyState.CursorUnfocused)
                return null;

            var entry = MenuEntrySample();
            switch (state)
            {
                case KeyState.Hover:
                    Force(entry, ":pointerover");
                    break;
                case KeyState.Cursor:
                    entry.IsSelected = true;
                    break;
                case KeyState.Disabled:
                    entry.IsEnabled = false;
                    break;
            }

            return OnCard(entry);
        }

        private static MenuItem MenuEntrySample() => new()
        {
            Theme = Theme("MenuItemContext"),
            Header = "Duplicate",
            InputGesture = new KeyGesture(Key.D, KeyModifiers.Control),
            Width = 140,
        };

        // Menus and tooltips lie on the popup card.
        private static Control OnCard(Control content) => new Border
        {
            Background = Brush("SurfacePopupBrush"),
            CornerRadius = new CornerRadius(4),
            HorizontalAlignment = HorizontalAlignment.Left,
            Child = content,
        };

        // A panel with the frame of the active area (class focuspanel and a BorderPositioned with the name surface). The class active
        // marks the active panel. The pointer over a panel shows the hover frame.
        private Control PanelFocus()
        {
            Control FocusPanel(string title, bool isActive)
            {
                var header = new Border
                {
                    Background = Brush("SurfaceWindowBrush"),
                    Padding = new Thickness(8),
                    Child = new TextBlock { Text = title },
                };

                var content = new DockPanel();
                DockPanel.SetDock(header, Dock.Top);
                content.Children.Add(header);
                content.Children.Add(new TextBox { Text = "Click to focus", Margin = new Thickness(8) });

                var panel = new Panel { Width = 220, Classes = { "focuspanel" } };
                PopupOwner.SetIsEnabled(panel, true);
                panel.Children.Add(new BorderPositioned { Name = "surface", Child = content });

                if (isActive)
                    panel.Classes.Add("active");
                return panel;
            }

            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, Margin = new Thickness(8) };
            row.Children.Add(FocusPanel("Active panel", true));
            row.Children.Add(FocusPanel("Other panel", false));
            return Frame("Panel focus frame","panelfocus", row);
        }

        // Key caps (ContentControlKeyCap) next to the shortcut text of a tooltip and of a menu entry, resting and hovered.
        private Control KeyCaps()
        {
            Control Cap(string key) => new ContentControl { Theme = Theme("ContentControlKeyCap"), Content = key };

            Control Pair(string name, Control sample, string key)
            {
                var pair = new StackPanel { Spacing = 4 };
                pair.Children.Add(Header(name));
                var line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
                line.Children.Add(sample);
                line.Children.Add(Cap(key));
                pair.Children.Add(line);
                return pair;
            }

            var hovered = MenuEntrySample();
            Force(hovered, ":pointerover");

            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 24, Margin = new Thickness(8) };
            row.Children.Add(Pair("Tooltip", new ToolTip { Content = new TipContent("Add", "Shift+A") }, "Shift+A"));
            row.Children.Add(Pair("Menu entry, resting", OnCard(MenuEntrySample()), "Ctrl+D"));
            row.Children.Add(Pair("Menu entry, hovered", OnCard(hovered), "Ctrl+D"));
            return Frame("Key caps and shortcut text", "keycaps", row);
        }

        // The hint strip (KeyHintStrip) under a panel, with the hints of the tree: idle, search, menu and grab.
        private Control HintStrips()
        {
            Control Strip(string name, params KeyHint[] hints)
            {
                var pair = new StackPanel { Spacing = 4, Width = 440 };
                pair.Children.Add(Header(name));
                pair.Children.Add(new KeyHintStrip { Content = new KeyHintContent(string.Empty, hints) });
                return pair;
            }

            var column = new StackPanel { Spacing = 12, Margin = new Thickness(8) };
            column.Children.Add(Strip("Idle", new KeyHint("Arrows", "move"), new KeyHint("Return", "select"), new KeyHint("E", "open"),
                new KeyHint("W", "menu"), new KeyHint("Shift+A", "add"), new KeyHint("Ctrl+Z", "undo")));
            column.Children.Add(Strip("Search", new KeyHint("Return", "next"), new KeyHint("Shift+Return", "previous"),
                new KeyHint("Down", "to tree"), new KeyHint("Escape", "clear")));
            column.Children.Add(Strip("Menu open", new KeyHint("Escape", "close")));
            column.Children.Add(Strip("Grab", new KeyHint(new[] { "Click", "Return" }, "place"), new KeyHint(new[] { "Right click", "Escape" }, "cancel"),
                new KeyHint("Arrows", "valid places"), new KeyHint("E", "open entry")));
            return Frame("Key hint strip", "hintstrip", column);
        }

        // The gradient editor (EditorRamp) on the default stops, black to white.
        private Control RampEditor()
        {
            var editor = new EditorRamp { Caption = "Ramp", Ramp = RampEdit.Default(), Width = 260 };
            var holder = new StackPanel { Spacing = 4, Margin = new Thickness(8) };
            holder.Children.Add(editor);
            return Frame("Ramp editor", "ramp", holder);
        }

        // ------------------------------------------------------------------ states

        private static Control Cell(Control control, State state)
        {
            control.HorizontalAlignment = HorizontalAlignment.Left;
            control.VerticalAlignment = VerticalAlignment.Center;

            if (state is State.On or State.OnHover)
                SetOn(control);

            if (state is State.Hover or State.OnHover)
                Force(control, ":pointerover");
            else if (state == State.Pressed)
                Force(control, ":pointerover", ":pressed");

            return control;
        }

        private static void SetOn(Control control)
        {
            switch (control)
            {
                case ToggleButton toggle:
                    toggle.IsChecked = true;
                    break;
                case ListBox list:
                    list.SelectedIndex = 0;
                    break;
                case ComboBoxItem item:
                    item.IsSelected = true;
                    break;
                // An open list would cover the grid, so the toggle of the box takes the look of open only.
                case ComboBox combo:
                    Force(combo, ":checked");
                    break;
            }
        }

        // The focus binding sets the class pressed on the frame BorderInput. Forcing :focus does not set it, so this does.
        private static void ForceFramePressed(Control control)
        {
            var frameTheme = Theme("BorderInput");
            void Apply()
            {
                foreach (var frame in control.GetSelfAndVisualDescendants().OfType<BorderPositioned>())
                    if (frame.Theme == frameTheme)
                        frame.Classes.Set("pressed", true);
            }

            var passes = 0;
            void OnLayout(object? sender, EventArgs e)
            {
                Apply();
                if (++passes >= 8)
                    control.LayoutUpdated -= OnLayout;
            }

            control.LayoutUpdated += OnLayout;
        }

        // The pseudo classes go on the control and on every part of its template. The parts of a template exist
        // only after some layout passes, so this runs again for the first layout passes.
        private static void Force(Control control, params string[] pseudoClasses)
        {
            void Apply()
            {
                foreach (var part in control.GetSelfAndVisualDescendants().OfType<Control>())
                    foreach (var name in pseudoClasses)
                        ((IPseudoClasses)part.Classes).Set(name, true);
            }

            var passes = 0;
            void OnLayout(object? sender, EventArgs e)
            {
                Apply();
                if (++passes >= 8)
                    control.LayoutUpdated -= OnLayout;
            }

            control.LayoutUpdated += OnLayout;
        }
    }
}
