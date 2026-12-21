$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$Root = Split-Path -Parent $PSScriptRoot
$PluginFolderName = 'CaramelContentFramework'
$ExamplePackName = 'CozySnacks'
$PluginFiles = @(
    'CaramelContentFramework.dll',
    'CaramelContentFramework.pdb',
    'CaramelContentFramework.Core.dll',
    'CaramelContentFramework.Core.pdb'
)

function Invoke-Checked([string] $Description, [scriptblock] $Command) {
    Write-Host "== $Description"
    & $Command
    if ($LASTEXITCODE -ne 0) { throw "$Description failed with exit code $LASTEXITCODE" }
}

function New-Zip([string] $SourceFolder, [string] $ZipPath) {
    if (Test-Path $ZipPath) { Remove-Item $ZipPath }
    $source = (Resolve-Path $SourceFolder).Path.TrimEnd('\', '/')
    $archive = [System.IO.Compression.ZipFile]::Open($ZipPath, [System.IO.Compression.ZipArchiveMode]::Create)
    try {
        Get-ChildItem $source -Recurse -File | Sort-Object FullName | ForEach-Object {
            $entryName = $_.FullName.Substring($source.Length + 1).Replace('\', '/')
            [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $_.FullName, $entryName, [System.IO.Compression.CompressionLevel]::Optimal) | Out-Null
        }
    }
    finally {
        $archive.Dispose()
    }
}

Push-Location $Root
try {
    $pending = git status --porcelain
    if ($pending) { throw "Commit or stash your changes first; a release must match a commit." }

    $version = ([xml](Get-Content 'Directory.Build.props')).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
    if (-not $version) { throw 'Version not found in Directory.Build.props' }
    $pluginInfo = Get-Content 'src/CaramelContentFramework/PluginInfo.cs' -Raw
    if ($pluginInfo -notmatch [regex]::Escape("`"$version`"")) { throw "PluginInfo.cs does not say $version" }

    Invoke-Checked 'Core tests' { dotnet test tests/CaramelContentFramework.Core.Tests -c Release --nologo }
    Invoke-Checked 'Plugin build' { dotnet build src/CaramelContentFramework -c Release --nologo }
    Invoke-Checked 'Example pack validation' { dotnet run --project tools/PackValidator -c Release -- "examples/$ExamplePackName" }

    $outRoot = Join-Path $Root "artifacts/release/$version"
    if (Test-Path $outRoot) { Remove-Item $outRoot -Recurse -Force }
    $stage = Join-Path $outRoot 'stage'

    $pluginStage = Join-Path $stage "framework/BepInEx/plugins/$PluginFolderName"
    New-Item -ItemType Directory -Path $pluginStage -Force | Out-Null
    $buildOutput = 'src/CaramelContentFramework/bin/Release/netstandard2.1'
    foreach ($file in $PluginFiles) { Copy-Item (Join-Path $buildOutput $file) $pluginStage }
    Copy-Item 'LICENSE' $pluginStage

    $packStage = Join-Path $stage "pack/BepInEx/plugins/$ExamplePackName"
    New-Item -ItemType Directory -Path $packStage -Force | Out-Null
    Copy-Item "examples/$ExamplePackName/*" $packStage -Recurse

    $frameworkZip = Join-Path $outRoot "$PluginFolderName-$version.zip"
    $packZip = Join-Path $outRoot "$ExamplePackName-$version.zip"
    New-Zip (Join-Path $stage 'framework') $frameworkZip
    New-Zip (Join-Path $stage 'pack') $packZip
    Remove-Item $stage -Recurse -Force

    $sums = Get-ChildItem $outRoot -Filter '*.zip' | Sort-Object Name | ForEach-Object {
        "$((Get-FileHash $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant())  $($_.Name)"
    }
    Set-Content (Join-Path $outRoot 'SHA256SUMS.txt') $sums -Encoding ascii

    Write-Host "== Release $version ready in $outRoot"
    $sums | ForEach-Object { Write-Host $_ }
}
finally {
    Pop-Location
}
