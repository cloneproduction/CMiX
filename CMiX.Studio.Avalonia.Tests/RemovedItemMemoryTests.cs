// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Runtime.CompilerServices;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using CMiX.Core.Compositing;
using CMiX.Core.Undo;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // A removed item must be garbage when the undo no longer holds it. Else a show day fills the memory.
    public class RemovedItemMemoryTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static List<WeakReference> AddAndRemoveAComposition(Main viewModel)
        {
            var compositions = viewModel.Project.CompositionManager;
            compositions.AddItem(typeof(Composition));
            var composition = (Composition)compositions.ManagerData.Items[^1];
            composition.LayerManager.AddItem(typeof(Layer));
            var layer = (Layer)composition.LayerManager.ManagerData.Items[^1];
            layer.ModelEntityManager.AddItem(typeof(Entity));
            var entity = layer.ModelEntityManager.ManagerData.Items[^1];
            TestServiceProviderFactory.ExpandAll(viewModel.ProjectTree);
            TestServiceProviderFactory.Pump();

            compositions.RemoveItem(composition);
            TestServiceProviderFactory.Pump();
            return new List<WeakReference> { new(composition), new(layer), new(entity) };
        }

        private static void Collect()
        {
            for (var i = 0; i < 4; i++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                // A frame makes the renderer forget the entries that left the window.
                AvaloniaHeadlessPlatform.ForceRenderTimerTick();
                TestServiceProviderFactory.Pump();
            }
            GC.Collect();
        }

        [AvaloniaFact]
        public void RemoveItem_OfACompositionThenClearUndo_LetsItLeaveTheMemory()
        {
            var (provider, window, viewModel) = TestServiceProviderFactory.ShowMainWindow();
            windows.Add(window);

            var removed = Enumerable.Range(0, 4).SelectMany(_ => AddAndRemoveAComposition(viewModel)).ToList();
            provider.GetRequiredService<UndoManager>().Clear();
            TestServiceProviderFactory.Pump();
            Collect();

            Assert.DoesNotContain(removed, item => item.IsAlive);
        }
    }
}
