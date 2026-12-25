Unicode true
Name "GALIA | Actualizaciones locales de desarrollo"
OutFile "Configurar-GALIA-Local.exe"
RequestExecutionLevel user
InstallDir "$LOCALAPPDATA\GALIA"
Icon "GALIA.ico"
Page instfiles
Section
IfFileExists "$EXEDIR\GALIA.cs" 0 falta
IfFileExists "$EXEDIR\GALIA.ico" 0 falta
MessageBox MB_YESNO|MB_DEFBUTTON2 "¿Conectar GALIA con el código de $EXEDIR? Se compilará y ejecutará automáticamente al abrir y cerrar desde los accesos directos. Use solo una carpeta de confianza." IDYES instalar
Quit
instalar:
SetOutPath "$INSTDIR"
File "Inicio.exe"
FileOpen $0 "$INSTDIR\proyecto.local" w
FileWriteUTF16LE /BOM $0 "$EXEDIR"
FileClose $0
ExecWait '"$INSTDIR\Inicio.exe" comprobar' $1
IntCmp $1 0 listo fallo fallo
listo:
CreateShortCut "$DESKTOP\GALIA Contabilidad.lnk" "$INSTDIR\Inicio.exe"
CreateShortCut "$SMPROGRAMS\GALIA Contabilidad.lnk" "$INSTDIR\Inicio.exe"
Goto fin
fallo:
MessageBox MB_OK "No se pudo validar la actualización. Revise actualizacion.log en $INSTDIR."
Abort
falta:
MessageBox MB_OK "Ejecute el configurador desde la carpeta del proyecto junto a GALIA.cs y GALIA.ico."
Abort
fin:
SectionEnd
