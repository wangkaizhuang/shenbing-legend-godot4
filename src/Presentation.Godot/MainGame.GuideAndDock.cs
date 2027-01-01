using System;
using System.Linq;
using Godot;
using ShenbingLegend.Core.Simulation;

namespace ShenbingLegend.Presentation.Godot;

public partial class MainGame
{
    private Texture2D? _texUiBottomMenuDock;
    private Texture2D? _texMedallionShop;
    private Texture2D? _texMedallionBag;
    private Texture2D? _texMedallionPet;
    private Texture2D? _texMedallionMap;
    private Texture2D? _texMedallionKeys;
    private Texture2D? _texMedallionSave;
    private Texture2D? _texMedallionGuide;
    private Texture2D? _texMedallionCodex;
    private Texture2D? _propShopNpc;

    private ScreenMode _bagReturnMode = ScreenMode.Playing;
    private ScreenMode _forgeReturnMode = ScreenMode.Playing;
    private bool _guideCompendiumOpen = false;
    private int _guidePage = 0; // 0=基础战斗与身法, 1=神兵商店(同级核心), 2=共享背包与铁匠锻造, 3=灵宠进化化铠与世界征途
    private bool _guideKeyPrev = false;

    // ─── Bottom-Right Sculpted Gold-Medallion RPG System Dock Geometry (1P, 2P & World Map Unified!) ───
    public static readonly Rect2 BottomSystemDockPlaqueRect = new(836f, 650f, 434f, 64f);
    public static readonly Rect2 WorldMapBottomSystemDockPlaqueRect = new(878f, 658f, 390f, 56f);
    private const int BottomSystemMedallionCount = 7;

    public static Rect2 GetBottomSystemPlaqueRect(bool isWorldMap = false) =>
        isWorldMap ? WorldMapBottomSystemDockPlaqueRect : BottomSystemDockPlaqueRect;

    public static Rect2 GetBottomSystemMedallionRect(int index, bool isWorldMap = false)
    {
        if (isWorldMap)
        {
            const float wmMedSize = 40f;
            const float wmPitch = 50.5f;
            const float wmStartX = 899f;
            const float wmTopY = 646f;
            return new Rect2(wmStartX + index * wmPitch, wmTopY, wmMedSize, wmMedSize);
        }
        const float medSize = 46f;
        const float pitch = 56.5f;
        const float startX = 859f;
        const float topY = 636f;
        return new Rect2(startX + index * pitch, topY, medSize, medSize);
    }

    public static Rect2 GetBottomSystemHitRect(int index, bool isWorldMap = false)
    {
        Rect2 med = GetBottomSystemMedallionRect(index, isWorldMap);
        return new Rect2(med.Position.X - 4f, med.Position.Y - 3f, med.Size.X + 8f, isWorldMap ? 66f : 72f);
    }

    // ─── Floating Non-Blocking Onboarding Guide Scroll (Ch.0 & Ch.1) & Full 4-Page Compendium Geometry ───
    public static readonly Rect2 FloatingGuideBannerRect = new(306f, 80f, 668f, 84f);
    private static Rect2 GetFloatingGuideStepTabRect(int idx) => new(FloatingGuideBannerRect.Position.X + 24f + idx * 92f, FloatingGuideBannerRect.Position.Y + 6f, 86f, 20f);
    public static readonly Rect2 BtnFloatingGuideDetailRect = new(FloatingGuideBannerRect.End.X - 172f, FloatingGuideBannerRect.Position.Y + 6f, 90f, 20f);
    public static readonly Rect2 BtnFloatingGuideCloseRect  = new(FloatingGuideBannerRect.End.X - 76f, FloatingGuideBannerRect.Position.Y + 6f, 52f, 20f);

    public static readonly Rect2 GuideCompendiumPanelRect = new(176f, 78f, 928f, 548f);
    private static Rect2 GetGuideCompendiumTabRect(int idx) => new(GuideCompendiumPanelRect.Position.X + 74f + idx * 198f, GuideCompendiumPanelRect.Position.Y + 86f, 186f, 34f);
    public static readonly Rect2 BtnGuidePrevPageRect = new(GuideCompendiumPanelRect.Position.X + 84f, GuideCompendiumPanelRect.End.Y - 68f, 118f, 34f);
    public static readonly Rect2 BtnGuideNextPageRect = new(GuideCompendiumPanelRect.Position.X + 214f, GuideCompendiumPanelRect.End.Y - 68f, 118f, 34f);
    public static readonly Rect2 BtnGuideGoActionRect = new(GuideCompendiumPanelRect.End.X - 354f, GuideCompendiumPanelRect.End.Y - 68f, 146f, 34f);
    public static readonly Rect2 BtnGuideDismissRect  = new(GuideCompendiumPanelRect.End.X - 196f, GuideCompendiumPanelRect.End.Y - 68f, 114f, 34f);

    // ─── Safe Village (原色村) 3 Peer Functional Buildings + Portal X Anchors ───
    public const float VillageShopCenterX = 390f;
    public const float VillageSmithCenterX = 820f;
    public const float VillageKeeperCenterX = 1250f;
    public const float VillagePortalCenterX = 1860f;

