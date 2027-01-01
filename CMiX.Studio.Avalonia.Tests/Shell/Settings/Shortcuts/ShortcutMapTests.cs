using System.IO;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using CMiX.Core.DependencyInjection;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Shell.DependencyInjection;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Controls.Curves;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Settings.Shortcuts;

// The shortcut map against files in a temp folder only. The file of the user is never touched.
public class ShortcutMapTests : IDisposable
{
    private readonly TempFolder temp = TempFolder.PathOnly("shortcuts");

    private string FilePath => temp.PathOf(ShortcutMap.FileName);

    public void Dispose() => temp.Dispose();

    private string CopyPath => FilePath + SettingsFile<ShortcutFile>.UnreadSuffix;

    private void WriteFile(string json) => temp.File(ShortcutMap.FileName, json);

    private KeyGesture? SavedGestureOf(string name)
    {
        var saved = new ShortcutMap(FilePath);
        saved.Load();
        return saved[name];
    }

    [Fact]
    public void Names_ByDefault_ListEveryNameWithAGesture()
    {
        var map = new ShortcutMap(FilePath);

        Assert.Equal(
            [ "Edit.Undo", "Edit.Redo", "Edit.RedoAlt", "File.New", "File.Open", "File.Save", "File.SaveAs",
                "Window.MaximizeArea", "Tree.Focus", "Tree.Inspect", "Tree.Menu", "Tree.Expand", "Tree.CollapseOthers", "Tree.ExpandBranch", "Tree.CloseLevel", "Tree.OpenLevel", "Tree.CollapseAll", "Tree.Search", "Tree.ClearSearch", "Tree.Open", "Tree.Reveal", "Tree.Hide", "Tree.ShowAll", "Tree.Grab", "Tree.Group",
                "List.Add", "List.Rename", "List.Remove", "List.Duplicate", "List.MoveUp", "List.MoveDown",
                "List.MoveToTop", "List.MoveToBottom", "List.RemoveEverywhere", "List.SavePreset",
                "Preview.Fit", "Preview.Fill", "Preview.ZoomIn", "Preview.ZoomOut", "Preview.Zoom100", "Preview.Zoom50", "Preview.Zoom25", "Preview.Zoom200", "Preview.Zoom400",
                "Preview.ShowPreview", "Preview.ShowOutput1", "Preview.ShowOutput2", "Preview.ShowOutput3", "Preview.ShowOutput4", "Preview.ShowOutput5", "Preview.ShowOutput6", "Preview.ShowOutput7", "Preview.ShowOutput8", "Preview.ShowOutput9", "Preview.OpenView", "Preview.ShowGuides",
                "Curve.Remove", "Curve.NudgeLeft", "Curve.NudgeRight", "Curve.NudgeUp", "Curve.NudgeDown", "Curve.Copy", "Curve.Paste",
                "Curve.GridFiner", "Curve.GridCoarser" ],
            map.Names);
        // These names have no default gesture.
        var noDefault = new[] { "Tree.Focus", "List.RemoveEverywhere", "List.SavePreset" };
        foreach (var name in map.Names.Where(name => !noDefault.Contains(name)))
            Assert.NotNull(map[name]);
        foreach (var name in noDefault)
            Assert.Null(map[name]);
        Assert.Equal(new KeyGesture(Key.Space, KeyModifiers.Control), map["Window.MaximizeArea"]);
        Assert.Equal(new KeyGesture(Key.G, KeyModifiers.Control), map["Tree.Group"]);

        Assert.Equal(new KeyGesture(Key.Z, KeyModifiers.Control | KeyModifiers.Shift), map["Edit.Redo"]);
        Assert.Equal(new KeyGesture(Key.Up, KeyModifiers.Alt), map["List.MoveUp"]);
        Assert.Equal(new KeyGesture(Key.A, KeyModifiers.Shift), map["List.Add"]);
        Assert.Equal(new KeyGesture(Key.N, KeyModifiers.Control), map["File.New"]);
        Assert.Equal(new KeyGesture(Key.O, KeyModifiers.Control), map["File.Open"]);
        Assert.Equal(new KeyGesture(Key.S, KeyModifiers.Control), map["File.Save"]);
        Assert.Equal(new KeyGesture(Key.S, KeyModifiers.Control | KeyModifiers.Shift), map["File.SaveAs"]);
        Assert.Equal(new KeyGesture(Key.W), map["Tree.Menu"]);
        Assert.Equal(new KeyGesture(Key.E), map["Tree.Expand"]);
        Assert.Equal(new KeyGesture(Key.E, KeyModifiers.Alt), map["Tree.CollapseOthers"]);
        Assert.Equal(new KeyGesture(Key.E, KeyModifiers.Shift), map["Tree.ExpandBranch"]);
        Assert.Equal(new KeyGesture(Key.Q), map["Tree.CloseLevel"]);
        Assert.Equal(new KeyGesture(Key.Q, KeyModifiers.Shift), map["Tree.OpenLevel"]);
        Assert.Equal(new KeyGesture(Key.E, KeyModifiers.Shift | KeyModifiers.Alt), map["Tree.CollapseAll"]);
        Assert.Equal(new KeyGesture(Key.F, KeyModifiers.Control), map["Tree.Search"]);
        Assert.Equal(new KeyGesture(Key.F, KeyModifiers.Alt), map["Tree.ClearSearch"]);
        Assert.Equal(new KeyGesture(Key.D, KeyModifiers.Shift), map["List.Duplicate"]);
        Assert.Equal(new KeyGesture(Key.H), map["Tree.Hide"]);
        Assert.Equal(new KeyGesture(Key.H, KeyModifiers.Alt), map["Tree.ShowAll"]);
    }

