// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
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
    private static readonly (string Name, Action<PanelSide, PreviewArea> Run)[] actions =
    [
        (ShortcutCommands.PreviewFit, (_, area) => area.Zoom.Fit()),
        (ShortcutCommands.PreviewFill, (_, area) => area.Zoom.Fill()),
        (ShortcutCommands.PreviewZoomIn, (_, area) => ZoomBy(area.Zoom, PanelPreview.ZoomStep)),
        (ShortcutCommands.PreviewZoomOut, (_, area) => ZoomBy(area.Zoom, 1 / PanelPreview.ZoomStep)),
        (ShortcutCommands.PreviewZoom100, (_, area) => area.Zoom.SetScale(1)),
        (ShortcutCommands.PreviewZoom50, (_, area) => area.Zoom.SetScale(0.5)),
        (ShortcutCommands.PreviewZoom25, (_, area) => area.Zoom.SetScale(0.25)),
        (ShortcutCommands.PreviewZoom200, (_, area) => area.Zoom.SetScale(2)),
        (ShortcutCommands.PreviewZoom400, (_, area) => area.Zoom.SetScale(4)),
        (ShortcutCommands.PreviewShowPreview, (_, area) => area.ShowPreview()),
        (ShortcutCommands.PreviewShowOutput1, (_, area) => area.ShowOutput(1)),
        (ShortcutCommands.PreviewShowOutput2, (_, area) => area.ShowOutput(2)),
        (ShortcutCommands.PreviewShowOutput3, (_, area) => area.ShowOutput(3)),
        (ShortcutCommands.PreviewShowOutput4, (_, area) => area.ShowOutput(4)),
        (ShortcutCommands.PreviewShowOutput5, (_, area) => area.ShowOutput(5)),
        (ShortcutCommands.PreviewShowOutput6, (_, area) => area.ShowOutput(6)),
        (ShortcutCommands.PreviewShowOutput7, (_, area) => area.ShowOutput(7)),
        (ShortcutCommands.PreviewShowOutput8, (_, area) => area.ShowOutput(8)),
        (ShortcutCommands.PreviewShowOutput9, (_, area) => area.ShowOutput(9)),
        (ShortcutCommands.PreviewOpenView, (panel, _) => ToolbarOf(panel)?.OpenView()),
        (ShortcutCommands.PreviewShowGuides, (_, area) => ShowOrHideGuides(area.Guides)),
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

        if (ToolbarOf(panel) is { IsViewOpen: true } toolbar)
        {
            RunInView(area, toolbar, e);
            return;
        }

        if (AreKeysTaken(panel, e.Source))
            return;

        foreach (var (name, run) in actions)
        {
            if (shortcuts[name]?.Matches(e) != true)
                continue;

            run(panel, area);
            e.Handled = true;
            return;
        }
    }

    // A letter shows its channel and closes the popup. The letter of the channel that shows gives all the channels.
    // The shortcut gives the popup no focus, so Escape does not reach the popup and closes it here.
    private void RunInView(PreviewArea area, ToolbarPreview toolbar, KeyEventArgs e)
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
            toolbar.CloseView();
            e.Handled = true;
            return;
        }

        foreach (var (key, channel) in channelKeys)
        {
            if (key != e.Key)
                continue;

            if (area.Channel == channel)
                area.Channel = PreviewChannel.All;
            else
                area.Channel = channel;

            toolbar.CloseView();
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

    private static ToolbarPreview? ToolbarOf(PanelSide panel) => panel.GetVisualDescendants().OfType<ToolbarPreview>().FirstOrDefault();

    private static void ShowOrHideGuides(PreviewGuides guides) => guides.IsHidden = !guides.IsHidden;

    private static void ZoomBy(PreviewZoom zoom, double factor) => zoom.SetScale(zoom.Scale * factor);
}
