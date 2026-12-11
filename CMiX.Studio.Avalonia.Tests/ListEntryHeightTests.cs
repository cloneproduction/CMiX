using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Colors;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Controls.ColorPicker;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // Every control is as high as an entry, so an entry fits its content and the entries are apart by the token SpacingItem.
    public class ListEntryHeightTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private static double Token(string key) => (double)Application.Current!.FindResource(key)!;

        [AvaloniaFact]
        public void AColorEntry_IsAsHighAsTheEntry_AndTheEntriesAreApartBySpacing()
        {
            var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
            var palette = (ColorPaletteModifier)factory.Create(typeof(ColorPaletteModifier));
            palette.ColorManager.AddItem(typeof(Color));
            palette.ColorManager.AddItem(typeof(Color));
            var view = new CMiX.Studio.Avalonia.Views.ColorPaletteModifier { DataContext = palette };
            windows.Add(new Window { Content = view, Width = 600, Height = 900 }).Show();
            Dispatcher.UIThread.RunJobs();

            var entries = view.GetVisualDescendants().OfType<ListBoxItem>().ToList();
            var swatch = entries[0].GetVisualDescendants().OfType<SelectorColor>().Single();

            Assert.Equal(Token("ControlHeightMD"), entries[0].Bounds.Height);
            Assert.Equal(entries[0].Bounds.Height, swatch.Bounds.Height);
            Assert.Equal(Token("SpacingItem"), entries[1].Bounds.Y - entries[0].Bounds.Bottom);
        }
    }
}