    [Fact]
    public void Conflicts_ByDefault_IsEmpty()
    {
        Assert.Empty(new ShortcutMap(FilePath).Conflicts);
    }

    [Fact]
    public void MoveToTopAndMoveToBottom_ByDefault_AreCtrlAltUpAndDownWithNoConflict()
    {
        var map = new ShortcutMap(FilePath);

        Assert.Equal(new KeyGesture(Key.Up, KeyModifiers.Control | KeyModifiers.Alt), map["List.MoveToTop"]);
        Assert.Equal(new KeyGesture(Key.Down, KeyModifiers.Control | KeyModifiers.Alt), map["List.MoveToBottom"]);
        foreach (var name in new[] { "List.MoveToTop", "List.MoveToBottom", "List.RemoveEverywhere", "List.SavePreset" })
            Assert.DoesNotContain(name, map.Conflicts);
    }

    [Fact]
    public void Curve_ByDefault_HasTheDefaultsOfTheCurveEditor()
    {
        var map = new ShortcutMap(FilePath);

        Assert.False(ShortcutMap.IsGlobalScope("Curve"));
        Assert.Equal(CurveGestureDefaults.All.Count, map.Names.Count(name => ShortcutMap.ScopeOf(name) == "Curve"));
        foreach (var entry in CurveGestureDefaults.All)
            Assert.Equal(entry.Gesture, map["Curve." + entry.Name]);
    }

    // The Curve keys work only in the curve editor, so Delete of List.Remove is no conflict.
    [Fact]
    public void Conflicts_ACurveNameAndAListName_MayShareAGesture()
    {
        Assert.False(ShortcutMap.CanConflict("Curve.Remove", "List.Remove"));
        Assert.True(ShortcutMap.CanConflict("Curve.Copy", "Edit.Undo"));
    }

    [Fact]
    public void Load_ARemappedCurveKey_WinsOverTheDefault()
    {
        WriteFile("{ \"Shortcuts\": { \"Curve.Copy\": \"Ctrl+Shift+C\", \"Curve.GridFiner\": \"OemPlus\" } }");
        var map = new ShortcutMap(FilePath);

        map.Load();

        Assert.Equal(new KeyGesture(Key.C, KeyModifiers.Control | KeyModifiers.Shift), map["Curve.Copy"]);
        Assert.Equal(new KeyGesture(Key.OemPlus), map["Curve.GridFiner"]);
        Assert.Equal(CurveGestureDefaults.Paste, map["Curve.Paste"]);
    }

