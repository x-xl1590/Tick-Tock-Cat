param(
    [string]$PythonExe = ""
)

$ErrorActionPreference = "Stop"
$toolDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$venvPython = Join-Path $toolDir ".venv\Scripts\python.exe"

if (-not $PythonExe) {
    $knownPython = "C:\Users\Administrator\AppData\Local\Programs\Python\Python312\python.exe"
    if (Test-Path -LiteralPath $knownPython) {
        $PythonExe = $knownPython
    } else {
        $command = Get-Command python -ErrorAction SilentlyContinue
        if ($command) {
            $PythonExe = $command.Source
        }
    }
}

if (-not $PythonExe -or -not (Test-Path -LiteralPath $PythonExe)) {
    throw "Python 3.12 was not found. Install it first, or pass -PythonExe with an absolute path."
}

if (-not (Test-Path -LiteralPath $venvPython)) {
    & $PythonExe -m venv (Join-Path $toolDir ".venv")
}

& $venvPython -m pip install --disable-pip-version-check -r (Join-Path $toolDir "requirements.txt")
& $venvPython -c "import psd_tools, PIL; print('psd-tools=' + psd_tools.__version__); print('Pillow=' + PIL.__version__)"

Write-Host "Environment ready: $venvPython"
