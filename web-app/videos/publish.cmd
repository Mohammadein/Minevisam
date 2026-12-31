@echo off
rem Puts the videos of this folder on the website. Names: names.txt
cd /d "%~dp0.."
node videos.mjs
echo.
pause
