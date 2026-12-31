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

// While the value has a modulator and the control is in the window, the field shows the number that the engine plays.
public partial class DragValueModulatable : UserControlLimitedModulatable
{
    private ModulatableValue<float>? followed;
    private ModulatorOutputReader? outputs;
    private TopLevel? top;
    private int loop;

    public DragValueModulatable()
    {
        InitializeComponent();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Follow();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        Unfollow();
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        Follow();
    }

    // Leaves the earlier value. Follows the value of the DataContext when the control is in a window with a context.
    private void Follow()
    {
        Unfollow();
        if (DataContext is not ModulatableValue<float> value)
            return;

        outputs = WindowContext.Of(this)?.ModulatorOutputs;
        if (outputs is null)
            return;

        top = TopLevel.GetTopLevel(this);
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
        if (e.PropertyName == nameof(ModulatableValue<float>.IsModulated))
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
        dragValue.ShownValue = null;
    }

    private void RequestFrame(int current) => top?.RequestAnimationFrame(_ => OnFrame(current));

    private void OnFrame(int current)
    {
        if (current != loop)
            return;

        dragValue.ShownValue = PlayedNumber();
        RequestFrame(current);
    }

    // The number of the engine for the modulator and the output of this moment. Null when no fresh number came.
    private float? PlayedNumber()
    {
        if (followed?.ModulatorID is not { } modulatorID)
            return null;

        return outputs?.ValueOf<float>(modulatorID, followed.BoundOutputName);
    }
}
