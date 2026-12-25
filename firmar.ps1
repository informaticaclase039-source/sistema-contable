param([string]$Version)
$ErrorActionPreference="Stop"
$dir=Join-Path $PWD "salida"
Push-Location $dir
try{
 if([Reflection.AssemblyName]::GetAssemblyName("$dir\GALIA.exe").Version.ToString(3) -ne $Version){throw 'Versión incorrecta'}
 if($env:GALIA_RELEASE_KEY){
 $rsa=New-Object Security.Cryptography.RSACryptoServiceProvider
 $rsa.PersistKeyInCsp=$false
 $rsa.ImportCspBlob([Convert]::FromBase64String($env:GALIA_RELEASE_KEY))
 if([Convert]::ToBase64String($rsa.ExportCspBlob($false)) -cne (Get-Content clave-publica.txt -Raw).Trim()){throw "Clave incorrecta"}
 $sha=[Security.Cryptography.SHA256]::Create()
 $hash=[Convert]::ToBase64String($sha.ComputeHash([IO.File]::ReadAllBytes("$dir\GALIA.exe")))
 $msg="$Version.0|$hash"
 $sig=[Convert]::ToBase64String($rsa.SignData([Text.Encoding]::ASCII.GetBytes($msg),"SHA256"))
 "$msg|$sig" | Set-Content galia.txt -Encoding ASCII
 $rsa.Dispose()
 }
}finally{Pop-Location}
