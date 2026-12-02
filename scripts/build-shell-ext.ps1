# SPDX-License-Identifier: AGPL-3.0-only
#
# Builds the Explorer context-menu handler `SyntetikaShell.dll` (x64). Windows 11 shows an
# IExplorerCommand handler in its modern context menu when the verb points at it through
# `ExplorerCommandHandler`; the classic menu uses the same object. Run from build-win.ps1
# (it needs the MSVC environment) or from a Developer PowerShell.
#
# Output: dist/shell-ext/SyntetikaShell.dll

param(
    [string]$OutDir = (Join-Path (Split-Path -Parent $PSScriptRoot) 'dist/shell-ext')
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$src = Join-Path $root 'src/shell-ext/SyntetikaShell.cpp'
$def = Join-Path $root 'src/shell-ext/SyntetikaShell.def'
$branding = Get-Content (Join-Path $root 'src/nota/src/managed/Nota.Application/Branding.cs') -Raw
$version = [regex]::Match($branding, 'ProductVersion\s*=\s*"([^"]+)"').Groups[1].Value
if (-not $version) { throw 'ProductVersion not found in Branding.cs' }
$parts = $version.Split('.')
if ($parts.Count -lt 3) { throw "ProductVersion '$version' is not major.minor.patch" }

if (-not (Get-Command rc.exe -ErrorAction SilentlyContinue) -or -not (Get-Command cl.exe -ErrorAction SilentlyContinue)) {
    throw 'rc.exe/cl.exe not found: run from build-win.ps1 or a Developer PowerShell.'
}
if (-not (Test-Path $src)) { throw "source not found: $src" }
if (-not (Test-Path $def)) { throw "def file not found: $def" }

$tmp = Join-Path $env:TEMP ('syntetika-shell-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force -Path $tmp | Out-Null
try {
    $rc = @"
#include <windows.h>
VS_VERSION_INFO VERSIONINFO
 FILEVERSION $($parts[0]),$($parts[1]),$($parts[2]),0
 PRODUCTVERSION $($parts[0]),$($parts[1]),$($parts[2]),0
 FILEFLAGSMASK 0x3fL
 FILEFLAGS 0x0L
 FILEOS VOS_NT_WINDOWS32
 FILETYPE VFT_DLL
 FILESUBTYPE VFT2_UNKNOWN
BEGIN
    BLOCK "StringFileInfo"
    BEGIN
        BLOCK "040904b0"
        BEGIN
            VALUE "CompanyName", "Syntetika"
            VALUE "FileDescription", "Syntetika Engine .nota context menu"
            VALUE "FileVersion", "$version"
            VALUE "InternalName", "SyntetikaShell"
            VALUE "OriginalFilename", "SyntetikaShell.dll"
            VALUE "ProductName", "Syntetika Engine"
            VALUE "ProductVersion", "$version"
        END
    END
    BLOCK "VarFileInfo"
    BEGIN
        VALUE "Translation", 0x409, 1200
    END
END
"@
    $rcPath = Join-Path $tmp 'shell-ext.rc'
    Set-Content -Path $rcPath -Value $rc -Encoding ascii

    Push-Location $tmp
    try {
        & rc.exe /nologo /fo (Join-Path $tmp 'shell-ext.res') $rcPath
        if ($LASTEXITCODE -ne 0) { throw 'rc.exe failed' }

        New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
        & cl.exe /nologo /O2 /MT /std:c++17 /EHsc /DUNICODE /D_UNICODE /LD $src `
            /link /DLL "/DEF:$def" "/OUT:$OutDir\SyntetikaShell.dll" `
            (Join-Path $tmp 'shell-ext.res') shell32.lib ole32.lib shlwapi.lib user32.lib
        if ($LASTEXITCODE -ne 0) { throw 'cl.exe failed' }
    }
    finally {
        Pop-Location
    }
    Write-Host "==> shell extension: $(Join-Path $OutDir 'SyntetikaShell.dll')"
}
finally {
    Remove-Item -Recurse -Force $tmp -ErrorAction SilentlyContinue
}
