using Godot;
using ShenbingLegend.Core.Simulation;

namespace ShenbingLegend.Presentation.Godot;

public partial class MainGame
{
    private enum UpdaterUiPhase
    {
        Idle = 0,
        Checking = 1,
        UpToDate = 2,
        UpdateAvailable = 3,
        Downloading = 4,
        StagedReady = 5,
        NoReleaseYet = 6,
        Error = 7
    }

    // ─── Single Source of Truth Layout Rectangles for Hand-Painted Update UI ───
    private static readonly Rect2 BtnTitleUpdateRect     = new(1100f, 18f, 162f, 36f);
    private static readonly Rect2 BtnHudMuteAdjustedRect = new(534f, 434f, 101f, 28f);
    private static readonly Rect2 BtnHudUpdateRect       = new(645f, 434f, 101f, 28f);
    private static readonly Rect2 UpdateModalRect        = new(310f, 118f, 660f, 484f);
    private static Rect2 BtnUpdateCloseRect              => GetModalRubyCloseRect(UpdateModalRect);
    private static readonly Rect2 BtnUpdateMirrorRect    = new(746f, 232f, 142f, 28f);
    private static readonly Rect2 BtnUpdatePrimaryRect   = new(388f, 484f, 184f, 38f);
    private static readonly Rect2 BtnUpdateGithubRect    = new(584f, 484f, 166f, 38f);
    private static readonly Rect2 BtnUpdateCancelBtnRect = new(762f, 484f, 130f, 38f);

    private static Rect2 GetSaveSlotNewerVersionButtonRect(Rect2 slotCard) =>
        new(slotCard.Position.X + 25f, slotCard.Position.Y + 164f, 140f, 32f);

    // ─── Runtime State (Thread-Safe Marshaled from Background Async Tasks) ───
    private ClientUpdateService _updater = null!;
    private readonly object _updateSync = new();
    private bool _updateModalOpen = false;
    private bool _updatePausedWorldOnOpen = false;
    private UpdaterUiPhase _updatePhase = UpdaterUiPhase.Idle;
    private UpdateCheckResult? _lastUpdateCheck;
    private StagedUpdateReady? _stagedUpdate;
    private CancellationTokenSource? _updateCts;
    private float _updateProgressRatio = 0f;
    private string _updateStatusLine = "";
    private string _updateErrorDetail = "";
    private bool _updateUiDirty = false;
    private string? _pendingUpdateToastText;
    private Color _pendingUpdateToastColor = new("#fde047");
    private int _autoCheckBootDelayTicks = 90; // Silent check 1.5s after Title Screen boot
    private bool _autoCheckTriggered = false;

    // Headless visual verification director (--update-ui-audit)
    private bool _updateUiAuditMode = false;
    private int _updateUiAuditTick = 0;

    private bool HasDetectedRemoteUpdate
    {
        get
        {
            lock (_updateSync)
            {
                return _updatePhase == UpdaterUiPhase.UpdateAvailable ||
                       _updatePhase == UpdaterUiPhase.Downloading ||
                       _updatePhase == UpdaterUiPhase.StagedReady ||
                       (_lastUpdateCheck?.Status == UpdateCheckStatus.UpdateAvailable);
            }
        }
    }

