param([ValidateSet('trace','diag','measure','offline','business','prepare')][string]$Mode='prepare')
$ErrorActionPreference='Stop'
$root='D:/mwperf22'
Set-Location "$root/client"
$ed='D:/Program Files/Unity 2022.3.61f1/Editor/Data'
$bee='Library/Bee/artifacts/1900b0aPDevDbg.dag'
$names='Oathx.Core','Oathx.Entity','Oathx.Bundle','Oathx.Widget','Oathx.Widget.Extension','Oathx.Sql','Assembly-CSharp'
$work="$root/rewritten"
if($Mode -in 'offline','business'){$bee='Library/Bee/artifacts/1900b0aP.dag'}
if($Mode -eq 'prepare'){
    New-Item -Type Directory "$root/rewrite" -Force|Out-Null
    Copy-Item "$PSScriptRoot/Rewrite.cs","$PSScriptRoot/rewrite.csproj" "$root/rewrite"
    dotnet build "$root/rewrite" -v:q
    $files=$names|ForEach-Object {"$bee/$_.rsp"}
    dotnet "$root/rewrite/bin/Debug/net10.0/rewrite.dll" @files
    exit $LASTEXITCODE
}

$original=if($Mode -in 'offline','business'){'release'}else{'dev'}
if(!(Test-Path "$root/$original/Audit.exe") -or (Test-Path "$root/$Mode")){throw 'Expected new diagnostic target'}
New-Item -Type Directory -Path $work -Force|Out-Null
robocopy "$root/$original" "$root/$Mode" /E /XJ /NFL /NDL /NJH /NJS /NP /R:1 /W:1
if($LASTEXITCODE -ge 8){throw 'Copy failed'}
$target="$root/$Mode/Audit_Data/Managed"
$probe=Get-Content "$PSScriptRoot/AuditProbe.cs" -Raw
if($Mode -eq 'trace'){
    $probe=$probe.Replace('next = start;', 'next = start; AuditScope.Open(root+"calls.bin");').Replace('writer.Write(Time.frameCount);','AuditScope.Frame(Time.frameCount);writer.Write(Time.frameCount);').Replace('writer.Close();','AuditScope.Finish();writer.Close();')
    & "$ed/NetCoreRuntime/dotnet.exe" "$ed/DotNetSdkRoslyn/csc.dll" /target:library /nologo /nostdlib "/out:$target/AuditScope.dll" "/r:$ed/NetStandard/ref/2.1.0/netstandard.dll" "$PSScriptRoot/AuditScope.cs"
    if($LASTEXITCODE){throw 'Scope compile failed'}
}else{$names=@('Assembly-CSharp')}
$probe|Set-Content "$work/$Mode.cs"
foreach($name in $names){
    $rsp=foreach($line in Get-Content "$bee/$name.rsp"){
        if($line -match '^-(out|refout):'){continue}
        if($line -eq '"Assets/Scripts/AuditProbe.cs"'){"$work/$Mode.cs";continue}
        if($Mode -eq 'trace' -and $line -match '^"(.+\.cs)"$' -and (Test-Path "$work/$($Matches[1])")){'"'+$work+'/'+$Matches[1]+'"';continue}
        $line
    }
    if($Mode -eq 'trace'){$rsp+="-r:$target/AuditScope.dll"}
    if($Mode -eq 'business'){
        Copy-Item "$root/trace/AuditAlloc.dll" "$root/$Mode/"
        $rsp+="-define:AUDIT_ALLOC"
    }
    $rsp+="-out:$target/$name.dll"
    $rsp |Set-Content "$work/$Mode-$name.rsp"
    & "$ed/NetCoreRuntime/dotnet.exe" "$ed/DotNetSdkRoslyn/csc.dll" "@$work/$Mode-$name.rsp" > "$work/$Mode-$name.log"
    if($LASTEXITCODE){Get-Content "$work/$Mode-$name.log"|Select-String 'error CS'|Select-Object -First 6;throw $name}
}
