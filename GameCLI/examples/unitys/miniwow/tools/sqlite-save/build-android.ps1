# Run only on the disposable copy, with the original project's existing Oathx build settings.
[CmdletBinding()]
param([switch]$CheckOnly)
$ErrorActionPreference = 'Stop'
$root = 'D:/MWBuild-20261222'
$copy = "$root/client"
$unity = 'D:/Program Files/Unity 2022.3.61f1/Editor/Unity.exe'
$package = "$copy/LocalPackages/com.oathx.sql"
$verify = "$PSScriptRoot/../../client/LocalPackages/com.oathx.sql/Native~/verify_player.py"
$paths = @(
    $unity, $verify, "$env:USERPROFILE/.android/miniwow-debug.keystore",
    'D:/Android/android-sdk/platforms/android-33/android.jar', 'D:/Android/android-sdk/platform-tools/adb.exe',
    'D:/Android/android-ndk-r23b/source.properties', 'D:/Android/jdk-11.0.2/bin/java.exe',
    "$copy/Assets/Scenes/App.unity", "$copy/Assets/Scenes/Home.unity",
    "$copy/Assets/Editor/MiniwowAndroidBuildSetup.cs", "$package/Editor/SqlBuildValidation.cs"
)
foreach ($path in $paths) {
    if (!(Test-Path -LiteralPath $path -PathType Leaf)) { throw "Missing $path" }
}
foreach ($path in @($root, $copy, "$copy/Assets", "$copy/Packages", "$copy/LocalPackages", "$copy/ProjectSettings")) {
    if ((Get-Item -LiteralPath $path).LinkType) { throw "Expected isolated directory $path" }
}
$identity = Get-Content "$copy/ProjectSettings/GameCLIProject.json" -Raw | ConvertFrom-Json
if ($identity.projectId -ne 'p-fac9bb57-0a72-4db3-9f48-7d42e95f37a3' -or
    $identity.unityProjectId -ne '83c29c9f-21c1-4597-9691-6707ca146fa7') { throw 'Unexpected copy identity' }
$scenes = Get-Content "$copy/ProjectSettings/EditorBuildSettings.asset" -Raw
if ($scenes -notmatch 'enabled: 1\s+path: Assets/Scenes/App\.unity' -or
    $scenes -notmatch 'enabled: 1\s+path: Assets/Scenes/Home\.unity') { throw 'Missing App or Home scene' }
$info = Get-Content "$copy/Assets/BuildInfo" -Raw | ConvertFrom-Json
if ($info.buildTarget -ne 13 -or $info.onlyBundle -or !$info.useBundle -or !$info.copyToStreaming -or
    $info.buildAppBundle -or $info.outputDirectory -ne 'Android/1.1.0.1') { throw 'Unexpected Oathx APK settings' }
$manifest = Get-Content "$package/native-provenance.json" -Raw | ConvertFrom-Json
foreach ($binary in $manifest.android.binaries) {
    if ((Get-FileHash "$package/$($binary.binary)").Hash -ne $binary.binarySha256) { throw $binary.binary }
}
Write-Output 'Checked isolated project, SDK/NDK/JDK files, App + Home scenes, APK settings and native inputs.'
if ($CheckOnly) { return }
if (Test-Path "$copy/Temp/UnityLockfile") { throw 'Unity already owns the copy. Finish its current operation first.' }
$reportDir = "$root/tools/android-build"
New-Item -ItemType Directory -Path $reportDir -Force | Out-Null
$start = [DateTime]::UtcNow
$log = "$root/android-$($start.ToString('yyyyMMdd-HHmmss')).log"
Write-Output "Unity log $log"
$arguments = @('-batchmode', '-quit', '-projectPath', $copy, '-buildTarget', 'Android',
    '-executeMethod', 'MiniwowAndroidBuildSetup.BuildFromSavedSettings', '-logFile', $log)
$process = Start-Process -FilePath $unity -ArgumentList $arguments -WorkingDirectory $copy -WindowStyle Hidden -Wait -PassThru
if ($process.ExitCode -ne 0) { throw "Unity exited $($process.ExitCode). See $log" }
$reportFile = Get-Item "$reportDir/build-report.json"
$report = Get-Content $reportFile.FullName -Raw | ConvertFrom-Json
if ($reportFile.LastWriteTimeUtc -lt $start -or $report.result -ne 'Succeeded' -or
    $report.totalErrors -ne 0 -or $report.platform -ne 'Android') { throw "Check $log and $reportFile" }
$apk = Get-Item ([IO.Path]::GetFullPath($report.outputPath, [IO.Path]::GetFullPath($copy)))
if ($apk.LastWriteTimeUtc -lt $start -or $apk.Extension -ne '.apk') { throw 'No fresh APK' }
$report
Get-FileHash $apk.FullName
python $verify $apk.FullName armeabi-v7a arm64-v8a
if ($LASTEXITCODE) { throw 'SQLite APK verification failed' }
