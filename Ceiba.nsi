Unicode true
Name "Ceiba Contabilidad HN"
OutFile "Instalar-Ceiba.exe"
RequestExecutionLevel user
InstallDir "$LOCALAPPDATA\CeibaHN"
Page instfiles
Section
SetOutPath "$INSTDIR"
File "Ceiba.exe"
File "Guia.txt"
CreateShortcut "$DESKTOP\Ceiba Contabilidad.lnk" "$INSTDIR\Ceiba.exe"
CreateShortcut "$SMPROGRAMS\Ceiba Contabilidad.lnk" "$INSTDIR\Ceiba.exe"
WriteUninstaller "$INSTDIR\Desinstalar.exe"
SectionEnd
Section "Uninstall"
Delete "$DESKTOP\Ceiba Contabilidad.lnk"
Delete "$SMPROGRAMS\Ceiba Contabilidad.lnk"
Delete "$INSTDIR\Guia.txt"
Delete "$INSTDIR\Ceiba.exe"
Delete "$INSTDIR\Desinstalar.exe"
SectionEnd

