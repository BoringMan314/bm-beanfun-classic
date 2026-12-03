@echo off
setlocal EnableExtensions
pushd "%~dp0" >nul 2>&1
if errorlevel 1 (
  echo [build_win10] FAIL: unable to enter project directory
  exit /b 1
)

set "SLN=Beanfun.sln"
set "CSPROJ=Beanfun\Beanfun.csproj"
set "EXE_NAME=BeanfunClassic.exe"
set "OUT_DIR=%~dp0dist"

taskkill /F /IM "%EXE_NAME%" /T >nul 2>&1
tasklist /FI "IMAGENAME eq %EXE_NAME%" /NH | findstr /I /C:"%EXE_NAME%" >nul
if not errorlevel 1 (
  echo [build_win10] Requesting permission to stop elevated %EXE_NAME%...
  powershell.exe -NoProfile -Command "try { $p = Start-Process -FilePath ($env:WINDIR + '\System32\taskkill.exe') -ArgumentList '/F /IM %EXE_NAME% /T' -Verb RunAs -Wait -PassThru -WindowStyle Hidden -ErrorAction Stop; exit $p.ExitCode } catch { exit 1 }"
  if errorlevel 1 echo [build_win10] FAIL: elevated taskkill request was canceled or failed
)
set /a STOP_ATTEMPTS=0

:wait_for_app_exit
tasklist /FI "IMAGENAME eq %EXE_NAME%" /NH | findstr /I /C:"%EXE_NAME%" >nul
if errorlevel 1 goto :app_stopped
set /a STOP_ATTEMPTS+=1
if %STOP_ATTEMPTS% GEQ 10 goto :app_stop_timeout
timeout /t 1 /nobreak >nul
goto :wait_for_app_exit

:app_stop_timeout
echo [build_win10] FAIL: %EXE_NAME% is still running after 10 seconds
goto :end_fail

:app_stopped
echo [build_win10] Beanfun Classic Win10/x64: self-contained single-file publish -^> dist\%EXE_NAME%

if not exist "dist" mkdir "dist" 2>nul
call :clean_dir_contents "dist"

set "DOTNET_EXE="
if exist "Z:\.build_tool\dotnet\dotnet.exe" (
  set "DOTNET_EXE=Z:\.build_tool\dotnet\dotnet.exe"
  set "DOTNET_ROOT=Z:\.build_tool\dotnet"
  set "DOTNET_CLI_HOME=Z:\.build_tool\.cli-home"
  set "NUGET_PACKAGES=Z:\.build_tool\.nuget\packages"
  set "DOTNET_NOLOGO=1"
  set "DOTNET_CLI_TELEMETRY_OPTOUT=1"
)
if not defined DOTNET_EXE if exist "%LOCALAPPDATA%\Programs\dotnet\dotnet.exe" (
  set "DOTNET_EXE=%LOCALAPPDATA%\Programs\dotnet\dotnet.exe"
  set "DOTNET_CLI_HOME=%LOCALAPPDATA%\Programs\dotnet\.cli-home"
  set "NUGET_PACKAGES=%LOCALAPPDATA%\Programs\dotnet\.nuget\packages"
)
if not defined DOTNET_EXE for %%I in (dotnet.exe) do set "DOTNET_EXE=%%~$PATH:I"
if not defined DOTNET_EXE (
  echo [build_win10] FAIL: dotnet SDK not found in PATH
  goto :end_fail
)

echo [build_win10] using:
"%DOTNET_EXE%" --version

"%DOTNET_EXE%" restore "%SLN%"
if errorlevel 1 (
  echo [build_win10] FAIL: dotnet restore
  goto :end_fail
)

rem Match .github/workflows/build-and-release.yml publish settings
rem Use trailing / inside quotes - CMD treats \" at end of path as escaped quote and breaks -o
"%DOTNET_EXE%" publish "%CSPROJ%" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:IncludeAllContentForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=none -o "%OUT_DIR%"
if errorlevel 1 (
  echo [build_win10] FAIL: dotnet publish
  goto :end_fail
)

if not exist "%OUT_DIR%\%EXE_NAME%" (
  echo [build_win10] FAIL: missing %OUT_DIR%\%EXE_NAME%
  goto :end_fail
)

echo [build_win10] OK: %OUT_DIR%\%EXE_NAME%
goto :end_ok

:clean_dir_contents
set "TGT=%~1"
if not exist "%TGT%" exit /b 0
for /f "delims=" %%D in ('dir /b /ad "%TGT%" 2^>nul') do rd /s /q "%TGT%\%%D" 2>nul
del /f /q "%TGT%\*" 2>nul
exit /b 0

:end_fail
popd >nul 2>&1
if /i "%~1"=="nopause" exit /b 1
echo.
pause
exit /b 1

:end_ok
popd >nul 2>&1
if /i "%~1"=="nopause" exit /b 0
echo.
pause
exit /b 0
