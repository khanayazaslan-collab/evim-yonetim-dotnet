@echo off
chcp 65001 >nul
cd /d "%~dp0"
echo Evim Yonetim Sistemi baslatiliyor...
dotnet --version >nul 2>&1
if errorlevel 1 (
  echo .NET 8 SDK bulunamadi. README.md dosyasindaki kurulum adimlarini izleyin.
  pause
  exit /b 1
)
dotnet restore
if errorlevel 1 (pause & exit /b 1)
dotnet run
pause
