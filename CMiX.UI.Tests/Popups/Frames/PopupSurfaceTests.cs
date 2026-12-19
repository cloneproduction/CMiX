// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Tests.Support;
using CMiX.UI.Themes;
using Xunit;

namespace CMiX.UI.Tests.Popups.Frames;

// The surface of every popup fades in with the time of ThemeMotion and draws the shadow ShadowPopup.
public class PopupSurfaceTests
{
    private static PopupSurface Show()
    {
        var surface = new PopupSurface { Content = new TextBlock { Text = "A popup" } };
        TestWindow.Show(surface);
        surface.ApplyTemplate();
        TestWindow.Render();
        return surface;
    }

    [AvaloniaFact]
    public void Attach_ANewSurface_StartsBelowFullOpacityAndReachesItAfterTheTime()
    {
        var surface = Show();

        Assert.True(surface.Opacity < 1, $"The surface starts at {surface.Opacity}.");

        PopupFade.Wait();

        Assert.Equal(1, surface.Opacity);
    }

    [AvaloniaFact]
    public void Attach_TheSameSurfaceAgain_FadesInAgain()
    {
        var surface = Show();
        PopupFade.Wait();
        var window = (Window)TopLevel.GetTopLevel(surface)!;

        window.Content = null;
        TestWindow.Render();
        window.Content = surface;
        TestWindow.Render();

        Assert.True(surface.Opacity < 1, $"The surface starts at {surface.Opacity}.");
    }

    [AvaloniaFact]
    public void Open_APopupAgain_FadesInAgain()
    {
        var frame = new PopupFrame { Content = new TextBlock { Text = "A popup" } };
        var popup = new Popup { Child = frame };
        var host = new Panel();
        host.Children.Add(popup);
        TestWindow.Show(host);

        popup.IsOpen = true;
        TestWindow.Render();
        var surface = frame.GetVisualDescendants().OfType<PopupSurface>().Single();
        Assert.True(surface.Opacity < 1, $"The surface opens at {surface.Opacity}.");
        PopupFade.Wait();
        Assert.Equal(1, surface.Opacity);

        popup.IsOpen = false;
        TestWindow.Render();
        popup.IsOpen = true;
        TestWindow.Render();
        var again = frame.GetVisualDescendants().OfType<PopupSurface>().Single();

        Assert.Same(surface, again);
        Assert.True(again.Opacity < 1, $"The surface opens again at {again.Opacity}.");
    }

    [AvaloniaFact]
    public void Show_TheSurface_HasTheShadowOfTheToken()
    {
        var surface = Show();
        var box = surface.GetVisualDescendants().OfType<Border>().First(border => border.Name == "PART_Surface");

        Assert.Equal(Tokens.Get<BoxShadows>("ShadowPopup"), box.BoxShadow);
        Assert.NotEqual(default, box.BoxShadow);
    }

    [AvaloniaFact]
    public void ShadowPopup_EverySide_StaysInsideTheShadowMargin()
    {
        var shadow = Tokens.Get<BoxShadows>("ShadowPopup")[0];
        var margin = Tokens.Get<Thickness>("ShadowMargin");
        var reach = shadow.Blur + shadow.Spread;

        Assert.True(reach - shadow.OffsetX <= margin.Left);
        Assert.True(reach + shadow.OffsetX <= margin.Right);
        Assert.True(reach - shadow.OffsetY <= margin.Top);
        Assert.True(reach + shadow.OffsetY <= margin.Bottom);
    }
}
