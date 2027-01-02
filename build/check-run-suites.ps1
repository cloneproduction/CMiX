# SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
# SPDX-License-Identifier: LGPL-3.0-or-later

# Checks how run-suites.ps1 shares a run. Each case has a small repository in TEMP, and a false dotnet.exe takes the place of the tests.
# Run it after each change of run-suites.ps1.

$ErrorActionPreference = 'Stop'

$caseCount = 10

# These start first, so the check does not wait for them at its end.
$slowCases = 18, 27, 20, 26
$secondsToWait = 60
$secondsOfCase = 120

$falseDotnet = @'
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

// The file fake.txt of a project says what its tests do, one line for each row: outcome|method|row|text
static class FalseDotnet
{
    const string ClassName = "Fake.FakeTests";

    static int Main(string[] args)
    {
        if (args[0] == "--version") { Console.WriteLine("1.0.0-check"); return 0; }

        string project = args[1];
        string caseFolder = project.Substring(0, project.IndexOf(@"\suites\tree\"));
        string[] lines = File.ReadAllLines(Path.Combine(project, "fake.txt"));
        if (args[0] == "build") return Build(caseFolder, lines);
        return Test(caseFolder, lines, args);
    }

    static void Wait(string caseFolder, string name)
    {
        string calls = Path.Combine(caseFolder, "calls");
        Directory.CreateDirectory(calls);
        File.WriteAllText(Path.Combine(calls, name + "." + Guid.NewGuid().ToString("N")), "");

        DateTime limit = DateTime.UtcNow.AddSeconds(120);
        while (File.Exists(Path.Combine(caseFolder, "hold-" + name)) && DateTime.UtcNow < limit) Thread.Sleep(50);

        // PowerShell loses the exit code of a process that ends before it has its handle.
        Thread.Sleep(700);
    }

    static int Build(string caseFolder, string[] lines)
    {
        Wait(caseFolder, "build");
        string error = lines.FirstOrDefault(line => line.StartsWith("BuildError|"));
        if (error == null) return 0;
        Console.WriteLine("Fake.cs(1,1): error " + error.Split('|')[1]);
        return 1;
    }

    static string ValueOf(string[] args, string name)
    {
        int index = Array.IndexOf(args, name);
        return index < 0 ? null : args[index + 1];
    }

    static int Test(string caseFolder, string[] lines, string[] args)
    {
        string file = Regex.Match(ValueOf(args, "--logger"), "LogFileName=(.+)$").Groups[1].Value;
        string part = Path.GetFileNameWithoutExtension(file);
        string filter = ValueOf(args, "--filter");
        bool isAgain = part.Contains("-Again");
        bool isSearch = part.Contains("-Search");
        Wait(caseFolder, part);

        var definitions = new StringBuilder();
        var results = new StringBuilder();
        bool isRed = false;
        int id = 0;
        foreach (string line in lines)
        {
            string[] words = line.Split('|');
            if (words.Length < 4) continue;
            if (filter != null && !filter.Split('|').Contains("FullyQualifiedName=" + ClassName + "." + words[1])) continue;
            if (isAgain && words[0] == "Gone") continue;

            string outcome = words[0];
            if (outcome == "FailsOnce") outcome = isAgain ? "Passed" : "Failed";
            if (outcome == "PassesInSearch") outcome = isSearch ? "Passed" : "Failed";
            if (outcome == "FailsInSearch") outcome = isSearch ? "Failed" : "Passed";
            if (outcome == "Gone") outcome = "Failed";
            isRed |= outcome == "Failed";
            id++;
            definitions.AppendFormat("<UnitTest id=\"{0}\"><TestMethod className=\"{1}\" name=\"{2}\" /></UnitTest>", id, ClassName, words[1]);
            results.AppendFormat("<UnitTestResult testId=\"{0}\" testName=\"{1}\" outcome=\"{2}\"><Output><ErrorInfo><Message>{3}</Message></ErrorInfo></Output></UnitTestResult>",
                id, SecurityElement.Escape(words[2]), outcome, SecurityElement.Escape(words[3]));
        }

        string error = "";
        if (lines.Contains("HostStops"))
        {
            isRed = true;
            error = "<ResultSummary><RunInfos><RunInfo outcome=\"Error\"><Text>The active test run was aborted.</Text></RunInfo></RunInfos></ResultSummary>";
        }
        File.WriteAllText(Path.Combine(ValueOf(args, "--results-directory"), file),
            "<TestRun xmlns=\"http://microsoft.com/schemas/VisualStudio/TeamTest/2010\"><Results>" + results + "</Results><TestDefinitions>" +
            definitions + "</TestDefinitions>" + error + "</TestRun>");
        return isRed ? 1 : 0;
    }
}
'@

$projectOfSuite = @{
    Foundation = 'CMiX.Foundation.Tests'
    Core       = 'CMiX.Core.Tests'
    UI         = 'CMiX.UI.Tests'
    Hap        = 'CMiX.Hap\CMiX.Hap.Tests'
}

$passes = 'Passed|Passes|Fake.FakeTests.Passes|'
$fails = 'Failed|Fails|Fake.FakeTests.Fails|no'
$failsNotYet = $fails.Replace('Failed|', 'Passed|')

# Gives the lines of git. The text of its error stream is in the message when it fails.
function Invoke-CheckGit([string]$Repository, [string[]]$Arguments) {
    $ErrorActionPreference = 'Continue'
    $lines = & git -C $Repository $Arguments 2>&1 | ForEach-Object { "$_" }
    if ($LASTEXITCODE -ne 0) { throw "git $Arguments failed: $lines" }
    $lines
}

function New-Template([string]$Path) {
    foreach ($project in $projectOfSuite.Values) {
        $null = [IO.Directory]::CreateDirectory("$Path\$project")
        [IO.File]::WriteAllText("$Path\$project\fake.txt", $passes)
    }
    $null = [IO.Directory]::CreateDirectory("$Path\build")
    Copy-Item -LiteralPath "$PSScriptRoot\run-suites.ps1" "$Path\build"
    [IO.File]::WriteAllText("$Path\readme.txt", 'first')

    Invoke-CheckGit $Path 'init', '-q', '-b', 'main'
    $settings = @{
        'user.name' = 'check'; 'user.email' = 'check@example.invalid'; 'commit.gpgsign' = 'false'
        'core.autocrlf' = 'false'; 'core.hooksPath' = '.git/no-hooks'; 'gc.auto' = '0'
    }
    foreach ($name in $settings.Keys) { Invoke-CheckGit $Path 'config', $name, $settings[$name] }
    Invoke-CheckGit $Path 'add', '.'
    Invoke-CheckGit $Path 'commit', '-q', '-m', 'commit 1'
}

# Functions of the cases. Each case has $case: its folder, its repository and the folder of its runs.

function New-Case([int]$Number) {
    $folder = "$root\case$Number"
    $null = [IO.Directory]::CreateDirectory($folder)
    Copy-Item -LiteralPath $template "$folder\repo" -Recurse -Force
    [pscustomobject]@{ Folder = $folder; Repository = "$folder\repo"; Suites = "$folder\suites" }
}

function Get-Commit([string]$Repository = $case.Repository) {
    Invoke-CheckGit $Repository 'rev-parse', '--short', 'HEAD'
}

# Writes one file and commits it. Gives the short name of the commit.
function Add-Commit([string]$Subject, [string]$File = 'readme.txt', [string[]]$Lines = $Subject, [string]$Repository = $case.Repository) {
    [IO.File]::WriteAllLines("$Repository\$File", $Lines)
    $null = Invoke-CheckGit $Repository 'commit', '-q', '-a', '-m', $Subject
    Get-Commit $Repository
}

function Add-TestCommit([string]$Suite, [string[]]$Lines) {
    Add-Commit "changes $Suite" "$($projectOfSuite[$Suite])\fake.txt" $Lines
}

function Start-Session([string]$Suites, [string]$Repository = $case.Repository, [string]$Folder = $case.Suites) {
    $output = "$($case.Folder)\session-$([Guid]::NewGuid().ToString('N'))"
    $arguments = "-NoProfile -ExecutionPolicy Bypass -File `"$Repository\build\run-suites.ps1`" -Suites $Suites -Folder `"$Folder`""
    $process = Start-Process powershell.exe $arguments -PassThru -WindowStyle Hidden -WorkingDirectory $case.Folder -RedirectStandardOutput "$output.out" -RedirectStandardError "$output.err"

    # Without the handle, PowerShell 5.1 gives no exit code.
    $null = $process.Handle
    [pscustomobject]@{ Process = $process; Output = "$output.out"; Errors = "$output.err" }
}

function Read-SharedText([string]$Path) {
    $stream = [IO.File]::Open($Path, 'Open', 'Read', 'ReadWrite, Delete')
    try { (New-Object IO.StreamReader $stream).ReadToEnd() }
    finally { $stream.Dispose() }
}

function Wait-Until([string]$What, [scriptblock]$Condition) {
    $limit = [DateTime]::UtcNow.AddSeconds($secondsToWait)
    while (-not (& $Condition)) {
        if ([DateTime]::UtcNow -gt $limit) { throw "not seen in $secondsToWait s: $What" }
        Start-Sleep -Milliseconds 100
    }
}

function Wait-Session($Session) {
    if (-not $Session.Process.WaitForExit($secondsToWait * 1000)) { throw "a session did not end: $(Read-SharedText $Session.Output)" }
    [pscustomobject]@{ ExitCode = $Session.Process.ExitCode; Text = Read-SharedText $Session.Output; Errors = Read-SharedText $Session.Errors }
}

function Invoke-Session([string]$Suites, [string]$Repository = $case.Repository, [string]$Folder = $case.Suites) {
    Wait-Session (Start-Session $Suites $Repository $Folder)
}

# The false dotnet waits in this part, or in the build, until the hold goes.
function Add-Hold([string]$Name) { [IO.File]::WriteAllText("$($case.Folder)\hold-$Name", '') }
function Remove-Hold([string]$Name) { [IO.File]::Delete("$($case.Folder)\hold-$Name") }

function Wait-Call([string]$Name) {
    Wait-Until "the start of $Name" { @(Get-ChildItem "$($case.Folder)\calls" -Filter "$Name.*" -ErrorAction SilentlyContinue).Count -gt 0 }
}

function Get-RequestCount { @(Get-ChildItem "$($case.Suites)\waiting" -ErrorAction SilentlyContinue).Count }

function Wait-Requests([int]$Count) {
    Wait-Until "$Count requests" { (Get-RequestCount) -eq $Count }
}

# Gives the suites of each run, the oldest run first, as 'Core UI'.
function Get-Runs {
    foreach ($log in Get-ChildItem "$($case.Suites)\logs" -Directory | Sort-Object Name) {
        $names = Get-ChildItem $log.FullName -Filter 'Build-*.log' | ForEach-Object { $_.BaseName.Substring(6) } | Sort-Object
        $names -join ' '
    }
}

function Assert-Runs([string[]]$Expected) {
    $seen = @(Get-Runs)
    if (($seen -join ', ') -cne ($Expected -join ', ')) { throw "$($seen.Count) runs: '$($seen -join ', ')', expected '$($Expected -join ', ')'" }
}

function Assert-Answer($Answer, [int]$ExitCode, [string[]]$Texts) {
    foreach ($text in $Texts) {
        if (-not $Answer.Text.Contains($text)) { throw "no '$text' in: $($Answer.Text) $($Answer.Errors)" }
    }
    if ($Answer.ExitCode -ne $ExitCode) { throw "exit code $($Answer.ExitCode), expected ${ExitCode}: $($Answer.Text)" }
}

function Assert-True([bool]$Value, [string]$Fault) {
    if (-not $Value) { throw $Fault }
}

# The line of the cause is directly under its test, in the column of the word FAILED.
function Assert-Cause($Answer, [string]$Test, [string]$Cause) {
    $pattern = "(?m)^(Core   FAILED  | {7})FakeTests\.$Test\r?\n {7}$([regex]::Escape($Cause))\r?$"
    Assert-True ($Answer.Text -cmatch $pattern) "no '$Cause' under $Test in: $($Answer.Text) $($Answer.Errors)"
    Assert-True ($Answer.ExitCode -eq 1) "exit code $($Answer.ExitCode), expected 1"
}

function Assert-TreeIsBack {
    $head = Invoke-CheckGit $case.Repository 'rev-parse', 'HEAD'
    $commitOfTree = Invoke-CheckGit "$($case.Suites)\tree" 'rev-parse', 'HEAD'
    Assert-True ($commitOfTree -eq $head) "the tree is on $commitOfTree, expected $head"
    Assert-True (-not (Invoke-CheckGit "$($case.Suites)\tree" 'status', '--porcelain')) 'the tree has changes'
}

function Get-FalseDotnets {
    Get-CimInstance Win32_Process -Filter "Name='dotnet.exe'" | Where-Object { $_.CommandLine -and $_.CommandLine.Contains("$($case.Suites)\") } |
        ForEach-Object { [int]$_.ProcessId }
}

$cases = [ordered]@{}
function Add-Case([int]$Number, [string]$Text, [scriptblock]$Body) { $cases["$Number"] = @{ Number = $Number; Text = $Text; Body = "$Body" } }

Add-Case 1 'Nobody runs, no result: a run of HEAD' {
    $commit = Get-Commit
    Assert-Answer (Invoke-Session 'Core') 0 "Suites on $commit `"commit 1`"", 'Core   PASSED  1 passed'
    Assert-Runs 'Core'
    Assert-True ((Get-RequestCount) -eq 0) 'the request is still there'

    $result = Get-Content (Get-ChildItem "$($case.Suites)\results" -Filter '*.json').FullName -Raw -Encoding UTF8 | ConvertFrom-Json
    Assert-True ($result.FailedTests -is [array] -and $result.UnstableTests -is [array] -and $result.Lines -is [array]) 'a list of the result is no list'
    Assert-True ($result.Sdk -eq '1.0.0-check' -and $result.Commit.Length -eq 40 -and $result.EndedAtTicks -gt $result.StartedAtTicks) "the result is $result"
}

Add-Case 2 'A green result on the same commit: no run' {
    $null = Invoke-Session 'Core'
    Assert-Answer (Invoke-Session 'Core') 0 "Suites on $(Get-Commit)", 'Core   PASSED'
    Assert-Runs 'Core'
}

Add-Case 3 'A green result on a later commit that holds mine: no run' {
    $null = Invoke-CheckGit $case.Repository 'worktree', 'add', '-q', '--detach', "$($case.Folder)\other"
    $later = Add-Commit 'commit 2'
    $null = Invoke-Session 'Core'
    Assert-Answer (Invoke-Session 'Core' "$($case.Folder)\other") 0 "Suites on $later `"commit 2`"", 'Core   PASSED'
    Assert-Runs 'Core'
}

Add-Case 4 'A green result on an earlier commit: a run' {
    $null = Invoke-Session 'Core'
    $later = Add-Commit 'commit 2'
    Assert-Answer (Invoke-Session 'Core') 0 "Suites on $later"
    Assert-Runs 'Core', 'Core'
}

Add-Case 5 'A run is active on a commit that holds mine: one run, and the result of a suite comes when the suite ends' {
    Add-Hold 'Core'; Add-Hold 'UI'
    $first = Start-Session 'Core,UI'
    Wait-Call 'Core'; Wait-Call 'UI'
    $second = Start-Session 'Core'
    Wait-Until 'the line of the wait' { (Read-SharedText $second.Output).Contains("Waits for the run on $(Get-Commit) `"commit 1`", since ") }
    Remove-Hold 'Core'
    Assert-Answer (Wait-Session $second) 0 'Core   PASSED'
    Assert-True (-not $first.Process.HasExited) 'the first session ended before its UI'
    Remove-Hold 'UI'
    Assert-Answer (Wait-Session $first) 0 'Core   PASSED', 'UI     PASSED'
    Assert-Runs 'Core UI'
}

Add-Case 6 'A run is active on an earlier commit, and two sessions wait: one more run for the two' {
    Add-Hold 'Core'
    $first = Start-Session 'Core'
    Wait-Call 'Core'
    $later = Add-Commit 'commit 2'
    $waiting = (Start-Session 'Core'), (Start-Session 'Core')
    Wait-Requests 3
    Remove-Hold 'Core'
    Assert-Answer (Wait-Session $first) 0 'commit 1'
    foreach ($session in $waiting) { Assert-Answer (Wait-Session $session) 0 "Suites on $later", 'Core   PASSED' }
    Assert-Runs 'Core', 'Core'
}

Add-Case 7 'Two sessions wait for different suites: one run with the two suites' {
    Add-Hold 'Hap'
    $first = Start-Session 'Hap'
    Wait-Call 'Hap'
    $core = Start-Session 'Core'
    $ui = Start-Session 'UI'
    Wait-Requests 3
    Remove-Hold 'Hap'
    Assert-Answer (Wait-Session $first) 0 'Hap   PASSED'
    Assert-Answer (Wait-Session $core) 0 'Core   PASSED'
    Assert-Answer (Wait-Session $ui) 0 'UI   PASSED'
    Assert-Runs 'Hap', 'Core UI'
}

Add-Case 8 'The run is red, and a session waits: it gets the red result' {
    $null = Add-TestCommit 'Core' $passes, $fails
    Add-Hold 'Core'
    $first = Start-Session 'Core'
    Wait-Call 'Core'
    $second = Start-Session 'Core'
    Wait-Requests 2
    Remove-Hold 'Core'
    foreach ($session in $first, $second) { Assert-Answer (Wait-Session $session) 1 'Core   FAILED  FakeTests.Fails' }
    Assert-Runs 'Core'
}

Add-Case 9 'A red result, then a new request on the same commit: a run' {
    $null = Add-TestCommit 'Core' $fails
    $null = Invoke-Session 'Core'
    Assert-Answer (Invoke-Session 'Core') 1 'Core   FAILED  FakeTests.Fails'
    Assert-Runs 'Core', 'Core'
}

Add-Case 10 'The process with the lock is killed: the next one stops what it left, and runs' {
    Add-Hold 'Core'
    $first = Start-Session 'Core'
    Wait-Call 'Core'
    $second = Start-Session 'Core'
    Wait-Requests 2
    $left = @(Get-FalseDotnets)
    Assert-True ($left.Count -gt 0) 'no test run to leave behind'
    $first.Process.Kill()
    Wait-Until 'the stop of the old test run' { @(Get-Process -Id $left -ErrorAction SilentlyContinue).Count -eq 0 }
    Remove-Hold 'Core'
    Assert-Answer (Wait-Session $second) 0 'Core   PASSED'
    Assert-Runs 'Core', 'Core'
}

Add-Case 11 'A session that waits is killed: its request goes, and its suites do not run' {
    Add-Hold 'Core'
    $first = Start-Session 'Core'
    Wait-Call 'Core'
    $killed = Start-Session 'UI'
    Wait-Requests 2
    $killed.Process.Kill()
    Wait-Requests 1
    $last = Start-Session 'Hap'
    Wait-Requests 2
    Remove-Hold 'Core'
    $null = Wait-Session $first
    Assert-Answer (Wait-Session $last) 0 'Hap   PASSED'
    Assert-Runs 'Core', 'Hap'
}

Add-Case 12 'Redis is off: not complete, and it answers only who waited' {
    $null = Add-TestCommit 'Core' $passes, 'NotExecuted|Sync|Fake.FakeTests.Sync|No Redis answers', 'NotExecuted|Measure|Fake.FakeTests.Measure|CMIX_MEASURE is not set'
    Add-Hold 'Core'
    $first = Start-Session 'Core'
    Wait-Call 'Core'
    $second = Start-Session 'Core'
    Wait-Requests 2
    Remove-Hold 'Core'
    foreach ($session in $first, $second) { Assert-Answer (Wait-Session $session) 1 'Core   NOT COMPLETE  1 skipped: No Redis answers' }
    Assert-Runs 'Core'
    $null = Invoke-Session 'Core'
    Assert-Runs 'Core', 'Core'
}

Add-Case 13 'The build fails: each suite is red with the error, also for who waits' {
    $null = Add-TestCommit 'Core' 'BuildError|CS1002: ; expected'
    Add-Hold 'build'
    $first = Start-Session 'Core,UI'
    Wait-Call 'build'
    $second = Start-Session 'UI'
    Wait-Requests 2
    Remove-Hold 'build'
    Assert-Answer (Wait-Session $first) 1 'Core   FAILED  The build of CMiX.Core.Tests failed.', 'UI     FAILED', 'error CS1002: ; expected'
    Assert-Answer (Wait-Session $second) 1 'UI   FAILED  The build of CMiX.Core.Tests failed.', 'error CS1002: ; expected'
    Assert-True (@(Get-ChildItem "$($case.Suites)\logs" -Directory).Count -eq 1) 'more than one run'
}

Add-Case 14 'A test fails, then passes alone: green, and each reader sees UNSTABLE' {
    $null = Add-TestCommit 'Core' $passes, 'FailsOnce|Once|Fake.FakeTests.Once|no'
    foreach ($number in 1, 2) { Assert-Answer (Invoke-Session 'Core') 0 'Core   PASSED  1 passed, 1 UNSTABLE: FakeTests.Once' }
    Assert-Runs 'Core'
}

Add-Case 15 'A part ends with no test, or its host stops: red' {
    $null = Add-TestCommit 'Core' ''
    $null = Add-TestCommit 'UI' $passes, 'HostStops'
    Assert-Answer (Invoke-Session 'Core,UI') 1 'Core   FAILED  Core: no test ran', 'UI     FAILED  UI: The active test run was aborted.'
}

Add-Case 16 'A session in a worktree with another branch: its own commit, after the first run' {
    $other = "$($case.Folder)\other"
    $null = Invoke-CheckGit $case.Repository 'worktree', 'add', '-q', '-b', 'other', $other
    $commitOfOther = Add-Commit 'commit of other' -Repository $other
    $commit = Add-Commit 'commit 2'
    Add-Hold 'Core'
    $first = Start-Session 'Core'
    Wait-Call 'Core'
    $second = Start-Session 'Core' $other
    Wait-Requests 2
    Remove-Hold 'Core'
    Assert-Answer (Wait-Session $first) 0 "Suites on $commit"
    Assert-Answer (Wait-Session $second) 0 "Suites on $commitOfOther"
    Assert-Runs 'Core', 'Core'
}

Add-Case 17 'The session has open changes: their paths' {
    [IO.File]::WriteAllText("$($case.Repository)\readme.txt", 'open')
    [IO.File]::WriteAllText("$($case.Repository)\new.txt", 'open')
    Assert-Answer (Invoke-Session 'Core') 0 'Core   PASSED', 'Not tested: readme.txt, new.txt'
}

Add-Case 18 'A test fails two times, and an earlier green result exists: the commit that broke it, for each test' {
    $also = $fails.Replace('Fails', 'Also')
    $other = $fails.Replace('Fails', 'Other')
    $null = Add-TestCommit 'Core' $failsNotYet, $failsNotYet.Replace('Fails', 'Also'), $failsNotYet.Replace('Fails', 'Other')
    Assert-Answer (Invoke-Session 'Core') 0 'Core   PASSED  3 passed'
    $null = Add-Commit 'commit 3'
    $first = Add-TestCommit 'Core' $fails, $also, $failsNotYet.Replace('Fails', 'Other')
    $null = Add-Commit 'commit 5'
    $null = Add-Commit 'commit 6'
    $second = Add-TestCommit 'Core' $fails, $also, $other
    $null = Add-Commit 'commit 8'

    $answer = Invoke-Session 'Core'
    Assert-Cause $answer 'Fails' "broken by $first `"changes Core`""
    Assert-Cause $answer 'Also' "broken by $first `"changes Core`""
    Assert-Cause $answer 'Other' "broken by $second `"changes Core`""
    Assert-TreeIsBack
    Assert-Runs 'Core', 'Core'
}

Add-Case 19 'A test fails two times, with no earlier green result: the text says so' {
    $null = Add-TestCommit 'Core' $passes, $fails
    Assert-Cause (Invoke-Session 'Core') 'Fails' 'No green result before this one'
}

Add-Case 20 'The commit in the middle of the search does not build: the two commits between which the fault is' {
    $good = Add-TestCommit 'Core' $failsNotYet
    $null = Invoke-Session 'Core'
    $middle = Add-TestCommit 'Core' 'BuildError|CS1002: ; expected'
    $bad = Add-TestCommit 'Core' $fails
    Assert-Cause (Invoke-Session 'Core') 'Fails' "broken between $good and ${bad}: $middle does not build"
    Assert-TreeIsBack
}

Add-Case 21 'A tracked file in tree is changed: the run tests the commit' {
    $null = Invoke-Session 'Core'
    [IO.File]::WriteAllText("$($case.Suites)\tree\$($projectOfSuite.Core)\fake.txt", $fails)
    $later = Add-Commit 'commit 2'
    Assert-Answer (Invoke-Session 'Core') 0 "Suites on $later", 'Core   PASSED'
}

Add-Case 22 'index.lock is left in tree: a run. The tree is still not the commit: red' {
    $null = Invoke-Session 'Core'
    $lock = Invoke-CheckGit "$($case.Suites)\tree" 'rev-parse', '--path-format=absolute', '--git-path', 'index.lock'
    [IO.File]::WriteAllText($lock, '')
    $null = Add-Commit 'commit 2'
    Assert-Answer (Invoke-Session 'Core') 0 'commit 2', 'Core   PASSED'

    $null = Add-Commit 'commit 3'
    $held = [IO.File]::Open("$($case.Suites)\tree\readme.txt", 'Open', 'Read', 'Read')
    try { Assert-Answer (Invoke-Session 'Core') 1 'Core   FAILED  The copy is not the commit' }
    finally { $held.Dispose() }
}

Add-Case 23 'A failed row of a theory, and the second run finds no test: red' {
    $null = Add-TestCommit 'Core' $passes, 'Gone|Theory|Fake.FakeTests.Theory(x: 1)|no'
    Assert-Answer (Invoke-Session 'Core') 1 'Core   FAILED  FakeTests.Theory, alone: '
}

Add-Case 24 'The folder of the lock cannot be made, or the lock cannot be written: the script stops' {
    [IO.File]::WriteAllText("$($case.Folder)\file", '')
    Assert-Answer (Invoke-Session 'Core' -Folder "$($case.Folder)\file\suites") 1 'STOPPED: '

    $null = [IO.Directory]::CreateDirectory($case.Suites)
    [IO.File]::WriteAllText("$($case.Suites)\run.lock", '')
    [IO.File]::SetAttributes("$($case.Suites)\run.lock", 'ReadOnly')
    Assert-Answer (Invoke-Session 'Core') 1 'STOPPED: ', 'run.lock'
}

Add-Case 25 'A result of another format number: not read' {
    $null = Invoke-Session 'Core'
    $path = (Get-ChildItem "$($case.Suites)\results" -Filter '*.json').FullName
    $result = Get-Content $path -Raw -Encoding UTF8 | ConvertFrom-Json
    $result.Format = 999
    [IO.File]::WriteAllText($path, (ConvertTo-Json $result -Depth 5))
    Assert-Answer (Invoke-Session 'Core') 0 'Core   PASSED'
    Assert-Runs 'Core', 'Core'
}

Add-Case 26 'A test passes alone at the red end of the search, or fails alone at the green end: not searched' {
    $good = Add-TestCommit 'Core' $failsNotYet, 'FailsInSearch|Green|Fake.FakeTests.Green|no'
    $null = Invoke-Session 'Core'
    $bad = Add-TestCommit 'Core' $fails.Replace('Failed|', 'PassesInSearch|'), 'Failed|Green|Fake.FakeTests.Green|no'
    $answer = Invoke-Session 'Core'
    Assert-Cause $answer 'Fails' "Not searched: not stable alone, it does not fail at the red end $bad"
    Assert-Cause $answer 'Green' "Not searched: not stable alone, it fails at the green end $good"
}

Add-Case 27 'The test does not exist before the found commit: red since its first commit. Who waits sees the search, and a green suite does not wait' {
    $null = Invoke-Session 'Core'
    $null = Add-TestCommit 'UI' $passes, 'FailsOnce|Once|Fake.FakeTests.Once|no'
    $first = Add-TestCommit 'Core' $passes, $fails
    $null = Add-Commit 'commit 4'
    Add-Hold 'Core-Search'
    $session = Start-Session 'Core,UI'
    Wait-Call 'Core-Search'
    Assert-Answer (Invoke-Session 'UI') 0 'UI   PASSED  1 passed, 1 UNSTABLE'
    $waiting = Start-Session 'Core'
    Wait-Until 'the search in the line of the wait' { (Read-SharedText $waiting.Output).Contains('It searches the commit that broke a test, until about ') }
    Remove-Hold 'Core-Search'
    foreach ($one in $session, $waiting) { Assert-Cause (Wait-Session $one) 'Fails' "Red since its first commit $first `"changes Core`"" }
}

Add-Case 28 'HEAD does not hold the commit of the request any more: a run of the commit of the request' {
    Add-Hold 'Core'
    $first = Start-Session 'Core'
    Wait-Call 'Core'
    $later = Add-Commit 'commit 2'
    $second = Start-Session 'Core'
    Wait-Requests 2
    $null = Invoke-CheckGit $case.Repository 'reset', '-q', '--hard', 'HEAD~1'
    Remove-Hold 'Core'
    $null = Wait-Session $first
    Assert-Answer (Wait-Session $second) 0 "Suites on $later", 'Core   PASSED'
    Assert-Runs 'Core', 'Core'
}

Add-Case 29 'A request file that nobody holds: it goes, and its suites do not run' {
    $null = Invoke-Session 'Hap'
    $commit = Invoke-CheckGit $case.Repository 'rev-parse', 'HEAD'
    $dead = [pscustomobject]@{ Format = 1; Sdk = '1.0.0-check'; Commit = $commit; Suites = @('UI'); AskedAtTicks = [DateTime]::UtcNow.Ticks }
    [IO.File]::WriteAllText("$($case.Suites)\waiting\2026-01-01_10-00-00-000-1234.json", (ConvertTo-Json $dead))
    Assert-Answer (Invoke-Session 'Core') 0 'Core   PASSED'
    Assert-Runs 'Hap', 'Core'
    Assert-True ((Get-RequestCount) -eq 0) 'the dead request is still there'
}

Add-Case 30 'Results and logs older than 7 days go, and only these' {
    $old = [DateTime]::Now.AddDays(-8).ToString('yyyy-MM-dd_HH-mm-ss')
    $young = [DateTime]::Now.AddDays(-6).ToString('yyyy-MM-dd_HH-mm-ss')
    foreach ($name in "$old-abc1234", "$old-123-abc1234", "$old-notes", "$young-abc1234") {
        $null = [IO.Directory]::CreateDirectory("$($case.Suites)\logs\$name")
        [IO.File]::WriteAllText("$($case.Suites)\logs\$name\Core.log", '')
    }
    $null = [IO.Directory]::CreateDirectory("$($case.Suites)\results")
    foreach ($name in "$old-123-abc1234-Core.json", "$old-123-abc1234-UI.tmp", "$old-notes.json") { [IO.File]::WriteAllText("$($case.Suites)\results\$name", '') }
    Assert-Answer (Invoke-Session 'Core') 0 'Core   PASSED'
    $kept = @(Get-ChildItem "$($case.Suites)\logs", "$($case.Suites)\results" | Where-Object { $_.Name -match 'abc1234|notes' } | ForEach-Object { $_.Name } | Sort-Object)
    Assert-True (($kept -join ', ') -eq ((@("$old-notes", "$old-notes.json", "$young-abc1234") | Sort-Object) -join ', ')) "kept: $($kept -join ', ')"
}

# Many results of unknown commits make the first look long. The green result comes during that look.
Add-Case 31 'A run ends between the look and the lock: no run, and no red text for an unknown commit' {
    $null = Invoke-Session 'Core'
    $path = (Get-ChildItem "$($case.Suites)\results" -Filter '*.json').FullName
    $text = [IO.File]::ReadAllText($path)
    $commit = Invoke-CheckGit $case.Repository 'rev-parse', 'HEAD'
    [IO.File]::Move($path, "$($case.Folder)\green")
    foreach ($number in 1..150) { [IO.File]::WriteAllText("$($case.Suites)\results\unknown$number.json", $text.Replace($commit, $number.ToString('x40'))) }

    $lock = [IO.File]::Open("$($case.Suites)\run.lock", 'OpenOrCreate', 'ReadWrite', 'None')
    try {
        $session = Start-Session 'Core'
        Wait-Requests 1
        Start-Sleep -Milliseconds 700
        [IO.File]::Move("$($case.Folder)\green", $path)
    }
    finally { $lock.Dispose() }
    $answer = Wait-Session $session
    Assert-Answer $answer 0 'Core   PASSED'
    Assert-True ($answer.Errors.Trim() -eq '') "red text: $($answer.Errors)"
    Assert-Runs 'Core'
}

Add-Case 32 'The limit of the search ends: the red result with the limit' {
    $script = "$($case.Repository)\build\run-suites.ps1"
    $text = [IO.File]::ReadAllText($script)
    $changed = $text -replace '(?m)^\$searchMinutes = \d+', '$searchMinutes = 0'
    Assert-True ($changed -cne $text) 'the limit of the search is not in run-suites.ps1'
    [IO.File]::WriteAllText($script, $changed)

    $null = Add-TestCommit 'Core' $failsNotYet
    $null = Invoke-Session 'Core'
    $null = Add-TestCommit 'Core' $fails
    Assert-Cause (Invoke-Session 'Core') 'Fails' 'Not searched: the limit of 0 minutes ended the search'
    Assert-TreeIsBack
}

function New-Pool {
    $state = [Management.Automation.Runspaces.InitialSessionState]::CreateDefault()
    foreach ($function in Get-ChildItem Function: | Where-Object { $_.ScriptBlock.File -eq $PSCommandPath }) {
        $state.Commands.Add((New-Object Management.Automation.Runspaces.SessionStateFunctionEntry $function.Name, $function.Definition))
    }
    foreach ($name in 'ErrorActionPreference', 'root', 'template', 'projectOfSuite', 'passes', 'fails', 'failsNotYet', 'secondsToWait') {
        $state.Variables.Add((New-Object Management.Automation.Runspaces.SessionStateVariableEntry $name, (Get-Variable $name -ValueOnly), ''))
    }
    $pool = [RunspaceFactory]::CreateRunspacePool(1, $caseCount, $state, $Host)
    $pool.Open()
    $pool
}

function Start-Case($Case, $Pool) {
    $shell = [PowerShell]::Create()
    $shell.RunspacePool = $Pool
    $null = $shell.AddScript("`$case = New-Case $($Case.Number)`n$($Case.Body)")
    [pscustomobject]@{ Case = $Case; Shell = $shell; Call = $shell.BeginInvoke() }
}

# Gives the fault of a case, else nothing.
function Get-Fault($Started) {
    if (-not $Started.Call.AsyncWaitHandle.WaitOne($secondsOfCase * 1000)) { return "the case did not end in $secondsOfCase s" }
    try { $null = $Started.Shell.EndInvoke($Started.Call) }
    catch { return ($_.Exception.GetBaseException().Message -replace '\s+', ' ').Trim() }
}

function Stop-ProcessesOfCheck {
    $ids = @(Get-CimInstance Win32_Process | Where-Object { $_.ProcessId -ne $PID -and "$($_.ExecutablePath) $($_.CommandLine)".Contains("$root\") } |
        ForEach-Object { $_.ProcessId })
    if ($ids.Count -eq 0) { return }
    Stop-Process -Id $ids -Force -ErrorAction SilentlyContinue
    Wait-Process -Id $ids -Timeout 20 -ErrorAction SilentlyContinue
}

function Remove-Root {
    if ($root -notmatch ('^' + [regex]::Escape($temp) + '\\cmix-check-run-suites-[0-9a-f]{32}$')) { throw "$root is not the folder of this check." }
    foreach ($attempt in 1..5) {
        if (-not (Test-Path -LiteralPath $root)) { return }
        Remove-Item -LiteralPath $root -Recurse -Force -ErrorAction SilentlyContinue
        Start-Sleep -Milliseconds 300
    }
    if (Test-Path -LiteralPath $root) { "NOT REMOVED: $root" }
}

# The long path: TEMP can be a short one, and run-suites.ps1 compares paths with those of the processes.
$temp = [IO.Path]::GetFullPath($env:TEMP).TrimEnd('\')
$root = "$temp\cmix-check-run-suites-$([Guid]::NewGuid().ToString('N'))"
$template = "$root\template"
$pathOfSession = $env:PATH
$exitCode = 0
$started = @()
$watch = [Diagnostics.Stopwatch]::StartNew()
$null = [IO.Directory]::CreateDirectory("$root\bin")
try {
    Add-Type -TypeDefinition $falseDotnet -OutputAssembly "$root\bin\dotnet.exe" -OutputType ConsoleApplication -ReferencedAssemblies System.Core
    $env:PATH = "$root\bin;$env:PATH"
    New-Template $template

    $pool = New-Pool
    $slowFirst = @($cases.Values | Where-Object { $slowCases -contains $_.Number }) + @($cases.Values | Where-Object { $slowCases -notcontains $_.Number })
    $started = @($slowFirst | ForEach-Object { Start-Case $_ $pool })
    foreach ($one in $started | Sort-Object { $_.Case.Number }) {
        $fault = Get-Fault $one
        if ($fault) { "case $($one.Case.Number)  FAILED  $fault"; $exitCode = 1 }
        else { "case $($one.Case.Number)  OK  $($one.Case.Text)" }
    }
    "$($cases.Count) cases in $([int]$watch.Elapsed.TotalSeconds) s"
}
finally {
    $env:PATH = $pathOfSession
    Stop-ProcessesOfCheck
    foreach ($one in $started) { $null = $one.Shell.BeginStop($null, $null) }
    Remove-Root
}
exit $exitCode
