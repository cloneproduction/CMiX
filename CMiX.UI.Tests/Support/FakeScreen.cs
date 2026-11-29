using Avalonia;
using CMiX.UI.Drag;

namespace CMiX.UI.Tests.Support
{
    // A screen as big as the window of the test.
    internal sealed class FakeScreen : IDisposable
    {
        private readonly Func<Visual, PixelPoint, PixelRect?> previous = CursorWin32.ScreenBoundsAt;

        public FakeScreen(PixelRect bounds) => CursorWin32.ScreenBoundsAt = (_, _) => bounds;

        public void Dispose() => CursorWin32.ScreenBoundsAt = previous;
    }
}
