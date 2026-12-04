// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using CMiX.Studio.Avalonia.FileDrop;
using CMiX.Studio.Avalonia.Notices;
using CMiX.Studio.Avalonia.Settings;

namespace CMiX.Studio.Avalonia.Views.Windows
{
    // The services that a behavior or a menu of a view needs. XAML builds these types, so they cannot take a constructor.
    // The main window holds the one instance. Of finds it from any control of the window.
    public sealed class StudioServices
    {
        public static readonly AttachedProperty<StudioServices?> ServicesProperty =
            AvaloniaProperty.RegisterAttached<StudioServices, TopLevel, StudioServices?>("Services");

        public StudioServices(PathDropRules pathDropRules, IMessageNotice messageNotice, ShortcutMap shortcuts)
        {
            PathDropRules = pathDropRules;
            MessageNotice = messageNotice;
            Shortcuts = shortcuts;
        }

        public PathDropRules PathDropRules { get; }

        public IMessageNotice MessageNotice { get; }

        public ShortcutMap Shortcuts { get; }

        public static StudioServices? GetServices(TopLevel window) => window.GetValue(ServicesProperty);

        public static void SetServices(TopLevel window, StudioServices? services) => window.SetValue(ServicesProperty, services);

        // The services of the window of the control. Null when the control is not in a window with services.
        public static StudioServices? Of(Control? control)
        {
            var window = TopLevel.GetTopLevel(control);
            if (window == null)
                return null;

            return GetServices(window);
        }
    }
}
