@echo off
chcp 65001 >nul
title Warface Server - Limpeza
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0_scripts\LIMPAR.ps1" %*
echo.
pause
