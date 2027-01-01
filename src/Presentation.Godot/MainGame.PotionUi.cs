using System;
using System.Collections.Generic;
using Godot;
using ShenbingLegend.Core.Simulation;

namespace ShenbingLegend.Presentation.Godot;

public partial class MainGame
{
    private Texture2D? _texUiDualActionDock;
    private Texture2D? _texUiBagTabActive;
    private Texture2D? _texUiWaveGoArrow;
    private Texture2D? _vfxPotDrinkBloom;
    private bool _syntheticInputDragActive = false;
    private Texture2D? _vfxPotWindPuff1;
    private Texture2D? _vfxPotWindPuff2;
    private readonly Dictionary<ulong, Texture2D> _redBodyAuraCache = new();
    private readonly Dictionary<string, Texture2D?> _texTieredPotions = new();

    // ─── Compact Elevated Bag Grimoire Transform (Clears y >= 596 for Real Bottom 1P/2P HUD Docks!) ───
    private const float BagViewScale = 0.830f;
    private static readonly Vector2 BagViewOrigin = new(108.8f, 2f); // (1280 - 1280 * 0.830) * 0.5 = 108.8f
    private static readonly Transform2D BagViewTransform = new(0f, new Vector2(BagViewScale, BagViewScale), 0f, BagViewOrigin);

    private static Vector2 ScreenToBag(Vector2 screenPos) => (screenPos - BagViewOrigin) / BagViewScale;
    private static Vector2 BagToScreen(Vector2 bagPos) => bagPos * BagViewScale + BagViewOrigin;
    private static Rect2 BagRectToScreen(Rect2 bagRect) => new(BagToScreen(bagRect.Position), bagRect.Size * BagViewScale);
    private bool _inBagLocalDraw = false;
    private Rect2 _hoverItemScreenRect = default;
    private Vector2 GetCurrentBagMousePos() => _inBagLocalDraw ? _mousePos : ScreenToBag(_mousePos);

    // 4 Normalized Bookmark Tabs on Bag Right Page (x = 683, 766, 849, 932, w = 81): [装备] [药水] [晶石] [宝石]
    private static readonly Rect2 BtnBagTabPotionRect     = new(766f, 136f, 81f, 38f);
    private static readonly Rect2 BtnBagTabCrystalNewRect = new(849f, 136f, 81f, 38f);
    private static readonly Rect2 BtnBagTabGemNewRect     = new(932f, 136f, 81f, 38f);

    // Shared 6x6 Inventory Tray Rect in Bag-Local Space (identical across 装备 & 药水 tabs!)
    private static readonly Rect2 BagRightSixBySixTrayRect = new(700f, 192f, 378f, 378f);
    // Bag Left-Page Character Attribute Panel Native Rect (rendered in unscaled screen space for razor-sharp 10pt CJK!)
    private static readonly Rect2 BagCharStatsNativeRect = new(166f, 557f, 452f, 99f);

    // Potion Bag Tab pagination, selection, drag-and-drop, right-click menu, quantity picker & replace modal state
    private int _bagPotionPage = 0;
    private string? _bagSelectedPotionId = null;
    private readonly List<string> _tmpOwnedPotionIds = new(16);

    private string? _dragPotionPressId = null;
    private int _dragPotionPressBeltPlayer = -1;
    private int _dragPotionPressBeltSlot = -1;
    private Vector2 _dragPotionStartPos = Vector2.Zero;
    private string? _dragPotionId = null;
    private int _dragPotionFromBeltPlayer = -1;
    private int _dragPotionFromBeltSlot = -1;

    private string? _potionCtxId = null;
    private Vector2 _potionCtxPos = Vector2.Zero;

    private bool _potQtyModalOpen = false;
    private bool _potQtyIsSellMode = false;
    private string _potQtyPotionId = "hp_1";
    private int _potQtyTargetPlayer = 0;
    private int _potQtyTargetSlot = -1; // -1 = auto first empty (or last slot if full)
    private int _potQtyValue = 1;
    private int _potQtyMax = 1;
    private string _potQtyInputBuf = "1";
    private bool _potQtyInputFocused = true;
    private bool _potQtyReplaceOnFirstDigit = true;
    private int _potQtyCapFlashTicks = 0;

    private bool _potReplaceConfirmOpen = false;
    private string _potRepPotionId = "hp_1";
    private int _potRepQty = 1;
    private int _potRepTargetPlayer = 0;
    private int _potRepTargetSlot = 3;
    private string _potRepOldPotionId = "hp_1";
    private int _potRepOldCount = 1;

    // ─── Compact Unified Dual-Row Combat HUD Geometry (Top = 4 Skills, Bottom = 4 Items) ───
    private const float HudDualDockScale = 0.50f; // 514x216 -> 257x108 compact dock (36x36 slots!)
    private const float HudDualDockY = 608f;

    private Rect2 GetHudDualDockRect(int playerIndex)
    {
        float w = 514f * HudDualDockScale; // 257px
        float h = 216f * HudDualDockScale; // 108px
        float x = playerIndex == 0
            ? 12f
            : (_mode == ScreenMode.BagModal ? (1280f - 12f - w) : 282f);
        return new Rect2(x, HudDualDockY, w, h);
    }

    private Rect2 GetHudDualSkillSlotRect(int playerIndex, int skillIndex)
    {
        float s = HudDualDockScale;
        Rect2 dock = GetHudDualDockRect(playerIndex);
        float sz = 72f * s; // 36px
        return new Rect2(dock.Position.X + (98f + skillIndex * 82f) * s, dock.Position.Y + 26f * s, sz, sz);
    }

    private Rect2 GetHudDualSkillUpgradeRect(int playerIndex, int skillIndex)
    {
        Rect2 sr = GetHudDualSkillSlotRect(playerIndex, skillIndex);
        return new Rect2(sr.End.X - 14f, sr.Position.Y - 13f, 15f, 15f);
    }

    private Rect2 GetHudDualItemSlotRect(int playerIndex, int itemIndex)
    {
        float s = HudDualDockScale;
        Rect2 dock = GetHudDualDockRect(playerIndex);
        float sz = 72f * s; // 36px
        return new Rect2(dock.Position.X + (98f + itemIndex * 82f) * s, dock.Position.Y + 114f * s, sz, sz);
    }

    private Rect2 GetHudDualItemRowBandRect(int playerIndex)
    {
        Rect2 first = GetHudDualItemSlotRect(playerIndex, 0);
        Rect2 last = GetHudDualItemSlotRect(playerIndex, PlayerEntity.MaxItemBeltSlots - 1);
        return new Rect2(first.Position.X - 4f, first.Position.Y - 3f, (last.End.X - first.Position.X) + 8f, first.Size.Y + 6f);
    }

    private Rect2 GetPotionCtxMenuRect() => new(_potionCtxPos.X, _potionCtxPos.Y, 196f, 184f);
    private Rect2 GetPotionCtxOptionRect(int idx) => new(_potionCtxPos.X + 18f, _potionCtxPos.Y + 46f + idx * 30f, 160f, 26f);

    // Quantity Modal & Replace Confirm Modal Button Rects (Screen Space)
    private static readonly Rect2 PotQtyDialogRect      = new(420f, 198f, 440f, 282f);
    private static readonly Rect2 BtnPotQtyMinusRect    = new(466f, 340f, 40f, 36f);
    private static readonly Rect2 PotQtyInputBoxRect    = new(512f, 340f, 168f, 36f);
    private static readonly Rect2 BtnPotQtyPlusRect     = new(686f, 340f, 40f, 36f);
    private static readonly Rect2 BtnPotQtyMaxRect      = new(732f, 340f, 56f, 36f);
    private static readonly Rect2 BtnPotQtyOkRect       = new(482f, 406f, 144f, 38f);
    private static readonly Rect2 BtnPotQtyCancelRect   = new(654f, 406f, 144f, 38f);

    private static readonly Rect2 PotReplaceDialogRect  = new(380f, 194f, 520f, 292f);
    private static readonly Rect2 BtnPotRepOkRect       = new(466f, 416f, 158f, 38f);
    private static readonly Rect2 BtnPotRepCancelRect   = new(656f, 416f, 158f, 38f);

    private void LoadPotionUiAssets()
    {
        _texUiDualActionDock = LoadSprite("res://assets/sprites/ui_dual_action_dock.png");
        _texUiBagTabActive = LoadSprite("res://assets/sprites/ui_bag_tab_active.png");
        _texUiWaveGoArrow  = LoadSprite("res://assets/sprites/ui_wave_go_arrow.png");
        _vfxPotDrinkBloom  = LoadSprite("res://assets/sprites/vfx_pot_drink_bloom.png");
        _vfxPotWindPuff1   = LoadSprite("res://assets/sprites/vfx_pot_wind_puff_1.png");
        _vfxPotWindPuff2   = LoadSprite("res://assets/sprites/vfx_pot_wind_puff_2.png");
        for (int t = 1; t <= 4; t++)
        {
            _texTieredPotions[$"hp_{t}"] = LoadSprite($"res://assets/sprites/icon_pot_hp_{t}.png") ?? _iconPotHp;
            _texTieredPotions[$"mp_{t}"] = LoadSprite($"res://assets/sprites/icon_pot_mp_{t}.png") ?? _iconPotMp;
        }
        for (int t = 1; t <= 2; t++)
            _texTieredPotions[$"rev_{t}"] = LoadSprite($"res://assets/sprites/icon_pot_rev_{t}.png") ?? _iconPotHp;
        for (int t = 1; t <= 3; t++)
        {
            _texTieredPotions[$"atk_{t}"]  = LoadSprite($"res://assets/sprites/icon_pot_atk_{t}.png") ?? _iconPotHp;
            _texTieredPotions[$"vamp_{t}"] = LoadSprite($"res://assets/sprites/icon_pot_vamp_{t}.png") ?? _iconPotHp;
            _texTieredPotions[$"spd_{t}"]  = LoadSprite($"res://assets/sprites/icon_pot_spd_{t}.png") ?? _iconPotMp;
        }
    }

    private static Color GetPotionEffectColor(PotionCategory cat) => cat switch
    {
        PotionCategory.HpRecovery    => new Color("#fca5a5"),
        PotionCategory.MpRecovery    => new Color("#93c5fd"),
        PotionCategory.Revive        => new Color("#fde047"),
        PotionCategory.DualPowerBuff => new Color("#fdba74"),
        PotionCategory.OmnivampBuff  => new Color("#fda4af"),
        PotionCategory.MoveSpeedBuff => new Color("#6ee7b7"),
        _                            => new Color("#fef3c7")
    };

    private Texture2D? GetPotionTexture(string? potionId)
    {
        if (string.IsNullOrEmpty(potionId)) return null;
        if (_texTieredPotions.TryGetValue(potionId, out var tex) && tex != null) return tex;
        var spec = PotionCatalog.Get(potionId);
        return (spec?.IsHp ?? true) ? _iconPotHp : _iconPotMp;
    }

    private void RebuildOwnedPotionIdsList()
    {
        _tmpOwnedPotionIds.Clear();
        for (int i = 0; i < PotionCatalog.All.Length; i++)
        {
            string id = PotionCatalog.All[i].Id;
            if (_world.GetSharedPotionCount(id) > 0)
                _tmpOwnedPotionIds.Add(id);
        }
    }

    private void CancelPotionDragOnly()
    {
        _dragPotionPressId = null;
        _dragPotionPressBeltPlayer = -1;
        _dragPotionPressBeltSlot = -1;
        _dragPotionId = null;
        _dragPotionFromBeltPlayer = -1;
        _dragPotionFromBeltSlot = -1;
    }

    private void ResetPotionTransientState()
    {
        CancelPotionDragOnly();
        _potionCtxId = null;
        _potQtyModalOpen = false;
        _potReplaceConfirmOpen = false;
        _potQtyCapFlashTicks = 0;
    }

    /// <summary>
    /// Strictly validates drops ONLY against the real bottom-left (1P) and bottom-right (2P) HUD Item Belt row!
    /// Dropping onto the top Skill Bar row, Paper-Doll slots, Bag tabs, Bag 6x6 grid, or outside is 100% INVALID (-1).
    /// </summary>
    private int TryGetValidPotionDropTargetPlayer(Vector2 screenPos, out int hoveredSlot)
    {
        hoveredSlot = -1;
        int pCount = Math.Min(2, _world.Players.Count);
        for (int pi = 0; pi < pCount; pi++)
        {
            for (int si = 0; si < PlayerEntity.MaxItemBeltSlots; si++)
            {
                if (GetHudDualItemSlotRect(pi, si).HasPoint(screenPos))
                {
                    hoveredSlot = si;
                    return pi;
                }
            }
            // Small 4px inter-slot gap inside the bottom item belt row (strictly below the skill row!) snaps to auto-slot (-1)
            if (GetHudDualItemRowBandRect(pi).HasPoint(screenPos))
            {
                hoveredSlot = -1;
                return pi;
            }
        }
        return -1;
    }

    private int GetNearestHudItemSlotIndex(int playerIndex, Vector2 screenPos)
    {
        int best = 0;
        float bestDist = float.MaxValue;
        for (int si = 0; si < PlayerEntity.MaxItemBeltSlots; si++)
        {
            float d = MathF.Abs(GetHudDualItemSlotRect(playerIndex, si).GetCenter().X - screenPos.X);
            if (d < bestDist)
            {
                bestDist = d;
                best = si;
            }
        }
        return best;
    }

    private bool IsOverAnyHudSkillSlot(Vector2 screenPos)
    {
        int pCount = Math.Min(2, _world.Players.Count);
        for (int pi = 0; pi < pCount; pi++)
        {
            for (int si = 0; si < 4; si++)
                if (GetHudDualSkillSlotRect(pi, si).HasPoint(screenPos))
                    return true;
        }
        return false;
    }

    private static bool IsValidBeltUnloadToBagScreenPos(Vector2 screenPos)
    {
        Vector2 bagPt = ScreenToBag(screenPos);
        return bagPt.X >= 675f && bagPt.X <= 1105f && bagPt.Y >= 132f && bagPt.Y <= 634f;
    }

    private void OpenPotionQuantityModal(string potionId, int targetPlayer, int targetSlot, bool sellMode)
    {
        int avail = _world.GetSharedPotionCount(potionId);
        var spec = PotionCatalog.Get(potionId);
        if (avail <= 0 || spec == null)
        {
            ShowToast($"共享背包中暂无【{spec?.Name ?? "该药水"}】", new Color("#fca5a5"));
            PlaySfx("forge_fail", 0f, -5f, 0);
            return;
        }
        CloseAllBagSecondaryModals();
        _potQtyIsSellMode = sellMode;
        _potQtyPotionId = potionId;
        _potQtyTargetPlayer = Math.Clamp(targetPlayer, 0, Math.Max(0, _world.Players.Count - 1));
        _potQtyTargetSlot = targetSlot;
        _potQtyMax = avail;
        _potQtyValue = 1; // Always default to 1 bottle per user specification!
        _potQtyInputBuf = "1";
        _potQtyInputFocused = true;
        _potQtyReplaceOnFirstDigit = true;
        _potQtyCapFlashTicks = 0;
        _potQtyModalOpen = true;
        PlaySfx("ui_click", 0f, -4f, 0);
        QueueRedraw();
    }

    private void CommitPotionQuantityModal()
    {
        _potQtyModalOpen = false;
        int qty = Math.Clamp(_potQtyValue, 1, Math.Max(1, _world.GetSharedPotionCount(_potQtyPotionId)));
        if (_potQtyIsSellMode)
        {
            var sellRes = _world.SellSharedPotion(_potQtyPotionId, qty);
            _bagMessage = sellRes.Message;
            ShowToast(sellRes.Message, sellRes.Ok ? new Color("#fde047") : new Color("#fca5a5"));
            if (sellRes.Ok) MarkAutoSaveDirty();
            PlaySfx(sellRes.Ok ? "pickup_coin" : "forge_fail", 0f, -4f, 0);
            QueueRedraw();
            return;
        }

        var res = _world.AssignPotionToPlayerBelt(_potQtyTargetPlayer, _potQtyPotionId, qty, _potQtyTargetSlot, confirmReplaceOccupied: false);
        if (res.NeedsReplaceConfirm && res.ReplacedPreview != null)
        {
            _potRepPotionId = _potQtyPotionId;
            _potRepQty = qty;
            _potRepTargetPlayer = _potQtyTargetPlayer;
            _potRepTargetSlot = res.TargetSlot;
            _potRepOldPotionId = res.ReplacedPreview.PotionId ?? "hp_1";
            _potRepOldCount = res.ReplacedPreview.Count;
            _potReplaceConfirmOpen = true;
            PlaySfx("ui_click", 0f, -4f, 0);
            QueueRedraw();
            return;
        }

        _bagMessage = res.Message;
        ShowToast(res.Message, res.Ok ? new Color("#86efac") : new Color("#fca5a5"));
        if (res.Ok) MarkAutoSaveDirty();
        PlaySfx(res.Ok ? "pickup_loot" : "forge_fail", 0f, -4f, 0);
        QueueRedraw();
    }

