using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Menus;
using CMiX.UI.Tests.Support;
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

        private static void ClickReset(Control toggle) =>
            MenuEntries.Click(ContextMenuRequest.Open(toggle)!.Items.OfType<MenuItem>().Single(i => Equals(i.Header, "Reset")));

        [AvaloniaFact]
        public void Toggle_WithoutResetCommand_HasNoMenu()
        {
            var toggle = new ToggleButtonCaptioned();
            Host(toggle);

            Assert.False(ContextMenuOpener.HasMenu(toggle));
        }

        [AvaloniaFact]
        public void Toggle_WithResetCommand_HasAResetMenuThatRunsIt()
        {
            var ran = false;
            var toggle = new ToggleButtonCaptioned { ResetCommand = new RelayCommand(() => ran = true) };
            Host(toggle);

            ClickReset(toggle);

            Assert.True(ran);
        }

        [AvaloniaFact]
        public void Toggle_LosesTheMenu_WhenTheCommandIsRemoved()
        {
            var toggle = new ToggleButtonCaptioned { ResetCommand = new RelayCommand(() => { }) };
            Host(toggle);
            Assert.True(ContextMenuOpener.HasMenu(toggle));

            toggle.ResetCommand = null!;

            Assert.False(ContextMenuOpener.HasMenu(toggle));
        }

        [AvaloniaFact]
        public void PlainToggle_WithoutResetCommand_HasNoMenu()
        {
            var toggle = new ToggleButtonCMiX();
            Host(toggle);

            Assert.False(ContextMenuOpener.HasMenu(toggle));
        }

        [AvaloniaFact]
        public void PlainToggle_WithResetCommand_HasAResetMenuThatRunsIt()
        {
            var ran = false;
            var toggle = new ToggleButtonCMiX { ResetCommand = new RelayCommand(() => ran = true) };
            Host(toggle);

            ClickReset(toggle);

            Assert.True(ran);
        }

        [AvaloniaFact]
        public void PlainToggle_LosesTheMenu_WhenTheCommandIsRemoved()
        {
            var toggle = new ToggleButtonCMiX { ResetCommand = new RelayCommand(() => { }) };
            Host(toggle);
            Assert.True(ContextMenuOpener.HasMenu(toggle));

            toggle.ResetCommand = null;

            Assert.False(ContextMenuOpener.HasMenu(toggle));
        }

        [AvaloniaFact]
        public void Reset_TheTogglesOfASequencePlayer_RestoresTheModelDefault()
        {
            var player = (SequencePlayer)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(SequencePlayer));
            var view = new CMiX.Studio.Avalonia.Views.SequencePlayer { DataContext = player };
            Host(view);
            Assert.True(player.Playing.Value);
            Assert.True(player.Looping.Value);
            player.Playing.Value = false;
            player.Looping.Value = false;

            foreach (var toggle in view.GetVisualDescendants().OfType<ToggleButtonCMiX>())
                ClickReset(toggle);

            Assert.True(player.Playing.Value);
            Assert.True(player.Looping.Value);
        }
    }
}
