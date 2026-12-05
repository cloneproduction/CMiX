// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using CMiX.Core.Assets;
using CMiX.Core.Presets;
using CMiX.Studio.Avalonia.Notices;
using CMiX.Studio.Avalonia.Presets;
using CMiX.Studio.Avalonia.Prompts;
using CMiX.Studio.Avalonia.Settings;

namespace CMiX.Studio.Avalonia.Views.Windows
{
    // The parts of the window that a behavior or a menu of a view needs. XAML builds these types, so they cannot take a constructor.
    // The main window holds the one instance. Of finds it from any control of the window.
    public sealed class WindowContext
    {
        public static readonly AttachedProperty<WindowContext?> ContextProperty =
            AvaloniaProperty.RegisterAttached<WindowContext, TopLevel, WindowContext?>("Context");

        public WindowContext(PathDropRules pathDropRules, IMessageNotice messageNotice, ShortcutMap shortcuts,
                             FactoryPresets factoryPresets, PresetFiles presetFiles, IPresetRemovePrompt removePrompt)
        {
            PathDropRules = pathDropRules;
            MessageNotice = messageNotice;
            Shortcuts = shortcuts;
            FactoryPresets = factoryPresets;
            PresetFiles = presetFiles;
            RemovePrompt = removePrompt;
        }

        public PathDropRules PathDropRules { get; }

        public IMessageNotice MessageNotice { get; }

        public ShortcutMap Shortcuts { get; }

        public FactoryPresets FactoryPresets { get; }

        public PresetFiles PresetFiles { get; }

        public IPresetRemovePrompt RemovePrompt { get; }

        public static WindowContext? GetContext(TopLevel window) => window.GetValue(ContextProperty);

        public static void SetContext(TopLevel window, WindowContext? context) => window.SetValue(ContextProperty, context);

        // The context of the window of the control. Null when the control is not in a window with a context.
        public static WindowContext? Of(Control? control)
        {
            var window = TopLevel.GetTopLevel(control);
            if (window == null)
                return null;

            return GetContext(window);
        }
    }
}
