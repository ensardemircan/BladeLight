$ErrorActionPreference = 'Stop'
$bladeCompiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
Push-Location -LiteralPath $PSScriptRoot
try {
    & $bladeCompiler /nologo /codepage:65001 /optimize+ /target:winexe /out:BladeLight.exe /win32icon:BladeLight.ico /win32manifest:BladeLight.manifest /reference:System.Drawing.dll /reference:System.Windows.Forms.dll BladePlusIsik.cs BladeHidModeControl.cs BladeKeyboardPreview.cs
    if ($LASTEXITCODE -ne 0) { throw 'Blade Light build failed.' }
} finally {
    Pop-Location
}
