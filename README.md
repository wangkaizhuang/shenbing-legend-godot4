# 神兵物语 · Godot 4 + C# (.NET 8) 桌面客户端工程

本工程严格按照《SDD v2.0 唯一总纲规格书》构建，采用 **Core.Simulation（纯 C# 确定性核心）+ Presentation.Godot（Godot 4 表现层）+ data（外部 JSON 配置表）+ xUnit 自动化回归测试** 的四层架构。

## 方式一：GitHub Actions 云端一键自动打包 Windows `.exe`（本机零安装）

工程内已预置 `.github/workflows/build-windows.yml`，上传到 GitHub 后会自动先跑 `dotnet test` 单元测试，再导出独立的 `ShenbingLegend.exe`：

1. 在 GitHub 新建一个仓库（公开或私有均可，例如 `shenbing-legend`）。
2. 将解压后的 `shenbing_godot4_client` 目录内的**所有文件**（包含 `.github` 文件夹与 `project.godot`）上传或推送到仓库的 `main` 分支：
   ```bash
   cd shenbing_godot4_client
   git init -b main
   git add .
   git commit -m "init: Shenbing Legend Godot 4 client"
   git remote add origin https://github.com/<你的用户名>/<你的仓库名>.git
   git push -u origin main
   ```
3. 打开 GitHub 仓库页面，点击顶部 **Actions** 标签页，即可看到 **Build Windows Desktop (.exe)** 工作流自动运行（也可点击右侧 **Run workflow** 手动触发）。
4. 等待约 3–5 分钟显示绿色对勾后，点进该次运行记录，在底部 **Artifacts** 区域下载 **`ShenbingLegend_Windows_x64`**。
5. 解压后双击 **`ShenbingLegend.exe`** 即可在 Windows 10/11 直接离线运行。

## 方式二：本地 Windows 电脑用 Godot 4 运行与导出

1. 安装 **Godot 4.3+ (.NET 版)** 与 **.NET 8.0 SDK**。
2. 运行无头确定性自动化测试（无需打开编辑器）：
   ```bash
   dotnet test tests/Core.Simulation.Tests/Core.Simulation.Tests.csproj
   ```
3. 使用 Godot 4.3+ (.NET) 导入本目录的 `project.godot`，按 `F5` 即可运行客户端（默认 P1 `AD/K/J/C/1`，P2 `←→/Num2/Num1/Num0/Num4`）。
4. 导出桌面端安装程序：在 Godot 菜单点击 **项目 → 导出**，选择已预置好的 `Windows Desktop (.exe)` 或 `macOS (.dmg)` 预设即可。
