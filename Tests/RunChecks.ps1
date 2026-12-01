param([string]$UnityEditorPath)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
Set-Location -LiteralPath $projectRoot
$editorVersion = ([regex]::Match((Get-Content ProjectSettings/ProjectVersion.txt -Raw), 'm_EditorVersion: ([^\r\n]+)')).Groups[1].Value
if (-not $UnityEditorPath) { $UnityEditorPath = "C:/Program Files/Unity/Hub/Editor/$editorVersion/Editor" }
$engineRoot = Join-Path $UnityEditorPath 'Data/Managed/UnityEngine'
$sdkRoot = Join-Path $UnityEditorPath 'Data/DotNetSdk'
$dotnet = Join-Path $sdkRoot 'dotnet.exe'
$sdkVersion = Get-ChildItem (Join-Path $sdkRoot 'sdk') -Directory | Sort-Object { [version]$_.Name } -Descending | Select-Object -First 1
$csc = Join-Path $sdkVersion.FullName 'Roslyn/bincore/csc.dll'
$standard = '/reference:' + (Join-Path $UnityEditorPath 'Data/NetStandard/ref/2.1.0/netstandard.dll')
$output = Join-Path $projectRoot 'Builds/Validation'
New-Item -ItemType Directory -Path $output -Force | Out-Null
$modules = @('CoreModule','PhysicsModule','InputLegacyModule','MathematicsModule','UIModule','TextRenderingModule','IMGUIModule','AudioModule','AndroidJNIModule','JSONSerializeModule','AnimationModule','ParticleSystemModule','ImageConversionModule','ScreenCaptureModule')
$references = @($modules | ForEach-Object { '/reference:' + (Join-Path $engineRoot "UnityEngine.$_.dll") })
$references += '/reference:' + (Join-Path $projectRoot 'Library/ScriptAssemblies/UnityEngine.UI.dll')
$references += '/reference:' + (Join-Path $projectRoot 'Library/ScriptAssemblies/Unity.InputSystem.dll')
$references += $standard
$sources = Get-ChildItem Assets/Scripts -Filter '*.cs' | ForEach-Object FullName
foreach ($branch in @('UNITY_EDITOR','UNITY_ANDROID')) {
    & $dotnet exec $csc /nologo /noconfig /nostdlib+ /langversion:9.0 /nowarn:0649 "/define:$branch" /target:library "/out:$output/Runtime.$branch.dll" @references @sources
    if ($LASTEXITCODE -ne 0) { throw "Runtime compilation failed: $branch" }
}
$editorRefs = @($references)
$editorRefs += @(Get-ChildItem $engineRoot -Filter 'UnityEditor*.dll' | ForEach-Object { '/reference:' + $_.FullName })
$editorRefs += '/reference:' + (Join-Path $UnityEditorPath 'Data/PlaybackEngines/AndroidPlayer/UnityEditor.Android.Extensions.dll')
$editorRefs += "/reference:$output/Runtime.UNITY_EDITOR.dll"
$editorSources = Get-ChildItem Assets/Editor -Filter '*.cs' | ForEach-Object FullName
& $dotnet exec $csc /nologo /noconfig /nostdlib+ /langversion:9.0 '/define:UNITY_EDITOR,UNITY_ANDROID' /target:library "/out:$output/EditorTools.dll" @editorRefs @editorSources
if ($LASTEXITCODE -ne 0) { throw 'Editor tool compilation failed' }
foreach ($module in $modules) { Copy-Item -LiteralPath (Join-Path $engineRoot "UnityEngine.$module.dll") -Destination $output -Force }
Copy-Item Library/ScriptAssemblies/UnityEngine.UI.dll,Library/ScriptAssemblies/Unity.InputSystem.dll -Destination $output -Force
$runtime = Get-ChildItem (Join-Path $sdkRoot 'shared/Microsoft.NETCore.App') -Directory | Sort-Object { [version]$_.Name } -Descending | Select-Object -First 1
$major = ([version]$runtime.Name).Major
$config = @{runtimeOptions=@{tfm="net$major.0";framework=@{name='Microsoft.NETCore.App';version=$runtime.Name}}} | ConvertTo-Json -Depth 5
[System.IO.File]::WriteAllText((Join-Path $output 'GameplayChecks.runtimeconfig.json'),$config)
$testSources = @('Tests/GameplayChecks.cs','Assets/Scripts/GameRoundClock.cs','Assets/Scripts/ComboTracker.cs','Assets/Scripts/TouchGestureGate.cs','Assets/Scripts/ProjectileAim.cs','Assets/Scripts/HorizontalTargetMotion.cs','Assets/Scripts/ArcadeTargetMotion.cs','Assets/Scripts/ArenaTargetMotion.cs','Assets/Scripts/TargetModeRules.cs','Assets/Scripts/SplatterAttachmentPose.cs','Assets/Editor/AndroidHapticsBuild.cs')
& $dotnet exec $csc /nologo /noconfig /nostdlib+ /langversion:9.0 /target:exe "/out:$output/GameplayChecks.dll" $standard "/reference:$engineRoot/UnityEngine.CoreModule.dll" "/reference:$engineRoot/UnityEngine.MathematicsModule.dll" @testSources
if ($LASTEXITCODE -ne 0) { throw 'Regression harness compilation failed' }
& $dotnet (Join-Path $output 'GameplayChecks.dll') $projectRoot $output
if ($LASTEXITCODE -ne 0) { throw 'Regression checks failed' }
& $dotnet exec $csc /nologo /noconfig /nostdlib+ /langversion:9.0 /target:exe "/out:$output/OfflineFaceChecks.dll" $standard 'Tests/OfflineFaceChecks.cs' 'Assets/Scripts/OfflineFaceMeasurements.cs' 'Assets/Editor/OfflineFaceAndroidBuild.cs'
if ($LASTEXITCODE -ne 0) { throw 'Offline face harness compilation failed' }
Copy-Item -LiteralPath (Join-Path $output 'GameplayChecks.runtimeconfig.json') -Destination (Join-Path $output 'OfflineFaceChecks.runtimeconfig.json') -Force
& $dotnet (Join-Path $output 'OfflineFaceChecks.dll') $output
if ($LASTEXITCODE -ne 0) { throw 'Offline face checks failed' }
Write-Output "Reports: $output"
