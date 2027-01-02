# SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
# SPDX-License-Identifier: LGPL-3.0-or-later

# Runs full test suites on the last commit, in a git worktree of their own. It changes nothing in the checkout.
# Sessions that ask at the same time share one run and its results. The process that holds run.lock is the only one that runs.
# For a test that fails two times, the run also searches the commit that broke it.

[CmdletBinding(PositionalBinding = $false)]
param(
    [string[]]$Suites,
    [string]$Folder = 'D:\scratch\CMiX\suites'
)

$ErrorActionPreference = 'Stop'

# The number of test hosts that run at the same time.
$hostCount = 4

# With more failed tests in one run, none runs again.
$againLimit = 20

# The limits of one run for its searches of the commits that broke a test.
$searchLimit = 3
$searchMinutes = 10

# Raise it when a result of an older script must not answer any more.
$formatNumber = 1

# Results and logs older than this go at the start of a run.
$daysToKeep = 7

$sharingViolation = 0x80070020

$repository = Split-Path $PSScriptRoot -Parent
$usage = @'
Give the suites, one or more of Foundation, Core, UI, Studio, Hap:
  build/run-suites.ps1 -Suites Core,Studio
'@

$projectOfSuite = [ordered]@{
    Foundation = 'CMiX.Foundation.Tests'
    Core       = 'CMiX.Core.Tests'
    UI         = 'CMiX.UI.Tests'
    Studio     = 'CMiX.Studio.Avalonia.Tests'
    Hap        = 'CMiX.Hap\CMiX.Hap.Tests'
}

$views = 'CMiX.Studio.Avalonia.Tests.Views.'
$filterCards = '.ReusedCardTests.Scroll_ALongListOfEachFilter_ShowsUsedCardsAsNewOnes'
$cardTests = 'ReusedCardTests', 'KeptCardTests', 'PanelInspectorCardsTests', 'PanelInspectorInsetTests'
$noCardTests = ($cardTests | ForEach-Object { "FullyQualifiedName!~.$_." }) -join '&'

$cleanupFailure = '^\[Test \w+ Cleanup Failure \('
$errorLineOfResult = '^\[xUnit\.net [\d:.]+\] (.+ \[FAIL\]$|\[Test \w+ Cleanup Failure \()'
$noTestRan = 'no test ran'

function New-Part([string]$Suite, [string]$Name, [string]$Filter) {
    [pscustomobject]@{ Suite = $Suite; Name = $Name; Filter = $Filter }
}

# The slow parts are first. The last part of a group is "not the others", so each new test is in one part.
$parts = @(
    New-Part Studio 'Studio-Views' "FullyQualifiedName~$views&FullyQualifiedName!~${views}Shell.&$noCardTests"
    New-Part Studio 'Studio-Rest' "FullyQualifiedName!~$views&$noCardTests"
    New-Part Studio 'Studio-ViewsShell' "FullyQualifiedName~${views}Shell.&$noCardTests"
    New-Part Studio 'Studio-Kept' 'FullyQualifiedName~.KeptCardTests.'
    New-Part Studio 'Studio-Filters1' "FullyQualifiedName~$filterCards&(DisplayName~part: 0|DisplayName~part: 1|DisplayName~part: 2)"
    New-Part Studio 'Studio-Filters2' "FullyQualifiedName~$filterCards&DisplayName!~part: 0&DisplayName!~part: 1&DisplayName!~part: 2"
    New-Part Studio 'Studio-Inspector' 'FullyQualifiedName~.PanelInspectorCardsTests.|FullyQualifiedName~.PanelInspectorInsetTests.'
    New-Part Studio 'Studio-Reused' "FullyQualifiedName~.ReusedCardTests.&FullyQualifiedName!~$filterCards"
    New-Part Core 'Core'
    New-Part UI 'UI'
    New-Part Foundation 'Foundation'
    New-Part Hap 'Hap'
)

function Invoke-Git([string]$WorkingFolder, [string[]]$Arguments) {
    $lines = & git -C $WorkingFolder -c core.quotepath=off -c core.safecrlf=false $Arguments
    if ($LASTEXITCODE -ne 0) { throw "git $Arguments failed in $WorkingFolder." }
    $lines
}

function Get-ShortCommit([string]$Commit) {
    Invoke-Git $repository 'rev-parse', '--short', $Commit
}

function Get-Subject([string]$Commit) {
    [string](Invoke-Git $repository 'log', '-1', '--format=%s', $Commit)
}

# Gives the number of commits that the second commit holds and the first one does not.
function Get-Distance([string]$From, [string]$To) {
    [int](Invoke-Git $repository 'rev-list', '--count', "$From..$To")
}

function Get-AskedSuites {
    $names = @($Suites -split ',' | ForEach-Object { $_.Trim() } | Where-Object { $_ })
    if ($names.Count -eq 0) { throw $usage }
    foreach ($name in $names) {
        if ($projectOfSuite.Keys -notcontains $name) { throw "$name is not a suite.`n$usage" }
    }
    $projectOfSuite.Keys | Where-Object { $names -contains $_ }
}

function Get-OpenFiles {
    Invoke-Git $repository 'status', '--porcelain', '--no-renames' | ForEach-Object { $_.Substring(3).Trim('"') }
}

function Get-Sdk {
    Push-Location -LiteralPath $repository
    try { $version = & dotnet --version }
    finally { Pop-Location }
    if ($LASTEXITCODE -ne 0) { throw 'dotnet --version failed.' }
    $version
}

