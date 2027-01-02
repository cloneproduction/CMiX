// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Specialized;
using System.ComponentModel;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Prefabs.Visibility;
using CMiX.Core.Texturing;
using CMiX.Foundation;
using CMiX.Foundation.BaseControls;

namespace CMiX.Core.Rendering.RenderSteps;

// Raises Changed when a value or a list that the render list reads changes.
public class RenderStepWatcher
{
    private readonly CollectionTracker<IControl> tracker;

    public RenderStepWatcher(Project project, ControlRepository repository, VisibilityProcessor visibility)
    {
        tracker = new CollectionTracker<IControl>(repository.Controls, Listen, StopListening, RaiseChanged);
        tracker.Start();
        visibility.Changed += RaiseChanged;
        repository.ListsChanged += RaiseChanged;
        project.PreviewItem.PropertyChanged += OnValueChanged;
    }

    // One change of the project can raise it more than one time.
    internal event Action Changed;

    private void Listen(IControl control)
    {
        if (control is IComposable composable)
            composable.SelectedOutput.PropertyChanged += OnValueChanged;

        foreach (var list in ListsReadOf(control))
        {
            list.ManagerData.Items.CollectionChanged += OnListChanged;
            list.Hidden.PropertyChanged += OnValueChanged;
        }
    }

    private void StopListening(IControl control)
    {
        if (control is IComposable composable)
            composable.SelectedOutput.PropertyChanged -= OnValueChanged;

        foreach (var list in ListsReadOf(control))
        {
            list.ManagerData.Items.CollectionChanged -= OnListChanged;
            list.Hidden.PropertyChanged -= OnValueChanged;
        }
    }

    // The lists of a control that the render list reads: a stack, the entities of a scene, and what an entity wears.
    private static IEnumerable<PrefabManager> ListsReadOf(IControl control)
    {
        if (control is IStack stack)
            yield return stack.Stack;

        if (control is Layer scene)
            yield return scene.ModelEntityManager;

        if (control is ITexturable texturable)
            yield return texturable.Texture.DiffuseTexture.TextureManager;
    }

    private void OnListChanged(object sender, NotifyCollectionChangedEventArgs e) => RaiseChanged();

    private void OnValueChanged(object sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(GenericValue<int>.Value))
            RaiseChanged();
    }

    private void RaiseChanged() => Changed?.Invoke();
}
