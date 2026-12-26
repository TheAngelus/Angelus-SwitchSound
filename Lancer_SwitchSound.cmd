@echo off
setlocal
cd /d "%~dp0" || exit /b 1
if exist "AngelusSwitchSound.exe" if /I not "%~1"=="rebuild" goto launch

> "Compilation.log" echo [%DATE% %TIME%] Compilation d'Angelus SwitchSound 1.1.1
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo Le compilateur .NET Framework de Windows est introuvable.
    >> "Compilation.log" echo Le compilateur .NET Framework est introuvable.
    echo Installez ou reparez .NET Framework 4.8, puis relancez ce fichier.
    pause
    exit /b 1
)
echo Compilation locale d'Angelus SwitchSound...
"%CSC%" /nologo /target:winexe /platform:anycpu /optimize+ /codepage:65001 /out:"AngelusSwitchSound.new.exe" /win32icon:"Source\Icons\default.ico" /reference:System.dll /reference:System.Core.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Runtime.Serialization.dll /reference:System.Xml.dll /resource:"Source\Icons\default.ico",Angelus.default.ico /resource:"Source\Icons\speakers.ico",Angelus.speakers.ico /resource:"Source\Icons\headset.ico",Angelus.headset.ico /resource:"Source\Icons\broadcast.ico",Angelus.broadcast.ico "Source\Program.cs" "Source\Audio.cs" "Source\Settings.cs" "Source\Editor.cs" "Source\Log.cs" "Source\Appearance.cs" "Source\Shortcuts.cs" "Source\Toast.cs" >> "Compilation.log" 2>&1
if errorlevel 1 goto failed
move /Y "AngelusSwitchSound.new.exe" "AngelusSwitchSound.exe" >> "Compilation.log" 2>&1
if errorlevel 1 (
    echo Quittez SwitchSound dans la zone de notification avant de le recompiler.
    goto failed
)
echo Compilation terminee.
>> "Compilation.log" echo Compilation terminee.

:launch
start "" "%~dp0AngelusSwitchSound.exe"
exit /b 0

:failed
type "Compilation.log"
echo.
echo La compilation ou la copie a echoue. Conservez le message ci-dessus.
pause
exit /b 1
