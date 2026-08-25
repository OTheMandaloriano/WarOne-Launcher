@echo off
chcp 65001 >nul
title WarOne - Instalador do Servidor
net session >nul 2>&1
if %errorlevel% neq 0 (
    echo.
    echo   Pedindo permissao de administrador para configurar o firewall...
    echo.
    powershell.exe -NoProfile -Command "Start-Process -FilePath '%~f0' -Verb RunAs"
    exit /b
)
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0_scripts\INSTALAR-TUDO.ps1"
