// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Text.RegularExpressions;
using Xunit;
using CMiX.Studio.Avalonia.Tests.Support;

namespace CMiX.Studio.Avalonia.Tests
{
    // One action of the user is one transaction, and TransactionManager makes it. The rules are in docs/DEVELOPMENT.md.
    // Only TransactionManager captures, records, undoes and redoes with the undo manager, and holds the messages.
    // Only the files in the list below change the origin of a change.
    // No await runs inside a transaction.
    public class TransactionRuleTests
    {
        // A comment, a raw string, a verbatim string, an interpolated string, a string or a character.
        private static readonly Regex NotCode = new(
            @"//[^\n]*|/\*[\s\S]*?\*/"
            + @"|\$*(""{3,})[\s\S]*?\1"
            + @"|(?:\$@|@\$?)""(?:""""|[^""])*"""
            + @"|\$""(?:\\.|\{\{|\{(?:[^{}""]|""(?:\\.|[^""\\\n])*"")*\}|[^""\\{\n])*"""
            + @"|""(?:\\.|[^""\\\n])*"""
            + @"|'(?:\\[^'\n]{1,9}|\\'|[^'\\\n])'");

        private const string UndoManager = "UndoManager";
        private const string UndoManagerCalls = "Capture|RecordAsOneStep|Undo|Redo";
        private const string Messenger = "ControlMessenger";
        private const string MessengerCalls = "Hold";

        // Group 1 is the origin.
        private static readonly Regex Enter = new(
            @"(?:\w*[oO]rigins\s*[?!]?\s*\.\s*Enter\b|\.\s*Enter\s*(?=\([^)]*\bChangeOrigin\s*\.))(?:[^;{}]*?\bChangeOrigin\s*\.\s*(\w+))?");

        private static readonly Regex Using = new(@"\busing\b\s*(\(?)");
        private static readonly Regex Begin = new(@"\.\s*Begin\s*\(\s*\)");
        private static readonly Regex Await = new(@"\bawait\b");
        private static readonly Regex NextPart = new(@"\G\s*(?:else|catch|finally)\b");

        // A file (the end of its path), the text of the finding, and why it stays. The test fails for an entry that
        // no longer matches anything.
        private static readonly (string File, string Text, string Reason)[] Allowed =
        {
            ("CMiX.Core/Transactions/TransactionManager.cs", "return new Transaction(hold, _undoManager.Capture", "The transaction is the owner of the capture."),
            ("CMiX.Core/Transactions/TransactionManager.cs", "using (_messenger.Hold()) _undoManager.Undo", "Undo is one message."),
            ("CMiX.Core/Transactions/TransactionManager.cs", "using (_messenger.Hold()) _undoManager.Redo", "Redo is one message."),
            ("CMiX.Core/Transactions/TransactionManager.cs", "using (_messenger.Hold()) _undoManager.RecordAsOneStep", "The step is one message."),
            ("CMiX.Core/Transactions/TransactionManager.cs", ".Hold", "The transaction is the owner of the hold."),
            ("CMiX.Studio.Avalonia/Windows/Main.cs", "public StrokeUndoScope BeginStrokeCapture() => new(_undoManager.Capture", "A stroke sends each write at once, and the undo step comes at the end."),
            ("CMiX.Studio.Avalonia/Windows/Main.cs", "public IDisposable BeginUndoCapture() => _undoManager.Capture", "A test uses it."),
            ("CMiX.Core/Undo/UndoManager.cs", "Enter(ChangeOrigin.History)", "Undo, redo and revert send messages and record no step."),
            ("CMiX.Core/Networking/ProjectSyncTarget.cs", "Enter(ChangeOrigin.Peer)", "A message of a peer is not sent back and records no step."),
            ("CMiX.Core/Networking/ProjectSyncTarget.cs", "Enter(ChangeOrigin.Load)", "A snapshot replaces the project."),
            ("CMiX.Core/Prefabs/Managers/PrefabManager.cs", "Enter(ChangeOrigin.Load)", "The name of a copy is part of the copy, and a removed item ends with its list."),
            ("CMiX.Studio.Avalonia/Persistence/ProjectSession.cs", "Enter(ChangeOrigin.Load)", "A file or a snapshot replaces the session."),
        };

        private sealed record Finding(string File, string Text);

        private static string Relative(string file) => SourceTree.Relative(file).Replace('\\', '/');

        private static string Normalized(string text) => Regex.Replace(text, @"\s+", " ").Trim();

        // The length and the lines stay.
        private static string CodeOf(string text) =>
            NotCode.Replace(text, match => Regex.Replace(match.Value, @"[^\r\n]", " "));

        private static List<Finding> AllFindings() =>
            SourceTree.CSharpFiles().SelectMany(file => FindingsOf(Relative(file), File.ReadAllText(file))).ToList();

