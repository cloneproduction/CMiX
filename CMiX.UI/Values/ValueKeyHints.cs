// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using Avalonia.Input;
using CMiX.UI.Converters;
using CMiX.UI.KeyHints;

namespace CMiX.UI.Values
{
    // The key hints of a DragValue and of a SliderCMiX. The controls of one kind and one state share one list.
    public static class ValueKeyHints
    {
        public const string Drag = "Drag";
        public const string ShiftDrag = "Shift+Drag";
        public const string CtrlDrag = "Ctrl+Drag";
        public const string Click = "Click";
        public const string CtrlWheel = "Ctrl+Wheel";
        public const string RightClick = "Right click";
        public const string Shift = "Shift";
        public const string Ctrl = "Ctrl";
        public static readonly string Escape = KeyGestureToTextConverter.TextOf(new KeyGesture(Key.Escape));
        public static readonly string Enter = KeyGestureToTextConverter.TextOf(new KeyGesture(Key.Enter));
        public static readonly string Tab = KeyGestureToTextConverter.TextOf(new KeyGesture(Key.Tab));

        // Shift makes the drag and the wheel step fine. Ctrl snaps the drag.
        private static readonly IReadOnlyList<KeyHint> IdleDecimal = new[]
        {
            new KeyHint(Drag, "change"),
            new KeyHint(Shift, "fine") { Modifiers = KeyModifiers.Shift },
            new KeyHint(Ctrl, "snap") { Modifiers = KeyModifiers.Control },
            new KeyHint(Click, "type"),
            new KeyHint(CtrlWheel, "step") { Modifiers = KeyModifiers.Control },
            new KeyHint(RightClick, "menu"),
        };

        private static readonly IReadOnlyList<KeyHint> IdleInteger = new[]
        {
            new KeyHint(Drag, "change"),
            new KeyHint(Ctrl, "snap") { Modifiers = KeyModifiers.Control },
            new KeyHint(Click, "type"),
            new KeyHint(CtrlWheel, "step") { Modifiers = KeyModifiers.Control },
            new KeyHint(RightClick, "menu"),
        };

        private static readonly IReadOnlyList<KeyHint> IdleDecimalNotEditable = new[]
        {
            new KeyHint(Drag, "change"),
            new KeyHint(Shift, "fine") { Modifiers = KeyModifiers.Shift },
            new KeyHint(Ctrl, "snap") { Modifiers = KeyModifiers.Control },
            new KeyHint(CtrlWheel, "step") { Modifiers = KeyModifiers.Control },
            new KeyHint(RightClick, "menu"),
        };

        private static readonly IReadOnlyList<KeyHint> DraggingDecimal = new[]
        {
            new KeyHint(Shift, "fine") { Modifiers = KeyModifiers.Shift },
            new KeyHint(Ctrl, "snap") { Modifiers = KeyModifiers.Control },
            new KeyHint(new[] { RightClick, Escape }, "cancel"),
        };

        private static readonly IReadOnlyList<KeyHint> DraggingInteger = new[]
        {
            new KeyHint(Ctrl, "snap") { Modifiers = KeyModifiers.Control },
            new KeyHint(new[] { RightClick, Escape }, "cancel"),
        };

        private static readonly IReadOnlyList<KeyHint> Editing = new[]
        {
            new KeyHint(Enter, "confirm"),
            new KeyHint(Escape, "cancel"),
            new KeyHint(Tab, "next"),
        };

        private static readonly IReadOnlyList<KeyHint> ReadOnly = new[]
        {
            new KeyHint(RightClick, "menu"),
        };

        // The hints of the state of a value control. Editing wins over a press, and a press wins over read only.
        internal static IReadOnlyList<KeyHint> Of(ValueKeyHintKind kind, IEditableValue value, ValuePress press)
        {
            var state = ValueKeyHintState.Idle;
            if (value.IsReadOnly)
                state = ValueKeyHintState.ReadOnly;
            if (press.IsPressed)
                state = ValueKeyHintState.Dragging;
            if (value.IsEditing)
                state = ValueKeyHintState.Editing;

            return For(kind, state);
        }

        public static IReadOnlyList<KeyHint> For(ValueKeyHintKind kind, ValueKeyHintState state)
        {
            switch (state)
            {
                case ValueKeyHintState.Dragging:
                    if (kind == ValueKeyHintKind.Integer)
                        return DraggingInteger;
                    return DraggingDecimal;
                case ValueKeyHintState.Editing:
                    return Editing;
                case ValueKeyHintState.ReadOnly:
                    return ReadOnly;
                default:
                    return IdleFor(kind);
            }
        }

        private static IReadOnlyList<KeyHint> IdleFor(ValueKeyHintKind kind)
        {
            if (kind == ValueKeyHintKind.Integer)
                return IdleInteger;
            if (kind == ValueKeyHintKind.DecimalNotEditable)
                return IdleDecimalNotEditable;
            return IdleDecimal;
        }
    }
}
