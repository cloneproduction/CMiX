// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.ObjectModel;
using CMiX.Core.Prefabs;
using Xunit;

namespace CMiX.Core.Tests.Prefabs
{
    public class CollectionTrackerTests
    {
        private readonly ObservableCollection<object> _list = new();
        private readonly List<string> _calls = new();
        private int _changes;

        private CollectionTracker<string> Start()
        {
            var tracker = new CollectionTracker<string>(_list, item => _calls.Add("+" + item), item => _calls.Add("-" + item), () => _changes++);
            tracker.Start();
            return tracker;
        }

        [Fact]
        public void Start_WithItems_AddsTheItemsOfTheType()
        {
            _list.Add("a");
            _list.Add(1);
            _list.Add("b");

            Start();

            Assert.Equal(new[] { "+a", "+b" }, _calls);
            Assert.Equal(0, _changes);
        }

        [Fact]
        public void Add_AnItem_CallsOnAddedAndOnChanged()
        {
            Start();

            _list.Add("a");
            _list.Add(1);

            Assert.Equal(new[] { "+a" }, _calls);
            Assert.Equal(2, _changes);
        }

        [Fact]
        public void Remove_AnItem_CallsOnRemoved()
        {
            _list.Add("a");
            Start();

            _list.Remove("a");

            Assert.Equal(new[] { "+a", "-a" }, _calls);
            Assert.Equal(1, _changes);
        }

        [Fact]
        public void Replace_AnItem_RemovesTheOldAndAddsTheNew()
        {
            _list.Add("a");
            Start();

            _list[0] = "b";

            Assert.Equal(new[] { "+a", "-a", "+b" }, _calls);
        }

        [Fact]
        public void Move_AnItem_AddsAndRemovesNothingAndCallsOnChanged()
        {
            _list.Add("a");
            _list.Add("b");
            Start();

            _list.Move(0, 1);

            Assert.Equal(new[] { "+a", "+b" }, _calls);
            Assert.Equal(1, _changes);
        }

        [Fact]
        public void Reset_OfTheList_RemovesEveryItemAndScansTheList()
        {
            _list.Add("a");
            _list.Add("b");
            Start();
            _calls.Clear();

            _list.Clear();
            _list.Add("c");

            Assert.Equal(new[] { "-a", "-b", "+c" }, _calls);
            Assert.Equal(2, _changes);
        }

        [Fact]
        public void Add_TheSameItemTwice_CallsOnAddedOnce()
        {
            Start();

            _list.Add("a");
            _list.Add("a");

            Assert.Equal(new[] { "+a" }, _calls);
        }

        [Fact]
        public void Dispose_TheTracker_StopsFollowingTheList()
        {
            var tracker = Start();

            tracker.Dispose();
            _list.Add("a");

            Assert.Empty(_calls);
            Assert.Equal(0, _changes);
        }
    }
}
