// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using CMiX.Core.Entities;
using CMiX.Core.Factories;
using CMiX.Core.Texturing;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation;
using CMiX.Core.Prefabs.Managers;
using CMiX.Studio.Avalonia.Shell.Networking;
using CMiX.Studio.Avalonia.Shell.Windows;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Entities;
using CMiX.Studio.Avalonia.Views.Shell.Areas;
using CMiX.Studio.Avalonia.Views.Shell.Networking;
using CMiX.UI.Panels;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Entity = CMiX.Core.Entities.Entity;
using FullscreenQuad = CMiX.Core.Entities.FullscreenQuad;
using CheckerBoard = CMiX.Core.Texturing.Sources.CheckerBoard;

namespace CMiX.Studio.Avalonia.Tests;

// The gaps that the eye sees in every view, with every section open: 4 between two rows, 8 around a group, 2 between two sections.
public class GapRuleTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    // The gaps that are not a mistake, each with its reason.
    private static readonly Dictionary<string, string> Allowed = new()
    {
        ["PanelSync: \"Lag\", then \"Statistics\": 62 + 2"] = "The table of the peers keeps its height while no peer is there.",
        ["PanelSyncManagement: \"Lag\", then \"Statistics\": 62 + 2"] = "The same table.",
        ["SettingsSyncConnection: TextBox, then Button: 48"] = "The place of the error text, so the buttons do not move when it appears.",
        ["PanelEntity: ContentIconLead, then \"Displacement\": 18"] = "The open Filter ends at the end of the open Geometry FX. Each has its padding, and no edge shows between them."
    };

    private static readonly List<Type> ItemTypes = typeof(ControlFactory).Assembly.GetTypes()
        .Where(type => type is { IsClass: true, IsAbstract: false, ContainsGenericParameters: false } && typeof(IControl).IsAssignableFrom(type))
        .ToList();

    private static readonly List<Type> Views = typeof(ViewsAssemblyMarker).Assembly.GetTypes()
        .Where(type => type is { IsAbstract: false, IsPublic: true, ContainsGenericParameters: false } && typeof(ContentControl).IsAssignableFrom(type))
        .Where(type => !typeof(Window).IsAssignableFrom(type) && type.GetConstructor(Type.EmptyTypes) is not null)
        .ToList();

    private static Type? ItemTypeOf(Type view) =>
        ItemTypes.FirstOrDefault(item => view.Name == item.Name || view.Name == "Panel" + item.Name);

    // The mistakes with the sections as they start, and with every section open.
    private List<string> MistakesIn(Control view, object? item)
    {
        if (item is not null)
            view.DataContext = item;
        var body = new PanelSectionBody { StartsSurface = true, Padding = (Thickness)Application.Current!.FindResource("PaddingSection")!, Content = view };
        var behind = new Border { Background = (IBrush)Application.Current!.FindResource("SurfacePanelBrush")!, Child = body };
        var window = windows.Add(new Window { Content = behind, Width = 440, Height = 6000 });
        window.Show();
        TestServiceProviderFactory.Pump();
        var closed = DrawnGaps.MistakesIn(window);
        DrawnGaps.OpenEverySection(window);
        var open = DrawnGaps.MistakesIn(window);
        TestWindows.Close(window);
        return closed.Union(open).Select(mistake => $"{view.GetType().Name}: {mistake}").ToList();
    }

    private static Control Create(Type view) => (Control)Activator.CreateInstance(view)!;

    private IEnumerable<string> MistakesInTheViewsOfItems(IServiceProvider provider)
    {
        var factory = provider.GetRequiredService<ControlFactory>();
        return Views.Where(view => ItemTypeOf(view) is not null && view != typeof(CMiX.Studio.Avalonia.Views.Texture))
            .SelectMany(view => MistakesIn(Create(view), factory.Create(ItemTypeOf(view)!)));
    }

    // The panels of the shell, the settings and the parts.
    private IEnumerable<string> MistakesInTheOtherViews(IServiceProvider provider)
    {
        object? DataOf(Type view)
        {
            if (view.Namespace == typeof(PanelSync).Namespace)
                return provider.GetRequiredService<SyncSetup>();
            if (view == typeof(TabSettings))
                return provider.GetRequiredService<Main>();

            return null;
        }

        return Views.Where(view => ItemTypeOf(view) is null).SelectMany(view => MistakesIn(Create(view), DataOf(view)));
    }

    private static List<PrefabManager> TextureManagersOf(ITexturable entity)
    {
        var managers = new List<PrefabManager> { entity.Texture.DiffuseTexture.TextureManager, entity.Texture.MaskTexture.TextureManager };
        if (entity is Entity { Mesh: { } mesh })
            managers.AddRange([mesh.ExplodeTriangleTextureManager, mesh.DisplacementTextureManager]);
        return managers;
    }

    private IEnumerable<string> MistakesInAnEntityWithATextureInEachSlot(IServiceProvider provider, Type type, Control view)
    {
        var entity = provider.GetRequiredService<ControlFactory>().Create(type);
        foreach (var manager in TextureManagersOf((ITexturable)entity))
        {
            manager.AddItem(typeof(CheckerBoard));
            manager.SelectedItem = manager.ManagerData.Items[0];
        }
        return MistakesIn(view, entity);
    }

    [AvaloniaFact]
    public void Show_EveryView_HasTheGapsOfTheRule()
    {
        var provider = TestServiceProviderFactory.Create();
        var found = MistakesInTheViewsOfItems(provider)
            .Concat(MistakesInTheOtherViews(provider))
            .Concat(MistakesInAnEntityWithATextureInEachSlot(provider, typeof(Entity), new PanelEntity()))
            .Concat(MistakesInAnEntityWithATextureInEachSlot(provider, typeof(FullscreenQuad), new CMiX.Studio.Avalonia.Views.FullscreenQuad()))
            .ToList();
        var mistakes = found.Except(Allowed.Keys).ToList();
        var gone = Allowed.Keys.Except(found).ToList();

        Assert.True(mistakes.Count == 0, "These gaps are not 4 between two rows, 8 around a group or 2 between two sections. Use StackPanelSections:"
            + Environment.NewLine + string.Join(Environment.NewLine, mistakes));
        Assert.True(gone.Count == 0, "These entries of Allowed are gone. Remove them:" + Environment.NewLine + string.Join(Environment.NewLine, gone));
    }
}
