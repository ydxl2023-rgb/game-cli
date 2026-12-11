$ErrorActionPreference = 'Stop'
& pwsh.exe -NoProfile -File "$PSScriptRoot/install-item-icons.ps1"
if ($LASTEXITCODE -ne 0) { throw 'Hospital item Sprite import failed.' }
& pwsh.exe -NoProfile -File "$PSScriptRoot/install-full-page.ps1" -BindOnly
if ($LASTEXITCODE -ne 0) { throw 'Hospital page increment failed.' }
& pwsh.exe -NoProfile -File "$PSScriptRoot/install-material-bubble.ps1"
if ($LASTEXITCODE -ne 0) { throw 'Hospital material bubble increment failed.' }
