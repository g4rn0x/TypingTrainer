@echo off
echo ============================================================================
echo   TypingTrainer - Database Deployment to MS SQL Server
echo   Server instance: .\SQLEXPRESS
echo ============================================================================
echo.

sqlcmd -S ".\SQLEXPRESS" -E -f i:65001 -i "%~dp0full_setup.sql"

if %ERRORLEVEL% equ 0 (
    echo.
    echo [SUCCESS] Database TypingTrainerDb deployed successfully!
) else (
    echo.
    echo [ERROR] An error occurred while executing database deployment script.
)

echo.
pause
