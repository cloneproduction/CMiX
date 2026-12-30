# SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
# SPDX-License-Identifier: LGPL-3.0-or-later

# Prints a warning for each folder or file that no longer fits the structure. It changes nothing and stops nothing.

param(
    [string]$Root = (Split-Path $PSScriptRoot -Parent),
    [datetime]$Until = (Get-Date)
)

$ErrorActionPreference = 'Stop'

$repository = Split-Path $PSScriptRoot -Parent
$projects = 'CMiX.Core', 'CMiX.Foundation', 'CMiX.UI', 'CMiX.Studio.Avalonia'
$typesFile = Join-Path $env:TEMP 'cmix-structure-signs\types.txt'

# git adds the time of the clock to a date that has no time.
$untilTime = $Until.ToString('yyyy-MM-ddTHH:mm:ss')
$sinceTime = $Until.AddDays(-14).ToString('yyyy-MM-ddTHH:mm:ss')

function Invoke-Git([string[]]$Arguments) {
    $lines = & git -C $repository -c core.quotepath=off $Arguments
    if ($LASTEXITCODE -ne 0) { throw "git $Arguments failed." }
    $lines
}

function Get-ParentPath([string]$Path) { $Path.Substring(0, $Path.LastIndexOf('/')) }

function Get-LastName([string]$Path) { $Path.Substring($Path.LastIndexOf('/') + 1) }

