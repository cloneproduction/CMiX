using Avalonia;
using Avalonia.Headless;
using CMiX.Studio.Avalonia;
using CMiX.Studio.Avalonia.Shell.Themes;

[assembly: AvaloniaTestApplication(typeof(CMiX.Studio.Avalonia.Tests.Support.TestAppBuilder))]

namespace CMiX.Studio.Avalonia.Tests.Support;

// The real renderer (Skia) draws the frames, so a test can measure pixels and the metrics of the font are the real ones.
// Starts the real App, so App.Initialize loads the styles of App.axaml. The tests build their own DI provider.
public static class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder.Configure<App>()
            .With(StudioFonts.Options())
            .UseSkia().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
    }
}