    private void InitAutoUpdater()
    {
        string exePath = OS.GetExecutablePath();
        string? exeDir = string.IsNullOrWhiteSpace(exePath) ? null : System.IO.Path.GetDirectoryName(exePath);
        if (string.IsNullOrWhiteSpace(exeDir))
            exeDir = System.AppContext.BaseDirectory;

        _updater = new ClientUpdateService(exeDir, OS.GetUserDataDir());
        string effVer = _updater.ResolveEffectiveAppVersion();
        _updateStatusLine = $"就绪 · 目标仓库 {_updater.Config.RepoSlug}";

        if (System.Environment.GetEnvironmentVariable("SHENBING_UPDATE_UI_AUDIT") == "1")
            _updateUiAuditMode = true;
        CheckInitPlaytestAudit();

        string? cliUpdatedFrom = null;
        var args = OS.GetCmdlineUserArgs();
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "--update-ui-audit")
                _updateUiAuditMode = true;
            else if (args[i] == "--updated-from" && i + 1 < args.Length)
                cliUpdatedFrom = args[i + 1];
        }

        // Consume post-trampoline update result if we just restarted from an in-app update
        var lastExec = _updater.ConsumeLastUpdateResult();
        if (lastExec != null)
        {
            if (string.Equals(lastExec.Status, "success", StringComparison.OrdinalIgnoreCase))
            {
                ShowToast($"★ 已成功更新至 v{effVer}！读取旧存档时将自动冻结备份并无损同步新功能数据", new Color("#4ade80"));
            }
            else if (string.Equals(lastExec.Status, "rolled_back", StringComparison.OrdinalIgnoreCase))
            {
                ShowToast($"⚠ 上次更新写入受阻，已自动回滚保护原客户端：{lastExec.Error}", new Color("#fbbf24"));
            }
        }
        else if (!string.IsNullOrWhiteSpace(cliUpdatedFrom) &&
                 !string.Equals(cliUpdatedFrom, effVer, StringComparison.OrdinalIgnoreCase))
        {
            ShowToast($"★ 客户端已由 v{cliUpdatedFrom.TrimStart('v', 'V')} 升级至 v{effVer}，本地存档已就绪", new Color("#4ade80"));
        }
    }

    private void TickAutoUpdater()
    {
        if (TickPlaytestAuditIfActive()) return;
        if (_updateUiAuditMode)
        {
            RunUpdateUiAuditTick();
            return;
        }

        bool needRedraw = false;
        string? toastMsg = null;
        Color toastCol = default;

        lock (_updateSync)
        {
            if (_updateUiDirty)
            {
                _updateUiDirty = false;
                needRedraw = true;
            }
            if (_pendingUpdateToastText != null)
            {
                toastMsg = _pendingUpdateToastText;
                toastCol = _pendingUpdateToastColor;
                _pendingUpdateToastText = null;
            }
        }

        if (toastMsg != null)
        {
            ShowToast(toastMsg, toastCol);
            needRedraw = true;
        }

        // Silent background check once after startup (skipped during automated test/audit modes)
        if (!_autoCheckTriggered && !_demoRecordMode && !_gearAuditMode && !_combatAuditMode && _mode == ScreenMode.Title)
        {
            if (_autoCheckBootDelayTicks > 0)
            {
                _autoCheckBootDelayTicks--;
            }
            else
            {
                _autoCheckTriggered = true;
                StartAsyncUpdateCheck(silentBackground: true);
            }
        }

        if (_updateModalOpen && (_updatePhase == UpdaterUiPhase.Checking || _updatePhase == UpdaterUiPhase.Downloading))
            needRedraw = true;
        else if (_mode == ScreenMode.Title && HasDetectedRemoteUpdate)
            needRedraw = true;

        if (needRedraw)
            QueueRedraw();
    }

    private void OpenUpdateModal()
    {
        CancelAllHeroCharges();
        if (_settingsMenuOpen)
        {
            _settingsMenuOpen = false;
            _updatePausedWorldOnOpen = true;
            _world.IsPaused = true;
        }
        else if (_mode == ScreenMode.Playing && !_world.IsPaused)
        {
            _updatePausedWorldOnOpen = true;
            _world.IsPaused = true;
        }
        else
        {
            _updatePausedWorldOnOpen = false;
        }

        _updateModalOpen = true;
        PlaySfx("ui_click", 0f, -4f, 0);

        UpdaterUiPhase phaseSnap;
        lock (_updateSync) { phaseSnap = _updatePhase; }
        if (phaseSnap == UpdaterUiPhase.Idle)
        {
            _autoCheckTriggered = true;
            StartAsyncUpdateCheck(silentBackground: false);
        }
        QueueRedraw();
    }

    private void CloseUpdateModal()
    {
        UpdaterUiPhase phaseSnap;
        lock (_updateSync) { phaseSnap = _updatePhase; }
        if (phaseSnap == UpdaterUiPhase.Downloading)
        {
            CancelActiveUpdateTask("已取消下载任务");
        }

        _updateModalOpen = false;
        if (_updatePausedWorldOnOpen && _mode == ScreenMode.Playing)
        {
            _world.IsPaused = false;
            _input.ResetState();
        }
        _updatePausedWorldOnOpen = false;
        PlaySfx("ui_click", 0f, -5f, 0);
        QueueRedraw();
    }

    private void CancelActiveUpdateTask(string reason)
    {
        try { _updateCts?.Cancel(); } catch { }
        lock (_updateSync)
        {
            _updatePhase = _lastUpdateCheck?.Status == UpdateCheckStatus.UpdateAvailable
                ? UpdaterUiPhase.UpdateAvailable
                : UpdaterUiPhase.Idle;
            _updateProgressRatio = 0f;
            _updateStatusLine = reason;
            _updateUiDirty = true;
        }
    }

    private void StartAsyncUpdateCheck(bool silentBackground)
    {
        try { _updateCts?.Cancel(); } catch { }
        var cts = new CancellationTokenSource();
        _updateCts = cts;

        lock (_updateSync)
        {
            _updatePhase = UpdaterUiPhase.Checking;
            _stagedUpdate = null;
            _updateProgressRatio = 0.12f;
            _updateErrorDetail = "";
            _updateStatusLine = $"正在连接 {ClientUpdateService.GetMirrorModeLabel(_updater.Config.MirrorMode)} 检查 GitHub 最新版本清单...";
            _updateUiDirty = true;
        }

        _ = Task.Run(async () =>
        {
            try
            {
                var res = await _updater.CheckForUpdateAsync(cts.Token).ConfigureAwait(false);
                if (cts.IsCancellationRequested) return;

                lock (_updateSync)
                {
                    _lastUpdateCheck = res;
                    switch (res.Status)
                    {
                        case UpdateCheckStatus.UpdateAvailable:
                            _updatePhase = UpdaterUiPhase.UpdateAvailable;
                            _updateProgressRatio = 0f;
                            _updateStatusLine = $"已就绪 ({res.ActiveSourceLabel})：{res.SelectedPackage?.KindLabel} · {res.SelectedPackage?.FormattedSize}";
                            if (silentBackground && !_updateModalOpen)
                            {
                                _pendingUpdateToastText = $"★ 发现新版本 v{res.RemoteVersion}！点击右上角「版本更新」即可一键升级";
                                _pendingUpdateToastColor = new Color("#fde047");
                            }
                            break;

                        case UpdateCheckStatus.UpToDate:
                            _updatePhase = UpdaterUiPhase.UpToDate;
                            _updateProgressRatio = 1f;
                            _updateStatusLine = $"校验完成 ({res.ActiveSourceLabel})：当前 v{res.LocalVersion} 已是最新发布版本";
                            break;

                        case UpdateCheckStatus.NoReleasePublishedYet:
                            _updatePhase = UpdaterUiPhase.NoReleaseYet;
                            _updateProgressRatio = 0f;
                            _updateStatusLine = "仓库尚未发布首个 GitHub Release 版本标签";
                            _updateErrorDetail = res.Message;
                            break;

                        default:
                            _updatePhase = silentBackground ? UpdaterUiPhase.Idle : UpdaterUiPhase.Error;
                            _updateProgressRatio = 0f;
                            _updateStatusLine = silentBackground
                                ? $"就绪 · 目标仓库 {_updater.Config.RepoSlug}"
                                : "连接更新源未成功，可切换镜像源或打开 GitHub 发布页";
                            _updateErrorDetail = res.Message;
                            break;
                    }
                    _updateUiDirty = true;
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                lock (_updateSync)
                {
                    _updatePhase = silentBackground ? UpdaterUiPhase.Idle : UpdaterUiPhase.Error;
                    _updateProgressRatio = 0f;
                    _updateErrorDetail = ex.Message;
                    _updateStatusLine = silentBackground
                        ? $"就绪 · 目标仓库 {_updater.Config.RepoSlug}"
                        : $"检查异常：{ex.Message}";
                    _updateUiDirty = true;
                }
            }
        });
    }

    private void StartAsyncUpdateDownload()
    {
        UpdateCheckResult? checkSnap;
        lock (_updateSync) { checkSnap = _lastUpdateCheck; }
        if (checkSnap?.SelectedPackage == null) return;

        try { _updateCts?.Cancel(); } catch { }
        var cts = new CancellationTokenSource();
        _updateCts = cts;
        var pkg = checkSnap.SelectedPackage;
        string remoteVer = checkSnap.RemoteVersion;
        string mirrorPrefix = checkSnap.ActiveMirrorPrefix;

        lock (_updateSync)
        {
            _updatePhase = UpdaterUiPhase.Downloading;
            _stagedUpdate = null;
            _updateProgressRatio = 0.03f;
            _updateErrorDetail = "";
            _updateStatusLine = $"正在建立连接下载 v{remoteVer} ({pkg.KindLabel})...";
            _updateUiDirty = true;
        }

        var progress = new Progress<UpdateProgress>(p =>
        {
            lock (_updateSync)
            {
                if (_updatePhase != UpdaterUiPhase.Downloading) return;
                _updateProgressRatio = Math.Clamp(p.Ratio01, 0.02f, 1f);
                _updateStatusLine = p.PhaseText;
                _updateUiDirty = true;
            }
        });

        _ = Task.Run(async () =>
        {
            var staged = await _updater.DownloadVerifyAndStageAsync(pkg, remoteVer, mirrorPrefix, progress, cts.Token).ConfigureAwait(false);
            if (cts.IsCancellationRequested) return;

            lock (_updateSync)
            {
                if (staged.Ok)
                {
                    _stagedUpdate = staged;
                    _updatePhase = UpdaterUiPhase.StagedReady;
                    _updateProgressRatio = 1f;
                    _updateStatusLine = $"✓ SHA-256 校验通过 ({staged.FileCount} 个文件已暂存) · 点击立即重启完成热替换";
                    _pendingUpdateToastText = $"v{remoteVer} 更新包校验通过！点击「立即重启应用」即可生效";
                    _pendingUpdateToastColor = new Color("#4ade80");
                }
                else
                {
                    _stagedUpdate = null;
                    _updatePhase = UpdaterUiPhase.Error;
                    _updateProgressRatio = 0f;
                    _updateErrorDetail = staged.ErrorMessage;
                    _updateStatusLine = staged.ErrorMessage;
                }
                _updateUiDirty = true;
            }
        });
    }

    private void ApplyStagedUpdateAndRestart()
    {
        StagedUpdateReady? stagedSnap;
        lock (_updateSync) { stagedSnap = _stagedUpdate; }
        if (stagedSnap == null || !stagedSnap.Ok) return;

        // 1. Safely flush & persist current player save before exiting!
        if (_mode != ScreenMode.Title && _world.Players.Count > 0 && _activeSaveSlot > 0)
        {
            FlushPendingAutoSave(force: true);
            SaveGameToSlot(_activeSaveSlot, isAuto: true, silent: true);
        }

        try
        {
            string exePath = OS.GetExecutablePath();
            string exeName = string.IsNullOrWhiteSpace(exePath) ? "ShenbingLegend.exe" : System.IO.Path.GetFileName(exePath);
            if (!exeName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                exeName = "ShenbingLegend.exe";

            var plan = _updater.PrepareWindowsTrampoline(
                stagedSnap,
                exeName,
                System.Environment.ProcessId,
                _updater.ResolveEffectiveAppVersion());

            if (ClientUpdateService.TryLaunchWindowsTrampoline(plan, out string launchErr))
            {
                PlaySfx("levelup", 0f, -3f, 0);
                GetTree().Quit(0);
                return;
            }

            lock (_updateSync)
            {
                _updateStatusLine = launchErr;
                _updateUiDirty = true;
            }
            ShowToast(launchErr, new Color("#fbbf24"));
        }
        catch (Exception ex)
        {
            ShowToast($"准备热替换脚本失败：{ex.Message}", new Color("#fca5a5"));
        }
    }

    private void TriggerUpdatePrimaryAction()
    {
        UpdaterUiPhase phaseSnap;
        lock (_updateSync) { phaseSnap = _updatePhase; }

        PlaySfx("ui_click", 0f, -4f, 0);
        switch (phaseSnap)
        {
            case UpdaterUiPhase.Checking:
                return;
            case UpdaterUiPhase.Downloading:
                CancelActiveUpdateTask("已取消下载，可重新点击下载或切换线路");
                QueueRedraw();
                return;
            case UpdaterUiPhase.UpdateAvailable:
                StartAsyncUpdateDownload();
                QueueRedraw();
                return;
            case UpdaterUiPhase.StagedReady:
                ApplyStagedUpdateAndRestart();
                QueueRedraw();
                return;
            default:
                StartAsyncUpdateCheck(silentBackground: false);
                QueueRedraw();
                return;
        }
    }

    private bool HandleUpdateModalInput(InputEvent @event)
    {
        if (!_updateModalOpen) return false;

        if (@event is InputEventKey ik && ik.Pressed && !ik.Echo)
        {
            Key pk = ik.PhysicalKeycode != Key.None ? ik.PhysicalKeycode : ik.Keycode;
            if (pk == Key.Escape)
            {
                _escPrev = true;
                CloseUpdateModal();
                return true;
            }
            if (pk == Key.Enter || pk == Key.KpEnter)
            {
                _enterPrev = true;
                TriggerUpdatePrimaryAction();
                return true;
            }
            return true;
        }

        if (@event is InputEventMouseMotion mmUpd)
        {
            _mousePos = EventMouseToCanvas(mmUpd);
            QueueRedraw();
            return true;
        }

        if (@event is InputEventMouseButton mb && mb.Pressed && mb.ButtonIndex == MouseButton.Left)
        {
            Vector2 mp = EventMouseToCanvas(mb);
            _mousePos = mp;
            if (BtnUpdateCloseRect.HasPoint(mp) || BtnUpdateCancelBtnRect.HasPoint(mp))
            {
                CloseUpdateModal();
                return true;
            }

            UpdaterUiPhase phaseSnap;
            lock (_updateSync) { phaseSnap = _updatePhase; }
            bool isBusy = phaseSnap == UpdaterUiPhase.Checking || phaseSnap == UpdaterUiPhase.Downloading;

            if (!isBusy && BtnUpdateMirrorRect.HasPoint(mp))
            {
                _updater.CycleMirrorMode();
                string mLbl = ClientUpdateService.GetMirrorModeLabel(_updater.Config.MirrorMode);
                lock (_updateSync)
                {
                    _updateStatusLine = $"已切换更新线路为【{mLbl}】，点击检查或下载即可生效";
                }
                PlaySfx("ui_click", 0f, -5f, 0);
                ShowToast($"更新线路已切换：{mLbl}", new Color("#fde047"));
                QueueRedraw();
                return true;
            }

            if (BtnUpdatePrimaryRect.HasPoint(mp))
            {
                TriggerUpdatePrimaryAction();
                return true;
            }

            if (BtnUpdateGithubRect.HasPoint(mp))
            {
                PlaySfx("ui_click", 0f, -4f, 0);
                OS.ShellOpen(_updater.GetGitHubReleasesPageUrl());
                ShowToast("已在系统浏览器打开 GitHub Releases 发布页", new Color("#7dd3fc"));
                QueueRedraw();
                return true;
            }

            if (!UpdateModalRect.HasPoint(mp) && phaseSnap != UpdaterUiPhase.Downloading)
            {
                CloseUpdateModal();
                return true;
            }
            return true;
        }

        return false;
    }

    private void DrawTitleUpdateBadgeButton()
    {
        bool hasUpd = HasDetectedRemoteUpdate;
        string effVer = _updater != null ? _updater.ResolveEffectiveAppVersion() : SaveDataV2.CurrentAppVersion;
        string remoteVer = effVer;
        lock (_updateSync)
        {
            if (_lastUpdateCheck != null && !string.IsNullOrEmpty(_lastUpdateCheck.RemoteVersion))
                remoteVer = _lastUpdateCheck.RemoteVersion;
        }

        if (hasUpd && _texSoftRadialGlow != null)
        {
            float pulse = 0.65f + 0.35f * MathF.Sin(Time.GetTicksMsec() * 0.007f);
            DrawTextureRect(_texSoftRadialGlow, BtnTitleUpdateRect.Grow(12f), false, new Color(1f, 0.86f, 0.28f, 0.42f * pulse));
        }

        string label = hasUpd ? $"★ 发现新版 v{remoteVer}" : $"版本更新 · v{effVer}";
        DrawCarvedWoodButton(BtnTitleUpdateRect, label, highlightStyle: hasUpd, enabled: true);
    }

    private void DrawUpdateModal()
    {
        if (!_updateModalOpen || _updater == null) return;

        UpdaterUiPhase phase;
        UpdateCheckResult? check;
        StagedUpdateReady? staged;
        float progRatio;
        string statusLine;
        string errDetail;

        lock (_updateSync)
        {
            phase = _updatePhase;
            check = _lastUpdateCheck;
            staged = _stagedUpdate;
            progRatio = _updateProgressRatio;
            statusLine = _updateStatusLine;
            errDetail = _updateErrorDetail;
        }

        // Translucent dark backdrop
        DrawRect(new Rect2(0f, 0f, 1280f, 720f), new Color(0.03f, 0.02f, 0.01f, 0.74f));

        // 1. Hand-Painted Carved Mahogany & Crimson-Ribbon Modal Frame (_texUiModalFrame)
        if (_texUiModalFrame != null)
        {
            DrawTextureRect(_texUiModalFrame, new Rect2(UpdateModalRect.Position + new Vector2(6f, 8f), UpdateModalRect.Size), false, new Color(0f, 0f, 0f, 0.52f));
            DrawTextureRect(_texUiModalFrame, UpdateModalRect, false);
        }
        else
        {
            DrawNineSliceTexture(_texUiDarkWoodPlaque, UpdateModalRect, 36f, 18f);
        }

        DrawStringShadow(new Vector2(430f, 167f), "版本更新与数据同步", 18, new Color("#fef08a"), HorizontalAlignment.Center, 420f);
        if (BtnUpdateCloseRect.HasPoint(_mousePos) && _texSoftRadialGlow != null)
            DrawTextureRect(_texSoftRadialGlow, BtnUpdateCloseRect.Grow(6f), false, new Color(1f, 0.92f, 0.48f, 0.46f));

        // 2. Top Dark-Wood Version & Mirror Switcher Plaque
        Rect2 topPlaque = new(384f, 226f, 512f, 40f);
        DrawNineSliceTexture(_texUiDarkWoodPlaque, topPlaque, 34f, 12f);
        string localVer = _updater.ResolveEffectiveAppVersion();
        DrawStringShadow(new Vector2(398f, 251f),
            $"当前版本：v{localVer}  ·  存档底座：Schema v{SaveDataV2.LatestSchemaVersion}",
            12, new Color("#fef3c7"), HorizontalAlignment.Left, 338f);

        bool isBusy = phase == UpdaterUiPhase.Checking || phase == UpdaterUiPhase.Downloading;
        string mirrorLbl = ClientUpdateService.GetMirrorModeLabel(_updater.Config.MirrorMode);
        DrawCarvedWoodButton(BtnUpdateMirrorRect, $"源：{mirrorLbl} ⇄", false, enabled: !isBusy);

        // 3. Center Aged-Parchment Release Notes & Data-Safety Card
        Rect2 card = new(384f, 274f, 512f, 152f);
        DrawNineSliceTexture(_texUiParchmentCard, card, 34f, 14f);

        float textX = 400f;
        float maxTextW = 480f;

        if ((phase == UpdaterUiPhase.UpdateAvailable || phase == UpdaterUiPhase.Downloading || phase == UpdaterUiPhase.StagedReady) && check != null)
        {
            string title = !string.IsNullOrWhiteSpace(check.Manifest?.Title)
                ? check.Manifest!.Title
                : $"发现新版本 v{check.RemoteVersion}";
            DrawString(_font, new Vector2(textX, 299f), $"★ {title}", HorizontalAlignment.Left, maxTextW, 14, new Color("#7c2d12"));

            string pkgBadge = check.SelectedPackage != null
                ? $"智能匹配：{check.SelectedPackage.KindLabel} ({check.SelectedPackage.FormattedSize}) · SHA-256 强校验"
                : $"目标版本：v{check.RemoteVersion}";
            DrawString(_font, new Vector2(textX, 319f), pkgBadge, HorizontalAlignment.Left, maxTextW, 11, new Color("#92400e"));

            string dataSafetyLine = check.RequiresSaveMigration
                ? $"✓ 含存档升级 (Schema v{SaveDataV2.LatestSchemaVersion} → v{check.TargetSchemaVersion})：重启读档自动冻结旧版快照并无损升级"
                : "✓ 存档无缝兼容：本地存档独立隔离于用户目录，更新程序绝不覆盖进度";
            DrawString(_font, new Vector2(textX, 339f), dataSafetyLine, HorizontalAlignment.Left, maxTextW, 11, new Color("#166534"));

            var notes = check.Manifest?.Changelog;
            if (notes != null && notes.Count > 0)
            {
                int maxLines = Math.Min(3, notes.Count);
                for (int i = 0; i < maxLines; i++)
                {
                    DrawString(_font, new Vector2(textX + 4f, 362f + i * 20f), $"• {notes[i]}", HorizontalAlignment.Left, maxTextW - 8f, 11, new Color("#451a03"));
                }
            }
            else
            {
                DrawString(_font, new Vector2(textX + 4f, 364f), "• 包含最新功能特性、问题修复与存档数据兼容支持。", HorizontalAlignment.Left, maxTextW - 8f, 11, new Color("#451a03"));
            }
        }
        else if (phase == UpdaterUiPhase.UpToDate)
        {
            DrawString(_font, new Vector2(textX, 302f), $"✓ 当前客户端 (v{localVer}) 已是 GitHub 最新发布版本", HorizontalAlignment.Left, maxTextW, 14, new Color("#166534"));
            DrawString(_font, new Vector2(textX, 328f), $"更新仓库：github.com/{_updater.Config.RepoSlug}", HorizontalAlignment.Left, maxTextW, 11, new Color("#5c3317"));
            DrawString(_font, new Vector2(textX, 352f), "• 存档物理隔离：所有存档独立保存在系统用户目录，更新零丢失风险", HorizontalAlignment.Left, maxTextW, 11, new Color("#451a03"));
            DrawString(_font, new Vector2(textX, 374f), "• 智能三档增量：支持 0.4MB 代码热更包 / 32MB 资源补丁包 / 完整包自动优选", HorizontalAlignment.Left, maxTextW, 11, new Color("#451a03"));
            DrawString(_font, new Vector2(textX, 396f), "• 存档自动升级：新版本若含数据结构调整，重启读档即自动备份并无损迁移", HorizontalAlignment.Left, maxTextW, 11, new Color("#451a03"));
        }
        else if (phase == UpdaterUiPhase.NoReleaseYet || phase == UpdaterUiPhase.Error)
        {
            string head = phase == UpdaterUiPhase.NoReleaseYet
                ? "提示：GitHub 仓库尚未发布首个 Release 版本包"
                : "提示：暂未能从当前线路拉取到更新清单";
            DrawString(_font, new Vector2(textX, 302f), head, HorizontalAlignment.Left, maxTextW, 13, new Color("#991b1b"));
            DrawString(_font, new Vector2(textX, 326f),
                string.IsNullOrWhiteSpace(errDetail) ? statusLine : errDetail,
                HorizontalAlignment.Left, maxTextW, 11, new Color("#5c3317"));
            DrawString(_font, new Vector2(textX, 354f), $"• 目标仓库：github.com/{_updater.Config.RepoSlug}", HorizontalAlignment.Left, maxTextW, 11, new Color("#451a03"));
            DrawString(_font, new Vector2(textX, 376f), "• 若国内网络直连受限，可点击右上角「源：自动优选 ⇄」切换加速镜像重试", HorizontalAlignment.Left, maxTextW, 11, new Color("#451a03"));
            DrawString(_font, new Vector2(textX, 398f), "• 亦可点击下方「GitHub 发布页」通过浏览器直接查看或手动下载新版", HorizontalAlignment.Left, maxTextW, 11, new Color("#451a03"));
        }
        else
        {
            string head = phase == UpdaterUiPhase.Checking ? "正在连接 GitHub Releases 检查更新..." : "GitHub 在线版本更新与用户数据自动升级";
            DrawString(_font, new Vector2(textX, 302f), head, HorizontalAlignment.Left, maxTextW, 14, new Color("#7c2d12"));
            DrawString(_font, new Vector2(textX, 328f), $"绑定仓库：github.com/{_updater.Config.RepoSlug}", HorizontalAlignment.Left, maxTextW, 11, new Color("#5c3317"));
            DrawString(_font, new Vector2(textX, 352f), "• 一键热替换：自动暂存校验 SHA-256，退出解锁后原子替换并失败自动回滚", HorizontalAlignment.Left, maxTextW, 11, new Color("#451a03"));
            DrawString(_font, new Vector2(textX, 374f), "• 数据零影响：程序目录与本地存档完全分离，升级后自动保留全部角色与神兵", HorizontalAlignment.Left, maxTextW, 11, new Color("#451a03"));
            DrawString(_font, new Vector2(textX, 396f), "• 跨版本快照：遇到存档结构升级时，自动生成 .archive.json 永久快照保底", HorizontalAlignment.Left, maxTextW, 11, new Color("#451a03"));
        }

        // 4. Progress & Integrity Trough Plaque
        Rect2 progPlaque = new(384f, 434f, 512f, 40f);
        DrawNineSliceTexture(_texUiDarkWoodPlaque, progPlaque, 32f, 10f);
        DrawStringShadow(new Vector2(398f, 449f), statusLine, 10, new Color("#fef08a"), HorizontalAlignment.Left, 484f);

        float displayBar = phase == UpdaterUiPhase.Checking
            ? (0.25f + 0.20f * (0.5f + 0.5f * MathF.Sin(Time.GetTicksMsec() * 0.008f)))
            : Math.Clamp(progRatio, 0f, 1f);
        Color barCol = phase == UpdaterUiPhase.StagedReady || phase == UpdaterUiPhase.UpToDate
            ? new Color("#22c55e")
            : (phase == UpdaterUiPhase.Error ? new Color("#dc2626") : new Color("#eab308"));
        DrawGlossyBar(new Rect2(398f, 456f, 484f, 11f), displayBar, displayBar, new Color("#1a0d07"), barCol);

        // 5. Bottom Carved-Wood Action Bar
        (string priLabel, bool priHighlight, bool priEnabled, bool priDanger) = phase switch
        {
            UpdaterUiPhase.Checking        => ("检查中...",           false, false, false),
            UpdaterUiPhase.Downloading     => ("取消下载",             false, true,  true),
            UpdaterUiPhase.UpdateAvailable => ("立即下载更新 [Enter]", true,  true,  false),
            UpdaterUiPhase.StagedReady     => ("立即重启应用 [Enter]", true,  true,  false),
            _                              => ("检查新版本 [Enter]",   true,  true,  false)
        };

        DrawCarvedWoodButton(BtnUpdatePrimaryRect, priLabel, priHighlight, priEnabled, dangerStyle: priDanger);
        DrawCarvedWoodButton(BtnUpdateGithubRect, "GitHub 发布页", false, true);
        DrawCarvedWoodButton(BtnUpdateCancelBtnRect, "关闭 [Esc]", false, true);
    }

    private void RunUpdateUiAuditTick()
    {
        _updateUiAuditTick++;
        string outDir = System.Environment.GetEnvironmentVariable("SHENBING_AUDIT_DIR") ?? "verify_update_ui";
        System.IO.Directory.CreateDirectory(outDir);

        var demoManifest = new ReleaseManifest
        {
            AppVersion = "1.1.0",
            SchemaVersion = 4,
            MinCompatibleSchemaVersion = 1,
            MinPatchableAppVersion = "1.0.0",
            Title = "神兵传奇 v1.1.0 · 深渊秘境与V4存档平滑升级",
            Changelog = new List<string>
            {
                "新增无尽深渊第5难度与高阶词条神兵掉落",
                "内置 Schema v3 → v4 存档自动快照备份与无损迁移补偿",
                "优化双人同屏灵宠合体特效与极速热更下载体验"
            },
            PatchUrl = "https://github.com/wangkaizhuang/shenbing-legend-godot4/releases/download/v1.1.0/ShenbingLegend_Patch_v1.1.0.zip",
            PatchSha256 = new string('a', 64),
            PatchSizeBytes = 33344716
        };
        var demoPkg = ClientUpdateService.SelectBestPackage(demoManifest, "1.0.0")!;
        var demoCheck = new UpdateCheckResult
        {
            Status = UpdateCheckStatus.UpdateAvailable,
            LocalVersion = "1.0.0",
            RemoteVersion = "1.1.0",
            Manifest = demoManifest,
            SelectedPackage = demoPkg,
            ActiveSourceLabel = "国内加速镜像 A",
            RequiresSaveMigration = true,
            TargetSchemaVersion = 4,
            Message = "发现新版本 v1.1.0"
        };

        if (_updateUiAuditTick == 4)
        {
            lock (_updateSync)
            {
                _lastUpdateCheck = demoCheck;
                _updatePhase = UpdaterUiPhase.UpdateAvailable;
            }
            QueueRedraw();
        }
        else if (_updateUiAuditTick == 8)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/01_title_update_badge.png");
            _updateModalOpen = true;
            lock (_updateSync)
            {
                _lastUpdateCheck = demoCheck;
                _updatePhase = UpdaterUiPhase.UpdateAvailable;
                _updateProgressRatio = 0f;
                _updateStatusLine = "已就绪 (国内加速镜像 A)：轻量增量补丁包 · 31.80 MB";
            }
            QueueRedraw();
        }
        else if (_updateUiAuditTick == 12)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/02_update_modal_available.png");
            lock (_updateSync)
            {
                _updatePhase = UpdaterUiPhase.Downloading;
                _updateProgressRatio = 0.64f;
                _updateStatusLine = "正在下载更新包 (20.35 MB / 31.80 MB)...";
            }
            QueueRedraw();
        }
        else if (_updateUiAuditTick == 16)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/03_update_modal_downloading.png");
            _updateModalOpen = false;
            StartNewGame();
            _settingsMenuOpen = true;
            _world.IsPaused = true;
            QueueRedraw();
        }
        else if (_updateUiAuditTick == 20)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/04_settings_update_entry.png");
            GetTree().Quit(0);
        }
    }
}
