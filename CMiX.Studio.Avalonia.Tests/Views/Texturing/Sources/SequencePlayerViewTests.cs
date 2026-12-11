using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core;
using CMiX.Core.Factories;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Assets;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Prefabs;
using CMiX.UI.Controls.Buttons;
using CMiX.UI.Controls.Number;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Positioning;
using CMiX.UI.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Texturing.Sources
{
    // The SequencePlayer view is the VideoPlayer view with a folder picker, an FPS value and a Loop toggle.
    public class SequencePlayerViewTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private (CMiX.Core.Texturing.Sources.SequencePlayer Player, CMiX.Studio.Avalonia.Views.SequencePlayer View, Window Window) ShowSequencePlayerView()
        {
            var provider = TestServiceProviderFactory.Create();
            var player = (CMiX.Core.Texturing.Sources.SequencePlayer)provider.GetRequiredService<ControlFactory>()
                .Create(typeof(CMiX.Core.Texturing.Sources.SequencePlayer));

            var view = new CMiX.Studio.Avalonia.Views.SequencePlayer { DataContext = player };
            var window = windows.Add(new Window { Content = view, Width = 500, Height = 600 });
            window.Show();
            Dispatcher.UIThread.RunJobs();
            return (player, view, window);
        }

        [AvaloniaFact]
        public void Show_TheComboBoxAssetPath_SelectsAFolderFromTheImageSequences()
        {
            var (player, view, _) = ShowSequencePlayerView();

            var pathSelector = view.GetVisualDescendants().OfType<ComboBoxAssetPath>().Single();

            Assert.True(pathSelector.SelectsFolder);
            Assert.Equal("Image Folder", pathSelector.Caption);
            Assert.Same(player.AssetSelector.AssetRepository.ImageSequences, pathSelector.ItemsSource);
        }

        [AvaloniaFact]
        public void Show_TheView_HasTheFpsValueAndThePlayAndLoopToggles()
        {
            var (_, view, _) = ShowSequencePlayerView();

            Assert.Single(view.GetVisualDescendants().OfType<DragValue>(), v => v.Caption == "FPS");

            var toggleCaptions = view.GetVisualDescendants().OfType<ToggleButton>().Select(t => t.Content).ToList();
            Assert.Contains("Play", toggleCaptions);
            Assert.Contains("Loop", toggleCaptions);
        }

        private static ButtonMomentary DoSeekButton(CMiX.Studio.Avalonia.Views.SequencePlayer view) =>
            view.GetVisualDescendants().OfType<ButtonMomentary>().Single();

        [AvaloniaFact]
        public void Show_PlayLoopAndDoSeek_AreThreeRowsOfOnePanelAtTheTop()
        {
            var (_, view, _) = ShowSequencePlayerView();

            var buttons = view.GetVisualDescendants().OfType<Button>().ToList();
            var play = buttons.Single(b => b is ToggleButton && (b.Content as string) == "Play");
            var loop = buttons.Single(b => b is ToggleButton && (b.Content as string) == "Loop");
            var doSeek = DoSeekButton(view);

            Assert.Equal(ControlPosition.Top, PositionedControl.GetPosition(play));
            Assert.Equal(ControlPosition.Middle, PositionedControl.GetPosition(loop));
            Assert.Equal(ControlPosition.Bottom, PositionedControl.GetPosition(doSeek));

            double Y(Control c) => c.TranslatePoint(new Point(0, 0), view)!.Value.Y;
            Assert.True(Y(play) < Y(loop));
            Assert.True(Y(loop) < Y(doSeek));
            Assert.True(Y(doSeek) < view.GetVisualDescendants().OfType<DragValue>().First().TranslatePoint(new Point(0, 0), view)!.Value.Y);
        }

        [AvaloniaFact]
        public void Show_PlayLoopDoSeekAndSeekFrame_EachHaveAModulatorAssignButton()
        {
            var (player, view, _) = ShowSequencePlayerView();

            var assigns = view.GetVisualDescendants().OfType<CMiX.Studio.Avalonia.Views.Modulation.ButtonModulatorAssign>().ToList();

            Assert.Equal(4, assigns.Count);
            Assert.All(assigns, a => Assert.Same(player.ModulatorManager, a.ModulatorManager));
        }

        [AvaloniaFact]
        public void Press_DoSeek_TurnsFromGreyToAccentOnlyWhilePressed()
        {
            var (_, view, _) = ShowSequencePlayerView();
            var doSeek = DoSeekButton(view);
            var border = doSeek.GetVisualDescendants().OfType<Border>().First(b => b.Name == "border");
            Color Current() => ((ISolidColorBrush)border.Background).Color;
            Color Brush(string key) => ((ISolidColorBrush)Application.Current!.FindResource(key)!).Color;
            var states = (IPseudoClasses)doSeek.Classes;

            Assert.Equal(Brush("SurfaceRaisedBrush"), Current());

            states.Set(":pointerover", true);
            TestServiceProviderFactory.Pump();
            Assert.Equal(Brush("SurfaceRaisedHoverBrush"), Current());

            states.Set(":pressed", true);
            TestServiceProviderFactory.Pump();
            Assert.Equal(Brush("AccentBrush"), Current());
        }

        [AvaloniaFact]
        public void Press_DoSeek_HoldsTheValueWhilePressed()
        {
            var (player, view, window) = ShowSequencePlayerView();
            var doSeek = DoSeekButton(view);

            PointerInput.Press(window, doSeek, MouseButton.Left);
            Assert.True(player.DoSeek.Value);

            PointerInput.Release(window, doSeek, MouseButton.Left);
            Assert.False(player.DoSeek.Value);
        }

        [AvaloniaFact]
        public void Build_TheListEntry_RealizesAsEntryIcon()
        {
            var provider = TestServiceProviderFactory.Create();
            var player = provider.GetRequiredService<ControlFactory>().Create(typeof(CMiX.Core.Texturing.Sources.SequencePlayer));

            var repositoryManager = new ListRepository();
            var window = windows.Add(new Window { Content = repositoryManager, Width = 400, Height = 600 });
            window.Show();
            Dispatcher.UIThread.RunJobs();

            var listBox = repositoryManager.GetVisualDescendants().OfType<ListBoxCMiX>().Single();
            listBox.ItemsSource = new List<IControl> { player };
            TestServiceProviderFactory.Pump();

            var container = listBox.ContainerFromItem(player);
            Assert.NotNull(container);
            Assert.NotEmpty(container.GetVisualDescendants().OfType<EntryIcon>());
        }
    }
}
