param(
    [string]$RepoUrl = "https://github.com/wangkaizhuang/shenbing-legend-godot4.git",
    [string]$AutoTag = "",
    [string]$CommitMessage = "",
    [switch]$NonInteractive
)

$ErrorActionPreference = "Continue"
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

$ProjectRoot = Split-Path -Parent $PSScriptRoot
Set-Location -LiteralPath $ProjectRoot

Write-Host "======================================================================" -ForegroundColor Cyan
Write-Host "  神兵物语 Godot 4 工程 · 一键自动同步更新至 GitHub 仓库" -ForegroundColor Yellow
Write-Host "  目标仓库: $RepoUrl" -ForegroundColor Cyan
Write-Host "======================================================================" -ForegroundColor Cyan
Write-Host ""

# 1. Pre-flight check: must be extracted folder, not inside a temporary zip preview
if (-not (Test-Path -LiteralPath (Join-Path $ProjectRoot "project.godot")) -or
    -not (Test-Path -LiteralPath (Join-Path $ProjectRoot ".github\workflows\build-windows.yml"))) {
    Write-Host "[错误] 未找到完整的工程文件 (project.godot 或 .github\workflows\build-windows.yml)。" -ForegroundColor Red
    Write-Host "       请先将下载的压缩包【完整解压】到本地普通文件夹中，再双击运行本脚本！" -ForegroundColor Yellow
    if (-not $NonInteractive) { Read-Host "按回车键退出" }
    exit 1
}

# 2. Check Git installation
if (-not (Get-Command git -ErrorAction SilentlyContinue)) {
    Write-Host "[错误] 当前电脑未检测到 Git 工具。" -ForegroundColor Red
    Write-Host "       请先下载并安装 Git for Windows: https://git-scm.com/download/win" -ForegroundColor Yellow
    Write-Host "       安装时一路点击 Next 即可，安装完成后重新双击本脚本。" -ForegroundColor Yellow
    if (-not $NonInteractive) {
        Start-Process "https://git-scm.com/download/win"
        Read-Host "按回车键退出"
    }
    exit 1
}

# Helper to invoke git without PowerShell treating git stderr progress messages as terminating errors
function Invoke-Git {
    param([Parameter(ValueFromRemainingArguments = $true)][string[]]$ArgsList)
    $prevPref = $ErrorActionPreference
    $ErrorActionPreference = "Continue"
    try {
        & git @ArgsList
        return $LASTEXITCODE
    } finally {
        $ErrorActionPreference = $prevPref
    }
}

# 3. Initialize Git & configure safe defaults
$safePath = $ProjectRoot.Replace('\', '/')
Invoke-Git config --global --add safe.directory $safePath | Out-Null

if (-not (Test-Path -LiteralPath (Join-Path $ProjectRoot ".git"))) {
    Write-Host "[1/5] 正在初始化本地 Git 仓库..." -ForegroundColor Green
    if ((Invoke-Git init) -ne 0) { throw "git init 失败" }
} else {
    Write-Host "[1/5] 检测到已有本地 Git 仓库，准备增量同步..." -ForegroundColor Green
}

Invoke-Git config --local core.autocrlf false | Out-Null
Invoke-Git config --local core.quotepath false | Out-Null
Invoke-Git config --local http.postBuffer 524288000 | Out-Null

$curName = (& git config user.name 2>$null)
if ([string]::IsNullOrWhiteSpace($curName)) {
    Invoke-Git config --local user.name "wangkaizhuang" | Out-Null
}
$curEmail = (& git config user.email 2>$null)
if ([string]::IsNullOrWhiteSpace($curEmail)) {
    Invoke-Git config --local user.email "wangkaizhuang@users.noreply.github.com" | Out-Null
}

$existingOrigin = (& git remote get-url origin 2>$null)
if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($existingOrigin)) {
    Invoke-Git remote add origin $RepoUrl | Out-Null
} elseif ($existingOrigin.Trim() -ne $RepoUrl) {
    Invoke-Git remote set-url origin $RepoUrl | Out-Null
}

# 4. Fetch remote history & tags so fresh unzipped folders seamlessly stitch onto existing GitHub commits!
Write-Host "[2/5] 正在连接 GitHub 获取远端分支与历史版本标签..." -ForegroundColor Green
Write-Host "      (若首次运行弹出 GitHub 登录授权窗口，请在浏览器中点击 Authorize 授权)" -ForegroundColor DarkGray

