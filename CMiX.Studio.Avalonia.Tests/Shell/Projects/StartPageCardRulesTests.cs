// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Studio.Avalonia.Shell.Projects;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Shell.Projects;

public class StartPageCardRulesTests
{
    private readonly ProjectCard first = new(@"Y:\first.cmix");
    private readonly ProjectCard second = new(@"Y:\second.cmix");
    private readonly ProjectCard third = new(@"Y:\third.cmix");
    private readonly ProjectCard before = new(@"Y:\before.cmix");

    [Fact]
    public void Choose_APointedCard_ComesBeforeTheOpenProject() =>
        Assert.Same(third, Choose(pointed: third, before, open: second));

    [Fact]
    public void Choose_TheOpenProjectInTheList_ComesBeforeTheFirstCard() =>
        Assert.Same(second, Choose(pointed: null, before, open: second));

    [Fact]
    public void Choose_TheOpenProjectOutOfTheList_ComesBeforeTheFirstCard() =>
        Assert.Same(before, Choose(pointed: null, before, open: before));

    [Fact]
    public void Choose_NoOpenProject_IsTheFirstCardAndNotTheOneBefore() =>
        Assert.Same(first, Choose(pointed: null, before, open: null));

    [Fact]
    public void Choose_APointedCardOutOfTheList_IsNotTaken() =>
        Assert.Same(first, Choose(pointed: before, before: null, open: null));

    [Fact]
    public void Choose_AnEmptyList_KeepsTheCardBefore()
    {
        Assert.Same(before, StartPageCardRules.Choose([], null, before, _ => false));
        Assert.Null(StartPageCardRules.Choose([], null, null, _ => false));
    }

    [Fact]
    public void Choose_FilesThatAreGone_TakesTheNextRule()
    {
        first.Update(null);
        Assert.Same(second, Choose(pointed: first, before, open: first));

        before.Update(null);
        Assert.Same(second, Choose(pointed: null, before, open: before));
        Assert.Null(StartPageCardRules.Choose([first], null, before, _ => true));
    }

    private ProjectCard? Choose(ProjectCard? pointed, ProjectCard? before, ProjectCard? open) =>
        StartPageCardRules.Choose([first, second, third], pointed, before, card => card == open);
}
