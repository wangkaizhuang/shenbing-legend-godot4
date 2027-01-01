# 神兵物语 · Godot 4 + C# (.NET 8) 桌面客户端

致敬 2011 经典横版动作 RPG《冒险王之神兵传奇》，基于 **Godot 4.3+ (.NET 8 / C#)** 与《SDD v2.0 唯一总纲规格书》构建的 2D 横版动作 RPG 桌面客户端（原生 `1280×720` 分辨率、60 FPS 确定性物理与帧逻辑），支持单人闯关与本地 1P/2P 双人同屏协作。

---

## 一、核心玩法与系统特性

- **双职业与搓招连击体系**
  - **剑士（`Swordsman`）**：重斩（`1` / `W+J`）、旋风斩（`2` / `K+J`）、突刺（`3` / `L`）、大地崩坏（`4` / `S+L`），擅长近战击飞、突进穿刺与大范围震地爆发。
  - **法师（`Mage`）**：地突（`1`）、豪火柱（`2` / `W+J`）、闪现（`3` / `L`）、星轮（`4` / `S+J`），兼具中远程控场、无敌位移与持续环绕打击。
  - 支持主副武器预设一键切换、双击方向键疾跑以及标准模式 / 幸运无敌模式（3 倍经验、零蓝耗无伤、锻造必成）切换。
- **5 条四阶进化灵宠与「灵宠化铠」**
  - **关卡 Boss 掉落灵宠**：紫月兽（冰霜暴击型）、沃特宝（群体治愈型）、石像恶魔（重装爆发型）。
  - **商店「灵宠」专栏限定皇家神宠**：天穹冰龙（皇室飞行破甲型）、赤焰华虎（皇室狂战灼烧型）。
  - 每条灵宠线均具备 **1～4 阶形态进化**、自动金币拾取光环、三种战术协同模式（攻击 / 辅助 / 跟随）及「灵宠化铠」合体属性加成。
- **装备纸娃娃、强化锻造与药水腰带**
  - **8 大装备槽位**：武器、头盔、铠甲、披风、战靴、戒指、项链、护符；涵盖单手剑、匕首、盾牌、巨剑、战斧、短杖、魔典、法球、法杖、双刃、战镰、战旗等 **12 类武器**与 **6 档稀有度**（普通至神话）。
  - **铁匠铺养成**：支持 `+1` 至 `+10` 强化锻造（低/中/高级强化晶石 + 幸运符加成）与 8 类属性宝石镶嵌。
  - **药水快捷栏**：内置 6 大类共 19 种药水（四阶生命/魔法恢复药水、复活药剂及 30 秒百分比增益药剂），1P/2P 各自拥有独立 4 槽快捷物品腰带。
- **世界地图、12 大战斗关卡与 4 档难度**
  - 以安全主城 **原色村（第 0 关）** 为中心，串联 **第 1～11 关主线/吧嗒路** 与 **第 12 关「软云坡」石精灵并联支线**，迎战蘑菇王、壮壮兔、吧嗒路、树妖王、腹地红眼蛇、猴精壮壮、石怪、黑暗刺客、元素领主、软云石魔等镇守 Boss。
  - 支持 **简单 / 普通 / 困难 / 地狱** 4 档递进难度解锁与怪物掉落图鉴收集。
- **软件内 OTA 在线热更与 V3+ 无损存档自动迁移**
  - 内置 GitHub Releases 在线版本检查、多源镜像回退、SHA-256 强校验、外部 PowerShell 跳板原子替换与异常自动回滚机制。
  - 采用 `SaveDataV2`（当前 `LatestSchemaVersion = 3`）双阶段存档快照冻结与纯函数幂等迁移，程序热更绝不覆盖 `%APPDATA%` 下的玩家本地存档。

---

## 二、默认按键说明

客户端采用物理键位映射（`PhysicalKeycode`），彻底规避中文输入法拦截干扰，并支持在游戏设置内为 1P / 2P 自由改键并持久化保存：

| 操作项 | 1P 默认键位 | 2P 默认键位（方向键 + 小键盘） |
| :--- | :--- | :--- |
| 左右移动 / 双击疾跑 | `A` / `D` | `←` / `→` |
| 向上组合 / 向下下穿 | `W` / `S` | `↑` / `↓` |
| 普通攻击 / 跳跃 / 突刺(闪现) | `J` / `K` / `L` | 小键盘 `1` / `2` / `3` |
| 切换主副武器 | `C` | 小键盘 `0` |
| 技能 1 ～ 技能 4 | `1` / `2` / `3` / `4` | 小键盘 `4` / `5` / `6` / `7` |
| 快捷物品栏 1 ～ 4 | `Q` / `E` / `5` / `6` | 小键盘 `8` / `9` / `/` / `*` |
| 宠物模式 / 宠物背包 / 灵宠化铠 | `V` / `P` / `R` | `/`（主键盘） / `]` / 小键盘 `-` |

---

## 三、工程架构与目录结构

工程严格遵循 **四层解耦架构**（纯 C# 确定性仿真核心 + Godot 4 表现层 + 外部 JSON 配置表 + xUnit 无头自动化回归测试）：

```text
shenbing-legend-godot4/
├── src/
│   ├── Core.Simulation/          # 纯 C# 确定性核心：战斗结算、AI、装备/锻造/经济、灵宠、存档迁移与 OTA 热更服务
│   └── Presentation.Godot/       # Godot 4 表现层：角色纸娃娃与特效渲染、输入路由、商店/背包/合成/热更 UI
├── data/                         # 外部 JSON 数据表（职业技能、武器、锻造配方、灵宠进化、章节关卡、游戏模式）
├── assets/                       # 游戏美术精灵图集（角色、武器、Boss、地图背景）与 BGM/SFX 音效资源
├── scenes/                       # Godot 主场景入口（MainGame.tscn）
├── tests/
│   └── Core.Simulation.Tests/    # xUnit 自动化回归测试套件（覆盖战斗、双人协作、存档兼容迁移与热更校验）
├── tools/                        # 发布清单生成脚本（generate_release_manifest.py）与 GitHub 同步脚本
├── .github/workflows/            # GitHub Actions 自动测试、Windows x64 导出打包与 Releases 发布流水线
├── 一键自动上传更新到GitHub.bat   # Windows 双击一键同步本地改动至 GitHub 仓库
├── release_new_version.bat       # 一键推送版本 Tag 并触发 GitHub Actions 发布客户端在线热更包
└── project.godot                 # Godot 4.3+ (.NET 8) 工程配置
```

---

## 四、本地开发、自动化测试与手动构建

1. **环境要求**：安装 **Godot 4.3+ (.NET / Mono 版)**、**.NET 8.0 SDK** 与 **Python 3.11+**（仅本地生成热更清单时使用）。
2. **运行无头回归测试**（含战斗结算、双人协作、V3 存档兼容迁移与 OTA 热更校验）：
   ```bash
   dotnet test tests/Core.Simulation.Tests/Core.Simulation.Tests.csproj
   ```
3. **本地手动生成完整包、增量补丁包与 `version_manifest.json`**：
   ```bash
   python tools/generate_release_manifest.py --build-dir build/win --out-dir release_dist --repo-slug wangkaizhuang/shenbing-legend-godot4 --version v1.0.0
   ```

---

## 五、GitHub 自动打包 Windows `.exe` 与在线热更发版流程

工程已预置 `.github/workflows/build-windows.yml` 自动化流水线与本地批处理脚本：

### 1. 日常同步代码到 GitHub
- **Windows**：直接双击根目录 **`一键自动上传更新到GitHub.bat`**（或 `push_to_github.bat`）。
- **macOS / Linux**：运行 **`一键自动上传更新到GitHub_Mac或Linux.command`**。
- 每次推送到 `main` 分支，GitHub Actions 都会自动执行 xUnit 回归测试并构建 Windows x64 客户端产物。

### 2. 发布新版本（触发玩家客户端内「一键版本更新」）
- **无需改动存档结构的新功能迭代**：
  - 新增货币、新难度、新装备附魔或角色扩展属性可直接读写 `SaveDataV2` 预置的扩展容器（`Currencies`、`StageRecords`、`ExtraEquippedSlots`、`CustomStats` 等），新旧存档天然双向兼容。
  - 双击 **`release_new_version.bat`**（或命令行执行 `release_new_version.bat v1.1.0 "新增深渊秘境与高阶神兵"`），推送 `v*` 版本标签后，GitHub Actions 会自动编译打包并发布完整包 `ShenbingLegend_Windows_x64.zip`、增量补丁包 `ShenbingLegend_Patch_<版本>.zip`（或在仅改代码时勾选生成约 `0.4 MB` 极速代码热更包）以及 `version_manifest.json` 到 **GitHub Releases**。
- **涉及存档结构升级的重构或数值折算**：
  1. 在 `src/Core.Simulation/GameModels.cs` 中将 `SaveDataV2.LatestSchemaVersion` 递增（例如 `3 -> 4`）；
  2. 在 `src/Core.Simulation/SaveMigrator.cs` 中追加 `v3 -> v4` 纯函数迁移逻辑与 `MigrationHistory` 幂等补偿节点；
  3. 使用 `release_new_version.bat` 推送新版本标签后，老玩家在游戏主标题右上角或设置菜单点击 **「版本更新」→「立即下载更新」→「立即重启应用」**：
     - 外部 PowerShell 跳板等待旧进程退出后，先将旧版本备份至 `rollback_prev/`，再原子替换新程序集与资源包（异常自动回滚防变砖），随后拉起新版客户端；
     - 本地存档独立存放于 `%APPDATA%\Godot\app_userdata\...\saves`，不受客户端文件替换影响；
     - 新版首次加载旧存档时，`SaveManager` 自动冻结 `.v3.archive.json` 永久备份快照，`SaveMigrator` 自动完成无损升级与补偿发放。
