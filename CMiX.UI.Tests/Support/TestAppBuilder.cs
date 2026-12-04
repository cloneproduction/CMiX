using Avalonia;
using Avalonia.Headless;

[assembly: AvaloniaTestApplication(typeof(CMiX.UI.Tests.Support.TestAppBuilder))]

namespace CMiX.UI.Tests.Support
{
    public static class TestAppBuilder
    {
        public static AppBuilder BuildAvaloniaApp()
        {
            return AppBuilder.Configure<TestApp>()
                .UseHeadless(new AvaloniaHeadlessPlatformOptions());
        }
    }
}
