// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.Utilities;
using CMiX.UI.Language;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Language;

// The tests run alone: an [AvaloniaFact] of another class gives the process an application while it runs.
[CollectionDefinition(nameof(UiTextTests), DisableParallelization = true)]
[Collection(nameof(UiTextTests))]
public class UiTextTests
{
    private static readonly TextTable Chinese = new(
    [
        KeyValuePair.Create("Add", "添加"),
        KeyValuePair.Create("Scale", "缩放"),
        KeyValuePair.Create("{0} of {1}", "{1} 中的 {0}"),
    ]);

    private static void WithTable(TextTable table, Action test)
    {
        UiText.SetTable(Application.Current!, table);
        try
        {
            test();
        }
        finally
        {
            UiText.SetTable(Application.Current!, TextTable.English);
        }
    }

    [Fact]
    public void Of_NoApplication_GivesEnglish()
    {
        Assert.Null(Application.Current);

        Assert.Equal("Scale X", UiText.Of("Scale X"));
        Assert.Equal("Add", UiText.Of("Command|Add"));
        Assert.Equal("", UiText.Of(null));
    }

    [AvaloniaFact]
    public void Of_NoTableSet_GivesEnglish()
    {
        Assert.Same(TextTable.English, UiText.GetTable(Application.Current!));
        Assert.Equal("Add", UiText.Of("Command|Add"));
    }

    [AvaloniaFact]
    public async Task Of_FromAnotherThread_GivesEnglish()
    {
        UiText.SetTable(Application.Current!, Chinese);
        try
        {
            Assert.Equal("添加", UiText.Of("Command|Add"));
            Assert.Equal("Add", await Task.Run(() => UiText.Of("Command|Add")));
            Assert.Equal("Add", await Task.Run(() => UiText.Of("Command|Add")));
            Assert.Equal("添加", UiText.Of("Command|Add"));
        }
        finally
        {
            UiText.SetTable(Application.Current!, TextTable.English);
        }
    }

    [AvaloniaFact]
    public void SetTable_TwoTimes_UsesTheLastTable()
    {
        var other = new TextTable([KeyValuePair.Create("Scale", "Skalierung")]);

        WithTable(Chinese, () => Assert.Equal("缩放 X", UiText.Of("Scale X")));
        WithTable(other, () => Assert.Equal("Skalierung X", UiText.Of("Scale X")));

        Assert.Equal("Scale X", UiText.Of("Scale X"));
    }

    [AvaloniaFact]
    public void Format_TwoValues_PutsThemInThePlacesOfTheLanguage()
    {
        Assert.Equal("2 of 5", UiText.Format("{0} of {1}", 2, 5));

        WithTable(Chinese, () => Assert.Equal("5 中的 2", UiText.Format("{0} of {1}", 2, 5)));
    }

    [AvaloniaFact]
    public void Format_Number_UsesTheCurrentCulture()
    {
        CultureScope.Run("fr-FR", () => Assert.Equal("0,5 of 5", UiText.Format("{0} of {1}", 0.5, 5)));
    }

    [AvaloniaFact]
    public void ToUpper_TheLanguageOfTheTable_GivesItsCapitals()
    {
        Assert.Equal("LIGHT", UiText.ToUpper("Light"));

        var turkish = new TextTable([]) { Culture = CultureInfo.GetCultureInfo("tr") };
        WithTable(turkish, () => Assert.Equal("IŞIK DEĞERİ", UiText.ToUpper("Işık değeri")));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void MakeTextsThatNobodyKeeps(int count)
    {
        for (var i = 0; i < count; i++)
            new TextBlock().Bind(TextBlock.TextProperty, UiText.Binding("Add"));
    }

    // The listeners that Avalonia holds for the application, alive or dead. Avalonia has no public count of them.
    private static int ListenersOfTheApplication()
    {
        const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;
        var weakEvent = typeof(WeakEvents).GetField(nameof(WeakEvents.AvaloniaPropertyChanged))!.GetValue(null)!;
        var subscriptions = weakEvent.GetType().GetField("_subscriptions", Hidden)!.GetValue(weakEvent)!;
        object?[] found = [Application.Current, null];
        if (!(bool)subscriptions.GetType().GetMethod("TryGetValue")!.Invoke(subscriptions, found)!)
            return 0;

        var list = found[1]!.GetType().GetField("_list", Hidden)!.GetValue(found[1])!;
        if (list.GetType().GetField("_dic", Hidden)!.GetValue(list) is IDictionary many)
            return many.Count;

        return (int)list.GetType().GetField("_arrCount", Hidden)!.GetValue(list)!;
    }

    [AvaloniaFact]
    public void Binding_ManyTextsThatAreGone_LeaveFewListenersOnTheApplication()
    {
        var most = 0;
        for (var round = 0; round < 10; round++)
        {
            MakeTextsThatNobodyKeeps(UiText.BindingsPerCount);
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            Dispatcher.UIThread.RunJobs();
            most = Math.Max(most, ListenersOfTheApplication());
        }

        Assert.InRange(most, 1, 3 * UiText.BindingsPerCount);
    }

    [AvaloniaFact]
    public void Binding_AfterManyOtherTexts_StillFollowsTheLanguage()
    {
        var kept = new TextBlock();
        kept.Bind(TextBlock.TextProperty, UiText.Binding("Add"));
        MakeTextsThatNobodyKeeps(2 * UiText.BindingsPerCount);
        GC.Collect();
        Dispatcher.UIThread.RunJobs();

        WithTable(Chinese, () => Assert.Equal("添加", kept.Text));
    }

    // In Chinese the order is the order of the pinyin: bo, mo, zao. The code points give another order.
    [AvaloniaFact]
    public void Order_TheLanguageOfTheTable_SortsFromAToZ()
    {
        Assert.Equal(["alpha", "Blur", "CRT"], new[] { "CRT", "Blur", "alpha" }.Order(UiText.Order()));

        var chinese = new TextTable([]) { Culture = CultureInfo.GetCultureInfo("zh-Hans") };
        WithTable(chinese, () => Assert.Equal(["波浪", "模糊", "噪点"], new[] { "噪点", "模糊", "波浪" }.Order(UiText.Order())));
    }
}
