// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core;
using CMiX.Core.Modulation;
using CMiX.Core.Networking;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.ViewModels;
using CMiX.Studio.Avalonia.Views.Lists;
using CMiX.Studio.Avalonia.Views.Panels;
using CMiX.Studio.Avalonia.Views.Settings;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Controls.ColorPicker;
using CMiX.UI.Controls.ColorRamp;
using CMiX.UI.Controls.Number;
using CMiX.UI.Popups;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;
using Blur = CMiX.Core.Texturing.Filters.Blur;
using Entity = CMiX.Core.Compositing.Entity;
using FFTModulator = CMiX.Core.Modulation.Modulators.FFTModulator;
using RandomModulator = CMiX.Core.Modulation.Modulators.RandomModulator;

namespace CMiX.Studio.Avalonia.Tests
{
    // Every popup opener of the Studio, as in Blender: a press opens the popup, a drag to a row and the release pick the row
    // and close the popup. A click on the opener keeps the popup open, and a click on a row picks it.
    // A case that fails today is in Known with its reason. Its test passes while it still fails, and fails when it starts to pass.
    public class PressReleaseTests : IDisposable
    {
        private const string PressDragRelease = "press, drag, release";
        private const string ClickThenClickRow = "click, click a row";

        private static readonly Dictionary<string, string> Known = new()
        {
        };

        private readonly TestWindows windows = new();
        private readonly List<Action> closes = new();

        public void Dispose()
        {
            for (var i = closes.Count - 1; i >= 0; i--)
                closes[i]();
            windows.Dispose();
        }

        // An opener on screen. Rows is null when the popup has no row to pick.
        private sealed class Shown
        {
            public Window Window { get; init; } = null!;
            public Control Opener { get; init; } = null!;
            public MouseButton Button { get; init; } = MouseButton.Left;
            public Func<bool> IsOpen { get; init; } = null!;
            public Func<IEnumerable<Control>>? Rows { get; init; }
            public Func<bool> Picked { get; init; } = () => false;
        }

        private static readonly string[] OpenerNames =
        {
            "TreeAdd", "ModulatorDot", "ModulatorDotAssigned", "ResolveSync", "ComboBox", "PanelSelector", "ColorPicker",
            "ToggleButtonPopup", "TempoSettings", "SlotSwap", "Ramp", "MenuMain", "ContextMenu",
        };

        public static IEnumerable<object[]> Openers => OpenerNames.Select(name => new object[] { name });

        [AvaloniaTheory]
        [MemberData(nameof(Openers))]
        public void PressAndClick_AnOpener_OpenThePopupAndPickARow(string opener)
        {
            var failures = new List<string>();
            Check(opener, PressDragRelease, PressDragReleaseFailure(Show(opener)), failures);
            Check(opener, ClickThenClickRow, ClickThenClickRowFailure(Show(opener)), failures);

            Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
        }

        [Fact]
        public void Known_EveryKey_NamesAnOpenerAndACase()
        {
            var keys = OpenerNames.SelectMany(opener => new[] { $"{opener}: {PressDragRelease}", $"{opener}: {ClickThenClickRow}" }).ToList();

            Assert.All(Known.Keys, key => Assert.Contains(key, keys));
        }

        private static void Check(string opener, string scenario, string? failure, List<string> failures)
        {
            var key = opener + ": " + scenario;
            if (Known.TryGetValue(key, out var reason))
            {
                if (failure == null)
                    failures.Add($"{key} passes now. Remove it from Known ({reason}).");
                return;
            }

            if (failure != null)
                failures.Add($"{key}: {failure}");
        }

        // A press opens the popup. A drag to a row that is not under the pointer and the release pick it and close the popup.
        private static string? PressDragReleaseFailure(Shown shown)
        {
            PopupMouse.Press(shown.Window, shown.Opener, shown.Button);
            if (!shown.IsOpen())
                return "the press does not open the popup";

            if (shown.Rows == null)
            {
                PopupMouse.Release(shown.Window, shown.Opener, shown.Button);
                return null;
            }

            var row = RowAwayFromThePress(shown);
            if (row == null)
                return "the popup has no row away from the press";

            PopupMouse.MoveTo(shown.Window, row, shown.Button);
            PopupMouse.Release(shown.Window, row, shown.Button);
            if (!shown.Picked())
                return "the release on the row does not pick it";
            if (shown.IsOpen())
                return "the popup stays open after the pick";
            return null;
        }