    private void CommitPotionReplaceConfirm()
    {
        _potReplaceConfirmOpen = false;
        int explicitSlot = _potQtyTargetSlot >= 0 ? _potRepTargetSlot : -1;
        var res = _world.AssignPotionToPlayerBelt(_potRepTargetPlayer, _potRepPotionId, _potRepQty, explicitSlot, confirmReplaceOccupied: true);
        _bagMessage = res.Message;
        ShowToast(res.Message, res.Ok ? new Color("#86efac") : new Color("#fca5a5"));
        if (res.Ok) MarkAutoSaveDirty();
        PlaySfx(res.Ok ? "pickup_loot" : "forge_fail", 0f, -4f, 0);
        QueueRedraw();
    }

    // ─── Unified Stacked 4x2 Combat HUD Renderer (Top = 4 Skills, Bottom = 4 Items) ───
    private void DrawUnifiedPlayerActionAndItemDock(PlayerEntity p, int playerIndex)
    {
        bool isP2 = playerIndex == 1;
        Rect2 dock = GetHudDualDockRect(playerIndex);
        if (_texUiDualActionDock != null)
        {
            Color dockTint = isP2 ? new Color(0.86f, 0.94f, 1.0f) : Colors.White;
            DrawTextureRect(_texUiDualActionDock, dock, false, dockTint);
        }

        bool draggingBagPotion = _mode == ScreenMode.BagModal && !string.IsNullOrEmpty(_dragPotionId) && _dragPotionFromBeltPlayer < 0;
        bool draggingBeltPotion = _mode == ScreenMode.BagModal && !string.IsNullOrEmpty(_dragPotionId) && _dragPotionFromBeltPlayer >= 0;
        bool anyPotionDrag = draggingBagPotion || draggingBeltPotion;
        string hdr = draggingBagPotion
            ? $"{(isP2 ? "2P" : "1P")} 随身物品栏（松开放入）"
            : (draggingBeltPotion
                ? $"{(isP2 ? "2P" : "1P")} 随身物品栏（拖入移动/互换）"
                : (p.SkillPoints > 0
                    ? $"{(isP2 ? "2P" : "1P")} 技能 · 物品栏 (技能点:{p.SkillPoints})"
                    : $"{(isP2 ? "2P" : "1P")} 技能 · 物品栏"));
        float hdrTextW = _font != null ? Math.Clamp(_font.GetStringSize(hdr, HorizontalAlignment.Left, -1, 9).X + 18f, 96f, dock.Size.X - 20f) : 142f;
        Rect2 dockHdrPill = new(dock.Position.X + 14f, dock.Position.Y - 17f, hdrTextW, 16f);
        DrawThreeSliceHoriz(_texUiBtnDark, dockHdrPill, 32f, 9f, new Color(1f, 1f, 1f, 0.88f));
        DrawStringShadow(new Vector2(dock.Position.X + 23f, dock.Position.Y - 5f), hdr, 9,
            anyPotionDrag ? new Color("#86efac") : (p.SkillPoints > 0 ? new Color("#fde047") : (isP2 ? new Color("#bae6fd") : new Color("#e7d5b4"))));

        // 1. TOP ROW: 4 Skill Slots (36x36) with bottom-right live Keycap Badges
        Texture2D?[] skIcons = p.Class == PlayerClass.Mage
            ? new[] { _iconMgSpike, _iconMgFire, _iconMgBlink, _iconMgStar }
            : (p.Class == PlayerClass.Archer
                ? new[] { _iconArPierce, _iconArFalcon, _iconArBlink, _iconArRain }
                : new[] { _iconSwHeavy, _iconSwWhirl, _iconSwThrust, _iconSwEarth });
        string[] skBindIds = isP2
            ? new[] { "p2_sk1", "p2_sk2", "p2_sk3", "p2_sk4" }
            : new[] { "p1_sk1", "p1_sk2", "p1_sk3", "p1_sk4" };

        for (int i = 0; i < 4; i++)
        {
            Rect2 r = GetHudDualSkillSlotRect(playerIndex, i);
            float sx = r.Position.X, iy = r.Position.Y, sz = r.Size.X;
            bool unlocked = SimulationWorld.IsSkillUnlocked(p, i);
            bool ready = unlocked && p.SkillCooldowns[i] <= 0;
            float mpCost = SimulationWorld.GetSkillMpCost(p.Class, i, p.SkillLevels[i]);
            bool oom = unlocked && ready && p.Mp < mpCost;
            if (skIcons[i] != null)
            {
                Color iconMod = !unlocked ? new Color(0.26f, 0.26f, 0.32f, 0.85f)
                    : (!ready ? new Color(0.40f, 0.40f, 0.46f)
                    : (oom ? new Color(0.45f, 0.56f, 0.82f) : Colors.White));
                DrawTextureRect(skIcons[i], r, false, iconMod);
            }
            if (!unlocked)
            {
                DrawChamferedPlaque(new Rect2(sx + 1.5f, iy + 1.5f, sz - 3f, sz - 3f), 2.5f, new Color(0.04f, 0.05f, 0.08f, 0.62f));
                DrawStringShadow(new Vector2(sx, iy + sz * 0.56f), $"Lv.{SimulationWorld.GetSkillUnlockLevel(i)}", 9, new Color("#fbbf24"), HorizontalAlignment.Center, sz);
            }
            else if (!ready)
            {
                float maxCd = MathF.Max(1f, SimulationWorld.GetBaseSkillCooldown(p.Class, i) * (1f - _world.GetPlayerStats(p).Cdr));
                float cdFrac = Math.Clamp(p.SkillCooldowns[i] / maxCd, 0f, 1f);
                DrawRect(new Rect2(sx + 1.5f, iy + 1.5f + (sz - 3f) * (1f - cdFrac), sz - 3f, (sz - 3f) * cdFrac), new Color(0f, 0f, 0f, 0.65f));
                DrawStringShadow(new Vector2(sx, iy + sz * 0.54f), $"{(p.SkillCooldowns[i] / 60f):0.0}", 10, new Color("#fde047"), HorizontalAlignment.Center, sz);
            }
            else if (oom)
            {
                DrawRect(new Rect2(sx + 1.5f, iy + 1.5f, sz - 3f, sz - 3f), new Color(0.08f, 0.16f, 0.38f, 0.36f));
            }

            if (unlocked)
            {
                string mpStr = $"{(int)mpCost}";
                Rect2 mpPill = new(sx + 1f, iy + 1f, mpStr.Length >= 2 ? 14.5f : 11f, 10.5f);
                DrawChamferedPlaque(mpPill, 2f, new Color(0.05f, 0.08f, 0.14f, 0.80f));
                DrawStringShadow(new Vector2(mpPill.Position.X, mpPill.Position.Y + 8.5f), mpStr, 7,
                    oom ? new Color("#f87171") : new Color("#7dd3fc"), HorizontalAlignment.Center, mpPill.Size.X);
            }

            Key boundKey = _input.GetKey(skBindIds[i]);
            bool keyDown = _mode == ScreenMode.Playing && !_settingsMenuOpen && boundKey != Key.None && Input.IsPhysicalKeyPressed(boundKey);
            DrawCompactSlotKeycapBadge(r, _input.GetKeyLabel(skBindIds[i]), keyDown);

            if (unlocked && p.SkillPoints > 0 && p.SkillLevels[i] < 5 && !anyPotionDrag)
            {
                Rect2 plusR = GetHudDualSkillUpgradeRect(playerIndex, i);
                DrawChamferedPlaque(plusR, 3f, new Color("#15803d"));
                DrawChamferedOutline(plusR, 3f, new Color("#fde047"), 1.1f);
                DrawStringShadow(new Vector2(plusR.Position.X, plusR.Position.Y + 11.5f), "+", 11, new Color("#fef08a"), HorizontalAlignment.Center, plusR.Size.X);
            }

            // While dragging a potion, softly veil the top Skill Row so players see only the bottom Item Row accepts drops!
            if (anyPotionDrag)
            {
                DrawChamferedPlaque(r, 3f, new Color(0.04f, 0.02f, 0.01f, 0.50f));
                if (r.HasPoint(_mousePos))
                    DrawChamferedOutline(r, 3f, new Color("#f87171"), 1.4f);
            }
        }

        // 2. BOTTOM ROW: 4 Item/Potion Belt Slots (36x36) directly beneath skills with bottom-right live Keycap Badges
        if (anyPotionDrag)
        {
            float pulse = 0.58f + 0.34f * MathF.Sin(Time.GetTicksMsec() * 0.008f);
            Rect2 rowBand = GetHudDualItemRowBandRect(playerIndex);
            DrawChamferedOutline(rowBand, 5f, new Color(0.29f, 0.87f, 0.50f, pulse), 1.5f);
        }

        string[] itBindIds = isP2
            ? new[] { "p2_item1", "p2_item2", "p2_item3", "p2_item4" }
            : new[] { "p1_item1", "p1_item2", "p1_item3", "p1_item4" };

        bool bagInteractive = _mode == ScreenMode.BagModal && !_potQtyModalOpen && !_potReplaceConfirmOpen && _potionCtxId == null
            && _pendingSellMode == 0 && !_dismantleConfirmOpen && !_bagUnlockConfirmOpen && _ctxMenuItemUuid == null && _resetModalItemUuid == null;

        for (int i = 0; i < PlayerEntity.MaxItemBeltSlots; i++)
        {
            Rect2 ir = GetHudDualItemSlotRect(playerIndex, i);
            DrawPotionBeltCell(ir, p, i, itBindIds[i], allowLivePressHighlight: _mode == ScreenMode.Playing);

            if (anyPotionDrag)
            {
                bool isOriginSlot = draggingBeltPotion && _dragPotionFromBeltPlayer == playerIndex && _dragPotionFromBeltSlot == i;
                bool slotHov = ir.HasPoint(_mousePos);
                if (slotHov && !isOriginSlot)
                {
                    DrawChamferedPlaque(ir, 3.5f, new Color(0.22f, 0.82f, 0.44f, 0.24f));
                    DrawChamferedOutline(ir.Grow(1f), 4f, new Color("#4ade80"), 2.2f);
                }
                else if (isOriginSlot)
                {
                    DrawChamferedOutline(ir, 3.5f, new Color(0.96f, 0.78f, 0.32f, 0.55f), 1.3f);
                }
                else
                {
                    DrawChamferedOutline(ir, 3.5f, new Color(0.98f, 0.88f, 0.36f, 0.65f), 1.2f);
                }
            }
            else if (bagInteractive && ir.HasPoint(_mousePos))
            {
                DrawChamferedOutline(ir, 3.5f, new Color("#fde047"), 1.6f);
            }
        }
    }

    private void DrawPotionBeltCell(Rect2 r, PlayerEntity owner, int slotIdx, string bindId, bool allowLivePressHighlight)
    {
        var sl = owner.ItemBelt[slotIdx];
        float sx = r.Position.X, sy = r.Position.Y, sz = r.Size.X;

        if (!sl.IsEmpty)
        {
            var spec = PotionCatalog.Get(sl.PotionId);
            Texture2D? tex = GetPotionTexture(sl.PotionId);
            int cdTicks = spec != null ? owner.GetPotionCooldownTicks(spec.Category) : 0;
            bool onCd = cdTicks > 0;
            bool buffActive = spec != null && (
                (spec.Category == PotionCategory.DualPowerBuff && owner.BuffPowerTicks > 0) ||
                (spec.Category == PotionCategory.OmnivampBuff  && owner.BuffVampTicks > 0)  ||
                (spec.Category == PotionCategory.MoveSpeedBuff && owner.BuffSpeedTicks > 0));

            if (spec != null)
            {
                Color tierCol = buffActive ? GetPotionEffectColor(spec.Category) : GetRarityColor(spec.Rarity);
                DrawChamferedOutline(new Rect2(sx + 1f, sy + 1f, sz - 2f, sz - 2f), 3f,
                    new Color(tierCol.R, tierCol.G, tierCol.B, buffActive ? 0.85f : 0.45f), buffActive ? 1.5f : 1.0f);
            }
            bool liftedFromThisBeltSlot = !string.IsNullOrEmpty(_dragPotionId)
                && _dragPotionFromBeltPlayer >= 0
                && _dragPotionFromBeltPlayer < _world.Players.Count
                && ReferenceEquals(owner, _world.Players[_dragPotionFromBeltPlayer])
                && _dragPotionFromBeltSlot == slotIdx;
            if (tex != null)
            {
                float pad = MathF.Round(sz * 0.07f);
                Color bMod = liftedFromThisBeltSlot
                    ? new Color(1f, 1f, 1f, 0.35f)
                    : (onCd ? new Color(0.45f, 0.45f, 0.50f) : Colors.White);
                DrawTextureRect(tex, new Rect2(sx + pad, sy + pad, sz - pad * 2f, sz - pad * 2f), false, bMod);
            }
            if (onCd)
            {
                float maxCd = MathF.Max(60f, spec?.CooldownTicks ?? 180);
                float cdFrac = Math.Clamp(cdTicks / maxCd, 0f, 1f);
                DrawRect(new Rect2(sx + 1.5f, sy + 1.5f + (sz - 3f) * (1f - cdFrac), sz - 3f, (sz - 3f) * cdFrac), new Color(0f, 0f, 0f, 0.64f));
                string cdStr = cdTicks >= 600 ? $"{(int)MathF.Ceiling(cdTicks / 60f)}s" : $"{(cdTicks / 60f):0.0}";
                DrawStringShadow(new Vector2(sx, sy + sz * 0.54f), cdStr, 9, new Color("#fde047"), HorizontalAlignment.Center, sz);
            }

            string cntStr = $"×{sl.Count}";
            Rect2 cPill = new(sx + 1f, sy + 1f, cntStr.Length >= 3 ? 19f : 15f, 10.5f);
            DrawChamferedPlaque(cPill, 2f, new Color(0.08f, 0.05f, 0.03f, 0.84f));
            DrawStringShadow(new Vector2(cPill.Position.X, cPill.Position.Y + 8.5f), cntStr, 7, new Color("#fef3c7"), HorizontalAlignment.Center, cPill.Size.X);
        }

        Key boundKey = _input.GetKey(bindId);
        bool keyDown = allowLivePressHighlight && _mode == ScreenMode.Playing && !_settingsMenuOpen && boundKey != Key.None && Input.IsPhysicalKeyPressed(boundKey);
        DrawCompactSlotKeycapBadge(r, _input.GetKeyLabel(bindId), keyDown);
    }

    private void DrawCompactSlotKeycapBadge(Rect2 slotRect, string keyLabel, bool isPressed)
    {
        if (string.IsNullOrEmpty(keyLabel)) return;
        int fs = keyLabel.Length >= 4 ? 7 : (keyLabel.Length == 3 ? 8 : 9);
        float textW = _font != null ? _font.GetStringSize(keyLabel, HorizontalAlignment.Left, -1, fs).X : keyLabel.Length * 5.4f;
        float kw = Math.Clamp(textW + 6.5f, 13.5f, slotRect.Size.X - 2f);
        const float kh = 12.5f;
        float kx = slotRect.End.X - kw - 1f;
        float ky = slotRect.End.Y - kh - 1f + (isPressed ? 0.7f : 0f);
        Rect2 cap = new(kx, ky, kw, kh);

        if (!isPressed)
            DrawChamferedPlaque(new Rect2(kx, ky + 1.2f, kw, kh), 2.8f, new Color(0.03f, 0.02f, 0.01f, 0.95f));
        DrawChamferedPlaque(cap, 2.8f, isPressed ? new Color(0.68f, 0.36f, 0.08f, 0.98f) : new Color(0.13f, 0.08f, 0.04f, 0.95f));
        DrawLine(new Vector2(kx + 2.5f, ky + 1.3f), new Vector2(kx + kw - 2.5f, ky + 1.3f),
            isPressed ? new Color(1f, 0.96f, 0.72f, 0.85f) : new Color(1f, 0.88f, 0.58f, 0.35f), 0.9f);
        DrawChamferedOutline(cap, 2.8f, isPressed ? new Color("#fef08a") : new Color("#eab308"), isPressed ? 1.4f : 1.0f);
        DrawStringShadow(new Vector2(cap.Position.X, cap.Position.Y + 9.6f), keyLabel, fs,
            isPressed ? Colors.White : new Color("#fef08a"), HorizontalAlignment.Center, cap.Size.X);
    }

