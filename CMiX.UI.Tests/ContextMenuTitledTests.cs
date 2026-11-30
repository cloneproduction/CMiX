// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using CMiX.UI.Menus;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // A menu of ContextMenuTitled asks the controls around its owner for more rows each time it opens.
    public class ContextMenuTitledTests
    {
        private sealed class Shown
        {
            public Shown(Window window, Border owner, ContextMenu menu)
            {
                Window = window;
                Owner = owner;
                Menu = menu;
            }

            public Window Window { get; }

            public Border Owner { get; }

            public ContextMenu Menu { get; }

            public int Requests { get; set; }

            public string[] Headers() => Menu.ItemsSource!.OfType<MenuItem>().Select(row => row.Header?.ToString() ?? string.Empty).ToArray();
        }

        // The parent of the owner adds a line and the row Extra at each opening.
        private static Shown Show()
        {
            var owner = new Border();
            var builder = new ContextMenuTitled(owner, () => "Owner");
            builder.Action("test.one", "One", () => { });
            var menu = builder.Build();
            owner.ContextMenu = menu;
            var parent = new StackPanel { Children = { owner } };
            var window = new Window { Content = parent, Width = 400, Height = 300 };
            var shown = new Shown(window, owner, menu);
            parent.AddHandler(ContextMenuTitled.RowsRequestedEvent, (_, e) =>
            {
                shown.Requests++;
                e.AddLine();
                e.AddRow(new MenuItem { Header = "Extra" });
            });
            window.Show();
            Dispatcher.UIThread.RunJobs();
            return shown;
        }

        private static void OpenAndClose(Shown shown)
        {
            shown.Menu.Open(shown.Owner);
            Dispatcher.UIThread.RunJobs();
            shown.Menu.Close();
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaFact]
        public void Open_Twice_RaisesTheEventOnTheOwnerAtEachOpeningAndKeepsOneCopyOfTheAddedRows()
        {
            var shown = Show();

            OpenAndClose(shown);
            OpenAndClose(shown);

            Assert.Equal(2, shown.Requests);
            Assert.Equal(new[] { "Owner", "-", "One", "-", "Extra" }, shown.Headers());
            shown.Window.Close();
        }

        [AvaloniaFact]
        public void ContextRequest_Once_RaisesTheEventOnce()
        {
            var shown = Show();

            ContextMenuInput.Request(shown.Owner);

            Assert.True(shown.Menu.IsOpen);
            Assert.Equal(1, shown.Requests);
            Assert.Equal(new[] { "Owner", "-", "One", "-", "Extra" }, shown.Headers());
            shown.Menu.Close();
            shown.Window.Close();
        }
    }
}
