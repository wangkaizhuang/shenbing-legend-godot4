@echo off
chcp 65001 >nul
setlocal
cd /d "%~dp0"

echo ============================================================
echo   神兵物语 Godot 4 工程 - 一键推送至 GitHub 并触发 .exe 打包
echo   目标仓库: https://github.com/wangkaizhuang/shenbing-legend-godot4
echo ============================================================
echo.

where git >nul 2>&1
if errorlevel 1 (
    echo [错误] 未检测到 Git，请先安装 Git for Windows:
    echo        https://git-scm.com/download/win
    echo 安装完成后重新双击本脚本即可。
    pause
    exit /b 1
)

if not exist ".github\workflows\build-windows.yml" (
    echo [错误] 未找到 .github\workflows\build-windows.yml，请确认已完整解压压缩包。
    pause
    exit /b 1
)

if not exist ".git" (
    git init
)

git config user.name >nul 2>&1
if errorlevel 1 git config user.name "wangkaizhuang"
git config user.email >nul 2>&1
if errorlevel 1 git config user.email "wangkaizhuang@users.noreply.github.com"

git add -A
git diff --cached --quiet
if errorlevel 1 (
    git commit -m "init: Shenbing Legend Godot 4 client with Windows .exe Actions build"
)

git branch -M main

git remote get-url origin >nul 2>&1
if errorlevel 1 (
    git remote add origin https://github.com/wangkaizhuang/shenbing-legend-godot4.git
) else (
    git remote set-url origin https://github.com/wangkaizhuang/shenbing-legend-godot4.git
)

echo.
echo [提示] 即将开始推送，如弹出 GitHub 登录窗口请点击浏览器登录授权...
echo.
git push -u origin main
if errorlevel 1 (
    echo.
    echo [失败] 推送未完成，请检查网络或 GitHub 登录授权后重试。
    pause
    exit /b 1
)

echo.
echo [成功] 代码已全部推送至 GitHub！
echo 正在为你打开 Actions 页面，等待约 3-5 分钟后在页面底部 Artifacts 下载 ShenbingLegend_Windows_x64.zip ...
start "" "https://github.com/wangkaizhuang/shenbing-legend-godot4/actions"
pause
