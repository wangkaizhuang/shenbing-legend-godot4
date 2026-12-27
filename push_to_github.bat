@echo off
setlocal EnableExtensions
chcp 65001 >nul
title Shenbing Legend - GitHub Auto Sync
cd /d "%~dp0"

echo ======================================================================
echo   神兵物语 Godot 4 工程 - 一键自动同步更新至 GitHub 仓库
echo   目标仓库: https://github.com/wangkaizhuang/shenbing-legend-godot4
echo ======================================================================
echo.

if not exist "project.godot" goto :ERR_NOT_UNZIPPED
if not exist ".github\workflows\build-windows.yml" goto :ERR_NOT_UNZIPPED

where git >nul 2>&1
if errorlevel 1 goto :ERR_NO_GIT

set "REPO_URL=https://github.com/wangkaizhuang/shenbing-legend-godot4.git"
set "SAFE_DIR=%cd:\=/%"
git config --global --add safe.directory "%SAFE_DIR%" >nul 2>&1

if exist ".git" goto :GIT_READY
echo [1/5] 正在初始化本地 Git 仓库...
git init
if errorlevel 1 goto :ERR_GIT_INIT
goto :GIT_CONFIG

:GIT_READY
echo [1/5] 检测到已有本地 Git 仓库，准备增量同步...

:GIT_CONFIG
git config --local core.autocrlf false >nul 2>&1
git config --local core.quotepath false >nul 2>&1
git config --local http.postBuffer 524288000 >nul 2>&1

git config user.name >nul 2>&1
if errorlevel 1 git config --local user.name "wangkaizhuang"
git config user.email >nul 2>&1
if errorlevel 1 git config --local user.email "wangkaizhuang@users.noreply.github.com"

git remote get-url origin >nul 2>&1
if errorlevel 1 goto :ADD_ORIGIN
git remote set-url origin "%REPO_URL%"
goto :FETCH_REMOTE

:ADD_ORIGIN
git remote add origin "%REPO_URL%"

:FETCH_REMOTE
echo.
echo [2/5] 正在连接 GitHub 获取远端分支与历史版本标签...
echo       (若首次运行弹出 GitHub 登录窗口，请在浏览器中点击 Authorize 授权)
git fetch origin --prune --tags
if errorlevel 1 goto :ERR_FETCH

set "TARGET_BRANCH=main"
git show-ref --verify --quiet refs/remotes/origin/main
if not errorlevel 1 goto :ALIGN_MAIN

git show-ref --verify --quiet refs/remotes/origin/master
if not errorlevel 1 goto :ALIGN_MASTER

echo [3/5] 远端仓库尚无分支记录，准备执行首次全量建仓提交 (main)...
git checkout -B main
goto :STAGE_FILES

:ALIGN_MAIN
set "TARGET_BRANCH=main"
echo [3/5] 检测到远端已有 main 分支，正在自动对齐远端历史基线...
git symbolic-ref HEAD refs/heads/main
git update-ref refs/heads/main refs/remotes/origin/main
git reset refs/remotes/origin/main >nul
goto :STAGE_FILES

:ALIGN_MASTER
set "TARGET_BRANCH=master"
echo [3/5] 检测到远端默认分支为 master，正在自动对齐远端历史基线...
git symbolic-ref HEAD refs/heads/master
git update-ref refs/heads/master refs/remotes/origin/master
git reset refs/remotes/origin/master >nul

:STAGE_FILES
echo [4/5] 正在扫描并暂存所有新增、修改与删除的工程文件...
git add -A
if errorlevel 1 goto :ERR_STAGE

git diff --cached --quiet
if not errorlevel 1 goto :CHECK_EMPTY_HEAD
goto :DO_COMMIT

:CHECK_EMPTY_HEAD
git rev-parse --verify --quiet HEAD >nul 2>&1
if errorlevel 1 goto :DO_COMMIT
echo       本地代码与 GitHub 远端 %TARGET_BRANCH% 分支已完全一致，无需重复提交文件。
goto :TAG_PROMPT

:DO_COMMIT
set "COMMIT_MSG="
echo.
set /p COMMIT_MSG="请输入本次更新备注 (直接按回车使用默认备注): "
if not defined COMMIT_MSG set "COMMIT_MSG=sync: 更新神兵物语客户端代码与在线热更配置"

git commit -m "%COMMIT_MSG%"
if errorlevel 1 goto :ERR_COMMIT

echo       正在上传代码至 GitHub (%TARGET_BRANCH% 分支)，首次上传约 42MB 请稍候...
git push -u origin %TARGET_BRANCH%
if errorlevel 1 goto :ERR_PUSH
echo       [成功] 代码已上传至 %TARGET_BRANCH% 分支！

