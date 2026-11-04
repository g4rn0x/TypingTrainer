@echo off
chcp 65001 >nul
title TypingTrainer Web Server

cd /d "%~dp0src\TypingTrainer.WebApi"
if exist "bin\Debug\net10.0\TypingTrainer.WebApi.exe" (
    "bin\Debug\net10.0\TypingTrainer.WebApi.exe"
) else (
    dotnet run
)

if %ERRORLEVEL% NEQ 0 (
    echo.
    echo [ОШИБКА]: Сервер завершил работу с кодом ошибки %ERRORLEVEL%.
    pause
)