        // A click on the opener opens the popup and keeps it open. A click on a row picks it.
        private static string? ClickThenClickRowFailure(Shown shown)
        {
            PopupMouse.Click(shown.Window, shown.Opener, shown.Button);
            if (!shown.IsOpen())
                return "the click does not keep the popup open";

            if (shown.Rows == null)
                return null;

            var row = RowAwayFromThePress(shown);
            if (row == null)
                return "the popup has no row away from the press";

            PopupMouse.ClickRow(row);
            if (!shown.Picked())
                return "the click on the row does not pick it";
            return null;
        }

        // The first row that is more than PickDistance away from the middle of the opener, where the press was.
        private static Control? RowAwayFromThePress(Shown shown)
        {
            var press = shown.Opener.PointToScreen(new Point(shown.Opener.Bounds.Width / 2, shown.Opener.Bounds.Height / 2));
            foreach (var row in shown.Rows!())
            {
                var topLeft = row.PointToScreen(default);
                var bottomRight = row.PointToScreen(new Point(row.Bounds.Width, row.Bounds.Height));
                var box = new Rect(topLeft.X, topLeft.Y, bottomRight.X - topLeft.X, bottomRight.Y - topLeft.Y).Inflate(PopupPressDrag.PickDistance);
                if (!box.Contains(new Point(press.X, press.Y)))
                    return row;
            }

            return null;
        }

        private Shown Show(string opener) => opener switch
        {
            "TreeAdd" => ShowTreeAdd(),
            "ModulatorDot" => ShowModulatorDot(_ => { }),
            "ModulatorDotAssigned" => ShowModulatorDot(AssignRandomValue),
            "ResolveSync" => ShowResolveSync(),
            "ComboBox" => ShowComboBox(),
            "PanelSelector" => ShowPanelSelector(),
            "ColorPicker" => ShowColorPicker(),
            "ToggleButtonPopup" => ShowToggleButtonPopup(),
            "TempoSettings" => ShowTempoSettings(),
            "SlotSwap" => ShowSlotSwap(),
            "Ramp" => ShowRamp(),
            "MenuMain" => ShowMenuMain(),
            "ContextMenu" => ShowContextMenu(),
            _ => throw new ArgumentException(opener),
        };

        private Window ShowWindow(Control content, double width, double height)
        {
            var window = windows.Add(new Window { Content = content, Width = width, Height = height });
            window.Show();
            window.Settle();
            return window;
        }

        // The + of the tree, with the second composition selected. A pick adds an item to the project.
        private Shown ShowTreeAdd()
        {
            var scene = CreateScene();
            scene.Tree.SelectedNode = scene.Tree.CompositionNodes()[1];
            var view = new PanelProjectTree { DataContext = scene.Tree };
            var window = ShowWindow(view, 400, 900);
            closes.Add(() => view.MenuAddPanel.Close());
            var add = view.GetVisualDescendants().OfType<Button>().First(button => button.Name == "addButton");
            var compositions = scene.Project.CompositionManager.ManagerData.Items.Count;
            var layers = scene.B.LayerManager.ManagerData.Items.Count;

            return new Shown
            {
                Window = window,
                Opener = add,
                IsOpen = () => view.MenuAddPanel.IsOpen,
                Rows = () => view.MenuAddPanel.List.RowVisuals.Where(row => !row.Classes.Contains("header")),
                Picked = () => scene.Project.CompositionManager.ManagerData.Items.Count != compositions
                    || scene.B.LayerManager.ManagerData.Items.Count != layers,
            };
        }

        // The dot of the assign button of a Blur, with a Random and an FFT modulator. A pick assigns another output.
        // The menu opens under the dot. With an assigned output, the row of that output is checked.
        private Shown ShowModulatorDot(Action<Blur> prepare)
        {
            var provider = TestServiceProviderFactory.Create();
            var blur = (Blur)provider.GetRequiredService<ControlFactory>().Create(typeof(Blur));
            blur.ModulatorManager.AddItem(typeof(RandomModulator));
            blur.ModulatorManager.AddItem(typeof(FFTModulator));
            prepare(blur);

            var view = new Views.Blur { DataContext = blur };
            // The dot is at the right edge of the view. A window of the width of the screen holds the card, which stops at the edge of the screen.
            var window = ShowWindow(view, 1920, 900);
            var assign = view.GetVisualDescendants().OfType<ButtonModulatorAssign>().Single(button => button.DataContext == blur.Strength);
            var button = assign.FindControl<Button>("assignButton")!;
            var modulatorBefore = blur.Strength.BoundModulator;
            var outputBefore = blur.Strength.BoundOutputName;

            return new Shown
            {
                Window = window,
                Opener = button,
                IsOpen = () => button.Flyout!.IsOpen,
                Rows = () => window.GetVisualDescendants().OfType<MenuItem>()
                    .Where(row => row.DataContext is ModulatorOutputChoice { Selection: not null, IsAssigned: false }),
                Picked = () => blur.Strength.BoundModulator != modulatorBefore || blur.Strength.BoundOutputName != outputBefore,
            };
        }

