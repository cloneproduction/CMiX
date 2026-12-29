// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Logging;
using CMiX.Core.Compositing;
using CMiX.Core.Rendering.Cameras;
using CMiX.Core.Texturing.Filters;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// Measures each view of the inspector in the medium project: the first show in the process, the later shows, and the parts that appear by situation.
// A show is a middle click on the entry of the tree, until the layout is done, with no drawing of a frame.
// Run each fact alone, with a filter on its name: the first show of a view is slow only one time in a process.
public class InspectorViewMeasureTests
{
    private const int LaterShows = 5;
    private const int FirstTimesInAView = 5;
    private const int LaterTimesInAView = 7;

    [MeasureFact]
    public Task Click_EachKindFirstInOrder_WritesTheTimes() => UiThread.Run(() => MeasureFirstShows("in order", kinds => kinds));

    // The kind that comes first pays for the code and the styles that all the kinds share. The other order shows which part is its own.
    [MeasureFact]
    public Task Click_EachKindFirstInReverse_WritesTheTimes() => UiThread.Run(() => MeasureFirstShows("in reverse order", kinds => kinds.Reverse()));

    // Two facts, so each one ends in about one minute.
    [MeasureFact]
    public Task Click_EachFilterAgain_WritesTheTimes() => UiThread.Run(() => MeasureLaterShows(kind => kind.Item is ITextureFilter && kind.Modulator is null));

    [MeasureFact]
    public Task Click_EachOtherKindAgain_WritesTheTimes() => UiThread.Run(() => MeasureLaterShows(kind => kind.Item is not ITextureFilter || kind.Modulator is not null));

    private static void MeasureLaterShows(Func<MeasuredKind, bool> isMeasured)
    {
        using var screen = MeasuredScreen.Show(MeasuredProject.Medium);
        var kinds = MeasuredKinds.AddTo(screen.Compositions[0]).Where(isMeasured).ToList();
        var shows = new Shows(screen, kinds);

        // This pass is the warm up. It counts the views and finds the errors, so the measured shows do neither.
        var errors = ErrorsOf(place =>
        {
            foreach (var kind in kinds)
            {
                place(kind.Name);
                shows.Run(kind);
                WriteSize(kind, shows.Inspector);
            }
        });

        foreach (var kind in kinds)
            shows.Click(kind, $"Show {kind.Name}, after {shows.ItemBefore(kind).GetType().Name}").RunWithNoWarmUp(LaterShows);
        WriteErrors("Shows of the kinds", errors);
    }

    [MeasureFact]
    public Task Use_ThePartsThatAppear_WritesTheTimes() => UiThread.Run(() =>
    {
        BuiltViews.AssertNone();
        using var screen = MeasuredScreen.Show(MeasuredProject.Medium);
        var inspector = new MeasuredInspector(screen);
        var situations = new MeasuredSituations(screen, inspector).All();
        screen.OpenEveryEntry();

        foreach (var situation in situations)
        {
            MeasureInANewView(situation, "first in the process").RunWithNoWarmUp(1);
            MeasureInANewView(situation, "first in a new view").RunWithNoWarmUp(FirstTimesInAView);
            MeasureInTheSameView(situation).RunWithNoWarmUp(LaterTimesInAView);
        }
        WriteErrors("Situations", ErrorsOf(place =>
        {
            foreach (var situation in situations)
            {
                place(situation.Name);
                PrepareInANewView(situation);
                situation.Act();
            }
        }));

        ActionMeasure MeasureInANewView(MeasuredSituation situation, string time) => Measure(situation, time, () => PrepareInANewView(situation));

        ActionMeasure MeasureInTheSameView(MeasuredSituation situation) => Measure(situation, "again in the same view", () =>
        {
            inspector.ChangeAtOnce(situation.TakeBack);
            Ready(situation);
        });

        void PrepareInANewView(MeasuredSituation situation)
        {
            inspector.ChangeAtOnce(situation.TakeBack);
            inspector.Show(NeutralItemFor(screen, situation.Item));
            inspector.Show(situation.Item);
            Ready(situation);
        }

        void Ready(MeasuredSituation situation)
        {
            screen.UndoManager.Clear();
            inspector.Settle();
            Assert.False(situation.Shows(), $"{situation.Name}: the part shows before the action.");
            situation.Aim();
        }
    });

    private static ActionMeasure Measure(MeasuredSituation situation, string time, Action prepare) => new()
    {
        Project = MeasuredProject.Medium.Name,
        Name = $"{situation.Name}, {time}",
        Prepare = _ => prepare(),
        Act = _ => situation.Act(),
        Check = _ => Assert.True(situation.Shows(), $"{situation.Name}: the part does not show after the action."),
    };

    // The item that shows between two items: a camera, or a light before a camera. It is of another kind, so the next item gets a new view.
    private static IControl NeutralItemFor(MeasuredScreen screen, IControl item)
    {
        var layer = screen.Compositions[0].LayerManager.ManagerData.Items.OfType<Layer>().First();
        if (item is Camera)
            return layer.LightManager.ManagerData.Items[0];
        return layer.CameraManager.ManagerData.Items[0];
    }

