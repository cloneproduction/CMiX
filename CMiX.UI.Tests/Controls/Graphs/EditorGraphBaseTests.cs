// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using CMiX.UI.Controls.ColorRamp;
using CMiX.UI.Controls.Curves;
using CMiX.UI.Controls.Steps;
using CMiX.UI.Tests.Support;
using CMiX.UI.Values;
using Xunit;

namespace CMiX.UI.Tests.Controls.Graphs;

// The watch of the three graph editors: it follows the data of the editor, and it stops when the editor leaves the visual tree.
public class EditorGraphBaseTests
{
    private const string Curve = "Curve";
    private const string Ramp = "Ramp";
    private const string Steps = "Steps";

    // An editor that counts the calls of OnDataChanged.
    private interface IProbe
    {
        int Calls { get; }

        IEditorData Current { get; }

        // Gives the editor a new data object.
        IEditorData Replace();

        void Change(IEditorData data);
    }

    private sealed class CurveProbe : EditorCurve, IProbe
    {
        public int Calls { get; private set; }

        public IEditorData Current => Curve!;

        public IEditorData Replace()
        {
            Curve = CurveEdit.Identity();
            return Curve;
        }

        public void Change(IEditorData data) => ((CurveEdit)data).Add(0.5f, 0.25f);

        protected override void OnDataChanged()
        {
            Calls++;
            base.OnDataChanged();
        }
    }

    private sealed class RampProbe : EditorRamp, IProbe
    {
        public int Calls { get; private set; }

        public IEditorData Current => Ramp!;

        public IEditorData Replace()
        {
            Ramp = RampEdit.Default();
            return Ramp;
        }

        public void Change(IEditorData data) => ((RampEdit)data).AddBetween();

        protected override void OnDataChanged()
        {
            Calls++;
            base.OnDataChanged();
        }
    }

    private sealed class StepsProbe : EditorSteps, IProbe
    {
        public int Calls { get; private set; }

        public IEditorData Current => Steps!;

        public IEditorData Replace()
        {
            Steps = new StepsEdit();
            return Steps;
        }

        public void Change(IEditorData data)
        {
            var steps = (StepsEdit)data;
            if (steps.Values[0] < 0.5f)
                steps.SetValue(0, 1f);
            else
                steps.SetValue(0, 0f);
        }

        protected override void OnDataChanged()
        {
            Calls++;
            base.OnDataChanged();
        }
    }

    private static Control Make(string editor)
    {
        if (editor == Curve)
            return new CurveProbe();
        if (editor == Ramp)
            return new RampProbe();
        if (editor == Steps)
            return new StepsProbe();
        throw new ArgumentOutOfRangeException(nameof(editor));
    }

    private static StackPanel Show(Control editor)
    {
        var panel = new StackPanel();
        panel.Children.Add(editor);
        TestWindow.Show(panel);
        return panel;
    }

    [AvaloniaTheory]
    [InlineData(Curve)]
    [InlineData(Ramp)]
    [InlineData(Steps)]
    public void WatchData_ANewDataObject_FollowsOnlyTheNewData(string editor)
    {
        var control = Make(editor);
        var probe = (IProbe)control;
        Show(control);
        var old = probe.Current;
        var replaced = probe.Replace();
        var before = probe.Calls;

        probe.Change(old);
        var afterOld = probe.Calls;
        probe.Change(replaced);

        Assert.NotSame(old, replaced);
        Assert.Equal(before, afterOld);
        Assert.Equal(before + 1, probe.Calls);
    }

    [AvaloniaTheory]
    [InlineData(Curve)]
    [InlineData(Ramp)]
    [InlineData(Steps)]
    public void OnDetachedFromVisualTree_AChangeOfTheData_DoesNotCallTheEditor(string editor)
    {
        var control = Make(editor);
        var probe = (IProbe)control;
        var panel = Show(control);
        panel.Children.Remove(control);
        Dispatcher.UIThread.RunJobs();
        var before = probe.Calls;

        probe.Change(probe.Current);

        Assert.Equal(before, probe.Calls);
    }

    [AvaloniaTheory]
    [InlineData(Curve)]
    [InlineData(Ramp)]
    [InlineData(Steps)]
    public void OnAttachedToVisualTree_AChangeOfTheData_CallsTheEditorOnce(string editor)
    {
        var control = Make(editor);
        var probe = (IProbe)control;
        Show(control);
        var before = probe.Calls;

        probe.Change(probe.Current);

        Assert.Equal(before + 1, probe.Calls);
    }
}