        private static void AssignRandomValue(Blur blur)
        {
            var random = blur.ModulatorManager.ManagerData.Items.OfType<RandomModulator>().Single();
            blur.Strength.SetModulatorCommand.Execute(new ModulatorOutputSelection(random, random.Outputs.Single(output => output.Name == "Value")));
            TestServiceProviderFactory.Pump();
        }

        // Resolve Sync of the sync settings. Pull gets a peer of the test, so the pick replaces no project and reads no store.
        private Shown ShowResolveSync()
        {
            var provider = TestServiceProviderFactory.Create();
            var peer = provider.GetRequiredService<SyncPeer>();
            closes.Add(peer.Dispose);
            var view = new SettingsSync { DataContext = provider.GetRequiredService<SettingsSyncViewModel>() };
            var window = ShowWindow(view, 400, 600);
            var button = view.FindControl<Button>("syncButton")!;
            var pull = ((MenuFlyout)button.Flyout!).Items.OfType<MenuItem>().Single(row => (string?)row.Header == "Pull");
            var pulls = 0;
            pull.DataContext = new { Peer = new { PullCommand = new RelayCommand(() => pulls++), IsJoined = false } };

            return new Shown
            {
                Window = window,
                Opener = button,
                IsOpen = () => button.Flyout.IsOpen,
                Rows = () => new[] { pull },
                Picked = () => pulls > 0,
            };
        }

        // A ComboBox of five values, the first one selected.
        private Shown ShowComboBox()
        {
            var combo = new ComboBox
            {
                Width = 200,
                ItemsSource = new[] { "A", "B", "C", "D", "E" },
                SelectedIndex = 0,
                HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Left,
                VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Top,
            };
            var window = ShowWindow(combo, 400, 400);

            return new Shown
            {
                Window = window,
                Opener = combo,
                IsOpen = () => combo.IsDropDownOpen,
                Rows = () => Enumerable.Range(1, 4).Select(combo.ContainerFromIndex).OfType<Control>(),
                Picked = () => combo.SelectedIndex != 0,
            };
        }

        // The picker of the left side of the main window, on the tabs.
        private Shown ShowPanelSelector()
        {
            var (_, window, viewModel) = windows.ShowMainWindow();
            TestServiceProviderFactory.ShowChoice(viewModel, PanelChoice.Tabs, PanelSidePosition.Left);
            window.Settle();
            var picker = TestServiceProviderFactory.PanelSideAt(window, PanelSidePosition.Left).FindControl<ComboBox>("picker")!;

            return new Shown
            {
                Window = window,
                Opener = picker,
                IsOpen = () => picker.IsDropDownOpen,
                Rows = () => Enumerable.Range(0, picker.ItemCount).Where(index => index != picker.SelectedIndex)
                    .Select(picker.ContainerFromIndex).OfType<Control>(),
                Picked = () => !ReferenceEquals(PanelChoice.Tabs, TestServiceProviderFactory.ChoiceAt(viewModel, PanelSidePosition.Left)),
            };
        }

        // The swatch of a color selector. The picker has no row to pick.
        private Shown ShowColorPicker()
        {
            var selector = new SelectorColor
            {
                Width = 120,
                Height = 40,
                HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Left,
                VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Top,
            };
            var window = ShowWindow(selector, 600, 700);
            var popup = selector.FindControl<Popup>("colorPickerPopup")!;

            return new Shown { Window = window, Opener = selector.FindControl<ToggleButton>("popupToggle")!, IsOpen = () => popup.IsOpen };
        }

        // A ToggleButtonPopup with two rows in its popup. A row of a popup is a ButtonItem, as in PanelAddTypes.
        private Shown ShowToggleButtonPopup()
        {
            var runs = 0;
            var rowTheme = (ControlTheme)Application.Current!.FindResource("ButtonItem")!;
            var other = new Button { Content = "Other", Theme = rowTheme };
            var run = new Button { Content = "Run", Command = new RelayCommand(() => runs++), Theme = rowTheme };
            var toggleButtonPopup = new ToggleButtonPopup
            {
                Caption = "Add",
                PopupContent = new StackPanel { Children = { other, run } },
                Width = 200,
                HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Left,
                VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Top,
            };
            var window = ShowWindow(toggleButtonPopup, 400, 400);
            var popup = toggleButtonPopup.GetLogicalDescendants().OfType<Popup>().Single();

            return new Shown
            {
                Window = window,
                Opener = toggleButtonPopup.FindControl<ToggleButton>("popupToggle")!,
                IsOpen = () => popup.IsOpen,
                Rows = () => new Control[] { run },
                Picked = () => runs > 0,
            };
        }

