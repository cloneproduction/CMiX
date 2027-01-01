// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Texturing.Filters;
using CMiX.Foundation;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Layout;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views.Presets;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Panels;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// Measures the mixed load of a show: each frame does one step of each action that runs. The inspector shows a filter with 100 modulators,
// the beats tick, the sync is on and another Studio adds and removes items. Each scene plays one cycle again and again and takes back its
// edits. An error of the Studio does not stop the measure: the errors are in the report at the end, and they make the measure fail.
public class MixedLoadMeasureTests
{
    private const int Modulators = 100;
    private const int ModulatorsOfTheWarmUp = 10;

    // Each scene has 5 cases. The last cycle plays the first case again, so the first and the last cycle compare.
    private const int Cases = 5;
    private const int Cycles = Cases + 1;

    [MeasureFact]
    public Task Use_EverythingAtTheSameTime_WritesTheTimesAndFindsNoError() => UiThread.Run(() =>
    {
        // The end of a drag of the slider places the cursor. The real one stays where it is.
        using var cursor = new CursorSpy();
        using (var ignored = new MeasuredErrors())
        using (var load = MixedLoad.Show(MeasuredProject.Small, ModulatorsOfTheWarmUp, ignored))
            new Scenes(load, Cases).PlayAll(_ => { });

        using var errors = new MeasuredErrors();
        using (var load = MixedLoad.Show(MeasuredProject.Large, Modulators, errors))
        {
            var before = load.MemoryWithNoUndoSteps();
            new Scenes(load, Cycles).PlayAll(scene =>
            {
                scene.Write();
                scene.WriteMemory(load.MemoryAtTheStart, load.MemoryAtTheEnd);
            });
            SceneOf(load, "All scenes, no undo steps").WriteMemory(before, load.MemoryWithNoUndoSteps());
        }

        Assert.True(errors.IsEmpty, errors.Report);
    });

    private static FrameMeasure SceneOf(MixedLoad load, string name) => new() { Project = load.Screen.Project.Name, Scene = name };

    // What the other Studio removes while the mouse drags an entity.
    private enum RemovedInADrag { AnotherItem, TheDraggedItem, ItsLayer, TheLayerOfTheDrop, TheInspectedFilter }

    // What the other Studio removes while a popup or a section is open.
    private enum RemovedOwner { None, OfTheAddMenu, OfThePresetList, OfTheContextMenu, OfTheSection }

    private sealed class Scenes(MixedLoad load, int cycles)
    {
        private const int ScrollFrames = 20;
        private const int SliderFrames = 20;
        private const string InspectName = "inspect the filter with 100 modulators";

        // A drag of a slider starts after a few pixels.
        private const double DragStart = 10;

        private readonly MeasuredScreen screen = load.Screen;
        private readonly MeasuredOtherStudio other = load.Other;
        private readonly MeasuredTreeDrag drag = new(load.Screen);
        private readonly MeasuredTreeAdd add = new(load.Screen);

        private static double[] ScrollParts => [0, 0.5, 0.9, 0.25, 0.75];

        private Composition First => screen.Compositions[0];

        private Composition Last => screen.Compositions[^1];

        public void PlayAll(Action<FrameMeasure> isPlayed)
        {
            Play("1. Scroll the tree while items come and go", ScrollTheTree, isPlayed);
            Play("2. Drag a slider while another Studio adds and removes", _ => DragTheSlider(), isPlayed);
            Play("3. Drag an entity while another Studio removes", DragAnEntity, isPlayed);
            Play("4. Open popups and sections while items come and go", OpenThePopups, isPlayed);
        }

        private void Play(string name, Action<int> playCase, Action<FrameMeasure> isPlayed)
        {
            var scene = SceneOf(load, name);
            load.Play(scene, cycles, cycle => playCase(cycle % Cases));
            isPlayed(scene);
        }

        // The layer 0 holds the filter with the modulators. The small project has 5 layers.
        private Layer LayerOf(int number) => MeasuredScreen.LayersOf(First)[1 + number % (MeasuredScreen.LayersOf(First).Count - 2)];

        private Layer LayerAfter(IControl layer) => MeasuredScreen.LayersOf(First)[First.LayerManager.ManagerData.Items.IndexOf(layer) + 1];

