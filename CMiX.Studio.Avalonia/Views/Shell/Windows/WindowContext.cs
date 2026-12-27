// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using CMiX.Core.Assets;
using CMiX.Core.Modulation.Modulators;
using CMiX.Studio.Avalonia.Presets;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;

namespace CMiX.Studio.Avalonia.Views.Shell.Windows;

// The parts of the window that a behavior or a menu of a view needs. XAML builds these types, so they cannot take a constructor.
// The main window holds the one instance. Of finds it from any control of the window.
public sealed class WindowContext
{
    public static readonly AttachedProperty<WindowContext?> ContextProperty =
        AvaloniaProperty.RegisterAttached<WindowContext, TopLevel, WindowContext?>("Context");

    public static WindowContext? GetContext(TopLevel window) => window.GetValue(ContextProperty);

    public static void SetContext(TopLevel window, WindowContext? context) => window.SetValue(ContextProperty, context);

    public WindowContext(PathDropRules pathDropRules, Log log, ShortcutMap shortcuts,
                         ShaderPresetFactory shaderPresets, ModulatorOutputReader modulatorOutputs)
    {
        PathDropRules = pathDropRules;
        Log = log;
        Shortcuts = shortcuts;
        ShaderPresets = shaderPresets;
        ModulatorOutputs = modulatorOutputs;
    }

    public PathDropRules PathDropRules { get; }

    public Log Log { get; }

    public ShortcutMap Shortcuts { get; }

    public ShaderPresetFactory ShaderPresets { get; }

    public ModulatorOutputReader ModulatorOutputs { get; }

    // The context of the window of the control. Null when the control is not in a window with a context.
    public static WindowContext? Of(Control? control)
    {
        var window = TopLevel.GetTopLevel(control);
        if (window is null)
            return null;

        return GetContext(window);
    }
}
