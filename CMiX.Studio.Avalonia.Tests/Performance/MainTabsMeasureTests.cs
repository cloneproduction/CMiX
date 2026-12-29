// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.VisualTree;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Shell.Areas;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Entities;
using CMiX.Studio.Avalonia.Views.Prefabs;
using CMiX.UI.Controls.Collection;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using TextureView = CMiX.Studio.Avalonia.Views.Texture;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// Measures a click on the tab Entities and on the tab Textures of the right area. Each tab has a selected item, so its editor shows too.
// A new panel starts with the tab Entities, so AreaChoiceMeasureTests measures the first open of that tab.
// The measured part holds the input, the list, the editor and their layout, and no drawing of a frame.
public class MainTabsMeasureTests
{
    private const int WarmUpTurns = 3;

    // Each call makes a new panel with every entity, and that takes seconds on the large project. So there are few calls, and the 95th
    // percentile is the slowest call.
    private const int NewPanelCalls = 7;

    [MeasureFact]
    public Task Open_TheTabsOfTheEntitiesAndTheTextures_WritesTheTimes() => UiThread.Run(() =>
    {
        RunOn(MeasuredProject.Small, measures => ActionMeasure.WarmUp([measures.OpenInANewPanel(), .. measures.OpenEachAgain()], WarmUpTurns));
        RunOn(MeasuredProject.Medium, Measure);
        RunOn(MeasuredProject.Large, Measure);
    });

    private static void RunOn(MeasuredProject project, Action<Measures> run)
    {
        using var screen = MeasuredScreen.Show(project);
        run(new Measures(screen));
    }

    private static void Measure(Measures measures)
    {
        measures.OpenInANewPanel().RunWithNoWarmUp(NewPanelCalls);
        ActionMeasure.RunInTurn(measures.OpenEachAgain());
    }

    private sealed class Measures
    {
        private const string EntitiesIcon = "Geometry";
        private const string TexturesIcon = "Texture";

        private readonly MeasuredScreen screen;
        private readonly MeasuredInspector pointer;
        private readonly IReadOnlyList<IControl> entities;
        private readonly IReadOnlyList<IControl> textures;

        public Measures(MeasuredScreen screen)
        {
            this.screen = screen;
            pointer = new MeasuredInspector(screen);
            var repository = screen.Provider.GetRequiredService<ControlRepository>();
            entities = repository.Entities.Cast<IControl>().ToList();
            textures = repository.Textures.Cast<IControl>().ToList();
            Assert.Equal(2 * screen.Project.Layers, entities.Count);
            Assert.Equal(screen.Project.Layers, textures.Count);
            EntityManager.SelectedItem = entities[0];
            TextureManager.SelectedItem = textures[0];
            screen.UndoManager.Clear();
        }

        private PrefabManager EntityManager => screen.ViewModel.EntityManager;
        private PrefabManager TextureManager => screen.ViewModel.TextureManager;
        private TabControl Tabs => TestServiceProviderFactory.MainTabControl(screen.Window);

        // The tab Textures shows after it.
        public ActionMeasure OpenInANewPanel() => OpenTextures("the first time in a new panel", ShowNewPanel);

        public IReadOnlyList<ActionMeasure> OpenEachAgain() =>
        [
            Open<PanelEntity>("Entities", EntitiesIcon, "after the first time", entities, EntityManager, () => { }),
            OpenTextures("after the first time", () => { }),
        ];

        private ActionMeasure OpenTextures(string time, Action prepare) =>
            Open<TextureView>("Textures", TexturesIcon, time, textures, TextureManager, prepare);

        private ActionMeasure Open<TEditor>(string name, string icon, string time, IReadOnlyList<IControl> items, PrefabManager manager, Action prepare)
            where TEditor : Control => new()
        {
            Project = screen.Project.Name,
            Name = $"Open the tab {name}, {time}, {items.Count} items",
            Prepare = _ =>
            {
                prepare();
                Assert.False(TabOf(icon).IsSelected);
                pointer.AimAt(TabOf(icon));
            },
            Act = _ => pointer.Click(),
            Check = _ =>
            {
                Assert.True(TabOf(icon).IsSelected);
                var list = Assert.Single(ShownInTheTabs<ListBoxRepository>());
                var entries = list.FindControl<ListBoxCMiX>("itemsList")!;
                Assert.Equal(items.Count, entries.ItemCount);
                Assert.Contains(entries.GetRealizedContainers(), MeasuredInspector.IsShown);
                Assert.Same(items[0], manager.SelectedItem);
                Assert.Same(items[0], entries.SelectedItem);
                Assert.Same(items[0], Assert.Single(ShownInTheTabs<TEditor>()).DataContext);
            },
        };

        private void ShowNewPanel()
        {
            TestServiceProviderFactory.ShowChoice(screen.ViewModel, PanelChoice.Preview, PanelSidePosition.Right);
            TestServiceProviderFactory.ShowChoice(screen.ViewModel, PanelChoice.Tabs, PanelSidePosition.Right);
            Assert.True(TabOf(EntitiesIcon).IsSelected);
        }

        private TabRepository TabOf(string icon) => Tabs.Items.OfType<TabRepository>().Single(tab => tab.Icon == icon);

        private List<T> ShownInTheTabs<T>() where T : Control =>
            Tabs.GetVisualDescendants().OfType<T>().Where(MeasuredInspector.IsShown).ToList();
    }
}
