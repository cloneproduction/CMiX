// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core;
using CMiX.Core.Prefabs;
using CMiX.Core.Undo;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Nodes;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Tree;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Panels;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CameraModel = CMiX.Core.Rendering.Cameras.Camera;
using CameraView = CMiX.Studio.Avalonia.Views.Camera;
using Composition = CMiX.Core.Compositing.Composition;
using CompositionView = CMiX.Studio.Avalonia.Views.Composition;
using FullscreenQuad = CMiX.Core.Entities.FullscreenQuad;
using FullscreenQuadView = CMiX.Studio.Avalonia.Views.FullscreenQuad;
using Layer = CMiX.Core.Compositing.Layer;
using LightModel = CMiX.Core.Rendering.Lights.LightEntity;
using LightView = CMiX.Studio.Avalonia.Views.LightEntity;
using TextEntity = CMiX.Core.Entities.TextEntity;
using TextEntityView = CMiX.Studio.Avalonia.Views.TextEntity;

namespace CMiX.Studio.Avalonia.Tests.Views.Areas
{
    // The title bar of the inspector: its height, the kind color, the icon, the name and the toggles of the item.
    public class PanelInspectorHeaderTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        // The title bar has the height of an entry of the tree. The icon is in the middle of the bar.
        [AvaloniaFact]
        public void Show_TheHeader_HasTheHeightOfATreeEntry()
        {
            var screen = PanelInspectorScreen.Show(windows);
            screen.Select(screen.CompositionNode);

            var height = Convert.ToDouble(Application.Current!.FindResource("ControlHeightMD"));
            Assert.Equal(24, height);
            Assert.Equal(height, screen.Header.Bounds.Height);

            var icon = screen.HeaderIcon;
            var iconMiddle = icon.TranslatePoint(new Point(0, icon.Bounds.Height / 2), screen.Header)!.Value.Y;
            Assert.Equal(height / 2, iconMiddle, 1);
        }

        // The whole title bar has the inspected tint of the entry in the tree and its icon.
        [AvaloniaFact]
        public void Select_AnItem_GivesTheHeaderTheTintAndTheIconOfItsEntry()
        {
            var screen = PanelInspectorScreen.Show(windows);
            var palette = CMiX.Studio.Avalonia.Tree.Kinds.CategoryPalette.FromApplication();
            var tree = screen.Window.GetVisualDescendants().OfType<PanelProjectTree>().Single();
            foreach (var node in new[] { screen.CompositionNode, screen.LayerNode, screen.Group<EntitiesGroup>(), screen.Group<LightsGroup>() })
            {
                screen.Select(node);
                var colors = palette.ForListTree(node.Category!.Value, node.ComposableDepth);

                Assert.Equal(colors.Inspected, ((global::Avalonia.Media.ISolidColorBrush)screen.Header.Background!).Color);
                Assert.Equal(node.EntryIconKey, screen.HeaderIcon.IconKey);
                if (tree.Entries.EntryOf(node) is { } entry)
                    Assert.Equal(entry.IconKey, screen.HeaderIcon.IconKey);
            }
        }

        // The icon is the first part of the box: PaddingContent from the left edge. The name is a selected card name.
        [AvaloniaFact]
        public void Show_TheIconAndTheName_HaveTheLookOfTheInspectedTreeEntry()
        {
            var screen = PanelInspectorScreen.Show(windows);
            var palette = CMiX.Studio.Avalonia.Tree.Kinds.CategoryPalette.FromApplication();
            foreach (var node in new[] { screen.LayerNode, screen.Group<EntitiesGroup>() })
            {
                screen.Select(node);
                var icon = screen.HeaderIcon;

                Assert.Equal(((Thickness)Application.Current!.FindResource("PaddingContent")!).Left, icon.TranslatePoint(new Point(0, 0), screen.Header)!.Value.X, 1);
                Assert.Equal(Convert.ToDouble(Application.Current!.FindResource("IconSize")), icon.Bounds.Width);

                var kind = palette.For(node.Category!.Value, node.ComposableDepth, node.KindDepth).Of(CMiX.Studio.Avalonia.Tree.Kinds.ToneRole.KindSelected);
                Assert.Equal(kind, ((global::Avalonia.Media.ISolidColorBrush)icon.Foreground!).Color);

                var white = ((global::Avalonia.Media.ISolidColorBrush)Application.Current!.FindResource("ActiveForegroundBrush")!).Color;
                var name = screen.Title;
                Assert.Equal(global::Avalonia.Media.FontWeight.Normal, name.FontWeight);
                Assert.Equal(Convert.ToDouble(Application.Current!.FindResource("FontSizeMD")), name.FontSize);
                Assert.Equal(white, ((global::Avalonia.Media.ISolidColorBrush)name.Foreground!).Color);
            }
        }

