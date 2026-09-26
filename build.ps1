param(
    [Parameter(Mandatory = $true)][string]$SptPath,
    [ValidateSet('Debug', 'Release')][string]$Configuration = 'Release',
    [switch]$PrepareOnly
)
$ErrorActionPreference = 'Stop'
$repoPath = $PSScriptRoot
$installationPath = (Resolve-Path -LiteralPath $SptPath).Path
$cecilPath = Join-Path $installationPath 'BepInEx/core/Mono.Cecil.dll'
if (!(Test-Path -LiteralPath $cecilPath)) { throw "Mono.Cecil.dll not found in the specified SPT installation." }
Push-Location $repoPath
try {
    dotnet build tools/PrepareReferences/PrepareReferences.csproj -c Release --configfile NuGet.Config "-p:CecilPath=$cecilPath" --nologo
    if ($LASTEXITCODE -ne 0) { throw 'Reference preparation tool did not build.' }
    dotnet tools/PrepareReferences/bin/Release/net8.0/PrepareReferences.dll $installationPath $repoPath
    if ($LASTEXITCODE -ne 0) { throw 'Reference preparation failed.' }
    if ($PrepareOnly) { return }
    dotnet build TarkovVR.csproj -c $Configuration --configfile NuGet.Config --nologo
    if ($LASTEXITCODE -ne 0) { throw 'SPT-VR build failed.' }
    $packagePath = Join-Path $repoPath '.build/package/BepInEx/plugins/sptvr'
    New-Item -ItemType Directory -Force -Path $packagePath | Out-Null
    foreach ($name in @('SPT-VR.dll', 'SPT-VR-FikaSync.dll')) {
        Copy-Item -LiteralPath (Join-Path $repoPath "bin/$Configuration/netstandard2.1/$name") -Destination $packagePath
    }
    Write-Host "Plugin-only update package: $packagePath"
    Write-Host 'No files have been copied into your SPT installation. Retain the v1.3 release assets and VR runtime files.'
} finally { Pop-Location }