    // ─── Bag Dedicated Potion Tab Renderer (_bagTab == 2): Authentic 6x6 Uniform Square Grid Table! ───
    private void DrawBagPotionTab()
    {
        // Note: called while BagViewTransform is active (exact same coordinate space & 6x6 tray as 装备 tab!)
        RebuildOwnedPotionIdsList();
        int totalPages = Math.Max(1, (_tmpOwnedPotionIds.Count + SimulationWorld.BagPageSize - 1) / SimulationWorld.BagPageSize);
        _bagPotionPage = Math.Clamp(_bagPotionPage, 0, totalPages - 1);

        Rect2 tray = BagRightSixBySixTrayRect;
        bool revDraggingFromBelt = !string.IsNullOrEmpty(_dragPotionId) && _dragPotionFromBeltPlayer >= 0;
        bool revHovTray = revDraggingFromBelt && tray.HasPoint(GetCurrentBagMousePos());
        DrawChamferedPlaque(tray, 7f, new Color(0.24f, 0.14f, 0.08f, 0.92f));
        DrawChamferedPlaque(new Rect2(tray.Position + new Vector2(3f, 3f), tray.Size - new Vector2(6f, 6f)), 5f, new Color(0.18f, 0.10f, 0.06f, 0.95f));
        DrawChamferedOutline(tray, 7f, revHovTray ? new Color("#4ade80") : (revDraggingFromBelt ? new Color("#fde047") : new Color("#a87b3c")), revDraggingFromBelt ? 2.1f : 1.6f);

        Vector2 bagMp = GetCurrentBagMousePos();
        bool modalOpen = _potQtyModalOpen || _potReplaceConfirmOpen || _potionCtxId != null || !string.IsNullOrEmpty(_dragPotionId);
        int pageStart = _bagPotionPage * SimulationWorld.BagPageSize;

        for (int i = 0; i < SimulationWorld.BagPageSize; i++)
        {
            int gIdx = pageStart + i;
            Rect2 cell = GetBagCellRect(i); // Exact same 6 cols x 6 rows (58x58) table layout as Equipment!
            bool hasPot = gIdx < _tmpOwnedPotionIds.Count;
            bool hov = !modalOpen && cell.HasPoint(bagMp);

            if (_texUiSlotCell != null)
                DrawTextureRect(_texUiSlotCell, cell, false, hasPot ? Colors.White : new Color(0.96f, 0.91f, 0.83f, 0.95f));
            else
                DrawChamferedPlaque(cell, 6f, new Color(0.18f, 0.10f, 0.06f, 0.95f));

            if (hasPot)
            {
                string pid = _tmpOwnedPotionIds[gIdx];
                var spec = PotionCatalog.Get(pid);
                int stock = _world.GetSharedPotionCount(pid);
                Color rCol = spec != null ? GetRarityColor(spec.Rarity) : new Color("#cbd5e1");
                bool sel = pid == _bagSelectedPotionId;

                if (_texSoftRadialGlow != null)
                {
                    float glowA = hov ? 0.38f : (sel ? 0.34f : 0.24f);
                    DrawTextureRect(_texSoftRadialGlow, new Rect2(cell.GetCenter() - new Vector2(23f, 23f), new Vector2(46f, 46f)), false,
                        new Color(rCol.R, rCol.G, rCol.B, glowA));
                }

                bool liftedFromBag = !string.IsNullOrEmpty(_dragPotionId) && _dragPotionFromBeltPlayer < 0 && pid == _dragPotionId;
                Texture2D? pTex = GetPotionTexture(pid);
                if (pTex != null)
                    DrawTextureRect(pTex, new Rect2(cell.GetCenter() - new Vector2(21f, 21f), new Vector2(42f, 42f)), false,
                        liftedFromBag ? new Color(1f, 1f, 1f, 0.38f) : Colors.White);

                Color rimCol = hov ? new Color("#fde047") : (sel ? new Color("#f59e0b") : new Color(rCol.R, rCol.G, rCol.B, 0.86f));
                DrawChamferedOutline(new Rect2(cell.Position + new Vector2(1f, 1f), cell.Size - new Vector2(2f, 2f)), 6f, rimCol, hov || sel ? 2.1f : 1.5f);

                // Top-left subtle tier badge ("1阶..4阶")
                if (spec != null)
                {
                    Rect2 tPill = new(cell.Position.X + 3f, cell.Position.Y + 3f, 20f, 13f);
                    DrawChamferedPlaque(tPill, 2.5f, new Color(0.14f, 0.08f, 0.04f, 0.86f));
                    DrawString(_font, new Vector2(tPill.Position.X, tPill.Position.Y + 10f), $"{spec.Tier}阶", HorizontalAlignment.Center, tPill.Size.X, 8, rCol);
                }

                // Bottom-right stack count badge ("×N") with >= 4px corner separation
                string cntTxt = $"×{stock}";
                float cw = Math.Clamp(cntTxt.Length * 6.5f + 7f, 21f, 36f);
                Rect2 sPill = new(cell.End.X - cw - 3f, cell.End.Y - 16f, cw, 13.5f);
                DrawChamferedPlaque(sPill, 2.8f, new Color(0.14f, 0.08f, 0.03f, 0.90f));
                DrawChamferedOutline(sPill, 2.8f, new Color(0.85f, 0.65f, 0.30f, 0.55f), 0.9f);
                DrawString(_font, new Vector2(sPill.Position.X, sPill.Position.Y + 10.5f), cntTxt, HorizontalAlignment.Center, sPill.Size.X, 9, new Color("#fef08a"));
            }
            else if (hov)
            {
                DrawChamferedOutline(cell, 6f, new Color(0.68f, 0.48f, 0.22f, 0.48f), 1.4f);
            }
        }

        // Pagination strip (matching Equipment tab at y=574..595)
        DrawChamferedPlaque(BtnBagPagePrevRect, 4f, _bagPotionPage > 0 ? new Color("#4a2612") : new Color(0.45f, 0.34f, 0.22f, 0.35f));
        DrawChamferedOutline(BtnBagPagePrevRect, 4f, new Color("#b8893a"), 1.0f);
        DrawString(_font, new Vector2(BtnBagPagePrevRect.Position.X, BtnBagPagePrevRect.Position.Y + 15.5f), "◀", HorizontalAlignment.Center, BtnBagPagePrevRect.Size.X, 10,
            _bagPotionPage > 0 ? new Color("#fef08a") : new Color("#8c6b4a"));

        Rect2 pgLabelRect = new(756f, 574f, 266f, 21f);
        DrawChamferedPlaque(pgLabelRect, 4f, new Color(0.91f, 0.84f, 0.70f, 0.92f));
        DrawChamferedOutline(pgLabelRect, 4f, new Color(0.58f, 0.38f, 0.18f, 0.45f), 1.0f);
        DrawString(_font, new Vector2(pgLabelRect.Position.X, pgLabelRect.Position.Y + 15f),
            $"药水背包 · 第 {_bagPotionPage + 1}/{totalPages} 页（共 {_tmpOwnedPotionIds.Count} 种）",
            HorizontalAlignment.Center, pgLabelRect.Size.X, 11, new Color("#451a03"));

        DrawChamferedPlaque(BtnBagPageNextRect, 4f, _bagPotionPage < totalPages - 1 ? new Color("#4a2612") : new Color(0.45f, 0.34f, 0.22f, 0.35f));
        DrawChamferedOutline(BtnBagPageNextRect, 4f, new Color("#b8893a"), 1.0f);
        DrawString(_font, new Vector2(BtnBagPageNextRect.Position.X, BtnBagPageNextRect.Position.Y + 15.5f), "▶", HorizontalAlignment.Center, BtnBagPageNextRect.Size.X, 10,
            _bagPotionPage < totalPages - 1 ? new Color("#fef08a") : new Color("#8c6b4a"));

        // Clean sepia parchment hint directly on the aged page (no wide dark rectangular plank!)
        DrawString(_font, new Vector2(704f, 616f),
            "拖拽药水至屏幕下方 1P/2P 物品栏 · 右键药水分配或出售",
            HorizontalAlignment.Center, 370f, 11, new Color("#5c3317"));
    }

    // ─── Bag Left-Page Complete 14-Attribute Character Panel (Unscaled Screen Space for Razor-Sharp 10pt Text!) ───
    private static Rect2 GetBagStatScreenLedgerRect() => BagRectToScreen(BagCharStatsNativeRect);

    private static Rect2 GetBagStatScreenBarRect(int barIdx)
    {
        Rect2 box = GetBagStatScreenLedgerRect();
        const float padX = 7f, padTop = 5f, gapX = 6f, barH = 16.5f;
        float barW = (box.Size.X - padX * 2f - gapX) * 0.5f;
        return new Rect2(box.Position.X + padX + barIdx * (barW + gapX), box.Position.Y + padTop, barW, barH);
    }

    private static Rect2 GetBagStatScreenCellRect(int cellIdx)
    {
        Rect2 box = GetBagStatScreenLedgerRect();
        const float padX = 7f, gapX = 4f, topY = 24.5f, gapY = 2f, cellH = 16.8f;
        float cellW = (box.Size.X - padX * 2f - gapX * 3f) * 0.25f;
        int col = cellIdx % 4;
        int row = cellIdx / 4;
        return new Rect2(box.Position.X + padX + col * (cellW + gapX), box.Position.Y + topY + row * (cellH + gapY), cellW, cellH);
    }

    private void DrawBagCharacterStatsLedger(int playerIndex)
    {
        if (playerIndex < 0 || playerIndex >= _world.Players.Count) return;
        var p = _world.Players[playerIndex];
        var st = _world.GetPlayerStats(p);
        Rect2 box = GetBagStatScreenLedgerRect();

        // Hand-painted carved dark-walnut & antique-brass recessed ledger framing all 14 character attributes (zero wireframe outlines!)
        DrawNineSliceTexture(_texUiDarkWoodPlaque, box.Grow(2f), 36f, 14f);

        bool canHoverStat = !_potQtyModalOpen && !_potReplaceConfirmOpen && _potionCtxId == null
            && string.IsNullOrEmpty(_dragPotionId) && string.IsNullOrEmpty(_dragItemUuid)
            && _pendingSellMode == 0 && !_dismantleConfirmOpen && !_bagUnlockConfirmOpen && _ctxMenuItemUuid == null && _resetModalItemUuid == null;

        // 1) Top Twin Glossy Resource Tubes: HP (Left) & MP + MpRegen/s (Right)
        Rect2 hpBar = GetBagStatScreenBarRect(0);
        float hpRatio = Math.Clamp(p.Hp / MathF.Max(1f, st.MaxHp), 0f, 1f);
        bool hovHp = canHoverStat && hpBar.HasPoint(_mousePos);
        DrawNineSliceTexture(_texUiDarkWoodPlaque, hpBar.Grow(1.5f), 32f, 6f, hovHp ? new Color(1.22f, 1.12f, 0.92f, 1f) : Colors.White);
        DrawGlossyBar(hpBar.Grow(-1.5f), hpRatio, hpRatio, new Color("#240909"), new Color("#dc2626"));
        DrawStringShadow(new Vector2(hpBar.Position.X + 6f, hpBar.Position.Y + 12.2f), "生命", 10, new Color("#fef3c7"));
        DrawStringShadow(new Vector2(hpBar.Position.X + 32f, hpBar.Position.Y + 12.2f), $"{(int)MathF.Ceiling(p.Hp)}/{(int)MathF.Round(st.MaxHp)}", 10,
            new Color("#fecaca"), HorizontalAlignment.Right, hpBar.Size.X - 38f);

        Rect2 mpBar = GetBagStatScreenBarRect(1);
        float mpRatio = Math.Clamp(p.Mp / MathF.Max(1f, st.MaxMp), 0f, 1f);
        bool hovMp = canHoverStat && mpBar.HasPoint(_mousePos);
        DrawNineSliceTexture(_texUiDarkWoodPlaque, mpBar.Grow(1.5f), 32f, 6f, hovMp ? new Color(1.12f, 1.18f, 1.28f, 1f) : Colors.White);
        DrawGlossyBar(mpBar.Grow(-1.5f), mpRatio, mpRatio, new Color("#0a162c"), new Color("#2563eb"));
        DrawStringShadow(new Vector2(mpBar.Position.X + 6f, mpBar.Position.Y + 12.2f), "魔法", 10, new Color("#fef3c7"));
        DrawStringShadow(new Vector2(mpBar.Position.X + 30f, mpBar.Position.Y + 12.2f),
            $"{(int)MathF.Floor(p.Mp)}/{(int)MathF.Round(st.MaxMp)} (+{st.MpRegenPerSec:0.0}/s)", 9,
            new Color("#bfdbfe"), HorizontalAlignment.Right, mpBar.Size.X - 36f);

        // 2) 4-Column x 3-Row Complete Character Attribute Grid (12 Core & Secondary Combat Stats!)
        int pctPen = (int)MathF.Round(st.PctPen * 100f);
        int flatPen = (int)MathF.Round(st.FlatPen);
        string penStr = (pctPen > 0 && flatPen > 0) ? $"{pctPen}%+{flatPen}"
            : (pctPen > 0 ? $"{pctPen}%" : (flatPen > 0 ? $"+{flatPen}" : "0%"));
        int spdPct = (int)MathF.Round((st.MoveSpeed - 1f) * 100f);
        string spdStr = spdPct >= 0 ? $"+{spdPct}%" : $"{spdPct}%";
        int baseVampPct = (int)MathF.Round(st.LifeSteal * 100f);
        int effOmnivampPct = (int)MathF.Round(p.GetActiveOmnivampPct() * 100f);
        bool hasAnyVampBuff = p.BuffVampTicks > 0 || p.TigerVampTicks > 0;
        string vampPrefix = p.TigerVampTicks > 0 ? "嗜" : "药";
        string vampStr = effOmnivampPct > 0
            ? (baseVampPct > 0 ? $"{baseVampPct}%+{effOmnivampPct}%" : $"{vampPrefix}{effOmnivampPct}%")
            : $"{baseVampPct}%";

        bool isArStatView = p.Class == PlayerClass.Archer;
        int bowRngPctView = (int)MathF.Round((st.BowRangeMult - 1f) * 100f);
        string bowRngStrView = bowRngPctView >= 0 ? $"+{bowRngPctView}%" : $"{bowRngPctView}%";
        Span<(string Lbl, string Val, Color Col, bool Buffed)> cells =
        [
            ("物攻", $"{(int)MathF.Round(st.Atk)}",                 p.BuffPowerTicks > 0 ? new Color("#fde047") : new Color("#fef08a"), p.BuffPowerTicks > 0),
            (isArStatView ? "射程" : "魔攻", isArStatView ? bowRngStrView : $"{(int)MathF.Round(st.Mag)}", isArStatView ? new Color("#6ee7b7") : (p.BuffPowerTicks > 0 ? new Color("#fde047") : new Color("#c4b5fd")), !isArStatView && p.BuffPowerTicks > 0),
            ("防御", $"{(int)MathF.Round(st.Def)}",                 new Color("#86efac"), false),
            (isArStatView ? "射速" : "攻速", $"{st.AttackSpeed:0.00}", new Color("#fde68a"), false),
            ("暴击", $"{(int)MathF.Round(st.CritRate * 100f)}%",    new Color("#fca5a5"), false),
            ("暴伤", $"{(int)MathF.Round(st.CritDmg * 100f)}%",     new Color("#fdba74"), false),
            ("穿透", penStr,                                        new Color("#f9a8d4"), false),
            ("吸血", vampStr,                                       hasAnyVampBuff ? new Color("#fb7185") : new Color("#fda4af"),       hasAnyVampBuff),
            (isArStatView ? "箭穿" : "格挡", isArStatView ? $"{st.ArrowPierceCount}" : $"{(int)MathF.Round(st.BlockChance * 100f)}%", new Color("#a7f3d0"), false),
            ("闪避", $"{(int)MathF.Round(st.Eva * 100f)}%",         new Color("#93c5fd"), false),
            ("移速", spdStr,                                        p.BuffSpeedTicks > 0 ? new Color("#6ee7b7") : new Color("#7dd3fc"), p.BuffSpeedTicks > 0),
            ("冷却", $"{(int)MathF.Round(st.Cdr * 100f)}%",         new Color("#d8b4fe"), false)
        ];

        for (int ci = 0; ci < 12; ci++)
        {
            Rect2 cr = GetBagStatScreenCellRect(ci);
            var entry = cells[ci];
            bool hov = canHoverStat && cr.HasPoint(_mousePos);
            if (hov || entry.Buffed)
            {
                DrawThreeSliceHoriz(_texUiBtnGold, cr, 30f, 7f, hov ? new Color(1f, 0.96f, 0.84f, 0.52f) : new Color(1f, 0.88f, 0.64f, 0.34f));
            }
            else if ((ci / 4) % 2 == 1)
            {
                DrawRect(new Rect2(cr.Position.X + 2f, cr.Position.Y + 1f, cr.Size.X - 4f, cr.Size.Y - 2f), new Color(0.08f, 0.04f, 0.02f, 0.30f));
            }

            DrawStringShadow(new Vector2(cr.Position.X + 4.5f, cr.Position.Y + 12.2f), entry.Lbl, 10, hov ? new Color("#fef08a") : new Color("#d6c2a3"));
            int valFontSz = entry.Val.Length >= 6 ? 8 : (entry.Val.Length >= 5 ? 9 : 10);
            DrawStringShadow(new Vector2(cr.Position.X + 27.5f, cr.Position.Y + (valFontSz <= 9 ? 11.8f : 12.2f)), entry.Val, valFontSz, entry.Col,
                HorizontalAlignment.Right, cr.Size.X - 32f);
        }
    }

