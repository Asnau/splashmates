param([string]$Apk,[switch]$Personalization,[switch]$PhotoFixes,[switch]$InferenceFix)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
if($InferenceFix){$PhotoFixes=$true;if(-not $Apk){$Apk=Join-Path $root 'Builds/Android/SplashMates-InferenceFix.apk'}}
if($PhotoFixes){$Personalization=$true;if(-not $Apk){$Apk=Join-Path $root 'Builds/Android/SplashMates-PhotoFixes.apk'}}
if(-not $Apk){if($Personalization){$Apk=Join-Path $root 'Builds/Android/SplashMates-OfflineAvatar.apk'}else{$Apk=Join-Path $root 'Builds/Android/SplashMates-OfflineLandmarks-Development.apk'}}
$android='C:/Program Files/Unity/Hub/Editor/6000.6.8f1/Editor/Data/PlaybackEngines/AndroidPlayer'
$tools=Join-Path $android 'SDK/build-tools/36.0.0'
$output=Join-Path $root 'Builds/Phase11_1B'
if($Personalization){$output=Join-Path $root 'Builds/Phase11_Remainder'}
if($PhotoFixes){$output=Join-Path $root 'Builds/Phase11_Fixes'}
if($InferenceFix){$output=Join-Path $root 'Builds/Phase11_InferenceFix'}
if(-not(Test-Path -LiteralPath $Apk)){throw 'The new offline prototype APK is missing; the Phase10 APK is not a substitute.'}
$badging=& (Join-Path $tools 'aapt2.exe') dump badging $Apk 2>&1
if($LASTEXITCODE -ne 0){throw 'Cannot inspect APK metadata'}
$permissions=& (Join-Path $tools 'aapt2.exe') dump permissions $Apk 2>&1
if($LASTEXITCODE -ne 0){throw 'Cannot inspect permissions'}
$manifest=& (Join-Path $tools 'aapt2.exe') dump xmltree $Apk --file AndroidManifest.xml 2>&1
if($LASTEXITCODE -ne 0){throw 'Cannot inspect manifest'}
$certificate=& (Join-Path $android 'OpenJDK/bin/java.exe') -jar (Join-Path $tools 'lib/apksigner.jar') verify --print-certs $Apk 2>&1
if($LASTEXITCODE -ne 0){throw 'APK signature validation failed'}
& (Join-Path $tools 'zipalign.exe') -c -P 16 4 $Apk
if($LASTEXITCODE -ne 0){throw 'APK/native library ZIP alignment failed'}
if($LASTEXITCODE -ne 0){throw 'APK signature verification failed'}
$text=$badging -join "`n"
if($text -notmatch "package: name='com.asnaugames.splashmates'" -or $text -notmatch "sdkVersion:'26'" -or $text -notmatch "native-code:.*'arm64-v8a'"){throw 'App ID, minimum SDK or ARM64 regression'}
$permissionText=$permissions -join "`n"
if($permissionText -match 'android.permission.(INTERNET|ACCESS_NETWORK_STATE|READ_EXTERNAL_STORAGE|READ_MEDIA_IMAGES|READ_MEDIA_VISUAL_USER_SELECTED)'){throw 'Network or broad photo permission found in the APK'}
if($permissionText -notmatch 'android.permission.VIBRATE'){throw 'Haptic permission regression'}
if(($certificate -join "`n") -notmatch 'CN=Android Debug'){throw 'Not the expected development signing identity'}
if($Personalization -and (($certificate -join "`n") -notmatch 'b3d573e307e165b9123c39d959e4545ad440d9bb85bf45591865c5002a35f7a6')){throw 'Signing identity differs from previous owner test builds'}
if($Personalization -and $text.Contains('application-debuggable')){throw 'Personalized test APK should omit development player overlays'}
if(($manifest -join "`n") -notmatch 'com.asnaugames.splashmates.offlineface.PhotoPickerActivity'){throw 'Picker Activity missing'}
if(($manifest -join "`n") -notmatch 'allowBackup[^=\r\n]*=(?:false|\(type 0x12\)0x0)(?:\s|$)'){throw 'Private backup policy missing'}
$pickerIndex=-1
for($i=0;$i -lt $manifest.Count;$i++){if($manifest[$i] -match 'PhotoPickerActivity'){$pickerIndex=$i;break}}
$privatePicker=$false
for($i=$pickerIndex+1;$i -lt $manifest.Count -and $manifest[$i] -notmatch '^\s*E:';$i++){if($manifest[$i] -match 'exported[^=\r\n]*=(?:false|\(type 0x12\)0x0)(?:\s|$)'){$privatePicker=$true}}
if(-not $privatePicker){throw 'Photo picker Activity must not be exported'}
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip=[IO.Compression.ZipFile]::OpenRead($Apk)
try{
    $model=$zip.GetEntry('assets/face_landmarker.task')
    if(-not $model -or $model.Length -ne 3758596){throw 'Approved local model missing or wrong size'}
    $sha=[Security.Cryptography.SHA256]::Create();$stream=$model.Open()
    try{$digest=[BitConverter]::ToString($sha.ComputeHash($stream)).Replace('-','')}finally{$stream.Dispose();$sha.Dispose()}
    if($digest -ne '64184E229B263107BC2B804C6625DB1341FF2BB731874B0BCC2FE6544E0BC9FF'){throw 'Bundled model hash mismatch'}
    foreach($name in @('assets/ThirdParty/MediaPipe/LICENSE.txt','assets/ThirdParty/MediaPipe/NOTICE.txt','assets/ThirdParty/MediaPipe/SOURCE_MANIFEST.json','assets/ThirdParty/Rocketbox-LICENSE.txt','lib/arm64-v8a/libmediapipe_tasks_vision_jni.so')){if(-not $zip.GetEntry($name)){throw "Missing packaged dependency/license $name"}}
    $entry=$zip.GetEntry('assets/ThirdParty/Rocketbox-LICENSE.txt');$reader=New-Object IO.StreamReader($entry.Open())
    try{if($reader.ReadToEnd() -cne [IO.File]::ReadAllText((Join-Path $root 'Assets/ThirdParty/Rocketbox/LICENSE.md'))){throw 'Rocketbox notice altered'}}finally{$reader.Dispose()}
    $stored=$model.CompressedLength -eq $model.Length
    if(-not $stored){throw 'Offline task model must be stored uncompressed for predictable native asset mapping'}
    $abis=@($zip.Entries | Where-Object {$_.FullName -like 'lib/*/*.so'} | ForEach-Object {$_.FullName.Split('/')[1]} | Sort-Object -Unique)
    if($abis.Count -ne 1 -or $abis[0] -ne 'arm64-v8a'){throw 'Unexpected native ABI in ARM64 package'}
    $metadata=$zip.GetEntry('assets/bin/Data/Managed/Metadata/global-metadata.dat')
    if(-not $metadata){throw 'IL2CPP metadata missing'}
    $stream=$metadata.Open();$memory=New-Object IO.MemoryStream
    try{$stream.CopyTo($memory);$metadataText=[Text.Encoding]::UTF8.GetString($memory.ToArray())}finally{$stream.Dispose();$memory.Dispose()}
    foreach($symbol in @('OfflineFaceReceiver','OnOfflineFaceEvent','OfflineFacePrototypeUI')){if(-not $metadataText.Contains($symbol)){throw "IL2CPP stripped required callback/type $symbol"}}
    if($Personalization){
        foreach($symbol in @('OfflineHeadTemplate','OfflineHeadGeometry','OfflineAvatarVisual','OfflineAvatarStore','OfflineAvatarData','originalLocalBounds')){if(-not $metadataText.Contains($symbol)){throw "Personalized-avatar type or final bounds fix missing from IL2CPP metadata: $symbol"}}
        if(-not $zip.GetEntry('assets/ThirdParty/OfflineHead-NOTICE.txt')){throw 'Derived head provenance notice missing'}
        if($PhotoFixes){
            $caption='Photo fixes 1';if($InferenceFix){$caption='Photo fixes 2'}
            foreach($symbol in @('rocketbox-photo-head-2','OfflineHeadTemplateV2',$caption)){if(-not $metadataText.Contains($symbol)){throw "Corrected renderer version marker missing: $symbol"}}
            $dexText=''
            foreach($dex in @($zip.Entries | Where-Object {$_.FullName -match '^classes[0-9]*\.dex$'})){$reader=New-Object IO.BinaryReader($dex.Open());try{$dexText+=[Text.Encoding]::UTF8.GetString($reader.ReadBytes([int]$dex.Length))}finally{$reader.Dispose()}}
            foreach($symbol in @('NoFaceAfterRetry','RetryBudgetExceeded','FaceCropFailed')){if(-not $dexText.Contains($symbol)){throw "Updated Android face search code missing: $symbol"}}
            if($InferenceFix){foreach($symbol in @('OfflineFaceInput','encode-result','nativePhase','nativeError')){if(-not $dexText.Contains($symbol)){throw "Inference ownership fix or diagnostics missing: $symbol"}}}
        }
    }
}finally{$zip.Dispose()}
$badging | Set-Content -LiteralPath (Join-Path $output 'ApkBadging.txt') -Encoding UTF8
$permissions | Set-Content -LiteralPath (Join-Path $output 'ApkPermissions.txt') -Encoding UTF8
$manifest | Set-Content -LiteralPath (Join-Path $output 'ApkManifest.txt') -Encoding UTF8
$certificate | Set-Content -LiteralPath (Join-Path $output 'ApkCertificate.txt') -Encoding UTF8
$report=[ordered]@{result='passed';generatedUtc=[DateTime]::UtcNow.ToString('O');apk=$Apk;bytes=(Get-Item -LiteralPath $Apk).Length;sha256=(Get-FileHash -LiteralPath $Apk -Algorithm SHA256).Hash;modelSha256=$digest;modelStoredUncompressed=$stored;minimumSdk=26;abis=$abis;networkPermission=$false;scope='APK metadata/signature/model/license verification; not physical Android inference'}
$report | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $output 'ApkVerification.json') -Encoding UTF8
$report | ConvertTo-Json -Depth 4
