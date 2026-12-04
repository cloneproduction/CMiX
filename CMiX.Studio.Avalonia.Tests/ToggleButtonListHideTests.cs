// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Controls;
using CMiX.Studio.Avalonia.Views.Lists;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.Panels;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // The hide toggle of a list sets Manager.Hidden and shows it. In a section header, a click on it does not fold the section.
    public class ToggleButtonListHideTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private static Entity CreateEntity() =>
            (Entity)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(Entity));

        private Window Show(Control content)
        {
            var window = windows.Add(new Window { Content = content, Width = 400, Height = 300 });
            window.Show();
            Dispatcher.UIThread.RunJobs();
            return window;
        }

        private static ToggleButton ToggleOf(ToggleButtonListHide hide) =>
            hide.GetVisualDescendants().OfType<ToggleButton>().Single(toggle => toggle.Name == "groupHideToggle");

        [AvaloniaFact]
        public void Click_TheToggle_SetsHiddenOnTheListAndBack()
        {
            var entity = CreateEntity();
            var hide = new ToggleButtonListHide { Manager = entity.ModifierManager };
            var window = Show(new StackPanel { Children = { hide } });

            window.Click(ToggleOf(hide));
            var after = entity.ModifierManager.Hidden.Value;
            window.Click(ToggleOf(hide));

            Assert.True(after);
            Assert.False(entity.ModifierManager.Hidden.Value);
        }

        [AvaloniaFact]
        public void Hidden_SetOnTheList_ChecksTheToggle()
        {
            var entity = CreateEntity();
            var hide = new ToggleButtonListHide { Manager = entity.ModifierManager };
            Show(new StackPanel { Children = { hide } });

            entity.ModifierManager.Hidden.Value = true;
            Dispatcher.UIThread.RunJobs();

            Assert.True(ToggleOf(hide).IsChecked);
        }

        [AvaloniaFact]
        public void Click_TheToggleInASectionHeader_HidesTheListAndKeepsTheSectionOpen()
        {
            var entity = CreateEntity();
            var hide = new ToggleButtonListHide { Manager = entity.ModifierManager };
            var section = new ExpanderIndented { Header = "Modifiers", Toggles = hide, Content = new Border { Height = 80 } };
            var window = Show(new StackPanel { Children = { section } });

            window.Click(ToggleOf(hide));

            Assert.True(entity.ModifierManager.Hidden.Value);
            Assert.True(section.IsExpanded);
        }
    }
}
