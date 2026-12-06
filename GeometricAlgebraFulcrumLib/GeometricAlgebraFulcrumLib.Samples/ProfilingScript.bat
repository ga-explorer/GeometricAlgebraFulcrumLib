@echo off
echo ==========================================
echo  UAV Trajectory Profiling Session
echo ==========================================

setlocal

set PROJ=GeometricAlgebraFulcrumLib.Samples.csproj
set OUTDIR=GeometricAlgebraFulcrumLib.Samples\bin\Release\net8.0
set ASSEMBLY=%OUTDIR%\GeometricAlgebraFulcrumLib.Samples.dll
set TRACE=uav_trace.nettrace

REM --- 1. Build (Release) so we can launch the DLL directly ----------------
echo Building %PROJ% -c Release ...
dotnet build %PROJ% -c Release
if errorlevel 1 exit /b 1

REM --- 2. Clean previous trace --------------------------------------------
if exist %TRACE% del %TRACE%

REM --- 3. Trace the REAL process with CORRECT provider configuration ------
REM    Keywords: 0x0000F00000000000 (CPU sampling) 
REM    Level: Informational (4)
echo Starting UAV trajectory optimization and trace collection...
dotnet-trace collect ^
    --output %TRACE% ^
    --duration 00:00:10:00 ^
    --providers Microsoft-DotNETCore-SampleProfiler:0x0000F00000000000:4,Microsoft-Windows-DotNETRuntime:0x10:4 ^
    -- dotnet %ASSEMBLY%

echo ==========================================
echo  Profiling Complete!
echo ==========================================
echo Trace file: %TRACE%
dir %TRACE% | find "%TRACE%"

endlocal