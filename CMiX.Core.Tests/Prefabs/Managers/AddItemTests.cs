// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Tests.Support;
using CMiX.Foundation;
using CMiX.Foundation.Undo;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Core.Tests.Prefabs.Managers;

public class AddItemTests
{
    private readonly PrefabManager _list;
    private readonly UndoManager _undo;
    private readonly List<IControl> _before;

    public AddItemTests()
    {
        var provider = TestServiceProviderFactory.Create();
        _list = provider.GetRequiredService<PrefabManager>();
        _undo = provider.GetRequiredService<UndoManager>();
        for (var i = 0; i < 3; i++)
            _list.Edits.AddItem(typeof(Composition));
        _before = _list.ManagerData.Items.ToList();
        _undo.Clear();
    }

    private IControl AddAt(int index)
    {
        IControl added = null!;
        _list.Edits.AddItemAt(typeof(Composition), index, item => added = item);
        return added;
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    public void AddItemAt_IndexInTheList_PutsTheItemThere(int index)
    {
        var added = AddAt(index);

        var expected = _before.ToList();
        expected.Insert(index, added);
        Assert.Equal(expected, _list.ManagerData.Items);
        Assert.Same(added, _list.SelectedItem);
    }

    [Fact]
    public void AddItemAt_UndoThenRedo_PutsTheItemAtTheSameIndex()
    {
        var added = AddAt(1);

        for (var i = 0; i < 2; i++)
        {
            _undo.Undo();
            Assert.Equal(_before, _list.ManagerData.Items);

            _undo.Redo();
            Assert.Same(added, _list.ManagerData.Items[1]);
            Assert.Equal(4, _list.ManagerData.Items.Count);
        }
    }
}
