$ErrorActionPreference='Stop'
Push-Location "$PSScriptRoot/../../.."
try {
    python -B "$PSScriptRoot/probes.py"
    if ($LASTEXITCODE) { throw 'Probe generation failed' }
    $root=(Resolve-Path client/Library/GameCLI/Side81).Path
    $mono='D:/Program Files/Unity 2022.3.61f1/Editor/Data/MonoBleedingEdge'
    foreach($name in 'SideOwnershipCheck','SideBundleCheck'){
        $bin="$root/$name.dll"
        & "$mono/bin/mono.exe" "$mono/lib/mono/4.5/csc.exe" /nologo /target:library /optimize+ "/out:$bin" "@client/Library/GameCLI/RelicSystem/probe.rsp" "$root/$name.cs"
        if ($LASTEXITCODE) { throw "$name compilation failed" }
        Get-FileHash $bin
    }
} finally { Pop-Location }
