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
using CMiX.UI.Controls.Pickers;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.UI.Popups.Input;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;
using Blur = CMiX.Core.Texturing.Filters.Blur;
using Entity = CMiX.Core.Compositing.Entity;
using FFTModulator = CMiX.Core.Modulation.Modulators.FFTModulator;
using RandomModulator = CMiX.Core.Modulation.Modulators.RandomModulator;

namespace CMiX.Studio.Avalonia.Tests
{
    // Every popup opener of the Studio, as in Blender: a press opens the popup, a drag to an entry and the release pick the entry
    // and close the popup. A click on the opener keeps the popup open, and a click on an entry picks it.
    // A case that fails today is in Known with its reason. Its test passes while it still fails, and fails when it starts to pass.
    public class PressReleaseTests : IDisposable
    {
        private const string PressDragRelease = "press, drag, release";
        private const string ClickThenClickEntry = "click, click an entry";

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

        // An opener on screen. Entries is null when the popup has no entry to pick.
        private sealed class Shown
        {
            public Window Window { get; init; } = null!;
            public Control Opener { get; init; } = null!;
            public MouseButton Button { get; init; } = MouseButton.Left;
            public Func<bool> IsOpen { get; init; } = null!;
            public Func<IEnumerable<Control>>? Entries { get; init; }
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
        public void PressAndClick_AnOpener_OpenThePopupAndPickAnEntry(string opener)
        {
            var failures = new List<string>();
            Check(opener, PressDragRelease, PressDragReleaseFailure(Show(opener)), failures);
            Check(opener, ClickThenClickEntry, ClickThenClickEntryFailure(Show(opener)), failures);

            Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
        }

        [Fact]
        public void Known_EveryKey_NamesAnOpenerAndACase()
        {
            var keys = OpenerNames.SelectMany(opener => new[] { $"{opener}: {PressDragRelease}", $"{opener}: {ClickThenClickEntry}" }).ToList();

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

        // A press opens the popup. A drag to an entry that is not under the pointer and the release pick it and close the popup.
        private static string? PressDragReleaseFailure(Shown shown)
        {
            PopupMouse.Press(shown.Window, shown.Opener, shown.Button);
            if (!shown.IsOpen())
                return "the press does not open the popup";

            if (shown.Entries == null)
            {
                PopupMouse.Release(shown.Window, shown.Opener, shown.Button);
                return null;
            }

            var entry = EntryAwayFromThePress(shown);
            if (entry == null)
                return "the popup has no entry away from the press";

            PopupMouse.MoveTo(shown.Window, entry, shown.Button);
            PopupMouse.Release(shown.Window, entry, shown.Button);
            if (!shown.Picked())
                return "the release on the entry does not pick it";
            if (shown.IsOpen())
                return "the popup stays open after the pick";
            return null;
        }

        // A click on the opener opens the popup and keeps it open. A click on an entry picks it.
        private static string? ClickThenClickEntryFailure(Shown shown)
        {
            PopupMouse.Click(shown.Window, shown.Opener, shown.Button);
            if (!shown.IsOpen())
                return "the click does not keep the popup open";

            if (shown.Entries == null)
                return null;

            var entry = EntryAwayFromThePress(shown);
            if (entry == null)
                return "the popup has no entry away from the press";

            PopupMouse.ClickEntry(entry);
            if (!shown.Picked())
                return "the click on the entry does not pick it";
            return null;
        }

        // The first entry that is more than PickDistance away from the middle of the opener, where the press was.
        private static Control? EntryAwayFromThePress(Shown shown)
        {
            var press = shown.Opener.PointToScreen(new Point(shown.Opener.Bounds.Width / 2, shown.Opener.Bounds.Height / 2));
            foreach (var entry in shown.Entries!())
            {
                var topLeft = entry.PointToScreen(default);
                var bottomRight = entry.PointToScreen(new Point(entry.Bounds.Width, entry.Bounds.Height));
                var box = new Rect(topLeft.X, topLeft.Y, bottomRight.X - topLeft.X, bottomRight.Y - topLeft.Y).Inflate(PopupPressDrag.PickDistance);
                if (!box.Contains(new Point(press.X, press.Y)))
                    return entry;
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
                Entries = () => ComposableEntriesOf(view.MenuAddPanel.List, window),
                Picked = () => scene.Project.CompositionManager.ManagerData.Items.Count != compositions
                    || scene.B.LayerManager.ManagerData.Items.Count != layers,
            };
        }

        // Every add is in the card of its kind. The card of Composable opens, as a hover on its entry opens it.
        private static IEnumerable<Control> ComposableEntriesOf(ListGroupedSearch list, Window window)
        {
            var composable = list.Groups!.First();
            list.Card.Open(composable, list.EntryOf(composable)!);
            window.Settle();
            return list.Card.EntryVisuals;
        }

        // The dot of the assign button of a Blur, with a Random and an FFT modulator. A pick assigns another output.
        // The menu opens under the dot. With an assigned output, the entry of that output is checked.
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
                Entries = () => window.GetVisualDescendants().OfType<MenuItem>()
                    .Where(entry => entry.DataContext is ModulatorOutputChoice { Selection: not null, IsAssigned: false }),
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
            var view = new SettingsSync { DataContext = provider.GetRequiredService<SyncSetup>() };
            var window = ShowWindow(view, 400, 600);
            var button = view.FindControl<Button>("syncButton")!;
            var pull = ((MenuFlyout)button.Flyout!).Items.OfType<MenuItem>().Single(entry => (string?)entry.Header == "Pull");
            var pulls = 0;
            pull.DataContext = new { Peer = new { PullCommand = new RelayCommand(() => pulls++), IsJoined = false } };

            return new Shown
            {
                Window = window,
                Opener = button,
                IsOpen = () => button.Flyout.IsOpen,
                Entries = () => new[] { pull },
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
                Entries = () => Enumerable.Range(1, 4).Select(combo.ContainerFromIndex).OfType<Control>(),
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
                Entries = () => Enumerable.Range(0, picker.ItemCount).Where(index => index != picker.SelectedIndex)
                    .Select(picker.ContainerFromIndex).OfType<Control>(),
                Picked = () => !ReferenceEquals(PanelChoice.Tabs, TestServiceProviderFactory.ChoiceAt(viewModel, PanelSidePosition.Left)),
            };
        }

