# 神兵物语 · Godot 4 + C# (.NET 8) 桌面客户端工程

本工程严格按照《SDD v2.0 唯一总纲规格书》构建，采用 **Core.Simulation（纯 C# 确定性核心 + 存档迁移与在线热更服务）+ Presentation.Godot（Godot 4 手绘表现层）+ data（外部 JSON 配置表）+ xUnit 自动化回归测试** 的四层架构。

## 一、首次上传至 GitHub 并自动打包 Windows `.exe`

工程内已预置 `.github/workflows/build-windows.yml` 与 `push_to_github.bat`：

1. 在 GitHub 新建一个仓库（例如 `shenbing-legend-godot4`）。
2. 双击 `push_to_github.bat`（或执行以下命令将工程目录推送到 `main` 分支）：
   ```bash
   git init -b main
   git add .
   git commit -m "init: Shenbing Legend Godot 4 client v1.0.0"
   git remote add origin https://github.com/<你的用户名>/<你的仓库名>.git
   git push -u origin main
   ```
3. 推送首个正式版本标签（例如 `v1.0.0`），让 GitHub 自动发布首个 Release 及在线更新清单 `version_manifest.json`：
   ```bash
   git tag v1.0.0
   git push origin v1.0.0
   ```
4. 打开 GitHub 仓库的 **Releases** 页面即可直接下载 `ShenbingLegend_Windows_x64.zip`，解压后双击 `ShenbingLegend.exe` 即可离线运行。

## 二、后续发布新功能与触发“软件内一键版本更新 + 存档自动升级”

客户端内置 **GitHub Releases 在线版本检查、多源加速镜像回退、SHA-256 强校验、外部跳板热替换回滚** 与 **V3+ 双阶段用户数据自动迁移底座**：

1. **无需改动存档结构的新功能迭代**：
   - 新增货币、新难度（如深渊/无尽）、新装备附魔或角色额外槽位可直接读写 `SaveDataV2` 预置的扩展容器（`Currencies`、`StageRecords`、`ExtraEquippedSlots`、`CustomStats` 等），新旧存档双向无损兼容。
   - 双击 **`release_new_version.bat`**（或命令行运行 `release_new_version.bat v1.1.0 "新增深渊秘境与高阶神兵"`），GitHub Actions 会自动跑完单元测试、生成轻量补丁包 `ShenbingLegend_Patch_v1.1.0.zip`（约 32 MB）或极速代码包（0.4 MB）以及 `version_manifest.json`，并挂载到 GitHub Releases。
2. **涉及用户数据升级的重构或数值折算**：
   - 在 `src/Core.Simulation/GameModels.cs` 中将 `SaveDataV2.LatestSchemaVersion` 递增（例如 `3 -> 4`），并在 `src/Core.Simulation/SaveMigrator.cs` 中追加一节 `v3 -> v4` 纯函数迁移与 `MigrationHistory` 幂等补偿节点。
   - 推送新版本标签（如 `v1.2.0`）后，玩家在游戏主标题右上角或设置菜单点击 **「版本更新」→「立即下载更新」→「立即重启应用」**：
     - 外部 PowerShell 跳板等待旧进程解锁后，先备份旧文件至 `rollback_prev/`，再原子替换新程序集与资源包（若异常自动回滚防变砖），随后拉起新版客户端；
     - 本地存档独立存放在 `%APPDATA%\Godot\app_userdata\...\saves`，绝不被程序更新覆盖；
     - 新版客户端读取老存档时，`SaveManager` 自动冻结 `.v3.archive.json` 永久快照，`SaveMigrator` 自动完成 `v3 -> v4` 数据无损升级与老玩家补偿生效。

## 三、本地开发、自动化测试与手动构建清单

1. 安装 **Godot 4.3+ (.NET 版)** 与 **.NET 8.0 SDK**。
2. 运行全量无头回归测试（含战斗、双人协作、V3 存档兼容与在线热更校验测试）：
   ```bash
   dotnet test tests/Core.Simulation.Tests/Core.Simulation.Tests.csproj
   ```
3. 本地手动生成完整包、增量补丁包与 `version_manifest.json`：
   ```bash
   python tools/generate_release_manifest.py --build-dir build/win --out-dir release_dist --repo-slug <用户名>/<仓库名> --version v1.0.0
   ```
