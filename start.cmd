@echo off
setlocal
cd /d "%~dp0"

set "PROJECT=src\1.Presentation\LocalFinance.Presentation.WebApi\LocalFinance.Presentation.WebApi.csproj"
set "URL=https://localhost:5443"

if not exist "%PROJECT%" (
    echo No se encuentra el proyecto WebApi: %PROJECT%
    echo start.cmd estara operativo cuando exista el proyecto de la fase F0.
    exit /b 1
)

where dotnet >nul 2>nul
if errorlevel 1 (
    echo No se encuentra dotnet en el PATH. Instala .NET 10 SDK.
    exit /b 1
)

set "ASPNETCORE_ENVIRONMENT=Production"
set "ASPNETCORE_URLS=%URL%"

start "Local Finance" cmd /k dotnet run --project "%PROJECT%" --no-launch-profile
timeout /t 3 /nobreak >nul
start "" "%URL%"
endlocal
