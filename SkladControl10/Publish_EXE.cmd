@echo off
setlocal
cd /d "%~dp0"
where dotnet >nul 2>nul
if errorlevel 1 (
    echo .NET 10 SDK is required. Install it through Visual Studio Installer.
    pause
    exit /b 1
)
dotnet publish "SkladControl.Desktop\SkladControl.Desktop.csproj" -c Release -r win-x64 --self-contained true -p:PublishTrimmed=false -o "%~dp0publish\desktop"
if errorlevel 1 (
    echo Publish failed. See the errors above.
    pause
    exit /b 1
)
echo Done. Keep all files in the publish folder together.
explorer "%~dp0publish\desktop"
pause
