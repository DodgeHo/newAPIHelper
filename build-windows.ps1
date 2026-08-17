param(
    [string]$Configuration = "Release",
    [string]$Runtime = "win-x64"
)

$ErrorActionPreference = "Stop"
$repoRoot = $PSScriptRoot
$project = Join-Path $repoRoot "Windows\newAPIHelper.Windows\newAPIHelper.Windows.csproj"
$output = Join-Path $repoRoot "dist\windows\$Runtime"
$localDotnet = Join-Path $env:LOCALAPPDATA "newAPIHelperDev\dotnet8\dotnet.exe"
$legacyLocalDotnet = Join-Path $env:LOCALAPPDATA "CodexHelperDev\dotnet8\dotnet.exe"

function Test-DotNet8([string]$candidate) {
    if (-not (Test-Path -LiteralPath $candidate)) { return $false }
    $sdks = & $candidate --list-sdks 2>$null
    return [bool]($sdks | Where-Object { $_ -match '^8\.' })
}

$dotnetCommand = Get-Command dotnet -ErrorAction SilentlyContinue
$dotnet = if ($dotnetCommand -and (Test-DotNet8 $dotnetCommand.Source)) {
    $dotnetCommand.Source
} elseif (Test-DotNet8 $localDotnet) {
    $localDotnet
} elseif (Test-DotNet8 $legacyLocalDotnet) {
    $legacyLocalDotnet
} else {
    $installer = Join-Path $env:TEMP "dotnet-install.ps1"
    Write-Host "Installing the .NET 8 SDK for the current user..."
    Invoke-WebRequest -Uri "https://dot.net/v1/dotnet-install.ps1" -OutFile $installer
    & powershell -NoProfile -ExecutionPolicy Bypass -File $installer -Channel 8.0 -Quality GA -Architecture x64 -InstallDir (Split-Path $localDotnet)
    if (-not (Test-DotNet8 $localDotnet)) { throw ".NET 8 SDK installation failed." }
    $localDotnet
}

$env:DOTNET_CLI_TELEMETRY_OPTOUT = "1"
& $dotnet publish $project -c $Configuration -r $Runtime --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=None -p:DebugSymbols=false -o $output
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$legacyExecutable = Join-Path $output "CodexHelper.exe"
if (Test-Path -LiteralPath $legacyExecutable) {
    Remove-Item -LiteralPath $legacyExecutable -Force
}

Write-Host "Windows build ready: $(Join-Path $output 'newAPIHelper.exe')"
