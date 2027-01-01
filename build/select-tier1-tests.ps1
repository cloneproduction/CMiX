# SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
# SPDX-License-Identifier: LGPL-3.0-or-later

# Prints the dotnet test lines for the files of one step or of one commit. It runs no test and changes nothing.

[CmdletBinding(PositionalBinding = $false)]
param(
    [string[]]$Files,
    [string]$Commit
)

$ErrorActionPreference = 'Stop'

$repository = Split-Path $PSScriptRoot -Parent
$usage = @'
Give the files of the step, or one commit:
  build/select-tier1-tests.ps1 -Files CMiX.UI/A.cs,CMiX.UI/B.axaml
  build/select-tier1-tests.ps1 -Commit b2a2533f1
'@

$testsOfRule = @{
    Code     = 'SizeLiteralTests', 'ColorLiteralTests', 'CaptionBindingTests', 'TestNameTests', 'XmlnsPrefixTests', 'StaticStateTests', 'ClassSizeTests'
    NewFile  = 'FolderTests', 'OneTypePerFileTests'
    Panel    = 'GapRuleTests', 'StackGapTests', 'StitchedSettingsTests', 'PanelInspectorInsetTests'
    View     = 'TextLiteralTests', 'TextBindingTests'
    Expander = 'SectionColorTests', 'ExpanderLookTests', 'ExpanderStateTests'
    Text     = 'TextInCodeTests', 'StaleWordTests', 'TextLiteralTests'
    Control  = , 'PartsListTests'
    Shader   = 'ShaderRuleTests', 'ShaderSwitchTests', 'PresetCoverageTests'
}

$testsOfDocument = @{
    'ARCHITECTURE.md'                         = , 'ArchitectureNamesTests'
    'docs/parts.md'                           = 'ArchitectureNamesTests', 'PartsListTests'
    '.claude/CLAUDE.md'                       = , 'AgentRulesSizeTests'
    'CMiX.Engine/shaders/TextureFX/README.md' = , 'PresetCoverageTests'
}

function Invoke-Git([string[]]$Arguments) {
    $lines = & git -C $repository --literal-pathspecs -c core.quotepath=off -c core.safecrlf=false $Arguments
    if ($LASTEXITCODE -ne 0) { throw "git $Arguments failed." }
    $lines
}

function New-ChangedFile([string]$Path, [string]$Status, [string[]]$Lines) {
    $name = $Path.Substring($Path.LastIndexOf('/') + 1)
    [pscustomobject]@{
        Path          = $Path
        Type          = $name.Split('.')[0]
        Extension     = [IO.Path]::GetExtension($name)
        IsNew         = $Status -eq 'New'
        IsRemoved     = $Status -eq 'Removed'
        IsTestProject = $Path -cmatch '^(.+/)?[^/]+\.Tests/'
        Lines         = $Lines
    }
}

# Gives the added and the removed lines of a diff of one file.
function Select-ChangedLines([string[]]$Diff) {
    $inHunk = $false
    foreach ($line in $Diff) {
        if ($line -cmatch '^@@') { $inHunk = $true }
        elseif ($inHunk -and $line -cmatch '^[+-]') { $line.Substring(1) }
    }
}