    private void LoadGuideAndDockTextures()
    {
        _texUiBottomMenuDock = LoadHeroMipmappedSheet("res://assets/sprites/ui_bottom_menu_dock.png", out _) ?? LoadSprite("res://assets/sprites/ui_bottom_menu_dock.png");
        _texMedallionShop    = LoadHeroMipmappedSheet("res://assets/sprites/ui_medallion_shop.png", out _)   ?? LoadSprite("res://assets/sprites/ui_medallion_shop.png") ?? _iconHudShop;
        _texMedallionBag     = LoadHeroMipmappedSheet("res://assets/sprites/ui_medallion_bag.png", out _)    ?? LoadSprite("res://assets/sprites/ui_medallion_bag.png")  ?? _eqArmor;
        _texMedallionPet     = LoadHeroMipmappedSheet("res://assets/sprites/ui_medallion_pet.png", out _)    ?? LoadSprite("res://assets/sprites/ui_medallion_pet.png");
        _texMedallionMap     = LoadHeroMipmappedSheet("res://assets/sprites/ui_medallion_map.png", out _)    ?? LoadSprite("res://assets/sprites/ui_medallion_map.png")  ?? _iconHudMap;
        _texMedallionKeys    = LoadHeroMipmappedSheet("res://assets/sprites/ui_medallion_keys.png", out _)   ?? LoadSprite("res://assets/sprites/ui_medallion_keys.png") ?? _iconHudKeys;
        _texMedallionSave    = LoadHeroMipmappedSheet("res://assets/sprites/ui_medallion_save.png", out _)   ?? LoadSprite("res://assets/sprites/ui_medallion_save.png") ?? _iconHudSave;
        _texMedallionGuide   = LoadHeroMipmappedSheet("res://assets/sprites/ui_medallion_guide.png", out _)  ?? LoadSprite("res://assets/sprites/ui_medallion_guide.png");
        _texMedallionCodex   = LoadHeroMipmappedSheet("res://assets/sprites/ui_medallion_codex.png", out _)  ?? LoadSprite("res://assets/sprites/ui_medallion_codex.png") ?? _iconHudMap;
        _propShopNpc         = LoadHeroMipmappedSheet("res://assets/sprites/prop_shop_npc.png", out _)       ?? LoadSprite("res://assets/sprites/prop_shop_npc.png")      ?? _propKeeperNpc;
    }

    private bool IsActiveModalReturningToWorldMap() =>
        (_mode == ScreenMode.ShopModal && _shopReturnMode == ScreenMode.WorldMapModal) ||
        (_mode == ScreenMode.BagModal && _bagReturnMode == ScreenMode.WorldMapModal) ||
        (_mode == ScreenMode.PetModal && _petReturnMode == ScreenMode.WorldMapModal) ||
        (_mode == ScreenMode.ForgeModal && _forgeReturnMode == ScreenMode.WorldMapModal) ||
        ((_mode == ScreenMode.KeybindModal || _mode == ScreenMode.SaveLoadModal) && _modalReturnMode == ScreenMode.WorldMapModal);

    private void OpenBagModal(ScreenMode returnMode = ScreenMode.Playing)
    {
        CancelAllHeroCharges();
        ResetBagTransientState();
        _bagReturnMode = returnMode;
        _settingsMenuOpen = false;
        _guideCompendiumOpen = false;
        _mode = ScreenMode.BagModal;
        _world.IsPaused = true;
        _bagViewPlayer = Math.Clamp(_bagViewPlayer, 0, Math.Max(0, _world.Players.Count - 1));
        _bagMessage = DefaultBagGuideMsg;
        _bagSelectedIdx = Math.Clamp(_bagSelectedIdx, 0, Math.Max(0, _world.SharedInventory.Count - 1));
        _bagPage = Math.Clamp(_bagPage, 0, SimulationWorld.TotalBagPages - 1);
        PlaySfx("ui_click", 0f, -5f, 0);
        QueueRedraw();
    }

    private string FormatCompactSkillRangeLabel(int playerIdx)
    {
        string prefix = playerIdx == 1 ? "p2" : "p1";
        Key k1 = _input.GetKey($"{prefix}_sk1");
        Key k2 = _input.GetKey($"{prefix}_sk2");
        Key k3 = _input.GetKey($"{prefix}_sk3");
        Key k4 = _input.GetKey($"{prefix}_sk4");
        if (k1 == Key.Kp4 && k2 == Key.Kp5 && k3 == Key.Kp6 && k4 == Key.Kp7) return "Num4~7";
        if (k1 == Key.Key1 && k2 == Key.Key2 && k3 == Key.Key3 && k4 == Key.Key4) return "1~4";
        return $"{_input.GetKeyLabel($"{prefix}_sk1")}/{_input.GetKeyLabel($"{prefix}_sk2")}/{_input.GetKeyLabel($"{prefix}_sk3")}/{_input.GetKeyLabel($"{prefix}_sk4")}";
    }

    private string FormatCompactItemRangeLabel(int playerIdx)
    {
        string prefix = playerIdx == 1 ? "p2" : "p1";
        return $"{_input.GetKeyLabel($"{prefix}_item1")}/{_input.GetKeyLabel($"{prefix}_item2")}/{_input.GetKeyLabel($"{prefix}_item3")}/{_input.GetKeyLabel($"{prefix}_item4")}";
    }