        private static IEnumerable<Finding> FindingsOf(string file, string text)
        {
            var code = CodeOf(text);

            foreach (Match match in CallsOf(UndoManager, UndoManagerCalls, code))
                yield return new Finding(file, StatementUpTo(code, match));

            foreach (Match _ in CallsOf(Messenger, MessengerCalls, code))
                yield return new Finding(file, ".Hold");

            foreach (Match match in Enter.Matches(code))
                yield return new Finding(file, TextOfEnter(match));

            foreach (var body in TransactionBodies(code))
            {
                if (Await.IsMatch(body))
                    yield return new Finding(file, "await in a using of Begin(): " + Normalized(body));
            }
        }

        // The calls on an object of the type: a field, a property, a parameter or a local, or a name that ends as the type.
        private static MatchCollection CallsOf(string type, string methods, string code)
        {
            var declared = Regex.Matches(code, $@"\b{type}\??\s+(\w+)|\bvar\s+(\w+)\s*=\s*[^;]*\b{type}(?:>\s*\(\s*\))?\s*;");
            var names = declared.Select(match => match.Groups[1].Value + match.Groups[2].Value);
            var receivers = string.Join("|", names.Distinct().Append($@"\w*(?i:{type})|_?(?i:messenger)"));
            return Regex.Matches(code, $@"(?:\b(?:{receivers})|<\s*{type}\s*>\s*\(\s*\))\s*[?!]?\s*\.\s*(?:{methods})\b");
        }

        private static string StatementUpTo(string code, Match match)
        {
            var start = code.LastIndexOfAny(new[] { ';', '{', '}' }, match.Index) + 1;
            return Normalized(code[start..(match.Index + match.Length)]);
        }

        private static string TextOfEnter(Match match)
        {
            if (match.Groups[1].Success)
                return $"Enter(ChangeOrigin.{match.Groups[1].Value})";

            return "Enter";
        }

        private static IEnumerable<string> TransactionBodies(string code)
        {
            foreach (Match match in Using.Matches(code))
            {
                var isDeclaration = match.Groups[1].Length == 0;
                var headerStart = match.Index + match.Length;
                var headerEnd = isDeclaration ? StatementEnd(code, headerStart) : ScopeEnd(code, headerStart);

                if (!Begin.IsMatch(code[headerStart..headerEnd]))
                    continue;

                var bodyEnd = isDeclaration ? ScopeEnd(code, headerEnd) : StatementEnd(code, headerEnd);
                yield return code[headerEnd..bodyEnd];
            }
        }

        // The index after the bracket that closes the scope of the start.
        private static int ScopeEnd(string code, int start)
        {
            var depth = 0;
            for (var i = start; i < code.Length; i++)
            {
                if (code[i] is '(' or '{')
                    depth++;
                if (code[i] is ')' or '}' && --depth < 0)
                    return i + 1;
            }
            return code.Length;
        }

        // The index after the statement that begins at the start: a block, or a statement with its else, catch and finally.
        private static int StatementEnd(string code, int start)
        {
            var depth = 0;
            for (var i = start; i < code.Length; i++)
            {
                if (code[i] is '(' or '{')
                    depth++;
                if (code[i] is ')' or '}')
                    depth--;
                if (depth == 0 && code[i] is ';' or '}' && !NextPart.IsMatch(code, i + 1))
                    return i + 1;
            }
            return code.Length;
        }

        private static bool IsAllowed(Finding finding) =>
            Allowed.Any(a => finding.File.EndsWith(a.File, StringComparison.Ordinal) && finding.Text == a.Text);

        private static List<string> NotAllowed(IEnumerable<Finding> findings) =>
            findings.Where(f => !IsAllowed(f)).Select(f => $"{f.Text} in {f.File}").ToList();

        private static List<string> WrongIn(string code) => NotAllowed(FindingsOf("CMiX.Core/Any.cs", code));

        [Fact]
        public void Scan_TheSource_FindsNoBrokenRule()
        {
            var wrong = NotAllowed(AllFindings());

            Assert.True(wrong.Count == 0,
                "Use TransactionManager, or add the line to the list with its reason:" + Environment.NewLine + string.Join(Environment.NewLine, wrong));
        }

        [Fact]
        public void Scan_TheSource_FindsTheTransactions()
        {
            var count = SourceTree.CSharpFiles().Sum(file => TransactionBodies(CodeOf(File.ReadAllText(file))).Count());

            Assert.True(count >= 10, "The scan found fewer transactions than the source has. The scan is broken.");
        }

        [Fact]
        public void Allowed_EveryEntry_IsStillInTheFiles()
        {
            var all = AllFindings();
            var stale = Allowed
                .Where(a => !all.Any(f => f.File.EndsWith(a.File, StringComparison.Ordinal) && f.Text == a.Text))
                .Select(a => $"{a.Text} in {a.File}")
                .ToList();

            Assert.True(stale.Count == 0, "Take these out of the list, they are gone from the files:" + Environment.NewLine + string.Join(Environment.NewLine, stale));
        }