# A commit holds itself and each commit before it. The answers of git stay in memory.
function Test-Holds([string]$Commit, [string]$Earlier) {
    if ($Commit -eq $Earlier) { return $true }
    $key = "$Commit $Earlier"
    if (-not $holdsOfCommits.ContainsKey($key)) {
        # With Stop, PowerShell 5.1 makes an error of each hidden line of git.
        $ErrorActionPreference = 'Continue'
        & git -C $repository merge-base --is-ancestor $Earlier $Commit 2>$null

        # 1 is no, and 128 is an unknown commit.
        if (0, 1, 128 -notcontains $LASTEXITCODE) { throw "git merge-base ended with exit code $LASTEXITCODE." }
        $holdsOfCommits[$key] = $LASTEXITCODE -eq 0
    }
    $holdsOfCommits[$key]
}

function Get-Stamp([DateTime]$Time) {
    $Time.ToString('yyyy-MM-dd_HH-mm-ss-fff', [Globalization.CultureInfo]::InvariantCulture)
}

function Write-Json([string]$Path, $Value) {
    [IO.File]::WriteAllText($Path, (ConvertTo-Json $Value -Depth 5))
}

# Gives nothing for a file that is empty, half written or gone.
function Read-Json([string]$Path) {
    try {
        $stream = [IO.File]::Open($Path, 'Open', 'Read', 'ReadWrite, Delete')
        try { $text = (New-Object IO.StreamReader $stream).ReadToEnd() }
        finally { $stream.Dispose() }
        if ($text.Trim()) { ConvertFrom-Json $text }
    }
    catch { Write-Verbose "$Path is not read: $_" }
}

function New-Request([string]$Commit, [string[]]$Names) {
    [pscustomobject]@{
        Format       = $formatNumber
        Sdk          = Get-Sdk
        Commit       = $Commit
        Suites       = $Names
        AskedAtTicks = [DateTime]::UtcNow.Ticks
    }
}

# The system removes the file when the stream closes, also when the process is killed.
function Open-RequestFile($Request) {
    $path = Join-Path $waitingFolder "$(Get-Stamp (Get-Date))-$PID.json"
    # With texts for these values, PowerShell takes the constructor that has a bool at the end.
    $stream = New-Object IO.FileStream $path, ([IO.FileMode]::CreateNew), ([IO.FileAccess]::Write), ([IO.FileShare]'Read, Delete'), 4096, ([IO.FileOptions]::DeleteOnClose)
    $bytes = [Text.Encoding]::UTF8.GetBytes((ConvertTo-Json $Request))
    $stream.Write($bytes, 0, $bytes.Length)
    $stream.Flush()
    $stream
}

function Test-IsSharingViolation($ErrorRecord) {
    $ErrorRecord.Exception.GetBaseException().HResult -eq $sharingViolation
}

# A live request is open for writing. After a power cut a file can stay that nobody holds.
function Test-IsLive([string]$Path) {
    try { [IO.File]::Open($Path, 'Open', 'Read', 'Read, Delete').Dispose() }
    catch { return Test-IsSharingViolation $_ }
    $false
}

function Get-LiveRequests {
    foreach ($file in [IO.Directory]::GetFiles($waitingFolder)) {
        if ([IO.Path]::GetFileName($file) -notmatch "^$stampPattern-\d+\.json$") { continue }
        if (Test-IsLive $file) { Read-Json $file }
        else { Remove-Item -LiteralPath $file -Force -ErrorAction SilentlyContinue }
    }
}

# A result does not change after its move, so each file is read one time.
function Read-NewResults {
    foreach ($file in [IO.Directory]::GetFiles($resultsFolder, '*.json')) {
        if ($resultOfFile.ContainsKey($file)) { continue }
        $result = Read-Json $file
        if ($result) { $resultOfFile[$file] = $result }
    }
}

function Test-Answers($Result, $Request, [string]$Suite) {
    if ($Result.Format -ne $Request.Format -or $Result.Suite -ne $Suite -or $Result.Sdk -ne $Request.Sdk) { return $false }
    if (-not (Test-Holds $Result.Commit $Request.Commit)) { return $false }
    if ($Result.Passed -and $Result.IsComplete) { return $true }
    $Result.EndedAtTicks -gt $Request.AskedAtTicks
}

# Gives the newest result that answers, for each suite that has one.
function Get-Answers($Request) {
    Read-NewResults
    $newestFirst = @($resultOfFile.Values | Sort-Object EndedAtTicks -Descending)
    foreach ($suite in $Request.Suites) {
        foreach ($result in $newestFirst) {
            if (Test-Answers $result $Request $suite) { $result; break }
        }
    }
}

# Gives nothing when another process holds the lock. Each other error stops the script.
function Open-RunLock {
    try { [IO.File]::Open($lockFile, 'OpenOrCreate', 'ReadWrite', 'None') }
    catch { if (-not (Test-IsSharingViolation $_)) { throw } }
}

# After a reset or a change of branch, the last commit does not hold the commit of the request.
function Get-CommitToTest($Request) {
    $head = Invoke-Git $repository 'rev-parse', 'HEAD'
    if (Test-Holds $head $Request.Commit) { return $head }
    $Request.Commit
}

# Gives the suites without an answer, of each request that a run on this commit can answer.
function Get-SuitesToRun([string]$Commit, $OwnRequest) {
    $names = foreach ($request in @($OwnRequest) + @(Get-LiveRequests)) {
        if ($request.Format -ne $OwnRequest.Format -or $request.Sdk -ne $OwnRequest.Sdk) { continue }
        if (-not (Test-Holds $Commit $request.Commit)) { continue }
        $answered = @(Get-Answers $request | ForEach-Object { $_.Suite })
        $request.Suites | Where-Object { $answered -notcontains $_ }
    }
    $projectOfSuite.Keys | Where-Object { $names -contains $_ }
}