    [Fact]
    public void Save_TheCurveDefaults_WritesTextThatParsesBack()
    {
        var map = new ShortcutMap(FilePath);

        map.Save();

        using var json = System.Text.Json.JsonDocument.Parse(File.ReadAllText(FilePath));
        var shortcuts = json.RootElement.GetProperty("Shortcuts");
        foreach (var entry in CurveGestureDefaults.All)
            Assert.Equal(entry.Gesture, CMiX.UI.Converters.KeyGestureToTextConverter.Parse(shortcuts.GetProperty("Curve." + entry.Name).GetString()!));
    }

    [Fact]
    public void Load_AFileEntry_WinsOverTheDefault()
    {
        WriteFile("{ \"Shortcuts\": { \"List.Rename\": \"Ctrl+Shift+R\" } }");
        var map = new ShortcutMap(FilePath);

        map.Load();

        Assert.Equal(new KeyGesture(Key.R, KeyModifiers.Control | KeyModifiers.Shift), map["List.Rename"]);
        Assert.Equal(new KeyGesture(Key.Z, KeyModifiers.Control), map["Edit.Undo"]);
    }

    // A file from an earlier version holds every default of that version. An old default gives the default of now.
    [Fact]
    public void Load_ARetiredDefault_GivesTheDefaultOfNow()
    {
        WriteFile("{ \"Shortcuts\": { \"List.Duplicate\": \"Ctrl+D\", \"List.Rename\": \"F2\", \"List.Remove\": \"Ctrl+Shift+R\" } }");
        var map = new ShortcutMap(FilePath);

        map.Load();

        Assert.Equal(new KeyGesture(Key.D, KeyModifiers.Shift), map["List.Duplicate"]);
        Assert.Equal(new KeyGesture(Key.R, KeyModifiers.Control), map["List.Rename"]);
        Assert.Equal(new KeyGesture(Key.R, KeyModifiers.Control | KeyModifiers.Shift), map["List.Remove"]);
    }

    [Fact]
    public void Load_AFileWithTheOldNames_GivesTheirGesturesToTheNewNames()
    {
        WriteFile("{ \"Shortcuts\": { \"Tree.Add\": \"Ctrl+Shift+A\", \"Tree.Rename\": \"Ctrl+Shift+R\", \"Tree.Remove\": \"Ctrl+Delete\", \"Tree.Duplicate\": \"Ctrl+Shift+D\", \"Tree.MoveUp\": \"Ctrl+Up\", \"Tree.MoveDown\": \"Ctrl+Down\" } }");
        var map = new ShortcutMap(FilePath);

        map.Load();

        Assert.Equal(new KeyGesture(Key.A, KeyModifiers.Control | KeyModifiers.Shift), map["List.Add"]);
        Assert.Equal(new KeyGesture(Key.R, KeyModifiers.Control | KeyModifiers.Shift), map["List.Rename"]);
        Assert.Equal(new KeyGesture(Key.Delete, KeyModifiers.Control), map["List.Remove"]);
        Assert.Equal(new KeyGesture(Key.D, KeyModifiers.Control | KeyModifiers.Shift), map["List.Duplicate"]);
        Assert.Equal(new KeyGesture(Key.Up, KeyModifiers.Control), map["List.MoveUp"]);
        Assert.Equal(new KeyGesture(Key.Down, KeyModifiers.Control), map["List.MoveDown"]);
        Assert.DoesNotContain("Tree.Rename", map.Names);
    }

    [Fact]
    public void Load_AFileWithTheOldAndTheNewName_KeepsTheNewName()
    {
        WriteFile("{ \"Shortcuts\": { \"Tree.Rename\": \"Ctrl+Shift+R\", \"List.Rename\": \"Ctrl+Alt+R\" } }");
        var map = new ShortcutMap(FilePath);

        map.Load();

        Assert.Equal(new KeyGesture(Key.R, KeyModifiers.Control | KeyModifiers.Alt), map["List.Rename"]);
    }

    [Fact]
    public void Load_ARetiredDefaultOfAnOldName_GivesTheDefaultOfNow()
    {
        WriteFile("{ \"Shortcuts\": { \"Tree.Rename\": \"F2\", \"Tree.Duplicate\": \"Ctrl+D\" } }");
        var map = new ShortcutMap(FilePath);

        map.Load();

        Assert.Equal(new KeyGesture(Key.R, KeyModifiers.Control), map["List.Rename"]);
        Assert.Equal(new KeyGesture(Key.D, KeyModifiers.Shift), map["List.Duplicate"]);
    }

