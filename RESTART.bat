@echo off
chcp 65001 >nul
where pwsh >nul 2>nul
if errorlevel 1 goto nopwsh
pwsh -NoProfile -File "%~dp0scripts\start-integrated.ps1" -Restart -OpenBrowser %*
if errorlevel 1 goto failed
echo.
echo Cửa sổ này tự đóng sau 30 giây. Hai web vẫn chạy; dừng bằng STOP.bat.
"%SystemRoot%\System32\timeout.exe" /t 30
exit /b 0

:nopwsh
echo Chưa có PowerShell 7 (lệnh pwsh). Cài từ https://aka.ms/powershell rồi chạy lại.
pause
exit /b 1

:failed
echo.
echo KHỞI ĐỘNG LẠI KHÔNG THÀNH CÔNG. Nguyên nhân ở các dòng phía trên.
pause
exit /b 1
