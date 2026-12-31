// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Platform;
using Avalonia.Threading;
using CMiX.UI.Popups.Input;
using CMiX.UI.Popups.Placement;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Popups.Input;

// The Enter that opens a popup does not pick in it while the key is held. A pick with Enter closes the popup and gives the focus
// back to its opener, and the opener gets no repeat of the held key.
public class PopupHeldEnterTests
{
    private sealed class Scene
    {
        public Window Window { get; init; } = null!;
        public Button Opener { get; init; } = null!;
        public Popup Popup { get; init; } = null!;
        public TextBox Inside { get; init; } = null!;
        public int OpenerClicks { get; set; }
    }

    // Enter in the text box of the popup is a pick.
    private static Scene ShowOpen()
    {
        var opener = new Button { Content = "Open", Width = 80, Height = 24 };
        var inside = new TextBox { Width = 100 };
        var popup = new Popup { Child = new Border { Width = 200, Height = 100, Child = inside }, PlacementTarget = opener, IsLightDismissEnabled = false };
        PopupAnchoring.Use(popup, PopupPlace.UnderButton, PopupAnchor.Button(opener));
        var window = TestWindow.Show(new StackPanel { Children = { opener, popup } }, 600, 400);
        var screen = new Scene { Window = window, Opener = opener, Popup = popup, Inside = inside };
        opener.Click += (_, _) => screen.OpenerClicks++;
        inside.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
                PopupClose.RaisePicked(inside);
        };
        popup.Open();
        inside.Focus();
        Dispatcher.UIThread.RunJobs();
        return screen;
    }

    private static void EnterDown(Scene screen)
    {
        screen.Window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
    }

    private static void EnterUp(Scene screen)
    {
        screen.Window.KeyReleaseQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
    }

    private static void PickWithHeldEnter(Scene screen)
    {
        EnterDown(screen);
        Assert.False(screen.Popup.IsOpen);
        Assert.True(screen.Opener.IsFocused);
        EnterDown(screen);
        EnterDown(screen);
        Assert.Equal(0, screen.OpenerClicks);
    }

    [AvaloniaFact]
    public void Hold_EnterThatOpensThePopup_PicksOnlyAfterEnterGoesUp()
    {
        var screen = ShowOpen();
        screen.Popup.Close();
        screen.Popup.Opened += (_, _) => screen.Inside.Focus();
        screen.Opener.Click += (_, _) => screen.Popup.Open();
        screen.Opener.Focus();

        for (var i = 0; i < 3; i++)
        {
            EnterDown(screen);
            Assert.True(screen.Popup.IsOpen);
            Assert.True(screen.Inside.IsFocused);
        }

        EnterUp(screen);
        EnterDown(screen);

        Assert.False(screen.Popup.IsOpen);
        Assert.Equal(1, screen.OpenerClicks);
    }

    [AvaloniaFact]
    public void Hold_EnterAfterAPick_PressesTheOpenerOnlyAfterEnterGoesUp()
    {
        var screen = ShowOpen();
        PickWithHeldEnter(screen);

        EnterUp(screen);
        EnterDown(screen);

        Assert.Equal(1, screen.OpenerClicks);
    }

    // The window gets no key up while another application has the focus.
    [AvaloniaFact]
    public void Deactivate_WithEnterHeldAfterAPick_LetsTheNextEnterThrough()
    {
        var screen = ShowOpen();
        CallPlatform(screen.Window, "Activated");
        PickWithHeldEnter(screen);

        CallPlatform(screen.Window, "Deactivated");
        CallPlatform(screen.Window, "Activated");
        screen.Opener.Focus();
        EnterDown(screen);

        Assert.Equal(1, screen.OpenerClicks);
    }

    [AvaloniaFact]
    public void Pick_WithEnterUp_LetsTheNextEnterThrough()
    {
        var screen = ShowOpen();

        PopupClose.RaisePicked(screen.Inside);
        Dispatcher.UIThread.RunJobs();
        Assert.True(screen.Opener.IsFocused);
        EnterDown(screen);

        Assert.Equal(1, screen.OpenerClicks);
    }

    private static void CallPlatform(Window window, string callback)
    {
        ((Action)typeof(IWindowBaseImpl).GetProperty(callback)!.GetValue(window.PlatformImpl)!)();
        Dispatcher.UIThread.RunJobs();
    }
}
