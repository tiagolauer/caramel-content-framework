$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$Root = Split-Path -Parent $PSScriptRoot
$PluginFolderName = 'CaramelContentFramework'
$ExamplePackName = 'CozySnacks'
$PacksFolder = 'packs'
$CliRuntime = 'win-x64'
$CliFileName = 'ccf.exe'
$PluginFiles = @(
    'CaramelContentFramework.dll',
    'CaramelContentFramework.pdb',
    'CaramelContentFramework.Core.dll',
    'CaramelContentFramework.Core.pdb'
)
$BepInExVersion = '5.4.23.6'
$BepInExZipName = "BepInEx_win_x64_$BepInExVersion.zip"
$BepInExUrl = "https://github.com/BepInEx/BepInEx/releases/download/v$BepInExVersion/$BepInExZipName"
$BepInExSha256 = '6c57a714a892efb4e9e1fef63d608a3391f30ec984031c465404e4ee381a0755'

function Get-BepInEx([string] $CacheFolder) {
    New-Item -ItemType Directory -Path $CacheFolder -Force | Out-Null
    $zip = Join-Path $CacheFolder $BepInExZipName
    if (-not (Test-Path $zip)) {
        Write-Host "== Downloading $BepInExZipName"
        Invoke-WebRequest -Uri $BepInExUrl -OutFile $zip -UseBasicParsing
    }

    $hash = (Get-FileHash $zip -Algorithm SHA256).Hash.ToLowerInvariant()
    if ($hash -ne $BepInExSha256) {
        Remove-Item $zip
        throw "$BepInExZipName has SHA-256 $hash, expected $BepInExSha256"
    }

    return $zip
}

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
    Invoke-Checked 'Example pack validation' { dotnet run --project tools/Cli -c Release -- validate "examples/$ExamplePackName" }
    $packs = @(Get-ChildItem $PacksFolder -Directory -ErrorAction SilentlyContinue | Sort-Object Name)
    foreach ($pack in $packs) {
        Invoke-Checked "Pack validation: $($pack.Name)" { dotnet run --project tools/Cli -c Release --no-build -- validate $pack.FullName }
    }

    $outRoot = Join-Path $Root "artifacts/release/$version"
    if (Test-Path $outRoot) { Remove-Item $outRoot -Recurse -Force }
    $stage = Join-Path $outRoot 'stage'

    $cliStage = Join-Path $stage 'cli'
    Invoke-Checked 'Author tool build' { dotnet publish tools/Cli -c Release -r $CliRuntime -p:NativeCli=true -o $cliStage --nologo }
    $cli = Join-Path $cliStage $CliFileName
    $sample = Join-Path $stage 'cli-check'
    Invoke-Checked 'Author tool: new-pack' { & $cli new-pack release.check --out $sample }
    Invoke-Checked 'Author tool: validate' { & $cli validate $sample }
    Remove-Item $sample -Recurse -Force
    Get-ChildItem $cliStage -Exclude $CliFileName | Remove-Item -Recurse -Force
    Copy-Item 'LICENSE' $cliStage
    Copy-Item 'tools/Cli/README.txt' $cliStage

    $pluginStage = Join-Path $stage "framework/BepInEx/plugins/$PluginFolderName"
    New-Item -ItemType Directory -Path $pluginStage -Force | Out-Null
    $buildOutput = 'src/CaramelContentFramework/bin/Release/netstandard2.1'
    foreach ($file in $PluginFiles) { Copy-Item (Join-Path $buildOutput $file) $pluginStage }
    Copy-Item 'LICENSE' $pluginStage

    $packStage = Join-Path $stage "pack/BepInEx/plugins/$ExamplePackName"
    New-Item -ItemType Directory -Path $packStage -Force | Out-Null
    Copy-Item "examples/$ExamplePackName/*" $packStage -Recurse

    $bundleStage = Join-Path $stage 'bundle'
    [System.IO.Compression.ZipFile]::ExtractToDirectory((Get-BepInEx (Join-Path $Root 'artifacts/cache')), $bundleStage)
    Copy-Item (Join-Path $stage 'framework/BepInEx/plugins') (Join-Path $bundleStage 'BepInEx') -Recurse
    $licenseStage = Join-Path $bundleStage 'BepInEx/licenses'
    New-Item -ItemType Directory -Path $licenseStage -Force | Out-Null
    Copy-Item 'tools/bundle/licenses/*' $licenseStage
    Copy-Item 'tools/bundle/THIRD-PARTY-NOTICES.txt' (Join-Path $bundleStage 'BepInEx')

    $frameworkZip = Join-Path $outRoot "$PluginFolderName-$version.zip"
    $bundleZip = Join-Path $outRoot "$PluginFolderName-$version-with-BepInEx.zip"
    $packZip = Join-Path $outRoot "$ExamplePackName-$version.zip"
    New-Zip (Join-Path $stage 'framework') $frameworkZip
    New-Zip $bundleStage $bundleZip
    New-Zip (Join-Path $stage 'pack') $packZip
    New-Zip $cliStage (Join-Path $outRoot "ccf-$version-$CliRuntime.zip")

    foreach ($pack in $packs) {
        $packVersion = (Get-Content (Join-Path $pack.FullName 'ccf-pack.json') -Raw | ConvertFrom-Json).version
        $contentStage = Join-Path $stage "packs/$($pack.Name)/BepInEx/plugins/$($pack.Name)"
        New-Item -ItemType Directory -Path $contentStage -Force | Out-Null
        Copy-Item (Join-Path $pack.FullName '*') $contentStage -Recurse
        New-Zip (Join-Path $stage "packs/$($pack.Name)") (Join-Path $outRoot "$($pack.Name)-$packVersion.zip")
    }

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
