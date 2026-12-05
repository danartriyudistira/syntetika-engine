# Runs the built product with its identity. The launcher sets SYNTETIKA_PRODUCT=1 for
# installed builds; this does the same for a dev build started straight from Nota.App.exe.
$root = Split-Path -Parent $PSScriptRoot
$exe = Join-Path $root 'src/nota/src/managed/Nota.App/bin/Release/net10.0/Nota.App.exe'
if (-not (Test-Path $exe)) {
    throw "Nota.App.exe not found. Run scripts/build-win.ps1 first."
}
$env:SYNTETIKA_PRODUCT = '1'
& $exe @args
