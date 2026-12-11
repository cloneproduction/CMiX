using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Tests.Support;
using CommunityToolkit.Mvvm.Input;
using Xunit;

namespace CMiX.UI.Tests.Controls.Toggles
{
    // ToggleButtonCMiX shows a Reset menu on a context request, but not for a request from a popup below it.
    public class ToggleButtonCMiXTests
    {
        [AvaloniaFact]
        public void ContextRequest_OnTheToggle_OpensTheMenu()
        {
            var toggle = new ToggleButtonCMiX { ResetCommand = new RelayCommand(() => { }) };
            TestWindow.Show(toggle, 300, 100);

            ContextMenuInput.Request(toggle);

            Assert.True(toggle.ContextMenu!.IsOpen);
        }

        [AvaloniaFact]
        public void ContextRequest_FromAPopupBelowTheToggle_OpensNoMenu()
        {
            var inside = new Border { Width = 20, Height = 20 };
            var popup = new Popup { Child = inside };
            var toggle = new ToggleButtonCMiX { Content = popup, ResetCommand = new RelayCommand(() => { }) };
            TestWindow.Show(toggle, 300, 100);
            popup.IsOpen = true;
            Dispatcher.UIThread.RunJobs();

            inside.RaiseEvent(new ContextRequestedEventArgs { Source = inside });
            Dispatcher.UIThread.RunJobs();

            Assert.False(toggle.ContextMenu!.IsOpen);
        }
    }
}
