// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Entities;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Prefabs;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Tree.Entries;
using CMiX.Studio.Avalonia.Tree.Nodes;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;
using Layer = CMiX.Core.Compositing.Layer;

namespace CMiX.Studio.Avalonia.Tests.Support;

// The scenes and the finders that the pure tests of the tree share.
internal static class TreeScenes
{
    // Layer 1 of A gets two entities with modifiers, a camera and a filter. Layer 2 of A gets a filter. Layer 2 of B gets one entity.
    public static void Fill(Scene scene)
    {
        var layer1 = scene.LayerOfA(0);
        layer1.ModelEntityManager.Edits.AddItem(typeof(Entity));
        layer1.ModelEntityManager.Edits.AddItem(typeof(Entity));
        layer1.CameraManager.Edits.AddItem(typeof(Camera));
        layer1.TextureModifierManager.Edits.AddItem(typeof(Blur));
        var first = (Entity)layer1.ModelEntityManager.ManagerData.Items[0];
        first.ModifierManager.Edits.AddItem(typeof(TranslateModifier));
        first.ModifierManager.Edits.AddItem(typeof(ScaleModifier));
        var second = (Entity)layer1.ModelEntityManager.ManagerData.Items[1];
        second.ModifierManager.Edits.AddItem(typeof(TranslateModifier));
        scene.LayerOfA(1).TextureModifierManager.Edits.AddItem(typeof(Blur));
        LayerOfB(scene, 1).ModelEntityManager.Edits.AddItem(typeof(Entity));
    }

    // The scene of Fill, and the second entity of layer 1 of A shows under layer 2 of A too.
    public static void ShareAnEntity(Scene scene)
    {
        Fill(scene);
        scene.LayerOfA(1).ModelEntityManager.Edits.AddExistingItem((IPrefab)scene.LayerOfA(0).ModelEntityManager.ManagerData.Items[1]);
    }

    // Opens every entry.
    public static Scene Opened(Scene scene)
    {
        foreach (var node in scene.All())
            node.IsExpanded = true;

        return scene;
    }

    public static Layer LayerOfB(Scene scene, int index) => (Layer)scene.B.LayerManager.ManagerData.Items[index];

    public static TreeNode Entity(Scene scene, int index) => scene.Rows<EntitiesGroup>(0)[index];

    public static TreeNode Modifier(Scene scene, int entity, int index) => Scene.Rows<ModifiersGroup>(Entity(scene, entity))[index];

    public static TreeNode EntityOfB(Scene scene) => Scene.Rows<EntitiesGroup>(scene.LayerNodeOfB(1))[0];

    // The entries and every entry under them, in tree order.
    public static IEnumerable<TreeEntry> AllEntries(IEnumerable<TreeEntry> entries) =>
        entries.SelectMany(entry => AllEntries(entry.Children).Prepend(entry));
}