    /// <summary>
    /// Authentic 2011 Flash RPG Bottom-Right Carved-Mahogany & Sculpted Gold-Medallion System Dock.
    /// Shared across Stage/Village Map (ScreenMode.Playing) and World Map (ScreenMode.WorldMapModal),
    /// placing Shop (商店) and Bag (背包) side-by-side as top-level peers with live dynamic keycap badges.
    /// </summary>
    private void DrawBottomRightSystemMedallionDock(bool isWorldMap)
    {
        Rect2 plaque = GetBottomSystemPlaqueRect(isWorldMap);
        if (_texSoftRadialGlow != null)
            DrawTextureRect(_texSoftRadialGlow, new Rect2(plaque.Position - new Vector2(12f, 8f), plaque.Size + new Vector2(24f, 18f)), false, new Color(0f, 0f, 0f, 0.42f));

        if (_texUiBottomMenuDock != null)
            DrawTextureRect(_texUiBottomMenuDock, plaque, false);
        else
            DrawNineSliceTexture(_texUiDarkWoodPlaque, plaque, 32f, 12f);

        float plateW = isWorldMap ? 42f : 46f;
        float plateH = isWorldMap ? 15.5f : 17f;
        bool guideHighlight = _guideCompendiumOpen || (!_onboardingHintDismissed && _world.CurrentChapter <= 1 && !isWorldMap);

        for (int i = 0; i < BottomSystemMedallionCount; i++)
        {
            (string Label, string KeyBadge, Texture2D? Icon, bool Highlight) it = i switch
            {
                0 => ("商店", _input.GetKeyLabel("sys_shop"),      _texMedallionShop,  false),
                1 => ("背包", _input.GetKeyLabel("sys_bag"),       _texMedallionBag,   false),
                2 => ("宠物", _input.GetKeyLabel("p1_sp_switch"),  _texMedallionPet,   false),
                3 => (isWorldMap ? "图鉴" : "地图", isWorldMap ? "" : _input.GetKeyLabel("sys_map"), isWorldMap ? _texMedallionCodex : _texMedallionMap, false),
                4 => ("按键", "",                                  _texMedallionKeys,  false),
                5 => ("存档", "F9",                                _texMedallionSave,  false),
                _ => ("指南", _input.GetKeyLabel("sys_guide"),     _texMedallionGuide, guideHighlight),
            };
            Rect2 medR = GetBottomSystemMedallionRect(i, isWorldMap);
            Rect2 hitR = GetBottomSystemHitRect(i, isWorldMap);
            bool hov = !_guideCompendiumOpen && !_codexModalOpen && hitR.HasPoint(_mousePos);
            float liftY = hov ? -3.0f : 0f;
            Rect2 drawMed = new(medR.Position.X, medR.Position.Y + liftY, medR.Size.X, medR.Size.Y);

            if ((hov || it.Highlight) && _texSoftRadialGlow != null)
            {
                float pulse = 0.72f + 0.28f * MathF.Sin(Time.GetTicksMsec() * 0.005f + i);
                Color gCol = hov ? new Color(1f, 0.88f, 0.36f, 0.52f) : new Color(1f, 0.82f, 0.28f, 0.30f * pulse);
                DrawTextureRect(_texSoftRadialGlow, drawMed.Grow(8f), false, gCol);
            }

            // Soft drop shadow + crisp hand-painted golden circular medallion
            if (it.Icon != null)
            {
                DrawTextureRect(it.Icon, new Rect2(drawMed.Position + new Vector2(1.5f, 2.5f), drawMed.Size), false, new Color(0f, 0f, 0f, 0.45f));
                DrawTextureRect(it.Icon, hov ? drawMed.Grow(1.5f) : drawMed, false, hov ? new Color(1.14f, 1.09f, 1.00f, 1f) : Colors.White);
            }

            // Carved miniature wooden/golden nameplate pill tucked neatly at bottom of medallion (zero raw DrawRect boxes!)
            Rect2 plateR = new(medR.GetCenter().X - plateW * 0.5f, medR.End.Y - 3f + liftY * 0.4f, plateW, plateH);
            DrawThreeSliceHoriz((hov || it.Highlight) ? _texUiBtnGold : _texUiBtnDark, plateR, 28f, 8f);
            DrawStringShadow(new Vector2(plateR.Position.X, plateR.Position.Y + (isWorldMap ? 11.4f : 12.4f)), it.Label, isWorldMap ? 9 : 10,
                (hov || it.Highlight) ? new Color("#fef9c3") : new Color("#f7ebd2"), HorizontalAlignment.Center, plateR.Size.X);

            // Dynamic inlaid brass keycap oval at top-right rim of medallion (updates immediately on key rebind!)
            if (!string.IsNullOrEmpty(it.KeyBadge))
            {
                float kw = Math.Clamp(it.KeyBadge.Length * 5.6f + 8.5f, 15f, 34f);
                Rect2 keyPill = new(drawMed.End.X - kw * 0.76f, drawMed.Position.Y - 2f, kw, 13.0f);
                DrawThreeSliceHoriz(_texUiBtnGold, keyPill, 24f, 6f, hov ? new Color(1.12f, 1.08f, 0.98f, 1f) : new Color(0.96f, 0.90f, 0.78f, 0.98f));
                DrawStringShadow(new Vector2(keyPill.Position.X, keyPill.Position.Y + 9.9f), it.KeyBadge, 8, new Color("#fffbeb"), HorizontalAlignment.Center, keyPill.Size.X);
            }
        }
    }