    // ─── Lightweight Potion & Stat Breakdown Hover Tooltips ───
    private void DrawBagHoverTooltips(int playerIndex, ItemInstance? dragItem)
    {
        if (dragItem != null || !string.IsNullOrEmpty(_dragPotionId) || _potQtyModalOpen || _potReplaceConfirmOpen
            || _potionCtxId != null || _pendingSellMode != 0 || _dismantleConfirmOpen || _bagUnlockConfirmOpen
            || _ctxMenuItemUuid != null || _resetModalItemUuid != null)
            return;

        // 1. Equipment hover tooltip (on Bag 装备 6x6 grid or Paper-Doll slots)
        if (_hoverItem != null && (_bagTab == 0 || !BagRightSixBySixTrayRect.HasPoint(ScreenToBag(_mousePos))))
        {
            DrawEnhancedEquipTooltip(_hoverItem, fromShop: false, anchorSlotRect: _hoverItemScreenRect);
            return;
        }

        // 2. Potion hover tooltip on Bag 药水 6x6 grid
        if (_bagTab == 2)
        {
            RebuildOwnedPotionIdsList();
            Vector2 bagMp = ScreenToBag(_mousePos);
            int pageStart = _bagPotionPage * SimulationWorld.BagPageSize;
            for (int i = 0; i < SimulationWorld.BagPageSize; i++)
            {
                int gIdx = pageStart + i;
                if (gIdx >= _tmpOwnedPotionIds.Count) break;
                Rect2 cell = GetBagCellRect(i);
                if (cell.HasPoint(bagMp))
                {
                    DrawCompactPotionTooltip(_tmpOwnedPotionIds[gIdx], BagRectToScreen(cell));
                    return;
                }
            }
        }

        // 3. Potion hover tooltip on real bottom-left 1P / bottom-right 2P HUD Item Belt while Bag is open
        if (TryDrawHoveredHudItemBeltTooltip(isBagContext: true))
            return;

        // 4. Character Attribute Breakdown hover tooltip on Left-Page Character Attribute Panel
        DrawHoveredBagStatBreakdownTooltip(playerIndex);
    }

    private void DrawHoveredHudPotionTooltip()
    {
        if (_mode != ScreenMode.Playing || _settingsMenuOpen) return;
        TryDrawHoveredHudItemBeltTooltip(isBagContext: false);
    }

    private bool TryDrawHoveredHudItemBeltTooltip(bool isBagContext)
    {
        int pCount = Math.Min(2, _world.Players.Count);
        for (int pi = 0; pi < pCount; pi++)
        {
            var pl = _world.Players[pi];
            string[] skBindIds = pi == 1
                ? new[] { "p2_sk1", "p2_sk2", "p2_sk3", "p2_sk4" }
                : new[] { "p1_sk1", "p1_sk2", "p1_sk3", "p1_sk4" };
            for (int ski = 0; ski < 4; ski++)
            {
                Rect2 sr = GetHudDualSkillSlotRect(pi, ski);
                if (sr.HasPoint(_mousePos) && string.IsNullOrEmpty(_dragPotionId))
                {
                    DrawCompactSkillSlotTooltip(pl, ski, sr, _input.GetKeyLabel(skBindIds[ski]));
                    return true;
                }
            }
            string[] bindIds = pi == 1
                ? new[] { "p2_item1", "p2_item2", "p2_item3", "p2_item4" }
                : new[] { "p1_item1", "p1_item2", "p1_item3", "p1_item4" };
            for (int si = 0; si < PlayerEntity.MaxItemBeltSlots; si++)
            {
                Rect2 ir = GetHudDualItemSlotRect(pi, si);
                if (ir.HasPoint(_mousePos) && !pl.ItemBelt[si].IsEmpty && !string.IsNullOrEmpty(pl.ItemBelt[si].PotionId))
                {
                    DrawCompactPotionTooltip(pl.ItemBelt[si].PotionId!, ir,
                        beltCount: pl.ItemBelt[si].Count,
                        beltHotkey: _input.GetKeyLabel(bindIds[si]),
                        isBagBeltSlot: isBagContext,
                        beltOwner: pl);
                    return true;
                }
            }
        }
        return false;
    }

    private void DrawCompactSkillSlotTooltip(PlayerEntity pl, int skillIdx, Rect2 anchorScreenRect, string hotkey)
    {
        const float boxW = 246f;
        const float boxH = 84f;
        const float padX = 10f;
        float inW = boxW - padX * 2f;
        Rect2 box = PlaceCompactTooltipNearRect(anchorScreenRect, boxW, boxH, 704f);
        float inX = box.Position.X + padX, ty = box.Position.Y;
        bool unlocked = SimulationWorld.IsSkillUnlocked(pl, skillIdx);
        Color hdrCol = unlocked ? new Color("#fde047") : new Color("#94a3b8");
        DrawCompactPopupTooltipFrame(box, hdrCol, headerH: 34f);
        string skName = _world.GetActiveSkillDisplayName(pl, skillIdx);
        int lv = Math.Clamp(pl.SkillLevels[skillIdx], 1, 5);
        DrawStringShadow(new Vector2(inX, ty + 19f), unlocked ? $"{skName}  Lv.{lv}/5" : $"{skName}（Lv.{SimulationWorld.GetSkillUnlockLevel(skillIdx)} 解锁）", 11, hdrCol, HorizontalAlignment.Left, inW - 40f);
        DrawStringShadow(new Vector2(inX, ty + 19f), $"[{hotkey}]", 10, new Color("#fef3c7"), HorizontalAlignment.Right, inW);
        float mpCost = SimulationWorld.GetSkillMpCost(pl.Class, skillIdx, lv);
        float cdSec = (SimulationWorld.GetBaseSkillCooldown(pl.Class, skillIdx) * (1f - _world.GetPlayerStats(pl).Cdr)) / 60f;
        DrawStringShadow(new Vector2(inX, ty + 31f), $"消耗 {(int)mpCost} MP  ·  冷却 {cdSec:0.1}s", 9, new Color("#7dd3fc"), HorizontalAlignment.Left, inW);
        bool arMissingArrow = skName.Contains("(缺箭)");
        string desc = pl.Class == PlayerClass.Archer ? (arMissingArrow
            ? "⚠ 未装备右手箭矢：当前仅凝聚低伤无穿透空气箭，请尽快装备箭矢！"
            : (skillIdx switch
            {
                0 => (skName is "执箭穿云刺" or "游侠穿云闪") ? "无弓近战突进双段穿刺（装备长弓后化为远距贯日重箭）" : "巨型螺旋破风重箭 · 随等级+4~6穿透与强击退",
                1 => "猎鹰灵矢穿透前排深入敌群核心 · 掀起狂风柱持续聚拢减速",
                2 => "风羽瞬闪脱困并保持面朝追兵 · 回射3支减速封路羽箭",
                _ => "半空无敌悬停朝天满弦 · 倾泻流星箭雨(100%穿透浮台)"
            })) : (pl.Class == PlayerClass.Mage ? (skillIdx switch
        {
            0 => "前方连续破土岩刺击飞敌人",
            1 => "召唤多道烈焰火柱持续灼烧弹开敌群",
            2 => "定向奥术闪现并展开吸收伤害法力护盾",
            _ => "环绕周身追踪星轮自动索敌轰击"
        }) : (skillIdx switch
        {
            0 => "远距破空重斩波并震晕前方敌人",
            1 => "持续霸体旋风连斩横扫周围敌群",
            2 => "无敌破阵长距突刺贯穿路径敌人",
            _ => "跃起猛砸大地掀起335px震地冲击波"
        }));
        if (pl.IsPetFused && pl.Class == PlayerClass.Archer && !arMissingArrow)
            desc += pl.FusionPetLineId == "frost_dragon" ? "（冰龙：冰缓+碎冰20%易伤）" : "（炎虎：虎焰灼烧-30%抗性）";
        DrawMultilineString(_font, new Vector2(inX, ty + 47f), desc, HorizontalAlignment.Left, inW, 9, 2, new Color("#e7d5b4"));
    }

    private void DrawCompactPotionTooltip(string potionId, Rect2 anchorScreenRect, int beltCount = -1, string? beltHotkey = null, bool isBagBeltSlot = false, PlayerEntity? beltOwner = null, bool fromShop = false, int shopLockedLevelReq = 0)
    {
        var spec = PotionCatalog.Get(potionId);
        if (spec == null) return;

        Color rCol = GetRarityColor(spec.Rarity);
        int sharedStock = _world.GetSharedPotionCount(potionId);
        const float boxW = 252f;
        const float padX = 10f;
        float inW = boxW - padX * 2f;

        string srcLine = $"产出：{spec.SourceText}";
        int srcLines = CountWrappedLines(srcLine, inW, 9);
        float boxH = 104f + srcLines * 13f;

        Rect2 box = PlaceCompactTooltipNearRect(anchorScreenRect, boxW, boxH, 704f);
        float inX = box.Position.X + padX;
        float ty = box.Position.Y;

        DrawCompactPopupTooltipFrame(box, rCol, headerH: 40f);

        DrawStringShadow(new Vector2(inX, ty + 21f), spec.Name, 12, rCol, HorizontalAlignment.Left, inW - 32f);
        DrawStringShadow(new Vector2(inX, ty + 20f), $"{spec.Tier}阶", 10, new Color("#e7d5b4"), HorizontalAlignment.Right, inW);

        string effTxt = $"{spec.GetEffectSummary()} ({spec.CooldownTicks / 60f:0.#}s冷却)";
        DrawStringShadow(new Vector2(inX, ty + 35f), effTxt, 9, GetPotionEffectColor(spec.Category), HorizontalAlignment.Left, inW);
        DrawLine(new Vector2(inX, ty + 41f), new Vector2(box.End.X - padX, ty + 41f), new Color(rCol.R, rCol.G, rCol.B, 0.38f), 1.0f);

        string stockTxt = beltCount >= 0
            ? $"栏内携带：×{beltCount}  ·  快捷键 [{beltHotkey ?? "-"}]"
            : $"共享库存：×{sharedStock}  ·  售价 {spec.SellGold}G/瓶";
        DrawStringShadow(new Vector2(inX, ty + 56f), stockTxt, 10, new Color("#fef3c7"), HorizontalAlignment.Left, inW);

        DrawMultilineString(_font, new Vector2(inX, ty + 71f), srcLine, HorizontalAlignment.Left, inW, 9, 2, new Color("#86efac"));

        float footY = ty + 71f + srcLines * 13f + 8f;
        DrawLine(new Vector2(inX, footY - 10f), new Vector2(box.End.X - padX, footY - 10f), new Color(0.78f, 0.60f, 0.30f, 0.22f), 1.0f);
        string hintTxt;
        Color hintCol = new("#fde047");
        if (beltCount >= 0)
        {
            int activeTicks = beltOwner == null ? 0 : spec.Category switch
            {
                PotionCategory.DualPowerBuff => beltOwner.BuffPowerTicks,
                PotionCategory.OmnivampBuff  => beltOwner.BuffVampTicks,
                PotionCategory.MoveSpeedBuff => beltOwner.BuffSpeedTicks,
                _ => 0
            };
            int cdTicks = beltOwner?.GetPotionCooldownTicks(spec.Category) ?? 0;
            if (isBagBeltSlot)
            {
                hintTxt = "右键或拖回药水网格可卸下归还背包";
            }
            else if (activeTicks > 0)
            {
                hintTxt = cdTicks > 0
                    ? $"✓ 药效生效中 (剩{activeTicks / 60f:0.0}s) · 冷却 {cdTicks / 60f:0.0}s"
                    : $"✓ 药效生效中 (剩{activeTicks / 60f:0.0}s) · 按[{beltHotkey ?? "-"}]可刷新";
                hintCol = new Color("#86efac");
            }
            else if (cdTicks > 0)
            {
                hintTxt = $"冷却等待中：剩余 {cdTicks / 60f:0.0}s (快捷键 [{beltHotkey ?? "-"}])";
                hintCol = new Color("#fca5a5");
            }
            else
            {
                hintTxt = $"就绪 · 战斗中按 [{beltHotkey ?? "-"}] 键立即饮用";
            }
        }
        else if (fromShop)
        {
            if (shopLockedLevelReq > 0) { hintTxt = $"角色等级不足（需达到 Lv.{shopLockedLevelReq}），暂不可购买"; hintCol = new Color("#fca5a5"); }
            else { hintTxt = $"点击商品卡纯金币购买（每次×{spec.ShopPackCount}，存入共享背包）"; hintCol = new Color("#86efac"); }
        }
        else
        {
            hintTxt = "直接拖入下方角色物品栏 / 右键快捷操作";
        }
        DrawStringShadow(new Vector2(inX, footY + 2f), hintTxt, 9, hintCol, HorizontalAlignment.Left, inW);
    }

    private void DrawHoveredBagStatBreakdownTooltip(int playerIndex)
    {
        if (playerIndex < 0 || playerIndex >= _world.Players.Count) return;
        var p = _world.Players[playerIndex];
        var st = _world.GetPlayerStats(p);

        string? title = null;
        string? valLine = null;
        string? descLine = null;
        Color accent = new("#fde047");
        Rect2 anchor = default;

        if (GetBagStatScreenBarRect(0).HasPoint(_mousePos))
        {
            anchor = GetBagStatScreenBarRect(0);
            title = "生命值 (HP)";
            valLine = $"当前 {(int)MathF.Ceiling(p.Hp)} / 上限 {(int)MathF.Round(st.MaxHp)}";
            descLine = "决定角色承受伤害上限，可通过等级成长、防具、饰品与生命宝石提升。";
            accent = new Color("#f87171");
        }
        else if (GetBagStatScreenBarRect(1).HasPoint(_mousePos))
        {
            anchor = GetBagStatScreenBarRect(1);
            title = "魔法值与回蓝 (MP)";
            valLine = $"当前 {(int)MathF.Floor(p.Mp)} / 上限 {(int)MathF.Round(st.MaxMp)} · 每秒回蓝 +{st.MpRegenPerSec:0.0}";
            descLine = "施放职业主动技能消耗魔法；自然回蓝与魔法药水可快速补充法力。";
            accent = new Color("#60a5fa");
        }
        else
        {
            for (int ci = 0; ci < 12; ci++)
            {
                Rect2 cr = GetBagStatScreenCellRect(ci);
                if (!cr.HasPoint(_mousePos)) continue;
                anchor = cr;
                (title, valLine, descLine, accent) = ci switch
                {
                    0 => ("物理攻击 (Atk)", p.BuffPowerTicks > 0 ? $"当前总计：{(int)MathF.Round(st.Atk)}（神力+{(int)MathF.Round(p.BuffPowerPct * 100f)}% 剩{p.BuffPowerTicks / 60f:0.0}s）" : $"当前总计：{(int)MathF.Round(st.Atk)}", "决定剑圣普攻与物理技能基础伤害（神力药水按当前物攻百分比乘算提升）。", new Color("#fef08a")),
                    1 => ("魔法攻击 (Mag)", p.BuffPowerTicks > 0 ? $"当前总计：{(int)MathF.Round(st.Mag)}（神力+{(int)MathF.Round(p.BuffPowerPct * 100f)}% 剩{p.BuffPowerTicks / 60f:0.0}s）" : $"当前总计：{(int)MathF.Round(st.Mag)}", "决定法师法球、蓄力龙杖与元素技能伤害（神力药水同步放大物攻与魔攻）。", new Color("#c4b5fd")),
                    2 => ("护甲防御 (Def)", $"当前总计：{(int)MathF.Round(st.Def)}", "按双曲减伤公式降低受到的物理与怪物碰撞伤害。", new Color("#86efac")),
                    3 => ("攻击速度 (ASPD)", $"当前倍率：{st.AttackSpeed:0.00}x（范围 0.50~2.20）", "缩短普攻与武器挥砍前后摇间隔，轻武器与双刃拥有更高基础攻速。", new Color("#fde68a")),
                    4 => ("暴击率 (Crit)", $"当前概率：{(int)MathF.Round(st.CritRate * 100f)}%（上限 85%）", "所有普攻与主动技能命中时触发暴击伤害的概率。", new Color("#fca5a5")),
                    5 => ("暴击伤害 (CritDmg)", $"当前倍率：{(int)MathF.Round(st.CritDmg * 100f)}%（基础 175%，上限 325%）", "触发暴击时造成的最终伤害倍率，可通过暴伤宝石与神兵词条提升。", new Color("#fdba74")),
                    6 => ("护甲穿透 (Pen)", $"百分比穿透 {(int)MathF.Round(st.PctPen * 100f)}%（上限45%） · 固定穿透 +{(int)MathF.Round(st.FlatPen)}", "无视目标一定比例与固定数值的防御（战斧/镰刀/巨剑/匕首自带穿透特质）。", new Color("#f9a8d4")),
                    7 => ("全能吸血 (Omnivamp)", (p.BuffVampTicks > 0 || p.TigerVampTicks > 0) ? $"装备吸血 {(int)MathF.Round(st.LifeSteal * 100f)}% · 嗜血状态 {(int)MathF.Round(p.GetActiveOmnivampPct() * 100f)}%物/魔攻（攻灼烧怪再+3%）" : $"当前比例：{(int)MathF.Round(st.LifeSteal * 100f)}%（上限 30%）", "嗜血药水与4阶焚天炎皇虎【虎魄嗜血】(8s)按物攻/魔攻回血；两者并存额外+6%共鸣，攻击灼烧目标额外再+3%！", new Color("#fda4af")),
                    8 => ("格挡率 (Block)", $"当前概率：{(int)MathF.Round(st.BlockChance * 100f)}%（上限 65%）", "受击时触发盾牌/战旗格挡减伤的概率，副手塔盾可大幅提高格挡。", new Color("#a7f3d0")),
                    9 => ("闪避率 (Eva)", $"当前概率：{(int)MathF.Round(st.Eva * 100f)}%（基础 2%，上限 50%）", "完全闪避敌方攻击判定的概率，轻甲套装与灵巧词条可提升闪避。", new Color("#93c5fd")),
                    10 => ("移动速度 (MoveSpd)", p.BuffSpeedTicks > 0 ? $"当前移速：{(int)MathF.Round(st.MoveSpeed * 100f)}%（疾风+{(int)MathF.Round(p.BuffSpeedPct * 100f)}% 剩{p.BuffSpeedTicks / 60f:0.0}s）" : $"当前移速：{(int)MathF.Round(st.MoveSpeed * 100f)}%（范围 70%~180%）", "提升角色奔跑走位与拉扯机动速度，疾风药水按当前总移速百分比乘算提升。", new Color("#7dd3fc")),
                    _ => ("冷却缩减 (CDR)", $"当前缩减：{(int)MathF.Round(st.Cdr * 100f)}%（上限 45%）", "按百分比缩短全部 4 个职业主动技能的冷却等待时间。", new Color("#d8b4fe"))
                };
                break;
            }
        }

        if (title == null || valLine == null || descLine == null) return;
        const float boxW = 248f;
        const float padX = 10f;
        float inW = boxW - padX * 2f;
        int dLines = CountWrappedLines(descLine, inW, 9);
        float boxH = 54f + dLines * 13.5f;
        Rect2 box = PlaceCompactTooltipNearRect(anchor, boxW, boxH, 598f);
        float inX = box.Position.X + padX;
        float ty = box.Position.Y;

        DrawCompactPopupTooltipFrame(box, accent, headerH: 38f);
        DrawStringShadow(new Vector2(inX, ty + 20f), title, 12, accent, HorizontalAlignment.Left, inW);
        DrawStringShadow(new Vector2(inX, ty + 34f), valLine, 10, new Color("#fef3c7"), HorizontalAlignment.Left, inW);
        DrawLine(new Vector2(inX, ty + 40f), new Vector2(box.End.X - padX, ty + 40f), new Color(accent.R, accent.G, accent.B, 0.35f), 1.0f);
        DrawMultilineString(_font, new Vector2(inX, ty + 53f), descLine, HorizontalAlignment.Left, inW, 9, 3, new Color("#e7d5b4"));
    }

