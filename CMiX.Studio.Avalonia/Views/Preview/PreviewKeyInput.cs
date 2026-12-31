// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using CMiX.Studio.Avalonia.Preview;
using CMiX.Studio.Avalonia.Shell.Areas;
using CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;
using CMiX.Studio.Avalonia.Views.Shell.Areas;
using CMiX.Studio.Avalonia.Views.Shell.Keyboard;
using CMiX.UI.KeyHints;
using CMiX.UI.VisualTree;

namespace CMiX.Studio.Avalonia.Views.Preview;

// The keys of the Preview. They act on the active panel, and only while it shows the Preview.
internal sealed class PreviewKeyInput
{
    private static readonly (string Name, Action<PreviewArea> Run)[] actions =
    [
        (ShortcutCommands.PreviewFit, area => area.Zoom.Fit()),
        (ShortcutCommands.PreviewFill, area => area.Zoom.Fill()),
        (ShortcutCommands.PreviewZoomIn, area => area.Zoom.ZoomIn()),
        (ShortcutCommands.PreviewZoomOut, area => area.Zoom.ZoomOut()),
        (ShortcutCommands.PreviewZoom100, area => area.Zoom.SetScale(1)),
        (ShortcutCommands.PreviewZoom50, area => area.Zoom.SetScale(0.5)),
        (ShortcutCommands.PreviewZoom25, area => area.Zoom.SetScale(0.25)),
        (ShortcutCommands.PreviewZoom200, area => area.Zoom.SetScale(2)),
        (ShortcutCommands.PreviewZoom400, area => area.Zoom.SetScale(4)),
        (ShortcutCommands.PreviewShowPreview, area => area.ShowPreview()),
        (ShortcutCommands.PreviewShowOutput1, area => area.ShowOutput(1)),
        (ShortcutCommands.PreviewShowOutput2, area => area.ShowOutput(2)),
        (ShortcutCommands.PreviewShowOutput3, area => area.ShowOutput(3)),
        (ShortcutCommands.PreviewShowOutput4, area => area.ShowOutput(4)),
        (ShortcutCommands.PreviewShowOutput5, area => area.ShowOutput(5)),
        (ShortcutCommands.PreviewShowOutput6, area => area.ShowOutput(6)),
        (ShortcutCommands.PreviewShowOutput7, area => area.ShowOutput(7)),
        (ShortcutCommands.PreviewShowOutput8, area => area.ShowOutput(8)),
        (ShortcutCommands.PreviewShowOutput9, area => area.ShowOutput(9)),
        (ShortcutCommands.PreviewOpenView, area => area.IsViewOpen = true),
        (ShortcutCommands.PreviewShowGuides, area => ShowOrHideGuides(area.Guides)),
    ];

    // The letters of the open View popup. They are fixed, so the Keymap page does not show them.
    private static readonly (Key Key, PreviewChannel Channel)[] channelKeys =
    [
        (Key.R, PreviewChannel.Red),
        (Key.G, PreviewChannel.Green),
        (Key.B, PreviewChannel.Blue),
        (Key.A, PreviewChannel.Alpha),
    ];

    private readonly PanelFocusCycle panelFocus;
    private readonly ShortcutMap shortcuts;

    public PreviewKeyInput(PanelFocusCycle panelFocus, ShortcutMap shortcuts)
    {
        this.panelFocus = panelFocus;
        this.shortcuts = shortcuts;
    }

    // Runs the action of the gesture and handles the key.
    public void Run(KeyEventArgs e)
    {
        if (e.Handled || panelFocus.Active is not { Choice: PreviewPanelChoice, PreviewArea: { } area } panel)
            return;

        if (area.IsViewOpen)
        {
            RunInView(area, e);
            return;
        }

        if (AreKeysTaken(panel, e.Source))
            return;

        foreach (var (name, run) in actions)
        {
            if (shortcuts[name]?.Matches(e) != true)
                continue;

            run(area);
            e.Handled = true;
            return;
        }
    }

    // A letter shows its channel and closes the popup. The letter of the channel that shows gives all the channels.
    // The shortcut gives the popup no focus, so Escape does not reach the popup and closes it here.
    private void RunInView(PreviewArea area, KeyEventArgs e)
    {
        if (shortcuts[ShortcutCommands.PreviewShowGuides]?.Matches(e) == true)
        {
            ShowOrHideGuides(area.Guides);
            e.Handled = true;
            return;
        }

        if (e.KeyModifiers != KeyModifiers.None)
            return;

        if (e.Key == Key.Escape)
        {
            area.IsViewOpen = false;
            e.Handled = true;
            return;
        }

        foreach (var (key, channel) in channelKeys)
        {
            if (key != e.Key)
                continue;

            area.ShowOrHideChannel(channel);
            area.IsViewOpen = false;
            e.Handled = true;
            return;
        }
    }

    // A text box has the focus, a popup is open or a temporary mode runs, as a drag of the image.
    private static bool AreKeysTaken(PanelSide panel, object? focused)
    {
        var window = TopLevel.GetTopLevel(panel);
        if (window is null || KeyHintPointer.Of(window)?.IsHeld == true)
            return true;

        return focused is Visual visual && TextBoxAncestor.IsInside(visual, window);
    }

    private static void ShowOrHideGuides(PreviewGuides guides) => guides.IsHidden = !guides.IsHidden;
}