    private bool HandleBottomRightSystemDockClick(Vector2 mp, bool isWorldMap)
    {
        ScreenMode ret = isWorldMap ? ScreenMode.WorldMapModal : ScreenMode.Playing;
        for (int i = 0; i < BottomSystemMedallionCount; i++)
        {
            if (!GetBottomSystemHitRect(i, isWorldMap).HasPoint(mp)) continue;
            if (isWorldMap) CancelWorldMapRoadWalk();
            switch (i)
            {
                case 0: // 商店（与背包完全同级直达！）
                    _guideCompendiumOpen = false;
                    OpenShopModal(ret);
                    return true;
                case 1: // 背包
                    OpenBagModal(ret);
                    return true;
                case 2: // 宠物
                    _guideCompendiumOpen = false;
                    OpenPetModal(ret, 0);
                    return true;
                case 3: // 地图 (Playing) 或 图鉴 (WorldMap)
                    _guideCompendiumOpen = false;
                    if (isWorldMap)
                    {
                        _codexModalOpen = true;
                        PlaySfx("ui_click", 0f, -4f, 0);
                    }
                    else
                    {
                        _settingsMenuOpen = false;
                        _mode = ScreenMode.WorldMapModal;
                        _world.IsPaused = true;
                        PlaySfx("ui_click", 0f, -5f, 0);
                    }
                    QueueRedraw();
                    return true;
                case 4: // 按键
                    _guideCompendiumOpen = false;
                    OpenKeybindModal(ret);
                    return true;
                case 5: // 存档
                    _guideCompendiumOpen = false;
                    OpenSaveLoadModal(ret);
                    return true;
                case 6: // 指南
                    _guideCompendiumOpen = !_guideCompendiumOpen;
                    if (_guideCompendiumOpen)
                    {
                        _settingsMenuOpen = false;
                        if (!isWorldMap) _world.IsPaused = true;
                    }
                    else if (!isWorldMap)
                    {
                        _world.IsPaused = false;
                    }
                    PlaySfx("ui_click", 0f, -4f, 0);
                    QueueRedraw();
                    return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Non-blocking 4-topic floating parchment guide scroll in Ch.0/Ch.1 (lets players walk around & test keys live,
    /// immediately reflecting any custom keybind edits and introducing Shop as a peer core system!).
    /// </summary>
    private static readonly string[] FloatingGuideTabTitles = { "① 战斗操作", "② 神兵商店", "③ 背包强化", "④ 灵宠地图" };
    private static readonly string[] CompendiumPageTabs = { "一 · 战斗与身法", "二 · 神兵商店详解", "三 · 背包与铁匠铺", "四 · 灵宠与大地图" };

    private bool HasLivingBoss()
    {
        for (int i = 0; i < _world.Enemies.Count; i++)
            if (_world.Enemies[i].IsBoss && !_world.Enemies[i].Dead) return true;
        return false;
    }

    private void DrawFloatingOnboardingGuideScroll()
    {
        if (_onboardingHintDismissed || _guideCompendiumOpen || _world.CurrentChapter > 1 || _mode != ScreenMode.Playing || _settingsMenuOpen)
            return;
        if (HasLivingBoss())
            return;

        Rect2 box = FloatingGuideBannerRect;
        if (_texSoftRadialGlow != null)
            DrawTextureRect(_texSoftRadialGlow, box.Grow(12f), false, new Color(0f, 0f, 0f, 0.32f));
        DrawNineSliceTexture(_texUiDarkWoodPlaque, box, 32f, 12f, new Color(1f, 1f, 1f, 0.95f));
        Rect2 inner = new(box.Position.X + 8f, box.Position.Y + 30f, box.Size.X - 16f, box.Size.Y - 37f);
        DrawNineSliceTexture(_texUiParchmentCard, inner, 28f, 10f, new Color(1f, 0.98f, 0.94f, 0.97f));

        for (int ti = 0; ti < 4; ti++)
        {
            Rect2 tr = GetFloatingGuideStepTabRect(ti);
            DrawCompactTabPill(tr, FloatingGuideTabTitles[ti], _guidePage == ti);
        }
        string guideKey = _input.GetKeyLabel("sys_guide");
        DrawCarvedWoodButton(BtnFloatingGuideDetailRect, $"完整指南[{guideKey}]", true);
        DrawCarvedWoodButton(BtnFloatingGuideCloseRect, "收起", false);

        string shopKey  = _input.GetKeyLabel("sys_shop");
        string bagKey   = _input.GetKeyLabel("sys_bag");
        string mapKey   = _input.GetKeyLabel("sys_map");
        string actKey   = _input.GetKeyLabel("sys_interact");
        string petKey   = _input.GetKeyLabel("p1_sp_switch");
        string spModeK  = _input.GetKeyLabel("p1_sp_mode");
        string fuseKey  = _input.GetKeyLabel("p1_pet_fuse");

        string line1, line2;
        if (_guidePage == 0)
        {
            string sk1 = FormatCompactSkillRangeLabel(0);
            string it1 = FormatCompactItemRangeLabel(0);
            line1 = $"1P移动 [{_input.GetKeyLabel("p1_left")}/{_input.GetKeyLabel("p1_right")}](双击疾跑) · 跳跃 [{_input.GetKeyLabel("p1_jump")}] · 下穿台阶 [{_input.GetKeyLabel("p1_down")}+{_input.GetKeyLabel("p1_jump")}] · 普攻 [{_input.GetKeyLabel("p1_attack")}] · 突进 [{_input.GetKeyLabel("p1_combo")}]";
            line2 = _world.Players.Count > 1
                ? $"1P换武 [{_input.GetKeyLabel("p1_swap")}] 技能 [{sk1}] · 2P移动 [{_input.GetKeyLabel("p2_left")}/{_input.GetKeyLabel("p2_right")}] 普攻 [{_input.GetKeyLabel("p2_attack")}] 跳跃 [{_input.GetKeyLabel("p2_jump")}] 技能 [{FormatCompactSkillRangeLabel(1)}]"
                : $"切换I/II武器组 [{_input.GetKeyLabel("p1_swap")}] · 释放技能 [{sk1}] · 随身药水 [{it1}]（改键后路牌与本提示实时同步）";
        }
        else if (_guidePage == 1)
        {
            line1 = $"【神兵商店】与背包同级：按 [{shopKey}]、点右下角【商店】圆章、或在原色村左侧商铺按 [{actKey}] 直接开启！";
            line2 = "五大专柜与注灵祭坛：【军备】武器防具 · 【套装】职业套 · 【神兵】橙武注灵 · 【秘药】血蓝增益复活 · 【灵宠】冰龙华虎";
        }
        else if (_guidePage == 2)
        {
            line1 = $"按 [{bagKey}] 或点右下角【背包】：穿戴装备、在【药水】页将补给拖入底部腰带、批量拆解旧装获取【灵能】";
            line2 = $"原色村中央【神兵铁匠铺】按 [{actKey}]：使用晶石与幸运宝石将装备强化至 +10，并镶嵌/三合一升级属性宝石";
        }
        else
        {
            line1 = $"按 [{petKey}] 打开【宠物】：第2/4/12关首领掉经典三宠，商店兑冰龙/华虎；按 [{spModeK}] 切换攻击/辅助/跟随，皇宠3阶按 [{fuseKey}] 化铠";
            line2 = $"按 [{mapKey}]、点右下角【地图】圆章或步入右侧传送门，沿大陆驿道挑战 13 关与【简单/普通/困难/地狱】四难度";
        }

        DrawString(_font, new Vector2(inner.Position.X + 10f, inner.Position.Y + 17f), line1, HorizontalAlignment.Center, inner.Size.X - 20f, 10, new Color("#451a03"));
        DrawString(_font, new Vector2(inner.Position.X + 10f, inner.Position.Y + 35f), line2, HorizontalAlignment.Center, inner.Size.X - 20f, 10, new Color("#7c2d12"));
    }

    private bool HandleFloatingOnboardingGuideClick(Vector2 mp)
    {
        if (_onboardingHintDismissed || _guideCompendiumOpen || _world.CurrentChapter > 1 || _mode != ScreenMode.Playing || _settingsMenuOpen)
            return false;
        if (HasLivingBoss())
            return false;
        if (!FloatingGuideBannerRect.HasPoint(mp))
            return false;

        for (int ti = 0; ti < 4; ti++)
        {
            if (GetFloatingGuideStepTabRect(ti).HasPoint(mp))
            {
                _guidePage = ti;
                PlaySfx("ui_click", 0f, -5f, 0);
                QueueRedraw();
                return true;
            }
        }
        if (BtnFloatingGuideDetailRect.HasPoint(mp))
        {
            _guideCompendiumOpen = true;
            _world.IsPaused = true;
            PlaySfx("ui_click", 0f, -4f, 0);
            QueueRedraw();
            return true;
        }
        if (BtnFloatingGuideCloseRect.HasPoint(mp))
        {
            _onboardingHintDismissed = true;
            PlaySfx("ui_click", 0f, -5f, 0);
            ShowToast($"已收起顶部引导，随时可点击右下角【指南】或按 [{_input.GetKeyLabel("sys_guide")}] 重新查看", new Color("#fde047"));
            QueueRedraw();
            return true;
        }
        _guidePage = (_guidePage + 1) & 3;
        PlaySfx("ui_click", 0f, -6f, 0);
        QueueRedraw();
        return true;
    }

    /// <summary>
    /// Full 4-Page Hand-Painted Carved-Mahogany & Parchment Adventure Guide Compendium Modal.
    /// </summary>
    private void DrawAdventureGuideCompendiumModal()
    {
        if (!_guideCompendiumOpen) return;

        DrawRect(new Rect2(0f, 0f, 1280f, 720f), new Color(0.04f, 0.03f, 0.02f, 0.76f));
        Rect2 panel = GuideCompendiumPanelRect;
        if (_texUiModalFrame != null)
        {
            DrawTextureRect(_texUiModalFrame, new Rect2(panel.Position + new Vector2(6f, 8f), panel.Size), false, new Color(0f, 0f, 0f, 0.50f));
            DrawTextureRect(_texUiModalFrame, panel, false);
        }
        else
        {
            DrawNineSliceTexture(_texUiDarkWoodPlaque, panel, 36f, 16f);
        }

        DrawStringShadow(new Vector2(panel.Position.X + panel.Size.X * 0.22f, panel.Position.Y + panel.Size.Y * 0.092f + 4f),
            "神兵传奇 · 冒险操作与系统指南", 20, new Color("#fef08a"), HorizontalAlignment.Center, panel.Size.X * 0.56f);

        Rect2 closeSeal = GetModalRubyCloseRect(panel);
        if (closeSeal.HasPoint(_mousePos) && _texSoftRadialGlow != null)
            DrawTextureRect(_texSoftRadialGlow, closeSeal.Grow(6f), false, new Color(1f, 0.90f, 0.44f, 0.45f));

        for (int i = 0; i < 4; i++)
            DrawCompactTabPill(GetGuideCompendiumTabRect(i), CompendiumPageTabs[i], _guidePage == i);

        Rect2 body = new(panel.Position.X + 68f, panel.Position.Y + 130f, panel.Size.X - 136f, panel.Size.Y - 212f);
        DrawNineSliceTexture(_texUiParchmentCard, body, 32f, 12f, new Color(1f, 0.98f, 0.94f, 0.98f));

        string shopKey  = _input.GetKeyLabel("sys_shop");
        string bagKey   = _input.GetKeyLabel("sys_bag");
        string mapKey   = _input.GetKeyLabel("sys_map");
        string actKey   = _input.GetKeyLabel("sys_interact");
        string guideKey = _input.GetKeyLabel("sys_guide");
        string petKey   = _input.GetKeyLabel("p1_sp_switch");
        string spModeK  = _input.GetKeyLabel("p1_sp_mode");
        string fuseKey  = _input.GetKeyLabel("p1_pet_fuse");

        if (_guidePage == 0)
        {
            DrawGuideSectionCard(new Rect2(body.Position.X + 18f, body.Position.Y + 14f, body.Size.X - 36f, 102f),
                _texMedallionKeys,
                "1P 实时战斗键位（修改按键后全地图路牌与徽章自动同步）",
                $"• 移动与冲刺：按 [{_input.GetKeyLabel("p1_left")}] / [{_input.GetKeyLabel("p1_right")}] 左右移动，快速连按两次同向方向键进入高速疾跑！\n" +
                $"• 跳跃与下穿台阶：按 [{_input.GetKeyLabel("p1_jump")}] 跳跃（支持空中二段跳）；站在单向木台/石台上按住 [{_input.GetKeyLabel("p1_down")} + {_input.GetKeyLabel("p1_jump")}] 快速下落！\n" +
                $"• 攻击、位移与换武：普攻 [{_input.GetKeyLabel("p1_attack")}]（法师法杖水平蓄力/连发） · 突刺/闪现 [{_input.GetKeyLabel("p1_combo")}] · 切换 I/II 武器组 [{_input.GetKeyLabel("p1_swap")}]");

            DrawGuideSectionCard(new Rect2(body.Position.X + 18f, body.Position.Y + 126f, body.Size.X - 36f, 96f),
                _texMedallionGuide,
                "职业技能加点与随身药水腰带",
                $"• 四大职业技能：按 [{FormatCompactSkillRangeLabel(0)}] 释放技能；角色升级获得技能点后，直接点击左下角技能槽右上方的绿色「+」号升级。\n" +
                $"• 随身 4 格药水栏：按 [{FormatCompactItemRangeLabel(0)}] 或鼠标左键点击槽位立即饮用药水（回血/回蓝/强攻/疾风/嗜血/复活）。");

            DrawGuideSectionCard(new Rect2(body.Position.X + 18f, body.Position.Y + 232f, body.Size.X - 36f, 88f),
                _texMedallionSave,
                "双人同屏合作（2P 键位）与全局系统菜单键",
                $"• 2P 实时键位：移动 [{_input.GetKeyLabel("p2_left")}/{_input.GetKeyLabel("p2_right")}] · 跳跃 [{_input.GetKeyLabel("p2_jump")}] · 下穿 [{_input.GetKeyLabel("p2_down")}+{_input.GetKeyLabel("p2_jump")}] · 普攻 [{_input.GetKeyLabel("p2_attack")}] · 突进 [{_input.GetKeyLabel("p2_combo")}] · 技能 [{FormatCompactSkillRangeLabel(1)}]\n" +
                $"• 右下角菜单键：商店 [{shopKey}] · 背包 [{bagKey}] · 宠物 [{petKey}] · 地图 [{mapKey}] · 交互 [{actKey}] · 指南 [{guideKey}] · 快存 [F5] · 读档 [F9]");
        }
        else if (_guidePage == 1)
        {
            DrawGuideSectionCard(new Rect2(body.Position.X + 18f, body.Position.Y + 14f, body.Size.X - 36f, 94f),
                _texMedallionShop,
                $"神兵商店 —— 与背包并列的一级核心系统（快捷键 [{shopKey}]）",
                $"• 三大直达入口（独立于背包之外！）：① 随时按 [{shopKey}] 键；② 点击关卡或世界大地图右下角第一枚【商店】鎏金圆章；③ 在原色村走向左侧【神兵商店】商铺按 [{actKey}] 或直接点击商铺。\n" +
                "• 双币循环：击败怪物与出售装备获取【金币(G)】；在背包批量拆解旧装或放生多余宠物获取【灵能】。");

            DrawGuideSectionCard(new Rect2(body.Position.X + 18f, body.Position.Y + 118f, (body.Size.X - 48f) * 0.5f, 202f),
                _iconPotHp,
                "【军备 · 套装 · 秘药】三大补给专柜",
                "• 【军备】与【套装】专柜：随通关章节自动刷新当前等级武器防具与剑士/法师/神箭手专属职业套装（穿齐 2/4 件激活套装加成），悬停即可对比当前穿戴属性！\n\n" +
                "• 【秘药】专柜：常驻供应初/中/高/特级生命与魔力药水、30秒强攻/疾风/嗜血秘药及复活圣水，购入后可在背包【药水】页装填腰带。");

            DrawGuideSectionCard(new Rect2(body.Position.X + 30f + (body.Size.X - 48f) * 0.5f, body.Position.Y + 118f, (body.Size.X - 48f) * 0.5f, 202f),
                _texWpGreatswordLegend,
                "【神兵 · 灵宠】专柜与右侧【神兵注灵祭坛】",
                "• 【神兵】与【注灵祭坛】：使用金币+灵能兑换本职业橙金传世神兵；右侧祭坛可将已拥有神兵【注灵】升至 Lv.5（Lv.3~5 消耗同名神兵或免金共鸣），大幅强化专属被动特效！\n\n" +
                "• 【灵宠】专柜：独家兑换野外绝不掉落的两大皇室神宠【霜鳞幼龙】（自由飞行+破甲霜环）与【豆豆虎】（灼烧减抗+虎魄嗜血）！");
        }
        else if (_guidePage == 2)
        {
            DrawGuideSectionCard(new Rect2(body.Position.X + 18f, body.Position.Y + 14f, body.Size.X - 36f, 148f),
                _texMedallionBag,
                $"共享装备与药水背包（快捷键 [{bagKey}] 或右下角【背包】圆章）",
                "• 装备穿戴与双武器组：左键点击或拖拽穿戴装备，右键呼出装备菜单；支持配置 I / II 两套武器（剑盾/双手剑、双弓箭袋、法杖/战镰）实战一键切换。\n" +
                "• 药水装填腰带：切至右侧【药水】书签页，将商店购入或关卡掉落的药水直接拖拽至屏幕底部 4 格随身物品栏即可在战斗中使用。\n" +
                "• 出售与灵能拆解：底部工具栏支持一键整理、一键卖白装、多选出售换取金币，或【批量拆解】换取神兵注灵与喂宠所需的【灵能】。");

            DrawGuideSectionCard(new Rect2(body.Position.X + 18f, body.Position.Y + 174f, body.Size.X - 36f, 146f),
                _propBlacksmithNpc,
                $"原色村 · 神兵铁匠铺（走近铁匠铺按 [{actKey}] 或直接点击铁匠铺）",
                "• 装备强化 (+1 ~ +10)：消耗对应阶位的强化晶石提升武器高额攻击/魔力与防具生命护甲；+5 起可放 2~4 颗晶石并勾选【幸运宝石】额外提升 +25% 成功率。\n" +
                "• 宝石镶嵌与三合一：在有孔装备上镶嵌物攻/魔攻/暴击/暴伤/生命/防御/魔力/移速宝石；同类低阶宝石可一键三合一升级，右键主槽无损拆卸重置。");
        }
        else
        {
            DrawGuideSectionCard(new Rect2(body.Position.X + 18f, body.Position.Y + 14f, body.Size.X - 36f, 152f),
                _texMedallionPet,
                $"灵宠四阶进化与皇宠化铠合体（快捷键 [{petKey}] 打开宠物背包）",
                "• 获取途径：第 2 关首领掉【紫月兽】、第 4 关掉【沃特宝】、第 12 关掉【石像恶魔】(50% 概率)，商店【灵宠】专柜兑换【霜鳞幼龙】与【豆豆虎】。\n" +
                "• 四阶觉醒：喂养灵能升至 Lv.10 进化第二形态并解锁【自动拾取】；Lv.20 进化第三形态；吞噬同名灵宠升满 3★ 且达 Lv.20 觉醒【第四终极形态】！\n" +
                $"• 战术模式与化铠：按 [{spModeK}] 切换【攻击 / 辅助 / 跟随】；冰龙或华虎达第 3 形态后，按 [{fuseKey}] 或点击头像旁【化铠】开启无敌升空合体！");

            DrawGuideSectionCard(new Rect2(body.Position.X + 18f, body.Position.Y + 178f, body.Size.X - 36f, 142f),
                _texMedallionMap,
                $"世界大地图与四重难度征途（快捷键 [{mapKey}] 或右下角【地图】圆章）",
                "• 大陆驿道与关卡情报：鼠标悬停任意关卡节点可查看推荐等级、首领掉落灵宠与难度倍率；在世界大地图右下角同样可直接打开【商店 / 背包 / 宠物】整备。\n" +
                "• 四档难度进阶：通关普通关卡解锁该关【困难】难度（更高金币与史诗/橙装掉率）；通关困难第 11 关开启全大陆【地狱】终极掉宝挑战！");
        }

        DrawCarvedWoodButton(BtnGuidePrevPageRect, "◀ 上一页", false, _guidePage > 0);
        DrawCarvedWoodButton(BtnGuideNextPageRect, "下一页 ▶", true, _guidePage < 3);

        string goLabel = _guidePage switch
        {
            0 => "前往改键设置",
            1 => $"立即打开商店[{shopKey}]",
            2 => $"立即打开背包[{bagKey}]",
            _ => $"打开灵宠背包[{petKey}]"
        };
        DrawCarvedWoodButton(BtnGuideGoActionRect, goLabel, true);
        DrawCarvedWoodButton(BtnGuideDismissRect, "我知道了", false);
    }

    private void DrawGuideSectionCard(Rect2 cardR, Texture2D? icon, string title, string multilineBody)
    {
        DrawNineSliceTexture(_texUiParchmentCard, cardR, 28f, 10f, new Color(0.97f, 0.92f, 0.82f, 0.98f));
        Rect2 hdrBand = new(cardR.Position.X + 8f, cardR.Position.Y + 6f, cardR.Size.X - 16f, 24f);
        DrawThreeSliceHoriz(_texUiBtnDark, hdrBand, 32f, 10f, new Color(1f, 1f, 1f, 0.92f));

        float textLeft = cardR.Position.X + 14f;
        if (icon != null)
        {
            float isz = MathF.Min(46f, cardR.Size.Y - 18f);
            Rect2 iconR = new(cardR.Position.X + 14f, cardR.Position.Y + 34f + (cardR.Size.Y - 40f - isz) * 0.5f, isz, isz);
            if (_texSoftRadialGlow != null)
                DrawTextureRect(_texSoftRadialGlow, iconR.Grow(6f), false, new Color(1f, 0.84f, 0.32f, 0.28f));
            DrawTextureRect(icon, iconR, false);
            textLeft = iconR.End.X + 12f;
        }
        DrawStringShadow(new Vector2(hdrBand.Position.X + 12f, hdrBand.Position.Y + 16.5f), title, 12, new Color("#fef08a"), HorizontalAlignment.Left, hdrBand.Size.X - 24f);
        DrawMultilineString(_font, new Vector2(textLeft, cardR.Position.Y + 46f), multilineBody, HorizontalAlignment.Left,
            cardR.End.X - textLeft - 12f, 11, 8, new Color("#451a03"));
    }

    private bool HandleAdventureGuideCompendiumClick(Vector2 mp)
    {
        if (!_guideCompendiumOpen) return false;

        ScreenMode hostMode = _mode == ScreenMode.WorldMapModal ? ScreenMode.WorldMapModal : ScreenMode.Playing;
        Rect2 panel = GuideCompendiumPanelRect;
        if (GetModalRubyCloseRect(panel).HasPoint(mp) || BtnGuideDismissRect.HasPoint(mp) || !panel.HasPoint(mp))
        {
            _guideCompendiumOpen = false;
            _onboardingHintDismissed = true;
            if (hostMode == ScreenMode.Playing) _world.IsPaused = false;
            PlaySfx("ui_click", 0f, -5f, 0);
            QueueRedraw();
            return true;
        }
        for (int i = 0; i < 4; i++)
        {
            if (GetGuideCompendiumTabRect(i).HasPoint(mp))
            {
                _guidePage = i;
                PlaySfx("ui_click", 0f, -5f, 0);
                QueueRedraw();
                return true;
            }
        }
        if (BtnGuidePrevPageRect.HasPoint(mp) && _guidePage > 0)
        {
            _guidePage--;
            PlaySfx("ui_click", 0f, -5f, 0);
            QueueRedraw();
            return true;
        }
        if (BtnGuideNextPageRect.HasPoint(mp) && _guidePage < 3)
        {
            _guidePage++;
            PlaySfx("ui_click", 0f, -5f, 0);
            QueueRedraw();
            return true;
        }
        if (BtnGuideGoActionRect.HasPoint(mp))
        {
            int actPage = _guidePage;
            _guideCompendiumOpen = false;
            _onboardingHintDismissed = true;
            if (actPage == 0) OpenKeybindModal(hostMode);
            else if (actPage == 1) OpenShopModal(hostMode);
            else if (actPage == 2) OpenBagModal(hostMode);
            else OpenPetModal(hostMode, 0);
            return true;
        }
        return true;
    }
}