function New-Run([string]$Commit, [string]$Sdk) {
    $shortCommit = Get-ShortCommit $Commit
    [pscustomobject]@{
        Name              = "$(Get-Stamp (Get-Date))-$shortCommit"
        ProcessId         = $PID
        Sdk               = $Sdk
        Commit            = $Commit
        ShortCommit       = $shortCommit
        Subject           = Get-Subject $Commit
        StartedAtTicks    = [DateTime]::UtcNow.Ticks
        SearchEndsAtTicks = 0
    }
}

function Format-LocalTime([long]$Ticks) {
    (New-Object DateTime $Ticks, 'Utc').ToLocalTime().ToString('HH:mm')
}

function Get-WaitLine {
    $run = Read-Json $runFile
    if (-not $run) { return }
    $line = "Waits for the run on $($run.ShortCommit) `"$($run.Subject)`", since $(Format-LocalTime $run.StartedAtTicks)"
    if ($run.SearchEndsAtTicks -gt 0) { $line += ". It searches the commit that broke a test, until about $(Format-LocalTime $run.SearchEndsAtTicks)" }
    $line
}

# The name of a run, of its logs and of its results starts with its time.
function Remove-OldFiles {
    $limit = Get-Stamp (Get-Date).AddDays(-$daysToKeep)
    $logs = Get-ChildItem -LiteralPath $logsFolder -Directory | Where-Object { $_.Name -match "^$stampPattern-[0-9a-f]{4,40}$" }
    $results = Get-ChildItem -LiteralPath $resultsFolder -File |
        Where-Object { $_.Name -match "^$stampPattern-[0-9a-f]{4,40}-($($projectOfSuite.Keys -join '|'))\.(json|tmp)$" }
    @($logs) + @($results) | Where-Object { $_ -and [string]::CompareOrdinal($_.Name, $limit) -lt 0 } |
        Remove-Item -Recurse -Force -ErrorAction SilentlyContinue
}

function Test-IsInTree([string]$Text) {
    $Text.Replace('/', '\') -match ([regex]::Escape($tree) + '(?![^\\"\s])')
}

# Windows uses an id again, so a parent that started after its child is another process.
function Test-HasParent($Process, $ProcessOfId) {
    $parent = $ProcessOfId[$Process.ParentProcessId]
    $parent -and $parent.CreationDate -le $Process.CreationDate
}

function Test-IsLeftover($Process, $ProcessOfId) {
    if (Test-IsInTree $Process.ExecutablePath) { return $true }
    switch ($Process.Name) {
        'dotnet.exe' { return Test-IsInTree $Process.CommandLine }
        'memurai.exe' { return $Process.CommandLine -match '--port"?\s+"?638[01]\b' -and -not (Test-HasParent $Process $ProcessOfId) }
    }
    $false
}

# Stops what a killed run left.
function Stop-Leftovers {
    $processOfId = @{}
    foreach ($process in Get-CimInstance Win32_Process) { $processOfId[$process.ProcessId] = $process }

    $ids = @($processOfId.Values | Where-Object { Test-IsLeftover $_ $processOfId } | ForEach-Object { $_.ProcessId })
    if ($ids.Count -eq 0) { return }
    Stop-Process -Id $ids -Force -ErrorAction SilentlyContinue
    Wait-Process -Id $ids -Timeout 20 -ErrorAction SilentlyContinue
}

function Add-Tree([string]$Commit) {
    if (Test-Path -LiteralPath (Join-Path $tree '.git')) { return }

    # Two times --force: the folder was removed by hand, and git still has it, also with a lock.
    Invoke-Git $repository 'worktree', 'add', '--detach', '--force', '--force', '-q', $tree, $Commit
}

function Assert-TreeOfRepository {
    $commonFolder = 'rev-parse', '--path-format=absolute', '--git-common-dir'
    if ((Invoke-Git $tree $commonFolder) -ne (Invoke-Git $repository $commonFolder)) { throw "$tree belongs to another repository." }
}

function Set-Tree([string]$Commit) {
    foreach ($name in 'index.lock', 'HEAD.lock') {
        $lock = [IO.Path]::Combine($tree, (Invoke-Git $tree 'rev-parse', '--git-path', $name))
        if (Test-Path -LiteralPath $lock) { Remove-Item -LiteralPath $lock -Force }
    }

    # Test-Tree finds a failure of these two.
    & git -C $tree checkout --detach --force -q $Commit
    & git -C $tree clean -fdq
}

function Test-Tree([string]$Commit) {
    (Invoke-Git $tree 'rev-parse', 'HEAD') -eq $Commit -and -not (Invoke-Git $tree 'status', '--porcelain')
}

# Puts the tree on the commit. Gives true only when the tree is that commit.
function Set-ProvedTree([string]$Commit) {
    $null = Set-Tree $Commit
    Test-Tree $Commit
}

function Start-Dotnet([string]$Arguments, [string]$Name) {
    $log = Join-Path $logFolder $Name
    $process = Start-Process dotnet $Arguments -PassThru -NoNewWindow -WorkingDirectory $tree -RedirectStandardOutput "$log.log" -RedirectStandardError "$log.err"

    # Without the handle, PowerShell 5.1 gives no exit code.
    $null = $process.Handle
    $process
}

function Get-Seconds($Process) {
    [int]($Process.ExitTime - $Process.StartTime).TotalSeconds
}

function Write-Time([string]$Name, [int]$Seconds, [string]$Text) {
    [IO.File]::AppendAllText((Join-Path $logFolder 'times.txt'), ("{0,-18} {1,5} s  {2}`r`n" -f $Name, $Seconds, $Text))
}

function Get-BuildErrors([string]$Name) {
    $lines = @([IO.File]::ReadAllLines((Join-Path $logFolder "$Name.log")) | Where-Object { $_.Trim() })
    $errors = @($lines | Where-Object { $_ -match '(^|\s)error( [A-Z]+\d+)?\s*:' })
    if ($errors.Count -eq 0) { $errors = @($lines | Select-Object -Last 3) }
    $errors | ForEach-Object { ($_ -replace '\s+\[[^\]]+\]$', '').Replace("$tree\", '').Trim() } | Select-Object -Unique | Select-Object -First 3
}

# Gives the first errors of the first project that does not build, else nothing.
function Invoke-Build([string[]]$Names) {
    foreach ($suite in $Names) {
        $name = "Build-$suite"
        $process = Start-Dotnet "build `"$tree\$($projectOfSuite[$suite])`" -v q --nologo -nodeReuse:false" $name
        $process.WaitForExit()
        Write-Time $name (Get-Seconds $process) "exit code $($process.ExitCode)"
        if ($process.ExitCode -eq 0) { continue }

        "The build of $($projectOfSuite[$suite]) failed."
        Get-BuildErrors $name
        return
    }
}

