using Avalonia.Headless.XUnit;
using Avalonia.Logging;
using Avalonia.Threading;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests;

public class BindingIntegrityTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private const string AccessorErrorFragment = "Could not find a matching property accessor";

    [AvaloniaFact]
    public void MainWindow_Construction_GivesNoAccessorError()
    {
        var accessorErrors = AccessorErrorsOf(() =>
        {
            var provider = TestServiceProviderFactory.Create();
            windows.Add(TestServiceProviderFactory.CreateMainWindow(provider)).Show();
        });

        Assert.Empty(accessorErrors);
    }

    [AvaloniaFact]
    public void MainWindow_WithAFilledProject_GivesNoAccessorError()
    {
        var accessorErrors = AccessorErrorsOf(() => PanelInspectorScreen.Show(windows));

        Assert.Empty(accessorErrors);
    }

    // The different accessor errors that the bindings log while the window shows.
    private static List<string> AccessorErrorsOf(Action show)
    {
        var originalSink = Logger.Sink;
        var sink = new RecordingLogSink(originalSink);
        Logger.Sink = sink;

        try
        {
            show();

            // Several passes let deferred bindings finish settling before the count is read.
            for (int i = 0; i < 5; i++)
                Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            Logger.Sink = originalSink;
        }

        return sink.Entries
            .Where(e => e.Area == LogArea.Binding && e.FlattenedText.Contains(AccessorErrorFragment))
            .Select(e => e.FlattenedText)
            .Distinct()
            .ToList();
    }
}
