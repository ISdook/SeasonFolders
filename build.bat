@echo off
rem Builds SeasonFolders.exe with the C# compiler that ships with Windows (no SDK needed).
setlocal
cd /d "%~dp0"
if not exist build mkdir build
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ /target:winexe /out:build\SeasonFolders.exe /win32manifest:app.manifest /win32icon:icon.ico ^
  /resource:fonts\Lexend-Medium.ttf,fonts.Lexend-Medium.ttf /resource:fonts\Lexend-Bold.ttf,fonts.Lexend-Bold.ttf ^
  /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll SeasonFolders.cs Kit.cs MainForm.cs Guide.cs FolderPicker.cs
if errorlevel 1 (echo Build failed. & exit /b 1)
echo Built build\SeasonFolders.exe