    [Fact]
    public void Save_AfterLoadOfTheOldNames_WritesOnlyTheNewNames()
    {
        WriteFile("{ \"Shortcuts\": { \"Tree.Rename\": \"Ctrl+Shift+R\" } }");
        var map = new ShortcutMap(FilePath);
        map.Load();

        map.Save();

        using var json = System.Text.Json.JsonDocument.Parse(File.ReadAllText(FilePath));
        var shortcuts = json.RootElement.GetProperty("Shortcuts");
        Assert.False(shortcuts.TryGetProperty("Tree.Rename", out _));
        Assert.Equal("Ctrl+Shift+R", shortcuts.GetProperty("List.Rename").GetString());
    }

    [Fact]
    public void Load_ABrokenEntry_KeepsTheDefault()
    {
        WriteFile("{ \"Shortcuts\": { \"List.Rename\": \"Ctrl+NoSuchKey\" } }");
        var map = new ShortcutMap(FilePath);

        map.Load();

        Assert.Equal(new KeyGesture(Key.R, KeyModifiers.Control), map["List.Rename"]);
    }

    [Fact]
    public void Load_ABrokenFile_KeepsTheDefaults()
    {
        WriteFile("{ not json");
        var map = new ShortcutMap(FilePath);

        map.Load();

        Assert.Equal(new KeyGesture(Key.R, KeyModifiers.Control), map["List.Rename"]);
        Assert.Equal("{ not json", File.ReadAllText(FilePath));
        Assert.False(File.Exists(CopyPath));
    }

    [Fact]
    public void Save_ABrokenFile_KeepsOneCopyOfIt()
    {
        WriteFile("{ not json");
        var bytes = File.ReadAllBytes(FilePath);
        var map = new ShortcutMap(FilePath);
        map.Load();

        map.Set("List.Rename", new KeyGesture(Key.F4));
        map.Save();
        Assert.Equal(bytes, File.ReadAllBytes(CopyPath));
        Assert.Equal(new KeyGesture(Key.F4), SavedGestureOf("List.Rename"));

        map.Set("List.Rename", new KeyGesture(Key.F3));
        map.Save();
        Assert.Equal(bytes, File.ReadAllBytes(CopyPath));
        Assert.Equal(new KeyGesture(Key.F3), SavedGestureOf("List.Rename"));
    }

