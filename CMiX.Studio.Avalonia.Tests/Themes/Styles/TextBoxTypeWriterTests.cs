// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Styling;
using Avalonia.Threading;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Themes.Styles
{
    // The text area gets the minimum height of every input field. It grows with its text.
    public class TextBoxTypeWriterTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private TextBox Show(string text)
        {
            var textBox = new TextBox
            {
                Theme = (ControlTheme)Application.Current!.FindResource("TextBoxTypeWriter")!,
                Text = text,
                Width = 160,
                VerticalAlignment = VerticalAlignment.Top,
            };
            windows.Add(new Window { Content = textBox, Width = 300, Height = 200 }).Show();
            Dispatcher.UIThread.RunJobs();
            return textBox;
        }

        private static double ControlHeightMD() => (double)Application.Current!.FindResource("ControlHeightMD")!;

        [AvaloniaFact]
        public void Show_TwoLines_GrowsHigherThanAValueField()
        {
            Assert.True(Show("One\nTwo").Bounds.Height > ControlHeightMD());
        }
    }
}
