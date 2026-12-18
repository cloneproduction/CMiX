using System.IO;
using Avalonia.Input;
using CMiX.Studio.Avalonia.Settings.Shortcuts;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;
using CMiX.Core.Tests.Support;

namespace CMiX.Studio.Avalonia.Tests.Settings.Shortcuts
{
    // The view model of the Shortcuts section, against files in a temp folder only.
    public class ShortcutTableTests : IDisposable
    {
        private readonly TempFolder temp = TempFolder.PathOnly("shortcuts");

        private string FilePath => temp.PathOf(ShortcutMap.FileName);

        public void Dispose() => temp.Dispose();

        private (ShortcutMap Map, ShortcutTable Settings) Create()
        {
            var map = new ShortcutMap(FilePath);
            return (map, new ShortcutTable(map));
        }

        private static CMiX.Studio.Avalonia.Settings.Shortcuts.ShortcutEntry Entry(ShortcutTable settings, string name) =>
            settings.Scopes.SelectMany(scope => scope.Entries).Single(entry => entry.Name == name);

        [Fact]
        public void Entries_ByDefault_ListEveryNameOfTheMap()
        {
            var (map, settings) = Create();

            Assert.Equal(new[] { "Edit", "File", "Window", "Tree", "List", "Curve" }, settings.Scopes.Select(scope => scope.Name));
            Assert.Equal(map.Names, settings.Scopes.SelectMany(scope => scope.Entries).Select(entry => entry.Name));
            Assert.Equal("Redo (Alternative)", Entry(settings, "Edit.RedoAlt").Label);
            Assert.Equal("New Project", Entry(settings, "File.New").Label);
            Assert.Equal("Open Project", Entry(settings, "File.Open").Label);
            Assert.Equal("Save Project", Entry(settings, "File.Save").Label);
            Assert.Equal("Save Project As", Entry(settings, "File.SaveAs").Label);
            Assert.Equal("Move Down", Entry(settings, "List.MoveDown").Label);
            Assert.Equal(new[] { "List.Add", "List.Rename", "List.Remove", "List.Duplicate", "List.MoveUp", "List.MoveDown",
                    "List.MoveToTop", "List.MoveToBottom", "List.RemoveEverywhere", "List.SavePreset" },
                settings.Scopes.Single(scope => scope.Name == "List").Entries.Select(entry => entry.Name));
            Assert.Equal("Next Panel", Entry(settings, "Window.NextPanel").Label);
            Assert.Equal("Focus the Tree", Entry(settings, "Tree.Focus").Label);
            Assert.Equal("Remove Point", Entry(settings, "Curve.Remove").Label);
            Assert.Equal("Finer Grid", Entry(settings, "Curve.GridFiner").Label);
        }

        [Fact]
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

        [Fact]
        public void Gesture_SetWithNoFile_CreatesTheFile()
        {
            var (_, settings) = Create();
            Assert.False(File.Exists(FilePath));

            Entry(settings, "Edit.Undo").Gesture = new KeyGesture(Key.U, KeyModifiers.Control);

            Assert.True(File.Exists(FilePath));
        }

        [Fact]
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

        [Fact]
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

        [Fact]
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

        [Fact]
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

        [Fact]
        public void ResetCommand_OfAnEntry_RestoresItsDefault()
        {
            var (map, settings) = Create();
            var entry = Entry(settings, "List.Duplicate");
            entry.Gesture = null;

            entry.ResetCommand.Execute(null);

            Assert.Equal(new KeyGesture(Key.D, KeyModifiers.Shift), map["List.Duplicate"]);
        }

        [WindowsFact("Only Windows refuses to write a file that another stream holds with FileShare.None.")]
        public void SaveError_WhenTheFolderIsReadOnlyOrTheFileIsLocked_KeepsTheChangeAndSetsTheError()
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
        }

        [Fact]
        public void SaveError_WhenThePathHasAnInvalidCharacter_KeepsTheChangeAndSetsTheError()
        {
            var path = temp.PathOf("bad\0name.json");
            Assert.Throws<ArgumentException>(() => File.WriteAllText(path, string.Empty));
            var map = new ShortcutMap(path);
            var settings = new ShortcutTable(map);
            var gesture = new KeyGesture(Key.R, KeyModifiers.Control | KeyModifiers.Alt);

            Entry(settings, "List.Rename").Gesture = gesture;

            Assert.Equal(gesture, map["List.Rename"]);
            Assert.False(string.IsNullOrEmpty(settings.SaveError));
        }
    }
}
