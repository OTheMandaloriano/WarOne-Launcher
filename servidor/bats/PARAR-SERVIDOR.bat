@echo off
chcp 65001 >nul
title Warface Server - Parar
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0_scripts\PARAR-SERVIDOR.ps1" %*
echo.
pause
