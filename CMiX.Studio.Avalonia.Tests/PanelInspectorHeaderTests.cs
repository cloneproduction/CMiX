// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using CMiX.Core;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.ViewModels;
using CMiX.Studio.Avalonia.ViewModels.Tree;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Managers;
using CMiX.UI.Controls;
using CMiX.UI.Controls.String;
using CMiX.UI.Panels;
using CMiX.Core.Undo;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CameraModel = CMiX.Core.Rendering.Cameras.Camera;
using CameraView = CMiX.Studio.Avalonia.Views.Camera;
using Composition = CMiX.Core.Compositing.Composition;
using CompositionView = CMiX.Studio.Avalonia.Views.Composition;
using FullscreenQuad = CMiX.Core.Compositing.FullscreenQuad;
using FullscreenQuadView = CMiX.Studio.Avalonia.Views.FullscreenQuad;
using Layer = CMiX.Core.Compositing.Layer;
using LightModel = CMiX.Core.Rendering.Lights.LightEntity;
using LightView = CMiX.Studio.Avalonia.Views.LightEntity;
using TextEntity = CMiX.Core.Compositing.TextEntity;
using TextEntityView = CMiX.Studio.Avalonia.Views.TextEntity;

namespace CMiX.Studio.Avalonia.Tests
{
    // The title bar of the inspector: its height, the kind color, the icon, the name and the toggles of the item.
    public class PanelInspectorHeaderTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        // The title bar has the height of a row of the tree. The icon is in the middle of the bar.
        [AvaloniaFact]
        public void Show_TheHeader_HasTheHeightOfATreeRow()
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

        // The whole title bar has the inspected tint of the row in the tree, its left border and its icon.
        [AvaloniaFact]
        public void Select_AnItem_GivesTheHeaderTheTintTheBorderAndTheIconOfItsRow()
        {
            var screen = PanelInspectorScreen.Show(windows);
            var palette = CMiX.Studio.Avalonia.Themes.CategoryPalette.FromApplication();
            var tree = screen.Window.GetVisualDescendants().OfType<ListTreeProject>().Single();
            foreach (var node in new[] { screen.CompositionNode, screen.LayerNode, screen.Group<EntitiesGroup>(), screen.Group<LightsGroup>() })
            {
                screen.Select(node);
                var colors = palette.ForListTree(node.Category!.Value, node.ComposableDepth);

                Assert.Equal(colors.Inspected, ((global::Avalonia.Media.ISolidColorBrush)screen.Header.Background!).Color);
                Assert.Equal(colors.SelectionBorder, ((global::Avalonia.Media.ISolidColorBrush)HeaderMark(screen).Background!).Color);
                Assert.Equal(CMiX.Studio.Avalonia.ViewModels.ListTree.ListTreeIcons.KeyOf(node), screen.HeaderIcon.IconKey);
                if (tree.Rows.RowOf(node) is { } row)
                    Assert.Equal(row.IconKey, screen.HeaderIcon.IconKey);
            }
        }

        // The icon sits in the square cell of a tree row: 5 px from the left edge, the 3 px border counted inside. The name is a selected card name.
        [AvaloniaFact]
        public void Show_TheIconAndTheName_HaveTheLookOfTheInspectedTreeRow()
        {
            var screen = PanelInspectorScreen.Show(windows);
            var palette = CMiX.Studio.Avalonia.Themes.CategoryPalette.FromApplication();
            foreach (var node in new[] { screen.LayerNode, screen.Group<EntitiesGroup>() })
            {
                screen.Select(node);
                var mark = HeaderMark(screen);
                var icon = screen.HeaderIcon;

                Assert.Equal(0, mark.TranslatePoint(new Point(0, 0), screen.Header)!.Value.X, 1);
                Assert.Equal(3, mark.Bounds.Width);
                Assert.Equal(screen.Header.Bounds.Height, mark.Bounds.Height);
                Assert.Equal(5, icon.TranslatePoint(new Point(0, 0), screen.Header)!.Value.X, 1);
                Assert.Equal(Convert.ToDouble(Application.Current!.FindResource("IconSizeXS")), icon.Bounds.Width);

                var kind = palette.For(node.Category!.Value, node.ComposableDepth, node.KindDepth).Of(CMiX.Studio.Avalonia.Themes.ToneRole.KindSelected);
                Assert.Equal(kind, ((global::Avalonia.Media.ISolidColorBrush)icon.Foreground!).Color);

                var white = ((global::Avalonia.Media.ISolidColorBrush)Application.Current!.FindResource("ActiveForegroundBrush")!).Color;
                var name = screen.Title;
                Assert.Equal(global::Avalonia.Media.FontWeight.Normal, name.FontWeight);
                Assert.Equal(Convert.ToDouble(Application.Current!.FindResource("FontSizeMD")), name.FontSize);
                Assert.Equal(white, ((global::Avalonia.Media.ISolidColorBrush)name.Foreground!).Color);
            }
        }

