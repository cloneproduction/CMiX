// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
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
    private static readonly (string Name, Action<PanelSide> Run)[] actions =
    [
        (ShortcutCommands.PreviewFit, panel => ZoomOf(panel).Fit()),
        (ShortcutCommands.PreviewFill, panel => ZoomOf(panel).Fill()),
        (ShortcutCommands.PreviewZoomIn, panel => ZoomBy(panel, PanelPreview.ZoomStep)),
        (ShortcutCommands.PreviewZoomOut, panel => ZoomBy(panel, 1 / PanelPreview.ZoomStep)),
        (ShortcutCommands.PreviewZoom100, panel => ZoomOf(panel).SetScale(1)),
        (ShortcutCommands.PreviewZoom50, panel => ZoomOf(panel).SetScale(0.5)),
        (ShortcutCommands.PreviewZoom25, panel => ZoomOf(panel).SetScale(0.25)),
        (ShortcutCommands.PreviewZoom200, panel => ZoomOf(panel).SetScale(2)),
        (ShortcutCommands.PreviewZoom400, panel => ZoomOf(panel).SetScale(4)),
        (ShortcutCommands.PreviewShowPreview, panel => panel.ShowPreview()),
        (ShortcutCommands.PreviewShowOutput1, panel => ShowOutput(panel, 1)),
        (ShortcutCommands.PreviewShowOutput2, panel => ShowOutput(panel, 2)),
        (ShortcutCommands.PreviewShowOutput3, panel => ShowOutput(panel, 3)),
        (ShortcutCommands.PreviewShowOutput4, panel => ShowOutput(panel, 4)),
        (ShortcutCommands.PreviewShowOutput5, panel => ShowOutput(panel, 5)),
        (ShortcutCommands.PreviewShowOutput6, panel => ShowOutput(panel, 6)),
        (ShortcutCommands.PreviewShowOutput7, panel => ShowOutput(panel, 7)),
        (ShortcutCommands.PreviewShowOutput8, panel => ShowOutput(panel, 8)),
        (ShortcutCommands.PreviewShowOutput9, panel => ShowOutput(panel, 9)),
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
        if (e.Handled || panelFocus.Active is not { Choice: PreviewPanelChoice } panel || AreKeysTaken(panel, e.Source))
            return;

        foreach (var (name, run) in actions)
        {
            if (shortcuts[name]?.Matches(e) != true)
                continue;

            run(panel);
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

    private static PreviewZoom ZoomOf(PanelSide panel) => panel.PreviewViewSettings.Zoom;

    private static void ZoomBy(PanelSide panel, double factor)
    {
        var zoom = ZoomOf(panel);
        zoom.SetScale(zoom.Scale * factor);
    }

    // The panel ignores an output that is not used.
    private static void ShowOutput(PanelSide panel, int output) =>
        panel.ShownOutputSource = panel.Context?.PreviewSources.Outputs.FirstOrDefault(source => source.Output == output);
}
