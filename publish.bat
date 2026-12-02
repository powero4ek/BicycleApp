@echo off
rem Build executable into .\publish (requires .NET 8 SDK)
dotnet publish App\VeloDrive.csproj -c Release -r win-x64 --self-contained false -o publish
echo.
echo Done. Run: publish\VeloDrive.exe
pause
