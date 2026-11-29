using Avalonia;
using CMiX.UI.Drag;

namespace CMiX.UI.Tests.Support
{
    // Windows no longer gives the mouse to the window of the test. Avalonia does not see it, so its capture stays.
    internal sealed class MouseTakenByAnotherWindow : IDisposable
    {
        private readonly Func<Visual, bool> previous = CursorWin32.HoldsMouse;

        public MouseTakenByAnotherWindow() => CursorWin32.HoldsMouse = _ => false;

        public void Dispose() => CursorWin32.HoldsMouse = previous;
    }
}