    // ─── Overlays for Potion Drag Cursor, Right-Click Context Menu, Quantity Modal & Replace Modal ───
    private void DrawBagPotionOverlays()
    {
        if ((_dragPotionId != null || _dragPotionPressId != null) && !_gearAuditMode && !_syntheticInputDragActive && !Input.IsMouseButtonPressed(MouseButton.Left))
        {
            CancelPotionDragOnly();
        }
        // (_potQtyCapFlashTicks is decremented in _PhysicsProcess so paused UI animations remain frame-rate independent)

        // 1. Sleek Die-Cut Floating Potion Bottle Ghost under Cursor (NO boxy red/green code frame!)
        if (!string.IsNullOrEmpty(_dragPotionId))
        {
            var dragSpec = PotionCatalog.Get(_dragPotionId);
            Color rCol = dragSpec != null ? GetRarityColor(dragSpec.Rarity) : new Color("#fde047");
            Texture2D? tex = GetPotionTexture(_dragPotionId);
            bool isFromBelt = _dragPotionFromBeltPlayer >= 0;
            bool overSkill = IsOverAnyHudSkillSlot(_mousePos);
            int dropPi = TryGetValidPotionDropTargetPlayer(_mousePos, out int rawDropSlot);
            int resolvedSlot = (dropPi >= 0 && rawDropSlot < 0) ? GetNearestHudItemSlotIndex(dropPi, _mousePos) : rawDropSlot;
            bool overUnloadBag = isFromBelt && IsValidBeltUnloadToBagScreenPos(_mousePos);

            bool isSameBeltOrigin = isFromBelt && dropPi == _dragPotionFromBeltPlayer && resolvedSlot == _dragPotionFromBeltSlot;
            bool validDrop = isFromBelt ? (overUnloadBag || (dropPi >= 0 && !isSameBeltOrigin)) : (dropPi >= 0);

            int carryCount = isFromBelt && _dragPotionFromBeltPlayer < _world.Players.Count
                && _dragPotionFromBeltSlot >= 0 && _dragPotionFromBeltSlot < PlayerEntity.MaxItemBeltSlots
                ? _world.Players[_dragPotionFromBeltPlayer].ItemBelt[_dragPotionFromBeltSlot].Count
                : _world.GetSharedPotionCount(_dragPotionId);

            // Soft radial aura behind the floating potion bottle
            if (_texSoftRadialGlow != null)
            {
                Color haloCol = validDrop
                    ? new Color(0.28f, 0.94f, 0.52f, 0.48f)
                    : (overSkill ? new Color(0.96f, 0.36f, 0.36f, 0.34f) : new Color(rCol.R, rCol.G, rCol.B, 0.36f));
                float haloSz = validDrop ? 64f : 56f;
                DrawTextureRect(_texSoftRadialGlow, new Rect2(_mousePos - new Vector2(haloSz * 0.5f, haloSz * 0.5f), new Vector2(haloSz, haloSz)), false, haloCol);
            }

            float iconSz = validDrop ? 46f : 43f;
            Rect2 iconRect = new(_mousePos.X - iconSz * 0.5f, _mousePos.Y - iconSz * 0.5f - 2f, iconSz, iconSz);
            if (tex != null)
            {
                // Soft contact shadow + crisp hand-painted bottle sprite
                DrawTextureRect(tex, new Rect2(iconRect.Position + new Vector2(2f, 3.5f), iconRect.Size), false, new Color(0f, 0f, 0f, 0.38f));
                Color bottleTint = overSkill ? new Color(0.76f, 0.66f, 0.66f, 0.88f) : Colors.White;
                DrawTextureRect(tex, iconRect, false, bottleTint);
            }

            if (carryCount > 0)
            {
                string cStr = $"×{carryCount}";
                float cw = Math.Clamp(cStr.Length * 6.2f + 6f, 18f, 34f);
                Rect2 cBadge = new(iconRect.End.X - cw + 2f, iconRect.End.Y - 14f, cw, 13f);
                DrawChamferedPlaque(cBadge, 2.8f, new Color(0.12f, 0.07f, 0.03f, 0.92f));
                DrawChamferedOutline(cBadge, 2.8f, validDrop ? new Color("#4ade80") : new Color("#eab308"), 1.0f);
                DrawStringShadow(new Vector2(cBadge.Position.X, cBadge.Position.Y + 10f), cStr, 8, new Color("#fef08a"), HorizontalAlignment.Center, cBadge.Size.X);
            }

            string hint;
            if (overSkill)
            {
                hint = "技能栏不可放药水";
            }
            else if (isFromBelt)
            {
                if (overUnloadBag)
                    hint = "松开退回背包";
                else if (dropPi >= 0 && resolvedSlot >= 0)
                {
                    if (isSameBeltOrigin)
                        hint = "当前位置";
                    else
                    {
                        var dstSl = _world.Players[dropPi].ItemBelt[resolvedSlot];
                        string act = dstSl.IsEmpty ? "移至" : (dstSl.PotionId == _dragPotionId ? "合并至" : "互换");
                        hint = $"{act} {dropPi + 1}P 第{resolvedSlot + 1}格";
                    }
                }
                else
                    hint = "拖至物品格或背包";
            }
            else
            {
                if (dropPi >= 0)
                {
                    if (rawDropSlot >= 0)
                    {
                        var dstSl = _world.Players[dropPi].ItemBelt[rawDropSlot];
                        string act = dstSl.IsEmpty ? "放入" : (dstSl.PotionId == _dragPotionId ? "叠加" : "替换");
                        hint = $"{act} {dropPi + 1}P 第{rawDropSlot + 1}格";
                    }
                    else
                        hint = $"放入 {dropPi + 1}P 物品栏";
                }
                else
                    hint = "拖至下方物品栏";
            }

            float txtW = _font != null ? _font.GetStringSize(hint, HorizontalAlignment.Left, -1, 9).X : hint.Length * 9f;
            float pillW = Math.Clamp(txtW + 14f, 68f, 126f);
            float tagY = (iconRect.End.Y + 21f > 714f) ? (iconRect.Position.Y - 19f) : (iconRect.End.Y + 3f);
            Rect2 tagR = new(Math.Clamp(_mousePos.X - pillW * 0.5f, 8f, 1272f - pillW), Math.Clamp(tagY, 6f, 700f), pillW, 17f);
            Color pillRim = validDrop ? new Color("#4ade80") : (overSkill ? new Color("#f87171") : new Color("#c89b4b"));
            Color pillFg  = validDrop ? new Color("#86efac") : (overSkill ? new Color("#fca5a5") : new Color("#fef3c7"));
            DrawChamferedPlaque(tagR, 4f, new Color(0.11f, 0.06f, 0.03f, 0.92f));
            DrawChamferedOutline(tagR, 4f, pillRim, 1.0f);
            DrawStringShadow(new Vector2(tagR.Position.X, tagR.Position.Y + 12.2f), hint, 9, pillFg, HorizontalAlignment.Center, tagR.Size.X);
        }

        // 2. Hand-Painted Sculpted Right-Click Potion Context Menu
        if (!string.IsNullOrEmpty(_potionCtxId))
        {
            var spec = PotionCatalog.Get(_potionCtxId);
            Color rCol = spec != null ? GetRarityColor(spec.Rarity) : new Color("#fde047");
            Rect2 menu = GetPotionCtxMenuRect();
            if (_texSoftRadialGlow != null)
                DrawTextureRect(_texSoftRadialGlow, new Rect2(menu.Position - new Vector2(10f, 8f), menu.Size + new Vector2(22f, 22f)), false, new Color(0f, 0f, 0f, 0.45f));
            if (_texUiContextMenu != null)
                DrawNineSliceTexture(_texUiContextMenu, menu, 64f, 24f);
            else
                DrawSculptedTooltipFrame(menu, 0.42f);
            DrawStringShadow(new Vector2(menu.Position.X + 14f, menu.Position.Y + 30f), spec?.Name ?? "药水操作", 12, rCol, HorizontalAlignment.Center, menu.Size.X - 28f);

            bool hasP2 = _world.Players.Count > 1;
            string[] opts =
            {
                "设为 1P 物品栏",
                hasP2 ? "设为 2P 物品栏" : "设为 2P 物品栏 (单人)",
                $"出售药水 (+{spec?.SellGold ?? 15}G/瓶)",
                "取消"
            };
            bool[] enabled = { true, hasP2, true, true };
            for (int oi = 0; oi < 4; oi++)
            {
                Rect2 or = GetPotionCtxOptionRect(oi);
                bool hov = enabled[oi] && or.HasPoint(_mousePos);
                DrawCarvedWoodButton(or, opts[oi], hov && oi != 2, enabled[oi], dangerStyle: oi == 2);
            }
        }

        // 3. Step 1 Popup: Quantity Selection Mini-Modal (选择放入数量 / 选择出售数量)
        if (_potQtyModalOpen)
        {
            DrawRect(new Rect2(0, 0, 1280, 720), new Color(0f, 0f, 0f, 0.62f));
            Rect2 dlg = PotQtyDialogRect;
            if (_texUiModalFrame != null)
            {
                DrawTextureRect(_texUiModalFrame, new Rect2(dlg.Position + new Vector2(6f, 8f), dlg.Size), false, new Color(0f, 0f, 0f, 0.50f));
                DrawTextureRect(_texUiModalFrame, dlg, false);
            }
            else
            {
                DrawRoundedWarmPanel(dlg, new Color("#f3e5c8"), new Color("#c89b4b"));
            }

            var spec = PotionCatalog.Get(_potQtyPotionId);
            string title = _potQtyIsSellMode ? "选择出售药水数量" : $"选择放入 {_potQtyTargetPlayer + 1}P 物品栏数量";
            DrawStringShadow(new Vector2(dlg.Position.X + 64f, dlg.Position.Y + 37f), title, 15, new Color("#fef08a"), HorizontalAlignment.Center, dlg.Size.X - 128f);
            Rect2 qtyRubyClose = GetModalRubyCloseRect(dlg);
            if (qtyRubyClose.HasPoint(_mousePos) && _texSoftRadialGlow != null)
                DrawTextureRect(_texSoftRadialGlow, qtyRubyClose.Grow(4f), false, new Color(1f, 0.92f, 0.48f, 0.44f));

            Texture2D? pTex = GetPotionTexture(_potQtyPotionId);
            if (pTex != null)
                DrawTextureRect(pTex, new Rect2(616f, 242f, 48f, 48f), false);

            string subInfo = spec != null
                ? $"【{spec.Name}】 共享库存：×{_potQtyMax}  ·  {spec.GetEffectSummary()}"
                : $"共享库存：×{_potQtyMax}";
            DrawString(_font, new Vector2(dlg.Position.X + 34f, 308f), subInfo, HorizontalAlignment.Center, dlg.Size.X - 68f, 12, new Color("#451a03"));

            if (!_potQtyIsSellMode)
            {
                int existingSame = _world.FindBeltSlotWithPotion(_potQtyTargetPlayer, _potQtyPotionId);
                int firstEmpty = _world.FindFirstEmptyBeltSlot(_potQtyTargetPlayer);
                string slotHint = _potQtyTargetSlot >= 0
                    ? $"目标位置：{_potQtyTargetPlayer + 1}P 物品栏 · 第 {_potQtyTargetSlot + 1} 格"
                    : (existingSame >= 0
                        ? $"自动叠加至：{_potQtyTargetPlayer + 1}P 物品栏第 {existingSame + 1} 格（同款合并）"
                        : (firstEmpty >= 0
                            ? $"自动排列至：{_potQtyTargetPlayer + 1}P 物品栏第 {firstEmpty + 1} 格（首个空位）"
                            : $"注意：{_potQtyTargetPlayer + 1}P 物品栏已满 (4/4)，下一步将提示替换第 4 格"));
                DrawString(_font, new Vector2(dlg.Position.X + 34f, 326f), slotHint, HorizontalAlignment.Center, dlg.Size.X - 68f, 10,
                    existingSame < 0 && firstEmpty < 0 && _potQtyTargetSlot < 0 ? new Color("#b91c1c") : new Color("#14532d"));
            }
            else if (spec != null)
            {
                DrawString(_font, new Vector2(dlg.Position.X + 34f, 326f), $"预计获得金币：+{_potQtyValue * spec.SellGold}G（单价 {spec.SellGold}G）",
                    HorizontalAlignment.Center, dlg.Size.X - 68f, 11, new Color("#14532d"));
            }

            bool canDec = _potQtyValue > 1;
            bool canInc = _potQtyValue < _potQtyMax;
            DrawCarvedWoodButton(BtnPotQtyMinusRect, "-", canDec, canDec);

            Rect2 numBox = PotQtyInputBoxRect;
            DrawNineSliceTexture(_texUiDarkWoodPlaque, numBox, 32f, 10f, _potQtyCapFlashTicks > 0 ? new Color(1.25f, 0.85f, 0.85f, 1f) : Colors.White);

            bool blinkOn = _potQtyInputFocused && ((Time.GetTicksMsec() / 420UL) % 2UL == 0UL);
            string dispNum = string.IsNullOrEmpty(_potQtyInputBuf) ? "" : _potQtyInputBuf;
            string caretStr = blinkOn ? $"{dispNum}|" : dispNum;
            DrawStringShadow(new Vector2(numBox.Position.X + 8f, numBox.Position.Y + 24f), caretStr, 16,
                Colors.White, HorizontalAlignment.Center, numBox.Size.X - 58f);
            DrawString(_font, new Vector2(numBox.End.X - 58f, numBox.Position.Y + 23f), $"/{_potQtyMax}瓶",
                HorizontalAlignment.Right, 50f, 11, new Color("#d6c2a3"));

            DrawCarvedWoodButton(BtnPotQtyPlusRect, "+", canInc, canInc);
            DrawCarvedWoodButton(BtnPotQtyMaxRect, "最大", canInc, canInc);

            string editGuide = _potQtyCapFlashTicks > 0
                ? $"已达当前持有上限（最多 {_potQtyMax} 瓶，无法继续增加）"
                : "可直接键盘输入数字或点击 [-] [+] 增减（超出上限自动封顶）";
            DrawString(_font, new Vector2(dlg.Position.X + 32f, 393f), editGuide, HorizontalAlignment.Center, dlg.Size.X - 64f, 10,
                _potQtyCapFlashTicks > 0 ? new Color("#b91c1c") : new Color("#5c3317"));

            DrawCarvedWoodButton(BtnPotQtyOkRect, _potQtyIsSellMode ? "确认出售 [Enter]" : "确认数量 [Enter]", true);
            DrawCarvedWoodButton(BtnPotQtyCancelRect, "取消 [Esc]", false);
        }

        // 4. Step 2 Popup: Full-Belt Last-Slot / Occupied-Slot Replacement Confirmation Modal
        if (_potReplaceConfirmOpen)
        {
            DrawRect(new Rect2(0, 0, 1280, 720), new Color(0f, 0f, 0f, 0.66f));
            Rect2 dlg = PotReplaceDialogRect;
            if (_texUiModalFrame != null)
            {
                DrawTextureRect(_texUiModalFrame, new Rect2(dlg.Position + new Vector2(6f, 8f), dlg.Size), false, new Color(0f, 0f, 0f, 0.50f));
                DrawTextureRect(_texUiModalFrame, dlg, false);
            }
            else
            {
                DrawRoundedWarmPanel(dlg, new Color("#f3e5c8"), new Color("#c89b4b"));
            }

            var newSpec = PotionCatalog.Get(_potRepPotionId);
            var oldSpec = PotionCatalog.Get(_potRepOldPotionId);
            string pTag = $"{_potRepTargetPlayer + 1}P";
            bool isLastAuto = _potQtyTargetSlot < 0;
            string hdr = isLastAuto ? $"{pTag} 物品栏已满 · 替换末尾位置提示" : $"{pTag} 物品栏 · 替换确认";
            DrawStringShadow(new Vector2(dlg.Position.X + 76f, dlg.Position.Y + 37f), hdr, 14, new Color("#fef08a"), HorizontalAlignment.Center, dlg.Size.X - 152f);
            Rect2 repRubyClose = GetModalRubyCloseRect(dlg);
            if (repRubyClose.HasPoint(_mousePos) && _texSoftRadialGlow != null)
                DrawTextureRect(_texSoftRadialGlow, repRubyClose.Grow(4f), false, new Color(1f, 0.92f, 0.48f, 0.44f));

            string line1 = isLastAuto
                ? $"当前 {pTag} 随身物品栏（4/4）已满！"
                : $"当前 {pTag} 物品栏第 {_potRepTargetSlot + 1} 格已有药水！";
            string line2 = isLastAuto
                ? $"将用【{newSpec?.Name ?? _potRepPotionId} ×{_potRepQty}】替换最后一个位置（第 4 格）的："
                : $"将用【{newSpec?.Name ?? _potRepPotionId} ×{_potRepQty}】替换第 {_potRepTargetSlot + 1} 格的：";
            string line3 = $"【{oldSpec?.Name ?? _potRepOldPotionId} ×{_potRepOldCount}】";
            string line4 = "（被替换下来的药水将全数归还至共享药水背包）";

            DrawString(_font, new Vector2(dlg.Position.X + 44f, 284f), line1, HorizontalAlignment.Center, dlg.Size.X - 88f, 13, new Color("#991b1b"));
            DrawString(_font, new Vector2(dlg.Position.X + 44f, 312f), line2, HorizontalAlignment.Center, dlg.Size.X - 88f, 12, new Color("#451a03"));
            DrawString(_font, new Vector2(dlg.Position.X + 44f, 340f), line3, HorizontalAlignment.Center, dlg.Size.X - 88f, 14, new Color("#7c2d12"));
            DrawString(_font, new Vector2(dlg.Position.X + 44f, 370f), line4, HorizontalAlignment.Center, dlg.Size.X - 88f, 11, new Color("#14532d"));

            DrawCarvedWoodButton(BtnPotRepOkRect, "确认替换 [Enter]", true);
            DrawCarvedWoodButton(BtnPotRepCancelRect, "取消 [Esc]", false);
        }
    }

