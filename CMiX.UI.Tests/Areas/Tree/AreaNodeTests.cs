// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.UI.Areas.Tree;
using Xunit;

namespace CMiX.UI.Tests.Areas.Tree
{
    public class AreaNodeTests
    {
        private static AreaSplit NewSplit() => new AreaSplit(SplitDirection.Horizontal, 0.5, new AreaLeaf("a"), new AreaLeaf("b"));

        [Fact]
        public void Match_ASplitWithResult_CallsTheSplitFunction()
        {
            var split = NewSplit();

            var result = split.Match(s => s == split ? "split" : "other", l => "leaf");

            Assert.Equal("split", result);
        }

        [Fact]
        public void Match_ALeafWithResult_CallsTheLeafFunction()
        {
            var leaf = new AreaLeaf("a");

            var result = leaf.Match(s => "split", l => l == leaf ? "leaf" : "other");

            Assert.Equal("leaf", result);
        }

        [Fact]
        public void Match_ASplitWithActions_CallsTheSplitAction()
        {
            var split = NewSplit();
            AreaNode? called = null;

            split.Match(s => called = s, l => called = null);

            Assert.Same(split, called);
        }

        [Fact]
        public void Match_ALeafWithActions_CallsTheLeafAction()
        {
            var leaf = new AreaLeaf("a");
            AreaNode? called = null;

            leaf.Match(s => called = null, l => called = l);

            Assert.Same(leaf, called);
        }
    }
}
