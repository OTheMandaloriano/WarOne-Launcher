@echo off
chcp 65001 >nul
title Warface - Ajustar arquivo hosts
net session >nul 2>&1
if %errorlevel% neq 0 (
    echo Pedindo permissao de administrador...
    powershell.exe -NoProfile -Command "Start-Process -FilePath '%~f0' -Verb RunAs -ArgumentList '%*'"
    exit /b
)
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0_scripts\AJUSTAR-HOSTS.ps1" %*
echo.
pause
