@echo off
REM Clean and rebuild Cardex solution (fixes missing Cardex.Application.dll in VS)
setlocal
cd /d "%~dp0"

echo === Cleaning ===
dotnet clean Cardex.sln -v q
if exist src\Cardex.Application\bin rmdir /s /q src\Cardex.Application\bin
if exist src\Cardex.Application\obj rmdir /s /q src\Cardex.Application\obj
if exist src\Cardex.Infrastructure\bin rmdir /s /q src\Cardex.Infrastructure\bin
if exist src\Cardex.Infrastructure\obj rmdir /s /q src\Cardex.Infrastructure\obj
if exist src\Cardex.Api\bin rmdir /s /q src\Cardex.Api\bin
if exist src\Cardex.Api\obj rmdir /s /q src\Cardex.Api\obj
if exist src\Cardex.Web\bin rmdir /s /q src\Cardex.Web\bin
if exist src\Cardex.Web\obj rmdir /s /q src\Cardex.Web\obj

echo === Building ===
dotnet build Cardex.sln
if errorlevel 1 (
    echo BUILD FAILED
    pause
    exit /b 1
)

echo.
echo BUILD OK - open Cardex.sln in Visual Studio
pause
