@echo off
chcp 65001 >nul
title Warface Server - Iniciar
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0_scripts\INICIAR-SERVIDOR.ps1" %*
echo.
pause
