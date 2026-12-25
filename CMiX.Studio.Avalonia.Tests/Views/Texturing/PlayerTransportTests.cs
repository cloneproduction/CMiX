using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Toggles;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using PlayerTransport = CMiX.Studio.Avalonia.Views.Texturing.PlayerTransport;

namespace CMiX.Studio.Avalonia.Tests.Views.Texturing;

// The Play and Do Seek rows of a player.
public class PlayerTransportTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private PlayerTransport Show(Action<PlayerTransport, VideoPlayer>? setUp = null)
    {
        var player = (VideoPlayer)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(VideoPlayer));
        var transport = new PlayerTransport { DataContext = player };
        setUp?.Invoke(transport, player);
        var window = windows.Add(new Window { Content = transport, Width = 500, Height = 300 });
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return transport;
    }

    private static string? VisibleIconKey(PlayerTransport transport, string caption)
    {
        var row = transport.GetVisualDescendants().OfType<ToggleButtonModulatable>().Single(t => t.Caption == caption);
        var toggle = row.GetVisualDescendants().OfType<ToggleButtonCMiX>().Single();
        return toggle.GetVisualDescendants().OfType<AppIcon>().Single(i => i.IsVisible).IconKey;
    }

    [AvaloniaFact]
    public void Show_PlayRow_ShowsItsIconAndPausesWhilePlaying()
    {
        var transport = Show();
        var playToggle = transport.GetVisualDescendants().OfType<ToggleButtonModulatable>()
            .Single(t => t.Caption == "Play").GetVisualDescendants().OfType<ToggleButtonCMiX>().Single();

        playToggle.IsChecked = false;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("Play", VisibleIconKey(transport, "Play"));

        playToggle.IsChecked = true;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("Pause", VisibleIconKey(transport, "Play"));
    }

    [AvaloniaFact]
    public void Show_TheTransport_HasNoCaptionOfItsOwn()
    {
        var transport = Show();

        Assert.Equal(string.Empty, transport.Caption);
        Assert.Equal(["Play", "Do Seek"], ModulatableCaptions.Of(transport));
        Assert.Equal(["Play", "Do Seek"], VisibleTexts.Of(transport));
    }

    [AvaloniaFact]
    public void ModulatorManager_OfTheTransport_ReachesEveryAssignButton()
    {
        VideoPlayer? player = null;
        var transport = Show((t, p) =>
        {
            player = p;
            t.ModulatorManager = player.ModulatorManager;
        });

        var assigns = transport.GetVisualDescendants().OfType<ButtonModulatorAssign>().ToList();

        Assert.Equal(2, assigns.Count);
        Assert.All(assigns, a => Assert.Same(player!.ModulatorManager, a.ModulatorManager));
    }
}
