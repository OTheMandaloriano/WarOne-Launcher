@echo off
chcp 65001 >nul
title Warface Server - Configurar
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0_scripts\CONFIGURAR.ps1" %*
echo.
pause