$fetchCode = Invoke-Git fetch origin --prune --tags
if ($fetchCode -ne 0) {
    Write-Host ""
    Write-Host "[失败] 无法连接或访问远端仓库: $RepoUrl" -ForegroundColor Red
    Write-Host "       请确认：" -ForegroundColor Yellow
    Write-Host "       1. GitHub 上已创建仓库 wangkaizhuang/shenbing-legend-godot4；" -ForegroundColor Yellow
    Write-Host "       2. 网络可访问 GitHub（如开启了代理请保持连通）并已完成账号登录授权。" -ForegroundColor Yellow
    if (-not $NonInteractive) { Read-Host "按回车键退出" }
    exit 1
}

$targetBranch = "main"
$hasRemoteMain = ((Invoke-Git show-ref --verify --quiet refs/remotes/origin/main) -eq 0)
$hasRemoteMaster = ((Invoke-Git show-ref --verify --quiet refs/remotes/origin/master) -eq 0)
if ($hasRemoteMain) {
    $targetBranch = "main"
    Write-Host "[3/5] 检测到远端已有 main 分支历史，正在自动对齐远端基线（保留历史提交记录）..." -ForegroundColor Green
    Invoke-Git symbolic-ref HEAD "refs/heads/$targetBranch" | Out-Null
    Invoke-Git update-ref "refs/heads/$targetBranch" "refs/remotes/origin/$targetBranch" | Out-Null
    Invoke-Git reset "refs/remotes/origin/$targetBranch" | Out-Null
} elseif ($hasRemoteMaster) {
    $targetBranch = "master"
    Write-Host "[3/5] 检测到远端默认分支为 master，正在自动对齐远端基线（保留历史提交记录）..." -ForegroundColor Green
    Invoke-Git symbolic-ref HEAD "refs/heads/$targetBranch" | Out-Null
    Invoke-Git update-ref "refs/heads/$targetBranch" "refs/remotes/origin/$targetBranch" | Out-Null
    Invoke-Git reset "refs/remotes/origin/$targetBranch" | Out-Null
} else {
    Write-Host "[3/5] 远端仓库尚无分支记录，准备执行首次全量建仓提交 (main)..." -ForegroundColor Green
    Invoke-Git checkout -B main | Out-Null
}

# 5. Stage all current project files (honoring .gitignore) and commit if changed
if ((Invoke-Git add -A) -ne 0) { throw "git add 失败" }

$statusLines = (& git status --porcelain)
$hasHeadCommit = ((Invoke-Git rev-parse --verify --quiet HEAD) -eq 0)

if (-not [string]::IsNullOrWhiteSpace(($statusLines -join "")) -or -not $hasHeadCommit) {
    $timestamp = (Get-Date).ToString("yyyy-MM-dd HH:mm")
    if ([string]::IsNullOrWhiteSpace($CommitMessage) -and -not $NonInteractive) {
        $inputMsg = Read-Host "请输入本次更新备注（直接按回车使用默认备注: 同步更新客户端代码与在线热更配置 $timestamp）"
        if (-not [string]::IsNullOrWhiteSpace($inputMsg)) {
            $CommitMessage = $inputMsg.Trim()
        }
    }
    if ([string]::IsNullOrWhiteSpace($CommitMessage)) {
        $CommitMessage = "sync: 更新神兵物语客户端代码与在线热更配置 ($timestamp)"
    }

    Write-Host "[4/5] 正在提交并上传代码至 GitHub ($targetBranch 分支)..." -ForegroundColor Green
    if ((Invoke-Git commit -m $CommitMessage) -ne 0) { throw "git commit 失败" }
    if ((Invoke-Git push -u origin $targetBranch) -ne 0) {
        Write-Host "[失败] 推送 main 分支失败，请检查网络连接或仓库写入权限后重试。" -ForegroundColor Red
        if (-not $NonInteractive) { Read-Host "按回车键退出" }
        exit 1
    }
    Write-Host "      ✓ 代码已成功更新至 $targetBranch 分支！" -ForegroundColor Green
} else {
    Write-Host "[4/5] 本地代码与 GitHub 远端 $targetBranch 分支已完全一致，无需重复提交文件。" -ForegroundColor Green
}