    [Fact]
    public void Save_TheCopyFails_WritesNothingAndTheNextSaveWorks()
    {
        WriteFile("{ not json");
        temp.File(ShortcutMap.FileName + SettingsFile<ShortcutFile>.UnreadSuffix, "older");
        var map = new ShortcutMap(FilePath);
        map.Load();
        map.Set("List.Rename", new KeyGesture(Key.F4));

        using (File.Open(CopyPath, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.Throws<IOException>(map.Save);
            Assert.Equal("{ not json", File.ReadAllText(FilePath));
        }

        map.Save();

        Assert.Equal("{ not json", File.ReadAllText(CopyPath));
        Assert.Equal(new KeyGesture(Key.F4), SavedGestureOf("List.Rename"));
    }

    [AvaloniaFact]
    public void Attach_ABrokenShortcutFile_WarnsInTheLog()
    {
        WriteFile("{ not json");
        using var provider = new ServiceCollection().AddCMiXCore()
            .AddCMiXStudio(temp.PathOf(StudioSettings.FileName), temp.PathOf("shipped.json"), FilePath,
                           temp.PathOf(StartPageSettings.FileName), temp.Path)
            .BuildServiceProvider();
        var map = provider.GetRequiredService<ShortcutMap>();
        var save = provider.GetRequiredService<SettingsSave>();

        save.Attach();
        save.Detach();

        var entry = Assert.Single(provider.GetRequiredService<Log>().All);
        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.StartsWith(ShortcutMap.FileName + " cannot be read.", entry.Text);
        Assert.Equal("{ not json", File.ReadAllText(FilePath));

        map.Save();
        Assert.Equal("{ not json", File.ReadAllText(CopyPath));
    }

    [Fact]
    public void Load_AnUnknownName_IsIgnored()
    {
        WriteFile("{ \"Shortcuts\": { \"Tree.NoSuchCommand\": \"Ctrl+R\" } }");
        var map = new ShortcutMap(FilePath);

        map.Load();

        Assert.DoesNotContain("Tree.NoSuchCommand", map.Names);
        Assert.Null(map["Tree.NoSuchCommand"]);
        Assert.Empty(map.Conflicts);
    }

    [Fact]
    public void Load_AnEmptyEntry_RemovesTheGesture()
    {
        WriteFile("{ \"Shortcuts\": { \"Tree.Open\": \"\" } }");
        var map = new ShortcutMap(FilePath);

        map.Load();

        Assert.Null(map["Tree.Open"]);
    }

    [Fact]
    public void Load_AMissingFile_WritesTheDefaults()
    {
        var map = new ShortcutMap(FilePath);

        map.Load();

        Assert.True(File.Exists(FilePath));
        var copy = new ShortcutMap(FilePath);
        copy.Set("Edit.Undo", null);
        copy.Load();
        foreach (var name in map.Names)
            Assert.Equal(map[name], copy[name]);
    }

    // KeyGesture.Parse alone reads "1" as the key value 1 and "3" as Tab.
    [Fact]
    public void Load_ADigitKey_GivesTheNumberKey()
    {
        WriteFile("{ \"Shortcuts\": { \"Edit.Undo\": \"Ctrl+1\", \"Edit.Redo\": \"Ctrl+3\", \"File.New\": \"Ctrl+Shift+1\", \"Tree.Focus\": \"Ctrl+D2\" } }");
        var map = new ShortcutMap(FilePath);

        map.Load();

        Assert.Equal(new KeyGesture(Key.D1, KeyModifiers.Control), map["Edit.Undo"]);
        Assert.Equal(new KeyGesture(Key.D3, KeyModifiers.Control), map["Edit.Redo"]);
        Assert.Equal(new KeyGesture(Key.D1, KeyModifiers.Control | KeyModifiers.Shift), map["File.New"]);
        Assert.Equal(new KeyGesture(Key.D2, KeyModifiers.Control), map["Tree.Focus"]);
    }

    // A file saved before the panel keys went away still loads. Their names are ignored, and the other names load.
    [Fact]
    public void Load_AFileWithTheRemovedPanelKeys_IgnoresThemAndLoadsTheRest()
    {
        WriteFile("{ \"Shortcuts\": { \"Window.FocusPanel1\": \"Ctrl+D1\", \"Window.NextPanel\": \"Ctrl+Tab\", \"Tree.Focus\": \"Ctrl+D1\" } }");
        var map = new ShortcutMap(FilePath);

        map.Load();

        Assert.DoesNotContain("Window.FocusPanel1", map.Names);
        Assert.Null(map["Window.FocusPanel1"]);
        Assert.DoesNotContain("Window.NextPanel", map.Names);
        Assert.Equal(new KeyGesture(Key.D1, KeyModifiers.Control), map["Tree.Focus"]);
        Assert.Empty(map.Conflicts);
    }

    // A file saved before the Snap key of the curve editor went away still loads. Its name is ignored, and the other names load.
    [Fact]
    public void Load_AFileWithTheRemovedCurveSnap_IgnoresItAndLoadsTheRest()
    {
        WriteFile("{ \"Shortcuts\": { \"Curve.Snap\": \"S\", \"Curve.GridFiner\": \"OemPlus\" } }");
        var map = new ShortcutMap(FilePath);

        map.Load();

        Assert.DoesNotContain("Curve.Snap", map.Names);
        Assert.Null(map["Curve.Snap"]);
        Assert.Equal(new KeyGesture(Key.OemPlus), map["Curve.GridFiner"]);
    }

    [Fact]
    public void Save_ADigitKey_WritesTheDFormAndLoadsItBack()
    {
        WriteFile("{ \"Shortcuts\": { \"Tree.Focus\": \"Ctrl+5\" } }");
        var map = new ShortcutMap(FilePath);
        map.Load();

        map.Save();

        using (var json = System.Text.Json.JsonDocument.Parse(File.ReadAllText(FilePath)))
            Assert.Equal("Ctrl+D5", json.RootElement.GetProperty("Shortcuts").GetProperty("Tree.Focus").GetString());
        var copy = new ShortcutMap(FilePath);
        copy.Load();
        Assert.Equal(new KeyGesture(Key.D5, KeyModifiers.Control), copy["Tree.Focus"]);
    }

    [Fact]
    public void Save_AfterSet_WritesTheChange()
    {
        var map = new ShortcutMap(FilePath);
        map.Set("List.Duplicate", new KeyGesture(Key.D, KeyModifiers.Control | KeyModifiers.Shift));

        map.Save();

        var copy = new ShortcutMap(FilePath);
        copy.Load();
        Assert.Equal(new KeyGesture(Key.D, KeyModifiers.Control | KeyModifiers.Shift), copy["List.Duplicate"]);
    }

    [Fact]
    public void Set_AGesture_RaisesTheChangeOfTheIndexer()
    {
        var map = new ShortcutMap(FilePath);
        var names = new List<string?>();
        map.PropertyChanged += (_, e) => names.Add(e.PropertyName);

        map.Set("Edit.Undo", new KeyGesture(Key.U, KeyModifiers.Control));

        Assert.Contains("Item[]", names);
    }

    [Fact]
    public void Reset_AfterSet_GivesTheDefault()
    {
        var map = new ShortcutMap(FilePath);
        map.Set("Edit.Undo", null);
        map.Set("Edit.Redo", null);

        map.Reset("Edit.Undo");
        Assert.Equal(new KeyGesture(Key.Z, KeyModifiers.Control), map["Edit.Undo"]);
        Assert.Null(map["Edit.Redo"]);

        map.ResetAll();
        Assert.Equal(new KeyGesture(Key.Z, KeyModifiers.Control | KeyModifiers.Shift), map["Edit.Redo"]);
    }

    [Fact]
    public void Conflicts_TwoNamesWithOneGesture_ListsThem()
    {
        var map = new ShortcutMap(FilePath);

        map.Set("List.Rename", new KeyGesture(Key.Delete));
        Assert.Equal(["List.Remove", "List.Rename"], map.Conflicts);
    }

    [Fact]
    public void Conflicts_AListNameAndATreeNameWithOneGesture_ListsThem()
    {
        var map = new ShortcutMap(FilePath);

        map.Set("List.Rename", new KeyGesture(Key.F));

        Assert.True(ShortcutMap.CanConflict("List.Rename", "Tree.Reveal"));
        Assert.True(ShortcutMap.CanConflict("Tree.Reveal", "List.Rename"));
        Assert.Equal(["List.Rename", "Tree.Reveal"], map.Conflicts);
    }

    [Theory]
    [InlineData("Preview.Fit", Key.F, KeyModifiers.None)]
    [InlineData("Preview.Fill", Key.F, KeyModifiers.Shift)]
    [InlineData("Preview.ZoomIn", Key.OemPlus, KeyModifiers.None)]
    [InlineData("Preview.ZoomOut", Key.OemMinus, KeyModifiers.None)]
    [InlineData("Preview.Zoom100", Key.NumPad1, KeyModifiers.None)]
    [InlineData("Preview.Zoom50", Key.NumPad2, KeyModifiers.None)]
    [InlineData("Preview.Zoom25", Key.NumPad4, KeyModifiers.None)]
    [InlineData("Preview.Zoom200", Key.NumPad2, KeyModifiers.Control)]
    [InlineData("Preview.Zoom400", Key.NumPad4, KeyModifiers.Control)]
    [InlineData("Preview.ShowPreview", Key.D0, KeyModifiers.None)]
    [InlineData("Preview.ShowOutput1", Key.D1, KeyModifiers.None)]
    [InlineData("Preview.ShowOutput9", Key.D9, KeyModifiers.None)]
    [InlineData("Preview.OpenView", Key.Z, KeyModifiers.None)]
    [InlineData("Preview.ShowGuides", Key.Z, KeyModifiers.Shift | KeyModifiers.Alt)]
    public void Load_AFileWithNoPreviewName_GivesTheDefaultsOfThePreview(string name, Key key, KeyModifiers modifiers)
    {
        WriteFile("{ \"Shortcuts\": { \"List.Rename\": \"Ctrl+Shift+R\" } }");
        var map = new ShortcutMap(FilePath);

        map.Load();

        Assert.Equal(new KeyGesture(key, modifiers), map[name]);
        Assert.Empty(map.Conflicts);
    }

    [Fact]
    public void Save_TheDefaults_WritesTextThatGivesEachDefaultBack()
    {
        var defaults = new ShortcutMap(FilePath);
        defaults.Save();
        var copy = new ShortcutMap(FilePath);
        foreach (var name in copy.Names)
            copy.Set(name, new KeyGesture(Key.F12));

        copy.Load();

        Assert.All(defaults.Names, name => Assert.Equal(defaults[name], copy[name]));
    }

    [Theory]
    [InlineData("Preview.ZoomIn", Key.Add)]
    [InlineData("Preview.ZoomOut", Key.Subtract)]
    public void Matches_TheZoomKeyOfTheNumpad_IsTrue(string name, Key key)
    {
        Assert.True(new ShortcutMap(FilePath)[name]!.Matches(new KeyEventArgs { Key = key }));
    }

    // These two keys of the tree also run while another panel is active.
    [Theory]
    [InlineData("Tree.Focus", "Preview.Fit")]
    [InlineData("Tree.ClearSearch", "Preview.Fill")]
    [InlineData("Tree.Focus", "Curve.GridFiner")]
    public void Conflicts_ATreeKeyThatRunsEverywhereOnAKeyOfAnotherArea_ListsBoth(string treeName, string name)
    {
        var map = new ShortcutMap(FilePath);

        map.Set(treeName, map[name]);

        Assert.Contains(treeName, map.Conflicts);
        Assert.Contains(name, map.Conflicts);
        Assert.Contains(name, map.ConflictPartnersOf(treeName));
        Assert.Contains(treeName, map.ConflictPartnersOf(name));
    }

    [Fact]
    public void Conflicts_APreviewNameAndAnotherTreeName_MayShareAGesture()
    {
        Assert.False(ShortcutMap.IsGlobalScope("Preview"));
        Assert.False(ShortcutMap.CanConflict("Preview.Fit", "Tree.Reveal"));
        Assert.False(ShortcutMap.CanConflict("Preview.Fit", "Curve.Remove"));
    }

    [Fact]
    public void Conflicts_TreeGestureOnUndo_ReportsTheConflict()
    {
        var map = new ShortcutMap(FilePath);

        map.Set("List.Rename", new KeyGesture(Key.Z, KeyModifiers.Control));

        Assert.Equal(["Edit.Undo", "List.Rename"], map.Conflicts);
    }

    [Fact]
    public void Conflicts_TreeGestureOnMaximizeArea_ReportsTheConflict()
    {
        var map = new ShortcutMap(FilePath);

        map.Set("List.Rename", new KeyGesture(Key.Space, KeyModifiers.Control));

        Assert.True(ShortcutMap.IsGlobalScope("Window"));
        Assert.Equal(["List.Rename", "Window.MaximizeArea"], map.Conflicts);
    }

    [Fact]
    public void ConflictsOf_TwoScopesThatAreNotGlobal_MayShareAGesture()
    {
        var gesture = new KeyGesture(Key.R);
        var entries = new Dictionary<string, KeyGesture?>
        {
            ["List.Rename"] = gesture,
            ["Timeline.Record"] = gesture,
        };

        Assert.Empty(ShortcutMap.ConflictsOf(entries));

        entries["File.Recent"] = gesture;
        Assert.Equal(["File.Recent", "List.Rename", "Timeline.Record"], ShortcutMap.ConflictsOf(entries));
    }

    [Fact]
    public void ConflictPartnersOf_TwoNamesWithOneGesture_NamesTheOther()
    {
        var map = new ShortcutMap(FilePath);

        map.Set("List.Rename", new KeyGesture(Key.Delete));

        Assert.Equal(["List.Remove"], map.ConflictPartnersOf("List.Rename"));
        Assert.Equal(["List.Rename"], map.ConflictPartnersOf("List.Remove"));
    }

    [Fact]
    public void ConflictPartnersOf_NoConflict_IsEmpty()
    {
        var map = new ShortcutMap(FilePath);

        Assert.Empty(map.ConflictPartnersOf("List.Rename"));
        Assert.Empty(map.ConflictPartnersOf("Tree.Focus"));
    }
}
