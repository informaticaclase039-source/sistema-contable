Unicode true
Name "GALIA Contabilidad HN"
OutFile "Instalar-GALIA.exe"
RequestExecutionLevel user
InstallDir "$LOCALAPPDATA\GALIA"
Icon "GALIA.ico"
Page instfiles
Section
SetOutPath "$INSTDIR"
File /oname=GALIA.App.exe "GALIA.exe"
File "Inicio.exe"
Delete "$INSTDIR\proyecto.local"
File "Guia.txt"
CreateShortcut "$DESKTOP\GALIA Contabilidad.lnk" "$INSTDIR\Inicio.exe"
CreateShortcut "$SMPROGRAMS\GALIA Contabilidad.lnk" "$INSTDIR\Inicio.exe"
WriteUninstaller "$INSTDIR\Desinstalar.exe"
SectionEnd
Section "Uninstall"
Delete "$DESKTOP\GALIA Contabilidad.lnk"
Delete "$SMPROGRAMS\GALIA Contabilidad.lnk"
Delete "$INSTDIR\Guia.txt"
Delete "$INSTDIR\Inicio.exe"
Delete "$INSTDIR\GALIA.exe"
Delete "$INSTDIR\GALIA.App.exe"
Delete "$INSTDIR\GALIA.App.exe.anterior"
Delete "$INSTDIR\actualizando.lock"
Delete "$INSTDIR\actualizacion.log"
Delete "$INSTDIR\version.local"
Delete "$INSTDIR\proyecto.local"
Delete "$INSTDIR\Desinstalar.exe"
SectionEnd



