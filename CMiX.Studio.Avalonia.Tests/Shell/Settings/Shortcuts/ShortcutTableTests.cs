using System.IO;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using CMiX.Core.Tests.Support;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Settings.Shortcuts;

// The view model of the Shortcuts section, against files in a temp folder only.
public class ShortcutTableTests : IDisposable
{
    private readonly TempFolder temp = TempFolder.PathOnly("shortcuts");

    private string FilePath => temp.PathOf(ShortcutMap.FileName);

    public void Dispose() => temp.Dispose();

    private (ShortcutMap Map, ShortcutTable Settings) Create()
    {
        var map = new ShortcutMap(FilePath);
        return (map, new ShortcutTable(map, LanguageScope.WatcherOf(new InterfaceState()), new FakeKeyboardLanguage()));
    }

    private static CMiX.Studio.Avalonia.Shell.Settings.Shortcuts.ShortcutEntry Entry(ShortcutTable settings, string name) =>
        settings.Scopes.SelectMany(scope => scope.Entries).Single(entry => entry.Name == name);

    [AvaloniaFact]
    public void Entries_ByDefault_ListEveryNameOfTheMap()
    {
        var (map, settings) = Create();

        Assert.Equal(["Edit", "File", "Window", "Tree", "List", "Preview", "Curve"], settings.Scopes.Select(scope => scope.Name));
        Assert.Equal(map.Names, settings.Scopes.SelectMany(scope => scope.Entries).Select(entry => entry.Name));
        Assert.Equal("Redo (Alternative)", Entry(settings, "Edit.RedoAlt").Label);
        Assert.Equal("New Project", Entry(settings, "File.New").Label);
        Assert.Equal("Open Project", Entry(settings, "File.Open").Label);
        Assert.Equal("Save Project", Entry(settings, "File.Save").Label);
        Assert.Equal("Save Project As", Entry(settings, "File.SaveAs").Label);
        Assert.Equal("Move Down", Entry(settings, "List.MoveDown").Label);
        Assert.Equal([ "List.Add", "List.Rename", "List.Remove", "List.Duplicate", "List.MoveUp", "List.MoveDown",
                "List.MoveToTop", "List.MoveToBottom", "List.RemoveEverywhere", "List.SavePreset" ],
            settings.Scopes.Single(scope => scope.Name == "List").Entries.Select(entry => entry.Name));
        Assert.Equal("Focus the Tree", Entry(settings, "Tree.Focus").Label);
        Assert.Equal("Remove Point", Entry(settings, "Curve.Remove").Label);
        Assert.Equal("Finer Grid", Entry(settings, "Curve.GridFiner").Label);
    }

    [AvaloniaFact]
    public void Gesture_SetOnAnEntry_ChangesTheMapAndSaves()
    {
        var (map, settings) = Create();
        map.Load();
        var before = File.ReadAllText(FilePath);
        var gesture = new KeyGesture(Key.R, KeyModifiers.Control | KeyModifiers.Shift);

        Entry(settings, "List.Rename").Gesture = gesture;

        Assert.Equal(gesture, map["List.Rename"]);
        Assert.NotEqual(before, File.ReadAllText(FilePath));
        var copy = new ShortcutMap(FilePath);
        copy.Load();
        Assert.Equal(gesture, copy["List.Rename"]);
        Assert.Null(settings.SaveError);
    }

    [AvaloniaFact]
    public void Gesture_SetWithNoFile_CreatesTheFile()
    {
        var (_, settings) = Create();
        Assert.False(File.Exists(FilePath));

        Entry(settings, "Edit.Undo").Gesture = new KeyGesture(Key.U, KeyModifiers.Control);

        Assert.True(File.Exists(FilePath));
    }

    [AvaloniaFact]
    public void IsConflict_TwoEntriesWithOneGesture_MarksBoth()
    {
        var (_, settings) = Create();
        var rename = Entry(settings, "List.Rename");
        var remove = Entry(settings, "List.Remove");
        var changed = new List<string?>();
        rename.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        rename.Gesture = new KeyGesture(Key.Delete);

        Assert.True(rename.IsConflict);
        Assert.True(remove.IsConflict);
        Assert.False(Entry(settings, "Tree.Open").IsConflict);
        Assert.Contains("Remove", rename.ConflictText);
        Assert.Contains("Rename", remove.ConflictText);
        Assert.Null(Entry(settings, "Tree.Open").ConflictText);
        Assert.Contains(nameof(rename.IsConflict), changed);
    }

    [AvaloniaFact]
    public void ConflictText_TreeGestureOnUndo_NamesTheGlobalEntry()
    {
        var (_, settings) = Create();
        var rename = Entry(settings, "List.Rename");
        var undo = Entry(settings, "Edit.Undo");

        rename.Gesture = new KeyGesture(Key.Z, KeyModifiers.Control);

        Assert.True(rename.IsConflict);
        Assert.True(undo.IsConflict);
        Assert.Contains(ShortcutCommands.LabelOf("Edit.Undo"), rename.ConflictText);
        Assert.Contains(ShortcutCommands.LabelOf("List.Rename"), undo.ConflictText);
    }

    [AvaloniaFact]
    public void ConflictText_IsNull_WhenIsConflictIsFalse()
    {
        var (_, settings) = Create();
        var rename = Entry(settings, "List.Rename");
        var open = Entry(settings, "Tree.Open");

        rename.Gesture = new KeyGesture(Key.Delete);

        Assert.True(rename.IsConflict);
        Assert.NotNull(rename.ConflictText);
        Assert.False(open.IsConflict);
        Assert.Null(open.ConflictText);
    }