        // Two Studios add to one list, and each one takes its layer away again. The other Studio adds one frame earlier: two adds to one
        // list in the same frame can give another order in each Studio (docs/sync.md).
        private void ScrollTheTree(int part)
        {
            var composition = screen.Compositions[part % screen.Compositions.Count];
            screen.View.Context.ScrollTo(screen.View.Scroller.Extent.Height * ScrollParts[part]);
            screen.MoveTo(screen.Window.CenterOf(screen.View.Scroller));
            load.Settle();

            IControl theirs = null!;
            IControl theirFilter = null!;
            Layer own = null!;
            for (var frame = 0; frame < ScrollFrames; frame++)
            {
                var step = frame % 10;
                if (step == 0)
                    load.OtherStudio("another Studio adds a layer", () => theirs = other.AddLayer(composition, 3));
                if (step == 4)
                    load.OtherStudio("another Studio adds a filter", () => theirFilter = other.AddFilter(theirs));
                if (step == 7)
                    load.OtherStudio("another Studio removes a filter", () => other.Remove(theirFilter));
                if (step == 9)
                    load.OtherStudio("another Studio removes a layer", () => other.Remove(theirs));

                var wheel = new FrameAction("turn the wheel", () => screen.Input.WheelDown(screen.Window.CenterOf(screen.View.Scroller)));
                switch (step)
                {
                    case 1:
                        load.Frame(wheel, new FrameAction("add a layer", () => composition.LayerManager.Edits.AddItemAt(typeof(Layer), 1, item => own = (Layer)item)));
                        break;
                    case 3:
                        load.Frame(wheel, new FrameAction("add a filter", () => own.TextureModifierManager.Edits.AddItem(typeof(Blur))));
                        break;
                    case 6:
                        load.Frame(wheel, new FrameAction("remove a filter", () => own.TextureModifierManager.Edits.RemoveItem(own.TextureModifierManager.ManagerData.Items[0])));
                        break;
                    case 8:
                        load.Frame(wheel, new FrameAction("remove a layer", () => composition.LayerManager.Edits.RemoveItem(own)));
                        break;
                    default:
                        load.Frame(wheel);
                        break;
                }
            }
        }

        private void DragTheSlider()
        {
            var value = load.ModulatedFilter.Amount;
            var slider = load.Inspector.GetVisualDescendants().OfType<SliderCMiX>().Single(shown => ReferenceEquals(shown.DataContext, value));
            slider.BringIntoView();
            load.Settle();
            var track = slider.GetVisualDescendants().OfType<Border>().First(part => part.Name == "sliderBorder");
            var press = track.TranslatePoint(new Point(DragStart, track.Bounds.Height / 2), screen.Window)!.Value;
            screen.MoveTo(press);

            IControl layer = null!;
            IControl filter = null!;
            var point = press;
            for (var frame = 0; frame < SliderFrames; frame++)
            {
                if (frame % 8 == 2 && frame < SliderFrames - 8)
                    load.OtherStudio("another Studio adds a layer", () => layer = other.AddLayer(First, 2));
                if (frame % 8 == 4)
                    load.OtherStudio("another Studio adds a filter", () => filter = other.AddFilter(layer));
                if (frame % 8 == 6)
                    load.OtherStudio("another Studio removes a filter", () => other.Remove(filter));
                if (frame % 8 == 0 && frame > 0)
                    load.OtherStudio("another Studio removes a layer", () => other.Remove(layer));

                if (frame == 0)
                {
                    load.Frame(new FrameAction("press the slider", () => screen.Input.Press(press)));
                    continue;
                }

                if (frame == SliderFrames - 1)
                {
                    load.Frame(new FrameAction("release the slider", () => screen.Input.Release(point)));
                    continue;
                }

                var before = value.Value;
                point = point.WithX(press.X + DragStart + 2 * frame);
                load.Frame(new FrameAction("drag the slider", () => screen.Input.Drag(point)));
                load.Check("The slider does not follow the mouse", () =>
                {
                    Assert.True(value.Value > before);
                    Assert.Equal(value.Value, (float)slider.Value);
                });
            }

            value.Value = 0;
        }