    // The camera is the item between two kinds, so its first show comes second in both orders.
    private static void MeasureFirstShows(string order, Func<IEnumerable<MeasuredKind>, IEnumerable<MeasuredKind>> sort)
    {
        BuiltViews.AssertNone();
        using var screen = MeasuredScreen.Show(MeasuredProject.Medium);
        var kinds = MeasuredKinds.AddTo(screen.Compositions[0]);
        var shows = new Shows(screen, kinds);
        var camera = kinds.Single(kind => kind.Item is Camera);
        var others = sort(kinds.Where(kind => kind != camera)).ToList();
        BuiltViews.AssertNone();
        Assert.Equal(0, screen.Inspector.EditorViewsBuilt);

        shows.ClickWithNoItemBefore(others[0], $"Show {others[0].Name}, first {order}, the first click after the window shows").RunWithNoWarmUp(1);
        shows.ClickAfter(others[0].Item, camera, $"Show {camera.Name}, first {order}, place 2").RunWithNoWarmUp(1);
        for (var i = 1; i < others.Count; i++)
            shows.ClickAfter(camera.Item, others[i], $"Show {others[i].Name}, first {order}, place {i + 2}").RunWithNoWarmUp(1);
        BuiltViews.AssertSome();
    }

    // Runs the pass and gives the exceptions and the binding errors that came, each one once.
    private static string ErrorsOf(Action<Action<string>> pass)
    {
        using var errors = new MeasuredErrors();
        var before = Logger.Sink;
        var sink = new RecordingLogSink(null);
        Logger.Sink = sink;
        try
        {
            pass(next =>
            {
                KeepBindingErrors();
                errors.Place = next;
            });
            KeepBindingErrors();
        }
        finally
        {
            Logger.Sink = before;
        }
        return errors.Report;

        void KeepBindingErrors()
        {
            foreach (var entry in sink.Entries.Where(entry => entry.Area == LogArea.Binding && entry.Level >= LogEventLevel.Warning))
                errors.Add($"Binding: {entry.FlattenedText}");
            sink.Entries.Clear();
        }
    }

    private static string FileOf(string kind) => new ActionMeasure { Project = string.Empty, Name = string.Empty, Act = _ => { } }.ResultFile.Replace("measures-", kind + "-");

    private static void WriteErrors(string pass, string report)
    {
        if (report.Length > 0)
            File.AppendAllText(FileOf("inspector-errors"), $"{pass}{Environment.NewLine}{report}{Environment.NewLine}");
    }

    // The numbers explain the time of a show. They are the same in each run.
    private static void WriteSize(MeasuredKind kind, MeasuredInspector inspector)
    {
        var file = FileOf("inspector-sizes");
        if (!File.Exists(file))
            File.WriteAllText(file, "Kind\tViews\tVisuals" + Environment.NewLine);
        File.AppendAllText(file, $"{kind.Name}\t{inspector.ViewCount}\t{inspector.VisualCount}{Environment.NewLine}");
    }

    // The shows of the kinds in an open tree.
    private sealed class Shows
    {
        private readonly MeasuredScreen screen;

        public Shows(MeasuredScreen screen, IReadOnlyList<MeasuredKind> kinds)
        {
            this.screen = screen;
            Inspector = new MeasuredInspector(screen);
            Assert.NotEmpty(kinds);
            // The tree hides the modifiers until the user shows them.
            screen.View.ViewSettings!.ShowsModifiers = true;
            screen.OpenEveryEntry();
            TestServiceProviderFactory.Pump();
        }

        public MeasuredInspector Inspector { get; }

        public IControl ItemBefore(MeasuredKind kind) => NeutralItemFor(screen, kind.Item);

        public void Run(MeasuredKind kind)
        {
            var click = Click(kind, kind.Name);
            click.Prepare(0);
            click.Act(0);
            click.Check(0);
        }

        public ActionMeasure Click(MeasuredKind kind, string name) => ClickAfter(ItemBefore(kind), kind, name);

        public ActionMeasure ClickAfter(IControl before, MeasuredKind kind, string name) => Click(kind, name, () =>
        {
            if (!ReferenceEquals(before, Inspector.Editor.Content))
                Inspector.Show(before);
        });

        public ActionMeasure ClickWithNoItemBefore(MeasuredKind kind, string name) =>
            Click(kind, name, () => Assert.Null(Inspector.Editor.Content));

        // A new view is a part of each show, so the item before must be of another kind.
        private ActionMeasure Click(MeasuredKind kind, string name, Action showBefore)
        {
            var viewsBefore = 0;
            return new ActionMeasure
            {
                Project = screen.Project.Name,
                Name = name,
                Prepare = _ =>
                {
                    showBefore();
                    screen.UndoManager.Clear();
                    Inspector.AimAtEntry(kind.Item);
                    viewsBefore = screen.Inspector.EditorViewsBuilt;
                },
                Act = _ => Inspector.MiddleClick(),
                Check = _ =>
                {
                    Assert.Equal(viewsBefore + 1, screen.Inspector.EditorViewsBuilt);
                    Inspector.AssertShows(kind);
                },
            };
        }
    }
}
