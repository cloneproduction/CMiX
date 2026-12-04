// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.IO;
using System.Linq;
using Xunit;
using CMiX.Studio.Avalonia.Tests.Support;

namespace CMiX.Studio.Avalonia.Tests
{
    // A control that drags a value uses DragGesture. A text box that holds a value uses TextEdit.
    // So only these shared parts call the parts below them, and a new control gets the same mouse rules.
    public class EditRuleTests
    {
        // The parts of a value drag: the cursor wrap and the undo step of the drag.
        private static readonly string[] DragParts = { "new DragCursorWrap(", "InteractionHost.BeginDrag(" };

        private static readonly string[] DragUsers = { "CMiX.UI/Values/DragGesture.cs" };

        // The press rule of a typing mode: a left press outside commits, a right press cancels.
        private const string TypingPart = "PressEndsMode.Start(";

        // A file, and the reason that it starts the typing press rule itself.
        private static readonly (string File, string Reason)[] TypingUsers =
        {
            ("CMiX.UI/Interaction/TextEdit.cs", "The shared edit of a text box that holds a value."),
            ("CMiX.UI/Interaction/CancelOnRightClick.cs", "The rule of every other text box, such as a search box."),
            ("CMiX.UI/Controls/Texts/TextBoxKeyGesture.axaml.cs", "It records a key, not a typed text, so it has no text to commit."),
        };

        [Fact]
        public void DragParts_OutsideDragGesture_AreNotCalled()
        {
            var offenders = FilesCalling(DragParts).Except(DragUsers).ToList();

            Assert.True(offenders.Count == 0, "Use DragGesture for a value drag: " + string.Join(", ", offenders));
        }

        [Fact]
        public void TypingPart_OutsideTheSharedEdits_IsNotCalled()
        {
            var offenders = FilesCalling(new[] { TypingPart }).Except(TypingUsers.Select(user => user.File)).ToList();

            Assert.True(offenders.Count == 0, "Use TextEdit for a text box that holds a value: " + string.Join(", ", offenders));
        }

        [Fact]
        public void Users_EachEntry_StillCallsItsPart()
        {
            var stale = DragUsers.Except(FilesCalling(DragParts))
                .Concat(TypingUsers.Select(user => user.File).Except(FilesCalling(new[] { TypingPart })))
                .ToList();

            Assert.True(stale.Count == 0, "Take out the entries that no longer call the part: " + string.Join(", ", stale));
        }

        private static string[] FilesCalling(string[] parts) =>
            SourceTree.CSharpFiles()
                .Where(file => parts.Any(File.ReadAllText(file).Contains))
                .Select(file => SourceTree.Relative(file).Replace('\\', '/'))
                .ToArray();
    }
}
