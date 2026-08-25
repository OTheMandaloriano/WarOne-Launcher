@echo off
chcp 65001 >nul
title Warface Server - Diagnostico
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0_scripts\VERIFICAR-SAUDE.ps1" %*
echo.
pause
