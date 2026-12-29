// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// The mouse and the keys of a headless window for a measure. The extensions of Avalonia.Headless draw a frame before and after
// each input. This class draws none. Render the window before the input, because the hit test reads the last frame.
internal sealed class MeasuredInput
{
    private readonly Action<Point, RawInputModifiers> move;
    private readonly Action<Point, MouseButton, RawInputModifiers> press;
    private readonly Action<Point, MouseButton, RawInputModifiers> release;
    private readonly Action<Point, Vector, RawInputModifiers> wheel;
    private readonly Action<Key, RawInputModifiers, PhysicalKey, string?> pressKey;
    private readonly Action<Key, RawInputModifiers, PhysicalKey, string?> releaseKey;
    private readonly Action<string> type;

    public MeasuredInput(Window window)
    {
        var platform = window.PlatformImpl!;
        move = ActionOf<Action<Point, RawInputModifiers>>(platform, "MouseMove");
        press = ActionOf<Action<Point, MouseButton, RawInputModifiers>>(platform, "MouseDown");
        release = ActionOf<Action<Point, MouseButton, RawInputModifiers>>(platform, "MouseUp");
        wheel = ActionOf<Action<Point, Vector, RawInputModifiers>>(platform, "MouseWheel");
        pressKey = ActionOf<Action<Key, RawInputModifiers, PhysicalKey, string?>>(platform, "KeyPress");
        releaseKey = ActionOf<Action<Key, RawInputModifiers, PhysicalKey, string?>>(platform, "KeyRelease");
        type = ActionOf<Action<string>>(platform, "TextInput");
    }

    public void Move(Point point) => move(point, RawInputModifiers.None);

    public void Drag(Point point) => move(point, RawInputModifiers.LeftMouseButton);

    public void Press(Point point) => press(point, MouseButton.Left, RawInputModifiers.None);

    public void Release(Point point) => release(point, MouseButton.Left, RawInputModifiers.None);

    public void Click(Point point)
    {
        Press(point);
        Release(point);
    }

    // The click that sends an entry of the tree to the inspector.
    public void MiddleClick(Point point)
    {
        press(point, MouseButton.Middle, RawInputModifiers.None);
        release(point, MouseButton.Middle, RawInputModifiers.None);
    }

    // The click that opens a context menu.
    public void RightClick(Point point)
    {
        press(point, MouseButton.Right, RawInputModifiers.None);
        release(point, MouseButton.Right, RawInputModifiers.None);
    }

    // The click that selects each entry from the selected one to this one.
    public void ShiftClick(Point point)
    {
        press(point, MouseButton.Left, RawInputModifiers.Shift);
        release(point, MouseButton.Left, RawInputModifiers.Shift);
    }

    // One step of the wheel towards the user.
    public void WheelDown(Point point) => wheel(point, new Vector(0, -1), RawInputModifiers.None);

    // One step of the wheel that changes the value under the pointer: down selects the next one of a list, up the one before.
    public void CtrlWheelDown(Point point) => wheel(point, new Vector(0, -1), RawInputModifiers.Control);

    public void CtrlWheelUp(Point point) => wheel(point, new Vector(0, 1), RawInputModifiers.Control);

    // The text goes to the focused control.
    public void Type(string text) => type(text);

    public void PressKey(Key key, PhysicalKey physicalKey)
    {
        pressKey(key, RawInputModifiers.None, physicalKey, null);
        releaseKey(key, RawInputModifiers.None, physicalKey, null);
    }

    // The interface of the headless window is internal to Avalonia.
    private static T ActionOf<T>(object platform, string name) where T : Delegate =>
        platform.GetType().GetInterface("Avalonia.Headless.IHeadlessWindow")!.GetMethod(name)!.CreateDelegate<T>(platform);
}
