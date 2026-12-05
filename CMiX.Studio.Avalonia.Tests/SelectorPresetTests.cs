// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Controls.Presets;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // The preset selector of a filter card: the name, the groups, the apply as one undo step and the modified dot.
    public class SelectorPresetTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        // The filter list of a layer, with one filter of the type, shown in a window with the context of the Studio.
        private sealed record Screen(PrefabManager Manager, Views.Controls.Layer.ListCardModifier View, Window Window)
        {
            public SelectorPreset Selector => View.GetVisualDescendants().OfType<SelectorPreset>().Single();

            public string ShownName => Selector.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Name == "presetName").Text!;
        }

        private Screen Show(Type filterType)
        {
            var provider = TestServiceProviderFactory.Create();
            var compositions = provider.GetRequiredService<PrefabManager>();
            compositions.AddItem(typeof(Composition));
            var composition = (Composition)compositions.SelectedItem;
            composition.LayerManager.AddItem(typeof(Layer));
            var manager = ((Layer)composition.LayerManager.SelectedItem).TextureModifierManager;
            manager.AddItem(filterType);

            var view = new Views.Controls.Layer.ListCardModifier { DataContext = manager, Caption = "Add", AddContent = new Button { Content = "the panel" } };
            var window = windows.Add(new Window { Content = view, Width = 400, Height = 800 });
            Views.Windows.WindowContext.SetContext(window, provider.GetRequiredService<Views.Windows.WindowContext>());
            window.Show();
            Dispatcher.UIThread.RunJobs();
            return new Screen(manager, view, window);
        }

        // Opens the dropdown and clicks the entry of the preset with the name.
        private static void Pick(Screen screen, string name)
        {
            var selector = screen.Selector;
            selector.Toggle.Open();
            Dispatcher.UIThread.RunJobs();
            var item = selector.List.Groups!.SelectMany(group => group.Items).Single(entry => entry.Text == name);
            PopupMouse.ClickEntry(selector.List.EntryOf(item)!);
            TestServiceProviderFactory.Pump();
        }

        [AvaloniaFact]
        public void Selector_OnAMosaic_ShowsNoPresetAndTheTwoGroups()
        {
            var screen = Show(typeof(Mosaic));

            Assert.True(screen.Selector.IsVisible);
            Assert.Equal("No preset", screen.ShownName);
            var group = Assert.Single(screen.Selector.Selection!.Groups);
            Assert.Equal("Factory", group.Header);
            Assert.Equal(18, group.Items.Count);
            Assert.False(screen.Selector.Selection.IsModified);
        }

        [AvaloniaFact]
        public void Selector_OnABlur_IsHidden()
        {
            var screen = Show(typeof(Blur));

            Assert.False(screen.Selector.IsVisible);
        }

        [AvaloniaFact]
        public void Pick_OfDots_SwapsTheFilterAndShowsItsName()
        {
            var screen = Show(typeof(Mosaic));
            var before = screen.Manager.ManagerData.Items[0];
            var steps = screen.Manager.UndoManager.StepCount;

            Pick(screen, "Dots");

            var applied = Assert.IsType<Mosaic>(screen.Manager.ManagerData.Items[0]);
            Assert.NotSame(before, applied);
            Assert.Equal("Dots", applied.PresetName);
            Assert.Equal(steps + 1, screen.Manager.UndoManager.StepCount);
            Assert.Same(applied, screen.Selector.DataContext);
            Assert.Equal("Dots", screen.ShownName);
            Assert.False(screen.Selector.Selection!.IsModified);
        }

        [AvaloniaFact]
        public void Pick_Twice_IsTwoUndoSteps()
        {
            var screen = Show(typeof(Mosaic));
            var steps = screen.Manager.UndoManager.StepCount;

            Pick(screen, "Dots");
            Pick(screen, "Tiles");

            Assert.Equal("Tiles", ((Mosaic)screen.Manager.ManagerData.Items[0]).PresetName);
            Assert.Equal(steps + 2, screen.Manager.UndoManager.StepCount);
            Assert.Equal("Tiles", screen.ShownName);
        }

        [AvaloniaFact]
        public void IsModified_AfterAPinChange_IsTrue()
        {
            var screen = Show(typeof(Mosaic));
            Pick(screen, "Dots");
            var mosaic = (Mosaic)screen.Manager.ManagerData.Items[0];

            screen.Manager.UndoManager.RecordAsOneStep(mosaic, () => mosaic.Roundness.Value = 0.5f);
            Dispatcher.UIThread.RunJobs();

            Assert.True(screen.Selector.Selection!.IsModified);
            Assert.True(screen.Selector.GetVisualDescendants().OfType<global::Avalonia.Controls.Shapes.Ellipse>().Single(dot => dot.Name == "modifiedDot").IsVisible);
        }

        [AvaloniaFact]
        public void IsModified_AfterAnUndo_IsFalse()
        {
            var screen = Show(typeof(Mosaic));
            Pick(screen, "Dots");
            var mosaic = (Mosaic)screen.Manager.ManagerData.Items[0];
            screen.Manager.UndoManager.RecordAsOneStep(mosaic, () => mosaic.Roundness.Value = 0.5f);
            Dispatcher.UIThread.RunJobs();

            screen.Manager.UndoManager.Undo();
            Dispatcher.UIThread.RunJobs();

            Assert.Same(mosaic, screen.Manager.ManagerData.Items[0]);
            Assert.False(screen.Selector.Selection!.IsModified);
        }
    }
}
