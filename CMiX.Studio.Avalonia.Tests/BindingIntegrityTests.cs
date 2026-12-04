using Avalonia.Headless.XUnit;
using Avalonia.Logging;
using Avalonia.Threading;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    public class BindingIntegrityTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private const string AccessorErrorFragment = "Could not find a matching property accessor";

        [AvaloniaFact]
        public void MainWindow_Construction_GivesNoAccessorError()
        {
            var originalSink = Logger.Sink;
            var sink = new RecordingLogSink(originalSink);
            Logger.Sink = sink;

            try
            {
                var provider = TestServiceProviderFactory.Create();
                var window = windows.Add(TestServiceProviderFactory.CreateMainWindow(provider));
                window.Show();

                // Several passes let deferred bindings finish settling before the count is read.
                for (int i = 0; i < 5; i++)
                    Dispatcher.UIThread.RunJobs();

                var accessorErrors = sink.Entries
                    .Where(e => e.Area == LogArea.Binding && e.FlattenedText.Contains(AccessorErrorFragment))
                    .Select(e => e.FlattenedText)
                    .Distinct()
                    .ToList();

                Assert.Empty(accessorErrors);
            }
            finally
            {
                Logger.Sink = originalSink;
            }
        }
    }
}
