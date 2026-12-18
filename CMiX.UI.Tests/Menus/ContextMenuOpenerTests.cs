// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Menus;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Menus
{
    // ContextMenuOpener builds a new menu at each context request and opens it under the cursor.
    public class ContextMenuOpenerTests
    {
        private sealed class Builds
        {
            private readonly Control owner;

            public Builds(Control owner)
            {
                this.owner = owner;
            }

            public List<ContextMenu> Menus { get; } = new();

            public Dictionary<ContextMenu, int> Opened { get; } = new();

            public ContextMenu Build()
            {
                var builder = new ContextMenuTitled(owner, "test", () => "Owner");
                builder.Add(new MenuAction("test.one", "One", "Copy", () => { }));
                var menu = builder.Build();
                Opened[menu] = 0;
                menu.Opened += (_, _) => Opened[menu]++;
                Menus.Add(menu);
                return menu;
            }
        }

        private static Builds AttachTo(Control owner)
        {
            var builds = new Builds(owner);
            ContextMenuOpener.Attach(owner, builds.Build);
            return builds;
        }

        private static string[] Headers(ContextMenu menu) =>
            menu.ItemsSource!.OfType<MenuItem>().Select(entry => entry.Header?.ToString() ?? string.Empty).ToArray();

        [AvaloniaFact]
        public void Open_TwoRequests_BuildTwoMenusAndKeepOnlyTheSecondOpen()
        {
            var owner = new Border();
            TestWindow.Show(owner);
            var builds = AttachTo(owner);

            ContextMenuRequest.Open(owner);
            var second = ContextMenuRequest.Open(owner);

            Assert.Equal(2, builds.Menus.Count);
            Assert.False(builds.Menus[0].IsOpen);
            Assert.True(builds.Menus[1].IsOpen);
            Assert.Same(builds.Menus[1], second);
            Assert.Equal(1, builds.Opened[builds.Menus[0]]);
            Assert.Equal(1, builds.Opened[builds.Menus[1]]);
        }

        [AvaloniaFact]
        public void Open_OnAnEditorInACard_OpensOnlyTheMenuOfTheEditor()
        {
            var editor = new Border();
            var card = new Card { Content = editor };
            TestWindow.Show(card);
            var editorBuilds = AttachTo(editor);
            var cardBuilds = AttachTo(card);

            ContextMenuRequest.Open(editor);

            Assert.Single(editorBuilds.Menus);
            Assert.True(editorBuilds.Menus[0].IsOpen);
            Assert.Empty(cardBuilds.Menus);
        }

        [AvaloniaFact]
        public void Open_RequestHandledOnTheTunnel_OpensNoMenu()
        {
            var owner = new Border();
            TestWindow.Show(owner);
            var builds = AttachTo(owner);
            owner.AddHandler(Control.ContextRequestedEvent, (_, e) => e.Handled = true, RoutingStrategies.Tunnel);

            ContextMenuRequest.Open(owner);

            Assert.Empty(builds.Menus);
            Assert.Null(owner.ContextMenu);
        }

        [AvaloniaFact]
        public void Open_ParentAddsEntries_ShowsTheEntriesInTheNewMenu()
        {
            var owner = new Border();
            var parent = new StackPanel { Children = { owner } };
            TestWindow.Show(parent);
            AttachTo(owner);
            parent.AddHandler(ContextMenuTitled.EntriesRequestedEvent, (_, e) => e.Add(new MenuItem { Header = "Extra" }));

            ContextMenuRequest.Open(owner);
            var menu = ContextMenuRequest.Open(owner);

            Assert.Equal(new[] { "One", "Extra" }, Headers(menu!));
        }

        [AvaloniaFact]
        public void Open_RightPressAndReleaseOnAListBoxItem_OpensOneMenu()
        {
            var list = new ListBox { ItemsSource = new[] { "First", "Second" } };
            var window = TestWindow.Show(list);
            var item = (Control)list.ContainerFromIndex(0)!;
            var builds = AttachTo(item);
            TestWindow.Render();
            var at = PointerInput.CenterOf(window, item);

            window.MouseMove(at);
            window.MouseDown(at, MouseButton.Right);
            window.MouseUp(at, MouseButton.Right);
            Dispatcher.UIThread.RunJobs();

            Assert.Single(builds.Menus);
            Assert.True(builds.Menus[0].IsOpen);
        }

        [AvaloniaFact]
        public void Open_BuildGivesNull_LeavesTheRequestUnhandled()
        {
            var owner = new Border();
            TestWindow.Show(owner);
            ContextMenuOpener.Attach(owner, () => null);
            var request = new ContextRequestedEventArgs { Source = owner };

            owner.RaiseEvent(request);
            Dispatcher.UIThread.RunJobs();

            Assert.False(request.Handled);
            Assert.Null(owner.ContextMenu);
        }

        [AvaloniaFact]
        public void HasMenu_AfterDetach_IsFalse()
        {
            var owner = new Border();
            AttachTo(owner);
            Assert.True(ContextMenuOpener.HasMenu(owner));

            ContextMenuOpener.Detach(owner);

            Assert.False(ContextMenuOpener.HasMenu(owner));
        }

        [AvaloniaFact]
        public void Detach_WithAnOpenMenu_ClosesAndClearsTheMenu()
        {
            var owner = new Border();
            TestWindow.Show(owner);
            AttachTo(owner);
            var menu = ContextMenuRequest.Open(owner);
            Assert.True(menu!.IsOpen);

            ContextMenuOpener.Detach(owner);

            Assert.False(menu.IsOpen);
            Assert.Null(owner.ContextMenu);
        }
    }
}
