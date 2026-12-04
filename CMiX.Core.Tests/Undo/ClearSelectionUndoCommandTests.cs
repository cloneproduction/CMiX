// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Undo;
using Xunit;
using CMiX.Core.Tests.Support;
using FakeControl = CMiX.Core.Tests.Support.FakeItemList.FakeControl;

namespace CMiX.Core.Tests.Undo
{
    public class ClearSelectionUndoCommandTests
    {
        [Fact]
        public void Execute_WithASelection_SelectsNothing()
        {
            var a = new FakeControl();
            var list = new FakeItemList { Items = { a }, SelectedItem = a };

            new ClearSelectionUndoCommand(list).Execute();

            Assert.Null(list.SelectedItem);
            Assert.Equal(new[] { "ClearSelection" }, list.Calls);
        }

        [Fact]
        public void Undo_AfterExecute_SelectsThePreviousItem()
        {
            var a = new FakeControl();
            var b = new FakeControl();
            var list = new FakeItemList { Items = { a, b }, SelectedItem = b };
            var command = new ClearSelectionUndoCommand(list);
            command.Execute();

            command.Undo();

            Assert.Same(b, list.SelectedItem);
            Assert.Equal(new[] { "ClearSelection", "SelectAt 1" }, list.Calls);
        }

        [Fact]
        public void Execute_AfterUndo_ClearsTheSelectionAgain()
        {
            var a = new FakeControl();
            var b = new FakeControl();
            var list = new FakeItemList { Items = { a, b }, SelectedItem = b };
            var command = new ClearSelectionUndoCommand(list);
            command.Execute();
            command.Undo();

            command.Execute();

            Assert.Null(list.SelectedItem);
            Assert.Equal(new[] { "ClearSelection", "SelectAt 1", "ClearSelection" }, list.Calls);
        }
    }
}