    [AvaloniaFact]
    public void ResetAll_AfterChanges_RestoresTheDefaults()
    {
        var (map, settings) = Create();
        Entry(settings, "Edit.Undo").Gesture = null;
        Entry(settings, "Tree.Open").Gesture = new KeyGesture(Key.O);

        settings.ResetAllCommand.Execute(null);

        Assert.Equal(new KeyGesture(Key.Z, KeyModifiers.Control), map["Edit.Undo"]);
        Assert.Equal(new KeyGesture(Key.Enter), Entry(settings, "Tree.Open").Gesture);
        var copy = new ShortcutMap(FilePath);
        copy.Load();
        Assert.Equal(new KeyGesture(Key.Enter), copy["Tree.Open"]);
    }

    [AvaloniaFact]
    public void ResetCommand_OfAnEntry_RestoresItsDefault()
    {
        var (map, settings) = Create();
        var entry = Entry(settings, "List.Duplicate");
        entry.Gesture = null;

        entry.ResetCommand.Execute(null);

        Assert.Equal(new KeyGesture(Key.D, KeyModifiers.Shift), map["List.Duplicate"]);
    }

    [WindowsFact("Only Windows refuses to write a file that another stream holds with FileShare.None.")]
    public Task SaveError_WhenTheFolderIsReadOnlyOrTheFileIsLocked_KeepsTheChangeAndSetsTheError() => UiThread.Run(() =>
    {
        var (map, settings) = Create();
        map.Load();
        var gesture = new KeyGesture(Key.R, KeyModifiers.Control | KeyModifiers.Alt);

        using (new FileStream(FilePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            Entry(settings, "List.Rename").Gesture = gesture;

        Assert.Equal(gesture, map["List.Rename"]);
        Assert.False(string.IsNullOrEmpty(settings.SaveError));

        Entry(settings, "Tree.Open").Gesture = new KeyGesture(Key.O);

        Assert.Null(settings.SaveError);
    });

    // A lock on the temporary file stands for a write that fails.
    private FileStream RefuseWrites() => File.Open(FilePath + ".tmp", FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);

    private (ShortcutTable Settings, SettingsSave Save) CreateWithSave()
    {
        var file = new SettingsFile<ShortcutFile>(FilePath);
        var map = new ShortcutMap(file);
        map.Load();
        var time = new FakeTimeProvider();
        var settings = new ShortcutTable(map, LanguageScope.WatcherOf(new InterfaceState()), new FakeKeyboardLanguage());
        return (settings, new SettingsSave([file], new Log(time), time));
    }

    private KeyGesture? SavedGesture(string name)
    {
        var map = new ShortcutMap(FilePath);
        map.Load();
        return map[name];
    }

    [AvaloniaFact]
    public void SaveError_ALaterSaveAllWorks_IsClearedUntilTheNextFailure()
    {
        var (settings, save) = CreateWithSave();
        var gesture = new KeyGesture(Key.R, KeyModifiers.Control | KeyModifiers.Alt);

        using (RefuseWrites())
        {
            Entry(settings, "List.Rename").Gesture = gesture;
            save.SaveAll();
            Assert.False(string.IsNullOrEmpty(settings.SaveError));
        }

        save.SaveAll();

        Assert.Null(settings.SaveError);
        Assert.Equal(gesture, SavedGesture("List.Rename"));

        using (RefuseWrites())
            Entry(settings, "Tree.Open").Gesture = new KeyGesture(Key.O);

        Assert.False(string.IsNullOrEmpty(settings.SaveError));
    }

    [AvaloniaFact]
    public void SaveError_ASaveAllOnAWorkerThreadWorks_IsClearedOnTheUiThread()
    {
        var (settings, save) = CreateWithSave();
        using (RefuseWrites())
            Entry(settings, "Tree.Open").Gesture = new KeyGesture(Key.O);

        var clearedOnUiThread = new List<bool>();
        settings.PropertyChanged += (_, _) => clearedOnUiThread.Add(Dispatcher.UIThread.CheckAccess());

        // A thread of its own: Task.Wait can run the task inline on the UI thread.
        var worker = new Thread(save.SaveAll);
        worker.Start();
        worker.Join();
        Assert.Equal(new KeyGesture(Key.O), SavedGesture("Tree.Open"));
        Assert.NotNull(settings.SaveError);

        Dispatcher.UIThread.RunJobs();

        Assert.Null(settings.SaveError);
        Assert.Equal([true], clearedOnUiThread);
    }

    [AvaloniaFact]
    public void SaveError_WhenThePathHasAnInvalidCharacter_KeepsTheChangeAndSetsTheError()
    {
        var path = temp.PathOf("bad\0name.json");
        Assert.Throws<ArgumentException>(() => File.WriteAllText(path, string.Empty));
        var map = new ShortcutMap(path);
        var settings = new ShortcutTable(map, LanguageScope.WatcherOf(new InterfaceState()), new FakeKeyboardLanguage());
        var gesture = new KeyGesture(Key.R, KeyModifiers.Control | KeyModifiers.Alt);

        Entry(settings, "List.Rename").Gesture = gesture;

        Assert.Equal(gesture, map["List.Rename"]);
        Assert.False(string.IsNullOrEmpty(settings.SaveError));
    }
}
