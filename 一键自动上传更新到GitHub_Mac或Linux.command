#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
REPO_URL="https://github.com/wangkaizhuang/shenbing-legend-godot4.git"

echo "======================================================================"
echo "  神兵物语 Godot 4 工程 · 一键自动同步更新至 GitHub 仓库"
echo "  目标仓库: $REPO_URL"
echo "======================================================================"

if [ ! -f "project.godot" ] || [ ! -f ".github/workflows/build-windows.yml" ]; then
  echo "[错误] 未找到完整工程文件，请先完整解压压缩包后再运行！"
  exit 1
fi

if [ ! -d ".git" ]; then
  git init
fi

git config --local core.autocrlf false
git config --local core.quotepath false
git config --local http.postBuffer 524288000
git config user.name >/dev/null 2>&1 || git config --local user.name "wangkaizhuang"
git config user.email >/dev/null 2>&1 || git config --local user.email "wangkaizhuang@users.noreply.github.com"

if git remote get-url origin >/dev/null 2>&1; then
  git remote set-url origin "$REPO_URL"
else
  git remote add origin "$REPO_URL"
fi

echo "[1/3] 正在获取远端 GitHub 分支与版本标签..."
git fetch origin --prune --tags

if git show-ref --verify --quiet refs/remotes/origin/main; then
  git symbolic-ref HEAD refs/heads/main
  git update-ref refs/heads/main refs/remotes/origin/main
  git reset refs/remotes/origin/main >/dev/null
else
  git checkout -B main
fi

git add -A
if [ -n "$(git status --porcelain)" ] || ! git rev-parse --verify --quiet HEAD >/dev/null; then
  TS="$(date '+%Y-%m-%d %H:%M')"
  read -r -p "请输入更新备注（直接回车使用默认: sync 更新客户端代码 $TS）: " MSG || true
  MSG="${MSG:-sync: 更新神兵物语客户端代码与在线热更配置 ($TS)}"
  git commit -m "$MSG"
  git push -u origin main
else
  echo "[2/3] 本地代码与远端 main 分支已一致。"
fi

LATEST_TAG="$(git tag -l 'v*' --sort=-v:refname | head -n 1 || true)"
if [ -z "$LATEST_TAG" ]; then
  SUGGEST_TAG="v1.0.0"
else
  SUGGEST_TAG="$(python3 -c "import re,sys; t=sys.argv[1]; m=re.match(r'^v(\d+)\.(\d+)\.(\d+)$',t); print(f'v{m.group(1)}.{m.group(2)}.{int(m.group(3))+1}' if m else 'v1.0.1')" "$LATEST_TAG")"
fi

read -r -p "是否推送发版标签触发游戏内一键更新？[回车=$SUGGEST_TAG / 输入自定义标签 / n=仅传代码]: " TAG_IN || true
TAG_IN="${TAG_IN:-$SUGGEST_TAG}"
if [ "$TAG_IN" != "n" ] && [ "$TAG_IN" != "N" ]; then
  [[ "$TAG_IN" =~ ^[vV] ]] || TAG_IN="v$TAG_IN"
  git tag -a "$TAG_IN" -m "Release $TAG_IN" -f
  git push origin "$TAG_IN" -f
  echo "[3/3] 已推送标签 $TAG_IN！请前往 https://github.com/wangkaizhuang/shenbing-legend-godot4/actions 查看构建进度。"
fi