    private int GetHoveredHudItemSlotIndex(int playerIndex, Vector2 screenPos)
    {
        for (int si = 0; si < PlayerEntity.MaxItemBeltSlots; si++)
            if (GetHudDualItemSlotRect(playerIndex, si).HasPoint(screenPos))
                return si;
        return -1;
    }

    // ─── Input Handler for Bag Potion Tab & Modals ───
    private bool HandlePotionBagKeyboard(InputEventKey ik)
    {
        if (_mode != ScreenMode.BagModal || !ik.Pressed || ik.Echo) return false;
        Key pk = ik.PhysicalKeycode != Key.None ? ik.PhysicalKeycode : ik.Keycode;

        if (_potReplaceConfirmOpen)
        {
            if (pk is Key.Enter or Key.KpEnter) { CommitPotionReplaceConfirm(); return true; }
            if (pk == Key.Escape) { _escPrev = true; _potReplaceConfirmOpen = false; PlaySfx("ui_click", 0f, -5f, 0); QueueRedraw(); return true; }
            return true;
        }
        if (_potQtyModalOpen)
        {
            if (pk is Key.Enter or Key.KpEnter)
            {
                if (string.IsNullOrEmpty(_potQtyInputBuf) || _potQtyValue < 1) { _potQtyValue = 1; _potQtyInputBuf = "1"; }
                CommitPotionQuantityModal();
                return true;
            }
            if (pk == Key.Escape) { _escPrev = true; _potQtyModalOpen = false; PlaySfx("ui_click", 0f, -5f, 0); QueueRedraw(); return true; }

            int digit = pk switch
            {
                Key.Key0 or Key.Kp0 => 0,
                Key.Key1 or Key.Kp1 => 1,
                Key.Key2 or Key.Kp2 => 2,
                Key.Key3 or Key.Kp3 => 3,
                Key.Key4 or Key.Kp4 => 4,
                Key.Key5 or Key.Kp5 => 5,
                Key.Key6 or Key.Kp6 => 6,
                Key.Key7 or Key.Kp7 => 7,
                Key.Key8 or Key.Kp8 => 8,
                Key.Key9 or Key.Kp9 => 9,
                _ => -1
            };
            if (digit >= 0 && _potQtyInputFocused)
            {
                string baseBuf = (_potQtyReplaceOnFirstDigit || _potQtyInputBuf == "0") ? "" : _potQtyInputBuf;
                _potQtyReplaceOnFirstDigit = false;
                string cand = baseBuf + digit.ToString();
                if (cand.Length > 9) cand = cand[..9];
                if (long.TryParse(cand, out long parsed))
                {
                    if (parsed > _potQtyMax)
                    {
                        _potQtyValue = _potQtyMax;
                        _potQtyInputBuf = _potQtyMax.ToString();
                        _potQtyCapFlashTicks = 50;
                        PlaySfx("forge_fail", 0f, -6f, 0);
                    }
                    else if (parsed <= 0)
                    {
                        _potQtyValue = 1;
                        _potQtyInputBuf = "1";
                    }
                    else
                    {
                        _potQtyValue = (int)parsed;
                        _potQtyInputBuf = _potQtyValue.ToString();
                    }
                }
                QueueRedraw();
                return true;
            }
            if ((pk is Key.Backspace or Key.Delete) && _potQtyInputFocused)
            {
                _potQtyReplaceOnFirstDigit = false;
                if (_potQtyInputBuf.Length > 0)
                    _potQtyInputBuf = _potQtyInputBuf[..^1];
                if (int.TryParse(_potQtyInputBuf, out int pv) && pv >= 1)
                    _potQtyValue = Math.Min(_potQtyMax, pv);
                else
                    _potQtyValue = 1;
                QueueRedraw();
                return true;
            }
            if (pk is Key.Left or Key.Down)
            {
                _potQtyValue = Math.Max(1, _potQtyValue - 1);
                _potQtyInputBuf = _potQtyValue.ToString();
                QueueRedraw();
                return true;
            }
            if (pk is Key.Right or Key.Up)
            {
                if (_potQtyValue >= _potQtyMax) { _potQtyCapFlashTicks = 40; PlaySfx("forge_fail", 0f, -6f, 0); }
                else { _potQtyValue = Math.Min(_potQtyMax, _potQtyValue + 1); _potQtyInputBuf = _potQtyValue.ToString(); }
                QueueRedraw();
                return true;
            }
            return true;
        }
        if ((_dragPotionId != null || _dragPotionPressId != null) && pk == Key.Escape)
        {
            _escPrev = true;
            CancelPotionDragOnly();
            _bagMessage = "已取消药水拖拽";
            PlaySfx("ui_click", 0f, -6f, 0);
            QueueRedraw();
            return true;
        }
        if (_potionCtxId != null && pk == Key.Escape)
        {
            _escPrev = true;
            _potionCtxId = null;
            PlaySfx("ui_click", 0f, -5f, 0);
            QueueRedraw();
            return true;
        }
        return false;
    }

