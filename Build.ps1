$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$compiler = "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$meta = Get-ChildItem 'C:\Program Files (x86)\Windows Kits\10\UnionMetadata\10.*\Windows.winmd' | Sort-Object FullName -Descending | Select-Object -First 1
if (!$meta) { throw 'Rebuilding requires a Windows 10 or 11 SDK.' }
$refs = @('/r:System.Runtime.dll','/r:System.Runtime.WindowsRuntime.dll',"/r:$($meta.FullName)",'/r:System.Web.Extensions.dll','/r:System.Drawing.dll','/r:System.Windows.Forms.dll')
$code = @('Watch.cs','Concert.cs','Effects.cs','Visual.cs','Radar.cs','Merchant.cs')
& $compiler /nologo /platform:x64 @refs /main:SolWatch.MakeIcon /out:MakeIcon.exe @code MakeIcon.cs
if ($LASTEXITCODE -ne 0) { throw 'Icon compile failed.' }
.\MakeIcon.exe
if ($LASTEXITCODE -ne 0) { throw 'Icon build failed.' }
& $compiler /nologo /platform:x64 @refs /optimize+ /target:winexe /win32icon:SolWatch.ico /out:SolWatch.exe @code
if ($LASTEXITCODE -ne 0) { throw 'App compile failed.' }
Write-Output 'Built SolWatch.exe'
if ($args -contains '-Test') {
    & $compiler /nologo /platform:x64 @refs /out:Check.exe Radar.cs Checks.cs
    if ($LASTEXITCODE -ne 0) { throw 'Test compile failed.' }
    .\Check.exe
    if ($LASTEXITCODE -ne 0) { throw 'Biome checks failed.' }
    & $compiler /nologo /platform:x64 @refs /out:OcrTest.exe Merchant.cs OCRTests.cs
    if ($LASTEXITCODE -ne 0) { throw 'OCR compile failed.' }
    .\OcrTest.exe
    if ($LASTEXITCODE -ne 0) { throw 'OCR checks failed.' }
    & $compiler /nologo /platform:x64 @refs /main:SolWatch.VisualTests /out:VisualTests.exe @code VisualTests.cs
    if ($LASTEXITCODE -ne 0) { throw 'Visual test compile failed.' }
    .\VisualTests.exe
    if ($LASTEXITCODE -ne 0) { throw 'Visual tests failed.' }
}