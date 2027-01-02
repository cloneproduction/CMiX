# SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
# SPDX-License-Identifier: LGPL-3.0-or-later

# Runs full test suites on the last commit, in a git worktree of their own. It changes nothing in the checkout.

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
function New-TestRow($Result, $TestMethod) {
    [pscustomobject]@{ Class = $TestMethod.className; Method = $TestMethod.name; Row = $Result.testName; Alone = 'not run' }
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
    if ($result.Passed + $result.Skipped -eq 0) { $result.Faults = @('no test ran') }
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

# Rows are all the rows of the suite. The rows of one method can be in two parts.
function Get-FailedMethods($Results) {
    foreach ($suite in $Results | Group-Object Suite) {
        $rows = @($suite.Group | ForEach-Object { $_.Rows })
        $methods = $suite.Group | ForEach-Object { $_.FailedTests } | Group-Object { "$($_.Class).$($_.Method)" } -CaseSensitive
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

function New-SuiteResult([string]$Suite, [string]$Word, [string[]]$Lines, $FailedTests = @(), $UnstableTests = @()) {
    [pscustomobject]@{ Suite = $Suite; Word = $Word; Lines = $Lines; FailedTests = $FailedTests; UnstableTests = $UnstableTests }
}

function Get-TestName($Test) {
    "$($Test.Class.Split('.')[-1]).$($Test.Method)"
}

function Get-FailedLines($FailedTests) {
    $FailedTests | ForEach-Object {
        $name = Get-TestName $_
        if ('failed', 'not run' -ccontains $_.Alone) { $name }
        else { "$name, alone: $($_.Alone)" }
    } | Select-Object -Unique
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

function Join-Parts([string]$Suite, $Results) {
    $tests = @($Results | ForEach-Object { $_.FailedTests })
    $failedTests = @($tests | Where-Object { $_.Alone -cne 'passed' })
    $unstableTests = @($tests | Where-Object { $_.Alone -ceq 'passed' })

    $failures = @(Get-FailedLines $failedTests) + @($Results | ForEach-Object { $_.Faults })
    $skipLines = @(Get-SkipLines @($Results | ForEach-Object { $_.MachineSkips }))
    $unstableLine = @(Get-UnstableLine $unstableTests)
    if ($failures.Count -gt 0) { return New-SuiteResult $Suite 'FAILED' ($failures + $skipLines + $unstableLine) $failedTests $unstableTests }
    if ($skipLines.Count -gt 0) { return New-SuiteResult $Suite 'NOT COMPLETE' ($skipLines + $unstableLine) $failedTests $unstableTests }

    $counts = @("$(($Results | Measure-Object Passed -Sum).Sum) passed")
    $skipped = ($Results | Measure-Object Skipped -Sum).Sum
    if ($skipped -gt 0) { $counts += "$skipped skipped" }
    New-SuiteResult $Suite 'PASSED' (($counts + $unstableLine) -join ', ') $failedTests $unstableTests
}

function New-RedResults([string[]]$Names, [string[]]$Lines) {
    foreach ($suite in $Names) { New-SuiteResult $suite 'FAILED' $Lines }
}

function Invoke-Suites([string]$Commit, [string[]]$Names) {
    Stop-Leftovers
    Add-Tree $Commit
    Assert-TreeOfRepository
    Set-Tree $Commit
    if (-not (Test-Tree $Commit)) { return New-RedResults $Names 'The copy is not the commit' }

    try {
        $buildErrors = @(Invoke-Build $Names)
        if ($buildErrors.Count -gt 0) { return New-RedResults $Names $buildErrors }

        $results = @(Invoke-Parts ($parts | Where-Object { $Names -contains $_.Suite }))
        Invoke-FailedTests $results
        foreach ($suite in $Names) { Join-Parts $suite @($results | Where-Object { $_.Suite -eq $suite }) }
    }
    finally { Stop-Leftovers }
}

function Format-Suite($Result, [int]$Width) {
    $indent = ' ' * $Width
    "$($Result.Suite.PadRight($Width))$($Result.Word)  $($Result.Lines[0])"
    $Result.Lines | Select-Object -Skip 1 | ForEach-Object { "$indent$_" }
}

# A variable of the session must not change the result. Gives the removed variables.
function Remove-CmixVariables {
    $variables = @(Get-ChildItem Env: | Where-Object { $_.Name -like 'CMIX_*' })
    foreach ($variable in $variables) { [Environment]::SetEnvironmentVariable($variable.Name, $null) }
    $variables
}

$exitCode = 0
$consoleEncoding = [Console]::OutputEncoding
$cmixVariables = @(Remove-CmixVariables)
try {
    # git and dotnet write UTF-8.
    [Console]::OutputEncoding = New-Object Text.UTF8Encoding $false

    $names = @(Get-AskedSuites)
    $commit = Invoke-Git $repository 'rev-parse', 'HEAD'
    $shortCommit = Invoke-Git $repository 'rev-parse', '--short', $commit
    $openFiles = @(Get-OpenFiles)

    $root = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Folder).TrimEnd('\')
    $tree = Join-Path $root 'tree'
    $logFolder = Join-Path $root "logs\$(Get-Date -Format 'yyyy-MM-dd_HH-mm-ss')-$shortCommit"
    $null = [IO.Directory]::CreateDirectory($logFolder)

    "Suites on $shortCommit `"$(Invoke-Git $repository 'log', '-1', '--format=%s', $commit)`""
    $results = @(Invoke-Suites $commit $names)

    $width = ($names | Measure-Object Length -Maximum).Maximum + 3
    foreach ($result in $results) { Format-Suite $result $width }
    if ($openFiles.Count -gt 0) { "Not tested: $($openFiles -join ', ')" }
    if (@($results | Where-Object { $_.Word -ne 'PASSED' }).Count -gt 0) { $exitCode = 1 }
}
catch {
    "STOPPED: $_"
    $exitCode = 1
}
finally {
    [Console]::OutputEncoding = $consoleEncoding
    foreach ($variable in $cmixVariables) { [Environment]::SetEnvironmentVariable($variable.Name, $variable.Value) }
}
exit $exitCode