        // The swatch of a color selector. The picker has no entry to pick.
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
            var popup = selector.FindControl<ToggleButton>("popupToggle")!.GetLogicalDescendants().OfType<Popup>().Single();

            return new Shown { Window = window, Opener = selector.FindControl<ToggleButton>("popupToggle")!, IsOpen = () => popup.IsOpen };
        }

        // A ToggleButtonPopup with two entries in its popup. An entry of a popup is a ButtonItem.
        private Shown ShowToggleButtonPopup()
        {
            var runs = 0;
            var entryTheme = (ControlTheme)Application.Current!.FindResource("ButtonItem")!;
            var other = new Button { Content = "Other", Theme = entryTheme };
            var run = new Button { Content = "Run", Command = new RelayCommand(() => runs++), Theme = entryTheme };
            var toggleButtonPopup = new ToggleButtonPopup
            {
                Content = "Add",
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
                Opener = toggleButtonPopup,
                IsOpen = () => popup.IsOpen,
                Entries = () => new Control[] { run },
                Picked = () => runs > 0,
            };
        }

        // The settings of the clock source. The view has no source, so the test shows the toggle. The settings have no entry to pick.
        private Shown ShowTempoSettings()
        {
            var view = new PanelTempo { Width = 380, VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Top };
            var window = ShowWindow(view, 400, 800);
            var toggle = view.FindControl<ToggleButton>("sourceSettingsToggle")!;
            toggle.IsVisible = true;
            window.Settle();
            var popup = toggle.GetLogicalDescendants().OfType<Popup>().Single();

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
                Entries = () => popup.Child!.GetVisualDescendants().OfType<Button>().Where(entry => entry.DataContext is IControl),
                Picked = () => manager.ManagerData.Items.Count > 0,
            };
        }

        // The color button of a Ramp. The picker has no entry to pick.
        private Shown ShowRamp()
        {
            var editor = new EditorRamp { Ramp = RampEdit.Default(), ResetCommand = new RelayCommand(() => { }), VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Top };
            var window = ShowWindow(new Border { Padding = new Thickness(20), Child = editor }, 340, 700);
            var toggle = editor.GetVisualDescendants().OfType<ToggleButton>().Single(part => part.Name == "PART_Color");
            var popup = toggle.GetLogicalDescendants().OfType<Popup>().Single();

            return new Shown { Window = window, Opener = toggle, IsOpen = () => popup.IsOpen };
        }

        // The Edit item of the main menu. A pick of Preferences opens the Preferences window.
        private Shown ShowMenuMain()
        {
            var (_, window, _) = windows.ShowMainWindow();
            window.Settle();
            var edit = MenuMainEntries.TopItem(window, "Edit");
            var preferences = edit.Items.OfType<MenuItem>().Single(item => (string?)item.Header == "Preferences");
            var menu = window.GetVisualDescendants().OfType<Views.Menus.MenuMain>().Single();
            var flyout = FlyoutBase.GetAttachedFlyout(menu.FindControl<Border>("preferencesHost")!)!;
            closes.Add(edit.Close);
            closes.Add(flyout.Hide);

            return new Shown
            {
                Window = window,
                Opener = edit,
                IsOpen = () => edit.IsSubMenuOpen,
                Entries = () => new Control[] { preferences },
                Picked = () => flyout.IsOpen,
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
                Entries = () => value.ContextMenu!.Items.OfType<MenuItem>().Where(item => (string?)item.Header == "Reset"),
                Picked = () => resets > 0,
            };
        }
    }
}
