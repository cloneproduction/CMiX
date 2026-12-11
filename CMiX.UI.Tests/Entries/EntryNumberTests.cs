// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.ObjectModel;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Entries;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Entries
{
    // EntryNumber.Track gives each container of a list its place in the list, from 1.
    public class EntryNumberTests
    {
        private static ListBox Show(ObservableCollection<string> items)
        {
            var list = new ListBox { ItemsSource = items };
            EntryNumber.SetTrack(list, true);
            TestWindow.Show(list);
            return list;
        }

        private static int[] Numbers(ListBox list) =>
            list.GetVisualDescendants().OfType<ListBoxItem>().OrderBy(list.IndexFromContainer).Select(EntryNumber.GetValue).ToArray();

        private static string[] Texts(ListBox list) =>
            list.GetVisualDescendants().OfType<ListBoxItem>().OrderBy(list.IndexFromContainer).Select(item => (string)item.DataContext!).ToArray();

        [AvaloniaFact]
        public void Track_Set_NumbersTheContainersFromOne()
        {
            var list = Show(new ObservableCollection<string> { "A", "B", "C" });

            Assert.Equal(new[] { 1, 2, 3 }, Numbers(list));
        }

        [AvaloniaFact]
        public void Track_AnItemRemoved_RenumbersTheOthers()
        {
            var source = new ObservableCollection<string> { "A", "B", "C" };
            var list = Show(source);

            source.RemoveAt(0);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(new[] { 1, 2 }, Numbers(list));
        }

        [AvaloniaFact]
        public void Track_AnItemMoved_FollowsTheMove()
        {
            var source = new ObservableCollection<string> { "A", "B", "C" };
            var list = Show(source);

            source.Move(0, 2);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(new[] { "B", "C", "A" }, Texts(list));
            Assert.Equal(new[] { 1, 2, 3 }, Numbers(list));
        }
    }
}
