using System.Collections.ObjectModel;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tests.Support;

// The rows under the root of the tree are the compositions.
internal static class ProjectTreeTestExtensions
{
    public static ObservableCollection<TreeNode> CompositionNodes(this ProjectTree tree) => tree.Roots;

    // The rows of the list of this kind, under the node.
    public static TreeNode[] Rows<T>(this TreeNode node) where T : TreeGroup => node.Children.Where(child => child.List?.Group is T).ToArray();
}
