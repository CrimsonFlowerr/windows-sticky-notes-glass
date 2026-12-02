param([switch]$Run, [string]$OutputDirectory = "build")
$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
if (!(Test-Path -LiteralPath $compiler)) {
    throw 'The 64-bit .NET Framework 4.x compiler was not found.'
}

$output = Join-Path $PSScriptRoot $OutputDirectory
New-Item -ItemType Directory -Force -Path $output | Out-Null
$exe = Join-Path $output 'PastelNotes.exe'
$references = @('WindowsBase', 'PresentationCore', 'PresentationFramework') | ForEach-Object {
    '/reference:' + (Join-Path $framework "WPF\$_.dll")
}
$icon = Join-Path $output 'PastelNotes.ico'
& (Join-Path $PSScriptRoot 'make-icon.ps1') -Path $icon
$sources = @('PastelNotes.cs', 'Glass.cs', 'Windows.cs') | ForEach-Object { Join-Path $PSScriptRoot $_ }
& $compiler /nologo /target:winexe /optimize+ /codepage:65001 "/out:$exe" "/win32icon:$icon" ("/win32manifest:" + (Join-Path $PSScriptRoot "app.manifest")) ("/reference:" + (Join-Path $framework "System.Xaml.dll")) /reference:System.Drawing.dll /reference:System.Windows.Forms.dll $references $sources
if ($LASTEXITCODE -ne 0) { throw "Build failed with exit code $LASTEXITCODE." }
Write-Output $exe
if ($Run) { Start-Process -FilePath $exe }





