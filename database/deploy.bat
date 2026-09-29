@echo off
chcp 65001 > nul
echo ============================================================================
echo   Развертывание базы данных TypingTrainerDb в MS SQL Server
echo   Экземпляр сервера: .\SQLEXPRESS
echo ============================================================================
echo.

sqlcmd -S ".\SQLEXPRESS" -E -f i:65001 -i "%~dp0full_setup.sql"

if %ERRORLEVEL% equ 0 (
    echo.
    echo [УСПЕХ] База данных TypingTrainerDb успешно развернута!
) else (
    echo.
    echo [ОШИБКА] Произошла ошибка при выполнении скрипта развертывания.
)

echo.
pause
