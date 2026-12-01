using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Prefabs;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Controls.Boolean;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // A toggle shows a Reset menu only when it has a reset command, and the menu restores the default.
    public class ToggleResetTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private void Host(Control content)
        {
            windows.Add(new Window { Content = content, Width = 400, Height = 300 }).Show();
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaFact]
        public void Toggle_WithoutResetCommand_HasNoMenu()
        {
            var toggle = new ToggleButtonCaptioned();
            Host(toggle);

            Assert.Null(toggle.ContextMenu);
        }

        [AvaloniaFact]
        public void Toggle_WithResetCommand_HasAResetMenuThatRunsIt()
        {
            var ran = false;
            var toggle = new ToggleButtonCaptioned { ResetCommand = new RelayCommand(() => ran = true) };
            Host(toggle);

            toggle.ContextMenu!.Items.OfType<MenuItem>().Single(i => Equals(i.Header, "Reset")).Command!.Execute(null);

            Assert.True(ran);
        }

        [AvaloniaFact]
        public void Toggle_LosesTheMenu_WhenTheCommandIsRemoved()
        {
            var toggle = new ToggleButtonCaptioned { ResetCommand = new RelayCommand(() => { }) };
            Host(toggle);
            Assert.NotNull(toggle.ContextMenu);

            toggle.ResetCommand = null!;

            Assert.Null(toggle.ContextMenu);
        }

        [AvaloniaFact]
        public void Reset_TheSetAlphaKeepOriginalAlphaToggle_RestoresTheModelDefault()
        {
            var setAlpha = (SetAlpha)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(SetAlpha));
            var view = new Views.SetAlpha { DataContext = setAlpha };
            Host(view);
            Assert.True(setAlpha.KeepOriginalAlpha.Value);
            setAlpha.KeepOriginalAlpha.Value = false;

            var toggle = view.GetVisualDescendants().OfType<ToggleButtonCaptioned>().Single(t => t.Caption == "Keep Original Alpha");
            toggle.ContextMenu!.Items.OfType<MenuItem>().Single(i => Equals(i.Header, "Reset")).Command!.Execute(null);

            Assert.True(setAlpha.KeepOriginalAlpha.Value);
        }

        [AvaloniaFact]
        public void PlainToggle_WithoutResetCommand_HasNoMenu()
        {
            var toggle = new ToggleButtonCMiX();
            Host(toggle);

            Assert.Null(toggle.ContextMenu);
        }

        [AvaloniaFact]
        public void PlainToggle_WithResetCommand_HasAResetMenuThatRunsIt()
        {
            var ran = false;
            var toggle = new ToggleButtonCMiX { ResetCommand = new RelayCommand(() => ran = true) };
            Host(toggle);

            toggle.ContextMenu!.Items.OfType<MenuItem>().Single(i => Equals(i.Header, "Reset")).Command!.Execute(null);

            Assert.True(ran);
        }

        [AvaloniaFact]
        public void PlainToggle_LosesTheMenu_WhenTheCommandIsRemoved()
        {
            var toggle = new ToggleButtonCMiX { ResetCommand = new RelayCommand(() => { }) };
            Host(toggle);
            Assert.NotNull(toggle.ContextMenu);

            toggle.ResetCommand = null;

            Assert.Null(toggle.ContextMenu);
        }

        [AvaloniaFact]
        public void Reset_TheTogglesOfASequencePlayer_RestoresTheModelDefault()
        {
            var player = (SequencePlayer)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(SequencePlayer));
            var view = new Views.SequencePlayer { DataContext = player };
            Host(view);
            Assert.True(player.Playing.Value);
            Assert.True(player.Looping.Value);
            player.Playing.Value = false;
            player.Looping.Value = false;

            foreach (var toggle in view.GetVisualDescendants().OfType<ToggleButtonCMiX>())
                toggle.ContextMenu!.Items.OfType<MenuItem>().Single(i => Equals(i.Header, "Reset")).Command!.Execute(null);

            Assert.True(player.Playing.Value);
            Assert.True(player.Looping.Value);
        }
    }
}
