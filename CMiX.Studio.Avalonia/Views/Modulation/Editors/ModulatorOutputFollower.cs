// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modulators;
using CMiX.Studio.Avalonia.Views.Shell.Windows;

namespace CMiX.Studio.Avalonia.Views.Modulation;

// While the value of the DataContext has a modulator and the control is in the window, gives the control the value that
// the engine plays, once per frame. Null means the stored value. The events of the control keep the follower alive.
public sealed class ModulatorOutputFollower<T> where T : struct
{
    private readonly Control control;
    private readonly Action<T?> show;

    private ModulatableValue<T>? followed;
    private ModulatorOutputReader? outputs;
    private TopLevel? top;
    private int loop;

    public ModulatorOutputFollower(Control control, Action<T?> show)
    {
        this.control = control;
        this.show = show;
        control.AttachedToVisualTree += OnAttachedToVisualTree;
        control.DetachedFromVisualTree += OnDetachedFromVisualTree;
        control.DataContextChanged += OnDataContextChanged;
    }

    private void OnAttachedToVisualTree(object? sender, VisualTreeAttachmentEventArgs e) => Follow();

    private void OnDetachedFromVisualTree(object? sender, VisualTreeAttachmentEventArgs e) => Unfollow();

    private void OnDataContextChanged(object? sender, EventArgs e) => Follow();

    // Leaves the earlier value. Follows the value of the DataContext when the control is in a window with a context.
    private void Follow()
    {
        Unfollow();
        if (control.DataContext is not ModulatableValue<T> value)
            return;

        outputs = WindowContext.Of(control)?.ModulatorOutputs;
        if (outputs is null)
            return;

        top = TopLevel.GetTopLevel(control);
        followed = value;
        followed.PropertyChanged += OnFollowedPropertyChanged;
        RestartLoop();
    }

    private void Unfollow()
    {
        EndLoop();
        if (followed is not null)
            followed.PropertyChanged -= OnFollowedPropertyChanged;
        followed = null;
        outputs = null;
        top = null;
    }

    private void OnFollowedPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ModulatableValue<T>.IsModulated))
            RestartLoop();
    }

    // A value with no modulator asks for no frame.
    private void RestartLoop()
    {
        EndLoop();
        if (followed is { IsModulated: true })
            RequestFrame(loop);
    }

    // A frame of an older loop does nothing and asks for no next frame.
    private void EndLoop()
    {
        loop++;
        show(null);
    }

    private void RequestFrame(int current) => top?.RequestAnimationFrame(_ => OnFrame(current));

    private void OnFrame(int current)
    {
        if (current != loop)
            return;

        show(PlayedValue());
        RequestFrame(current);
    }

    // The value of the engine for the modulator and the output of this moment. Null when no fresh value came.
    private T? PlayedValue()
    {
        if (followed?.ModulatorID is not { } modulatorID)
            return null;

        return outputs?.ValueOf<T>(modulatorID, followed.BoundOutputName);
    }
}
