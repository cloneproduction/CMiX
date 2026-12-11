# SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
# SPDX-License-Identifier: LGPL-3.0-or-later

# Compiles the engine patch with the compiler of vvvv and prints only its errors.
# Run it only when EnginePatchNamesTests fails, one time, at the end of the work, in a scratch copy.

$ErrorActionPreference = 'Stop'

$root = Split-Path $PSScriptRoot -Parent
$patch = Join-Path $root 'CMiX.Engine\CMiX_ENGINE.vl'
$output = Join-Path $env:TEMP 'cmix-check-patch'
$log = Join-Path $output 'vvvvc.log'
New-Item -ItemType Directory -Force $output | Out-Null

$version = (Select-String -Path $patch -Pattern 'LanguageVersion="\d{4}\.(\d+\.\d+-\d+-g\w+)"').Matches[0].Groups[1].Value
$compiler = "C:\Program Files\vvvv\vvvv_gamma_$version-win-x64\vvvvc.exe"
if (-not (Test-Path $compiler)) { "NOT CHECKED: $compiler is missing."; exit 2 }

$arguments = "`"$patch`" --output-directory `"$output`" -v Debug"
$process = Start-Process $compiler $arguments -PassThru -WindowStyle Hidden -RedirectStandardOutput $log -RedirectStandardError "$log.err"
if (-not $process.WaitForExit(300000)) { $process.Kill(); 'NOT CHECKED: the compiler did not end in 5 minutes.'; exit 2 }

$errors = @(Get-Content $log, "$log.err" | Where-Object { $_ -match '^\s+(\d+ errors? in |Not found|Error)' } | ForEach-Object { $_.Trim() })
$heads = @($errors | Where-Object { $_ -match '^\d+ errors? in ' })

# The patch has 6 nodes of the parent repository. They are the only errors when all is well.
$known = @($heads | Where-Object { $_ -match '^6 errors in .*\\CMiX_ENGINE\.vl:' })
if ($known.Count -eq 1 -and $heads.Count -eq 1) { 'OK'; exit 0 }
if ($heads.Count -eq 0) { "NOT CHECKED: the log shows no result. See $log"; exit 2 }
$errors
exit 1
