param([string]$Version="0.2.18")
$ErrorActionPreference="Stop"
if($Version -notmatch '^0\.2\.\d+$'){throw 'Version incorrecta'}
$csc="C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$nsis="$env:LOCALAPPDATA\electron-builder\Cache\nsis\nsis-3.0.4.1\makensis.exe"
if(!(Test-Path $nsis)){$nsis="C:\Program Files (x86)\NSIS\makensis.exe"}
$dir=Join-Path $PWD "salida"
New-Item -ItemType Directory -Force $dir | Out-Null
Copy-Item GALIA.ico,GALIA.manifest,Inicio.cs,GALIA.nsi,clave-publica.txt,ConfigurarLocal.nsi $dir
foreach($file in 'GALIA.cs','Guia.txt'){
 (Get-Content $file -Raw -Encoding UTF8).Replace("0.2.18",$Version) | Set-Content "$dir\$file" -Encoding UTF8
}
Push-Location $dir
try{
 & $csc /nologo /target:winexe /win32icon:GALIA.ico /win32manifest:GALIA.manifest /out:GALIA.exe GALIA.cs
 if($LASTEXITCODE){throw "Compilar GALIA"}
 & $csc /nologo /target:winexe /win32icon:GALIA.ico /resource:clave-publica.txt /out:Inicio.exe Inicio.cs
 if($LASTEXITCODE){throw "Compilar Inicio"}
 $test=Start-Process .\GALIA.exe -ArgumentList prueba -WindowStyle Hidden -Wait -PassThru
 if($test.ExitCode){throw "Prueba $($test.ExitCode)"}
 foreach($script in "GALIA.nsi","ConfigurarLocal.nsi"){
 & $nsis /V2 $script
 if($LASTEXITCODE){throw "NSIS $script"}
 }
}finally{Pop-Location}
