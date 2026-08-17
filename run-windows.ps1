param(
    [Parameter(ValueFromRemainingArguments = $true)]
    [string[]]$AppArguments
)

$ErrorActionPreference = "Stop"
$repoRoot = $PSScriptRoot
$project = Join-Path $repoRoot "Windows\newAPIHelper.Windows\newAPIHelper.Windows.csproj"
$localDotnet = Join-Path $env:LOCALAPPDATA "newAPIHelperDev\dotnet8\dotnet.exe"
$legacyLocalDotnet = Join-Path $env:LOCALAPPDATA "CodexHelperDev\dotnet8\dotnet.exe"
$dotnetCommand = Get-Command dotnet -ErrorAction SilentlyContinue
$dotnet = if ($dotnetCommand -and ((& $dotnetCommand.Source --list-sdks) -match '^8\.')) {
    $dotnetCommand.Source
} elseif (Test-Path -LiteralPath $localDotnet) {
    $localDotnet
} elseif (Test-Path -LiteralPath $legacyLocalDotnet) {
    $legacyLocalDotnet
} else {
    throw "未找到 .NET 8 SDK。请先运行 .\build-windows.ps1。"
}

& $dotnet run --project $project -- @AppArguments
exit $LASTEXITCODE
