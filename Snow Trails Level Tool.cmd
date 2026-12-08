@echo off
rem Mo Snow Trails Level Tool trong cua so rieng (Chrome, neu khong co thi Edge).
set "TOOL=%~dp0Tools\LevelTool\index.html"
set "URL=file:///%TOOL:\=/%"
set "CHROME=%ProgramFiles%\Google\Chrome\Application\chrome.exe"
if not exist "%CHROME%" set "CHROME=%LocalAppData%\Google\Chrome\Application\chrome.exe"
if not exist "%CHROME%" goto edge
start "" "%CHROME%" --app="%URL%" --window-size=1600,940
goto :eof
:edge
start "" msedge --app="%URL%" --window-size=1600,940
