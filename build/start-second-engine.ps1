# SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
# SPDX-License-Identifier: LGPL-3.0-or-later

# Starts a second engine on one machine, to test the sync of two peers.
# Two vvvv cannot build the same projects, so the second vvvv opens a copy of the four engine folders.
# Edit the patches only in the first vvvv. The next run of this script overwrites the copy.

$copy = 'D:\scratch\CMiX\engine2'
$vvvv = 'C:\Program Files\vvvv\vvvv_gamma_8.0-0497-g7911ce04b2-win-x64\vvvv.exe'

foreach ($folder in 'CMiX.Engine', 'CMiX.Core', 'CMiX.Foundation', 'CMiX.Hap') {
    robocopy "$PSScriptRoot\..\$folder" "$copy\$folder" /MIR /XD bin obj .vs /NFL /NDL /NJH /NJS | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "The copy of $folder failed (robocopy $LASTEXITCODE)." }
}

& $vvvv -m -o "$copy\CMiX.Engine\CMiX_ENGINE.vl"
