@echo off
chcp 65001 >nul
where pwsh >nul 2>nul
if errorlevel 1 goto nopwsh
pwsh -NoProfile -File "%~dp0scripts\start-integrated.ps1" -Stop %*
if errorlevel 1 goto failed
echo.
echo Đã dừng. Cửa sổ này tự đóng sau 10 giây.
"%SystemRoot%\System32\timeout.exe" /t 10
exit /b 0

:nopwsh
echo Chưa có PowerShell 7 (lệnh pwsh). Cài từ https://aka.ms/powershell rồi chạy lại.
pause
exit /b 1

:failed
echo.
echo DỪNG KHÔNG THÀNH CÔNG. Nguyên nhân ở các dòng phía trên.
pause
exit /b 1
