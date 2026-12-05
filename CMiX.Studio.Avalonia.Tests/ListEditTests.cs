// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Undo;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // The edits that the tree and the entry menu share.
    public class ListEditTests
    {
        private static (PrefabManager List, UndoManager Undo, IControl[] Items) Create(int itemCount)
        {
            var provider = TestServiceProviderFactory.Create();
            var list = provider.GetRequiredService<PrefabManager>();
            for (var i = 0; i < itemCount; i++)
                list.AddItem(typeof(Entity));

            return (list, provider.GetRequiredService<UndoManager>(), list.ManagerData.Items.ToArray());
        }

        private static TargetPlace PlaceOf(PrefabManager list, IControl item) => Assert.IsType<TargetPlace>(TargetPlace.Of(list, item));

        [Fact]
        public void CanMoveItem_TheFirstAndTheLastItem_StopAtTheEdges()
        {
            var (list, _, items) = Create(3);

            Assert.False(ListEdit.CanMoveItemUp(PlaceOf(list, items[0])));
            Assert.True(ListEdit.CanMoveItemDown(PlaceOf(list, items[0])));
            Assert.True(ListEdit.CanMoveItemUp(PlaceOf(list, items[2])));
            Assert.False(ListEdit.CanMoveItemDown(PlaceOf(list, items[2])));
        }

        [Fact]
        public void CanMoveItem_AnItemOfAnotherList_CannotMove()
        {
            var (list, _, _) = Create(2);
            var (_, _, others) = Create(1);

            var place = Assert.IsType<TargetPlace>(TargetPlace.Reached(list, others[0]));

            Assert.Equal(-1, place.Index);
            Assert.False(ListEdit.CanMoveItemUp(place));
            Assert.False(ListEdit.CanMoveItemDown(place));
        }

        [Fact]
        public void MoveItemUpAndDown_TheMiddleItem_MoveItOnePlace()
        {
            var (list, _, items) = Create(3);

            ListEdit.MoveItemUp(PlaceOf(list, items[1]));
            Assert.Equal(new[] { items[1], items[0], items[2] }, list.ManagerData.Items);

            ListEdit.MoveItemDown(PlaceOf(list, items[1]));
            Assert.Equal(items, list.ManagerData.Items);
        }

        [Fact]
        public void MoveItemToTopAndBottom_TheMiddleItem_MoveItToTheEdges()
        {
            var (list, _, items) = Create(3);

            ListEdit.MoveItemToTop(PlaceOf(list, items[1]));
            Assert.Equal(new[] { items[1], items[0], items[2] }, list.ManagerData.Items);

            ListEdit.MoveItemToBottom(PlaceOf(list, items[1]));
            Assert.Equal(new[] { items[0], items[2], items[1] }, list.ManagerData.Items);
        }

        [Fact]
        public void MoveItemToBottom_AnItem_KeepsTheSelectionAndIsOneUndoStep()
        {
            var (list, undo, items) = Create(3);
            list.SelectAt(1);

            ListEdit.MoveItemToBottom(PlaceOf(list, items[0]));
            Assert.Same(items[1], list.SelectedItem);

            undo.Undo();
            Assert.Equal(items, list.ManagerData.Items);
        }

        [Fact]
        public void DuplicateItem_AnItem_PutsTheCopyAfterIt()
        {
            var (list, _, items) = Create(3);

            ListEdit.DuplicateItem(PlaceOf(list, items[0]));

            Assert.Equal(4, list.ManagerData.Items.Count);
            Assert.Same(items[0], list.ManagerData.Items[0]);
            Assert.DoesNotContain(list.ManagerData.Items[1], items);
            Assert.Same(items[1], list.ManagerData.Items[2]);
        }

        [Fact]
        public void RemoveItem_AnItem_TakesItOutAsOneUndoStep()
        {
            var (list, undo, items) = Create(3);

            ListEdit.RemoveItem(PlaceOf(list, items[1]));
            Assert.Equal(new[] { items[0], items[2] }, list.ManagerData.Items);

            undo.Undo();
            Assert.Equal(items, list.ManagerData.Items);
        }

        [Fact]
        public void Of_AnItemOutsideTheList_GivesNoPlace()
        {
            var (list, _, items) = Create(1);
            var (other, _, _) = Create(0);

            Assert.Null(TargetPlace.Of(other, items[0]));
            Assert.Null(TargetPlace.Of(list, null));
        }
    }
}