        private void DragAnEntity(int number)
        {
            var removed = (RemovedInADrag)number;
            var layer = LayerOf(number);
            var target = LayerAfter(layer);
            var entity = layer.ModelEntityManager.ManagerData.Items[1];
            drag.Ready([entity]);
            TestWindows.StopPendingTimers();

            load.Frame(new FrameAction("start the drag", drag.Start));
            var scrolled = screen.View.Scroller.Offset.Y;
            var endsTheDrag = removed is RemovedInADrag.TheDraggedItem or RemovedInADrag.ItsLayer;
            var isOver = false;
            IReadOnlyList<Point> points = [];

            for (var frame = 1; frame <= 12; frame++)
            {
                if (frame == 3)
                    load.OtherStudio("another Studio adds a layer", () => other.AddLayer(Last, 0));
                if (frame == 5)
                    load.OtherStudio("another Studio removes a layer", () => other.Remove(Last.LayerManager.ManagerData.Items[0]));
                if (frame == 8 && removed != RemovedInADrag.TheLayerOfTheDrop)
                    RemoveInTheDrag(removed, entity, layer, target);

                // The tree scrolls by itself during a drag, so each point is new.
                if (frame == 12)
                {
                    screen.View.Context.ScrollTo(scrolled);
                    load.Settle();
                }

                // After the end of the drag the mouse moves on over the same points, with the button down.
                if (!isOver)
                    points = drag.PlacesInView().Select(drag.PointOf).ToList();
                var point = frame == 12 && !isOver ? drag.PointOf(LandingPlace()) : points[frame % points.Count];
                load.Frame(new FrameAction("move the drag", () => drag.MoveWithNoLayout(point)));
                isOver = endsTheDrag && frame >= 8;
                CheckTheDragOrItsEnd();
            }

            if (!isOver)
                Assert.Equal(LandingPlace(), drag.Picked);

            // The mouse does not move between the removal of the layer and the drop.
            if (removed == RemovedInADrag.TheLayerOfTheDrop)
                RemoveInTheDrag(removed, entity, layer, target);
            load.Frame();
            CheckTheDragOrItsEnd();

            var step = screen.UndoManager.LastStep;
            load.Frame(new FrameAction("drop", drag.Release));
            if (removed is not (RemovedInADrag.TheDraggedItem or RemovedInADrag.ItsLayer) && !load.IsInTheProject(entity))
                load.Error($"The entity is lost after the drop. The other Studio removed: {removed}");
            if (removed is RemovedInADrag.TheDraggedItem or RemovedInADrag.ItsLayer && load.IsInTheProject(entity))
                load.Error($"The drop brings a removed entity back. The other Studio removed: {removed}");

            if (isOver && !ReferenceEquals(step, screen.UndoManager.LastStep))
                load.Error($"The release after the end of the drag changes the project. The other Studio removed: {removed}");

            if (!ReferenceEquals(step, screen.UndoManager.LastStep))
                load.Frame(new FrameAction("undo the drop", UndoOwnStep));
            load.OtherStudio("another Studio undoes the removal", other.UndoRemoval);
            load.Frame();
            if (removed == RemovedInADrag.TheInspectedFilter)
                load.Frame(InspectTheModulators());
            load.Frame();

            // The place moves with each change of the tree.
            TreePlace LandingPlace() => drag.PlaceAt(target.ModelEntityManager, 0);

            void CheckTheDragOrItsEnd()
            {
                if (isOver)
                    CheckTheDragIsOver();
                else
                    CheckTheDrag();
            }
        }

        private void RemoveInTheDrag(RemovedInADrag removed, IControl entity, Layer layer, Layer target)
        {
            var item = removed switch
            {
                RemovedInADrag.TheDraggedItem => entity,
                RemovedInADrag.ItsLayer => layer,
                RemovedInADrag.TheLayerOfTheDrop => target,
                RemovedInADrag.TheInspectedFilter => load.ModulatedFilter,
                _ => target.TextureModifierManager.ManagerData.Items[^1],
            };
            load.OtherStudio($"another Studio removes {removed}", () => other.RemoveForNow(item));
        }

        private void CheckTheDragIsOver()
        {
            if (!drag.IsRunning)
                return;

            load.Error("The drag goes on after its item left the project");
            CheckTheDrag();
        }

        private void CheckTheDrag()
        {
            if (!drag.IsRunning)
            {
                load.Error("The drag ended, but its item is in the project");
                return;
            }

            if (drag.Drag.Nodes.Nodes.Any(node => !load.IsInTheTree(node)))
                load.Error("The drag still holds a removed item");
            if (drag.Drag.Look is { } look && !load.IsInTheTree(look.Candidate.Slot.Target))
                load.Error("The drag still offers a place at a removed item");
            if (screen.View.Entries.Controls.RealizedEntries.Any(entry => entry.DataContext is TreeNode node && !load.IsInTheTree(node)))
                load.Error("The tree shows a removed item during the drag");
        }

        private void OpenThePopups(int number)
        {
            var removed = (RemovedOwner)number;

            // The Add menu leaves the inspected filter, and each new view of its 100 modulators takes seconds.
            if (removed is RemovedOwner.None or RemovedOwner.OfTheAddMenu)
                UseTheAddMenu(removed, LayerOf(number));
            UseThePresetList(removed);
            UseTheContextMenu(removed, LayerOf(number));
            UseASection(removed);
        }

