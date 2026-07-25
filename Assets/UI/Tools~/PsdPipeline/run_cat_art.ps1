param(
    [string]$InputPath = "C:\Users\Administrator\Desktop\Cat_ART.zip",
    [ValidateSet("top", "leaf", "all")]
    [string]$ExportLevel = "all",
    [switch]$IncludeHidden
)

$ErrorActionPreference = "Stop"
$toolDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$python = Join-Path $toolDir ".venv\Scripts\python.exe"
$pipeline = Join-Path $toolDir "psd_pipeline.py"

if (-not (Test-Path -LiteralPath $python)) {
    throw "Virtual environment not found. Run setup_environment.ps1 first."
}
if (-not (Test-Path -LiteralPath $InputPath)) {
    throw "Input not found: $InputPath"
}

$arguments = @($pipeline, $InputPath, "--export-level", $ExportLevel)
if ($IncludeHidden) {
    $arguments += "--include-hidden"
}

& $python @arguments
exit $LASTEXITCODE
