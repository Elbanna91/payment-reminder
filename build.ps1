# Builds dist\PaymentReminder.exe (WPF) using the C# compiler that ships with Windows (.NET Framework 4.x)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$fw   = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc  = Join-Path $fw 'csc.exe'
$src  = Get-ChildItem (Join-Path $root 'src') -Filter *.cs | ForEach-Object { $_.FullName }
$out  = Join-Path $root 'dist'
$exe  = Join-Path $out 'PaymentReminder.exe'
$ico  = Join-Path $root 'app.ico'
New-Item -ItemType Directory -Force $out | Out-Null

$common = @('/nologo', '/codepage:65001', '/target:winexe', '/optimize+', '/platform:anycpu',
            "/lib:$fw\WPF",
            '/r:System.dll', '/r:System.Core.dll', '/r:System.Drawing.dll', '/r:System.Xaml.dll',
            '/r:System.Windows.Forms.dll', '/r:System.Web.Extensions.dll',
            '/r:PresentationFramework.dll', '/r:PresentationCore.dll', '/r:WindowsBase.dll')

if (-not (Test-Path $ico)) {
    & $csc @common "/out:$exe" @src
    if ($LASTEXITCODE -ne 0) { throw 'Compile failed' }
    Start-Process -FilePath $exe -ArgumentList '--make-icon', "`"$ico`"" -Wait
}

& $csc @common "/win32icon:$ico" "/out:$exe" @src
if ($LASTEXITCODE -ne 0) { throw 'Compile failed' }
Write-Output "Built: $exe"
