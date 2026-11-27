// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Prefabs;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Core.Texturing.Sources;
using CMiX.Studio.Avalonia.Themes;
using CMiX.UI.Controls;
using CMiX.UI.Controls.Boolean;
using CMiX.UI.Controls.Enum;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // TextEntity view: the horizontal alignment is a row of icon buttons.
    public class TextEntityViewTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        [AvaloniaFact]
        public void Show_HorizontalAlignment_IsARowOfIconButtons()
        {
            StudioIcons.Register();
            var provider = TestServiceProviderFactory.Create();
            var source = provider.GetRequiredService<ControlFactory>().Create(typeof(CMiX.Core.Compositing.TextEntity));
            var view = new Views.TextEntity { DataContext = source };
            var window = windows.Add(new Window { Content = view, Width = 500, Height = 900 });
            window.Show();
            Dispatcher.UIThread.RunJobs();

            var row = view.GetVisualDescendants().OfType<ListBoxCaptioned>().Single(c => c.Caption == "Horizontal Alignment");

            var keys = row.GetVisualDescendants().OfType<AppIcon>().Select(icon => icon.IconKey);
            Assert.Equal(new[] { "AlignLeft", "AlignCenter", "AlignRight" }, keys);
        }

        [AvaloniaFact]
        public void Show_Anchor_IsAComboBoxCaptionedWithTheIconAndTheName()
        {
            StudioIcons.Register();
            var provider = TestServiceProviderFactory.Create();
            var source = provider.GetRequiredService<ControlFactory>().Create(typeof(CMiX.Core.Compositing.TextEntity));
            var view = new Views.TextEntity { DataContext = source };
            var window = windows.Add(new Window { Content = view, Width = 500, Height = 900 });
            window.Show();
            Dispatcher.UIThread.RunJobs();

            var anchor = view.GetVisualDescendants().OfType<ComboBoxCaptioned>().Single(c => c.Caption == "Anchor");

            Assert.Same(Application.Current!.FindResource("DataTemplateValueIconName"), anchor.ItemTemplate);
        }

        [AvaloniaFact]
        public void Show_Style_IsTogglesTextStyleBoundToStyle()
        {
            StudioIcons.Register();
            var provider = TestServiceProviderFactory.Create();
            var source = (CMiX.Core.Compositing.TextEntity)provider.GetRequiredService<ControlFactory>().Create(typeof(CMiX.Core.Compositing.TextEntity));
            var view = new Views.TextEntity { DataContext = source };
            var window = windows.Add(new Window { Content = view, Width = 500, Height = 900 });
            window.Show();
            Dispatcher.UIThread.RunJobs();

            source.Style.Value = TextStyle.Bold;
            Dispatcher.UIThread.RunJobs();

            var control = view.GetVisualDescendants().OfType<Views.TogglesTextStyle>().Single();
            var bold = control.GetVisualDescendants().OfType<ToggleButtonCMiX>().Single(t => Equals(ToolTip.GetTip(t), "Bold"));
            Assert.True(bold.IsChecked);
        }
    }
}
