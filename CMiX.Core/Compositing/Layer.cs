// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.ComponentModel;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Rendering;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;
using CMiX.Foundation.Factories;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Core.Compositing;

[DisplayName("Scene")]
public partial class Layer : ComposableBase, IMoveRestricted
{
    public Layer(PartFactory parts) : base(parts)
    {
        AmbientOcclusion = parts.Make<AmbientOcclusion>();
        LocalReflection = parts.Make<LocalReflection>();

        ModelEntityManager = parts.Make<PrefabManager>();

        // An entity that wears a group or a scene that holds this scene, at any depth, cannot go into it.
        ModelEntityManager.CanAddExistingItem = control => !ComposableLoopRules.WouldLoop(this, control);
        CameraManager = parts.Make<PrefabManager>();
        LightManager = parts.Make<PrefabManager>();
    }

    public AmbientOcclusion AmbientOcclusion { get; set; }
    public LocalReflection LocalReflection { get; set; }

    public PrefabManager ModelEntityManager { get; set; }
    public PrefabManager CameraManager { get; set; }
    public PrefabManager LightManager { get; set; }

    [ObservableProperty]
    private int selectedTabItemIndex;

    // The entities, cameras and lights of this layer that a layer of otherLayers also holds.
    public IReadOnlyList<IPrefab> GetSharedItems(IEnumerable<Layer> otherLayers)
    {
        var others = otherLayers.Where(other => !ReferenceEquals(other, this)).ToList();

        return new[] { ModelEntityManager, CameraManager, LightManager }
            .SelectMany(manager => manager.ManagerData.Items)
            .OfType<IPrefab>()
            .Where(item => others.Any(other => other.Holds(item)))
            .ToList();
    }

    // The other layers that also hold an item of this layer.
    public IReadOnlyList<Layer> GetLayersHolding(IControl item, IEnumerable<Layer> otherLayers) =>
        otherLayers.Where(other => !ReferenceEquals(other, this) && other.Holds(item)).ToList();

    // A layer cannot leave its composition while another layer there holds the same items.
    public IReadOnlyList<IPrefab> GetItemsBlockingMove(IEnumerable<IControl> siblings) =>
        GetSharedItems(siblings.OfType<Layer>());

    private bool Holds(IControl item) =>
        ModelEntityManager.ManagerData.Items.Contains(item)
        || CameraManager.ManagerData.Items.Contains(item)
        || LightManager.ManagerData.Items.Contains(item);

    public override void Dispose()
    {
        ModelEntityManager.Dispose();
        CameraManager.Dispose();
        LightManager.Dispose();
        base.Dispose();
    }
}