        private void UseTheAddMenu(RemovedOwner removed, Layer target)
        {
            add.Select(target);
            load.Frame(new FrameAction("open the Add menu", () => screen.Tree.ViewCommands.AddAtTargetCommand.Execute(null)));
            Assert.True(screen.View.MenuAddPanel.IsOpen);
            foreach (var letter in "blur")
            {
                if (letter == 'u')
                    RemoveTheOwner(removed == RemovedOwner.OfTheAddMenu, target);
                load.Frame(new FrameAction("type in the Add menu", () => screen.Input.Type(letter.ToString())));
            }

            var step = screen.UndoManager.LastStep;
            load.Frame(new FrameAction("add a filter with the Add menu", () => screen.Input.PressKey(Key.Enter, PhysicalKey.Enter)));
            add.AssertMenuIsClosed();
            if (screen.Tree.Inspector.InspectedNode?.Item is not Blur blur || !load.IsInTheProject(blur))
                load.Error($"The Add menu did not add the filter to the project. The other Studio removed the target: {removed == RemovedOwner.OfTheAddMenu}");
            if (!ReferenceEquals(step, screen.UndoManager.LastStep))
                load.Frame(new FrameAction("undo the add", UndoOwnStep));
            TakeBackTheRemoval();
            load.Frame(InspectTheModulators());
        }

        private void UseThePresetList(RemovedOwner removed)
        {
            var filter = load.ModulatedFilter;
            var presets = load.Inspector.GetVisualDescendants().OfType<SelectorPreset>().Single();
            var point = PointInViewOf(presets.Toggle);
            load.Frame(new FrameAction("open the preset list", () => screen.Input.Click(point)));
            Assert.True(presets.Toggle.IsChecked);
            Assert.True(presets.List.IsEffectivelyVisible);

            RemoveTheOwner(removed == RemovedOwner.OfThePresetList, filter);
            load.Frame();
            if (removed == RemovedOwner.OfThePresetList && presets.Toggle.IsChecked == true && presets.List.IsEffectivelyVisible)
                load.Error("The preset list of a removed filter is still open");
            load.Frame(new FrameAction("close the preset list", () => screen.Input.Click(point)));
            Assert.False(presets.Toggle.IsChecked);
            TakeBackTheRemoval();
            if (removed == RemovedOwner.OfThePresetList)
                load.Frame(InspectTheModulators());
        }

        private void UseTheContextMenu(RemovedOwner removed, Layer target)
        {
            var point = screen.PointAt(screen.NodeOf(target));
            load.Frame(new FrameAction("open the context menu", () => screen.Input.RightClick(point)));
            var menu = screen.View.Menu!;
            Assert.True(menu.IsOpen);

            RemoveTheOwner(removed == RemovedOwner.OfTheContextMenu, target);
            load.Frame();
            if (removed == RemovedOwner.OfTheContextMenu && menu.IsOpen)
                load.Error("The context menu of a removed layer is still open");
            load.Frame(new FrameAction("close the context menu", () => screen.Input.PressKey(Key.Escape, PhysicalKey.Escape)));
            Assert.False(menu.IsOpen);
            TakeBackTheRemoval();
        }

        private void UseASection(RemovedOwner removed)
        {
            var section = load.Inspector.GetVisualDescendants().OfType<ExpanderIndented>().Single(shown => Equals(shown.Header, "Transform"));
            var toggle = section.GetVisualDescendants().OfType<ToggleButton>().First(part => part.Name == "PART_toggle");
            var point = PointInViewOf(toggle.GetVisualDescendants().OfType<Chevron>().First(part => part.IsEffectivelyVisible));
            var isOpen = section.IsExpanded;
            load.Frame(new FrameAction("open or close a section", () => screen.Input.Click(point)));
            Assert.NotEqual(isOpen, section.IsExpanded);

            // The section goes back before the removal, else the undo of the other Studio brings the filter back with another section.
            load.Frame(new FrameAction("open or close a section", () => screen.Input.Click(point)));
            RemoveTheOwner(removed == RemovedOwner.OfTheSection, load.ModulatedFilter);
            load.Frame();
            TakeBackTheRemoval();
            if (removed == RemovedOwner.OfTheSection)
                load.Frame(InspectTheModulators());
        }

        // The other Studio removes the owner of the popup, else a filter that nobody uses.
        private void RemoveTheOwner(bool isOwner, IControl owner)
        {
            var item = isOwner ? owner : MeasuredScreen.LayersOf(Last)[^1].TextureModifierManager.ManagerData.Items[^1];
            var name = isOwner ? $"another Studio removes the {owner.GetType().Name} in use" : "another Studio removes a filter";
            load.OtherStudio(name, () => other.RemoveForNow(item));
        }

        private void TakeBackTheRemoval()
        {
            load.OtherStudio("another Studio undoes the removal", other.UndoRemoval);
            load.Frame();
        }

        private void UndoOwnStep() => screen.ViewModel.UndoCommand.Execute(null);

        private FrameAction InspectTheModulators() => new(InspectName, () => screen.Tree.Inspector.Inspect(screen.NodeOf(load.ModulatedFilter)));

        private Point PointInViewOf(Control part)
        {
            part.BringIntoView();
            load.Settle();
            var point = screen.Window.CenterOf(part);
            screen.MoveTo(point);
            return point;
        }
    }
}
