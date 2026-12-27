@echo off
chcp 65001 >nul
setlocal
cd /d "%~dp0"

echo ====================================================================
echo   神兵物语 · 发布新版本至 GitHub Releases（触发游戏内一键在线更新）
echo ====================================================================
echo.

set "VER_TAG=%~1"
set "REL_MSG=%~2"

if "%VER_TAG%"=="" (
    set /p VER_TAG="请输入新版本号标签（例如 v1.0.0 或 v1.1.0）: "
)
if "%VER_TAG%"=="" (
    echo [取消] 未输入版本号。
    pause
    exit /b 1
)

if /i not "%VER_TAG:~0,1%"=="v" (
    set "VER_TAG=v%VER_TAG%"
)

if "%REL_MSG%"=="" (
    set /p REL_MSG="请输入本次更新摘要（将显示在游戏更新日志中，可直接回车使用默认）: "
)
if "%REL_MSG%"=="" (
    set "REL_MSG=发布 %VER_TAG%：包含新功能特性与用户存档自动兼容升级"
)

git add -A
git diff --cached --quiet
if errorlevel 1 (
    git commit -m "release(%VER_TAG%): %REL_MSG%"
)

git push origin main
if errorlevel 1 (
    echo [失败] 推送 main 分支未完成，请检查网络或 GitHub 授权。
    pause
    exit /b 1
)

git tag -a "%VER_TAG%" -m "%REL_MSG%" -f
git push origin "%VER_TAG%" -f
if errorlevel 1 (
    echo [失败] 推送版本标签 %VER_TAG% 失败。
    pause
    exit /b 1
)

echo.
echo [成功] 已推送标签 %VER_TAG%！GitHub Actions 正在自动编译打包并生成 version_manifest.json。
echo 约 3-5 分钟发布完成后，所有老玩家点击游戏内「版本更新」即可一键升级至 %VER_TAG%！
pause
