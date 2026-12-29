// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;
using CMiX.Core.Entities;
using CMiX.Core.Texturing.Filters;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Text;
using CMiX.UI.Search;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// Measures the font list of a text in the inspector: a click opens it, then each letter of a search. The list holds the fonts of this
// computer, and their number is in the name of the measure. The list does not depend on the size of the project.
// The measured part holds the input, the entries and their layout, and no drawing of a frame.
public class FontListMeasureTests
{
    private const int WarmUpTurns = 3;

    [MeasureFact]
    public Task OpenAndSearch_InTheFontList_WritesTheTimes() => UiThread.Run(() =>
    {
        BuiltViews.AssertNone();
        RunOn(MeasuredProject.Small, measures =>
        {
            foreach (var action in measures.OpenANewListAndSearch("the first time in the process"))
                action.RunWithNoWarmUp(1);
            ActionMeasure.WarmUp(measures.All(), WarmUpTurns);
        });
        RunOn(MeasuredProject.Large, measures => ActionMeasure.RunInTurn(measures.All()));
    });

    private static void RunOn(MeasuredProject project, Action<Measures> run)
    {
        using var screen = MeasuredScreen.Show(project);
        run(new Measures(screen));
    }

    private sealed class Measures
    {
        private const string SearchWord = "ari";

        private readonly MeasuredScreen screen;
        private readonly MeasuredInspector inspector;
        private readonly IControl filter;
        private readonly TextEntity text;

        public Measures(MeasuredScreen screen)
        {
            this.screen = screen;
            inspector = new MeasuredInspector(screen);
            var layer = MeasuredScreen.LayersOf(screen.Compositions[0])[0];
            filter = layer.TextureModifierManager.ManagerData.Items.OfType<Blur>().Single();
            text = (TextEntity)MeasuredKinds.Add(layer.ModelEntityManager, typeof(TextEntity));
            text.SettingsIsExpanded = true;
        }

        private ComboBox List => inspector.PartOf<ComboBoxFontFamily>(text).GetVisualDescendants().OfType<ComboBox>().Single();

        // One turn: a new view, its first open, the three letters and an open again.
        public IReadOnlyList<ActionMeasure> All() =>
        [
            .. OpenANewListAndSearch("the first time for a shown text"),
            Open("after the first time", CloseTheList),
        ];

        // The inspector makes a new view for a text that it shows after a filter.
        public IReadOnlyList<ActionMeasure> OpenANewListAndSearch(string time) =>
        [
            Open(time, () =>
            {
                CloseTheShownList();
                inspector.Show(filter);
                inspector.Show(text);
            }),
            .. Enumerable.Range(1, SearchWord.Length).Select(count => TypeLetter(count, time)),
        ];

        private ActionMeasure Open(string time, Action prepare) => Measure($"Open the font list, {time}",
            () =>
            {
                prepare();
                inspector.AimAt(List);
                Assert.False(List.IsDropDownOpen);
            },
            inspector.Click,
            () => AssertShowsTheFontsWith(string.Empty));

        private ActionMeasure TypeLetter(int count, string time) => Measure($"Type letter {count} in the font list, {time}",
            inspector.Settle,
            () =>
            {
                screen.Input.Type(SearchWord[count - 1].ToString());
                TestServiceProviderFactory.Pump();
            },
            () => AssertShowsTheFontsWith(SearchWord[..count]));

        private ActionMeasure Measure(string name, Action prepare, Action act, Action check) => new()
        {
            Project = screen.Project.Name,
            Name = $"{name}, {FontFamilies.SortedByName.Length} fonts",
            Prepare = _ => prepare(),
            Act = _ => act(),
            Check = _ => check(),
        };

        private static TextBoxSearch SearchFieldOf(ComboBox list) =>
            list.GetVisualDescendants().OfType<Popup>().Single().Child!.GetVisualDescendants().OfType<TextBoxSearch>().Single();

        private void CloseTheShownList()
        {
            if (ReferenceEquals(inspector.Editor.Content, text))
                CloseTheList();
        }

        private void CloseTheList()
        {
            List.IsDropDownOpen = false;
            TestServiceProviderFactory.Pump();
        }

        private void AssertShowsTheFontsWith(string word)
        {
            // One search of the list for all the fonts, because the inspector has many controls.
            var list = List;
            Assert.True(list.IsDropDownOpen);
            Assert.Equal(word, SearchFieldOf(list).Text);
            var expected = FontFamilies.SortedByName.Where(font => font.Name.Contains(word, StringComparison.OrdinalIgnoreCase)).ToList();
            Assert.NotEmpty(expected);
            Assert.Equal(expected, FontFamilies.SortedByName.Where((_, index) => MeasuredInspector.IsShown(list.ContainerFromIndex(index)!)));
        }
    }
}