function Get-TestArguments($Part) {
    $arguments = "test `"$tree\$($projectOfSuite[$Part.Suite])`" --no-build --nologo -nodeReuse:false" +
        ' --blame-hang --blame-hang-timeout 3m --blame-hang-dump-type none' +
        " --logger `"trx;LogFileName=$($Part.Name).trx`" --results-directory `"$logFolder`""
    if ($Part.Filter) { $arguments += " --filter `"$($Part.Filter)`"" }
    $arguments
}

function Get-TextOfNode($Node, [string[]]$Paths, $Namespaces) {
    foreach ($path in $Paths) {
        $found = $Node.SelectSingleNode($path, $Namespaces)
        if ($found -and $found.InnerText.Trim()) { return ($found.InnerText -replace '\s+', ' ').Trim() }
    }
    'no text'
}

# Alone says how the second run ended: 'not run', 'passed', 'failed', or why it proves nothing.
# Cause is the line of the search, for a test that also failed alone.
function New-TestRow($Result, $TestMethod) {
    [pscustomobject]@{
        Class   = $TestMethod.className
        Method  = $TestMethod.name
        Row     = $Result.testName
        Outcome = $Result.outcome
        Alone   = 'not run'
        Cause   = ''
    }
}

# Reads the result file of one part. Faults are the errors that belong to no test: a host that stopped, a class that failed to clean up.
# xUnit writes a failed cleanup as one more failed result of a test that can be green.
function Read-ResultFile([string]$Path) {
    $document = New-Object Xml.XmlDocument
    $document.Load($Path)
    $namespaces = New-Object Xml.XmlNamespaceManager $document.NameTable
    $namespaces.AddNamespace('t', $document.DocumentElement.NamespaceURI)

    $methodOfId = @{}
    foreach ($test in $document.SelectNodes('//t:UnitTest', $namespaces)) { $methodOfId[$test.id] = $test.TestMethod }

    $rows = New-Object Collections.Generic.List[object]
    $passed = 0
    $skipTexts = @()
    $failedTests = @()
    $cleanupTexts = @()
    foreach ($result in $document.SelectNodes('//t:UnitTestResult', $namespaces)) {
        $text = Get-TextOfNode $result 't:Output/t:ErrorInfo/t:Message', 't:Output/t:StdOut' $namespaces
        if ($result.outcome -eq 'Failed' -and $text -cmatch $cleanupFailure) {
            $cleanupTexts += $text
            continue
        }

        $row = New-TestRow $result $methodOfId[$result.testId]
        $rows.Add($row)
        switch ($result.outcome) {
            'Passed' { $passed++ }
            'NotExecuted' { $skipTexts += $text }
            default { $failedTests += $row }
        }
    }

    # xUnit also writes one error line for each failed test and for each failed cleanup.
    $errors = @($document.SelectNodes("//t:RunInfo[@outcome='Error']", $namespaces) | ForEach-Object { Get-TextOfNode $_ 't:Text' $namespaces })
    [pscustomobject]@{
        Rows         = $rows
        Passed       = $passed
        Skipped      = $skipTexts.Count
        MachineSkips = @($skipTexts | Where-Object { $_ -cnotmatch 'is not set' })
        FailedTests  = $failedTests
        Faults       = @($cleanupTexts | Select-Object -Unique) + @($errors | Where-Object { $_ -cnotmatch $errorLineOfResult })
    }
}

function New-EmptyResult([string]$Fault) {
    [pscustomobject]@{ Rows = @(); Passed = 0; Skipped = 0; MachineSkips = @(); FailedTests = @(); Faults = @($Fault) }
}

function Read-Part([string]$Path, [int]$ExitCode) {
    if (-not (Test-Path -LiteralPath $Path)) { return New-EmptyResult "no result file, exit code $ExitCode" }
    try { $result = Read-ResultFile $Path }
    catch { return New-EmptyResult "the result file cannot be read: $($_.Exception.Message)" }

    if ($result.FailedTests.Count -gt 0 -or $result.Faults.Count -gt 0) { return $result }
    $hasNoTest = $result.Passed + $result.Skipped -eq 0
    if ($hasNoTest -and $ExitCode -eq 0) { $result.Faults = @($noTestRan) }
    elseif ($hasNoTest) { $result.Faults = @("$noTestRan, exit code $ExitCode") }
    elseif ($ExitCode -ne 0) { $result.Faults = @("exit code $ExitCode") }
    $result
}

# Gives the tests that ran when the host stopped. Only the error stream names them.
function Get-RunningTests([string]$Path) {
    $match = [regex]::Match([IO.File]::ReadAllText($Path), 'tests? running when the crash occurred:\s+((?:\S.*(?:\n|$))+)')
    if ($match.Success) { "the host stopped in $(($match.Groups[1].Value.Trim() -split '\r?\n') -join ', ')" }
}

function Format-Fault([string]$Text) {
    $line = $Text.Replace("$tree\", '')
    if ($line.Length -le 200) { return $line }
    $line.Substring(0, 200) + '...'
}

function Complete-Part($Part, $Process) {
    $log = Join-Path $logFolder $Part.Name
    $result = Read-Part "$log.trx" $Process.ExitCode
    $faults = @(Get-RunningTests "$log.err") + @($result.Faults | ForEach-Object { Format-Fault $_ })
    $result.Faults = @($faults | ForEach-Object { "$($Part.Name): $_" })
    $result | Add-Member Suite $Part.Suite

    $counts = "$($result.Passed) passed, $($result.FailedTests.Count) failed, $($result.Skipped) skipped, $($result.Faults.Count) faults"
    Write-Time $Part.Name (Get-Seconds $Process) $counts
    $result
}

function Invoke-Parts($PartsToRun) {
    $waiting = New-Object Collections.Queue (, @($PartsToRun))
    $running = @()
    while ($waiting.Count -gt 0 -or $running.Count -gt 0) {
        while ($waiting.Count -gt 0 -and $running.Count -lt $hostCount) {
            $part = $waiting.Dequeue()
            $running += [pscustomobject]@{ Part = $part; Process = Start-Dotnet (Get-TestArguments $part) $part.Name }
        }

        Start-Sleep -Milliseconds 500
        $ended = @($running | Where-Object { $_.Process.HasExited })
        $running = @($running | Where-Object { $ended -notcontains $_ })
        foreach ($run in $ended) { Complete-Part $run.Part $run.Process }
    }
}

function Get-FullName($Test) {
    "$($Test.Class).$($Test.Method)"
}

# Rows are all the rows of the suite. The rows of one method can be in two parts.
function Get-FailedMethods($Results) {
    foreach ($suite in $Results | Group-Object Suite) {
        $rows = @($suite.Group | ForEach-Object { $_.Rows })
        $methods = $suite.Group | ForEach-Object { $_.FailedTests } | Group-Object { Get-FullName $_ } -CaseSensitive
        foreach ($method in $methods) {
            [pscustomobject]@{ Suite = $suite.Name; Name = $method.Name; FailedTests = $method.Group; Rows = $rows }
        }
    }
}

# Equals and not -ceq: -ceq ignores some characters.
function Get-RowCount($Rows, $Test) {
    @($Rows | Where-Object {
        [string]::Equals($_.Row, $Test.Row) -and [string]::Equals($_.Method, $Test.Method) -and [string]::Equals($_.Class, $Test.Class)
    }).Count
}

function Get-EndAlone($Method, $Second) {
    if ($Second.FailedTests.Count -gt 0) { return 'failed' }
    if ($Second.Faults.Count -gt 0) { return $Second.Faults[0] }
    if ($Second.Skipped -gt 0) { return 'skipped' }

    # xUnit cuts a long name, so two rows can have the same one. Then each of them must be there.
    foreach ($test in $Method.FailedTests) {
        if ((Get-RowCount $Second.Rows $test) -lt (Get-RowCount $Method.Rows $test)) { return 'the failed row did not run' }
    }
    'passed'
}

# Runs each failed test one more time, alone, on the same build.
function Invoke-FailedTests($Results) {
    $methods = @(Get-FailedMethods $Results)
    if ($methods.Count -eq 0 -or $methods.Count -gt $againLimit) { return }

    Stop-Leftovers
    $number = 0
    foreach ($method in $methods) {
        $number++
        $second = Invoke-Parts (New-Part $method.Suite "$($method.Suite)-Again$number" "FullyQualifiedName=$($method.Name)")
        $end = Get-EndAlone $method $second
        foreach ($test in $method.FailedTests) { $test.Alone = $end }
    }
}

# Gives the green results of a suite on earlier commits, the nearest commit first.
function Get-EarlierGreens($Run, [string]$Suite) {
    $resultOfFile.Values | Where-Object {
        $_.Format -eq $formatNumber -and $_.Suite -eq $Suite -and $_.Sdk -eq $Run.Sdk -and $_.Passed -and $_.IsComplete -and
        $_.Commit -ne $Run.Commit -and (Test-Holds $Run.Commit $_.Commit)
    } | ForEach-Object {
        [pscustomobject]@{
            Commit        = $_.Commit
            UnstableNames = @($_.UnstableTests | ForEach-Object { Get-FullName $_ })
            Distance      = Get-Distance $_.Commit $Run.Commit
        }
    } | Sort-Object Distance
}

# A search of one method. It tests Red, then Start, then the commits between. Bad and Goods are the commits it tested.
function New-Search($Run, $Method, [string]$Start) {
    [pscustomobject]@{
        Suite       = $Method.Suite
        Name        = $Method.Name
        FailedTests = $Method.FailedTests
        Red         = $Run.Commit
        Start       = $Start
        Bad         = ''
        Goods       = @()
        HasPassed   = $false
        Answer      = ''
    }
}

function Set-Cause($Method, [string]$Text) {
    foreach ($test in $Method.FailedTests) { $test.Cause = $Text }
}

function Select-Open($Searches) {
    $Searches | Where-Object { -not $_.FailedTests[0].Cause }
}

# Gives a search for each method that has an earlier green result.
function Get-Searches($Run, $Methods) {
    foreach ($suite in $Methods | Group-Object Suite) {
        $greens = @(Get-EarlierGreens $Run $suite.Name)
        foreach ($method in $suite.Group) {
            $start = $greens | Where-Object { $_.UnstableNames -cnotcontains $method.Name } | Select-Object -First 1
            if ($start) { New-Search $Run $method $start.Commit }
            else { Set-Cause $method 'No green result before this one' }
        }
    }
}

# Searches with the same key test the same commit next, so they share its build.
function Get-SearchKey($Search) {
    "$($Search.Suite) $($Search.Start) $($Search.Bad) $($Search.Goods)"
}

# git knows the merges, so it gives the commit in the middle.
function Get-NextCommit($Search) {
    if (-not $Search.Bad) { return $Search.Red }
    if ($Search.Goods.Count -eq 0) { return $Search.Start }
    Invoke-Git $repository (@('rev-list', '--bisect', $Search.Bad, '--not') + $Search.Goods)
}

# Gives 'bad', 'good', or why the commit does not answer. A row that is not there is good.
function Get-AnswerOfRows($Search, $Result, [string[]]$Faults) {
    foreach ($test in $Search.FailedTests) {
        if ((Get-RowCount $Result.FailedTests $test) -gt 0) { return 'bad' }
    }
    if ($Faults.Count -gt 0) { return "gives no answer: $($Faults[0])" }

    $skippedRows = @($Result.Rows | Where-Object { $_.Outcome -eq 'NotExecuted' })
    foreach ($test in $Search.FailedTests) {
        if ((Get-RowCount $skippedRows $test) -gt 0) { return 'skips the test' }
    }
    foreach ($test in $Search.FailedTests) {
        if ((Get-RowCount $Result.Rows $test) -gt 0) { $Search.HasPassed = $true }
    }
    'good'
}

# Runs the tests of a group on one commit, and sets the answer of each.
function Set-Answers($Group, [string]$Commit) {
    # The functions below see this folder, so the logs of the run stay.
    $logFolder = Join-Path $logFolder "Search-$(Get-Stamp (Get-Date))-$(Get-ShortCommit $Commit)"
    $null = [IO.Directory]::CreateDirectory($logFolder)

    $suite = $Group[0].Suite
    Stop-Leftovers
    if (-not (Set-ProvedTree $Commit)) {
        foreach ($search in $Group) { $search.Answer = 'is not what the copy holds' }
        return
    }
    if (@(Invoke-Build $suite).Count -gt 0) {
        foreach ($search in $Group) { $search.Answer = 'does not build' }
        return
    }

    $part = New-Part $suite "$suite-Search" (($Group | ForEach-Object { "FullyQualifiedName=$($_.Name)" }) -join '|')
    $result = Invoke-Parts $part
    $faults = @($result.Faults | Where-Object { $_ -cne "$($part.Name): $noTestRan" })
    foreach ($search in $Group) { $search.Answer = Get-AnswerOfRows $search $result $faults }
}

# The fault is between the two commits also when the good one is on another branch.
function Format-Between($Search, [string]$Reason) {
    $good = $Search.Goods | Sort-Object { Get-Distance $_ $Search.Bad } | Select-Object -First 1
    "broken between $(Get-ShortCommit $good) and $(Get-ShortCommit $Search.Bad): $Reason"
}

# Gives the line for a search that cannot go on.
function Format-End($Search, [string]$Reason) {
    if ($Search.Goods.Count -gt 0) { return Format-Between $Search $Reason }
    "Not searched: $Reason"
}

function Format-FoundCommit($Search) {
    $commit = "$(Get-ShortCommit $Search.Bad) `"$(Get-Subject $Search.Bad)`""
    if ($Search.HasPassed) { return "broken by $commit" }
    "Red since its first commit $commit"
}

# Takes the answer of the commit into the search. Sets the cause when the search is at its end.
function Update-Search($Search, [string]$Commit) {
    if ('good', 'bad' -cnotcontains $Search.Answer) {
        return Set-Cause $Search (Format-End $Search "$(Get-ShortCommit $Commit) $($Search.Answer)")
    }
    if (-not $Search.Bad -and $Search.Answer -ceq 'good') {
        return Set-Cause $Search "Not searched: not stable alone, it does not fail at the red end $(Get-ShortCommit $Commit)"
    }
    if ($Search.Bad -and $Search.Goods.Count -eq 0 -and $Search.Answer -ceq 'bad') {
        return Set-Cause $Search "Not searched: not stable alone, it fails at the green end $(Get-ShortCommit $Commit)"
    }

    if ($Search.Answer -ceq 'bad') { $Search.Bad = $Commit }
    else { $Search.Goods += $Commit }
    if ($Search.Goods.Count -eq 0) { return }

    $suspects = @(Invoke-Git $repository (@('rev-list', $Search.Bad, '--not') + $Search.Goods))
    if ($suspects.Count -eq 1) { Set-Cause $Search (Format-FoundCommit $Search) }
}

# The first search of a group leads. One with another answer waits for the next group, and keeps what it knows.
function Invoke-Searches($Searches, [long]$EndsAtTicks) {
    $number = 0
    while ($true) {
        $open = @(Select-Open $Searches)
        if ($open.Count -eq 0) { return }

        $number++
        if ($number -gt $searchLimit) {
            foreach ($search in $open) { Set-Cause $search "Not searched: $searchLimit searches in one run at most" }
            return
        }

        $group = $open
        while ($group.Count -gt 0) {
            $key = Get-SearchKey $group[0]
            $group = @($group | Where-Object { (Get-SearchKey $_) -ceq $key })
            if ([DateTime]::UtcNow.Ticks -ge $EndsAtTicks) {
                foreach ($search in Select-Open $Searches) { Set-Cause $search (Format-End $search "the limit of $searchMinutes minutes ended the search") }
                return
            }

            $commit = Get-NextCommit $group[0]
            Set-Answers $group $commit
            $answerOfFirst = $group[0].Answer
            $isEnd = $group[0].Goods.Count -eq 0
            foreach ($search in $group) {
                # Another test of the group can be why this one has no answer.
                $waits = 'good', 'bad' -cnotcontains $search.Answer -and $search.Answer -cne $answerOfFirst
                if (-not $waits) { Update-Search $search $commit }
            }

            # At the two ends the first one can leave, and then the others go on.
            $group = @(Select-Open $group | Where-Object { $isEnd -or $_.Answer -ceq $answerOfFirst })
        }
    }
}

# Sets the cause of each method. An error of the search becomes the cause, so no red result is lost.
function Set-Causes($Run, $Methods) {
    try {
        $searches = @(Get-Searches $Run $Methods)
        if ($searches.Count -eq 0) { return }

        "Searches the commit that broke a test, $searchMinutes minutes at most"
        $Run.SearchEndsAtTicks = [DateTime]::UtcNow.AddMinutes($searchMinutes).Ticks
        Write-Json $runFile $Run
        Invoke-Searches $searches $Run.SearchEndsAtTicks
    }
    catch {
        $cause = "Not searched: $(Format-Fault "$_")"
        foreach ($method in Select-Open $Methods) { Set-Cause $method $cause }
    }
}

# Puts the tree back after the search. Gives a fault when that is not proved.
function Restore-Tree([string]$Commit) {
    $fault = 'After the search, the copy is not the commit of the run'
    try {
        Stop-Leftovers
        if (-not (Set-ProvedTree $Commit)) { $fault }
    }
    catch { "${fault}: $(Format-Fault "$_")" }
}

# Writes the result of one suite. The move shows the file to the readers when it is whole.
function Write-Result($Run, [string]$Suite, [string]$Word, [string[]]$Lines, [object[]]$FailedTests = @(), [object[]]$UnstableTests = @()) {
    $path = Join-Path $resultsFolder "$($Run.Name)-$Suite"
    Write-Json "$path.tmp" ([pscustomobject]@{
        Format         = $formatNumber
        Suite          = $Suite
        Sdk            = $Run.Sdk
        Commit         = $Run.Commit
        Subject        = $Run.Subject
        StartedAtTicks = $Run.StartedAtTicks
        EndedAtTicks   = [DateTime]::UtcNow.Ticks
        Passed         = $Word -cne 'FAILED'
        IsComplete     = $Word -ceq 'PASSED'
        Word           = $Word
        Lines          = $Lines
        FailedTests    = $FailedTests
        UnstableTests  = $UnstableTests
    })
    [IO.File]::Move("$path.tmp", "$path.json")
}

function Get-TestName($Test) {
    "$($Test.Class.Split('.')[-1]).$($Test.Method)"
}

function Get-FailedLines($FailedTests) {
    foreach ($method in $FailedTests | Group-Object { Get-FullName $_ } -CaseSensitive) {
        $test = $method.Group[0]
        $name = Get-TestName $test
        if ('failed', 'not run' -ccontains $test.Alone) { $name }
        else { "$name, alone: $($test.Alone)" }
        if ($test.Cause) { $test.Cause }
    }
    if (@($FailedTests | Where-Object { $_.Alone -ceq 'not run' }).Count -gt 0) { "None ran again: more than $againLimit failed tests in the run" }
}

function Get-UnstableLine($UnstableTests) {
    if ($UnstableTests.Count -eq 0) { return }
    $names = $UnstableTests | ForEach-Object { Get-TestName $_ } | Select-Object -Unique
    "$($UnstableTests.Count) UNSTABLE: $($names -join ', ')"
}

function Get-SkipLines([string[]]$Texts) {
    $Texts | Group-Object | ForEach-Object { "$($_.Count) skipped: $($_.Name)" }
}

function Write-SuiteResult($Run, [string]$Suite, $Results) {
    $tests = @($Results | ForEach-Object { $_.FailedTests })
    $failedTests = @($tests | Where-Object { $_.Alone -cne 'passed' })
    $unstableTests = @($tests | Where-Object { $_.Alone -ceq 'passed' })

    $failures = @(Get-FailedLines $failedTests) + @($Results | ForEach-Object { $_.Faults })
    $skipLines = @(Get-SkipLines @($Results | ForEach-Object { $_.MachineSkips }))
    $unstableLine = @(Get-UnstableLine $unstableTests)
    if ($failures.Count -gt 0) { return Write-Result $Run $Suite 'FAILED' ($failures + $skipLines + $unstableLine) $failedTests $unstableTests }
    if ($skipLines.Count -gt 0) { return Write-Result $Run $Suite 'NOT COMPLETE' ($skipLines + $unstableLine) $failedTests $unstableTests }

    $counts = @("$(($Results | Measure-Object Passed -Sum).Sum) passed")
    $skipped = ($Results | Measure-Object Skipped -Sum).Sum
    if ($skipped -gt 0) { $counts += "$skipped skipped" }
    Write-Result $Run $Suite 'PASSED' (($counts + $unstableLine) -join ', ') $failedTests $unstableTests
}

function Write-RedResults($Run, [string[]]$Names, [string[]]$Lines) {
    foreach ($suite in $Names) { Write-Result $Run $suite 'FAILED' $Lines }
}

# Writes the result of each suite. A suite with no failed test does not wait for the other suites.
# A suite with no test to search does not wait for the search.
function Invoke-Suites($Run, [string[]]$Names) {
    Stop-Leftovers
    Add-Tree $Run.Commit
    Assert-TreeOfRepository
    if (-not (Set-ProvedTree $Run.Commit)) { return Write-RedResults $Run $Names 'The copy is not the commit' }

    try {
        $buildErrors = @(Invoke-Build $Names)
        if ($buildErrors.Count -gt 0) { return Write-RedResults $Run $Names $buildErrors }

        $partsToRun = @($parts | Where-Object { $Names -contains $_.Suite })
        $results = New-Object Collections.Generic.List[object]
        $written = New-Object Collections.Generic.List[string]
        Invoke-Parts $partsToRun | ForEach-Object {
            $results.Add($_)
            $suite = $_.Suite
            $ofSuite = @($results | Where-Object { $_.Suite -eq $suite })
            $isEnded = $ofSuite.Count -eq @($partsToRun | Where-Object { $_.Suite -eq $suite }).Count
            if ($isEnded -and @($ofSuite | ForEach-Object { $_.FailedTests }).Count -eq 0) {
                Write-SuiteResult $Run $suite $ofSuite
                $written.Add($suite)
            }
        }

        Invoke-FailedTests $results
        $methods = @(Get-FailedMethods $results | Where-Object { $_.FailedTests[0].Alone -ceq 'failed' })
        $searchedSuites = @($methods | ForEach-Object { $_.Suite } | Select-Object -Unique)
        foreach ($suite in $Names | Where-Object { $written -notcontains $_ -and $searchedSuites -notcontains $_ }) {
            Write-SuiteResult $Run $suite @($results | Where-Object { $_.Suite -eq $suite })
        }
        if ($methods.Count -eq 0) { return }

        Set-Causes $Run $methods
        $treeFaults = @(Restore-Tree $Run.Commit)
        foreach ($suite in $searchedSuites) {
            $ofSuite = @($results | Where-Object { $_.Suite -eq $suite })
            $ofSuite[0].Faults += $treeFaults
            Write-SuiteResult $Run $suite $ofSuite
        }
    }
    finally { Stop-Leftovers }
}

function Format-Suite($Result, [int]$Width) {
    $indent = ' ' * $Width
    "$($Result.Suite.PadRight($Width))$($Result.Word)  $($Result.Lines[0])"
    $Result.Lines | Select-Object -Skip 1 | ForEach-Object { "$indent$_" }
}

# Two suites can have their results from two commits.
function Format-Answers($Answers, [int]$Width) {
    foreach ($group in $Answers | Group-Object Commit) {
        "Suites on $(Get-ShortCommit $group.Name) `"$($group.Group[0].Subject)`""
        foreach ($result in $group.Group) { Format-Suite $result $Width }
    }
}

# A variable of the session must not change the result. Gives the removed variables.
function Remove-CmixVariables {
    $variables = @(Get-ChildItem Env: | Where-Object { $_.Name -like 'CMIX_*' })
    foreach ($variable in $variables) { [Environment]::SetEnvironmentVariable($variable.Name, $null) }
    $variables
}

$stampPattern = '\d{4}-\d\d-\d\d_\d\d-\d\d-\d\d(-\d{3})?'
$holdsOfCommits = @{}
$resultOfFile = @{}
$exitCode = 0
$requestStream = $null
$consoleEncoding = [Console]::OutputEncoding
$cmixVariables = @(Remove-CmixVariables)
try {
    # git and dotnet write UTF-8.
    [Console]::OutputEncoding = New-Object Text.UTF8Encoding $false

    $names = @(Get-AskedSuites)
    $request = New-Request (Invoke-Git $repository 'rev-parse', 'HEAD') $names
    $openFiles = @(Get-OpenFiles)

    $root = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Folder).TrimEnd('\')
    $tree = Join-Path $root 'tree'
    $logsFolder = Join-Path $root 'logs'
    $resultsFolder = Join-Path $root 'results'
    $waitingFolder = Join-Path $root 'waiting'
    $lockFile = Join-Path $root 'run.lock'
    $runFile = Join-Path $root 'run.json'
    foreach ($path in $logsFolder, $resultsFolder, $waitingFolder) { $null = [IO.Directory]::CreateDirectory($path) }

    $requestStream = Open-RequestFile $request
    $nextLineAt = [DateTime]::UtcNow
    while ($true) {
        $answers = @(Get-Answers $request)
        if ($answers.Count -eq $names.Count) { break }

        $lock = Open-RunLock
        if (-not $lock) {
            if ([DateTime]::UtcNow -ge $nextLineAt) {
                $line = Get-WaitLine
                if ($line) { $line; $nextLineAt = [DateTime]::UtcNow.AddMinutes(1) }
            }
            Start-Sleep -Seconds 2
            continue
        }

        try {
            # The file still names the run before this one.
            [IO.File]::WriteAllText($runFile, '')

            # A run can end between the look and the lock.
            $answers = @(Get-Answers $request)
            if ($answers.Count -eq $names.Count) { break }

            $run = New-Run (Get-CommitToTest $request) $request.Sdk
            Write-Json $runFile $run
            $suitesToRun = @(Get-SuitesToRun $run.Commit $request)
            "Runs $($suitesToRun -join ', ') on $($run.ShortCommit) `"$($run.Subject)`""

            Remove-OldFiles
            $logFolder = Join-Path $logsFolder $run.Name
            $null = [IO.Directory]::CreateDirectory($logFolder)
            Invoke-Suites $run $suitesToRun

            # Without this stop, a run that does not answer its own request repeats for ever.
            $answers = @(Get-Answers $request)
            if ($answers.Count -ne $names.Count) { throw "The run on $($run.ShortCommit) gave no result for each suite of its own request." }
            break
        }
        finally { $lock.Dispose() }
    }

    Format-Answers $answers (($names | Measure-Object Length -Maximum).Maximum + 3)
    if ($openFiles.Count -gt 0) { "Not tested: $($openFiles -join ', ')" }
    if (@($answers | Where-Object { $_.Word -ne 'PASSED' }).Count -gt 0) { $exitCode = 1 }
}
catch {
    "STOPPED: $_"
    $exitCode = 1
}
finally {
    if ($requestStream) { $requestStream.Dispose() }
    [Console]::OutputEncoding = $consoleEncoding
    foreach ($variable in $cmixVariables) { [Environment]::SetEnvironmentVariable($variable.Name, $variable.Value) }
}
exit $exitCode
