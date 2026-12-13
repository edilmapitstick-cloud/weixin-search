@echo off
setlocal
cd /d "%~dp0"
set PYTHONUTF8=1
if not exist "..\.venv\Scripts\python.exe" (
  echo Please run install.ps1 first.
  pause
  exit /b 1
)
"..\.venv\Scripts\python.exe" -u menu.py %*
if errorlevel 1 exit /b 1

