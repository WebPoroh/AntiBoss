@echo off
REM Пример скрипта для завершения приложений
REM Этот скрипт завершает указанные процессы

echo [%date% %time%] Killing applications...

REM Завершаем Notepad
taskkill /IM notepad.exe /F 2>nul
if %errorlevel% equ 0 (
    echo Notepad terminated
) else (
    echo Notepad not running
)

REM Завершаем Calculator
taskkill /IM calculator.exe /F 2>nul
if %errorlevel% equ 0 (
    echo Calculator terminated
) else (
    echo Calculator not running
)

REM Завершаем Paint
taskkill /IM mspaint.exe /F 2>nul
if %errorlevel% equ 0 (
    echo Paint terminated
) else (
    echo Paint not running
)

echo [%date% %time%] Done.
