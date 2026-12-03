<#
.SYNOPSIS
    Publishes a clean, self-contained Windows x64 release package (.zip) of openBIS Label Studio
    ready to upload to GitHub Releases.
#>
[CmdletBinding()]
param(
    [string]$Version = "",
    [string]$OutputDir = ""
)

$ErrorActionPreference = "Stop"

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
if ([string]::IsNullOrWhiteSpace($OutputDir)) {
    $OutputDir = Join-Path $repoRoot "dist"
}

function Find-MSBuild {
    $vswhere = Join-Path ${env:ProgramFiles(x86)} "Microsoft Visual Studio\Installer\vswhere.exe"
    if (Test-Path $vswhere) {
        $found = & $vswhere -latest -requires Microsoft.Component.MSBuild -find "MSBuild\**\Bin\MSBuild.exe" | Select-Object -First 1
        if ($found -and (Test-Path $found)) {
            return $found
        }
    }

    $candidates = @(
        "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe",
        "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe",
        "C:\Program Files\Microsoft Visual Studio\2022\Professional\MSBuild\Current\Bin\MSBuild.exe",
        "C:\Program Files\Microsoft Visual Studio\2022\Enterprise\MSBuild\Current\Bin\MSBuild.exe",
        "C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\MSBuild\Current\Bin\MSBuild.exe"
    )
    foreach ($candidate in $candidates) {
        if (Test-Path $candidate) {
            return $candidate
        }
    }

    throw "Could not locate MSBuild.exe. Install Visual Studio or MSBuild Build Tools to publish."
}

$msbuild = Find-MSBuild
$csproj = Join-Path $repoRoot "OpenBISLabelStudio\OpenBISLabelStudio.csproj"

$packageBaseName = if ([string]::IsNullOrWhiteSpace($Version)) {
    "openBIS-Label-Studio-win-x64"
} else {
    $cleanVer = $Version.Trim().TrimStart("v", "V")
    "openBIS-Label-Studio-v$cleanVer-win-x64"
}

$stageRoot = Join-Path $OutputDir "stage"
$stageAppDir = Join-Path $stageRoot "openBISLabelStudio"
$zipPath = Join-Path $OutputDir "$packageBaseName.zip"

if (Test-Path $stageRoot) {
    Remove-Item -Recurse -Force $stageRoot
}
New-Item -ItemType Directory -Force -Path $stageAppDir | Out-Null
if (Test-Path $zipPath) {
    Remove-Item -Force $zipPath
}

Write-Host "Publishing self-contained Windows x64 Release build via $msbuild..."
$publishArg = "/p:PublishDir=$stageAppDir\"
& $msbuild $csproj `
    /t:Restore,Publish `
    /p:Configuration=Release `
    /p:Platform="Any CPU" `
    /p:RuntimeIdentifier=win-x64 `
    /p:SelfContained=true `
    /p:DebugType=none `
    /p:DebugSymbols=false `
    $publishArg `
    /m `
    /v:minimal

if ($LASTEXITCODE -ne 0) {
    throw "MSBuild Publish failed with exit code $LASTEXITCODE."
}

# Remove any sensitive/dev/backup artifacts from the published folder.
$blockedDirs = @("config", "__pycache__")
foreach ($dirName in $blockedDirs) {
    $dirPath = Join-Path $stageAppDir $dirName
    if (Test-Path $dirPath) {
        Remove-Item -Recurse -Force $dirPath
    }
}

$blockedFiles = @("openbis_config.json", "openbis_types.json", "printers_config.json", "openbis_results.json")
foreach ($fileName in $blockedFiles) {
    $filePath = Join-Path $stageAppDir $fileName
    if (Test-Path $filePath) {
        Remove-Item -Force $filePath
    }
}

Get-ChildItem -Path $stageAppDir -Filter "*.pdb" -Recurse -ErrorAction SilentlyContinue | Remove-Item -Force

# Keep only the 6 official .lbx templates in templates\.
$expectedTemplates = @(
    "template_small_box_12mm.lbx",
    "template_magnet_12mm.lbx",
    "template_flask_24mm.lbx",
    "template_molecule_box_12mm.lbx",
    "template_molecule_magnet_12mm.lbx",
    "template_molecule_flask_24mm.lbx"
)

$templatesDir = Join-Path $stageAppDir "templates"
if (-not (Test-Path $templatesDir)) {
    throw "Published folder is missing templates\ directory."
}

Get-ChildItem -Path $templatesDir -File | Where-Object { $expectedTemplates -notcontains $_.Name } | Remove-Item -Force

# Verify all required runtime files are present.
$requiredFiles = @(
    "OpenBISLabelStudio.exe",
    "openbis_fetch.py"
) + ($expectedTemplates | ForEach-Object { Join-Path "templates" $_ })

foreach ($relPath in $requiredFiles) {
    $fullPath = Join-Path $stageAppDir $relPath
    if (-not (Test-Path $fullPath)) {
        throw "Published package is missing required file: $relPath"
    }
}

Write-Host "Creating zip archive: $zipPath"
Compress-Archive -Path $stageAppDir -DestinationPath $zipPath -CompressionLevel Optimal -Force
Remove-Item -Recurse -Force $stageRoot

# Re-restore solution for normal Visual Studio Debug/Release builds without RID mismatch
& $msbuild (Join-Path $repoRoot "OpenBISLabelStudio.slnx") /t:Restore /p:Configuration=Debug /p:Platform="Any CPU" /m /v:quiet | Out-Null

$zipSizeMb = [Math]::Round((Get-Item $zipPath).Length / 1MB, 2)
Write-Host "Release package ready: $zipPath ($zipSizeMb MB)"
