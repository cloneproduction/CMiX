// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Assets.Mesh;
using CMiX.Core.Factories;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Themes;
using CMiX.UI.Controls.Choices;
using CMiX.UI.Controls.Parts;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Assets.Mesh
{
    // Text3DSettings view: the text alignment and the paragraph alignment are rows of icon buttons.
    public class Text3DSettingsViewTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private CMiX.Studio.Avalonia.Views.Text3DSettings Show()
        {
            StudioIcons.Register();
            var provider = TestServiceProviderFactory.Create();
            var source = provider.GetRequiredService<ControlFactory>().Create(typeof(Text3DSettings));
            var view = new CMiX.Studio.Avalonia.Views.Text3DSettings { DataContext = source };
            var window = windows.Add(new Window { Content = view, Width = 500, Height = 900 });
            window.Show();
            Dispatcher.UIThread.RunJobs();
            return view;
        }

        [AvaloniaTheory]
        [InlineData("Text Alignment")]
        [InlineData("Paragraph Alignment")]
        public void Show_Alignments_AreRowsOfIconButtons(string caption)
        {
            var view = Show();

            var row = view.GetVisualDescendants().OfType<ListBoxCaptioned>().Single(c => c.Caption == caption);

            var keys = row.GetVisualDescendants().OfType<AppIcon>().Select(icon => icon.IconKey);
            Assert.Equal(new[] { "AlignLeft", "AlignCenter", "AlignRight", "AlignJustify" }, keys);
        }
    }
}
