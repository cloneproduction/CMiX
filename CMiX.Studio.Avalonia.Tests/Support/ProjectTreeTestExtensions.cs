using System.Collections.ObjectModel;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tests.Support;

// The rows under the root of the tree are the compositions.
internal static class ProjectTreeTestExtensions
{
    public static ObservableCollection<TreeNode> CompositionNodes(this ProjectTree tree) => tree.Roots;

    // The rows of the list of this kind, under the node or under its source row.
    public static TreeNode[] Rows<T>(this TreeNode node) where T : TreeGroup => node.ShownRows().Where(child => child.List?.Group is T).ToArray();

    // The rows under the node, and the rows under its source row in the place of the row.
    public static IEnumerable<TreeNode> ShownRows(this TreeNode node) =>
        node.Children.SelectMany(child => child.SourceOf is not null ? child.Children.Prepend(child) : new[] { child });
}
