Unicode true
RequestExecutionLevel user
ManifestDPIAware true
SetCompressor /SOLID zlib
!include "MUI2.nsh"
!include "nsDialogs.nsh"
!include "LogicLib.nsh"

!getdllversion "..\dist\Klarion.exe" V_
!define VERSION "${V_1}.${V_2}.${V_3}"
Name "Klarion 2"
BrandingText "Klarion"
VIProductVersion "${VERSION}.0"
VIAddVersionKey "ProductName" "Klarion"
VIAddVersionKey "FileDescription" "Klarion Setup"
VIAddVersionKey "ProductVersion" "${VERSION}"
VIAddVersionKey "FileVersion" "${VERSION}"
VIAddVersionKey "LegalCopyright" "Klarion"

; These destinations are fixed at compile time. Test builds have no access
; to the release's paths, shortcuts or registration through the macros below.
!ifdef TEST_ID
  !define LOCK "Local\Klarion.Test.${TEST_ID}"
  !define ROOT "..\build\${TEST_ID}"
  !define APPDIR "${TEST_DIR}\Programs\Klarion"
  !define MENU "${TEST_DIR}\Menu.lnk"
  !define DESK "${TEST_DIR}\Desktop.lnk"
  !define DATA "${TEST_DIR}\Notes"
  !define KEY "Software\KlarionTest-${TEST_ID}"
  OutFile "${ROOT}\Klarion-Test.exe"
!else
  !define LOCK "Local\Klarion.StickyNotes.v2"
  !define APPDIR "$LOCALAPPDATA\Programs\Klarion 2"
  !define MENU "$SMPROGRAMS\Klarion 2.lnk"
  !define DESK "$DESKTOP\Klarion 2.lnk"
  !define DATA "$LOCALAPPDATA\Klarion 2"
  !define KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\Klarion2"
  OutFile "..\dist\Klarion-Setup.exe"
!endif

!define MUI_ICON "..\assets\Klarion.ico"
!define MUI_UNICON "..\assets\Klarion.ico"
!define MUI_HEADERIMAGE
!define MUI_HEADERIMAGE_RIGHT
!define MUI_HEADERIMAGE_BITMAP "..\assets\Header.bmp"
!define MUI_HEADERIMAGE_UNBITMAP "..\assets\Header.bmp"
!define MUI_WELCOMEFINISHPAGE_BITMAP "..\assets\Finish.bmp"
!define MUI_FINISHPAGE_RUN "$INSTDIR\Klarion.exe"
!define MUI_FINISHPAGE_RUN_TEXT "Open Klarion"
!define MUI_FINISHPAGE_TITLE "Klarion is ready"
!define MUI_FINISHPAGE_TEXT "You can now open Klarion from the Start menu."
!define MUI_FINISHPAGE_NOAUTOREBOOTSUPPORT
Page custom InstallOptions ReadOptions
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
UninstPage custom un.Options un.ReadOptions
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"

Var OptionBox
Var DesktopShortcut
Var DeleteNotes
Var AppLock

Function .onInit
  SetShellVarContext current
  StrCpy $INSTDIR "${APPDIR}"
  ReadRegDWORD $DesktopShortcut HKCU "${KEY}" "DesktopShortcut"
  ${If} $DesktopShortcut != 1
    StrCpy $DesktopShortcut 0
  ${EndIf}
  !ifdef TEST_ID
    !ifdef TEST_OPT_IN
      StrCpy $DesktopShortcut 1
    !endif
  !endif
FunctionEnd

Function InstallOptions
  !insertmacro MUI_HEADER_TEXT "Install Klarion" "Desktop sticky notes for your Windows account"
  nsDialogs::Create 1018
  Pop $0
  ${If} $0 == error
    Abort
  ${EndIf}
  ${NSD_CreateLabel} 0 4u 100% 24u "Setup will add Klarion to your Start menu. Your notes and settings stay on this PC."
  Pop $0
  ${NSD_CreateLabel} 0 38u 100% 11u "Installation folder"
  Pop $0
  ${NSD_CreateLabel} 0 52u 100% 27u "$INSTDIR"
  Pop $0
  ${NSD_CreateCheckbox} 0 85u 100% 16u "Create a &desktop shortcut"
  Pop $OptionBox
  ${NSD_SetState} $OptionBox $DesktopShortcut
  nsDialogs::Show
FunctionEnd

Function ReadOptions
  ${NSD_GetState} $OptionBox $DesktopShortcut
FunctionEnd

Function un.onInit
  SetShellVarContext current
  ${If} $INSTDIR != "${APPDIR}"
    MessageBox MB_OK|MB_ICONSTOP "Run Uninstall.exe from the installed Klarion folder." /SD IDOK
    SetErrorLevel 1
    Abort
  ${EndIf}
  StrCpy $DeleteNotes 0
  !ifdef TEST_ID
    !ifdef TEST_OPT_IN
      StrCpy $DeleteNotes 1
    !endif
  !endif
