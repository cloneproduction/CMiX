// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.VisualTree;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Prefabs;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// Measures the texture list of the Map of a Displace, in the inspector: a click opens it, and a click on an entry picks the texture.
// The list holds every texture of the project: 5, 50 and 200. The measured part holds the input, the entries and their layout, and no drawing of a frame.
public class TextureListMeasureTests
{
    private const int WarmUpTurns = 5;

    [MeasureFact]
    public Task OpenAndPick_InTheTextureList_WritesTheTimes() => UiThread.Run(() =>
    {
        RunOn(MeasuredProject.Small, actions => ActionMeasure.WarmUp(actions, WarmUpTurns));
        RunOn(MeasuredProject.Small, actions => ActionMeasure.RunInTurn(actions));
        RunOn(MeasuredProject.Medium, actions => ActionMeasure.RunInTurn(actions));
        RunOn(MeasuredProject.Large, actions => ActionMeasure.RunInTurn(actions));
    });

    private static void RunOn(MeasuredProject project, Action<IReadOnlyList<ActionMeasure>> run)
    {
        using var screen = MeasuredScreen.Show(project);
        run(new Measures(screen).All());
    }

    private sealed class Measures
    {
        // The second entry is in view when the list opens.
        private const int PickedEntry = 1;

        private readonly MeasuredScreen screen;
        private readonly MeasuredInspector inspector;
        private readonly IReadOnlyList<ITextureSource> textures;
        private readonly PrefabManager filters;
        private readonly Displace displace;

        public Measures(MeasuredScreen screen)
        {
            this.screen = screen;
            inspector = new MeasuredInspector(screen);
            textures = screen.Provider.GetRequiredService<ControlRepository>().Textures;
            Assert.Equal(screen.Project.Layers, textures.Count);
            filters = MeasuredScreen.LayersOf(screen.Compositions[0])[0].TextureModifierManager;
            displace = (Displace)MeasuredKinds.Add(filters, typeof(Displace));
            displace.MapIsExpanded = true;
        }

        private ComboBox List => inspector.PartOf<SelectorPrefab>(displace.MapSelector).GetVisualDescendants().OfType<ComboBox>().Single();

        // One turn: a new view, its first open, a pick, the undo of the pick and an open again.
        public IReadOnlyList<ActionMeasure> All() =>
        [
            Measure("Open the texture list, the first time for a shown filter",
                () =>
                {
                    inspector.Show(filters.ManagerData.Items.OfType<Blur>().Single());
                    inspector.Show(displace);
                    AimAtTheClosedList();
                },
                AssertListIsOpen),
            Measure("Pick a texture in the list", () => inspector.AimAt(List.ContainerFromIndex(PickedEntry)!), AssertIsPicked),
            Measure("Open the texture list, after the first time",
                () =>
                {
                    screen.Undo();
                    screen.UndoManager.Clear();
                    AimAtTheClosedList();
                },
                AssertListIsOpen),
        ];

        private ActionMeasure Measure(string name, Action prepare, Action check) => new()
        {
            Project = screen.Project.Name,
            Name = $"{name}, {textures.Count} textures",
            Prepare = _ => prepare(),
            Act = _ => inspector.Click(),
            Check = _ => check(),
        };

        private void AimAtTheClosedList()
        {
            inspector.AimAt(List);
            Assert.False(List.IsDropDownOpen);
            Assert.Null(displace.MapSelector.SelectedItem);
            Assert.Null(List.SelectedItem);
        }

        private void AssertListIsOpen()
        {
            Assert.True(List.IsDropDownOpen);
            Assert.Equal(textures, List.Items);
            Assert.True(MeasuredInspector.IsShown(List.ContainerFromIndex(PickedEntry)!));
        }

        private void AssertIsPicked()
        {
            Assert.False(List.IsDropDownOpen);
            Assert.Same(textures[PickedEntry], displace.MapSelector.SelectedItem);
            Assert.Same(textures[PickedEntry], List.SelectedItem);
            Assert.Equal(1, screen.UndoManager.StepCount);
        }
    }
}
