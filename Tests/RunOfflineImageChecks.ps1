param([string]$UnityEditorPath='C:/Program Files/Unity/Hub/Editor/6000.6.8f1/Editor')
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$java=Join-Path $UnityEditorPath 'Data/PlaybackEngines/AndroidPlayer/OpenJDK/bin'
$output=Join-Path $root 'Builds/Validation/OfflineJava'
New-Item -ItemType Directory -Path $output -Force|Out-Null
$source=Join-Path $root 'Assets/Plugins/Android/SplashMatesOfflineFace.androidlib/src/main/java/com/asnaugames/splashmates/offlineface'
& (Join-Path $java 'javac.exe') -d $output (Join-Path $source 'OfflineImageRules.java') (Join-Path $source 'OfflineFaceCropRules.java') (Join-Path $PSScriptRoot 'OfflineImageRulesChecks.java') (Join-Path $PSScriptRoot 'OfflineFaceCropRulesChecks.java')
if($LASTEXITCODE -ne 0){throw 'Java image checks did not compile'}
foreach($test in @('OfflineImageRulesChecks','OfflineFaceCropRulesChecks')){& (Join-Path $java 'java.exe') -cp $output $test $output;if($LASTEXITCODE -ne 0){throw "$test failed"}}
