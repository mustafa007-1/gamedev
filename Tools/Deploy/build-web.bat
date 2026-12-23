@echo off
rem Builds the Web (WebGL) version into Build\Web. Unity must be closed first.
cd /d "%~dp0..\.."
set UNITY=%USERPROFILE%\Unity\Editors\6000.3.29f1\Editor\Unity.exe
echo Building Hivewreck for the Web. This can take 10-30 minutes...
"%UNITY%" -batchmode -quit -projectPath "%CD%" -buildTarget WebGL -executeMethod BuildTools.WebBuild.BuildFromCommandLine -logFile "%CD%\Logs\web-build.log"
echo Exit code %ERRORLEVEL%> "%CD%\Logs\web-build.done"
echo Done. Exit code %ERRORLEVEL%
