@echo off
setlocal
set ASPNETCORE_ENVIRONMENT=Development
set DOTNET_CLI_TELEMETRY_OPTOUT=1
echo.
echo === PaidApp AuthApi ===
echo Default URL: http://0.0.0.0:5080 (see appsettings.json "Urls")
echo Verification codes print here while SMTP is disabled.
echo Press Ctrl+C to stop.
echo.
"%~dp0AuthApi.exe"
endlocal