        private static Border HeaderMark(PanelInspectorScreen screen) =>
            screen.Header.GetVisualDescendants().OfType<Border>().Single(border => border.Name == "headerMark");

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
            // The eye has the same distance to the right edge as the eye of the tree row.
            var eye = visibility.GetVisualDescendants().OfType<AppIcon>().First();
            var eyeRight = eye.TranslatePoint(new Point(eye.Bounds.Width, 0), screen.Header)!.Value.X;
            var row = screen.Window.GetVisualDescendants().OfType<ListTreeProject>().Single().Rows.RowOf(screen.LayerNode)!;
            var treeEye = row.Toggles.GetVisualDescendants().OfType<ToggleButton>().Single(button => button.Name == "visibilityToggle")
                .GetVisualDescendants().OfType<AppIcon>().First();
            var treeEyeRight = treeEye.TranslatePoint(new Point(treeEye.Bounds.Width, 0), row)!.Value.X;
            Assert.Equal(headerWidth - (double)Application.Current!.FindResource("SpacingIcons")!, visibilityRight, 1);
            Assert.Equal(row.Bounds.Width - treeEyeRight, headerWidth - eyeRight, 1);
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

            var tree = screen.Window.GetVisualDescendants().OfType<ListTreeProject>().Single();
            var treeToggles = tree.Rows.RowOf(screen.LayerNode)!.Toggles;
            var treeSlots = treeToggles.GetVisualDescendants().OfType<Border>().Where(border => border.Classes.Contains("slot") && border.IsEffectivelyVisible).ToList();
            var treeButtons = treeToggles.GetVisualDescendants().OfType<ToggleButton>().Where(button => button.IsEffectivelyVisible).ToList();

            var slots = screen.Header.GetVisualDescendants().OfType<Border>().Where(border => border.Classes.Contains("slot")).ToList();
            var buttons = screen.Header.GetVisualDescendants().OfType<ToggleButton>().ToList();

            // The header has one slot and one button for each of the tree, with the same size. The slots are SpacingIcons apart.
            Assert.Equal(treeSlots.Count, slots.Count);
            Assert.Equal(treeButtons.Count, buttons.Count);
            Assert.Equal(treeButtons.Select(button => button.Name), buttons.Select(button => button.Name));
            Assert.Equal(2, slots.Count);
            Assert.Equal(treeSlots.Select(slot => slot.Bounds.Size), slots.Select(slot => slot.Bounds.Size));
            Assert.All(slots, slot => Assert.Equal(14, slot.Bounds.Width));
            var firstRight = slots[1].TranslatePoint(new Point(slots[1].Bounds.Width, 0), screen.Header)!.Value.X;
            var secondLeft = slots[0].TranslatePoint(new Point(0, 0), screen.Header)!.Value.X;
            Assert.Equal((double)Application.Current!.FindResource("SpacingIcons")!, secondLeft - firstRight, 1);
        }

        [AvaloniaFact]
        public void Edit_TheTogglesAndTheName_ChangeTheItem()
        {
            var screen = PanelInspectorScreen.Show(windows);
            screen.Select(screen.LayerNode);
            var layer = (Layer)screen.LayerNode.Item!;

            var visible = layer.PrefabService.Visibility.Value;
            screen.VisibilityToggle!.IsChecked = !visible;
            Assert.Equal(!visible, layer.PrefabService.Visibility.Value);

            screen.MaskToggle!.IsChecked = true;
            Assert.True(layer.Mask.IsMask.Value);

            screen.NameEditor.Text = "Renamed";
            Assert.Equal("Renamed", layer.PrefabService.Name.Value);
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
            Assert.True(screen.MaskToggle == null || !screen.MaskToggle.IsEffectivelyVisible);

            screen.Select(screen.Group<EntitiesGroup>());
            Assert.False(screen.VisibilityToggle!.IsEffectivelyVisible);
            Assert.False(screen.NameEditor.IsEffectivelyVisible);
            Assert.Equal("Entities", screen.Title.Text);
        }
    }
}