function Get-SourceFiles {
    $rootPath = (Resolve-Path $Root).ProviderPath.TrimEnd('\')
    foreach ($project in $projects) {
        $projectPath = Join-Path $rootPath $project
        if (-not (Test-Path $projectPath)) { continue }

        foreach ($file in Get-ChildItem $projectPath -Recurse -File) {
            $path = $file.FullName.Substring($rootPath.Length + 1).Replace('\', '/')
            if ($file.Extension -notin '.cs', '.axaml') { continue }
            if ($path -match '/(bin|obj)/') { continue }

            [pscustomobject]@{
                FullName = $file.FullName
                Path     = $path
                Project  = $project
                Folder   = Get-ParentPath $path
                Type     = $file.Name.Split('.')[0]
                IsCSharp = $file.Extension -eq '.cs'
            }
        }
    }
}

# Sign 1: many files directly in one folder. Filters and Sources each hold one family of types.
function Get-LargeFolders($Files) {
    foreach ($group in $Files | Group-Object Folder | Sort-Object Count -Descending) {
        if ((Get-LastName $group.Name) -in 'Filters', 'Sources') { continue }
        if ($group.Count -ge 40) { "1. $($group.Name): $($group.Count) files, limit 40" }
    }
}

# Sign 2: many .cs files at the root of a project.
function Get-LargeProjectRoots($Files) {
    foreach ($project in $projects) {
        $count = @($Files | Where-Object { $_.IsCSharp -and $_.Folder -eq $project }).Count
        if ($count -ge 8) { "2. ${project}: $count .cs files at the root, limit 8" }
    }
}

# Sign 3: one folder word in several places of one project.
function Get-RepeatedFolderWords($Files) {
    foreach ($project in $projects) {
        $folders = New-Object 'System.Collections.Generic.HashSet[string]'
        foreach ($file in $Files | Where-Object { $_.Project -eq $project }) {
            $folder = $file.Folder
            while ($folder -ne $project -and $folders.Add($folder)) { $folder = Get-ParentPath $folder }
        }

        foreach ($group in $folders | Group-Object { Get-LastName $_ } -CaseSensitive | Sort-Object Count -Descending) {
            if ($group.Count -ge 3) { "3. $project, folder word $($group.Name): $($group.Count) places, limit 3" }
        }
    }
}

# Gives the path of a file in the old commit. A moved file is the only old file with the same name.
function Find-OldPath([string]$Path, [string[]]$OldPaths) {
    if ($OldPaths -ccontains $Path) { return $Path }

    $name = Get-LastName $Path
    $sameName = @($OldPaths | Where-Object { $_.EndsWith("/$name", [StringComparison]::Ordinal) })
    if ($sameName.Count -eq 1) { $sameName[0] }
}

# Sign 4: a .cs file over 400 lines that is new, or that grew by 100 lines, in the 14 days.
function Get-GrowingFiles($Files) {
    $oldCommit = Invoke-Git 'rev-list', '-1', "--before=$sinceTime", 'HEAD'
    $oldPaths = @(Invoke-Git 'ls-tree', '-r', '--name-only', $oldCommit)

    foreach ($file in $Files | Where-Object { $_.IsCSharp }) {
        $lines = [IO.File]::ReadAllLines($file.FullName).Count
        if ($lines -le 400) { continue }

        $oldPath = Find-OldPath $file.Path $oldPaths
        if (-not $oldPath) {
            "4. $($file.Path): $lines lines and new in 14 days, limit 400"
            continue
        }

        $growth = $lines - @(Invoke-Git 'show', "${oldCommit}:$oldPath").Count
        if ($growth -ge 100) { "4. $($file.Path): $lines lines, limit 400, and $growth more in 14 days, limit 100" }
    }
}

function Test-FolderInside([string]$Folder, [string]$Parent) {
    $Folder.StartsWith("$Parent/", [StringComparison]::Ordinal)
}

# A model folder and its view folder have the same path after the project and Views/.
function Test-ModelAndView([string]$First, [string]$Second) {
    $firstPath = $First -replace '^[^/]+/', ''
    $secondPath = $Second -replace '^[^/]+/', ''
    $firstPath -eq "Views/$secondPath" -or $secondPath -eq "Views/$firstPath"
}

# Gives the changed folders of each commit as one text, with | between the folders.
function Get-ChangedFolders {
    $log = (Invoke-Git 'log', "--since=$sinceTime", "--until=$untilTime", '--name-only', '--format=format:@@') -join "`n"
    foreach ($commit in $log -split '@@') {
        $paths = @($commit -split "`n" | Where-Object {
            $_ -cmatch '\.(cs|axaml)$' -and $_ -cnotmatch 'Tests' -and $_.Split('/')[0] -in $projects
        })
        if ($paths.Count -eq 0 -or $paths.Count -gt 12) { continue }
        ($paths | ForEach-Object { Get-ParentPath $_ } | Sort-Object -Unique) -join '|'
    }
}

# Sign 5: two folders that change together.
function Get-FoldersThatChangeTogether {
    $changes = @{}
    $pairs = @{}
    foreach ($commit in Get-ChangedFolders) {
        $folders = $commit.Split('|')
        for ($i = 0; $i -lt $folders.Count; $i++) {
            $changes[$folders[$i]]++
            for ($j = $i + 1; $j -lt $folders.Count; $j++) { $pairs["$($folders[$i])|$($folders[$j])"]++ }
        }
    }

    foreach ($pair in $pairs.GetEnumerator() | Sort-Object Value -Descending) {
        $first, $second = $pair.Key.Split('|')
        if ((Test-FolderInside $first $second) -or (Test-FolderInside $second $first)) { continue }
        if (Test-ModelAndView $first $second) { continue }

        $share = $pair.Value / [Math]::Min($changes[$first], $changes[$second])
        if ($pair.Value -lt 10 -or $share -le 0.5) { continue }
        $percent = [Math]::Round(100 * $share)
        "5. $first and ${second}: $($pair.Value) times together, limit 10, and $percent% of the smaller folder, limit 50%"
    }
}

# Gives the files that name each type, without the files of the type.
function Get-TypeUsers($Files) {
    $users = New-Object 'System.Collections.Generic.Dictionary[string,System.Collections.Generic.HashSet[object]]'
    foreach ($file in $Files) { $users[$file.Type] = New-Object 'System.Collections.Generic.HashSet[object]' }

    $word = [regex]'[A-Za-z_]\w*'
    foreach ($file in $Files) {
        foreach ($match in $word.Matches([IO.File]::ReadAllText($file.FullName))) {
            $name = $match.Value
            if ($name -cne $file.Type -and $users.ContainsKey($name)) { [void]$users[$name].Add($file) }
        }
    }
    $users
}

# Sign 6: a type with no user in its folder, and 80% of its users in one other folder.
function Get-MisplacedTypes($Files) {
    $usersOfType = Get-TypeUsers $Files
    foreach ($file in $Files) {
        if (-not $file.IsCSharp -or $file.Path.EndsWith('.axaml.cs')) { continue }
        # A short name is often a common word.
        if ($file.Type.Length -lt 5) { continue }

        $users = $usersOfType[$file.Type]
        if ($users.Count -lt 2) { continue }

        $folders = @($users | Group-Object Folder | Sort-Object Count -Descending)
        $near = @($folders | Where-Object { $_.Name -eq $file.Folder -or (Test-FolderInside $_.Name $file.Folder) })
        if ($near.Count -gt 0) { continue }

        $top = $folders[0]
        if ($top.Count / $users.Count -lt 0.8) { continue }
        if (Test-FolderInside $file.Folder $top.Name) { continue }
        "$($file.Path) -> $($top.Name) $($top.Count)/$($users.Count)"
    }
}

$consoleEncoding = [Console]::OutputEncoding
try {
    # git writes UTF-8.
    [Console]::OutputEncoding = New-Object Text.UTF8Encoding $false

    $files = @(Get-SourceFiles)
    if ($files.Count -eq 0) { throw "$Root has no source file." }

    $warnings = @(
        Get-LargeFolders $files
        Get-LargeProjectRoots $files
        Get-RepeatedFolderWords $files
        Get-GrowingFiles $files
        Get-FoldersThatChangeTogether
    )
    if ($warnings.Count -eq 0) { 'OK' } else { $warnings }

    # Sign 6 has no limit, so its count is not a warning.
    $types = @(Get-MisplacedTypes $files)
    New-Item -ItemType Directory -Force (Split-Path $typesFile -Parent) | Out-Null
    [IO.File]::WriteAllLines($typesFile, [string[]]$types)
    "6. $($types.Count) types have 80% of their users in one other folder, no limit. See $typesFile"
}
catch { "NOT CHECKED: $_" }
finally { [Console]::OutputEncoding = $consoleEncoding }
exit 0
