// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Studio.Avalonia.ViewModels.Tree.Rows;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;

namespace CMiX.Studio.Avalonia.Tests
{
    public class TreeNodeTests
    {
        [Fact]
        public void ToggleExpand_ACardTwice_ClosesAndOpensIt()
        {
            var node = CreateScene().NodeA;
            var before = node.IsExpanded;

            node.ToggleExpand();
            var toggled = node.IsExpanded;
            node.ToggleExpand();

            Assert.Equal(!before, toggled);
            Assert.Equal(before, node.IsExpanded);
        }

        [Fact]
        public void RowIconKey_AGroupNode_IsTheFolder()
        {
            var group = Scene.LayersOf(CreateScene().NodeA);

            Assert.NotEqual(ListTreeIcons.GroupKey, group.IconKey);
            Assert.Equal(ListTreeIcons.GroupKey, group.RowIconKey);
        }

        [Fact]
        public void Header_AnEmptyCommitOnANullName_KeepsTheNameAndMakesNoUndoStep()
        {
            var scene = CreateScene();
            scene.A.PrefabService.Name.Value = null;
            scene.ClearUndo();

            scene.NodeA.Header = string.Empty;

            Assert.Null(scene.A.PrefabService.Name.Value);
            Assert.False(scene.Undo.CanUndo);
        }

        [Fact]
        public void RowIconKey_AnItemNode_IsItsIconKey()
        {
            var node = CreateScene().NodeA;

            Assert.Equal(node.IconKey, node.RowIconKey);
        }
    }
}