# 6. Compute suggested next Release version tag (v1.0.0 if none exists, or auto-increment patch vX.Y.(Z+1))
$allTags = (& git tag -l "v*")
$highestMaj = -1
$highestMin = 0
$highestPat = 0
foreach ($t in $allTags) {
    if ($t -match '^v(\d+)\.(\d+)\.(\d+)$') {
        $maj = [int]$Matches[1]
        $min = [int]$Matches[2]
        $pat = [int]$Matches[3]
        if ($maj -gt $highestMaj -or
           ($maj -eq $highestMaj -and $min -gt $highestMin) -or
           ($maj -eq $highestMaj -and $min -eq $highestMin -and $pat -gt $highestPat)) {
            $highestMaj = $maj
            $highestMin = $min
            $highestPat = $pat
        }
    }
}

if ($highestMaj -lt 0) {
    $suggestedTag = "v1.0.0"
} else {
    $suggestedTag = "v$highestMaj.$highestMin.$($highestPat + 1)"
}

$targetTag = $AutoTag.Trim()
if (-not $NonInteractive -and [string]::IsNullOrWhiteSpace($targetTag)) {
    Write-Host ""
    Write-Host "----------------------------------------------------------------------" -ForegroundColor DarkCyan
    if ($highestMaj -lt 0) {
        Write-Host "  当前仓库尚未发布过 Release 版本标签，建议发布首个版本: $suggestedTag" -ForegroundColor Yellow
    } else {
        Write-Host "  远端当前已发布最高版本为 v$highestMaj.$highestMin.$highestPat，建议下一版本号: $suggestedTag" -ForegroundColor Yellow
    }
    Write-Host "  • 直接按【回车】       -> 立即推送标签 $suggestedTag（自动编译 .exe 并激活游戏内一键更新）" -ForegroundColor White
    Write-Host "  • 输入版本号如 v1.1.0 -> 按指定版本号发布 GitHub Release" -ForegroundColor White
    Write-Host "  • 输入 n 后按回车      -> 仅上传代码到 main，暂不发布新 Release 更新包" -ForegroundColor DarkGray
    Write-Host "----------------------------------------------------------------------" -ForegroundColor DarkCyan
    $choice = Read-Host "请选择 [$suggestedTag / 自定义版本号 / n]"
    if ([string]::IsNullOrWhiteSpace($choice)) {
        $targetTag = $suggestedTag
    } elseif ($choice.Trim().ToLower() -eq "n") {
        $targetTag = ""
    } else {
        $targetTag = $choice.Trim()
    }
}

if (-not [string]::IsNullOrWhiteSpace($targetTag) -and $targetTag.ToLower() -ne "n") {
    if (-not $targetTag.StartsWith("v", [System.StringComparison]::OrdinalIgnoreCase)) {
        $targetTag = "v$targetTag"
    }
    $tagNote = if ([string]::IsNullOrWhiteSpace($CommitMessage)) { "Release $targetTag" } else { $CommitMessage }
    Write-Host "[5/5] 正在推送版本发版标签 $targetTag 以触发云端打包与在线热更清单生成..." -ForegroundColor Green
    if ((Invoke-Git tag -a $targetTag -m $tagNote -f) -ne 0) { throw "创建标签 $targetTag 失败" }
    if ((Invoke-Git push origin $targetTag -f) -ne 0) {
        Write-Host "[失败] 推送标签 $targetTag 失败，但 main 分支代码已上传成功。" -ForegroundColor Red
        if (-not $NonInteractive) { Read-Host "按回车键退出" }
        exit 1
    }
    Write-Host "      ✓ 版本标签 $targetTag 已推送！GitHub Actions 正在自动编译完整包、增量补丁包与 version_manifest.json。" -ForegroundColor Green
} else {
    Write-Host "[5/5] 已跳过 Release 标签推送（仅同步 main 分支代码，GitHub Actions 仍会自动验证编译构建）。" -ForegroundColor Green
}

$webBase = $RepoUrl -replace '\.git$', ''
Write-Host ""
Write-Host "======================================================================" -ForegroundColor Green
Write-Host "  [全部完成] 已自动同步至: $webBase" -ForegroundColor Yellow
Write-Host "  等待约 3~5 分钟云端打包变绿后：" -ForegroundColor White
Write-Host "  • 新玩家可在 Releases 下载完整客户端: $webBase/releases" -ForegroundColor White
Write-Host "  • 老玩家直接点击游戏内【版本更新】按钮即可一键热更并无损升级存档！" -ForegroundColor White
Write-Host "======================================================================" -ForegroundColor Green

if (-not $NonInteractive) {
    Start-Process "$webBase/actions"
    Read-Host "已为你打开 GitHub Actions 构建进度页，按回车键关闭本窗口"
}
