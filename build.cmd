@echo off
setlocal
cd /d "%~dp0"
set "csc=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%csc%" set "csc=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
"%csc%" /nologo /optimize+ /target:winexe /win32icon:assets\DES.ico /out:DES.exe src\Desk.cs src\Index.cs
if errorlevel 1 exit /b 1
if /i not "%~1"=="test" exit /b 0
"%csc%" /nologo /out:IndexTests.exe src\Index.cs tests\IndexTests.cs
if errorlevel 1 exit /b 1
IndexTests.exe

