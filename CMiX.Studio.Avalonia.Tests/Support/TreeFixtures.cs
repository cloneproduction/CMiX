using CMiX.Core.Assets;
using CMiX.Core.Compositing;
using CMiX.Core.Entities;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Visibility;
using CMiX.Core.Rendering;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Texturing.Filters;
using CMiX.Foundation;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Language;
using CMiX.Studio.Avalonia.Shell.FileDrop;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Nodes;
using Microsoft.Extensions.DependencyInjection;

namespace CMiX.Studio.Avalonia.Tests.Support;

// Builds a project and its tree for the tree tests.
internal static class TreeFixtures
{
    // A project, its tree and its first two compositions. A and B are null when the project does not hold them.
    internal sealed record Scene
    {
        public IServiceProvider Provider { get; init; } = null!;
        public Project Project { get; init; } = null!;
        public UndoManager Undo { get; init; } = null!;
        public ProjectTree Tree { get; init; } = null!;
        public Composition A { get; init; } = null!;
        public Composition B { get; init; } = null!;

        public void ClearUndo() => Undo.Clear();

        public TreeDropRules DropRules => new();

        // The drop itself, with the services of the project and no tree.
        public DropOutcome Drop(TreeNode source, TreeNode target, DropPosition position) =>
            new TreeDrop(DropRules, Provider.GetRequiredService<Log>(), Provider.GetRequiredService<StackRules>(), Provider.GetRequiredService<TransactionManager>())
                .Drop(source, target, position);

        public Composition Composition => A;
        public Layer Layer => LayerOfA(0);
        public Layer LayerOfA(int index) => (Layer)A.LayerManager.ManagerData.Items[index];

        public TreeNode NodeA => Tree.CompositionNodes()[0];
        public TreeNode NodeB => Tree.CompositionNodes()[1];
        public TreeNode CompositionNode => NodeA;
        public TreeNode LayerNode => LayerNodeOfA(0);
        public TreeNode LayerNodeOfA(int index) => LayersOf(NodeA)[index];
        public TreeNode LayerNodeOfB(int index) => LayersOf(NodeB)[index];

        // The rows of the layers of a composition: the first rows under the composition.
        public static TreeNode[] LayersOf(TreeNode composition) => Rows<LayersGroup>(composition);

        // The rows under a node of the list of this kind.
        public static TreeNode[] Rows<T>(TreeNode node) where T : TreeGroup => node.Rows<T>();
        public TreeNode[] Rows<T>(int layerIndex) where T : TreeGroup => Rows<T>(LayerNodeOfA(layerIndex));
        public TreeNode[] Rows(int layerIndex, Type kind) => LayerNodeOfA(layerIndex).Children.Where(child => kind.IsInstanceOfType(child.List?.Group)).ToArray();

        // The kinds of the lists that a node shows, in the order of its rows.
        public static string[] ListKinds(TreeNode node) => node.Lists.Select(KindNameOf).ToArray();

        // The name of the kind of a list: Entities for an EntitiesGroup.
        public static string KindNameOf(TreeList list) => list.Group.GetType().Name.Replace("Group", string.Empty);

        // Every node of the tree, in tree order.
        public IEnumerable<TreeNode> All() => TreeTestScreen.All(Tree.Roots);
    }

    // Adds one composition per value of layers, with that number of layers. The default is A with two layers and B with one.
    // fill adds more items before the tree is made.
    public static Scene CreateScene(int[]? layers = null, Action<Scene>? fill = null)
    {
        layers ??= [2, 1];
        var provider = TestServiceProviderFactory.Create();
        var project = provider.GetRequiredService<Project>();
        foreach (var _ in layers)
            project.CompositionManager.Edits.AddItem(typeof(Composition));
        for (var i = 0; i < layers.Length; i++)
        {
            var composition = (Composition)project.CompositionManager.ManagerData.Items[i];
            for (var j = 0; j < layers[i]; j++)
                composition.LayerManager.Edits.AddItem(typeof(Layer));
        }

        var undo = provider.GetRequiredService<UndoManager>();
        var scene = new Scene
        {
            Provider = provider,
            Project = project,
            Undo = undo,
            A = layers.Length > 0 ? (Composition)project.CompositionManager.ManagerData.Items[0] : null!,
            B = layers.Length > 1 ? (Composition)project.CompositionManager.ManagerData.Items[1] : null!
        };
        fill?.Invoke(scene);
        return scene with { Tree = CreateTree(provider) };
    }

    // A new tree of the project of the provider, with the services of the provider.
    public static ProjectTree CreateTree(IServiceProvider provider) =>
        new(provider.GetRequiredService<Project>(),
            provider.GetRequiredService<TransactionManager>(),
            provider.GetRequiredService<Log>(),
            provider.GetRequiredService<ShortcutMap>(),
            provider.GetRequiredService<PathDropRules>(),
            provider.GetRequiredService<InterfaceState>(),
            provider.GetRequiredService<VisibilityProcessor>(),
            provider.GetRequiredService<StackRules>(),
            provider.GetRequiredService<ControlRepository>(),
            provider.GetRequiredService<OutputRules>(),
            provider.GetRequiredService<LanguageWatcher>(),
            provider.GetRequiredService<UndoManager>());

    // One entry of the first layer that shows two lists: its entities, then its cameras.
    public static TreeNode EntryOfEntitiesAndCameras(Scene scene) =>
        new(scene.Tree, null, null, null, "Layer",
            [new EntitiesGroup(scene.Layer, scene.Layer.ModelEntityManager), new CamerasGroup(scene.Layer, scene.Layer.CameraManager)]);

    // Adds two entities and two cameras to the layer.
    public static void AddEntitiesAndCameras(Layer layer)
    {
        layer.ModelEntityManager.Edits.AddItem(typeof(Entity));
        layer.ModelEntityManager.Edits.AddItem(typeof(Entity));
        layer.CameraManager.Edits.AddItem(typeof(Camera));
        layer.CameraManager.Edits.AddItem(typeof(Camera));
    }

    // The items of the entities, then the items of the cameras: the rows of EntryOfEntitiesAndCameras.
    public static IControl[] EntitiesThenCameras(Layer layer) =>
        layer.ModelEntityManager.ManagerData.Items.Concat(layer.CameraManager.ManagerData.Items).ToArray();

    // Adds two entities, one filter and three modifiers to the layer.
    public static void AddKinds(Layer layer)
    {
        layer.ModelEntityManager.Edits.AddItem(typeof(Entity));
        layer.ModelEntityManager.Edits.AddItem(typeof(Entity));
        layer.TextureModifierManager.Edits.AddItem(typeof(Blur));
        for (var i = 0; i < 3; i++)
            layer.ModifierManager.Edits.AddItem(typeof(TranslateModifier));
    }
}