FunctionEnd

Function un.Options
  !insertmacro MUI_HEADER_TEXT "Uninstall Klarion" "Choose what to do with your notes"
  nsDialogs::Create 1018
  Pop $0
  ${If} $0 == error
    Abort
  ${EndIf}
  ${NSD_CreateLabel} 0 4u 100% 30u "This removes Klarion and its shortcuts. Leave the box unchecked to keep your notes for a future installation."
  Pop $0
  ${NSD_CreateCheckbox} 0 45u 100% 18u "&Delete my notes, tags, settings and local backups"
  Pop $OptionBox
  ${NSD_Uncheck} $OptionBox
  ${NSD_CreateLabel} 0 69u 100% 36u "Deletion is permanent. Only Klarion 2 data is removed. A separate 1.x library stays intact and can be copied again on reinstall."
  Pop $0
  nsDialogs::Show
FunctionEnd

Function un.ReadOptions
  ${NSD_GetState} $OptionBox $DeleteNotes
  ${If} $DeleteNotes == 1
    MessageBox MB_YESNO|MB_ICONEXCLAMATION|MB_DEFBUTTON2 "Permanently delete your Klarion notes, tags, settings and local backups? This cannot be undone." IDYES confirmed
    StrCpy $DeleteNotes 0
    ${NSD_Uncheck} $OptionBox
    Abort
    confirmed:
  ${EndIf}
FunctionEnd

; Share the application's mutex so it cannot rewrite its library during removal.
!macro LockApp
  waiting:
  System::Call 'kernel32::CreateMutexW(p 0, i 0, w "${LOCK}") p.r0 ?e'
  Pop $1
  ${If} $0 == 0
  ${OrIf} $1 == 183
    System::Call 'kernel32::CloseHandle(p r0)'
    MessageBox MB_RETRYCANCEL|MB_ICONEXCLAMATION "Quit Klarion with Ctrl+Q, then choose Retry." /SD IDCANCEL IDRETRY waiting
    SetErrorLevel 1
    Abort
  ${EndIf}
  StrCpy $AppLock $0
!macroend

!macro UnlockApp
  System::Call 'kernel32::CloseHandle(p $AppLock)'
!macroend

Section "Klarion"
  !insertmacro LockApp
  ReadRegDWORD $0 HKCU "${KEY}" "DesktopShortcut"
  SetOutPath "$INSTDIR"
  File "..\dist\Klarion.exe"
  ClearErrors
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  CreateShortcut "${MENU}" "$INSTDIR\Klarion.exe"
  ${If} $DesktopShortcut == 1
    CreateShortcut "${DESK}" "$INSTDIR\Klarion.exe"
  ${ElseIf} $0 == 1
    Delete "${DESK}"
  ${EndIf}
  WriteRegStr HKCU "${KEY}" "DisplayName" "Klarion 2"
  WriteRegStr HKCU "${KEY}" "DisplayVersion" "${VERSION}"
  WriteRegStr HKCU "${KEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${KEY}" "DisplayIcon" "$INSTDIR\Klarion.exe"
  WriteRegStr HKCU "${KEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegStr HKCU "${KEY}" "QuietUninstallString" '"$INSTDIR\Uninstall.exe" /S'
  WriteRegDWORD HKCU "${KEY}" "NoModify" 1
  WriteRegDWORD HKCU "${KEY}" "NoRepair" 1
  WriteRegDWORD HKCU "${KEY}" "DesktopShortcut" $DesktopShortcut
  ${If} ${Errors}
    SetErrorLevel 1
    Abort "Unable to create Klarion shortcuts or register the installation."
  ${EndIf}
  !insertmacro UnlockApp
SectionEnd

!macro RemoveLibraryFile Name
  ${If} ${FileExists} "${DATA}\${Name}"
    Delete "${DATA}\${Name}"
  ${EndIf}
!macroend

Section "Uninstall"
  !insertmacro LockApp
  ReadRegDWORD $0 HKCU "${KEY}" "DesktopShortcut"
  ClearErrors
  Delete "$INSTDIR\Klarion.exe"
  Delete "${MENU}"
  ${If} $0 == 1
    Delete "${DESK}"
  ${EndIf}
  ${If} ${Errors}
    SetErrorLevel 1
    Abort "Could not remove Klarion or its shortcuts. Close the app and try again."
  ${EndIf}
  ${If} $DeleteNotes == 1
    ClearErrors
    !insertmacro RemoveLibraryFile "library.json"
    !insertmacro RemoveLibraryFile "library.json.bak"
    !insertmacro RemoveLibraryFile "library.json.tmp"
    !insertmacro RemoveLibraryFile "library.json.damaged"
    ${If} ${Errors}
      SetErrorLevel 1
      Abort "Some library files could not be removed. Check the Klarion 2 folder."
    ${EndIf}
    RMDir "${DATA}"
  ${EndIf}
  DeleteRegKey HKCU "${KEY}"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
  !insertmacro UnlockApp
SectionEnd
