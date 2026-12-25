Unicode true
Name "GALIA Contabilidad HN"
OutFile "Instalar-GALIA.exe"
RequestExecutionLevel user
InstallDir "$LOCALAPPDATA\GALIA"
Icon "GALIA.ico"
Page instfiles
Section
SetOutPath "$INSTDIR"
File "GALIA.exe"
File "Guia.txt"
CreateShortcut "$DESKTOP\GALIA Contabilidad.lnk" "$INSTDIR\GALIA.exe"
CreateShortcut "$SMPROGRAMS\GALIA Contabilidad.lnk" "$INSTDIR\GALIA.exe"
WriteUninstaller "$INSTDIR\Desinstalar.exe"
SectionEnd
Section "Uninstall"
Delete "$DESKTOP\GALIA Contabilidad.lnk"
Delete "$SMPROGRAMS\GALIA Contabilidad.lnk"
Delete "$INSTDIR\Guia.txt"
Delete "$INSTDIR\GALIA.exe"
Delete "$INSTDIR\Desinstalar.exe"
SectionEnd


