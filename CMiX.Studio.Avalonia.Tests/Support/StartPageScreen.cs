// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Persistence;
using CMiX.Studio.Avalonia.Shell.Projects;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Views.Shell.Projects;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Support;

// The start page in a window, with the real model. The files of X: are gone. Each other file is there, with the same picture.
internal sealed class StartPageScreen : IDisposable
{
    private readonly TestWindows windows = new();
    private readonly TempFolder temp = TempFolder.Create("startpagescreen");

    public StartPageScreen(byte[]? picture, params string[] paths) : this(picture, "", _ => [], paths) { }

    public StartPageScreen(byte[]? picture, string folder, Func<string, IReadOnlyList<FoundProject>> readFolder, params string[] paths)
    {
        var json = JsonSerializer.Serialize(new { RecentProjects = paths.Select(path => new { Path = path }), ProjectsFolder = folder });
        var settingsPath = temp.File(StartPageSettings.FileName, json);
        Provider = TestServiceProviderFactory.Create(services =>
        {
            services.AddSingleton(_ => new SettingsFile<StartPageSettings>(settingsPath));
            services.AddSingleton(new ProjectCardReader(path => path.StartsWith('X') ? null : new ProjectCardFile(SavedAt, picture)));
            services.AddSingleton(graph => new ProjectsFolder(graph.GetRequiredService<StartPageState>(), readFolder));
        });
        Provider.GetRequiredService<StartPageState>().Load();
        Page = Provider.GetRequiredService<StartPage>();
        View = new PanelStartPage { DataContext = Page };
        Window = windows.Add(new Window { Content = View, Width = 1000, Height = 800 });
    }

    public static DateTime SavedAt { get; } = new(2020, 12, 28, 14, 20, 0);

    public IServiceProvider Provider { get; }
    public StartPage Page { get; }
    public PanelStartPage View { get; }
    public Window Window { get; }

    public ProjectFile ProjectFile => Provider.GetRequiredService<ProjectFile>();
    public List<CardProject> Cards => View.GetVisualDescendants().OfType<CardProject>().ToList();

    // Ends when each file was read.
    public async Task ShowAsync()
    {
        Page.Open();
        Window.Show();
        await UntilAsync(() => Page.Projects.Cards.All(card => card.IsMissing || card.SavedAt is not null));
    }

    public async Task UntilAsync(Func<bool> isTrue)
    {
        for (var i = 0; i < 1000 && !isTrue(); i++)
            await Task.Delay(10);
        Assert.True(isTrue());
        Window.Settle();
    }

    public T Part<T>(string name) where T : Control => PartIn<T>(View, name);

    public static T PartIn<T>(Control parent, string name) where T : Control =>
        parent.GetVisualDescendants().OfType<T>().Single(control => control.Name == name);

    public Rect BoxOf(Control control) => new Rect(control.Bounds.Size).TransformToAABB(control.TransformToVisual(Window)!.Value);

    public static byte[] Png(IBrush brush)
    {
        using var bitmap = new RenderTargetBitmap(new PixelSize(960, 540));
        using (var context = bitmap.CreateDrawingContext())
            context.FillRectangle(brush, new Rect(0, 0, 960, 540));
        using var stream = new MemoryStream();
        bitmap.Save(stream);
        return stream.ToArray();
    }

    public void Dispose()
    {
        windows.Dispose();
        temp.Dispose();
    }
}
