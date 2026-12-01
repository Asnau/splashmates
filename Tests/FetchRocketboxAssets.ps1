$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$commit = '0943055db6ec570bcef9f2c8b41c9e5467c808f9'
$prefix = "https://raw.githubusercontent.com/microsoft/Microsoft-Rocketbox/$commit/"
$destinationRoot = Join-Path $root 'Assets/ThirdParty/Rocketbox'
$files = [ordered]@{
    'LICENSE.md' = 'LICENSE.md'
    'Assets/Avatars/Adults/Male_Adult_01/Export/Male_Adult_01.fbx' = 'Models/Male_Adult_01.fbx'
    'Assets/Avatars/Adults/Male_Adult_01/Textures/m002_body_color.tga' = 'Textures/m002_body_color.tga'
    'Assets/Avatars/Adults/Male_Adult_01/Textures/m002_head_color.tga' = 'Textures/m002_head_color.tga'
    'Assets/Avatars/Adults/Male_Adult_01/Textures/m002_opacity_color.tga' = 'Textures/m002_opacity_color.tga'
    'Assets/Animations/all_animations_max_motextr_static/m_idle_breathe_01.max.fbx' = 'Animations/Idle.fbx'
    'Assets/Animations/all_animations_max_motextr_xy/m_walk_neutral.max.fbx' = 'Animations/Walk.fbx'
}
$manifest = @()
foreach ($entry in $files.GetEnumerator()) {
    $destination = Join-Path $destinationRoot $entry.Value
    New-Item -ItemType Directory -Path (Split-Path -Parent $destination) -Force | Out-Null
    if (-not (Test-Path -LiteralPath $destination)) {
        $staging = Join-Path $root ('Builds/Downloads/Rocketbox/' + $entry.Value)
        New-Item -ItemType Directory -Path (Split-Path -Parent $staging) -Force | Out-Null
        Invoke-WebRequest -UseBasicParsing -Uri ($prefix + $entry.Key) -OutFile $staging -TimeoutSec 180
        Move-Item -LiteralPath $staging -Destination $destination
    }
    $manifest += [ordered]@{ source = $prefix + $entry.Key; localPath = 'Assets/ThirdParty/Rocketbox/' + $entry.Value;
        bytes = (Get-Item -LiteralPath $destination).Length; sha256 = (Get-FileHash -LiteralPath $destination -Algorithm SHA256).Hash }
    Write-Output ('Fetched ' + $entry.Value)
}
[ordered]@{ repository = 'https://github.com/microsoft/Microsoft-Rocketbox'; commit = $commit; license = 'MIT'; files = $manifest } |
    ConvertTo-Json -Depth 6 | Set-Content (Join-Path $destinationRoot 'SOURCE_MANIFEST.json') -Encoding UTF8
$notices = Join-Path $root 'Assets/StreamingAssets/ThirdParty'
New-Item -ItemType Directory -Path $notices -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $destinationRoot 'LICENSE.md') -Destination (Join-Path $notices 'Rocketbox-LICENSE.txt')