function Get-FilesOfStep {
    $knownPaths = @{}
    foreach ($path in Invoke-Git 'ls-tree', '-r', '--name-only', 'HEAD') { $knownPaths[$path] = $path }

    $seen = @{}
    foreach ($name in $Files -split ',' | ForEach-Object { $_.Trim() } | Where-Object { $_ }) {
        $fullName = [IO.Path]::GetFullPath([IO.Path]::Combine($repository, $name))
        if (-not $fullName.StartsWith("$repository\", [StringComparison]::OrdinalIgnoreCase)) { throw "$name is not in the repository." }

        $path = $fullName.Substring($repository.Length + 1).Replace('\', '/')
        if ($seen.ContainsKey($path)) { continue }
        $seen[$path] = $true

        $exists = Test-Path -LiteralPath $fullName -PathType Leaf
        if (-not $knownPaths.ContainsKey($path)) {
            if (-not $exists) { throw "$name is not a file, and git does not know it." }
            New-ChangedFile $path 'New' ([IO.File]::ReadAllLines($fullName))
            continue
        }

        $path = $knownPaths[$path]
        $lines = Select-ChangedLines (Invoke-Git 'diff', '--no-ext-diff', '--no-color', '-U0', 'HEAD', '--', $path)
        if ($exists) { New-ChangedFile $path 'Changed' $lines } else { New-ChangedFile $path 'Removed' $lines }
    }
}

function Get-FilesOfCommit {
    $show = 'show', '--diff-merges=first-parent', '--format=', '--no-ext-diff', '--no-color', '-M'
    foreach ($entry in Invoke-Git ($show + '--name-status' + "$Commit^{commit}") | Where-Object { $_ }) {
        # A moved file has two paths: the old one, then the new one.
        $letter, $paths = $entry.Split("`t")
        $status = switch -Regex -CaseSensitive ($letter) {
            '^[AR]' { 'New' }
            '^D' { 'Removed' }
            default { 'Changed' }
        }
        $lines = Select-ChangedLines (Invoke-Git ($show + '-U0' + "$Commit^{commit}" + '--' + $paths))
        New-ChangedFile @($paths)[-1] $status $lines
    }
}

# Gives each test class of today with its project.
function Get-TestClasses {
    foreach ($path in Invoke-Git 'ls-files', '--cached', '--others', '--exclude-standard') {
        if ($path -cnotmatch '^((?:.+/)?[^/]+\.Tests)/(?:.+/)?([^/]+Tests)\.cs$') { continue }
        $project, $name = $Matches[1], $Matches[2]

        $fullName = Join-Path $repository $path
        if (-not (Test-Path -LiteralPath $fullName)) { continue }
        [pscustomobject]@{ Name = $name; Project = $project; Text = [IO.File]::ReadAllText($fullName) }
    }
}

function Assert-TestsOfTable {
    foreach ($name in @($testsOfRule.Values) + @($testsOfDocument.Values) | ForEach-Object { $_ } | Sort-Object -Unique) {
        if ($testClasses.Name -cnotcontains $name) { throw "The table of this script names $name, and this test class does not exist." }
    }
}

# Gives the tests of a type, else one line that says why there is none.
function Get-TestsOfType($File) {
    $type = $File.Type
    foreach ($name in "${type}Tests", (($type -creplace 'Model$', '') + 'Tests')) {
        if ($testClasses.Name -ccontains $name) { return $name }
    }

    $word = [regex]"\b$([regex]::Escape($type))\b"
    $users = @($testClasses | Where-Object { $word.IsMatch($_.Text) })
    if ($users.Count -gt 5) { return "MANY: $type, $($users.Count) test classes name it. Choose in the brief." }
    if ($users.Count -gt 0) { return $users.Name }
    if (-not $File.IsRemoved) { "NO TEST: $type" }
}

function Get-TestsOfTestClass($File) {
    if ($testClasses.Name -ccontains $File.Type) { return $File.Type }
    if (-not $File.IsRemoved) { "NO TEST: $($File.Type)" }
}

function Get-TestsOfCode($File) {
    $testsOfRule.Code
    if ($File.IsNew) { $testsOfRule.NewFile }

    $isView = $File.Extension -eq '.axaml'
    $isTestClass = $File.IsTestProject -and $File.Type.EndsWith('Tests', [StringComparison]::Ordinal)
    if ($isTestClass) { Get-TestsOfTestClass $File } else { Get-TestsOfType $File }

    if ($isView) { $testsOfRule.View }
    if ($isView -or ($File.Type -cmatch '^Panel' -and -not $isTestClass)) { $testsOfRule.Panel }
    if ($isView -and $File.Lines -cmatch 'Expander') { $testsOfRule.Expander }
    if ($File.Lines -cmatch 'UiText\.Of|\{ui:Text') { $testsOfRule.Text }

    # A changed class line also finds a control that gets a new name or becomes public.
    if ($File.Path -cmatch '^CMiX\.UI/' -and $File.Lines -cmatch '\bclass\b') { $testsOfRule.Control }
}

# Gives the names of test classes and the lines for the reader.
function Get-TestsOfFile($File) {
    switch ($File.Extension) {
        { $_ -in '.cs', '.axaml' } { Get-TestsOfCode $File; break }
        '.resx' { $testsOfRule.Text; break }
        '.sdsl' { $testsOfRule.Shader; break }
        '.md' { $testsOfDocument[$File.Path]; break }
        default { "NO TEST: $($File.Path)" }
    }
}

function Get-TestLines([string[]]$Names) {
    foreach ($project in $testClasses | Where-Object { $Names -ccontains $_.Name } | Group-Object Project | Sort-Object Name) {
        $filter = ($project.Group.Name | Sort-Object -Unique | ForEach-Object { "FullyQualifiedName~$_" }) -join '|'
        "dotnet test $($project.Name) --filter `"$filter`" --blame-hang --blame-hang-timeout 3m --blame-hang-dump-type none"
    }
}

$exitCode = 0
$consoleEncoding = [Console]::OutputEncoding
try {
    # git writes UTF-8.
    [Console]::OutputEncoding = New-Object Text.UTF8Encoding $false

    if (-not $Files -and -not $Commit) { throw $usage }
    if ($Files -and $Commit) { throw "Give -Files or -Commit, not the two.`n$usage" }

    $changedFiles = @(if ($Commit) { Get-FilesOfCommit } else { Get-FilesOfStep })
    if ($changedFiles.Count -eq 0) { throw 'There is no changed file.' }

    $testClasses = @(Get-TestClasses)
    Assert-TestsOfTable

    $results = @($changedFiles | ForEach-Object { Get-TestsOfFile $_ } | Where-Object { $_ } | Sort-Object -Unique -CaseSensitive)
    $messages = @($results | Where-Object { $_ -cmatch '^(NO TEST|MANY): ' })
    $names = @($results | Where-Object { $_ -cnotmatch '^(NO TEST|MANY): ' })

    Get-TestLines $names
    $messages
    if ($results.Count -eq 0) { 'NO TEST NEEDED: only documents' }
}
catch {
    "STOPPED: $_"
    $exitCode = 1
}
finally { [Console]::OutputEncoding = $consoleEncoding }
exit $exitCode
