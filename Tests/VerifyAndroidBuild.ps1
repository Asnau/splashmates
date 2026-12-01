param([string]$UnityEditorPath)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$editorVersion = ([regex]::Match((Get-Content (Join-Path $projectRoot 'ProjectSettings/ProjectVersion.txt') -Raw), 'm_EditorVersion: ([^\r\n]+)')).Groups[1].Value
if (-not $UnityEditorPath) { $UnityEditorPath = "C:/Program Files/Unity/Hub/Editor/$editorVersion/Editor" }
$androidRoot = Join-Path $UnityEditorPath 'Data/PlaybackEngines/AndroidPlayer'
$buildTools = Get-ChildItem (Join-Path $androidRoot 'SDK/build-tools') -Directory |
    Where-Object { $_.Name -match '^\d+\.\d+\.\d+$' } |
    Sort-Object { [version]$_.Name } -Descending | Select-Object -First 1
if (-not $buildTools) { throw 'Install Android SDK build-tools through Unity Hub.' }
$apk = Join-Path $projectRoot 'Builds/Android/SplashMates-Development.apk'
if (-not (Test-Path -LiteralPath $apk)) { throw 'Development APK is missing. Build it using Tools > Splat > Build development APK.' }
$badging = & (Join-Path $buildTools.FullName 'aapt2.exe') dump badging $apk 2>&1
if ($LASTEXITCODE -ne 0) { throw "Cannot read APK: $badging" }
$permissions = & (Join-Path $buildTools.FullName 'aapt2.exe') dump permissions $apk 2>&1
if ($LASTEXITCODE -ne 0) { throw "Cannot read APK permissions: $permissions" }
$certificate = & (Join-Path $androidRoot 'OpenJDK/bin/java.exe') -jar (Join-Path $buildTools.FullName 'lib/apksigner.jar') verify --print-certs $apk 2>&1
if ($LASTEXITCODE -ne 0) { throw "APK signature verification failed: $certificate" }
$text = $badging -join "`n"
if ($text -notmatch "package: name='com.asnaugames.splashmates'") { throw 'Unexpected packaged application identifier.' }
if ($text -notmatch "sdkVersion:'26'") { throw 'Unexpected packaged minimum Android SDK.' }
if ($text -notmatch "native-code:.*'arm64-v8a'") { throw 'ARM64 native code is missing.' }
if (($permissions -join "`n") -notmatch 'android.permission.VIBRATE') { throw 'VIBRATE permission is missing from the final APK.' }
if (($certificate -join "`n") -notmatch 'CN=Android Debug') { throw 'Expected the development debug certificate; inspect signing before distribution.' }
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [IO.Compression.ZipFile]::OpenRead($apk)
try {
    $entry = $archive.GetEntry('assets/ThirdParty/Rocketbox-LICENSE.txt')
    if (-not $entry) { throw 'The Rocketbox license notice is missing from the packaged APK.' }
    $reader = New-Object IO.StreamReader($entry.Open())
    try { $bundledLicense = $reader.ReadToEnd() } finally { $reader.Dispose() }
    $originalLicense = [IO.File]::ReadAllText((Join-Path $projectRoot 'Assets/ThirdParty/Rocketbox/LICENSE.md'))
    if ($bundledLicense -cne $originalLicense) { throw 'The packaged third-party notice differs from the original license.' }
} finally { $archive.Dispose() }
$output = Join-Path $projectRoot 'Builds/Validation'
New-Item -ItemType Directory -Path $output -Force | Out-Null
$badging | Set-Content -LiteralPath (Join-Path $output 'ApkBadging.txt') -Encoding UTF8
$permissions | Set-Content -LiteralPath (Join-Path $output 'ApkPermissions.txt') -Encoding UTF8
$certificate | Set-Content -LiteralPath (Join-Path $output 'ApkCertificate.txt') -Encoding UTF8
[ordered]@{
    result = 'passed'
    generatedUtc = [DateTime]::UtcNow.ToString('O')
    apkPath = $apk
    bytes = (Get-Item -LiteralPath $apk).Length
    sha256 = (Get-FileHash -LiteralPath $apk -Algorithm SHA256).Hash
    checks = @('Package identifier', 'Minimum API 26', 'ARM64 code', 'VIBRATE permission', 'Valid APK signature', 'Development debug certificate', 'Original Rocketbox license bundled')
    scope = 'Packaged metadata and signature only; not an installed device test'
} | ConvertTo-Json -Depth 3 | Set-Content -LiteralPath (Join-Path $output 'ApkVerification.json') -Encoding UTF8
'PASS packaged Android metadata, vibration permission, ARM64, debug signature and original Rocketbox license notice'
