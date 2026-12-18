// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace CMiX.UI.Modes
{
    // The TopLevel is kept because after a detach GetTopLevel gives null and the handler would stay on the window.
    internal sealed class WindowPress : IDisposable
    {
        private readonly EventHandler<PointerPressedEventArgs> _handler;

        private WindowPress(TopLevel topLevel, EventHandler<PointerPressedEventArgs> handler)
        {
            TopLevel = topLevel;
            _handler = handler;
        }

        public TopLevel TopLevel { get; }

        public static WindowPress? Hook(Visual owner, RoutingStrategies phase, EventHandler<PointerPressedEventArgs> handler) =>
            HookOnTopLevel(owner, phase, handler, handledEventsToo: false);

        public static WindowPress? HookHandledToo(Visual owner, RoutingStrategies phase, EventHandler<PointerPressedEventArgs> handler) =>
            HookOnTopLevel(owner, phase, handler, handledEventsToo: true);

        private static WindowPress? HookOnTopLevel(Visual owner, RoutingStrategies phase, EventHandler<PointerPressedEventArgs> handler, bool handledEventsToo)
        {
            var topLevel = TopLevel.GetTopLevel(owner);
            if (topLevel is null)
                return null;

            topLevel.AddHandler(InputElement.PointerPressedEvent, handler, phase, handledEventsToo);
            return new WindowPress(topLevel, handler);
        }

        public void Dispose()
        {
            TopLevel.RemoveHandler(InputElement.PointerPressedEvent, _handler);
        }
    }
}