        // The settings of the clock source. The view has no source, so the test shows the toggle. The settings have no row to pick.
        private Shown ShowTempoSettings()
        {
            var view = new PanelTempo { Width = 380, VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Top };
            var window = ShowWindow(view, 400, 800);
            var toggle = view.FindControl<ToggleButton>("sourceSettingsToggle")!;
            toggle.IsVisible = true;
            window.Settle();
            var popup = ((Control)toggle.Parent!).GetLogicalDescendants().OfType<Popup>().Single();

            return new Shown { Window = window, Opener = toggle, IsOpen = () => popup.IsOpen };
        }

        // The swap toggle of a slot, with three entities in the repository. A pick adds one to the slot.
        private Shown ShowSlotSwap()
        {
            var provider = TestServiceProviderFactory.Create();
            var manager = provider.GetRequiredService<PrefabManager>();
            var factory = provider.GetRequiredService<ControlFactory>();
            var repository = new ObservableCollection<IControl>();
            for (var i = 0; i < 3; i++)
                repository.Add(factory.Create(typeof(Entity)));
            var view = new ListPrefabSlot { DataContext = manager, ItemsSource = repository, VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Top };
            var window = ShowWindow(view, 400, 600);
            var toggle = view.FindControl<ToggleButton>("swapToggle")!;
            var popup = view.GetLogicalDescendants().OfType<Popup>().Single();

            return new Shown
            {
                Window = window,
                Opener = toggle,
                IsOpen = () => popup.IsOpen,
                Rows = () => popup.Child!.GetVisualDescendants().OfType<Button>().Where(row => row.DataContext is IControl),
                Picked = () => manager.ManagerData.Items.Count > 0,
            };
        }

        // The color button of a Ramp. The picker has no row to pick.
        private Shown ShowRamp()
        {
            var editor = new EditorRamp { Ramp = RampEdit.Default(), ResetCommand = new RelayCommand(() => { }), VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Top };
            var window = ShowWindow(new Border { Padding = new Thickness(20), Child = editor }, 340, 700);
            var toggle = editor.GetVisualDescendants().OfType<ToggleButton>().Single(part => part.Name == "PART_Color");
            var popup = editor.GetVisualDescendants().OfType<Popup>().Single(part => part.Name == "PART_Popup");

            return new Shown { Window = window, Opener = toggle, IsOpen = () => popup.IsOpen };
        }

        // The Edit item of the main menu. A pick of Settings shows the settings on the right side.
        private Shown ShowMenuMain()
        {
            var (_, window, viewModel) = windows.ShowMainWindow();
            window.Settle();
            var edit = MenuMainRows.TopItem(window, "Edit");
            var settings = edit.Items.OfType<MenuItem>().Single(item => (string?)item.Header == "Settings");
            closes.Add(edit.Close);

            return new Shown
            {
                Window = window,
                Opener = edit,
                IsOpen = () => edit.IsSubMenuOpen,
                Rows = () => new Control[] { settings },
                Picked = () => ReferenceEquals(PanelChoice.Settings, TestServiceProviderFactory.ChoiceAt(viewModel, PanelSidePosition.Right)),
            };
        }

        // The menu of a value field on a right press. Copy is under the pointer. A pick of Reset runs the reset.
        private Shown ShowContextMenu()
        {
            var resets = 0;
            var value = new DragValue
            {
                Caption = "Position X",
                Minimum = 0,
                Maximum = 10,
                Width = 200,
                ResetCommand = new RelayCommand(() => resets++),
                HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Left,
                VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Top,
            };
            var window = ShowWindow(new Border { Padding = new Thickness(20), Child = value }, 400, 400);
            closes.Add(() => value.ContextMenu?.Close());

            return new Shown
            {
                Window = window,
                Opener = value,
                Button = MouseButton.Right,
                IsOpen = () => value.ContextMenu!.IsOpen,
                Rows = () => value.ContextMenu!.Items.OfType<MenuItem>().Where(item => (string?)item.Header == "Reset"),
                Picked = () => resets > 0,
            };
        }
    }
}