        [AvaloniaFact]
        public void Show_TheHeaderOfAnItem_HasTheEditableNameAndTheTogglesAtTheRight()
        {
            var screen = PanelInspectorScreen.Show(windows);
            screen.Select(screen.LayerNode);

            var visibility = screen.VisibilityToggle!;
            var mask = screen.MaskToggle!;
            Assert.True(visibility.IsEffectivelyVisible);
            Assert.True(mask.IsEffectivelyVisible);
            Assert.True(screen.NameEditor.IsEffectivelyVisible);

            var headerWidth = screen.Header.Bounds.Width;
            // The mask is first and the visibility is on the far right.
            var visibilitySlot = (Control)visibility.Parent!;
            var visibilityRight = visibilitySlot.TranslatePoint(new Point(visibilitySlot.Bounds.Width, 0), screen.Header)!.Value.X;
            var maskLeft = mask.TranslatePoint(new Point(0, 0), screen.Header)!.Value.X;
            var visibilityLeft = visibility.TranslatePoint(new Point(0, 0), screen.Header)!.Value.X;
            var nameRight = screen.NameEditor.TranslatePoint(new Point(screen.NameEditor.Bounds.Width, 0), screen.Header)!.Value.X;
            // The eye has the same distance to the right edge as the eye of the tree entry.
            var eye = visibility.GetVisualDescendants().OfType<AppIcon>().First();
            var eyeRight = eye.TranslatePoint(new Point(eye.Bounds.Width, 0), screen.Header)!.Value.X;
            var entry = screen.Window.GetVisualDescendants().OfType<PanelProjectTree>().Single().Entries.EntryOf(screen.LayerNode)!;
            var treeEye = entry.Toggles.GetVisualDescendants().OfType<ToggleButton>().Single(button => button.Name == "visibilityToggle")
                .GetVisualDescendants().OfType<AppIcon>().First();
            var treeEyeRight = treeEye.TranslatePoint(new Point(treeEye.Bounds.Width, 0), entry)!.Value.X;
            Assert.Equal(headerWidth - (double)Application.Current!.FindResource("SpacingContent")! - (double)Application.Current!.FindResource("SpacingIcons")!, visibilityRight, 1);
            Assert.Equal(entry.Bounds.Width - treeEyeRight, headerWidth - eyeRight, 1);
            Assert.True(maskLeft < visibilityLeft);

            var white = ((global::Avalonia.Media.ISolidColorBrush)Application.Current!.FindResource("ActiveForegroundBrush")!).Color;
            Assert.Equal(white, ((global::Avalonia.Media.ISolidColorBrush)visibility.Foreground!).Color);
            Assert.Equal(white, ((global::Avalonia.Media.ISolidColorBrush)mask.Foreground!).Color);
            Assert.True(nameRight <= maskLeft + 0.5, "The name goes under the toggles.");
        }

        [AvaloniaFact]
        public void Show_TheToggles_HaveTheSlotsOfTheToggleColumnOfTheTree()
        {
            var screen = PanelInspectorScreen.Show(windows);
            screen.Select(screen.LayerNode);

            var tree = screen.Window.GetVisualDescendants().OfType<PanelProjectTree>().Single();
            var treeToggles = tree.Entries.EntryOf(screen.LayerNode)!.Toggles;
            var treeSlots = treeToggles.GetVisualDescendants().OfType<Border>().Where(border => border.Classes.Contains("slot") && border.IsEffectivelyVisible).ToList();
            var treeButtons = treeToggles.GetVisualDescendants().OfType<ToggleButton>().Where(button => button.IsEffectivelyVisible).ToList();

            var slots = screen.Header.GetVisualDescendants().OfType<Border>().Where(border => border.Classes.Contains("slot")).ToList();
            var buttons = screen.Header.GetVisualDescendants().OfType<ToggleButton>().Where(button => button.IsEffectivelyVisible).ToList();

            // The header has one slot and one button for each of the tree, with the same size. The slots are SpacingIcons apart.
            Assert.Equal(treeSlots.Count, slots.Count);
            Assert.Equal(treeButtons.Count, buttons.Count);
            Assert.Equal(treeButtons.Select(button => button.Name), buttons.Select(button => button.Name));
            Assert.Equal(4, slots.Count);
            Assert.Equal(treeSlots.Select(slot => slot.Bounds.Size), slots.Select(slot => slot.Bounds.Size));
            Assert.All(slots, slot => Assert.Equal((double)Application.Current!.FindResource("ControlHeightXS")!, slot.Bounds.Width));
            var firstRight = slots[0].TranslatePoint(new Point(slots[0].Bounds.Width, 0), screen.Header)!.Value.X;
            var secondLeft = slots[1].TranslatePoint(new Point(0, 0), screen.Header)!.Value.X;
            Assert.Equal((double)Application.Current!.FindResource("SpacingIcons")!, secondLeft - firstRight, 1);
        }

        [AvaloniaFact]
        public void Edit_TheTogglesAndTheName_ChangeTheItem()
        {
            var screen = PanelInspectorScreen.Show(windows);
            screen.Select(screen.LayerNode);
            var layer = (Layer)screen.LayerNode.Item!;

            var visible = layer.Hidden.Value;
            screen.VisibilityToggle!.IsChecked = !visible;
            Assert.Equal(!visible, layer.Hidden.Value);

            screen.MaskToggle!.IsChecked = true;
            Assert.True(layer.Mask.IsMask.Value);

            screen.NameEditor.Text = "Renamed";
            Assert.Equal("Renamed", layer.Name.Value);
        }

        [AvaloniaFact]
        public void Show_EachKindOfItem_GivesTheMaskToggleToACompositionAndALayerOnly()
        {
            var screen = PanelInspectorScreen.Show(windows);
            var entity = screen.Group<EntitiesGroup>().Children[0];

            screen.Select(screen.CompositionNode);
            Assert.True(screen.MaskToggle!.IsEffectivelyVisible);

            screen.Select(entity);
            Assert.True(screen.VisibilityToggle!.IsEffectivelyVisible);
            Assert.True(screen.MaskToggle is null || !screen.MaskToggle.IsEffectivelyVisible);

            screen.Select(screen.Group<EntitiesGroup>());
            Assert.False(screen.VisibilityToggle!.IsEffectivelyVisible);
            Assert.True(screen.NameEditor.IsReadOnly);
            Assert.Equal("Entities", screen.Title.Text);
        }
    }
}
