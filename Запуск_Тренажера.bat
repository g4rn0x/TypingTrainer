@echo off
cd /d "%~dp0src\TypingTrainer.WPF"
dotnet run
if %ERRORLEVEL% NEQ 0 (
    echo Error launching application. Error code: %ERRORLEVEL%
    pause
)
