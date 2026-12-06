@echo off
chcp 65001 >nul
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
set "WPF=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\WPF"
if not exist "%CSC%" (echo [ERROR] .NET Framework 4 csc.exe not found & exit /b 1)
"%CSC%" /nologo /target:winexe /platform:x64 /optimize+ /out:"release\派大星奶蛙整理桌面.exe" /reference:System.dll /reference:System.Core.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Xaml.dll /reference:"%WPF%\WindowsBase.dll" /reference:"%WPF%\PresentationCore.dll" /reference:"%WPF%\PresentationFramework.dll" "src\NaiwaRockSorter.cs"
if errorlevel 1 (echo [ERROR] Build failed & exit /b 1)
echo [OK] Built release\派大星奶蛙整理桌面.exe
