// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Prefabs;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Compositing;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Prefabs;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Camera = CMiX.Core.Rendering.Cameras.Camera;
using Layer = CMiX.Core.Compositing.Layer;

namespace CMiX.Studio.Avalonia.Tests.Views.Prefabs
{
    public class EditorPrefabSlotTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private static Layer LayerWithACamera()
        {
            var layer = (Layer)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(Layer));
            layer.CameraManager.AddItem(typeof(Camera));
            return layer;
        }

        private void Show(Control view)
        {
            var window = windows.Add(new Window { Content = view, Width = 400, Height = 900 });
            window.Show();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
        }

        [AvaloniaFact]
        public void EditingPanel_ItemSelected_ShowsThePanelWithTheItem()
        {
            var layer = LayerWithACamera();
            var panel = new Border();
            var editor = new EditorPrefabSlot { DataContext = layer.CameraManager, ItemsSource = layer.CameraManager.ControlRepository.Cameras, EditingPanel = panel };
            Show(editor);

            var camera = layer.CameraManager.ManagerData.Items[0];
            layer.CameraManager.SelectedItem = camera;
            Dispatcher.UIThread.RunJobs();

            Assert.True(panel.IsEffectivelyVisible);
            Assert.Same(camera, panel.DataContext);
        }

        [AvaloniaFact]
        public void Layout_CameraTab_KeepsTheListMarginAndTheEditorPosition()
        {
            var layer = LayerWithACamera();
            layer.CameraManager.SelectedItem = layer.CameraManager.ManagerData.Items[0];
            var tab = new TabLayerCamera { DataContext = layer };
            Show(tab);

            var slot = tab.GetVisualDescendants().OfType<EditorPrefabSlot>().Single();
            var list = tab.GetVisualDescendants().OfType<ListPrefabSlot>().Single();
            var cameraEditor = tab.GetVisualDescendants().OfType<CMiX.Studio.Avalonia.Views.Camera>().Single();
            var margin = ((Border)list.GetVisualParent()!).Padding;
            var parts = (StackPanel)list.Content!;
            var listHeight = parts.Children.Sum(part => part.Margin.Top + part.Bounds.Height + part.Margin.Bottom) + parts.Spacing * (parts.Children.Count - 1);
            var editorTop = margin.Top + listHeight + margin.Bottom;

            Assert.Equal(new Thickness(8), margin);
            Assert.Equal(new Point(margin.Left, margin.Top), list.TranslatePoint(new Point(0, 0), tab));
            Assert.Equal(new Size(slot.Bounds.Width - margin.Left - margin.Right, listHeight), list.Bounds.Size);
            Assert.Equal(new Point(0, editorTop), cameraEditor.TranslatePoint(new Point(0, 0), tab));
            Assert.Equal(new Size(slot.Bounds.Width, slot.Bounds.Height - editorTop), cameraEditor.Bounds.Size);
        }
    }
}
