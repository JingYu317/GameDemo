Unicode true
!include "MUI2.nsh"
!include "x64.nsh"

!define GAME "失控车间"
!define GAME_EXE "失控车间.exe"
!define REMOVE_EXE "卸载失控车间.exe"
!define APP_KEY "Software\NightShiftDemo\NightShiftScrapper"
!define UNINSTALL_KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\NightShiftScrapperPreview"

Name "${GAME}"
Caption "${GAME} ${GAME_VERSION} 试玩版"
BrandingText "${GAME} · Windows"
OutFile "${OUTPUT_FILE}"
InstallDir "$LOCALAPPDATA\Programs\NightShiftScrapper"
InstallDirRegKey HKCU "${APP_KEY}" "InstallDir"
RequestExecutionLevel user
CRCCheck force
SetCompressor /SOLID lzma
SetCompressorDictSize 16
AllowSkipFiles off

VIProductVersion "${GAME_VERSION}.0"
VIAddVersionKey /LANG=2052 "ProductName" "${GAME}"
VIAddVersionKey /LANG=2052 "ProductVersion" "${GAME_VERSION}"
VIAddVersionKey /LANG=2052 "FileVersion" "${GAME_VERSION}"
VIAddVersionKey /LANG=2052 "FileDescription" "${GAME} Windows 试玩安装程序"
VIAddVersionKey /LANG=2052 "CompanyName" "NightShiftDemo"

!define MUI_ICON "${SETUP_ICON}"
!define MUI_UNICON "${SETUP_ICON}"
!define MUI_ABORTWARNING
!define MUI_WELCOMEPAGE_TITLE "安装《${GAME}》"
!define MUI_WELCOMEPAGE_TEXT "把 ${GAME_VERSION} 试玩版安装到当前 Windows 帐户。$\r$\n$\r$\n点击「下一步」选择安装位置。"
!define MUI_FINISHPAGE_RUN "$INSTDIR\${GAME_EXE}"
!define MUI_FINISHPAGE_RUN_TEXT "启动《${GAME}》"

!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "SimpChinese"

Function .onInit
    SetShellVarContext current
    ${IfNot} ${RunningX64}
        MessageBox MB_ICONSTOP|MB_OK "《${GAME}》试玩版需要 64 位 Windows。" /SD IDOK
        SetErrorLevel 2
        Abort
    ${EndIf}
FunctionEnd

Section "${GAME}"
    !include "${INSTALL_MANIFEST}"
    SetOutPath "$INSTDIR"
    WriteUninstaller "$INSTDIR\${REMOVE_EXE}"
    CreateShortCut "$SMPROGRAMS\${GAME}.lnk" "$INSTDIR\${GAME_EXE}"
    WriteRegStr HKCU "${APP_KEY}" "InstallDir" "$INSTDIR"
    WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayName" "${GAME}（试玩版）"
    WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayVersion" "${GAME_VERSION}"
    WriteRegStr HKCU "${UNINSTALL_KEY}" "Publisher" "NightShiftDemo"
    WriteRegStr HKCU "${UNINSTALL_KEY}" "InstallLocation" "$INSTDIR"
    WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayIcon" "$INSTDIR\${GAME_EXE},0"
    WriteRegStr HKCU "${UNINSTALL_KEY}" "UninstallString" '$\"$INSTDIR\${REMOVE_EXE}$\"'
    WriteRegDWORD HKCU "${UNINSTALL_KEY}" "EstimatedSize" ${INSTALL_SIZE_KB}
    WriteRegDWORD HKCU "${UNINSTALL_KEY}" "NoModify" 1
    WriteRegDWORD HKCU "${UNINSTALL_KEY}" "NoRepair" 1
SectionEnd

Section "Uninstall"
    SetShellVarContext current
    !include "${UNINSTALL_MANIFEST}"
    Delete "$SMPROGRAMS\${GAME}.lnk"
    DeleteRegKey HKCU "${UNINSTALL_KEY}"
    DeleteRegKey HKCU "${APP_KEY}"
    Delete "$INSTDIR\${REMOVE_EXE}"
    RMDir "$INSTDIR"
SectionEnd
