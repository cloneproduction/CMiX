// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Logging;
using Avalonia.VisualTree;
using CMiX.Core.Modulation;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Compositing;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.UI.Controls.Collection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests;

// The open card of every item type has no binding to a name that its item does not have.
// A null on the path of a binding is not a wrong name: a value with no modulator has no BoundModulator.
public class CardBindingWarningTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private const string WrongName = "Could not find a matching property accessor";

    // A known warning, held until the owner decides. Each entry is a part of the text of the warning.
    private static readonly string[] Held =
    [
        // The Filters toggle of a card asks every item for its filters. A filter and a modifier have none.
        "IsVisible TextureModifierManager.ManagerData.Items.Count",
    ];

    public static TheoryData<Type> Items() => new(CardItems.Types());

    private static void Open(object item)
    {
        if (item is TextureShaderBase filter)
            filter.IsExpanded = true;
        else if (item is Modifier modifier)
            modifier.IsExpanded = true;
    }

    [AvaloniaTheory]
    [MemberData(nameof(Items))]
    public void Show_TheOpenCardOfEveryItem_BindsNoWrongName(Type type)
    {
        PrefabManager list = null!;
        TreeFixtures.CreateScene([1], scene =>
        {
            list = CardItems.ListOf(scene, type);
            list.AddItem(type);
        });
        var item = list.ManagerData.Items[^1];
        Open(item);
        Control view = new ListCardModifier { DataContext = list, Caption = "Add" };
        if (CardItems.IsSource(type))
            view = new ListCardComposable { DataContext = list, ItemType = type };

        var originalSink = Logger.Sink;
        var sink = new RecordingLogSink(originalSink);
        Logger.Sink = sink;
        try
        {
            windows.Add(new Window { Content = new ScrollViewer { Content = view }, Width = 500, Height = 1000 }).Show();
            TestServiceProviderFactory.Pump();
        }
        finally
        {
            Logger.Sink = originalSink;
        }

        var card = view.GetVisualDescendants().OfType<Card>().Single(candidate => candidate.DataContext == item);
        Assert.True(card.IsExpanded);
        var warnings = sink.Entries
            .Where(entry => entry.Area == LogArea.Binding)
            .Select(entry => entry.FlattenedText)
            .Where(text => text.Contains(WrongName))
            .Where(text => !Held.Any(text.Contains))
            .Distinct()
            .ToList();
        Assert.True(warnings.Count == 0, string.Join(Environment.NewLine, warnings));
    }
}
