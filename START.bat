@echo off
setlocal
title Campus Sync - Starting Application...
cd /d "%~dp0"

echo ==============================================================================
echo                 CAMPUS SYNC - ACADEMIC COORDINATION PLATFORM
echo                Patuakhali Science and Technology University (PSTU)
echo ==============================================================================
echo.

:: 1. Verify .NET SDK is available
where dotnet >nul 2>nul
if %ERRORLEVEL% NEQ 0 goto :missing_dotnet

:: 2. Verify .NET 10.0 LTS SDK is installed
set "TFM=net10.0"
dotnet --list-sdks | findstr /R "^10\." >nul 2>nul
if %ERRORLEVEL% NEQ 0 goto :missing_dotnet10

:: 3. Check if Campus Sync is already running on port 5200
powershell -NoProfile -Command "try { $r = Invoke-WebRequest -Uri 'http://localhost:5200/health' -UseBasicParsing -TimeoutSec 2; if ($r.StatusCode -eq 200) { exit 0 } else { exit 1 } } catch { exit 1 }" >nul 2>nul
if %ERRORLEVEL% EQU 0 (
    echo [OK] Campus Sync is already running at http://localhost:5200
    echo [*] Opening login page in your default browser...
    start "" "http://localhost:5200/login.html"
    echo.
    pause
    exit /b 0
)

:: 4. Check SQL Server availability (aligned with appsettings.json: Server=localhost;Database=CampusSyncDB)
echo [*] Checking SQL Server status...
sc query MSSQLSERVER >nul 2>nul
if %ERRORLEVEL% EQU 0 (
    sc query MSSQLSERVER | findstr /I "RUNNING" >nul 2>nul
    if %ERRORLEVEL% EQU 0 (
        echo [OK] SQL Server ^(MSSQLSERVER^) is running.
    ) else (
        echo [WARNING] SQL Server ^(MSSQLSERVER^) service is installed but NOT running.
        echo           Please start the SQL Server ^(MSSQLSERVER^) service or run as Administrator.
    )
    goto :after_sql_check
)

sc query "MSSQL$SQLEXPRESS" >nul 2>nul
if %ERRORLEVEL% EQU 0 (
    sc query "MSSQL$SQLEXPRESS" | findstr /I "RUNNING" >nul 2>nul
    if %ERRORLEVEL% EQU 0 (
        echo [OK] SQL Server Express ^(MSSQL$SQLEXPRESS^) is running.
    ) else (
        echo [WARNING] SQL Server Express ^(MSSQL$SQLEXPRESS^) is installed but NOT running.
        echo           Please start the SQL Server Express service before continuing.
    )
    goto :after_sql_check
)

where sqllocaldb >nul 2>nul
if %ERRORLEVEL% EQU 0 (
    sqllocaldb start MSSQLLocalDB >nul 2>nul
    echo [*] Checked SQL Server LocalDB ^(MSSQLLocalDB^).
) else (
    echo [WARNING] Could not detect a local SQL Server service ^(MSSQLSERVER / SQLEXPRESS / LocalDB^).
    echo           Ensure your configured SQL Server instance is reachable.
)

:after_sql_check
:: 5. Default ASPNETCORE_ENVIRONMENT to Development if not already set
if not defined ASPNETCORE_ENVIRONMENT set "ASPNETCORE_ENVIRONMENT=Development"

echo.
echo [*] Starting Campus Sync server on port 5200 ^(Framework: %TFM%, Env: %ASPNETCORE_ENVIRONMENT%^)...
echo [*] Waiting for server to become ready at: http://localhost:5200
echo [*] Opening login page in default browser once live...

:: 6. Background browser launcher: waits up to 60s until http://localhost:5200/login.html responds with 200 OK
start "" powershell -NoProfile -WindowStyle Hidden -Command "$i=0; while ($i -lt 120) { try { $res = Invoke-WebRequest -Uri 'http://localhost:5200/login.html' -UseBasicParsing -TimeoutSec 1; if ($res.StatusCode -eq 200) { Start-Process 'http://localhost:5200/login.html'; break } } catch { Start-Sleep -Milliseconds 500; $i++ } }"

echo.
echo ==============================================================================
echo                   LOCAL DEVELOPMENT DEMO ACCOUNTS (PSTU CSE)
echo ==============================================================================
echo   Role                  Email
echo   --------------------  --------------------------
echo   Administrator         tanvir@admin.pstu.ac.bd
echo   Teacher               muradul.bashir@pstu.ac.bd
echo   Student               2302002@student.pstu.ac.bd
echo   Class Representative  2302014@student.pstu.ac.bd
echo.
echo   NOTE: Fresh SQL seeds insert non-loginable PrototypeHash placeholders.
echo   Demo passwords are NOT embedded here and are disabled in Production.
echo   To initialize local Development demo passwords, configure .NET User
echo   Secrets (CampusSync:DemoPassword) or CAMPUSSYNC_DEMO_PASSWORD with
echo   CampusSync:ResetPlaceholderDemoPasswords=true (see docs\development\DEMO_ACCOUNTS.md).
echo ==============================================================================
echo.
echo Server logs will appear below. Press Ctrl+C at any time to stop the server.
echo.

:: 7. Start ASP.NET Core Web API & unified frontend on port 5200
dotnet run --project "backend\CampusSync.Web\CampusSync.Web.csproj" --framework %TFM% --urls "http://localhost:5200"

echo.
echo [INFO] Campus Sync server has stopped.
pause
exit /b 0

:missing_dotnet
echo [ERROR] .NET SDK was not found on your system PATH!
echo Please install the .NET 10.0 LTS SDK from:
echo https://dotnet.microsoft.com/download/dotnet/10.0
echo.
pause
exit /b 1

:missing_dotnet10
echo [ERROR] .NET 10.0 LTS SDK is required, but no 10.x SDK was found!
echo .NET 8 reached end of support in November 2026 and is no longer targeted.
echo Please install .NET 10.0 LTS SDK from:
echo https://dotnet.microsoft.com/download/dotnet/10.0
echo.
pause
exit /b 1
