# Run with pwsh.exe. Load the existing editor build in a detached .NET Framework process.
$ErrorActionPreference = 'Stop'
$client = (Resolve-Path "$PSScriptRoot/../../client").Path
$build = "$client/Library/ScriptAssemblies"
$work = (New-Item -Force -ItemType Directory "$client/Library/GameCLI/Quality/QuoteR5").FullName
$refs = ([xml](Get-Content "$client/Assembly-CSharp.csproj" -Raw)).Project.ItemGroup.Reference.HintPath
$sdk = (dotnet --version)
$json = "$env:ProgramFiles/dotnet/sdk/$sdk/Sdks/Microsoft.NET.Sdk/tools/net472/Newtonsoft.Json.dll"
$unity = Split-Path ($refs | Where-Object { $_ -like '*\UnityEngine.CoreModule.dll' })
$facades = "\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8\Facades"
$net = Join-Path ${env:ProgramFiles(x86)} $facades
$exe = "$work/CheckQuote.exe"
$files = @("$build/Assembly-CSharp.dll","$build/Oathx.Core.dll","$build/Oathx.Entity.dll",
    "$build/Oathx.Widget.dll",$json,"$net/netstandard.dll","$net/System.Runtime.dll")
$options = $files | ForEach-Object { "/reference:$_" }
$source = Join-Path $PSScriptRoot 'CheckQuote.cs'
& "$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319/csc.exe" /nologo /target:exe "/out:$exe" @options $source
if ($LASTEXITCODE) { throw 'Quote test compilation failed' }
Get-FileHash $files[0] | Select-Object -ExpandProperty Hash
& $exe $client $build (Split-Path $json) $unity
if ($LASTEXITCODE) { throw 'Quote assertions failed' }
