param(
    [string]$GameRoot = $env:SPT_ROOT,
    [switch]$Test,
    [switch]$PackageOnly,
    [switch]$IncludeLogos
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

if ($Test) {
    foreach ($project in Get-ChildItem "$PSScriptRoot/Tests/*/*.csproj") {
        dotnet run --project $project.FullName -c Release
        if ($LASTEXITCODE) { throw "Failed test project $($project.Name)" }
    }
    return
}

if (!$PackageOnly) {
    if (!$GameRoot) { throw 'Set SPT_ROOT or pass -GameRoot with your SPT installation path.' }
    $GameRoot = (Resolve-Path -LiteralPath $GameRoot).Path.TrimEnd('\', '/')
    foreach ($file in 'BepInEx/interop/Assembly-CSharp.dll', 'SPT_Runtime/SPTarkov.Server.Core.dll') {
        if (!(Test-Path -LiteralPath "$GameRoot/$file")) { throw "Missing $file. Check the SPT path and start the game once." }
    }
    # Building Brands also builds its FleaUI.Client project reference.
    foreach ($project in 'BrandAddon', 'Server', 'KitchenItemStudio') {
        dotnet build "$PSScriptRoot/$project" -c Release "-p:GameRoot=$GameRoot" -warnaserror
        if ($LASTEXITCODE) { throw "Build failed for $project" }
    }
}

Add-Type -AssemblyName System.IO.Compression.FileSystem
$dist = Join-Path $PSScriptRoot 'dist'
New-Item -ItemType Directory -Force -Path $dist | Out-Null
if ($IncludeLogos -and !(Test-Path "$PSScriptRoot/BrandAddon/Assets/*.png")) {
    throw 'No local PNGs in BrandAddon/Assets.'
}

function Get-ReleaseBinary([string]$Project, [string]$Assembly) {
    $path = "$PSScriptRoot/$Project/bin/Release/net10.0/$Assembly.dll"
    return Get-Item -LiteralPath $path
}

function Write-ModArchive([string]$Name, [string]$Project, [string]$Assembly) {
    $dll = Get-ReleaseBinary $Project $Assembly
    $version = $dll.VersionInfo.FileVersion -replace '\.0$', ''
    $folder = "BepInEx/plugins/$Name"
    $entries = [ordered]@{
        "$folder/$($dll.Name)" = $dll.FullName
        "$folder/LICENSE" = "$PSScriptRoot/LICENSE"
    }
    if ($Name -eq 'FleaUI') {
        $server = Get-ReleaseBinary 'Server' 'FleaUI.Server'
        if ($server.VersionInfo.FileVersion -ne $dll.VersionInfo.FileVersion) { throw 'FleaUI versions differ' }
        $entries['SPT_Runtime/user/mods/FleaUI/FleaUI.Server.dll'] = $server.FullName
        $entries['SPT_Runtime/user/mods/FleaUI/LICENSE'] = "$PSScriptRoot/LICENSE"
        foreach ($icon in Get-ChildItem "$PSScriptRoot/Client/Assets/Icons/*.png") {
            $entries["$folder/Assets/Icons/$($icon.Name)"] = $icon.FullName
        }
    }
    if ($Name -eq 'FleaUI.Brands') {
        foreach ($data in 'items', 'brands', 'contrast-brands', 'logo-styles', 'brand-name-rules', 'name-fallback-exclusions') {
            $entries["$folder/$data.json"] = "$PSScriptRoot/BrandAddon/$data.json"
        }
        if ($IncludeLogos) {
            foreach ($logo in Get-ChildItem "$PSScriptRoot/BrandAddon/Assets/*.png") {
                $entries["$folder/Assets/$($logo.Name)"] = $logo.FullName
            }
            if (Test-Path "$PSScriptRoot/BrandAddon/LOGO-SOURCES.md") {
                $entries["$folder/LOGO-SOURCES.md"] = "$PSScriptRoot/BrandAddon/LOGO-SOURCES.md"
            }
        }
    }
    $suffix = if ($Name -eq 'FleaUI.Brands' -and $IncludeLogos) { '-local' } else { '' }
    $target = "$dist/$Name-$version$suffix.zip"
    $temp = "$target.$([guid]::NewGuid()).tmp"
    $zip = [IO.Compression.ZipFile]::Open($temp, 'Create')
    try {
        foreach ($entry in $entries.GetEnumerator()) {
            [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $entry.Value, $entry.Key) | Out-Null
        }
    } finally { $zip.Dispose() }
    Move-Item -LiteralPath $temp -Destination $target -Force
    Write-Host "Created $target ($($entries.Count) files)"
}

Write-ModArchive 'FleaUI' 'Client' 'FleaUI.Client'
Write-ModArchive 'FleaUI.Brands' 'BrandAddon' 'FleaUI.Brands'
Write-ModArchive 'KitchenItemStudio' 'KitchenItemStudio' 'KitchenItemStudio'