    private bool HandlePotionBagMouse(InputEvent @event)
    {
        if (_mode != ScreenMode.BagModal) return false;

        // 1. Screen-space modal overlays take absolute priority
        if (_potReplaceConfirmOpen)
        {
            if (@event is InputEventMouseButton mbR && mbR.Pressed && mbR.ButtonIndex == MouseButton.Left)
            {
                _mousePos = EventMouseToCanvas(mbR);
                if (BtnPotRepOkRect.HasPoint(_mousePos)) { CommitPotionReplaceConfirm(); return true; }
                Rect2 repCloseX = GetModalRubyCloseRect(PotReplaceDialogRect);
                if (BtnPotRepCancelRect.HasPoint(_mousePos) || repCloseX.HasPoint(_mousePos) || !PotReplaceDialogRect.HasPoint(_mousePos))
                {
                    _potReplaceConfirmOpen = false;
                    PlaySfx("ui_click", 0f, -5f, 0);
                    QueueRedraw();
                    return true;
                }
            }
            return true;
        }

        if (_potQtyModalOpen)
        {
            if (@event is InputEventMouseButton mbQ && mbQ.Pressed)
            {
                _mousePos = EventMouseToCanvas(mbQ);
                if (mbQ.ButtonIndex == MouseButton.WheelUp)
                {
                    if (_potQtyValue >= _potQtyMax) _potQtyCapFlashTicks = 35;
                    else { _potQtyValue = Math.Min(_potQtyMax, _potQtyValue + 1); _potQtyInputBuf = _potQtyValue.ToString(); }
                    QueueRedraw();
                    return true;
                }
                if (mbQ.ButtonIndex == MouseButton.WheelDown)
                {
                    _potQtyValue = Math.Max(1, _potQtyValue - 1);
                    _potQtyInputBuf = _potQtyValue.ToString();
                    QueueRedraw();
                    return true;
                }
                if (mbQ.ButtonIndex == MouseButton.Left)
                {
                    if (PotQtyInputBoxRect.HasPoint(_mousePos))
                    {
                        _potQtyInputFocused = true;
                        QueueRedraw();
                        return true;
                    }
                    if (BtnPotQtyMinusRect.HasPoint(_mousePos))
                    {
                        _potQtyReplaceOnFirstDigit = false;
                        _potQtyValue = Math.Max(1, _potQtyValue - 1);
                        _potQtyInputBuf = _potQtyValue.ToString();
                        PlaySfx("ui_click", 0f, -6f, 0);
                        QueueRedraw();
                        return true;
                    }
                    if (BtnPotQtyPlusRect.HasPoint(_mousePos))
                    {
                        _potQtyReplaceOnFirstDigit = false;
                        if (_potQtyValue >= _potQtyMax)
                        {
                            _potQtyCapFlashTicks = 45;
                            PlaySfx("forge_fail", 0f, -6f, 0);
                        }
                        else
                        {
                            _potQtyValue = Math.Min(_potQtyMax, _potQtyValue + 1);
                            _potQtyInputBuf = _potQtyValue.ToString();
                            PlaySfx("ui_click", 0f, -6f, 0);
                        }
                        QueueRedraw();
                        return true;
                    }
                    if (BtnPotQtyMaxRect.HasPoint(_mousePos))
                    {
                        _potQtyReplaceOnFirstDigit = false;
                        _potQtyValue = Math.Max(1, _potQtyMax);
                        _potQtyInputBuf = _potQtyValue.ToString();
                        PlaySfx("ui_click", 0f, -5f, 0);
                        QueueRedraw();
                        return true;
                    }
                    if (BtnPotQtyOkRect.HasPoint(_mousePos))
                    {
                        if (string.IsNullOrEmpty(_potQtyInputBuf) || _potQtyValue < 1) { _potQtyValue = 1; _potQtyInputBuf = "1"; }
                        CommitPotionQuantityModal();
                        return true;
                    }
                    Rect2 qtyCloseX = GetModalRubyCloseRect(PotQtyDialogRect);
                    if (BtnPotQtyCancelRect.HasPoint(_mousePos) || qtyCloseX.HasPoint(_mousePos) || !PotQtyDialogRect.HasPoint(_mousePos))
                    {
                        _potQtyModalOpen = false;
                        PlaySfx("ui_click", 0f, -5f, 0);
                        QueueRedraw();
                        return true;
                    }
                }
            }
            return true;
        }

        // Promote pending press to visual drag only once cursor moves >= 6px in screen space
        if (@event is InputEventMouseMotion mmPot && _dragPotionPressId != null && _dragPotionId == null)
        {
            if (EventMouseToCanvas(mmPot).DistanceTo(_dragPotionStartPos) >= 6f)
            {
                _dragPotionId = _dragPotionPressId;
                _dragPotionFromBeltPlayer = _dragPotionPressBeltPlayer;
                _dragPotionFromBeltSlot = _dragPotionPressBeltSlot;
                _dragItemUuid = null;
                _ctxMenuItemUuid = null;
                _potionCtxId = null;
                QueueRedraw();
            }
        }

        // 2. Right-Click Potion Context Menu active (Screen Space)
        if (_potionCtxId != null && @event is InputEventMouseButton mbCtx && mbCtx.Pressed && mbCtx.ButtonIndex == MouseButton.Left)
        {
            _mousePos = EventMouseToCanvas(mbCtx);
            string cid = _potionCtxId;
            if (GetPotionCtxMenuRect().HasPoint(_mousePos))
            {
                if (GetPotionCtxOptionRect(0).HasPoint(_mousePos))
                {
                    OpenPotionQuantityModal(cid, targetPlayer: 0, targetSlot: -1, sellMode: false);
                    return true;
                }
                if (GetPotionCtxOptionRect(1).HasPoint(_mousePos))
                {
                    if (_world.Players.Count > 1)
                        OpenPotionQuantityModal(cid, targetPlayer: 1, targetSlot: -1, sellMode: false);
                    else
                        ShowToast("当前为单人模式，无 2P 角色", new Color("#fde047"));
                    return true;
                }
                if (GetPotionCtxOptionRect(2).HasPoint(_mousePos))
                {
                    OpenPotionQuantityModal(cid, targetPlayer: 0, targetSlot: -1, sellMode: true);
                    return true;
                }
                if (GetPotionCtxOptionRect(3).HasPoint(_mousePos))
                {
                    _potionCtxId = null;
                    PlaySfx("ui_click", 0f, -5f, 0);
                    QueueRedraw();
                    return true;
                }
            }
            _potionCtxId = null;
            QueueRedraw();
            return true;
        }

        bool otherModalOpen = _pendingSellMode != 0 || _bagUnlockConfirmOpen || _dismantleConfirmOpen || _resetModalItemUuid != null || _ctxMenuItemUuid != null;
        if (otherModalOpen) return false;

        // 3. Direct interaction with the REAL Bottom-Left 1P / Bottom-Right 2P HUD Item Belt works across ALL Bag tabs!
        if (@event is InputEventMouseButton mbHud)
        {
            _mousePos = EventMouseToCanvas(mbHud);
            int pCount = Math.Min(2, _world.Players.Count);

            // Right-click while dragging a potion -> cleanly cancel the active drag without opening menus or mutating slots!
            if (mbHud.ButtonIndex == MouseButton.Right && mbHud.Pressed && (_dragPotionId != null || _dragPotionPressId != null))
            {
                CancelPotionDragOnly();
                _bagMessage = "已取消药水拖拽";
                PlaySfx("ui_click", 0f, -6f, 0);
                QueueRedraw();
                return true;
            }

            // Right-click occupied HUD item belt slot -> immediately return stack to SharedPotionBag
            if (mbHud.ButtonIndex == MouseButton.Right && mbHud.Pressed)
            {
                for (int pi = 0; pi < pCount; pi++)
                {
                    for (int si = 0; si < PlayerEntity.MaxItemBeltSlots; si++)
                    {
                        if (GetHudDualItemSlotRect(pi, si).HasPoint(_mousePos))
                        {
                            if (!_world.Players[pi].ItemBelt[si].IsEmpty)
                            {
                                var ret = _world.ReturnBeltSlotToBag(pi, si);
                                _bagMessage = ret.Message;
                                ShowToast(ret.Message, new Color("#fde047"));
                                MarkAutoSaveDirty();
                                PlaySfx("ui_click", 0f, -4f, 0);
                                QueueRedraw();
                            }
                            return true;
                        }
                    }
                }
            }

            // Left-press occupied HUD item belt slot -> arm reverse-drag back up to Bag 6x6 tray
            if (mbHud.ButtonIndex == MouseButton.Left && mbHud.Pressed)
            {
                for (int pi = 0; pi < pCount; pi++)
                {
                    for (int si = 0; si < PlayerEntity.MaxItemBeltSlots; si++)
                    {
                        if (GetHudDualItemSlotRect(pi, si).HasPoint(_mousePos) && !_world.Players[pi].ItemBelt[si].IsEmpty)
                        {
                            _dragPotionPressId = _world.Players[pi].ItemBelt[si].PotionId;
                            _dragPotionPressBeltPlayer = pi;
                            _dragPotionPressBeltSlot = si;
                            _dragPotionStartPos = _mousePos;
                            _dragItemUuid = null;
                            PlaySfx("ui_click", 0f, -5f, 0);
                            QueueRedraw();
                            return true;
                        }
                    }
                }
            }

            // Left-release while any potion drag is active (forward or reverse)
            if (mbHud.ButtonIndex == MouseButton.Left && !mbHud.Pressed && (_dragPotionId != null || _dragPotionPressId != null))
            {
                bool wasActualDrag = _dragPotionId != null;
                string? draggedId = _dragPotionId;
                int fromPi = _dragPotionFromBeltPlayer;
                int fromSi = _dragPotionFromBeltSlot;
                CancelPotionDragOnly();

                if (!wasActualDrag || string.IsNullOrEmpty(draggedId))
                {
                    QueueRedraw();
                    return true;
                }

                if (fromPi >= 0)
                {
                    int toPi = TryGetValidPotionDropTargetPlayer(_mousePos, out int toSi);
                    if (toPi >= 0)
                    {
                        int resolvedToSi = toSi >= 0 ? toSi : GetNearestHudItemSlotIndex(toPi, _mousePos);
                        if (!(toPi == fromPi && resolvedToSi == fromSi))
                        {
                            var mv = _world.MoveOrSwapBeltSlots(fromPi, fromSi, toPi, resolvedToSi);
                            _bagMessage = mv.Message;
                            if (mv.Ok)
                            {
                                ShowToast(mv.Message, new Color("#86efac"));
                                MarkAutoSaveDirty();
                                PlaySfx("pickup_loot", 0f, -5f, 0);
                            }
                        }
                        QueueRedraw();
                        return true;
                    }
                    if (IsValidBeltUnloadToBagScreenPos(_mousePos))
                    {
                        var ret = _world.ReturnBeltSlotToBag(fromPi, fromSi);
                        _bagMessage = ret.Message;
                        ShowToast(ret.Message, new Color("#fde047"));
                        MarkAutoSaveDirty();
                        PlaySfx("pickup_loot", 0f, -5f, 0);
                    }
                    else
                    {
                        _bagMessage = "未拖入其他物品格或右侧背包，已保留原位";
                    }
                    QueueRedraw();
                    return true;
                }

                // Forward drag from Bag 药水 6x6 Grid -> ONLY valid on real bottom 1P / 2P HUD Item Belt!
                int dropPi = TryGetValidPotionDropTargetPlayer(_mousePos, out int hovSlot);
                if (dropPi >= 0)
                {
                    OpenPotionQuantityModal(draggedId, targetPlayer: dropPi, targetSlot: hovSlot, sellMode: false);
                    return true;
                }

                _bagMessage = "未拖入下方角色物品栏，拖拽已取消";
                PlaySfx("ui_click", 0f, -7f, 0);
                QueueRedraw();
                return true;
            }
        }

        // 4. Bag-Local Bookmark Tab Clicks ([药水] [晶石] [宝石]) tested via ScreenToBag(_mousePos)
        if (@event is InputEventMouseButton mbTab && mbTab.Pressed && mbTab.ButtonIndex == MouseButton.Left)
        {
            _mousePos = EventMouseToCanvas(mbTab);
            Vector2 bagMp = ScreenToBag(_mousePos);
            if (BtnBagTabPotionRect.HasPoint(bagMp))
            {
                _bagTab = 2;
                _bagPotionPage = 0;
                _sellSelectMode = false;
                _sellSelectedUuids.Clear();
                _bagDismantleMode = false;
                _bagDismantleSelected.Clear();
                _dragItemUuid = null; _dragFromPaperDollPlayer = -1; ResetPotionTransientState();
                _bagMessage = "药水背包：直接拖拽药水至屏幕下方 1P/2P 物品栏，或右键分配/出售";
                PlaySfx("ui_click", 0f, -5f, 0);
                QueueRedraw();
                return true;
            }
            if (BtnBagTabCrystalNewRect.HasPoint(bagMp))
            {
                _bagTab = 1;
                _bagMatSubTab = 0;
                _sellSelectMode = false;
                _sellSelectedUuids.Clear();
                _bagDismantleMode = false;
                _bagDismantleSelected.Clear();
                _dragItemUuid = null; _dragFromPaperDollPlayer = -1; ResetPotionTransientState();
                _bagMessage = "强化晶石与幸运宝石：点击查看各阶晶石掉落途径";
                PlaySfx("ui_click", 0f, -5f, 0);
                QueueRedraw();
                return true;
            }
            if (BtnBagTabGemNewRect.HasPoint(bagMp))
            {
                _bagTab = 1;
                _bagMatSubTab = 1;
                _sellSelectMode = false;
                _sellSelectedUuids.Clear();
                _bagDismantleMode = false;
                _bagDismantleSelected.Clear();
                _dragItemUuid = null; _dragFromPaperDollPlayer = -1; ResetPotionTransientState();
                _bagMessage = "属性镶嵌宝石库：8类独立造型宝石，可前往铁匠铺镶嵌";
                PlaySfx("ui_click", 0f, -5f, 0);
                QueueRedraw();
                return true;
            }
        }

        if (_bagTab != 2) return false;

        // 5. Inside _bagTab == 2 (6x6 Potion Grid Table): Pagination, Right-Click Context Menu & Left-Press Drag Start
        if (@event is InputEventMouseButton mbP && mbP.Pressed)
        {
            _mousePos = EventMouseToCanvas(mbP);
            Vector2 bagMp = ScreenToBag(_mousePos);
            RebuildOwnedPotionIdsList();
            int totalPages = Math.Max(1, (_tmpOwnedPotionIds.Count + SimulationWorld.BagPageSize - 1) / SimulationWorld.BagPageSize);
            _bagPotionPage = Math.Clamp(_bagPotionPage, 0, totalPages - 1);
            int pageStart = _bagPotionPage * SimulationWorld.BagPageSize;

            if (mbP.ButtonIndex == MouseButton.Left)
            {
                if (BtnBagPagePrevRect.HasPoint(bagMp) && _bagPotionPage > 0)
                {
                    _bagPotionPage--;
                    PlaySfx("ui_click", 0f, -5f, 0);
                    QueueRedraw();
                    return true;
                }
                if (BtnBagPageNextRect.HasPoint(bagMp) && _bagPotionPage < totalPages - 1)
                {
                    _bagPotionPage++;
                    PlaySfx("ui_click", 0f, -5f, 0);
                    QueueRedraw();
                    return true;
                }

                for (int i = 0; i < SimulationWorld.BagPageSize; i++)
                {
                    if (!GetBagCellRect(i).HasPoint(bagMp)) continue;
                    int gIdx = pageStart + i;
                    if (gIdx < _tmpOwnedPotionIds.Count)
                    {
                        string pid = _tmpOwnedPotionIds[gIdx];
                        _bagSelectedPotionId = pid;
                        var pSpec = PotionCatalog.Get(pid);
                        int pCnt = _world.GetSharedPotionCount(pid);
                        if (mbP.DoubleClick)
                        {
                            CancelPotionDragOnly();
                            int targetPi = Math.Clamp(_bagViewPlayer, 0, Math.Max(0, _world.Players.Count - 1));
                            OpenPotionQuantityModal(pid, targetPlayer: targetPi, targetSlot: -1, sellMode: false);
                            return true;
                        }
                        _dragPotionPressId = pid;
                        _dragPotionPressBeltPlayer = -1;
                        _dragPotionPressBeltSlot = -1;
                        _dragPotionStartPos = _mousePos;
                        _dragItemUuid = null;
                        _bagMessage = $"已选中【{pSpec?.Name ?? pid} ×{pCnt}】：拖拽至下方物品栏、双击快捷装入，或右键分配/出售";
                        PlaySfx("ui_click", 0f, -5f, 0);
                    }
                    else
                    {
                        CancelPotionDragOnly();
                        _bagMessage = "空药水槽位：可在关卡击败怪物掉落或前往神兵商店[秘药]页补充";
                        PlaySfx("ui_click", 0f, -6f, 0);
                    }
                    QueueRedraw();
                    return true;
                }
            }
            else if (mbP.ButtonIndex == MouseButton.Right)
            {
                for (int i = 0; i < SimulationWorld.BagPageSize; i++)
                {
                    if (!GetBagCellRect(i).HasPoint(bagMp)) continue;
                    int gIdx = pageStart + i;
                    if (gIdx < _tmpOwnedPotionIds.Count)
                    {
                        string pid = _tmpOwnedPotionIds[gIdx];
                        _bagSelectedPotionId = pid;
                        _potionCtxId = pid;
                        _potionCtxPos = new Vector2(Math.Clamp(_mousePos.X + 6f, 36f, 1072f), Math.Clamp(_mousePos.Y + 4f, 48f, 520f));
                        PlaySfx("ui_click", 0f, -5f, 0);
                        QueueRedraw();
                        return true;
                    }
                    break;
                }
                _potionCtxId = null;
                QueueRedraw();
                return true;
            }
        }
        return false;
    }

    // ─── Top-Left 1P / 2P HUD Active 30s Potion Buff Countdown Chips ───
    private float DrawHudActivePotionBuffChips(PlayerEntity p, float startX, float topY, float sc)
    {
        float cx = startX;
        void DrawChip(string potId, string tag, int ticks, Color accent, bool forceNoWarn = false)
        {
            bool warn = forceNoWarn ? false : (ticks <= 180);
            float blink = warn ? (0.55f + 0.45f * MathF.Abs(MathF.Sin(Time.GetTicksMsec() * 0.012f))) : 1f;
            int secLeft = Math.Max(1, (int)MathF.Ceiling(ticks / 60f));
            string label = $"{tag} {secLeft}s";
            int fontSz = sc < 0.95f ? 8 : 9;
            float txtW = _font != null ? _font.GetStringSize(label, HorizontalAlignment.Left, -1, fontSz).X : label.Length * 6.5f;
            float w = MathF.Max(60f * sc, 18f * sc + txtW + 5f * sc);
            float h = 16f * sc;
            Rect2 r = new(cx, topY, w, h);
            DrawChamferedPlaque(r, 3.5f, new Color(0.11f, 0.06f, 0.03f, 0.88f * blink));
            DrawChamferedOutline(r, 3.5f, new Color(accent.R, accent.G, accent.B, 0.88f * blink), 1.1f);
            Texture2D? icon = GetPotionTexture(potId);
            if (icon != null)
                DrawTextureRect(icon, new Rect2(r.Position.X + 2f * sc, r.Position.Y + 1f * sc, 14f * sc, 14f * sc), false, new Color(1f, 1f, 1f, blink));
            DrawStringShadow(new Vector2(r.Position.X + 16.5f * sc, r.Position.Y + 11.8f * sc), label,
                fontSz, new Color(accent.R, accent.G, accent.B, blink), HorizontalAlignment.Left, w - 18f * sc);
            cx += w + 4f * sc;
        }

        if (p.BuffPowerTicks > 0)
            DrawChip($"atk_{Math.Clamp(p.BuffPowerTier, 1, 3)}", $"+{(int)MathF.Round(p.BuffPowerPct * 100f)}%", p.BuffPowerTicks, new Color("#fde047"));
        if (p.TigerVampTicks > 0 || p.BuffVampTicks > 0)
        {
            int liveVampPct = (int)MathF.Round(p.GetActiveOmnivampPct() * 100f);
            int showTicks = p.TigerVampTicks > 0 ? p.TigerVampTicks : p.BuffVampTicks;
            int iconTier = p.BuffVampTicks > 0 ? Math.Clamp(p.BuffVampTier, 1, 3) : 2;
            bool hasLongUnderlyingPotion = p.TigerVampTicks > 0 && p.BuffVampTicks > 180;
            Color chipCol = (p.TigerVampTicks > 0 && p.BuffVampTicks > 0) ? new Color("#fb7185") : new Color("#fda4af");
            DrawChip($"vamp_{iconTier}", $"吸{liveVampPct}%", showTicks, chipCol, hasLongUnderlyingPotion);
        }
        if (p.BuffSpeedTicks > 0)
            DrawChip($"spd_{Math.Clamp(p.BuffSpeedTier, 1, 3)}", $"+{(int)MathF.Round(p.BuffSpeedPct * 100f)}%", p.BuffSpeedTicks, new Color("#6ee7b7"));

        return cx;
    }

    // ─── Restrained 2011 Adventure King Subtle 30s Potion Body Auras (Hollow Center, Airy & Readable on Bright Maps & Bag Archway, Zero Face Obstruction!) ───
        private void DrawCenteredTexLocal(Texture2D tex, Vector2 center, float w, float h, Color col, bool flipH = false)
    {
        float x = center.X - w * 0.5f;
        DrawTextureRect(tex, new Rect2(x, center.Y - h * 0.5f, flipH ? -w : w, h), false, col);
    }

    /// <summary>
    /// Builds & caches a true 5-frame feathered crimson silhouette aura sheet directly from the equipped hero sheet's alpha mask!
    /// Guarantees 100% form-hugging「身上淡淡红光」around hair, helmet, cape, armor & boots with zero circles or detached shapes.
    /// </summary>
    private const int RedAuraPadY = 18; // Top & bottom vertical blur margin prevents plume/sole halo clipping!

    private void PrewarmBaseHeroRedBodyAuras()
    {
        GetHeroRedSilhouetteAuraSheet(_sheetSwordsman);
        GetHeroRedSilhouetteAuraSheet(_sheetMage);
        GetHeroRedSilhouetteAuraSheet(_sheetArcher);
        GetHeroRedSilhouetteAuraSheet(_sheetSwordsmanLoco);
        GetHeroRedSilhouetteAuraSheet(_sheetMageLoco);
        GetHeroRedSilhouetteAuraSheet(_sheetArcherLoco);
    }

