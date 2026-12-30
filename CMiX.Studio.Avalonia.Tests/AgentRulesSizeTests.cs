// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.IO;
using CMiX.Studio.Avalonia.Tests.Support;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests;

// .claude/CLAUDE.md stays short: an agent reads it in every session.
public class AgentRulesSizeTests
{
    private const int Limit = 2000;

    [Fact]
    public void Words_OfTheWorkingRules_StayUnderTheLimit()
    {
        var text = File.ReadAllText(Path.Combine(SourceTree.Root(), ".claude", "CLAUDE.md"));
        var words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;

        Assert.True(words <= Limit,
            $".claude/CLAUDE.md has {words} words and the limit is {Limit}. Before a new rule, move a rule of one kind of task to its skill, or replace a rule by the test that keeps it.");
    }
}
