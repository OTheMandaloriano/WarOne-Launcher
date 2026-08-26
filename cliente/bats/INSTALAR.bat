@echo off
chcp 65001 >nul
title Warface - Instalador do Jogador
net session >nul 2>&1
if %errorlevel% neq 0 (
    echo.
    echo   Pedindo permissao de administrador...
    echo   Isso e para ajustar um arquivo do Windows que faz o jogo abrir rapido.
    echo.
    powershell.exe -NoProfile -Command "Start-Process -FilePath '%~f0' -Verb RunAs"
    exit /b
)
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0_scripts\INSTALAR.ps1"