    private Texture2D? GetHeroRedSilhouetteAuraSheet(Texture2D? heroSheet)
    {
        if (heroSheet == null) return null;
        ulong key = heroSheet.GetInstanceId();
        if (_redBodyAuraCache.TryGetValue(key, out var cached)) return cached;
        if (_redBodyAuraCache.Count >= 48)
        {
            // Evict single oldest entry instead of Clear() so swapping gear mid-combat never triggers a rebuild storm
            ulong evictKey = 0;
            foreach (var k in _redBodyAuraCache.Keys) { evictKey = k; break; }
            if (evictKey != 0) _redBodyAuraCache.Remove(evictKey);
        }

        Image? srcImg = heroSheet.GetImage();
        if (srcImg == null) return null;
        if (srcImg.GetFormat() != Image.Format.Rgba8)
        {
            srcImg = (Image)srcImg.Duplicate();
            srcImg.Convert(Image.Format.Rgba8);
        }
        int w = srcImg.GetWidth();
        int srcH = srcImg.GetHeight();
        int h = srcH + RedAuraPadY * 2;
        int totalPx = w * h;
        int frames = Math.Max(1, w / Math.Max(1, srcH));
        int fw = w / frames;
        byte[] src = srcImg.GetData();

        // Fast integer sliding-window 2D separable blur (replaces 4-pass float box blur -> ~4x faster & 60% less GC allocation)
        ushort[] aOrig = new ushort[totalPx];
        for (int sy = 0; sy < srcH; sy++)
        {
            int dstRow = (sy + RedAuraPadY) * w;
            int srcRow = sy * w;
            for (int x = 0; x < w; x++)
                aOrig[dstRow + x] = src[(srcRow + x) * 4 + 3];
        }

        int[] tmpBuf = new int[totalPx];
        void BlurFramesInt(ushort[] input, ushort[] output, int rad)
        {
            int kernel = rad * 2 + 1;
            int area = kernel * kernel;
            for (int f = 0; f < frames; f++)
            {
                int x0 = f * fw;
                int x1 = x0 + fw - 1;
                for (int y = 0; y < h; y++)
                {
                    int row = y * w;
                    int sum = 0;
                    for (int k = -rad; k <= rad; k++)
                        sum += input[row + Math.Clamp(x0 + k, x0, x1)];
                    tmpBuf[row + x0] = sum;
                    for (int x = x0 + 1; x <= x1; x++)
                    {
                        sum += input[row + Math.Min(x + rad, x1)] - input[row + Math.Max(x - rad - 1, x0)];
                        tmpBuf[row + x] = sum;
                    }
                }
                for (int x = x0; x <= x1; x++)
                {
                    int sum = 0;
                    for (int k = -rad; k <= rad; k++)
                        sum += tmpBuf[Math.Clamp(k, 0, h - 1) * w + x];
                    output[x] = (ushort)(sum / area);
                    for (int y = 1; y < h; y++)
                    {
                        sum += tmpBuf[Math.Min(y + rad, h - 1) * w + x] - tmpBuf[Math.Max(y - rad - 1, 0) * w + x];
                        output[y * w + x] = (ushort)(sum / area);
                    }
                }
            }
        }

        ushort[] wide = new ushort[totalPx];
        ushort[] rim  = new ushort[totalPx];
        BlurFramesInt(aOrig, wide, 11);
        BlurFramesInt(aOrig, rim, 4);

        byte[] outBytes = new byte[totalPx * 4];
        for (int i = 0; i < totalPx; i++)
        {
            if (wide[i] == 0 && rim[i] == 0) continue;
            float inside = aOrig[i] * (1f / 255f);
            float outerHalo = Math.Min(1f, wide[i] * (1.75f / 255f));
            float innerRim  = Math.Min(1f, rim[i]  * (1.40f / 255f));
            float auraA = Math.Min(1f, outerHalo * 0.62f + innerRim * 0.44f);
            if (inside > 0.5f) auraA *= 0.45f;
            if (auraA <= 0.008f) continue;

            int o = i * 4;
            outBytes[o]     = 255;
            outBytes[o + 1] = (byte)Math.Clamp((int)(34f + innerRim * 58f), 0, 255);
            outBytes[o + 2] = (byte)Math.Clamp((int)(46f + innerRim * 52f), 0, 255);
            outBytes[o + 3] = (byte)Math.Clamp((int)(auraA * 255f), 0, 255);
        }

        var auraImg = Image.CreateFromData(w, h, false, Image.Format.Rgba8, outBytes);
        var tex = ImageTexture.CreateFromImage(auraImg);
        _redBodyAuraCache[key] = tex;
        return tex;
    }

    private void DrawHeroPotionRedBodyAuraLocal(PlayerEntity p, Texture2D? heroSheet, int frameIdx, float drawW, float drawH, float sec, bool isOverlayPass)
    {
        if (p.BuffPowerTicks <= 0 || heroSheet == null) return;
        Texture2D? auraSheet = GetHeroRedSilhouetteAuraSheet(heroSheet);
        if (auraSheet == null) return;

        int tier = Math.Clamp(p.BuffPowerTier, 1, 3);
        float tierMul = 0.76f + 0.11f * tier;
        float warn = p.BuffPowerTicks <= 180 ? (0.46f + 0.54f * MathF.Abs(MathF.Sin(sec * 10f))) : 1f;
        float breathe = 0.90f + 0.10f * MathF.Sin(sec * 3.4f);
        int nFrames = Math.Max(1, (int)MathF.Round(heroSheet.GetWidth() / MathF.Max(1f, heroSheet.GetHeight())));
        float cellW = auraSheet.GetWidth() / (float)nFrames;
        float cellH = auraSheet.GetHeight(); // 292f (256 + 36)
        Rect2 src = new(Math.Clamp(frameIdx, 0, nFrames - 1) * cellW, 0f, cellW, cellH);
        float padScaleY = (RedAuraPadY / 256f) * drawH;

        if (!isOverlayPass)
        {
            float padX = drawW * (0.025f + 0.005f * tier);
            Rect2 dst = new(-drawW * 0.5f - padX, -drawH - padScaleY, drawW + padX * 2f, drawH + padScaleY * 2f);
            DrawTextureRectRegion(auraSheet, dst, src, new Color(1.0f, 0.92f, 0.92f, Math.Clamp(0.76f * tierMul * breathe * warn, 0f, 0.96f)));
        }
        else
        {
            Rect2 dst = new(-drawW * 0.5f, -drawH - padScaleY, drawW, drawH + padScaleY * 2f);
            DrawTextureRectRegion(auraSheet, dst, src, new Color(1.0f, 0.30f, 0.36f, Math.Clamp(0.22f * tierMul * breathe * warn, 0f, 0.34f)));
        }
    }

    private void DrawHeroPotionRedEyesLocal(PlayerEntity p, int frameIdx, float drawW, float drawH, float sec, int renderFrameIdx = -1, int sheetTotalFrames = 5)
    {
        if (p.BuffVampTicks <= 0 && p.TigerVampTicks <= 0 && !(p.IsPetFused && p.FusionPetLineId == "flame_tiger")) return;
        if (p.IsFusionArmorVisible && p.Class == PlayerClass.Swordsman) return; // Closed-visor Dragon/Tiger knight helmets already have painted luminous visor eyes
        int effFrame = renderFrameIdx >= 0 ? renderFrameIdx : frameIdx;
        // Exact measured pupil pixel centers (lx, ly, rx, ry; rx < 0 means 1-eye side-profile pose!) in 256x256 frame space:
        (float lx, float ly, float rx, float ry) = p.Class == PlayerClass.Mage
            ? (Math.Clamp(frameIdx, 0, 4) switch
            {
                1 => (132.5f, 107.0f, 157.4f, 107.6f),
                2 => (131.7f, 108.0f, 158.0f, 108.4f),
                3 => (132.2f, 107.6f, 158.2f, 108.6f),
                4 => (136.9f, 110.5f, 161.4f, 112.0f),
                _ => (128.0f, 106.0f, 152.8f, 106.1f)
            })
            : (p.Class == PlayerClass.Archer
                ? (sheetTotalFrames == 1
                    ? (138.0f, 80.5f, -1f, -1f)
                    : (p.IsFusionArmorVisible && p.FusionPetLineId == "frost_dragon"
                        ? (Math.Clamp(effFrame, 0, 5) switch
                        {
                            1 => (141.0f, 93.0f, -1f, -1f),
                            2 => (148.5f, 95.5f, -1f, -1f),
                            3 => (126.5f, 93.5f, 151.0f, 92.0f),
                            4 => (141.0f, 94.5f, -1f, -1f),
                            5 => (132.5f, 89.5f, 154.0f, 90.0f),
                            _ => (139.0f, 92.5f, -1f, -1f)
                        })
                        : (p.IsFusionArmorVisible && p.FusionPetLineId == "flame_tiger"
                            ? (Math.Clamp(effFrame, 0, 5) switch
                            {
                                1 => (142.0f, 87.5f, -1f, -1f),
                                2 => (149.5f, 89.5f, -1f, -1f),
                                3 => (129.0f, 86.5f, 151.5f, 87.5f),
                                4 => (139.5f, 90.5f, -1f, -1f),
                                5 => (140.0f, 83.0f, -1f, -1f),
                                _ => (140.0f, 87.5f, -1f, -1f)
                            })
                            : (sheetTotalFrames == 12
                                ? (145.5f, 86.5f, -1f, -1f)
                                : (Math.Clamp(effFrame, 0, 4) switch
                                {
                                    1 => (141.0f, 83.0f, -1f, -1f),
                                    2 => (149.5f, 88.5f, -1f, -1f),
                                    3 => (122.0f, 86.0f, 148.5f, 87.0f),
                                    4 => (149.0f, 88.5f, -1f, -1f),
                                    _ => (137.0f, 83.0f, -1f, -1f)
                                })))))
                : (Math.Clamp(frameIdx, 0, 4) switch
                {
                    1 => (145.6f, 85.1f, 168.6f, 85.7f),
                    2 => (147.0f, 86.4f, 170.1f, 87.3f),
                    3 => (145.7f, 93.5f, 168.5f, 97.0f),
                    4 => (145.3f, 96.1f, 168.6f, 97.7f),
                    _ => (140.2f, 83.1f, 164.1f, 83.4f)
                }));

        int vTier = (p.TigerVampTicks > 0 && p.BuffVampTicks > 0) ? 3 : (p.TigerVampTicks > 0 ? 2 : Math.Clamp(p.BuffVampTier, 1, 3));
        float vTierMul = 0.80f + 0.10f * vTier; // Tier 1=0.90x, Tier 2=1.00x, Tier 3=1.10x
        int activeVampTicks = Math.Max(p.BuffVampTicks, p.TigerVampTicks);
        float warn = activeVampTicks <= 60 ? (0.46f + 0.54f * MathF.Abs(MathF.Sin(sec * 10.5f))) : 1f;
        float pulse = p.BuffVampPulseTicks > 0 ? (p.BuffVampPulseTicks / 16f) : 0f;
        float gleam = (0.88f + 0.12f * MathF.Sin(sec * 6.2f) + pulse * 0.28f) * vTierMul;

        Vector2 eyeL = new(((lx - 128f) / 256f) * drawW, ((ly - 256f) / 256f) * drawH);
        Vector2 eyeR = new(((rx - 128f) / 256f) * drawW, ((ry - 256f) / 256f) * drawH);
        bool moving = MathF.Abs(p.Vel.X) > 0.35f || !p.OnGround;

        void DrawGlowingCrimsonEye(Vector2 ep, bool isFrontEye)
        {
            float sc = isFrontEye ? 0.90f : 1.02f;
            if (_texSoftRadialGlow != null)
            {
                // Tight iris-confined crimson glow (stays strictly inside eye iris, never bleeds onto cheeks!)
                float outerSz = drawW * 0.056f * sc * (1f + pulse * 0.18f);
                DrawCenteredTexLocal(_texSoftRadialGlow, ep, outerSz, outerSz * 0.92f,
                    new Color(0.96f, 0.06f, 0.14f, Math.Clamp(0.74f * gleam * warn, 0f, 0.96f)));

                // Vivid burning ruby iris core
                float irisSz = drawW * 0.036f * sc;
                DrawCenteredTexLocal(_texSoftRadialGlow, ep, irisSz, irisSz * 1.05f,
                    new Color(1.0f, 0.18f, 0.24f, Math.Clamp(0.95f * warn, 0f, 1f)));

                // Delicate trailing scarlet eye-ray when sprinting/attacking or on lifesteal hit!
                if (moving || pulse > 0.05f)
                {
                    float trailLen = drawW * (0.082f + pulse * 0.045f) * sc;
                    Vector2 trailPos = ep + new Vector2(-trailLen * 0.52f, -drawH * 0.003f);
                    DrawCenteredTexLocal(_texSoftRadialGlow, trailPos, trailLen, drawH * 0.016f * sc,
                        new Color(1.0f, 0.12f, 0.20f, Math.Clamp((0.46f + pulse * 0.26f) * warn, 0f, 0.88f)));
                }
            }
            if (_texStarSpark != null)
            {
                // Razor-sharp horizontal crimson eye-glint flare + tiny hot rose-white pupil pinpoint
                float flareW = drawW * (0.108f + pulse * 0.032f) * sc;
                float flareH = drawH * (0.025f + pulse * 0.008f) * sc;
                DrawCenteredTexLocal(_texStarSpark, ep, flareW, flareH,
                    new Color(1.0f, 0.14f, 0.22f, Math.Clamp(0.84f * gleam * warn, 0f, 1f)));
                DrawCenteredTexLocal(_texStarSpark, ep, drawW * 0.024f * sc, drawH * 0.022f * sc,
                    new Color(1.0f, 0.88f, 0.90f, Math.Clamp(0.95f * warn, 0f, 1f)));
            }
        }

        DrawGlowingCrimsonEye(eyeL, isFrontEye: rx < 0f);
        if (rx > 0f)
            DrawGlowingCrimsonEye(eyeR, isFrontEye: true);
    }

    /// <summary>
    /// 3. 疾风药水 (MoveSpeedBuff) = 脚底有个风团 (Back half of hand-painted 2-frame swirling wind cloud drawn BEHIND boots).
    /// </summary>
    private void DrawHeroPotionBuffUnderlay(PlayerEntity p, float cx, float footY, int dir, bool running, float sec, float vfxScale = 1f, bool forceWindStreamers = false)
    {
        if (p.BuffSpeedTicks <= 0) return;
        int sTier = Math.Clamp(p.BuffSpeedTier, 1, 3);
        float fps = 8.0f + sTier * 1.4f;
        Texture2D? puff = (((int)(sec * fps)) % 2 == 0) ? (_vfxPotWindPuff1 ?? _vfxPotWindPuff2) : (_vfxPotWindPuff2 ?? _vfxPotWindPuff1);
        if (puff == null) return;

        float s = vfxScale * (0.86f + 0.07f * sTier);
        float warn = p.BuffSpeedTicks <= 180 ? (0.46f + 0.54f * MathF.Abs(MathF.Sin(sec * 11f))) : 1f;
        float bob = 0.97f + 0.04f * MathF.Sin(sec * 8f);
        bool fastRun = !forceWindStreamers && (running || MathF.Abs(p.Vel.X) > 1.5f);
        float pw = 53f * s * bob * (fastRun ? 1.08f : 1.0f);
        float ph = 24.5f * s * bob;
        float centerShift = fastRun ? (-dir * 2.2f * s) : 0f;
        float tw = puff.GetWidth();
        float th = puff.GetHeight();
        float splitSrcY = MathF.Round(th * 0.54f);
        float splitFrac = splitSrcY / th;
        bool flip = dir < 0;
        float wx = cx + centerShift;
        float dstX = wx - pw * 0.5f;
        float dstY = footY - ph * 0.72f;

        DrawTextureRectRegion(puff,
            new Rect2(dstX, dstY, flip ? -pw : pw, ph * splitFrac + 0.4f),
            new Rect2(0f, 0f, tw, splitSrcY),
            new Color(1.0f, 1.0f, 1.0f, 0.84f * warn));
    }

    /// <summary>
    /// Front half of 疾风药水 脚底风团 (curling gently IN FRONT of ankles) + brief 0.4s drink bloom.
    /// </summary>
    private void DrawHeroPotionBuffWisps(PlayerEntity p, float cx, float footY, int dir, float sec, float vfxScale = 1f)
    {
        float s = vfxScale;

        // Brief 0.4s subtle drink bloom
        if (p.PotionDrinkAuraTicks > 0 && _vfxPotDrinkBloom != null)
        {
            float prog = 1f - (p.PotionDrinkAuraTicks / 24f);
            float fade = (1f - prog) * 0.48f;
            Color dc = (PotionCategory)p.PotionDrinkAuraKind switch
            {
                PotionCategory.DualPowerBuff => new Color(1.0f, 0.44f, 0.48f, fade),
                PotionCategory.OmnivampBuff  => new Color(1.0f, 0.28f, 0.36f, fade),
                _                            => new Color(0.76f, 1.0f, 0.96f, fade)
            };
            DrawCenteredTexLocal(_vfxPotDrinkBloom, new Vector2(cx, footY - (22f + prog * 16f) * s), (56f + prog * 8f) * s, (44f + prog * 6f) * s, dc);
        }

        // Front half of 疾风药水 脚底风团 wrapping naturally in front of the hero's boots!
        if (p.BuffSpeedTicks > 0)
        {
            int sTier = Math.Clamp(p.BuffSpeedTier, 1, 3);
            float fps = 8.0f + sTier * 1.4f;
            Texture2D? puff = (((int)(sec * fps)) % 2 == 0) ? (_vfxPotWindPuff1 ?? _vfxPotWindPuff2) : (_vfxPotWindPuff2 ?? _vfxPotWindPuff1);
            if (puff != null)
            {
                float st = s * (0.86f + 0.07f * sTier);
                float warn = p.BuffSpeedTicks <= 180 ? (0.46f + 0.54f * MathF.Abs(MathF.Sin(sec * 11f))) : 1f;
                float bob = 0.97f + 0.04f * MathF.Sin(sec * 8f);
                bool fastRun = vfxScale <= 1.05f && MathF.Abs(p.Vel.X) > 1.5f;
                float pw = 53f * st * bob * (fastRun ? 1.08f : 1.0f);
                float ph = 24.5f * st * bob;
                float centerShift = fastRun ? (-dir * 2.2f * st) : 0f;
                float tw = puff.GetWidth();
                float th = puff.GetHeight();
                float splitSrcY = MathF.Round(th * 0.54f);
                float splitFrac = splitSrcY / th;
                bool flip = dir < 0;
                float wx = cx + centerShift;
                float dstX = wx - pw * 0.5f;
                float dstY = footY - ph * 0.72f + ph * splitFrac;

                DrawTextureRectRegion(puff,
                    new Rect2(dstX, dstY, flip ? -pw : pw, ph * (1f - splitFrac)),
                    new Rect2(0f, splitSrcY, tw, th - splitSrcY),
                    new Color(1.0f, 1.0f, 1.0f, 0.76f * warn));
            }
        }
    }
}
