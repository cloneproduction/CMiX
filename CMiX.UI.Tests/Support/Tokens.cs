using Avalonia;
using Avalonia.Media;
using Avalonia.Styling;
using Xunit;

namespace CMiX.UI.Tests.Support
{
    // The sizes of the tests come from the same tokens as the controls, so no test holds a height as a number.
    public static class Tokens
    {
        public static T Get<T>(object key)
        {
            var application = Application.Current!;

            Assert.True(application.TryGetResource(key, application.ActualThemeVariant, out var value), $"The token {key} is missing.");
            return (T)value!;
        }

        public static ISolidColorBrush Brush(string key) => Get<ISolidColorBrush>(key);

        public static Color Color(string key) => Brush(key).Color;

        public static ControlTheme Theme(string key) => Get<ControlTheme>(key);

        // The theme of a type: the theme that a control of that type takes when it names no theme.
        public static ControlTheme Theme(Type type) => Get<ControlTheme>(type);

        public static double RowHeight => Get<double>("ControlHeightMD");

        // The space above and below the rows of a ListBoxCMiX.
        public static double ListMargin => Get<Thickness>("ListScrollMargin").Top + Get<Thickness>("ListScrollMargin").Bottom;

        public static double SpacingItem => Get<double>("SpacingItem");

        public static double SpacingSM => Get<double>("SpacingSM");

        // The distance from the top of a row to the top of the next one.
        public static double RowPitch => RowHeight + SpacingItem;

        // The height of a ListBoxCMiX that shows the given number of rows.
        public static double ListHeight(int rows) => rows * RowPitch - SpacingItem + ListMargin;

        public static int ListVisibleItems => Get<int>("ListVisibleItems");
    }
}
