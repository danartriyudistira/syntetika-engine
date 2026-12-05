# Vendors one component source snapshot into the product.
#
#   .\scripts\vendor-component.ps1 -Component audio  -Ref audio-v1.0.3-pre.39 -Force
#   .\scripts\vendor-component.ps1 -Component visual -Ref visual-v0.1.5       -Force
#
# The component repo is the source of truth. This script mirrors it into src\nota or
# src\openvj, excluding build output. It does not commit; update components.json and commit
# with "Vendor audio <ref>" / "Vendor visual <ref>".

[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidateSet('audio', 'visual')]
    [string]$Component,

    [string]$Ref = 'main',

    [switch]$Force
)

$ErrorActionPreference = 'Stop'

$components = @{
    audio = @{
        Repo   = 'https://github.com/danartriyudistira/syntetika-audio.git'
        Dest   = 'src/nota'
        Marker = 'Nota.sln'
    }
    visual = @{
        Repo   = 'https://github.com/danartriyudistira/syntetika-visual.git'
        Dest   = 'src/openvj'
        Marker = 'Cargo.toml'
    }
}

$spec = $components[$Component]
$root = Split-Path -Parent $PSScriptRoot
$dest = Join-Path $root $spec.Dest

if (-not $Force) {
    throw "Refusing to replace $($spec.Dest). Re-run with -Force after checking the component ref '$Ref'."
}

$temp = Join-Path $env:TEMP ("syntetika-vendor-$Component-" + [guid]::NewGuid().ToString('N'))
try {
    Write-Host "==> cloning $($spec.Repo) at $Ref"
    git clone --depth 1 --branch $Ref $spec.Repo $temp
    if ($LASTEXITCODE -ne 0) {
        # Ref may be a commit hash: clone the default branch, then fetch that commit.
        if (Test-Path $temp) { Remove-Item $temp -Recurse -Force }
        git clone --depth 1 $spec.Repo $temp
        if ($LASTEXITCODE -ne 0) { throw 'git clone failed' }
        git -C $temp fetch --depth 1 origin $Ref
        if ($LASTEXITCODE -ne 0) { throw "git fetch failed for '$Ref'" }
        git -C $temp checkout --detach FETCH_HEAD
        if ($LASTEXITCODE -ne 0) { throw "git checkout failed for '$Ref'" }
    }

    if (-not (Test-Path (Join-Path $temp $spec.Marker))) {
        throw "the clone has no $($spec.Marker); refusing to vendor an unexpected repository"
    }

    $commit = (& git -C $temp rev-parse HEAD).Trim()
    Write-Host "==> mirroring into $($spec.Dest)"
    robocopy $temp $dest /MIR /XD .git target bin obj build node_modules /NFL /NDL /NJH /NJS /NP
    if ($LASTEXITCODE -ge 8) { throw "robocopy failed with exit code $LASTEXITCODE" }

    Write-Host "Vendored $Component at $commit"
    Write-Host "Next: update components.json and commit 'Vendor $Component $Ref'."
}
finally {
    if (Test-Path $temp) { Remove-Item $temp -Recurse -Force -ErrorAction SilentlyContinue }
}