        [Theory]
        [InlineData("using (_undoManager.Capture()) Edit();")]
        [InlineData("var scope = list.UndoManager\n    .Capture();")]
        [InlineData("manager.UndoManager!.RecordAsOneStep(this, Edit);")]
        [InlineData("_undoManager?.Undo();")]
        [InlineData("UndoCommand = new RelayCommand(undoManager.Redo);")]
        [InlineData("void Edit(UndoManager steps) => steps.Undo();")]
        [InlineData("var steps = list.UndoManager; steps.Capture();")]
        [InlineData("services.GetRequiredService<UndoManager>().Capture();")]
        [InlineData("Show($\"{(a ? \"x\" : \"y\")}\"); _undoManager.Undo();")]
        [InlineData("Show('\"'); _undoManager.Undo(); Show('\"');")]
        public void Scan_AnUndoManagerCall_Fails(string code) => Assert.Single(WrongIn(code));

        [Theory]
        [InlineData("var model = _target.Capture();")]
        [InlineData("_transactions.RecordAsOneStep(this, Edit);")]
        [InlineData("UndoCommand = new RelayCommand(transactions.Undo, () => undoManager.CanUndo);")]
        [InlineData("_undoManager.Clear();")]
        [InlineData("command.Undo();")]
        [InlineData("using CMiX.Core.Undo;")]
        [InlineData("e.Pointer.Capture(_undoManager);")]
        [InlineData("// _undoManager.Capture()")]
        [InlineData("/* _undoManager\n.Capture() */")]
        [InlineData("Show(\"a \\\" _undoManager.Capture()\");")]
        [InlineData("Show(@\"\\\"); Show(\"_undoManager.Undo()\");")]
        public void Scan_ACallOfAnotherType_Passes(string code) => Assert.Empty(WrongIn(code));

        [Theory]
        [InlineData("using (_messenger.Hold()) Send();")]
        [InlineData("_messenger\n    .Hold();")]
        [InlineData("Func<IDisposable> hold = _messenger.Hold;")]
        [InlineData("void Send(ControlMessenger sender) => sender.Hold();")]
        public void Scan_AHoldOfTheMessenger_Fails(string code) => Assert.Single(WrongIn(code));

        [Theory]
        [InlineData("_messenger.Holds();")]
        [InlineData("(item as Item)?.Hold();")]
        [InlineData("// _messenger.Hold()")]
        public void Scan_AnotherCallOfTheMessenger_Passes(string code) => Assert.Empty(WrongIn(code));

        [Theory]
        [InlineData("using (_origins.Enter(ChangeOrigin.Load)) Edit();")]
        [InlineData("using (_origins\n    .Enter(\n        ChangeOrigin.Peer)) Edit();")]
        [InlineData("source.Enter(ChangeOrigin.History);")]
        [InlineData("_origins.Enter(origin);")]
        [InlineData("Func<ChangeOrigin, IDisposable> enter = _origins.Enter;")]
        public void Scan_AnEnterOfAnOrigin_Fails(string code) => Assert.Single(WrongIn(code));

        [Theory]
        [InlineData("_suspension.Enter();")]
        [InlineData("if (key == Key.Enter && _origins.Current == ChangeOrigin.Load) Edit();")]
        [InlineData("// _origins.Enter(ChangeOrigin.Load)")]
        public void Scan_AnotherEnter_Passes(string code) => Assert.Empty(WrongIn(code));

        [Fact]
        public void Scan_AnAllowedFileWithAnotherOrigin_Fails()
        {
            const string code = "using (_origins.Enter(ChangeOrigin.Peer)) Edit();";

            Assert.Single(NotAllowed(FindingsOf("CMiX.Core/Prefabs/Managers/PrefabManager.cs", code)));
        }

        [Theory]
        [InlineData("using (_transactions.Begin()) { Edit(); if (a) { await Save(); } }")]
        [InlineData("using (_transactions.Begin())\n    await Save();")]
        [InlineData("using (_transactions.Begin()) foreach (var a in all) { await Save(a); }")]
        [InlineData("using (_transactions.Begin()) if (a) { Edit(); } else await Save();")]
        [InlineData("using (_transactions.Begin()) using (Open()) { await Save(); }")]
        [InlineData("using (var transaction = _transactions\n    .Begin( )) { await Save(); }")]
        [InlineData("void Edit() { using var transaction = _transactions.Begin(); Edit(() => { }); await Save(); }")]
        [InlineData("void Edit() { if (a) { using Transaction t = list.Transactions.Begin(); await Save(); } }")]
        public void Scan_AnAwaitInATransaction_Fails(string code) => Assert.Single(WrongIn(code));

        [Theory]
        [InlineData("using (_transactions.Begin()) { Edit(); } await Save();")]
        [InlineData("using (_transactions.Begin()) Edit(() => { Add(); }); await Save();")]
        [InlineData("using (_transactions.Begin()) foreach (var a in all) { Edit(a); } await Save();")]
        [InlineData("await Load(); using (_transactions.Begin()) { Edit(); }")]
        [InlineData("void Edit() { if (a) { using var t = _transactions.Begin(); Add(); } await Save(); }")]
        [InlineData("using (Open()) { await Save(); }")]
        [InlineData("using (_transactions.Begin()) { /* await */ Edit(\"await }\"); }")]
        public void Scan_AnAwaitOutsideATransaction_Passes(string code) => Assert.Empty(WrongIn(code));
    }
}
