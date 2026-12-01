param([string]$UnityEditorPath='C:/Program Files/Unity/Hub/Editor/6000.6.8f1/Editor')
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$output=Join-Path $root 'Builds/Phase11_InferenceFix'
New-Item -ItemType Directory -Path $output -Force|Out-Null
$java=Join-Path $UnityEditorPath 'Data/PlaybackEngines/AndroidPlayer/OpenJDK/bin'
$android=Join-Path $UnityEditorPath 'Data/PlaybackEngines/AndroidPlayer/SDK/platforms/android-36/android.jar'
# Reuse the already approved and cached SDK. Never resolve or download dependencies here.
$cache=Join-Path $env:USERPROFILE '.gradle/caches/modules-2/files-2.1/com.google.mediapipe/tasks-core/0.10.32'
$aar=Get-ChildItem -LiteralPath $cache -Recurse -Filter '*.aar'|Select-Object -First 1
if(-not $aar){throw 'Approved MediaPipe core is not cached; no downloads attempted.'}
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive=[IO.Compression.ZipFile]::OpenRead($aar.FullName)
$core=Join-Path $output 'tasks-core.jar'
try{[IO.Compression.ZipFileExtensions]::ExtractToFile($archive.GetEntry('classes.jar'),$core,$true)}finally{$archive.Dispose()}
$source=Join-Path $root 'Assets/Plugins/Android/SplashMatesOfflineFace.androidlib/src/main/java/com/asnaugames/splashmates/offlineface/OfflineFaceInput.java'
& (Join-Path $java 'javac.exe') -cp "$core;$android" -d $output (Join-Path $PSScriptRoot 'AndroidBitmapOwnership/android/graphics/Bitmap.java') $source (Join-Path $PSScriptRoot 'OfflineFaceInputChecks.java')
if($LASTEXITCODE -ne 0){throw 'Ownership regression harness compilation failed'}
& (Join-Path $java 'java.exe') -cp "$output;$core;$android" com.asnaugames.splashmates.offlineface.OfflineFaceInputChecks $output
if($LASTEXITCODE -ne 0){throw 'Ownership regression failed'}
