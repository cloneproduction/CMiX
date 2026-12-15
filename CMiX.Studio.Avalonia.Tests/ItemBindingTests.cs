// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using CMiX.Core;
using CMiX.Core.BaseControls;
using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Rendering.Lights;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Compositing;
using CMiX.Studio.Avalonia.Views.Prefabs;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.Pickers;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Entries;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // A binding to a wrong name gives no error. The views that show an item show its name and its hidden state, and a rename writes back.
    // ListCardModifierTests, ButtonModulatorAssignTests and TogglesComposableTests hold the tests of the other three views.
    public class ItemBindingTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private static GenericValue<string> NameOf(IControl item) => ((IPrefab)item).Name;

        private static GenericValue<bool> HiddenOf(IControl item) => ((IPrefab)item).Hidden;

        private static IControl Create(Type type) =>
            TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(type);

        private static PrefabManager ListWith(Type type)
        {
            var list = TestServiceProviderFactory.Create().GetRequiredService<PrefabManager>();
            list.AddItem(type);
            return list;
        }

        private T Show<T>(T view) where T : Control
        {
            windows.Add(new Window { Content = view, Width = 400, Height = 600 }).Show();
            TestServiceProviderFactory.Pump();
            return view;
        }

        private static T Part<T>(Control view) where T : Control => view.GetVisualDescendants().OfType<T>().First();

        // The name that the view shows, a rename in the view, and a rename elsewhere.
        private static void AssertNameIsBound(IControl item, Func<string?> shown, Action<string> rename)
        {
            Assert.False(string.IsNullOrEmpty(NameOf(item).Value));
            Assert.Equal(NameOf(item).Value, shown());

            rename("Hero");
            TestServiceProviderFactory.Pump();
            Assert.Equal("Hero", NameOf(item).Value);

            NameOf(item).Value = "Villain";
            TestServiceProviderFactory.Pump();
            Assert.Equal("Villain", shown());
        }

        private static void AssertHiddenIsShown(IControl item, Func<bool> shown)
        {
            Assert.False(shown());

            HiddenOf(item).Value = true;
            TestServiceProviderFactory.Pump();

            Assert.True(shown());
        }

        [AvaloniaFact]
        public void Rename_InTheEntryOfAComposable_ChangesTheName()
        {
            var layer = Create(typeof(Layer));
            var entry = Part<EntryContent>(Show(new EntryComposable { DataContext = layer }));

            AssertNameIsBound(layer, () => entry.Text, name => entry.SetCurrentValue(EntryContent.TextProperty, name));
        }

        [AvaloniaFact]
        public void Hide_TheItemOfTheEntryOfAComposable_HidesTheEntry()
        {
            var layer = Create(typeof(Layer));
            var entry = Part<EntryContent>(Show(new EntryComposable { DataContext = layer }));

            AssertHiddenIsShown(layer, () => EntryState.GetIsHidden(entry));
        }

        [AvaloniaFact]
        public void Rename_InTheCardOfALayer_ChangesTheName()
        {
            var layers = ListWith(typeof(Layer));
            var card = Part<Card>(Show(new ListCardComposable { ItemType = typeof(Layer), DataContext = layers }));

            AssertNameIsBound(layers.SelectedItem, () => card.Title, name => card.SetCurrentValue(Card.TitleProperty, name));
        }

        [AvaloniaFact]
        public void Hide_TheLayerOfACard_ChecksTheCard()
        {
            var layers = ListWith(typeof(Layer));
            var card = Part<Card>(Show(new ListCardComposable { ItemType = typeof(Layer), DataContext = layers }));

            AssertHiddenIsShown(layers.SelectedItem, () => card.IsChecked);
        }

        // One type for each entry template of PrefabListItemTemplates that a list can show.
        public static TheoryData<Type> EntryTypes() => new()
        {
            typeof(TextEntity), typeof(Entity), typeof(FullscreenQuad), typeof(LightEntity), typeof(Camera),
            typeof(BubbleNoise), typeof(TrackingModulator), typeof(ColorPaletteModifier),
        };

        private EntryIcon EntryOf(PrefabManager list) =>
            Part<EntryIcon>(Show(new ListPrefabSlot { DataContext = list }));

        [AvaloniaTheory]
        [MemberData(nameof(EntryTypes))]
        public void Rename_InTheEntryOfASlot_ChangesTheName(Type type)
        {
            var list = ListWith(type);
            var entry = EntryOf(list);

            AssertNameIsBound(list.SelectedItem, () => entry.Title, name => entry.SetCurrentValue(EntryIcon.TitleProperty, name));
        }

        [AvaloniaTheory]
        [MemberData(nameof(EntryTypes))]
        public void Hide_InTheEntryOfASlot_HidesTheItem(Type type)
        {
            var list = ListWith(type);
            var entry = EntryOf(list);

            AssertHiddenIsShown(list.SelectedItem, () => entry.IsChecked);
            entry.SetCurrentValue(EntryIcon.IsCheckedProperty, false);
            TestServiceProviderFactory.Pump();

            Assert.False(HiddenOf(list.SelectedItem).Value);
        }

        [AvaloniaTheory]
        [MemberData(nameof(EntryTypes))]
        public void Solo_InTheEntryOfASlot_SolosTheItem(Type type)
        {
            var list = ListWith(type);
            var entry = EntryOf(list);
            var solo = ((IPrefab)list.SelectedItem).Solo;

            solo.Value = true;
            TestServiceProviderFactory.Pump();
            Assert.True(entry.IsSolo);

            entry.SetCurrentValue(EntryIcon.IsSoloProperty, false);
            TestServiceProviderFactory.Pump();

            Assert.False(solo.Value);
        }

        private SelectorPrefab ShowSelector(PrefabManager list) =>
            Show(new SelectorPrefab { DataContext = list, ItemsSource = list.ManagerData.Items });

        [AvaloniaFact]
        public void Rename_InTheNameBoxOfASelector_ChangesTheName()
        {
            var list = ListWith(typeof(BubbleNoise));
            var box = ShowSelector(list).GetVisualDescendants().OfType<TextBoxEditable>().Single(found => found.Name == "nameBox");

            AssertNameIsBound(list.SelectedItem, () => box.Text, name => box.SetCurrentValue(TextBoxEditable.TextProperty, name));
        }

        [AvaloniaFact]
        public void Open_TheListOfASelector_ShowsTheNameOfTheItem()
        {
            var list = ListWith(typeof(BubbleNoise));
            NameOf(list.SelectedItem).Value = "Hero";
            var comboBox = Part<ComboBox>(ShowSelector(list));

            comboBox.IsDropDownOpen = true;
            TestServiceProviderFactory.Pump();

            var entry = comboBox.ContainerFromIndex(0)!;
            Assert.Equal("Hero", Part<TextBlockTrimmed>(entry).Text);
        }

        [AvaloniaFact]
        public void Open_TheRepositoryOfASlot_ShowsTheNameOfTheItem()
        {
            var item = Create(typeof(Entity));
            NameOf(item).Value = "Hero";
            var view = Show(new ListPrefabSlot { DataContext = ListWith(typeof(Entity)), ItemsSource = new[] { item } });

            view.FindControl<ToggleButton>("swapToggle")!.IsChecked = true;
            TestServiceProviderFactory.Pump();

            var popup = view.GetLogicalDescendants().OfType<Popup>().Single();
            var texts = Part<ListPicker>(popup.Child!).GetVisualDescendants().OfType<TextBlock>().Select(text => text.Text);
            Assert.Contains("Hero", texts);
        }
    }
}
