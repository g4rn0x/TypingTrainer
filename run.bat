@echo off
title TypingTrainer Web Server

cd /d "%~dp0src\TypingTrainer.WebApi"

echo ===================================================================
echo   TypingTrainer - Web Server Launcher
echo ===================================================================
echo   Local access:   http://localhost:5000
echo   Network access: see host IP printed by server below
echo.

start "" "http://localhost:5000"

if exist "bin\Debug\net10.0\TypingTrainer.WebApi.exe" (
    "bin\Debug\net10.0\TypingTrainer.WebApi.exe"
) else (
    dotnet run
)

if %ERRORLEVEL% NEQ 0 (
    echo.
    echo [ERROR]: Server exited with error code %ERRORLEVEL%.
    pause
)
