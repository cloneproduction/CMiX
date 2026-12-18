using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Tests.Support;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CMiX.UI.Controls.Choices;
using CMiX.UI.Menus;
using CMiX.UI.Tests.Support;

namespace CMiX.Studio.Avalonia.Tests
{
    // A combo shows a Reset menu only when it has a reset command, and the menu restores the default.
    public class ComboResetTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private Window Host(Control content)
        {
            var window = windows.Add(new Window { Content = content, Width = 400, Height = 300 });
            window.Show();
            Dispatcher.UIThread.RunJobs();
            return window;
        }

        private static ComboBoxCaptioned NewCombo() =>
            new() { Width = 200, Height = 30, ItemsSource = new[] { "A", "B" }, SelectedItem = "A" };

        [AvaloniaFact]
        public void Combo_WithoutResetCommand_HasNoMenu()
        {
            var combo = NewCombo();
            Host(combo);

            Assert.False(ContextMenuOpener.HasMenu(combo));
        }

        private static void ClickReset(Control editor) =>
            MenuEntries.Click(ContextMenuRequest.Open(editor)!.Items.OfType<MenuItem>().Single(i => Equals(i.Header, "Reset")));

        [AvaloniaFact]
        public void Combo_WithResetCommand_HasAResetMenuThatRunsIt()
        {
            var ran = false;
            var combo = NewCombo();
            combo.ResetCommand = new RelayCommand(() => ran = true);
            Host(combo);

            ClickReset(combo);

            Assert.True(ran);
        }

        [AvaloniaFact]
        public void Combo_LosesTheMenu_WhenTheCommandIsRemoved()
        {
            var combo = NewCombo();
            combo.ResetCommand = new RelayCommand(() => { });
            Host(combo);
            Assert.True(ContextMenuOpener.HasMenu(combo));

            combo.ResetCommand = null;

            Assert.False(ContextMenuOpener.HasMenu(combo));
        }

        [AvaloniaFact]
        public void Combo_ContextRequestOnTheCombo_OpensTheResetMenu()
        {
            var combo = NewCombo();
            combo.ResetCommand = new RelayCommand(() => { });
            Host(combo);

            var inner = combo.GetVisualDescendants().OfType<ComboBox>().Single();
            inner.RaiseEvent(new global::Avalonia.Controls.ContextRequestedEventArgs { Source = inner });
            Dispatcher.UIThread.RunJobs();

            Assert.True(combo.ContextMenu!.IsOpen);
        }

        [AvaloniaFact]
        public void Combo_ContextRequestInsideTheDropDown_OpensNoMenu()
        {
            var combo = NewCombo();
            combo.ResetCommand = new RelayCommand(() => { });
            Host(combo);
            var inner = combo.GetVisualDescendants().OfType<ComboBox>().Single();
            inner.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();
            var popup = inner.GetVisualDescendants().OfType<global::Avalonia.Controls.Primitives.Popup>().First();
            var item = popup.Child!.GetVisualDescendants().OfType<ComboBoxItem>().First();

            item.RaiseEvent(new global::Avalonia.Controls.ContextRequestedEventArgs { Source = item });
            Dispatcher.UIThread.RunJobs();

            Assert.Null(combo.ContextMenu);
        }

        [AvaloniaFact]
        public void Combo_AfterARightClick_TheNextLeftClickKeepsTheDropDownOpen()
        {
            var combo = NewCombo();
            combo.ResetCommand = new RelayCommand(() => { });
            var window = Host(combo);
            var inner = combo.GetVisualDescendants().OfType<ComboBox>().Single();
            var toggle = inner.GetVisualDescendants().OfType<ToggleButton>().Single();

            PointerInput.Click(window, toggle, MouseButton.Right);
            Assert.True(combo.ContextMenu!.IsOpen);
            Assert.False(inner.IsDropDownOpen);
            combo.ContextMenu.Close();
            PointerInput.Click(window, toggle, MouseButton.Left);

            Assert.True(inner.IsDropDownOpen);
        }

        [AvaloniaFact]
        public void Reset_TheSetAlphaAlphaBlendCombo_RestoresTheModelDefault()
        {
            var filter = (SetAlpha)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(SetAlpha));
            var view = new CMiX.Studio.Avalonia.Views.SetAlpha { DataContext = filter };
            Host(view);
            var original = filter.AlphaBlend.Value;
            filter.AlphaBlend.Value = Enum.GetValues<CMiX.Shaders.AlphaBlend>().First(v => v != original);

            var combo = view.GetVisualDescendants().OfType<ComboBoxCaptioned>().Single(c => c.Caption == "Alpha Blend");
            ClickReset(combo);

            Assert.Equal(original, filter.AlphaBlend.Value);
        }
    }
}
