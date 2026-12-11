// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia.Controls;
using CMiX.Studio.Avalonia.Tree;

namespace CMiX.Studio.Avalonia.Views.Tree.Input.Scroll
{
    // Room under the entries lets the view stay where it was when a close takes entries away.
    internal sealed class TreeEndRoom : TreeBehavior
    {
        private const int EntriesInView = 3;

        protected override void OnWatch(ProjectTree tree) => Context.Scroller.AddHandler(ScrollViewer.ScrollChangedEvent, OnScrollChanged);

        protected override void OnUnwatch() => Context.Scroller.RemoveHandler(ScrollViewer.ScrollChangedEvent, OnScrollChanged);

        private void OnScrollChanged(object? sender, ScrollChangedEventArgs e) => SetEndRoom();

        public void SetEndRoom()
        {
            var entries = Context.Entries;
            var scroller = Context.Scroller;
            var space = Context.EndRoomSpace;
            var pitch = entries.Sizes.Pitch;
            var content = entries.DesiredSize.Height;
            var room = content > scroller.Viewport.Height + 0.5 ? Math.Max(0, scroller.Viewport.Height - EntriesInView * pitch) : 0;
            if (Math.Abs(space.Height - room) > 0.5)
                space.Height = room;
        }
    }
}
