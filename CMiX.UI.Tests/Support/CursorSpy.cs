using Avalonia;
using CMiX.UI.Drag;

namespace CMiX.UI.Tests.Support
{
    // Takes the place of the cursor placement of the controls, so a test sees where the cursor would go and the
    // real cursor of the person who runs the tests does not jump.
    internal sealed class CursorSpy : IDisposable
    {
        private readonly Action<Point> previous;

        public CursorSpy()
        {
            previous = CursorWin32.CursorPlacer;
            CursorWin32.CursorPlacer = Placed.Add;
        }

        public List<Point> Placed { get; } = new();

        public void Dispose() => CursorWin32.CursorPlacer = previous;
    }
}
