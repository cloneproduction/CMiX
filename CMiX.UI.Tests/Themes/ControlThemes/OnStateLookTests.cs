// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Themes.ControlThemes
{
    // The on states read the roles of the theme, not the accent: SurfaceOn for a control that is on, SurfaceOpen for an open drop down
    // and SurfaceSelected for a selected entry of a list.
    public class OnStateLookTests
    {
        private static Color Fill(Control control, string part)
        {
            TestWindow.Show(control, 300, 100);
            Dispatcher.UIThread.RunJobs();
            return ((ISolidColorBrush)Parts.Find<Border>(control, part).Background!).Color;
        }

        private static ListBoxItem SelectSecond(ListBox list)
        {
            list.ItemsSource = new[] { "A", "B", "C" };
            TestWindow.Show(list, 300, 100);
            list.SelectedIndex = 1;
            Dispatcher.UIThread.RunJobs();
            return list.GetVisualDescendants().OfType<ListBoxItem>().ElementAt(1);
        }

        [AvaloniaFact]
        public void Check_AToggleButton_GivesItTheOnSurface()
        {
            var toggle = new ToggleButton { Content = "Toggle", IsChecked = true };

            Assert.Equal(Tokens.Color("SurfaceOnBrush"), Fill(toggle, "border"));
        }

        [AvaloniaTheory]
        [InlineData("ToggleButtonPopupSurface")]
        [InlineData("ToggleButtonIconBoxed")]
        [InlineData("ToggleButtonPause")]
        public void Check_AToggleButtonTheme_GivesItTheOnSurface(string theme)
        {
            var toggle = new ToggleButton { Theme = Tokens.Theme(theme), Content = "Toggle", IsChecked = true };

            Assert.Equal(Tokens.Color("SurfaceOnBrush"), Fill(toggle, "border"));
        }

        [AvaloniaFact]
        public void Check_ARadioButton_GivesItTheOnSurface()
        {
            var radio = new RadioButton { Content = "Radio", IsChecked = true };

            Assert.Equal(Tokens.Color("SurfaceOnBrush"), Fill(radio, "radioButtonBorder"));
        }

        [AvaloniaFact]
        public void Select_AJoinedChoiceOfAList_GivesItTheOnSurface()
        {
            var item = SelectSecond(new ListBox { Theme = Tokens.Theme("ListBoxInline") });

            Assert.Equal(Tokens.Color("SurfaceOnBrush"), ((ISolidColorBrush)Parts.Find<Border>(item, "Bd").Background!).Color);
        }

        [AvaloniaTheory]
        [InlineData("ToggleButtonComboBox")]
        public void Open_ADropDown_GivesItsToggleTheOpenSurface(string theme)
        {
            var toggle = new ToggleButton { Theme = Tokens.Theme(theme), IsChecked = true };

            Assert.Equal(Tokens.Color("SurfaceOpenBrush"), Fill(toggle, "border"));
        }

        [AvaloniaFact]
        public void Select_AnEntryOfAList_GivesItTheSelectedSurface()
        {
            var item = SelectSecond(new ListBox { Theme = Tokens.Theme("ListBoxEditableList") });

            Assert.Equal(Tokens.Color("SurfaceSelectedBrush"), ((ISolidColorBrush)Parts.Find<Border>(item, "Bd").Background!).Color);
        }

        [AvaloniaFact]
        public void Select_AnEntryOfAComboBox_GivesItTheSelectedSurface()
        {
            var item = new ComboBoxItem { Content = "Item", IsSelected = true };

            Assert.Equal(Tokens.Color("SurfaceSelectedBrush"), Fill(item, "root"));
        }
    }
}
