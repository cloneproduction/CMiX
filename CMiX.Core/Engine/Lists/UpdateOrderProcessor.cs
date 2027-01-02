// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Visibility;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Rendering.Lights;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation;

namespace CMiX.Core.Engine.Lists;

// Keeps the ids of the prefabs that must update, in the order of the update.
// All the modulators come first, so a modifier reads the value of the same frame. A hidden modulator is in the list, because a value can still read it.
// The other prefabs are in the list when they are not hidden. OrderedIds is a new array after each change, so another thread can read it without a lock.
public class UpdateOrderProcessor
{
    // The order after the modulators. The first row updates first. The kinds in one row have no order between them.
    private static readonly Type[][] UpdateOrder =
    [
        [typeof(IModifier)],
        [typeof(ITextureSource)],
        [typeof(IModelEntity), typeof(LightEntity), typeof(Camera)],
        [typeof(Layer)],
        [typeof(Composition)],
        [typeof(Project)],
    ];

    private readonly ControlRepository repository;
    private readonly VisibilityProcessor visibility;

    public UpdateOrderProcessor(ControlRepository repository, VisibilityProcessor visibility)
    {
        this.repository = repository;
        this.visibility = visibility;

        visibility.Changed += Refresh;
        Refresh();
    }

    public IReadOnlyList<Guid> OrderedIds { get; private set; } = [];

    // The last row is tested first, so a control that fits two rows gets the later one. A control of no known kind updates before the rows.
    private static int Position(IControl control)
    {
        for (var row = UpdateOrder.Length - 1; row >= 0; row--)
            if (UpdateOrder[row].Any(type => type.IsInstanceOfType(control)))
                return row;

        return -1;
    }

    private void Refresh()
    {
        var prefabs = repository.Controls.OfType<IPrefab>().ToList();
        var modulators = prefabs.OfType<IModulator>().ToList();
        var shownPrefabs = prefabs
            .Except(modulators)
            .Where(prefab => !visibility.IsHidden(prefab.ID))
            .OrderBy(Position);

        OrderedIds = [.. modulators.Concat(shownPrefabs).Select(prefab => prefab.ID)];
    }
}
