@echo off
cd /d "%~dp0"
call buildrun.cmd
if not errorlevel 1 Collector.exe --check-detached
pause
