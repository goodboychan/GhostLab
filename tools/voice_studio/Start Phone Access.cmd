@echo off
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Phone.ps1"
if errorlevel 1 pause
