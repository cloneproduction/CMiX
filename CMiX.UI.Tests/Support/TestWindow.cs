using System.Reflection;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Xunit;

namespace CMiX.UI.Tests.Support;

internal static class TestWindow
{
    public static Window Show(Control content, double width = 400, double height = 300)
    {
        var window = new Window { Content = content, Width = width, Height = height };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    // The window has the display scale of a monitor. The layout rounds every box to the pixels of that scale.
    public static Window ShowAtScale(Control content, double scale, double width, double height)
    {
        var window = new Window { Content = content, Width = width, Height = height };
        var field = window.PlatformImpl!.GetType().GetField("<RenderScaling>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)!;
        field.SetValue(window.PlatformImpl, scale);
        var changed = (Action<double>?)window.PlatformImpl.GetType().GetProperty("ScalingChanged")!.GetValue(window.PlatformImpl);
        changed?.Invoke(scale);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    // The headless renderer cannot hit-test through a geometry clip, so the clips are removed.
    public static Window ShowWithoutClips(Control content, double width = 400, double height = 300)
    {
        var window = Show(content, width, height);
        foreach (var visual in window.GetVisualDescendants().Where(v => v.Clip is not null))
            visual.Clip = null;
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    // The last frame can hold a closed view, so each try draws a new frame.
    public static void AssertCollected(WeakReference view, string message)
    {
        for (var i = 0; i < 5; i++)
        {
            Render();
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        Assert.False(view.IsAlive, message);
    }

    // The hit test uses the last rendered frame, so a test renders one after a change of the layout.
    public static void Render()
    {
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
    }
}