:TAG_PROMPT
set "SUGGEST_TAG=v1.0.0"
for /f "delims=" %%T in ('powershell -NoProfile -Command "$best=[version]'0.0.0'; $ok=$false; foreach($t in @(git tag -l 'v*')){ $s=$t.TrimStart('v','V'); $v=$null; if([version]::TryParse($s,[ref]$v) -and $v.Build -ge 0){ if((-not $ok) -or ($v -gt $best)){ $best=$v; $ok=$true } } }; if(-not $ok){ 'v1.0.0' } else { 'v{0}.{1}.{2}' -f $best.Major,$best.Minor,($best.Build+1) }" 2^>nul') do set "SUGGEST_TAG=%%T"

echo.
echo ----------------------------------------------------------------------
echo   是否同时推送 Release 发版标签以自动编译 .exe 并激活游戏内【版本更新】？
echo   * 直接按【回车】       : 立即发布推荐版本 %SUGGEST_TAG%
echo   * 输入版本号如 v1.1.0 : 按指定版本号发布 GitHub Release
echo   * 输入 n 后按回车      : 仅上传代码，暂不发布新 Release 更新包
echo ----------------------------------------------------------------------
set "USER_TAG="
set /p USER_TAG="请选择 [默认 %SUGGEST_TAG% / 自定义版本号 / n]: "
if not defined USER_TAG set "USER_TAG=%SUGGEST_TAG%"
if /i "%USER_TAG%"=="n" goto :SKIP_TAG

if /i not "%USER_TAG:~0,1%"=="v" set "USER_TAG=v%USER_TAG%"
echo.
echo [5/5] 正在推送版本发版标签 %USER_TAG% 触发云端打包与在线热更清单生成...
git tag -a "%USER_TAG%" -m "Release %USER_TAG%" -f
if errorlevel 1 goto :ERR_TAG
git push origin "%USER_TAG%" -f
if errorlevel 1 goto :ERR_TAG
echo       [成功] 版本标签 %USER_TAG% 已推送！
goto :ALL_DONE

:SKIP_TAG
echo.
echo [5/5] 已跳过 Release 标签推送（仅同步 %TARGET_BRANCH% 分支代码）。

:ALL_DONE
echo.
echo ======================================================================
echo   [全部完成] 已同步至: https://github.com/wangkaizhuang/shenbing-legend-godot4
echo   等待约 3~5 分钟 GitHub Actions 打包变绿后：
echo   * 新玩家下载完整包: https://github.com/wangkaizhuang/shenbing-legend-godot4/releases
echo   * 老玩家点击游戏内【版本更新】按钮即可一键热更并无损升级存档！
echo ======================================================================
start "" "https://github.com/wangkaizhuang/shenbing-legend-godot4/actions"
echo.
pause
exit /b 0

:ERR_NOT_UNZIPPED
echo [错误] 未在当前目录检测到 project.godot 或 .github 工作流文件！
echo        可能原因：你直接在压缩包预览窗口（如 WinRAR / 资源管理器）里双击了本脚本。
echo        解决方法：请先把整个压缩包【完整解压】到本地普通文件夹后，再双击本脚本！
echo.
pause
exit /b 1

:ERR_NO_GIT
echo [错误] 当前电脑未检测到 Git 工具！
echo        请先下载并安装 Git for Windows: https://git-scm.com/download/win
echo        (安装时一路点击 Next 即可，安装完成后重新双击本脚本)
start "" "https://git-scm.com/download/win"
echo.
pause
exit /b 1

:ERR_GIT_INIT
echo [错误] 本地 git init 初始化失败，请确认当前文件夹不在只读盘符下。
echo.
pause
exit /b 1

:ERR_FETCH
echo.
echo [失败] 无法连接或访问远端仓库: %REPO_URL%
echo        请逐项排查：
echo        1. 请确认已在 GitHub 创建仓库 wangkaizhuang/shenbing-legend-godot4；
echo        2. 请确认当前网络可访问 github.com（若使用代理加速请保持开启）；
echo        3. 若弹出 GitHub 登录窗口，请完成浏览器授权后再重新双击本脚本。
echo.
pause
exit /b 1

:ERR_STAGE
echo [错误] git add 暂存文件失败，请关闭可能占用工程文件的程序后重试。
echo.
pause
exit /b 1

:ERR_COMMIT
echo [错误] git commit 提交失败。
echo.
pause
exit /b 1

:ERR_PUSH
echo.
echo [失败] 推送代码至 %TARGET_BRANCH% 分支未成功，请检查网络连接或账号写入权限后重试。
echo.
pause
exit /b 1

:ERR_TAG
echo.
echo [失败] 推送版本标签 %USER_TAG% 未成功（但代码本身已上传至 %TARGET_BRANCH% 分支）。
echo        请检查网络连接后重新双击本脚本即可补推标签。
echo.
pause
exit /b 1
