using System.Collections.ObjectModel;
using CMiX.Studio.Avalonia.Tree;
using CMiX.Studio.Avalonia.Tree.Nodes;

namespace CMiX.Studio.Avalonia.Tests.Support
{
    // The tree has one entry under its root, the Compositions group. The tests ask for the entries of the compositions under it.
    internal static class ProjectTreeTestExtensions
    {
        public static TreeNode CompositionsNode(this ProjectTree tree) => tree.Roots[0];

        public static ObservableCollection<TreeNode> CompositionNodes(this ProjectTree tree) => tree.Roots[0].Children;
    }
}
