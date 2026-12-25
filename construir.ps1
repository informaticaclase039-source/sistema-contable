& C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:winexe /win32icon:GALIA.ico /out:GALIA.exe GALIA.cs
if($LASTEXITCODE){throw "Compilación"}
$test=Start-Process .\GALIA.exe -ArgumentList prueba -WindowStyle Hidden -Wait -PassThru
if($test.ExitCode){throw "Prueba $($test.ExitCode)"}
& "$env:LOCALAPPDATA\electron-builder\Cache\nsis\nsis-3.0.4.1\makensis.exe" /V2 GALIA.nsi
Get-Item Instalar-GALIA.exe

