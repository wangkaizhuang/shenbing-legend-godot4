using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using ShenbingLegend.Core.Simulation;

namespace ShenbingLegend.Presentation.Godot;

public partial class MainGame
{
    // ─── New Equipment & Game-Art UI Textures ──────────────────────────────────
    private Texture2D? _texWpDualBlades;
    private Texture2D? _texWpDagger;
    private Texture2D? _texWpAxe;
    private Texture2D? _texWpOrbFocus;
    private Texture2D? _texWpScythe;
    private Texture2D? _texWpBanner;
    private Texture2D? _texHelmetGreen;
    private Image? _pdHelmetGreenImg;
    private Texture2D? _eqNecklace;
    private Texture2D? _eqTalisman;
    private Texture2D? _eqHelmetCloth;
    private Texture2D? _eqArmorCloth;
    private Texture2D? _eqArmorLight;
    private Texture2D? _eqBootsCloth;
    private Texture2D? _vfxGodHolyWave, _vfxGodShadowRend, _vfxGodStarBurst, _vfxGodEclipseSiph, _vfxGodDragonFlame, _vfxGodPhoenixNova;
    private Texture2D? _vfxPfxGroundSlam, _vfxPfxQuake, _vfxPfxPoisonCloud, _vfxPfxMeteor, _vfxPfxBoulderRock;
    private Texture2D? _vfxPfxVoidOrb, _vfxPfxIceCrystal, _vfxPfxFireball, _vfxPfxShadowDisc, _vfxPfxArrow;
    private Texture2D? _vfxPfxResurrection, _vfxPfxCollectBurst, _vfxPfxHitSpark, _vfxPfxPoof;
    private Texture2D? _texWpDragonStaff, _vfxDragonHeadRush;
    private Texture2D? _iconHudShop, _iconHudMap, _iconHudKeys, _iconHudSave;
    private Texture2D? _texUiShopPanel;
    private Texture2D? _texUiSlotCell;
    private Texture2D? _texUiTooltipFrame;
    private Texture2D? _texUiContextMenu;
    private Texture2D? _texUiBtnGold, _texUiBtnDark, _texUiBtnCrimson, _texUiBtnDisabled;
    private Texture2D? _texUiParchmentCard, _texUiDarkWoodPlaque;
    private Texture2D? _texUiMinimapScroll, _texUiSettingsMedallion, _texUiRibbonBanner, _texUiBarGloss;
    private Texture2D? _texSoftRadialGlow;
    private Texture2D? _texStarSpark;
    private Texture2D? _texSoftSlashArc;
    private Texture2D? _texPoisonMistPuff;
    private Texture2D? _texBoulderRock;
    private ScreenMode _shopReturnMode = ScreenMode.Playing;
    private (int Chapter, int Tab, int Filter) _cachedShopOffersKey = (-1, -1, -1);
    private readonly List<ShopOffer> _cachedShopOffers = new();
    private readonly List<ItemInstance> _tmpGodWeapons = new();

    // ─── Unified Equipment & God-Weapon Shop State ─────────────────────────────
    private int _shopTab = 0; // 0 = 基础军备, 1 = 套装进阶, 2 = 神兵秘库
    private int _shopClassFilter = 0; // 0 = 全部, 1 = 剑士, 2 = 法师, 3 = 通用
    private int _shopPage = 0;
    private int _shopGodPage = 0;
    private int _shopBuyerPlayer = 0;
    private int _shopPreviewChapter = -1;
    private readonly Dictionary<string, ItemInstance> _shopOfferPreviewCache = new();
    private string? _shopSelectedGodUuid = null;
    private string _shopMessage = "悬停商品卡可预览属性与穿戴对比";
    private bool _shopDupPickerOpen = false;
    private readonly List<ItemInstance> _shopDupCandidates = new();

    // ─── Bag Dismantle Mode & Confirmation State ───────────────────────────────
    private bool _bagDismantleMode = false;
    private readonly HashSet<string> _bagDismantleSelected = new();
    private bool _dismantleConfirmOpen = false;
    private string _dismantleConfirmSummary = "";
    private static readonly Rect2 BtnBagDismantleToggleRect = new(1000f, 600f, 74f, 28f);

    // ─── Shop Modal Layout Rects (Aligned Pixel-Perfect inside 1280x720 ui_shop_panel.png left page x=228..672) ──
    private static readonly Rect2 BtnShopCloseRect     = new(1094f, 88f, 78f, 76f);
    private static readonly Rect2 ShopPanelBodyRect    = new(156f, 52f, 976f, 624f);
    private static Rect2 GetShopTabRect(int ti)        => new(228f + ti * 49f, 212f, 46f, 26f);
    private static readonly Rect2 BtnShopTab0Rect      = GetShopTabRect(0);
    private static readonly Rect2 BtnShopTab1Rect      = GetShopTabRect(1);
    private static readonly Rect2 BtnShopTab2Rect      = GetShopTabRect(2);
    private static readonly Rect2 BtnShopTab3Rect      = GetShopTabRect(3);
    private static readonly Rect2 BtnShopTab4Rect      = GetShopTabRect(4);
    private static readonly Rect2 BtnShopPrevPageRect  = new(546f, 554f, 58f, 24f);
    private static readonly Rect2 BtnShopNextPageRect  = new(610f, 554f, 58f, 24f);
    private static readonly Rect2 BtnInfuseNormalRect  = new(816f, 548f, 120f, 35f);
    private static readonly Rect2 BtnInfuseDupRect     = new(944f, 548f, 120f, 35f);
    private static readonly Rect2 BtnShopGodPrevRect   = new(808f, 245f, 22f, 22f);
    private static readonly Rect2 BtnShopGodNextRect   = new(1050f, 245f, 22f, 22f);
    private static readonly Rect2 BtnShopBuyerToggle   = new(606f, 185f, 64f, 21f);
    private static Rect2 GetShopGodTabRect(int slotIdx) => new(836f + (slotIdx % 2) * 106f, 244f + (slotIdx / 2) * 27f, 102f, 24f);

    private void LoadNewGearSprites()
    {
        _texWpDualBlades   = LoadSprite("res://assets/sprites/wp_dual_blades.png");
        _texWpDagger       = LoadSprite("res://assets/sprites/wp_dagger.png");
        _texWpAxe          = LoadSprite("res://assets/sprites/wp_axe.png");
        _texWpOrbFocus     = LoadSprite("res://assets/sprites/wp_orb_focus.png");
        _texWpScythe       = LoadSprite("res://assets/sprites/wp_scythe.png");
        _texWpBanner       = LoadSprite("res://assets/sprites/wp_banner.png");
        _texHelmetGreen    = LoadSprite("res://assets/sprites/pd_helmet_t2_green.png");
        _pdHelmetGreenImg  = _texHelmetGreen?.GetImage();
        _eqNecklace        = LoadSprite("res://assets/sprites/eq_necklace.png");
        _eqTalisman        = LoadSprite("res://assets/sprites/eq_talisman.png");
        _eqHelmetCloth     = LoadSprite("res://assets/sprites/eq_helmet_cloth.png");
        _eqArmorCloth      = LoadSprite("res://assets/sprites/eq_armor_cloth.png");
        _eqArmorLight      = LoadSprite("res://assets/sprites/eq_armor_light.png");
        _eqBootsCloth      = LoadSprite("res://assets/sprites/eq_boots_cloth.png");
        _vfxGodHolyWave    = LoadSprite("res://assets/sprites/vfx_pfx_holy_wave.png");
        _vfxGodShadowRend  = LoadSprite("res://assets/sprites/vfx_pfx_shadow_rend.png");
        _vfxGodStarBurst   = LoadSprite("res://assets/sprites/vfx_pfx_star_burst.png");
        _vfxGodEclipseSiph = LoadSprite("res://assets/sprites/vfx_pfx_eclipse_siph.png");
        _vfxGodDragonFlame = LoadSprite("res://assets/sprites/vfx_pfx_dragon_flame.png");
        _vfxGodPhoenixNova = LoadSprite("res://assets/sprites/vfx_pfx_phoenix_nova.png");
        _vfxPfxGroundSlam   = LoadSprite("res://assets/sprites/vfx_pfx_ground_slam.png");
        _vfxPfxQuake        = LoadSprite("res://assets/sprites/vfx_pfx_quake.png");
        _vfxPfxPoisonCloud  = LoadSprite("res://assets/sprites/vfx_pfx_poison_cloud.png");
        _vfxPfxMeteor       = LoadSprite("res://assets/sprites/vfx_pfx_meteor.png");
        _vfxPfxBoulderRock  = LoadSprite("res://assets/sprites/vfx_pfx_boulder_rock.png");
        _vfxPfxVoidOrb      = LoadSprite("res://assets/sprites/vfx_pfx_void_orb.png");
        _vfxPfxIceCrystal   = LoadSprite("res://assets/sprites/vfx_pfx_ice_crystal.png");
        _vfxPfxFireball     = LoadSprite("res://assets/sprites/vfx_pfx_fireball.png");
        _vfxPfxShadowDisc   = LoadSprite("res://assets/sprites/vfx_pfx_shadow_disc.png");
        _vfxPfxArrow        = LoadSprite("res://assets/sprites/vfx_pfx_arrow.png");
        _vfxPfxResurrection = LoadSprite("res://assets/sprites/vfx_pfx_resurrection.png");
        _vfxPfxCollectBurst = LoadSprite("res://assets/sprites/vfx_pfx_collect_burst.png");
        _vfxPfxHitSpark     = LoadSprite("res://assets/sprites/vfx_pfx_hit_spark.png");
        _vfxPfxPoof         = LoadSprite("res://assets/sprites/vfx_pfx_poof.png");
        _texWpDragonStaff  = LoadSprite("res://assets/sprites/wp_dragon_staff.png");
        _vfxDragonHeadRush = LoadSprite("res://assets/sprites/vfx_dragon_head_rush.png");
        _iconHudShop       = LoadSprite("res://assets/sprites/icon_hud_shop.png");
        _iconHudMap        = LoadSprite("res://assets/sprites/icon_hud_map.png");
        _iconHudKeys       = LoadSprite("res://assets/sprites/icon_hud_keys.png");
        _iconHudSave       = LoadSprite("res://assets/sprites/icon_hud_save.png");
        _texUiShopPanel         = LoadSprite("res://assets/sprites/ui_shop_panel.png");
        _texUiSlotCell          = LoadSprite("res://assets/sprites/ui_slot_cell.png");
        _texUiTooltipFrame      = LoadSprite("res://assets/sprites/ui_tooltip_frame.png");
        _texUiContextMenu       = LoadSprite("res://assets/sprites/ui_context_menu.png");
        _texUiBtnGold           = LoadSprite("res://assets/sprites/ui_wood_btn_gold.png");
        _texUiBtnDark           = LoadSprite("res://assets/sprites/ui_wood_btn_dark.png");
        _texUiBtnCrimson        = LoadSprite("res://assets/sprites/ui_wood_btn_crimson.png");
        _texUiBtnDisabled       = LoadSprite("res://assets/sprites/ui_wood_btn_disabled.png");
        _texUiParchmentCard     = LoadSprite("res://assets/sprites/ui_parchment_card.png");
        _texUiDarkWoodPlaque    = LoadSprite("res://assets/sprites/ui_dark_wood_plaque.png");
        _texUiMinimapScroll     = LoadSprite("res://assets/sprites/ui_minimap_scroll.png");
        _texUiSettingsMedallion = LoadSprite("res://assets/sprites/ui_btn_settings_medallion.png");
        _texUiRibbonBanner      = LoadSprite("res://assets/sprites/ui_ribbon_banner.png");
        _texUiBarGloss          = LoadSprite("res://assets/sprites/ui_bar_gloss.png");
        BuildProceduralSoftVfxTextures();
    }

    private void BuildProceduralSoftVfxTextures()
    {
        // 1) 64x64 smooth radial Gaussian glow (replaces all hard polygon shadows, halos, revive slabs & triangle tails!)
        var radImg = Image.CreateEmpty(64, 64, false, Image.Format.Rgba8);
        for (int y = 0; y < 64; y++)
        {
            float ny = (y + 0.5f - 32f) / 31.5f;
            for (int x = 0; x < 64; x++)
            {
                float nx = (x + 0.5f - 32f) / 31.5f;
                float r = MathF.Sqrt(nx * nx + ny * ny);
                float a = r >= 1f ? 0f : MathF.Pow(1f - r * r, 2.1f);
                radImg.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        _texSoftRadialGlow = ImageTexture.CreateFromImage(radImg);

        // 2) 96x64 multi-lobe organic spore-mist cloud texture (replaces flat 3-circle PoisonCloud!)
        var mistImg = Image.CreateEmpty(96, 64, false, Image.Format.Rgba8);
        (float cx, float cy, float rx, float ry, float w)[] lobes =
        {
            (48f, 35f, 36f, 22f, 0.85f),
            (28f, 38f, 22f, 16f, 0.72f),
            (68f, 37f, 23f, 16f, 0.70f),
            (41f, 24f, 21f, 15f, 0.62f),
            (58f, 26f, 19f, 14f, 0.58f)
        };
        for (int y = 0; y < 64; y++)
        {
            for (int x = 0; x < 96; x++)
            {
                float dSum = 0f;
                for (int i = 0; i < lobes.Length; i++)
                {
                    float dx = (x - lobes[i].cx) / lobes[i].rx;
                    float dy = (y - lobes[i].cy) / lobes[i].ry;
                    float dist2 = dx * dx + dy * dy;
                    if (dist2 < 1f) dSum += (1f - dist2) * (1f - dist2) * lobes[i].w;
                }
                float swirl = 0.86f + 0.14f * MathF.Sin(x * 0.24f + MathF.Cos(y * 0.28f) * 2.2f);
                float a = Math.Clamp(dSum * 0.68f * swirl, 0f, 0.92f);
                float bright = Math.Clamp(0.62f + (36f - y) * 0.010f + dSum * 0.14f, 0.45f, 1.0f);
                mistImg.SetPixel(x, y, new Color(bright * 0.72f, bright, bright * 0.48f, a));
            }
        }
        _texPoisonMistPuff = ImageTexture.CreateFromImage(mistImg);

        // 3) 48x48 hand-shaded craggy rock boulder sprite for MonkeyKing boss_boulder
        var rockImg = Image.CreateEmpty(48, 48, false, Image.Format.Rgba8);
        for (int y = 0; y < 48; y++)
        {
            for (int x = 0; x < 48; x++)
            {
                float dx = (x + 0.5f - 24f) / 20.5f;
                float dy = (y + 0.5f - 24f) / 19.5f;
                float ang = MathF.Atan2(dy, dx);
                float crag = 1.0f + 0.10f * MathF.Sin(ang * 5f + 0.6f) + 0.06f * MathF.Cos(ang * 8f - 1.1f);
                float r = MathF.Sqrt(dx * dx + dy * dy) / crag;
                if (r > 1.02f) { rockImg.SetPixel(x, y, new Color(0, 0, 0, 0)); continue; }
                float edgeAa = Math.Clamp((1.02f - r) / 0.08f, 0f, 1f);
                if (r > 0.88f)
                {
                    rockImg.SetPixel(x, y, new Color(0.16f, 0.10f, 0.06f, edgeAa));
                    continue;
                }
                float light = Math.Clamp(0.66f - dx * 0.28f - dy * 0.34f + 0.07f * MathF.Sin(x * 0.45f - y * 0.35f), 0.28f, 1.0f);
                Color rockCol = light > 0.78f
                    ? new Color(0.86f, 0.72f, 0.52f, edgeAa)
                    : (light > 0.52f ? new Color(0.62f, 0.46f, 0.31f, edgeAa) : new Color(0.38f, 0.26f, 0.17f, edgeAa));
                rockImg.SetPixel(x, y, rockCol);
            }
        }
        _texBoulderRock = ImageTexture.CreateFromImage(rockImg);

        // 4) 64x64 smooth 4-point star flare texture (replaces 8-vertex DrawColoredPolygon in DrawFlashStar4!)
        var starImg = Image.CreateEmpty(64, 64, false, Image.Format.Rgba8);
        for (int y = 0; y < 64; y++)
        {
            float ny = (y + 0.5f - 32f) / 31.5f;
            for (int x = 0; x < 64; x++)
            {
                float nx = (x + 0.5f - 32f) / 31.5f;
                float r = MathF.Sqrt(nx * nx + ny * ny);
                if (r >= 1f) { starImg.SetPixel(x, y, new Color(1f, 1f, 1f, 0f)); continue; }
                float ax = MathF.Abs(nx);
                float ay = MathF.Abs(ny);
                float rayH = MathF.Exp(-ay * ay * 38f) * MathF.Pow(MathF.Max(0f, 1f - ax), 1.45f);
                float rayV = MathF.Exp(-ax * ax * 38f) * MathF.Pow(MathF.Max(0f, 1f - ay), 1.45f);
                float core = MathF.Exp(-r * r * 14f);
                float halo = MathF.Pow(1f - r, 2.6f) * 0.32f;
                float a = Math.Clamp(MathF.Max(core, rayH + rayV) + halo, 0f, 1f);
                starImg.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        _texStarSpark = ImageTexture.CreateFromImage(starImg);

        // 5) 96x96 feathered right-facing crescent slash swipe texture (replaces polygon DrawFlashCrescentArc!)
        var arcImg = Image.CreateEmpty(96, 96, false, Image.Format.Rgba8);
        for (int y = 0; y < 96; y++)
        {
            float ny = (y + 0.5f - 48f) / 47.5f;
            for (int x = 0; x < 96; x++)
            {
                float nx = (x + 0.5f - 48f) / 47.5f;
                float r = MathF.Sqrt(nx * nx + ny * ny);
                float ang = MathF.Atan2(ny, nx);
                if (r > 0.98f || r < 0.32f || MathF.Abs(ang) > 1.38f)
                {
                    arcImg.SetPixel(x, y, new Color(1f, 1f, 1f, 0f));
                    continue;
                }
                float tAng = 1f - MathF.Abs(ang) / 1.38f;
                float taper = MathF.Pow(MathF.Sin(Math.Clamp(tAng, 0f, 1f) * MathF.PI * 0.5f), 0.85f);
                float bandCenter = 0.72f + 0.06f * taper;
                float halfBand = 0.04f + 0.16f * taper;
                float distBand = MathF.Abs(r - bandCenter) / MathF.Max(0.02f, halfBand);
                if (distBand >= 1f) { arcImg.SetPixel(x, y, new Color(1f, 1f, 1f, 0f)); continue; }
                float leadBoost = r >= bandCenter ? 1f : 0.82f;
                float a = Math.Clamp(MathF.Pow(1f - distBand * distBand, 1.55f) * taper * leadBoost, 0f, 1f);
                arcImg.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        _texSoftSlashArc = ImageTexture.CreateFromImage(arcImg);
    }

    private void DrawSculptedTooltipFrame(Rect2 box, float shadowAlpha = 0.44f)
    {
        if (_texSoftRadialGlow != null)
            DrawTextureRect(_texSoftRadialGlow, new Rect2(box.Position - new Vector2(10f, 8f), box.Size + new Vector2(24f, 24f)), false, new Color(0f, 0f, 0f, shadowAlpha));
        if (_texUiTooltipFrame != null)
        {
            float tw = _texUiTooltipFrame.GetWidth();
            float th = _texUiTooltipFrame.GetHeight();
            float topSrc = 54f, botSrc = 44f;
            float topDst = MathF.Min(48f, box.Size.Y * 0.32f);
            float botDst = MathF.Min(40f, box.Size.Y * 0.28f);
            float midDst = MathF.Max(4f, box.Size.Y - topDst - botDst);
            DrawTextureRectRegion(_texUiTooltipFrame, new Rect2(box.Position.X, box.Position.Y, box.Size.X, topDst), new Rect2(0f, 0f, tw, topSrc));
            DrawTextureRectRegion(_texUiTooltipFrame, new Rect2(box.Position.X, box.Position.Y + topDst, box.Size.X, midDst), new Rect2(0f, topSrc, tw, th - topSrc - botSrc));
            DrawTextureRectRegion(_texUiTooltipFrame, new Rect2(box.Position.X, box.Position.Y + topDst + midDst, box.Size.X, botDst), new Rect2(0f, th - botSrc, tw, botSrc));
        }
        else
        {
            DrawChamferedPlaque(box, 6f, new Color(0.14f, 0.08f, 0.04f, 0.96f));
            DrawChamferedOutline(box, 6f, new Color("#c89b4b"), 1.3f);
        }
    }

    private void CloseAllBagSecondaryModals()
    {
        CancelAllHeroCharges();
        _potQtyModalOpen = false;
        _potReplaceConfirmOpen = false;
        _potionCtxId = null;
        _ctxMenuItemUuid = null;
        _dismantleConfirmOpen = false;
        _bagUnlockConfirmOpen = false;
        _pendingSellMode = 0;
        _resetModalItemUuid = null;
        CancelPotionDragOnly();
        _dragItemUuid = null;
        _dragItemPressUuid = null;
    }

    private void CancelAllHeroCharges()
    {
        for (int pi = 0; pi < _world.Players.Count; pi++)
        {
            var pl = _world.Players[pi];
            pl.IsCharging = false;
            pl.ChargeHoldTicks = 0;
            pl.ChargeProgress = 0f;
            pl.ChargeInterruptedLock = false;
        }
        _input.ResetState();
    }

    private void DrawNineSliceTexture(Texture2D? tex, Rect2 dst, float srcBorder, float dstBorder, Color? mod = null)
    {
        if (tex == null || dst.Size.X <= 1f || dst.Size.Y <= 1f) return;
        Color c = mod ?? Colors.White;
        float sw = tex.GetWidth(), sh = tex.GetHeight();
        float dbX = MathF.Min(dstBorder, dst.Size.X * 0.45f);
        float dbY = MathF.Min(dstBorder, dst.Size.Y * 0.45f);
        float sbX = MathF.Min(srcBorder, sw * 0.45f);
        float sbY = MathF.Min(srcBorder, sh * 0.45f);
        float midSrcW = MathF.Max(1f, sw - sbX * 2f);
        float midSrcH = MathF.Max(1f, sh - sbY * 2f);
        float midDstW = MathF.Max(0f, dst.Size.X - dbX * 2f);
        float midDstH = MathF.Max(0f, dst.Size.Y - dbY * 2f);

        float x0 = dst.Position.X, x1 = x0 + dbX, x2 = x1 + midDstW;
        float y0 = dst.Position.Y, y1 = y0 + dbY, y2 = y1 + midDstH;
        float sx0 = 0f, sx1 = sbX, sx2 = sw - sbX;
        float sy0 = 0f, sy1 = sbY, sy2 = sh - sbY;

        DrawTextureRectRegion(tex, new Rect2(x0, y0, dbX, dbY), new Rect2(sx0, sy0, sbX, sbY), c);
        if (midDstW > 0.5f) DrawTextureRectRegion(tex, new Rect2(x1, y0, midDstW, dbY), new Rect2(sx1, sy0, midSrcW, sbY), c);
        DrawTextureRectRegion(tex, new Rect2(x2, y0, dbX, dbY), new Rect2(sx2, sy0, sbX, sbY), c);

        if (midDstH > 0.5f)
        {
            DrawTextureRectRegion(tex, new Rect2(x0, y1, dbX, midDstH), new Rect2(sx0, sy1, sbX, midSrcH), c);
            if (midDstW > 0.5f) DrawTextureRectRegion(tex, new Rect2(x1, y1, midDstW, midDstH), new Rect2(sx1, sy1, midSrcW, midSrcH), c);
            DrawTextureRectRegion(tex, new Rect2(x2, y1, dbX, midDstH), new Rect2(sx2, sy1, sbX, midSrcH), c);
        }

        DrawTextureRectRegion(tex, new Rect2(x0, y2, dbX, dbY), new Rect2(sx0, sy2, sbX, sbY), c);
        if (midDstW > 0.5f) DrawTextureRectRegion(tex, new Rect2(x1, y2, midDstW, dbY), new Rect2(sx1, sy2, midSrcW, sbY), c);
        DrawTextureRectRegion(tex, new Rect2(x2, y2, dbX, dbY), new Rect2(sx2, sy2, sbX, sbY), c);
    }

    private void DrawThreeSliceHoriz(Texture2D? tex, Rect2 dst, float srcCap, float dstCap, Color? mod = null)
    {
        if (tex == null || dst.Size.X <= 1f || dst.Size.Y <= 1f) return;
        Color c = mod ?? Colors.White;
        float sw = tex.GetWidth(), sh = tex.GetHeight();
        float dc = MathF.Min(dstCap, dst.Size.X * 0.46f);
        float sc = MathF.Min(srcCap, sw * 0.46f);
        float midDst = MathF.Max(0f, dst.Size.X - dc * 2f);
        float midSrc = MathF.Max(1f, sw - sc * 2f);
        DrawTextureRectRegion(tex, new Rect2(dst.Position.X, dst.Position.Y, dc, dst.Size.Y), new Rect2(0f, 0f, sc, sh), c);
        if (midDst > 0.5f)
            DrawTextureRectRegion(tex, new Rect2(dst.Position.X + dc, dst.Position.Y, midDst, dst.Size.Y), new Rect2(sc, 0f, midSrc, sh), c);
        DrawTextureRectRegion(tex, new Rect2(dst.Position.X + dc + midDst, dst.Position.Y, dc, dst.Size.Y), new Rect2(sw - sc, 0f, sc, sh), c);
    }

    private void DrawRibbonBanner(Rect2 r, Color? mod = null)
    {
        if (_texSoftRadialGlow != null)
            DrawTextureRect(_texSoftRadialGlow, new Rect2(r.Position - new Vector2(10f, 6f), r.Size + new Vector2(20f, 16f)), false, new Color(0f, 0f, 0f, 0.34f * (mod?.A ?? 1f)));
        if (_texUiRibbonBanner != null)
            DrawThreeSliceHoriz(_texUiRibbonBanner, r, 118f, MathF.Min(58f, r.Size.Y * 1.15f), mod);
        else if (_texUiDarkWoodPlaque != null)
            DrawNineSliceTexture(_texUiDarkWoodPlaque, r, 32f, 10f, mod);
    }

    private void DrawGlossyBar(Rect2 r, float ratio, float trailRatio, Color troughCol, Color fillCol)
    {
        ratio = Math.Clamp(ratio, 0f, 1f);
        trailRatio = Math.Clamp(trailRatio, ratio, 1f);
        DrawRect(r, troughCol);
        if (trailRatio > ratio + 0.003f)
            DrawRect(new Rect2(r.Position.X, r.Position.Y, r.Size.X * trailRatio, r.Size.Y), new Color(0.92f, 0.54f, 0.10f, 0.54f));
        if (ratio > 0.003f)
        {
            Rect2 fillR = new(r.Position.X, r.Position.Y, r.Size.X * ratio, r.Size.Y);
            DrawRect(fillR, fillCol);
            if (_texUiBarGloss != null)
                DrawTextureRect(_texUiBarGloss, fillR, false);
        }
    }

    /// <summary>
    /// Hand-painted 2011 Adventure King carved mahogany & antique-brass filigree popup tooltip frame (zero code outlines!).
    /// </summary>
    private void DrawCompactPopupTooltipFrame(Rect2 box, Color accentCol, float headerH = 44f)
    {
        Rect2 framed = box.Grow(6f);
        if (_texSoftRadialGlow != null)
            DrawTextureRect(_texSoftRadialGlow, new Rect2(framed.Position - new Vector2(10f, 8f), framed.Size + new Vector2(22f, 22f)), false, new Color(0f, 0f, 0.01f, 0.46f));
        if (_texUiTooltipFrame != null)
            DrawNineSliceTexture(_texUiTooltipFrame, framed, 52f, 22f);
        else if (_texUiDarkWoodPlaque != null)
            DrawNineSliceTexture(_texUiDarkWoodPlaque, framed, 36f, 16f);

        if (headerH > 4f && _texSoftRadialGlow != null)
        {
            Rect2 hdrGlow = new(box.Position.X + 2f, box.Position.Y + 2f, box.Size.X - 4f, MathF.Min(headerH + 8f, box.Size.Y - 4f));
            DrawTextureRect(_texSoftRadialGlow, hdrGlow, false, new Color(accentCol.R, accentCol.G, accentCol.B, 0.22f));
        }
    }

    private int CountWrappedLines(string text, float maxWidth, int fontSize, int maxLines = 2)
    {
        if (string.IsNullOrEmpty(text)) return 0;
        if (_font == null)
            return Math.Clamp((int)MathF.Ceiling((text.Length * fontSize * 0.85f) / MathF.Max(40f, maxWidth)), 1, maxLines);
        float singleW = _font.GetStringSize(text, HorizontalAlignment.Left, -1, fontSize).X;
        return singleW <= maxWidth ? 1 : Math.Min(maxLines, (int)MathF.Ceiling(singleW / MathF.Max(40f, maxWidth)));
    }

    private Rect2 PlaceCompactTooltipNearRect(Rect2? anchorRect, float boxW, float boxH, float maxBottom = 704f)
    {
        float tx, ty;
        if (anchorRect.HasValue && anchorRect.Value.Size.X > 1f)
        {
            Rect2 ar = anchorRect.Value;
            if (ar.Position.Y > 565f)
            {
                // Bottom HUD slot -> float cleanly above the dock!
                tx = ar.GetCenter().X - boxW * 0.5f;
                ty = ar.Position.Y - boxH - 10f;
            }
            else
            {
                tx = ar.End.X + 10f;
                if (tx + boxW > 1264f)
                    tx = ar.Position.X - boxW - 10f;
                ty = ar.Position.Y - 4f;
            }
        }
        else
        {
            tx = _mousePos.X > 880f ? (_mousePos.X - boxW - 16f) : (_mousePos.X + 16f);
            ty = _mousePos.Y - 10f;
        }
        tx = Math.Clamp(tx, 14f, 1266f - boxW);
        ty = Math.Clamp(ty, 14f, Math.Max(14f, maxBottom - boxH));
        return new Rect2(tx, ty, boxW, boxH);
    }

    private void OpenShopModal(ScreenMode returnMode = ScreenMode.Playing)
    {
        ResetBagTransientState();
        _shopReturnMode = returnMode;
        _settingsMenuOpen = false;
        _guideCompendiumOpen = false;
        _shopDupPickerOpen = false;
        _shopDupCandidates.Clear();
        _shopPage = 0;
        _bagViewPlayer = Math.Clamp(_shopBuyerPlayer, 0, Math.Max(0, _world.Players.Count - 1));
        _petAcquireBannerTicks = 0;
        _mode = ScreenMode.ShopModal;
        _world.IsPaused = true;
        SyncDefaultSelectedGodWeapon();
        PlaySfx("ui_click", 0f, -4f, 0);
        QueueRedraw();
    }

    private void FillGodWeaponsList(List<ItemInstance> dst)
    {
        dst.Clear();
        // Pass 1: Add equipped or upgraded/customized God-Weapons first so the primary copy leads
        for (int i = 0; i < _world.SharedInventory.Count; i++)
        {
            var it = _world.SharedInventory[i];
            if (!it.IsGodWeapon) continue;
            bool isPrimary = _world.IsItemEquippedByAnyPlayer(it.Uuid) || it.InfuseLevel > 1 || it.EnhanceLevel > 0 || it.SocketedGems.Count > 0 || it.IsLocked;
            if (isPrimary) dst.Add(it);
        }
        // Pass 2: For raw Lv.1 unequipped fodder copies, keep at most 1 representative per Name in the Altar tab bar (duplicates remain available in 免金升阶!)
        for (int i = 0; i < _world.SharedInventory.Count; i++)
        {
            var it = _world.SharedInventory[i];
            if (!it.IsGodWeapon) continue;
            bool alreadyAdded = false;
            bool sameNameExists = false;
            for (int j = 0; j < dst.Count; j++)
            {
                if (dst[j].Uuid == it.Uuid) { alreadyAdded = true; break; }
                if (string.Equals(dst[j].Name, it.Name, StringComparison.Ordinal)) sameNameExists = true;
            }
            if (!alreadyAdded && !sameNameExists)
                dst.Add(it);
        }
    }

    private ItemInstance? GetCachedOfferPreview(ShopOffer off)
    {
        int ch = Math.Max(1, _world.HighestUnlockedChapter);
        if (_shopPreviewChapter != ch)
        {
            _shopOfferPreviewCache.Clear();
            _shopPreviewChapter = ch;
        }
        if (off.ItemKind != "equip" || off.CreateEquip == null) return null;
        if (!_shopOfferPreviewCache.TryGetValue(off.OfferId, out var sample))
        {
            sample = off.CreateEquip();
            _shopOfferPreviewCache[off.OfferId] = sample;
        }
        return sample;
    }

    private void SyncDefaultSelectedGodWeapon()
    {
        FillGodWeaponsList(_tmpGodWeapons);
        if (_tmpGodWeapons.Count == 0)
        {
            _shopSelectedGodUuid = null;
            _shopGodPage = 0;
            return;
        }
        int selIdx = !string.IsNullOrEmpty(_shopSelectedGodUuid) ? _tmpGodWeapons.FindIndex(x => x.Uuid == _shopSelectedGodUuid) : -1;
        if (selIdx < 0)
        {
            _shopSelectedGodUuid = _tmpGodWeapons[0].Uuid;
            _shopGodPage = 0;
        }
        else
        {
            _shopGodPage = selIdx / 4;
        }
    }

    private List<ShopOffer> GetFilteredShopOffers()
    {
        int ch = Math.Max(1, _world.HighestUnlockedChapter);
        var key = (ch, _shopTab, _shopClassFilter);
        if (_cachedShopOffersKey == key && _cachedShopOffers.Count > 0)
            return _cachedShopOffers;

        _cachedShopOffersKey = key;
        _cachedShopOffers.Clear();
        var all = EquipmentCatalog.BuildShopOffers(ch);
        for (int i = 0; i < all.Count; i++)
        {
            var o = all[i];
            if (o.TabIndex != _shopTab) continue;
            if (_shopTab < 3)
            {
                if (_shopClassFilter == 1 && o.ClassReq != ClassRequirement.SwordsmanOnly) continue;
                if (_shopClassFilter == 2 && o.ClassReq != ClassRequirement.MageOnly) continue;
                if (_shopClassFilter == 3 && o.ClassReq != ClassRequirement.ArcherOnly) continue;
                if (_shopClassFilter == 4 && o.ClassReq != ClassRequirement.Any) continue;
            }
            _cachedShopOffers.Add(o);
        }
        return _cachedShopOffers;
    }

    // 2 columns x 3 rows = 6 spacious parchment cards cleanly inset inside left page (228..672, 246..540)
    private static Rect2 GetShopCardRect(int idx)
    {
        int col = idx % 2;
        int row = idx / 2;
        return new Rect2(228f + col * 224f, 246f + row * 98f, 216f, 92f);
    }

    private static Rect2 GetShopFilterRect(int fi) => new(470f + fi * 40f, 212f, 38f, 26f);

    private bool HandleShopModalClick(Vector2 mp)
    {
        if (_shopDupPickerOpen)
        {
            Rect2 modal = new(330f, 140f, 620f, 440f);
            Rect2 closeBtn = GetModalRubyCloseRect(modal);
            if (!modal.HasPoint(mp) || closeBtn.HasPoint(mp))
            {
                _shopDupPickerOpen = false;
                PlaySfx("ui_click", 0f, -5f, 0);
                QueueRedraw();
                return true;
            }
            for (int i = 0; i < Math.Min(4, _shopDupCandidates.Count); i++)
            {
                Rect2 rowR = new(414f, 252f + i * 60f, 444f, 52f);
                if (rowR.HasPoint(mp))
                {
                    var dup = _shopDupCandidates[i];
                    var res = _world.InfuseGodWeapon(_shopSelectedGodUuid ?? "", dup.Uuid);
                    _shopMessage = res.Message;
                    if (res.Ok) MarkAutoSaveDirty();
                    _shopDupPickerOpen = false;
                    SyncDefaultSelectedGodWeapon();
                    PlaySfx(res.Ok ? "forge_ok" : "forge_fail", 0f, -3f, 0);
                    QueueRedraw();
                    return true;
                }
            }
            return true;
        }

        if (BtnShopCloseRect.HasPoint(mp) || !ShopPanelBodyRect.HasPoint(mp))
        {
            _mode = _shopReturnMode;
            _world.IsPaused = (_mode != ScreenMode.Playing);
            PlaySfx("ui_click", 0f, -5f, 0);
            QueueRedraw();
            return true;
        }

        if (_world.Players.Count >= 2 && BtnShopBuyerToggle.HasPoint(mp))
        {
            _shopBuyerPlayer = 1 - _shopBuyerPlayer;
            _bagViewPlayer = _shopBuyerPlayer;
            PlaySfx("ui_click", 0f, -5f, 0);
            QueueRedraw();
            return true;
        }

        for (int ti = 0; ti < 5; ti++)
        {
            if (GetShopTabRect(ti).HasPoint(mp))
            {
                _shopTab = ti;
                _shopPage = 0;
                PlaySfx("ui_click", 0f, -5f, 0);
                QueueRedraw();
                return true;
            }
        }

        if (_shopTab < 3)
        for (int fi = 0; fi < 5; fi++)
        {
            if (GetShopFilterRect(fi).HasPoint(mp))
            {
                _shopClassFilter = fi;
                _shopPage = 0;
                PlaySfx("ui_click", 0f, -5f, 0);
                QueueRedraw();
                return true;
            }
        }

        var offers = GetFilteredShopOffers();
        int totalPages = Math.Max(1, (offers.Count + 5) / 6);
        _shopPage = Math.Clamp(_shopPage, 0, totalPages - 1);
        if (totalPages > 1)
        {
            if (BtnShopPrevPageRect.HasPoint(mp) && _shopPage > 0) { _shopPage--; PlaySfx("ui_click", 0f, -5f, 0); QueueRedraw(); return true; }
            if (BtnShopNextPageRect.HasPoint(mp) && _shopPage < totalPages - 1) { _shopPage++; PlaySfx("ui_click", 0f, -5f, 0); QueueRedraw(); return true; }
        }

        int pageOffset = _shopPage * 6;
        for (int i = 0; i < Math.Min(6, offers.Count - pageOffset); i++)
        {
            Rect2 card = GetShopCardRect(i);
            if (card.HasPoint(mp))
            {
                var off = offers[pageOffset + i];
                if (_shopTab == 4 && off.ItemKind.StartsWith("pet:"))
                {
                    string clickedPetLine = off.ItemKind["pet:".Length..].Trim();
                    _shopPetShowcaseLineId = clickedPetLine;
                    Rect2 buyFoot = new(card.Position.X + 8f, card.Position.Y + 65f, card.Size.X - 16f, 21f);
                    if (!buyFoot.HasPoint(mp))
                    {
                        _shopMessage = $"已切换预览【{off.DisplayName}】四阶进化图谱（点击卡片底部绿色价格栏即可购入）";
                        PlaySfx("ui_click", 0f, -5f, 0);
                        QueueRedraw();
                        return true;
                    }
                }
                int buyer = Math.Clamp(_shopBuyerPlayer, 0, Math.Max(0, _world.Players.Count - 1));
                var res = _world.BuyShopOffer(off, buyer);
                _shopMessage = res.Message;
                if (res.Ok) MarkAutoSaveDirty();
                SyncDefaultSelectedGodWeapon();
                PlaySfx(res.Ok ? "forge_ok" : "forge_fail", 0f, -4f, 0);
                QueueRedraw();
                return true;
            }
        }
        if (_shopTab == 4)
        {
            Rect2 evoCardClick = new(228f, 346f, 440f, 198f);
            for (int fi = 1; fi <= 4; fi++)
            {
                Rect2 cellR = new(evoCardClick.Position.X + 10f + (fi - 1) * 106f, evoCardClick.Position.Y + 28f, 102f, 88f);
                if (cellR.HasPoint(mp))
                {
                    bool isTig = _shopPetShowcaseLineId == "flame_tiger";
                    var fm = PetCatalog.GetFormMeta(isTig ? "flame_tiger" : "frost_dragon", false, fi);
                    _shopMessage = $"【{fi}阶 · {fm.Name}】{fm.SkillName}：{fm.SkillDesc}";
                    PlaySfx("ui_click", 0f, -5f, 0);
                    QueueRedraw();
                    return true;
                }
            }
        }

        // Right Altar: Paginated God-Weapon selector (supports >4 God-Weapons cleanly, zero LINQ!)
        FillGodWeaponsList(_tmpGodWeapons);
        var gods = _tmpGodWeapons;
        if (gods.Count > 0 && (string.IsNullOrEmpty(_shopSelectedGodUuid) || FindBagItemByUuid(_shopSelectedGodUuid) == null))
            _shopSelectedGodUuid = gods[0].Uuid;
        int godPages = Math.Max(1, (gods.Count + 3) / 4);
        _shopGodPage = Math.Clamp(_shopGodPage, 0, godPages - 1);
        if (godPages > 1)
        {
            if (BtnShopGodPrevRect.HasPoint(mp) && _shopGodPage > 0) { _shopGodPage--; PlaySfx("ui_click", 0f, -5f, 0); QueueRedraw(); return true; }
            if (BtnShopGodNextRect.HasPoint(mp) && _shopGodPage < godPages - 1) { _shopGodPage++; PlaySfx("ui_click", 0f, -5f, 0); QueueRedraw(); return true; }
        }
        int godOffset = _shopGodPage * 4;
        for (int gi = 0; gi < Math.Min(4, gods.Count - godOffset); gi++)
        {
            Rect2 pill = GetShopGodTabRect(gi);
            if (pill.HasPoint(mp))
            {
                _shopSelectedGodUuid = gods[godOffset + gi].Uuid;
                PlaySfx("ui_click", 0f, -5f, 0);
                QueueRedraw();
                return true;
            }
        }

        if (BtnInfuseNormalRect.HasPoint(mp))
        {
            if (string.IsNullOrEmpty(_shopSelectedGodUuid))
            {
                _shopMessage = "背包中暂无神兵：请先在左侧「神兵」页兑换或击败首领获取";
                PlaySfx("forge_fail", 0f, -5f, 0);
                QueueRedraw();
                return true;
            }
            var curTarget = FindBagItemByUuid(_shopSelectedGodUuid);
            if (curTarget == null || curTarget.InfuseLevel >= 5) return true;
            var res = _world.InfuseGodWeapon(_shopSelectedGodUuid, null);
            _shopMessage = res.Message;
            if (res.Ok) MarkAutoSaveDirty();
            PlaySfx(res.Ok ? "forge_ok" : "forge_fail", 0f, -3f, 0);
            QueueRedraw();
            return true;
        }

        if (BtnInfuseDupRect.HasPoint(mp))
        {
            if (string.IsNullOrEmpty(_shopSelectedGodUuid))
            {
                _shopMessage = "背包中暂无神兵：请先在左侧「神兵」页兑换或击败首领获取";
                PlaySfx("forge_fail", 0f, -5f, 0);
                QueueRedraw();
                return true;
            }
            var target = FindBagItemByUuid(_shopSelectedGodUuid);
            if (target == null || target.InfuseLevel >= 5) return true;
            _shopDupCandidates.Clear();
            foreach (var it in _world.SharedInventory)
            {
                if (it.Uuid == target.Uuid || !it.IsGodWeapon) continue;
                if (!string.Equals(it.Name, target.Name, StringComparison.Ordinal)) continue;
                if (_world.IsItemEquippedByAnyPlayer(it.Uuid) || it.IsLocked) continue;
                _shopDupCandidates.Add(it);
            }
            if (_shopDupCandidates.Count == 0)
            {
                _shopMessage = $"背包中没有未穿戴的同名【{target.Name}】可供消耗（重复神兵不会自动抵扣）";
                PlaySfx("forge_fail", 0f, -5f, 0);
            }
            else
            {
                _shopDupPickerOpen = true;
                PlaySfx("ui_click", 0f, -4f, 0);
            }
            QueueRedraw();
            return true;
        }

        return true;
    }

    private void DrawShopModal()
    {
        // Soft dim backdrop
        DrawRect(new Rect2(0, 0, 1280f, 720f), new Color(0.04f, 0.02f, 0.01f, 0.72f));

        // Hand-painted carved-wood, crimson-ribbon & golden-altar Shop Panel!
        if (_texUiShopPanel != null)
            DrawTextureRect(_texUiShopPanel, new Rect2(0, 0, 1280f, 720f), false);

        // Title inside the crimson silk ribbon at top
        DrawStringShadow(new Vector2(360f, 88f), "装备与神兵商店 · 双币兑换与注灵", 20, new Color("#fef3c7"), HorizontalAlignment.Center, 560f);

        // Top Resource Strip cleanly inset inside upper parchment margin (x=248..668, y=206, zero corner scrollwork overlap)
        DrawString(_font, new Vector2(248f, 206f), $"金币：{_world.SharedGold}G", HorizontalAlignment.Left, 118f, 12, new Color("#78350f"));
        DrawString(_font, new Vector2(368f, 206f), $"灵能：{_world.SpiritEnergy}", HorizontalAlignment.Left, 106f, 12, new Color("#6b21a8"));
        DrawString(_font, new Vector2(476f, 206f), $"晶:{_world.LowCrystals}/{_world.MidCrystals}/{_world.HighCrystals}", HorizontalAlignment.Left, 122f, 11, new Color("#5c3317"));
        if (_world.Players.Count >= 2)
            DrawCarvedWoodButton(BtnShopBuyerToggle, $"{_shopBuyerPlayer + 1}P 采购", true);
        else
            DrawString(_font, new Vector2(598f, 206f), $"包{_world.UnequippedBagCount}/{_world.UnlockedBagSlots}", HorizontalAlignment.Right, 70f, 11, new Color("#5c3317"));
        if (BtnShopCloseRect.HasPoint(_mousePos) && !_shopDupPickerOpen && _texSoftRadialGlow != null)
            DrawTextureRect(_texSoftRadialGlow, BtnShopCloseRect.Grow(4f), false, new Color(1f, 0.92f, 0.48f, 0.44f));

        // 5 Compact Sculpted Tabs (军备 / 套装 / 神兵 / 秘药 / 灵宠)
        string[] tabLabels = { "军备", "套装", "神兵", "秘药", "灵宠" };
        for (int ti = 0; ti < 5; ti++)
            DrawCompactTabPill(GetShopTabRect(ti), tabLabels[ti], _shopTab == ti);

        // 4 Compact Class Filter Pills on Equipment Tabs (0..2); clean summary badge on universal Tabs 3 (秘药) & 4 (灵宠)
        if (_shopTab < 3)
        {
            string[] fLabels = { "全部", "剑士", "法师", "神箭", "通用" };
            for (int fi = 0; fi < 5; fi++)
                DrawCompactTabPill(GetShopFilterRect(fi), fLabels[fi], _shopClassFilter == fi);
        }
        else if (_shopTab == 3)
        {
            int teamMaxLv = 1;
            for (int pi = 0; pi < _world.Players.Count; pi++)
                if (_world.Players[pi].Level > teamMaxLv) teamMaxLv = _world.Players[pi].Level;
            Rect2 potNoteR = new(476f, 213f, 192f, 24f);
            DrawChamferedPlaque(potNoteR, 4f, new Color(0.36f, 0.20f, 0.08f, 0.14f));
            DrawString(_font, new Vector2(potNoteR.Position.X, potNoteR.Position.Y + 16f), $"全职业秘药 · 队伍最高 Lv.{teamMaxLv}", HorizontalAlignment.Center, potNoteR.Size.X, 10, new Color("#78350f"));
        }
        else
        {
            Rect2 petNoteR = new(476f, 213f, 192f, 24f);
            DrawChamferedPlaque(petNoteR, 4f, new Color(0.10f, 0.28f, 0.44f, 0.16f));
            DrawString(_font, new Vector2(petNoteR.Position.X, petNoteR.Position.Y + 16f), $"商店独占灵宠 · 背包 {_world.SharedOwnedSpirits.Count}/{SimulationWorld.MaxSharedPetSlots}", HorizontalAlignment.Center, petNoteR.Size.X, 10, new Color("#0c4a6e"));
        }

        // Left Parchment Merchant Cards (2x3 Grid with Pagination)
        var offers = GetFilteredShopOffers();
        int totalPages = Math.Max(1, (offers.Count + 5) / 6);
        _shopPage = Math.Clamp(_shopPage, 0, totalPages - 1);
        int pageOffset = _shopPage * 6;
        var shopBuyer = _world.Players.Count > 0 ? _world.Players[Math.Clamp(_shopBuyerPlayer, 0, _world.Players.Count - 1)] : null;
        int shopTeamMaxLv = _world.Players.Count > 0 ? _world.Players.Max(pl => pl.Level) : 1;
        ItemInstance? hoveredShopEquip = null;
        string? hoveredShopPotionId = null;
        string? hoveredShopPetLineId = null;
        ShopOffer? hoveredShopPetOffer = null;
        int hoveredShopPotionLockedLv = 0;
        Rect2? hoveredShopRect = null;
        for (int i = 0; i < Math.Min(6, offers.Count - pageOffset); i++)
        {
            var off = offers[pageOffset + i];
            Rect2 card = GetShopCardRect(i);
            bool hov = !_shopDupPickerOpen && card.HasPoint(_mousePos);
            Color rCol = GetRarityColor(off.Rarity);

            bool isSharedPotionOffer = off.ItemKind.StartsWith("potion:") || off.ItemKind is "hp_potion" or "mp_potion";
            int checkLv = isSharedPotionOffer ? shopTeamMaxLv : (shopBuyer?.Level ?? 1);
            bool chLockedCard = off.MinChapter > 1 && _world.HighestUnlockedChapter < off.MinChapter;
            bool lvLockedCard = off.LevelReq > 1 && checkLv < off.LevelReq;
            bool lockedCard = chLockedCard || lvLockedCard;
            Color cardMod = lockedCard
                ? new Color(0.86f, 0.83f, 0.79f, 0.95f)
                : (hov ? new Color(1.06f, 1.03f, 0.96f, 1f) : Colors.White);
            DrawNineSliceTexture(_texUiParchmentCard, card, 34f, 14f, cardMod);
            if (_texSoftRadialGlow != null)
                DrawTextureRect(_texSoftRadialGlow, new Rect2(card.Position.X + 4f, card.Position.Y + 8f, 58f, 54f), false, new Color(rCol.R, rCol.G, rCol.B, hov ? 0.30f : 0.18f));

            // Carved Bronze Item Icon Slot
            Rect2 iconBox = new(card.Position.X + 9f, card.Position.Y + 10f, 50f, 50f);
            if (_texUiSlotCell != null)
                DrawTextureRect(_texUiSlotCell, iconBox, false, hov ? new Color(1.10f, 1.06f, 0.98f, 1f) : Colors.White);

            ItemInstance? ownedMatch = null;
            if (off.ItemKind == "equip")
            {
                var sample = GetCachedOfferPreview(off);
                if (sample != null)
                {
                    DrawItemUiIcon(sample, iconBox.GetCenter(), 40f);
                    if (hov) { hoveredShopEquip = sample; hoveredShopRect = card; }
                    for (int bi = 0; bi < _world.SharedInventory.Count; bi++)
                    {
                        var bagIt = _world.SharedInventory[bi];
                        if (bagIt.Name == sample.Name)
                        {
                            if (ownedMatch == null || bagIt.InfuseLevel > ownedMatch.InfuseLevel)
                                ownedMatch = bagIt;
                        }
                    }
                }
            }
            else if (off.ItemKind.StartsWith("pet:"))
            {
                // Static Shop Slot Rule: never mutate/lock/badge the pet card when already owned — keeps original state for repeatable star-feed purchases!
                string petLine = off.ItemKind["pet:".Length..].Trim();
                Color cardGlow = petLine == "flame_tiger" ? new Color(1.0f, 0.46f, 0.16f, 0.36f) : new Color(0.22f, 0.78f, 1.0f, 0.34f);
                if (_texSoftRadialGlow != null)
                    DrawTextureRect(_texSoftRadialGlow, new Rect2(iconBox.GetCenter() - new Vector2(21f, 21f), new Vector2(42f, 42f)), false, cardGlow);
                bool petAffordable = _world.SharedGold >= off.GoldCost && _world.SpiritEnergy >= off.EnergyCost;
                Texture2D? petTex = GetPetFormTexture(petLine, petLine == "water_fairy", 1);
                if (petTex != null)
                    DrawTextureRect(petTex, new Rect2(iconBox.Position + new Vector2(3f, 3f), new Vector2(44f, 44f)), false, petAffordable ? Colors.White : new Color(0.75f, 0.72f, 0.70f, 0.86f));
                if (hov)
                {
                    hoveredShopPetLineId = petLine;
                    hoveredShopPetOffer = off;
                    hoveredShopRect = card;
                }
            }
            else
            {
                string? cardPotId = off.ItemKind == "hp_potion" ? "hp_1" : (off.ItemKind == "mp_potion" ? "mp_1" : null);
                if (cardPotId == null && off.ItemKind.StartsWith("potion:"))
                {
                    string rawBody = off.ItemKind["potion:".Length..];
                    int colon = rawBody.IndexOf(':');
                    cardPotId = colon > 0 ? rawBody[..colon] : rawBody;
                }
                if (cardPotId != null && hov)
                {
                    hoveredShopPotionId = cardPotId;
                    hoveredShopPotionLockedLv = lvLockedCard ? off.LevelReq : 0;
                    hoveredShopRect = card;
                }
                Texture2D? pTex = cardPotId != null ? GetPotionTexture(cardPotId) : _texMatLuckyGem;
                if (pTex != null) DrawTextureRect(pTex, new Rect2(iconBox.Position + new Vector2(5, 5), new Vector2(40, 40)), false, lockedCard ? new Color(0.65f, 0.62f, 0.60f, 0.80f) : Colors.White);
                else if (_texSoftRadialGlow != null) DrawTextureRect(_texSoftRadialGlow, new Rect2(iconBox.GetCenter() - new Vector2(14f, 14f), new Vector2(28f, 28f)), false, rCol);
            }

            // Item Name, Subtitle & Class Requirement in legible dark parchment ink
            Color titleInk = off.Rarity switch
            {
                Rarity.Legend or Rarity.Mythic => new Color("#b45309"),
                Rarity.Epic => new Color("#6b21a8"),
                Rarity.Rare => new Color("#1d4ed8"),
                Rarity.Uncommon => new Color("#15803d"),
                _ => new Color("#3e200a")
            };
            DrawString(_font, new Vector2(card.Position.X + 64f, card.Position.Y + 23f), off.DisplayName, HorizontalAlignment.Left, 144f, 12, titleInk);
            if (ownedMatch != null)
            {
                string ownTag = ownedMatch.IsGodWeapon ? $"注灵Lv.{ownedMatch.InfuseLevel}" : "已拥有";
                Rect2 ownBadge = new(card.End.X - 54f, card.Position.Y + 43f, 48f, 15f);
                DrawThreeSliceHoriz(ownedMatch.IsGodWeapon ? _texUiBtnGold : _texUiBtnDark, ownBadge, 32f, 8f);
                DrawStringShadow(new Vector2(ownBadge.Position.X, ownBadge.Position.Y + 11.5f), ownTag, 8, new Color("#fef08a"), HorizontalAlignment.Center, ownBadge.Size.X);
            }
            DrawString(_font, new Vector2(card.Position.X + 64f, card.Position.Y + 40f), off.Subtitle, HorizontalAlignment.Left, ownedMatch != null ? 96f : 144f, 10, new Color("#5c3a1e"));
            Color clsInk = off.ClassReq == ClassRequirement.SwordsmanOnly ? new Color("#1e40af")
                : (off.ClassReq == ClassRequirement.MageOnly ? new Color("#6b21a8")
                : (off.ClassReq == ClassRequirement.ArcherOnly ? new Color("#0f766e") : new Color("#166534")));
            bool chLocked = chLockedCard;
            bool lvLocked = lvLockedCard;
            bool anyLocked = chLocked || lvLocked;
            string reqLine = lvLocked
                ? $"需达到 Lv.{off.LevelReq} (当前Lv.{checkLv})"
                : (chLocked ? $"需通关解锁第{off.MinChapter}关"
                : (off.LevelReq > 1 ? $"Lv.{off.LevelReq} 已达标 · 全队共享" : EquipmentCatalog.GetClassReqLabel(off.ClassReq)));
            DrawString(_font, new Vector2(card.Position.X + 64f, card.Position.Y + 56f), reqLine, HorizontalAlignment.Left, ownedMatch != null ? 96f : 144f, 10, anyLocked ? new Color("#b91c1c") : clsInk);

            // Hand-Painted Carved Button Price Footer Strip
            Rect2 foot = new(card.Position.X + 8f, card.Position.Y + 64f, card.Size.X - 16f, 22f);
            bool canAfford = _world.SharedGold >= off.GoldCost && _world.SpiritEnergy >= off.EnergyCost;
            bool canBuy = !anyLocked && canAfford;
            Texture2D? footTex = anyLocked ? _texUiBtnDisabled : (canAfford ? _texUiBtnGold : _texUiBtnCrimson);
            DrawThreeSliceHoriz(footTex, foot, 36f, 12f, hov && canBuy ? new Color(1.08f, 1.05f, 0.98f, 1f) : Colors.White);
            string priceStr = (off.GoldCost > 0 && off.EnergyCost > 0)
                ? $"{off.GoldCost}G + {off.EnergyCost}灵能"
                : (off.EnergyCost > 0 ? $"{off.EnergyCost} 灵能" : $"{off.GoldCost} G");
            string footTxt = lvLocked ? $"等级不足 · 需Lv.{off.LevelReq}" : (chLocked ? $"未解锁 · 第{off.MinChapter}关" : $"购买 · {priceStr}");
            DrawStringShadow(new Vector2(foot.Position.X, foot.Position.Y + 15.2f), footTxt, 10,
                anyLocked ? new Color("#d6d3d1") : (canBuy ? new Color("#fef9c3") : new Color("#fecaca")), HorizontalAlignment.Center, foot.Size.X);
        }

        // Dedicated Tab 4 [灵宠]: Top Row holds side-by-side Royal Pets [霜鳞幼龙] & [豆豆虎]; Bottom Plaque dynamically showcases 4-stage evolution!
        if (_shopTab == 4)
        {
            if (hoveredShopPetLineId == "frost_dragon" || hoveredShopPetLineId == "flame_tiger")
                _shopPetShowcaseLineId = hoveredShopPetLineId;

            bool showTiger = _shopPetShowcaseLineId == "flame_tiger";
            int ownedDragons = 0, ownedTigers = 0;
            for (int si = 0; si < _world.SharedOwnedSpirits.Count; si++)
            {
                string lid = _world.SharedOwnedSpirits[si].LineId;
                if (lid == "frost_dragon") ownedDragons++;
                else if (lid == "flame_tiger") ownedTigers++;
            }

            Rect2 evoCard = new(228f, 346f, 440f, 198f);
            DrawNineSliceTexture(_texUiDarkWoodPlaque, evoCard, 36f, 16f, showTiger ? new Color(1.08f, 0.96f, 0.92f, 0.98f) : Colors.White);

            string evoHdr = showTiger
                ? $"赤焰华虎 · 四阶进化图谱（已拥有 ×{ownedTigers} · 商店独占 · 槽位不锁定）"
                : $"天穹冰龙 · 四阶进化图谱（已拥有 ×{ownedDragons} · 商店独占 · 槽位不锁定）";
            DrawStringShadow(new Vector2(evoCard.Position.X + 10f, evoCard.Position.Y + 20f), evoHdr, 11, showTiger ? new Color("#fdba74") : new Color("#fde047"), HorizontalAlignment.Center, evoCard.Size.X - 20f);

            string[] fTitles = showTiger
                ? new[] { "1阶 · 豆豆虎", "2阶 · 烈焰战虎", "3阶 · 赤炎猛虎王", "4阶 · 焚天炎皇虎" }
                : new[] { "1阶 · 霜鳞幼龙", "2阶 · 寒冰飞龙", "3阶 · 极冰巨龙", "4阶 · 天穹冰霜龙皇" };
            string[] fSubs = showTiger
                ? new[] { "Lv.1 · 飞扑(5s)", "Lv.10 · 炎轮(5s)", "Lv.20 · 虎啸破(8s)", "Lv.20+3★ · 虎皇破(15s)" }
                : new[] { "Lv.1 · 龙息(5s)", "Lv.10 · 龙卷(5s)", "Lv.20 · 龙牙破(8s)", "Lv.20+3★ · 龙皇破(15s)" };

            for (int fi = 1; fi <= 4; fi++)
            {
                Rect2 cellR = new(evoCard.Position.X + 10f + (fi - 1) * 106f, evoCard.Position.Y + 28f, 102f, 88f);
                bool isUlt = fi == 4;
                Color cellTint = isUlt
                    ? (showTiger ? new Color(1.18f, 0.96f, 0.86f, 1f) : new Color(0.92f, 1.08f, 1.22f, 1f))
                    : new Color(0.94f, 0.90f, 0.86f, 0.96f);
                if (_texUiSlotCell != null)
                    DrawTextureRect(_texUiSlotCell, cellR, false, cellTint);
                else
                    DrawNineSliceTexture(_texUiDarkWoodPlaque, cellR, 34f, 12f, cellTint);
                if (_texSoftRadialGlow != null)
                {
                    Color gCol = showTiger
                        ? (isUlt ? new Color(1f, 0.48f, 0.16f, 0.32f) : new Color(1f, 0.44f, 0.14f, 0.18f))
                        : (isUlt ? new Color(0.45f, 0.86f, 1f, 0.30f) : new Color(0.38f, 0.78f, 1f, 0.18f));
                    DrawTextureRect(_texSoftRadialGlow, new Rect2(cellR.GetCenter().X - 24f, cellR.Position.Y + 4f, 48f, 48f), false, gCol);
                }
                Texture2D? dSheet = showTiger ? _texSpiritTigerSheets[fi - 1] : _texSpiritDragonSheets[fi - 1];
                if (dSheet != null && dSheet.GetWidth() >= dSheet.GetHeight() * 2)
                {
                    int totF = Math.Max(2, dSheet.GetWidth() / Math.Max(1, dSheet.GetHeight()));
                    float fw = dSheet.GetWidth() / (float)totF;
                    float fh = dSheet.GetHeight();
                    int flapStep = ((int)(Time.GetTicksMsec() / 90) + (fi - 1) * 2) % 8;
                    int rawFrame = totF >= 12 ? (4 + flapStep) : (flapStep % totF);
                    int flapFrame = Math.Clamp(rawFrame, 0, totF - 1);
                    DrawTextureRectRegion(dSheet, new Rect2(cellR.GetCenter().X - 25f, cellR.Position.Y + 2f, 50f, 50f), new Rect2(flapFrame * fw + 0.5f, 0f, fw - 1f, fh), Colors.White);
                    QueueRedraw();
                }
                else
                {
                    var pTex = GetPetFormTexture(showTiger ? "flame_tiger" : "frost_dragon", false, fi);
                    if (pTex != null)
                        DrawTextureRect(pTex, new Rect2(cellR.GetCenter().X - 25f, cellR.Position.Y + 2f, 50f, 50f), false);
                }
                DrawStringShadow(new Vector2(cellR.Position.X + 2f, cellR.Position.Y + 65f), fTitles[fi - 1], 9, isUlt ? (showTiger ? new Color("#fed7aa") : new Color("#bae6fd")) : new Color("#fef3c7"), HorizontalAlignment.Center, cellR.Size.X - 4f);
                DrawString(_font, new Vector2(cellR.Position.X + 2f, cellR.Position.Y + 80f), fSubs[fi - 1], HorizontalAlignment.Center, cellR.Size.X - 4f, 8, isUlt ? new Color("#fde047") : new Color("#d6c2a3"));
            }

            float infoX = evoCard.Position.X + 12f;
            float infoW = evoCard.Size.X - 24f;
            if (showTiger)
            {
                DrawStringShadow(new Vector2(infoX, evoCard.Position.Y + 134f), "★ 10秒虎焰灼烧：全攻击挂10s灼烧(叠3层) · 主人攻击灼烧目标时敌方抵抗力 -30%", 10, new Color("#fdba74"), HorizontalAlignment.Left, infoW);
                DrawStringShadow(new Vector2(infoX, evoCard.Position.Y + 151f), "★ 狂战双模循环：440px扩大吸金/警戒圈 · 3s【烈焰撕咬】+ 主动技(4阶奥义15s)", 10, new Color("#e7d5b4"), HorizontalAlignment.Left, infoW);
                DrawStringShadow(new Vector2(infoX, evoCard.Position.Y + 168f), "★ 炎皇终极嗜血：赋予主人 8秒【虎魄嗜血】(12%，配嗜血药水+6% · 攻灼烧怪再+3%)", 10, new Color("#fda4af"), HorizontalAlignment.Left, infoW);
                DrawStringShadow(new Vector2(infoX, evoCard.Position.Y + 185f), "★ 狂战光环常驻：暴击+6% · 攻魔+12%（悬浮上方冰龙/华虎卡片可切换预览四阶图谱）", 9, new Color("#86efac"), HorizontalAlignment.Left, infoW);
            }
            else
            {
                DrawStringShadow(new Vector2(infoX, evoCard.Position.Y + 134f), "★ 自由飞行神宠：无视地形主动飞上高台索敌 · 480px 超大拾取与警戒圈", 10, new Color("#7dd3fc"), HorizontalAlignment.Left, infoW);
                DrawStringShadow(new Vector2(infoX, evoCard.Position.Y + 151f), "★ 双模战斗循环：3秒普攻【冰晶龙牙】+ 主动技能（仅龙皇终极奥义为 15秒冷却）", 10, new Color("#e7d5b4"), HorizontalAlignment.Left, infoW);
                DrawStringShadow(new Vector2(infoX, evoCard.Position.Y + 168f), "★ 龙皇专属双特权：极光洪流【寒霜破甲/削韧】+ 赋予主人 7秒【龙鳞霜环】(12%减伤)", 10, new Color("#fde047"), HorizontalAlignment.Left, infoW);
                DrawStringShadow(new Vector2(infoX, evoCard.Position.Y + 185f), "★ 光环常驻：暴击+5% · 攻魔+10% · 回蓝+1.5/s（悬浮上方豆豆虎卡片可切换预览华虎）", 9, new Color("#86efac"), HorizontalAlignment.Left, infoW);
            }
        }

        // Bottom-left status + Pagination cleanly inset inside left parchment footer (x=248, y=566, clearing corner filigree)
        DrawString(_font, new Vector2(248f, 566f), _shopMessage, HorizontalAlignment.Left, totalPages > 1 ? 210f : 418f, 10, new Color("#5c3317"));
        if (totalPages > 1)
        {
            DrawString(_font, new Vector2(486f, 568f), $"{_shopPage + 1}/{totalPages}页", HorizontalAlignment.Center, 56f, 11, new Color("#5c3317"));
            DrawCarvedWoodButton(BtnShopPrevPageRect, "上页", _shopPage > 0);
            DrawCarvedWoodButton(BtnShopNextPageRect, "下页", _shopPage < totalPages - 1);
        }

        // ─── Right Sacred Altar Niche: God-Weapon Infusion (Lv.1 -> Lv.5) ─────────
        Rect2 altarHdrPill = new(820f, 220f, 240f, 23f);
        DrawRibbonBanner(altarHdrPill);
        DrawStringShadow(new Vector2(altarHdrPill.Position.X, altarHdrPill.Position.Y + 14.5f), "神兵注灵觉醒（Lv.1 → Lv.5）", 12, new Color("#fde68a"), HorizontalAlignment.Center, altarHdrPill.Size.X);

        FillGodWeaponsList(_tmpGodWeapons);
        var gods = _tmpGodWeapons;
        if (gods.Count > 0 && (string.IsNullOrEmpty(_shopSelectedGodUuid) || FindBagItemByUuid(_shopSelectedGodUuid) == null))
            _shopSelectedGodUuid = gods[0].Uuid;
        int godPages = Math.Max(1, (gods.Count + 3) / 4);
        _shopGodPage = Math.Clamp(_shopGodPage, 0, godPages - 1);
        if (godPages > 1)
        {
            DrawCarvedWoodButton(BtnShopGodPrevRect, "◀", _shopGodPage > 0);
            DrawCarvedWoodButton(BtnShopGodNextRect, "▶", _shopGodPage < godPages - 1);
        }
        int godOffset = _shopGodPage * 4;
        for (int gi = 0; gi < Math.Min(4, gods.Count - godOffset); gi++)
        {
            var gItem = gods[godOffset + gi];
            Rect2 pill = GetShopGodTabRect(gi);
            bool sel = gItem.Uuid == _shopSelectedGodUuid;
            string cleanName = gItem.Name.StartsWith("神兵·") ? gItem.Name[3..] : gItem.Name;
            if (cleanName.Length > 6) cleanName = cleanName[..5] + "…";
            DrawCompactTabPill(pill, cleanName, sel);
        }

        var target = FindBagItemByUuid(_shopSelectedGodUuid);
        if (target == null)
        {
            DrawStringShadow(new Vector2(796f, 354f), "背包中暂无可注灵神兵", 14, new Color("#fef3c7"), HorizontalAlignment.Center, 288f);
            DrawStringShadow(new Vector2(796f, 380f), "可在左侧「神兵秘库」兑换或击败 Boss 掉落", 11, new Color("#fde68a"), HorizontalAlignment.Center, 288f);
        }
        else
        {
            // Float the God-Weapon directly above the glowing golden magic circle pedestal!
            Vector2 altarCenter = new(940f, 346f);
            if (_texSoftRadialGlow != null)
                DrawTextureRect(_texSoftRadialGlow, new Rect2(altarCenter.X - 54f, altarCenter.Y - 54f, 108f, 108f), false, new Color(0.98f, 0.78f, 0.25f, 0.34f));
            DrawItemUiIcon(target, altarCenter, 82f);
            Rect2 altarHit = new(altarCenter - new Vector2(44f, 44f), new Vector2(88f, 88f));
            if (hoveredShopEquip == null && !_shopDupPickerOpen && altarHit.HasPoint(_mousePos))
            {
                hoveredShopEquip = target;
                hoveredShopRect = altarHit;
            }

            // Sculpted dark-walnut & brass plaque over lower altar base
            Rect2 infoPlaque = new(794f, 404f, 292f, 136f);
            DrawNineSliceTexture(_texUiDarkWoodPlaque, infoPlaque, 36f, 15f, new Color(1f, 1f, 1f, 0.94f));

            string lvText = target.InfuseLevel >= 5 ? $"{target.Name}  Lv.5（满级）" : $"{target.Name}  Lv.{target.InfuseLevel} → Lv.{target.InfuseLevel + 1}";
            DrawStringShadow(new Vector2(infoPlaque.Position.X, infoPlaque.Position.Y + 20f), lvText, 13, new Color("#fde047"), HorizontalAlignment.Center, infoPlaque.Size.X);

            float curPct = ForgeAndEconomyService.GetInfuseStatBonusPct(target.InfuseLevel) * 100f;
            float nxtPct = target.InfuseLevel < 5 ? ForgeAndEconomyService.GetInfuseStatBonusPct(target.InfuseLevel + 1) * 100f : curPct;
            string infStatTxt = target.Category == WeaponCategory.Bow
                ? $"弓弦觉醒：射程增幅+{curPct:0}%→+{nxtPct:0}% · 每阶+3.5攻/+0.6%暴/+1.5%速"
                : $"属性增幅：+{curPct:0}% → +{nxtPct:0}%（100%成功）";
            DrawStringShadow(new Vector2(infoPlaque.Position.X + 12f, infoPlaque.Position.Y + 42f), infStatTxt, 10, new Color("#86efac"), HorizontalAlignment.Left, infoPlaque.Size.X - 24f);
            if (!string.IsNullOrEmpty(target.GodPassiveDesc))
                DrawMultilineString(_font, new Vector2(infoPlaque.Position.X + 12f, infoPlaque.Position.Y + 58f), $"特技：{target.GodPassiveDesc}", HorizontalAlignment.Left, infoPlaque.Size.X - 24f, 10, 2, new Color("#fcd34d"));

            int dupCount = 0;
            for (int di = 0; di < _world.SharedInventory.Count; di++)
            {
                var cand = _world.SharedInventory[di];
                if (cand.IsGodWeapon && cand.Uuid != target.Uuid && string.Equals(cand.Name, target.Name, StringComparison.Ordinal) && !_world.IsItemEquippedByAnyPlayer(cand.Uuid) && !cand.IsLocked)
                    dupCount++;
            }
            if (target.InfuseLevel < 5)
            {
                var (eCost, gCost) = ForgeAndEconomyService.GetInfuseCost(target.InfuseLevel, target);
                string infDualTag = (target.Category is WeaponCategory.Bow or WeaponCategory.Arrow) ? " [双槽0.68×]" : "";
                DrawStringShadow(new Vector2(infoPlaque.Position.X + 12f, infoPlaque.Position.Y + 89f), $"常规注灵：{eCost} 灵能 + {gCost}G{infDualTag}", 10, new Color("#fef3c7"));
                DrawStringShadow(new Vector2(infoPlaque.Position.X + 12f, infoPlaque.Position.Y + 106f), $"同名神兵直升：背包可用 ×{dupCount}（手动点选）", 10, new Color("#e9d5ff"));
                DrawStringShadow(new Vector2(infoPlaque.Position.X + 12f, infoPlaque.Position.Y + 121f), "注：重复神兵不自动抵扣，仅手动消耗", 9, new Color("#d6c2a3"));

                bool canInfuseNormal = _world.SpiritEnergy >= eCost && _world.SharedGold >= gCost;
                DrawCarvedWoodButton(BtnInfuseNormalRect, "灵能注灵", canInfuseNormal, canInfuseNormal);
                DrawCarvedWoodButton(BtnInfuseDupRect, $"同名升阶(×{dupCount})", dupCount > 0, dupCount > 0);
            }
            else
            {
                DrawStringShadow(new Vector2(infoPlaque.Position.X, infoPlaque.Position.Y + 94f), "已达神兵觉醒上限 Lv.5", 13, new Color("#fde047"), HorizontalAlignment.Center, infoPlaque.Size.X);
            }
        }

        // Manual Duplicate God-Weapon Picker Sub-Modal (Aligned 1:1 to sculpted 620x440 ui_modal_frame.png!)
        if (_shopDupPickerOpen)
        {
            DrawRect(new Rect2(0, 0, 1280f, 720f), new Color(0f, 0f, 0f, 0.58f));
            Rect2 modal = new(330f, 140f, 620f, 440f);
            if (_texUiModalFrame != null)
            {
                DrawTextureRect(_texUiModalFrame, new Rect2(modal.Position + new Vector2(6f, 8f), modal.Size), false, new Color(0f, 0f, 0f, 0.50f));
                DrawTextureRect(_texUiModalFrame, modal, false);
            }
            else
                DrawChamferedPlaque(modal, 10f, new Color(0.14f, 0.09f, 0.06f, 0.98f));

            DrawStringShadow(new Vector2(440f, 184f), "选择要消耗的同名重复神兵", 17, new Color("#fef08a"), HorizontalAlignment.Center, 400f);
            Rect2 dupCloseR = GetModalRubyCloseRect(modal);
            if (dupCloseR.HasPoint(_mousePos) && _texSoftRadialGlow != null)
                DrawTextureRect(_texSoftRadialGlow, dupCloseR.Grow(5f), false, new Color(1f, 0.92f, 0.48f, 0.44f));
            DrawString(_font, new Vector2(414f, 242f), "免金币升阶 · 溢出灵能自动返还 · 宝石100%退回 · 晶石退60%", HorizontalAlignment.Center, 444f, 11, new Color("#5c3317"));
            for (int i = 0; i < Math.Min(4, _shopDupCandidates.Count); i++)
            {
                var dup = _shopDupCandidates[i];
                Rect2 rowR = new(414f, 252f + i * 60f, 444f, 52f);
                bool hov = rowR.HasPoint(_mousePos);
                DrawNineSliceTexture(_texUiParchmentCard, rowR, 34f, 12f, hov ? new Color(1.08f, 1.04f, 0.96f, 1f) : Colors.White);
                DrawItemUiIcon(dup, new Vector2(rowR.Position.X + 26f, rowR.GetCenter().Y), 38f);
                DrawString(_font, new Vector2(rowR.Position.X + 54f, rowR.Position.Y + 21f), $"{dup.Name}  +{dup.EnhanceLevel}  ·  注灵 Lv.{dup.InfuseLevel}", HorizontalAlignment.Left, 380f, 13, new Color("#78350f"));
                string refHint = dup.EnhanceLevel > 0 ? $"返还60%强化晶石 + 退回宝石 {dup.SocketedGems.Count} 颗" : $"点击消耗升级目标（退回宝石 {dup.SocketedGems.Count} 颗）";
                DrawString(_font, new Vector2(rowR.Position.X + 54f, rowR.Position.Y + 40f), refHint, HorizontalAlignment.Left, 380f, 10, new Color("#166534"));
            }
        }

        // Hover Equipment, Potion, or Royal Pet Preview Tooltip inside Shop Modal!
        if (!_shopDupPickerOpen)
        {
            if (hoveredShopEquip != null)
                DrawEnhancedEquipTooltip(hoveredShopEquip, fromShop: true, anchorSlotRect: hoveredShopRect);
            else if (hoveredShopPotionId != null && hoveredShopRect.HasValue)
                DrawCompactPotionTooltip(hoveredShopPotionId, hoveredShopRect.Value, fromShop: true, shopLockedLevelReq: hoveredShopPotionLockedLv);
            else if (hoveredShopPetLineId != null && hoveredShopRect.HasValue)
                DrawCompactPetShopTooltip(hoveredShopPetLineId, hoveredShopPetOffer, hoveredShopRect.Value);
        }
    }

    private string _shopPetShowcaseLineId = "frost_dragon";

    private void DrawCompactPetShopTooltip(string petLineId, ShopOffer? offer, Rect2 anchorScreenRect)
    {
        var spec = PetCatalog.Get(petLineId);
        if (spec == null) return;

        bool isTiger = petLineId == "flame_tiger";
        Rarity petRarity = offer?.Rarity ?? Rarity.Legend;
        Color rCol = GetRarityColor(petRarity);
        const float boxW = 292f;
        const float boxH = 180f;
        const float padX = 10f;
        float inW = boxW - padX * 2f;

        Rect2 box = PlaceCompactTooltipNearRect(anchorScreenRect, boxW, boxH, 704f);
        float inX = box.Position.X + padX;
        float ty = box.Position.Y;

        DrawCompactPopupTooltipFrame(box, rCol, headerH: 40f);
        string roleTag = isTiger ? "皇家狂战神宠" : "皇家飞行神宠";
        DrawStringShadow(new Vector2(inX, ty + 21f), $"{spec.Name} ({(isTiger ? "1阶·豆豆虎" : "1阶·霜鳞幼龙")}) · {roleTag}", 11, new Color("#fde047"), HorizontalAlignment.Left, inW - 36f);
        DrawStringShadow(new Vector2(inX, ty + 20f), "传说", 10, rCol, HorizontalAlignment.Right, inW);
        DrawStringShadow(new Vector2(inX, ty + 35f), $"常驻光环：{spec.AuraDesc}", 9, new Color("#86efac"), HorizontalAlignment.Left, inW);
        DrawLine(new Vector2(inX, ty + 41f), new Vector2(box.End.X - padX, ty + 41f), new Color(rCol.R, rCol.G, rCol.B, 0.38f), 1.0f);

        if (isTiger)
        {
            DrawStringShadow(new Vector2(inX, ty + 56f), "灼烧减抗：全攻击挂10s灼烧(叠3层) · 主人攻其抵抗-30%", 9, new Color("#fdba74"), HorizontalAlignment.Left, inW);
            DrawStringShadow(new Vector2(inX, ty + 71f), "双模狂战：440px索敌吸金圈 · 3s普攻【烈焰撕咬】", 9, new Color("#fef3c7"), HorizontalAlignment.Left, inW);
            DrawStringShadow(new Vector2(inX, ty + 86f), "1~3阶技：5s飞扑 / 5s炎轮冲锋 / 8s爆炎虎啸破", 9, new Color("#e7d5b4"), HorizontalAlignment.Left, inW);
            DrawStringShadow(new Vector2(inX, ty + 101f), "4阶炎皇：15s【焚天虎皇破】削韧+主人8秒12%嗜血", 9, new Color("#fda4af"), HorizontalAlignment.Left, inW);
            DrawStringShadow(new Vector2(inX, ty + 116f), "嗜血叠加：配嗜血药水+6%共鸣 · 攻灼烧怪额外再+3%", 9, new Color("#f0abfc"), HorizontalAlignment.Left, inW);
        }
        else
        {
            DrawStringShadow(new Vector2(inX, ty + 56f), "机动特权：自由飞行上高台索敌 · 480px超大金币圈", 9, new Color("#7dd3fc"), HorizontalAlignment.Left, inW);
            DrawStringShadow(new Vector2(inX, ty + 71f), "双模攻击：3s普攻【冰晶龙牙】(有敌人才计算CD)", 9, new Color("#fef3c7"), HorizontalAlignment.Left, inW);
            DrawStringShadow(new Vector2(inX, ty + 86f), "1/2阶技能：5s【寒霜龙息】/ 5s【冰旋龙卷】冻结", 9, new Color("#e7d5b4"), HorizontalAlignment.Left, inW);
            DrawStringShadow(new Vector2(inX, ty + 101f), "3阶技能：8s【霜星龙牙破】双追踪矛+极寒冰阵", 9, new Color("#e7d5b4"), HorizontalAlignment.Left, inW);
            DrawStringShadow(new Vector2(inX, ty + 116f), "4阶龙皇：15s【凛冬龙皇破】破甲削韧+7s龙鳞霜环", 9, new Color("#f0abfc"), HorizontalAlignment.Left, inW);
        }

        int ownedCopies = 0;
        for (int i = 0; i < _world.SharedOwnedSpirits.Count; i++)
            if (_world.SharedOwnedSpirits[i].LineId == petLineId) ownedCopies++;

        string priceTxt = offer != null
            ? ((offer.GoldCost > 0 && offer.EnergyCost > 0) ? $"{offer.GoldCost}G + {offer.EnergyCost}灵能" : (offer.EnergyCost > 0 ? $"{offer.EnergyCost}灵能" : $"{offer.GoldCost}G"))
            : "60000G + 2000灵能";
        DrawLine(new Vector2(inX, ty + 128f), new Vector2(box.End.X - padX, ty + 128f), new Color(0.78f, 0.60f, 0.30f, 0.24f), 1.0f);
        DrawStringShadow(new Vector2(inX, ty + 143f), $"当前拥有【{spec.Name}】：×{ownedCopies}  (宠物包 {_world.SharedOwnedSpirits.Count}/{SimulationWorld.MaxSharedPetSlots})", 9, new Color("#bae6fd"), HorizontalAlignment.Left, inW);
        DrawStringShadow(new Vector2(inX, ty + 160f), $"点击购买：{priceTxt}（槽位恒定可重复购入）", 9, new Color("#fde047"), HorizontalAlignment.Left, inW);
    }

    // ─── Compact Lightweight Hover Popup with Per-Stat Parenthetical Comparison (+X / -X / +0) ──
    private struct TooltipEffStats
    {
        public float Atk, Mag, Def, Hp, Mp, Crit, CritDmg, Block, Spd, Steal, PctPen, FlatPen, Cdr, MpRegen, Aspd, BowRange;
        public int ArrowPierce;

        public static TooltipEffStats FromItem(ItemInstance? it, bool asOffHand)
        {
            var r = new TooltipEffStats();
            if (it == null) return r;
            bool isWep = it.Slot == EquipSlot.Weapon;
            float handMult = (isWep && asOffHand && it.Category != WeaponCategory.Bow) ? 0.68f : 1.0f;
            float infMult = (isWep && it.IsGodWeapon) ? (1f + ForgeAndEconomyService.GetInfuseStatBonusPct(it.InfuseLevel)) : 1.0f;

            r.Atk = it.Atk * handMult * infMult;
            r.Mag = it.Mag * handMult * infMult;
            r.Def = it.Def * infMult;
            r.Hp = it.BonusHp * infMult;
            r.Mp = it.BonusMp * infMult;
            int bowInfExtra = (isWep && it.IsGodWeapon && it.Category == WeaponCategory.Bow) ? Math.Clamp(it.InfuseLevel - 1, 0, 4) : 0;
            if (bowInfExtra > 0) r.Atk += bowInfExtra * 3.5f;
            r.Crit = it.Crit + bowInfExtra * 0.006f;
            r.Block = it.BlockChance;
            r.Spd = it.MoveSpeedBonus;
            r.Steal = it.LifeSteal;
            r.Aspd = it.AttackSpeed * (1f + bowInfExtra * 0.015f);
            r.BowRange = it.BowRangeBonus * (it.Category == WeaponCategory.Bow ? infMult : 1f);
            r.ArrowPierce = it.ArrowPierce;

            if (isWep)
            {
                if (it.Category == WeaponCategory.Axe) r.PctPen += 0.22f;
                else if (it.Category == WeaponCategory.Scythe) r.PctPen += 0.15f;
                else if (it.Category == WeaponCategory.Greatsword) r.PctPen += 0.08f;
                else if (it.Category == WeaponCategory.Dagger) r.FlatPen += 12f;
                else if (it.Category == WeaponCategory.Arrow && it.WeaponSubKind == 0) r.PctPen += 0.13f;
                else if (it.Category == WeaponCategory.Arrow && it.WeaponSubKind == 1) r.CritDmg += 0.08f;
                else if (it.Category == WeaponCategory.Bow && it.WeaponSubKind == 1) r.CritDmg += 0.08f;

                if (asOffHand)
                {
                    if (it.Category is WeaponCategory.Tome or WeaponCategory.OrbFocus)
                    {
                        r.Cdr += 0.08f;
                        r.MpRegen += 2.0f;
                    }
                    else if (it.Category == WeaponCategory.Banner)
                    {
                        r.Crit += 0.04f;
                        r.Spd += 0.05f;
                    }
                }
            }

            if (it.SocketedGems != null)
            {
                for (int gi = 0; gi < it.SocketedGems.Count; gi++)
                {
                    var g = GemCatalog.Get(it.SocketedGems[gi]);
                    if (g == null) continue;
                    r.Atk += g.Atk;
                    r.Mag += g.Mag;
                    r.Crit += g.Crit;
                    r.CritDmg += g.CritDmg;
                    r.Hp += g.Hp;
                    r.Def += g.Def;
                    r.Mp += g.Mp;
                    r.Spd += g.MoveSpeed;
                }
            }
            return r;
        }

        public static TooltipEffStats Add(TooltipEffStats a, TooltipEffStats b) => new()
        {
            Atk = a.Atk + b.Atk, Mag = a.Mag + b.Mag, Def = a.Def + b.Def,
            Hp = a.Hp + b.Hp, Mp = a.Mp + b.Mp, Crit = a.Crit + b.Crit,
            CritDmg = a.CritDmg + b.CritDmg, Block = a.Block + b.Block,
            Spd = a.Spd + b.Spd, Steal = a.Steal + b.Steal,
            PctPen = a.PctPen + b.PctPen, FlatPen = a.FlatPen + b.FlatPen,
            Cdr = a.Cdr + b.Cdr, MpRegen = a.MpRegen + b.MpRegen,
            Aspd = a.Aspd > 0 ? a.Aspd : b.Aspd,
            BowRange = a.BowRange + b.BowRange,
            ArrowPierce = a.ArrowPierce + b.ArrowPierce
        };
    }

    private void DrawEnhancedEquipTooltip(ItemInstance hover, bool fromShop = false, Rect2? anchorSlotRect = null)
    {
        int viewerIdx = fromShop ? _shopBuyerPlayer : _bagViewPlayer;
        int pIdx = Math.Clamp(viewerIdx, 0, Math.Max(0, _world.Players.Count - 1));
        var p = _world.Players.Count > 0 ? _world.Players[pIdx] : null;

        bool isSelfWorn = false;
        string cmpTargetText = "对比穿戴：未穿戴";
        bool hasBaselineItem = false;
        bool hoverAsOffHand = hover.Slot == EquipSlot.Weapon && hover.IsOffHandOnly;
        TooltipEffStats eqSt = default;

        if (p != null)
        {
            var lo = p.Loadouts[p.ActiveLoadoutIndex];
            if (hover.Slot == EquipSlot.Weapon)
            {
                var mainW = GetEquippedItemInSlot(pIdx, EquipSlot.Weapon, false);
                var offW  = !lo.IsTwoHanded ? GetEquippedItemInSlot(pIdx, EquipSlot.Weapon, true) : null;
                bool archerBow = hover.Category == WeaponCategory.Bow;
                bool archerArrow = hover.Category == WeaponCategory.Arrow;
                if (mainW?.Uuid == hover.Uuid)
                {
                    isSelfWorn = true;
                    cmpTargetText = archerArrow ? "★ 当前角色正在穿戴此右手箭矢" : "★ 当前角色正在穿戴此主手装备";
                }
                else if (offW?.Uuid == hover.Uuid)
                {
                    isSelfWorn = true;
                    hoverAsOffHand = true;
                    cmpTargetText = archerBow ? "★ 当前角色正在穿戴此左手长弓" : "★ 当前角色正在穿戴此副手装备";
                }
                else if (hover.HandType == HandType.TwoHand)
                {
                    if (mainW != null) { hasBaselineItem = true; eqSt = TooltipEffStats.Add(eqSt, TooltipEffStats.FromItem(mainW, false)); }
                    if (offW != null)  { hasBaselineItem = true; eqSt = TooltipEffStats.Add(eqSt, TooltipEffStats.FromItem(offW, true)); }
                    if (mainW != null) eqSt.Aspd = mainW.AttackSpeed;
                    cmpTargetText = (mainW != null && offW != null)
                        ? $"对比：{mainW.Name} + {offW.Name}"
                        : (mainW != null ? $"对比：{mainW.Name}" : (offW != null ? $"对比：{offW.Name}" : "对比主手：未穿戴"));
                }
                else if (hover.IsOffHandOnly)
                {
                    if (offW != null)
                    {
                        hasBaselineItem = true;
                        eqSt = TooltipEffStats.FromItem(offW, true);
                        cmpTargetText = archerBow
                            ? $"对比左手长弓：{offW.Name}"
                            : $"对比副手：{offW.Name} (按68%副手折算)";
                    }
                    else
                    {
                        cmpTargetText = archerBow ? "对比左手长弓：未穿戴" : (lo.IsTwoHanded ? "对比副手：未穿戴 (当前双手)" : "对比副手：未穿戴");
                    }
                }
                else
                {
                    if (mainW != null)
                    {
                        hasBaselineItem = true;
                        eqSt = TooltipEffStats.FromItem(mainW, false);
                        cmpTargetText = archerArrow ? $"对比右手箭矢：{mainW.Name}" : $"对比主手：{mainW.Name}";
                    }
                    else
                    {
                        cmpTargetText = archerArrow ? "对比右手箭矢：未穿戴" : "对比主手：未穿戴";
                    }
                }
            }
            else
            {
                p.EquippedGear.TryGetValue(hover.Slot, out var eqId);
                var worn = FindBagItemByUuid(eqId);
                if (worn?.Uuid == hover.Uuid)
                {
                    isSelfWorn = true;
                    cmpTargetText = "★ 当前角色正在穿戴此装备";
                }
                else if (worn != null)
                {
                    hasBaselineItem = true;
                    eqSt = TooltipEffStats.FromItem(worn, false);
                    cmpTargetText = $"对比{SimulationWorld.GetSlotLabel(hover.Slot)}：{worn.Name}";
                }
                else
                {
                    cmpTargetText = $"对比{SimulationWorld.GetSlotLabel(hover.Slot)}：未穿戴";
                }
            }
        }

        TooltipEffStats hovSt = TooltipEffStats.FromItem(hover, hoverAsOffHand);

        var statRows = new List<(string BaseTxt, string ParenTxt, Color ParenCol)>(14);
        void AddIntStat(string label, float hVal, float bVal)
        {
            int hv = (int)MathF.Round(hVal);
            int bv = (int)MathF.Round(bVal);
            if (hv == 0 && bv == 0) return;
            string bTxt = $"{label} +{hv}";
            if (isSelfWorn || p == null) { statRows.Add((bTxt, "", Colors.White)); return; }
            int d = hv - bv;
            if (d > 0) statRows.Add((bTxt, $" (+{d})", new Color("#4ade80")));
            else if (d < 0) statRows.Add((bTxt, $" ({d})", new Color("#f87171")));
            else statRows.Add((bTxt, hasBaselineItem ? " (+0)" : "", new Color("#a8a29e")));
        }
        void AddPctStat(string label, float hPct, float bPct)
        {
            int hv = (int)MathF.Round(hPct * 100f);
            int bv = (int)MathF.Round(bPct * 100f);
            if (hv == 0 && bv == 0) return;
            string bTxt = $"{label} +{hv}%";
            if (isSelfWorn || p == null) { statRows.Add((bTxt, "", Colors.White)); return; }
            int d = hv - bv;
            if (d > 0) statRows.Add((bTxt, $" (+{d}%)", new Color("#4ade80")));
            else if (d < 0) statRows.Add((bTxt, $" ({d}%)", new Color("#f87171")));
            else statRows.Add((bTxt, hasBaselineItem ? " (+0%)" : "", new Color("#a8a29e")));
        }
        void AddDecStat(string label, string suffix, float hVal, float bVal)
        {
            if (MathF.Abs(hVal) < 0.05f && MathF.Abs(bVal) < 0.05f) return;
            string bTxt = $"{label} +{hVal:0.0}{suffix}";
            if (isSelfWorn || p == null) { statRows.Add((bTxt, "", Colors.White)); return; }
            float d = hVal - bVal;
            if (d > 0.05f) statRows.Add((bTxt, $" (+{d:0.0})", new Color("#4ade80")));
            else if (d < -0.05f) statRows.Add((bTxt, $" ({d:0.0})", new Color("#f87171")));
            else statRows.Add((bTxt, hasBaselineItem ? " (+0.0)" : "", new Color("#a8a29e")));
        }

        AddIntStat("物攻", hovSt.Atk, eqSt.Atk);
        AddIntStat("魔攻", hovSt.Mag, eqSt.Mag);
        AddIntStat("防御", hovSt.Def, eqSt.Def);
        AddIntStat("生命", hovSt.Hp,  eqSt.Hp);
        AddIntStat("魔法", hovSt.Mp,  eqSt.Mp);
        AddPctStat("暴击", hovSt.Crit, eqSt.Crit);
        AddPctStat("暴伤", hovSt.CritDmg, eqSt.CritDmg);
        AddPctStat("穿透", hovSt.PctPen, eqSt.PctPen);
        AddIntStat("固穿", hovSt.FlatPen, eqSt.FlatPen);
        AddPctStat("格挡", hovSt.Block, eqSt.Block);
        AddPctStat("移速", hovSt.Spd, eqSt.Spd);
        AddPctStat("吸血", hovSt.Steal, eqSt.Steal);
        AddPctStat("冷却", hovSt.Cdr, eqSt.Cdr);
        AddDecStat("回蓝", "/s", hovSt.MpRegen, eqSt.MpRegen);
        AddPctStat("射程", hovSt.BowRange, eqSt.BowRange);
        AddIntStat("箭穿", hovSt.ArrowPierce, eqSt.ArrowPierce);
        if (hover.Slot == EquipSlot.Weapon && hover.Category != WeaponCategory.Arrow && (!hover.IsOffHandOnly || hover.Category == WeaponCategory.Bow))
        {
            string bTxt = hover.Category == WeaponCategory.Bow ? $"射速 {hovSt.Aspd:0.00}" : $"攻速 {hovSt.Aspd:0.00}";
            if (isSelfWorn || p == null || !hasBaselineItem) statRows.Add((bTxt, "", Colors.White));
            else
            {
                float ad = hovSt.Aspd - eqSt.Aspd;
                if (ad > 0.005f) statRows.Add((bTxt, $" (+{ad:0.00})", new Color("#4ade80")));
                else if (ad < -0.005f) statRows.Add((bTxt, $" ({ad:0.00})", new Color("#f87171")));
                else statRows.Add((bTxt, " (+0.00)", new Color("#a8a29e")));
            }
        }
        if (statRows.Count == 0)
            statRows.Add(("基础属性 +0", "", new Color("#a8a29e")));

        const float boxW = 306f;
        const float padX = 10f;
        float inW = boxW - padX * 2f; // 286f
        int gridRowCount = Math.Max(1, (statRows.Count + 1) / 2);
        var tipWear = EvaluateItemWearability(hover, p);
        Color rCol = GetRarityColor(hover.Rarity);
        var setDef = EquipmentCatalog.GetSet(hover.SetId);
        bool hasSet = setDef != null;

        string subTrait = hover.Slot == EquipSlot.Weapon ? (hover.Category switch
        {
            WeaponCategory.Arrow => hover.WeaponSubKind switch
            {
                0 => "箭系特性：破甲重簇（护甲穿透+13%）",
                1 => "箭系特性：锯齿倒钩（暴伤+8% · 无弓刺击+12%）",
                _ => "箭系特性：鸣镝宽羽（箭体判定宽度+46%）"
            },
            WeaponCategory.Bow => hover.WeaponSubKind switch
            {
                0 => "弓系特性：疾风反曲（极速连射 · 移速+3%）",
                1 => "弓系特性：苍鹰狙击（暴伤+8% · >280px远距伤+8%）",
                _ => "弓系特性：龙骨战弓（高暴击 · 奔跑砸地伤+10%）"
            },
            _ => ""
        }) : "";
        string rawAffix = hover.Affixes.Count > 0 ? $"词条：{string.Join(" · ", hover.Affixes)}" : "";
        string affixStr = !string.IsNullOrEmpty(subTrait) && !string.IsNullOrEmpty(rawAffix)
            ? $"{subTrait} · {rawAffix}"
            : (!string.IsNullOrEmpty(subTrait) ? subTrait : rawAffix);
        int affixLines = !string.IsNullOrEmpty(affixStr) ? CountWrappedLines(affixStr, inW, 9, 3) : 0;
        string godPasStr = hover.IsGodWeapon ? $"特技：{hover.GodPassiveDesc}" : "";
        int godPasLines = hover.IsGodWeapon ? CountWrappedLines(godPasStr, inW, 9, 3) : 0;
        int setTwoLines = (hasSet && setDef != null) ? CountWrappedLines(setDef.TwoPieceDesc, inW, 9, 2) : 0;
        int setFourLines = (hasSet && setDef != null) ? CountWrappedLines(setDef.FourPieceDesc, inW, 9, 2) : 0;
        int setDescLines = setTwoLines + setFourLines;

        float headerH = p != null ? 64f : 38f;
        float statH = gridRowCount * 15.5f + 4f;
        float affixH = affixLines > 0 ? (affixLines * 13f + 3f) : 0f;
        float godH = hover.IsGodWeapon ? (godPasLines * 13f + 16f) : 0f;
        float setH = hasSet ? (14f + setDescLines * 12.5f + 3f) : 0f;
        const float socketH = 17f;
        const float footerH = 19f;
        float boxH = headerH + 6f + statH + affixH + godH + setH + socketH + footerH + 6f;

        float maxBottom = (!fromShop && _bagDismantleMode) ? 540f : 704f;
        Rect2 box = PlaceCompactTooltipNearRect(anchorSlotRect, boxW, boxH, maxBottom);
        float tx = box.Position.X, ty = box.Position.Y;
        float inX = tx + padX;

        DrawCompactPopupTooltipFrame(box, rCol, headerH);
        DrawLine(new Vector2(inX, ty + headerH), new Vector2(tx + boxW - padX, ty + headerH), new Color(rCol.R, rCol.G, rCol.B, 0.42f), 1.0f);

        string title = hover.EnhanceLevel > 0 ? $"{hover.Name} +{hover.EnhanceLevel}" : hover.Name;
        if (hover.IsGodWeapon) title += $" [注灵Lv.{hover.InfuseLevel}]";
        if (hover.IsLocked) title += " [锁]";
        DrawStringShadow(new Vector2(inX, ty + 20f), title, 13, rCol, HorizontalAlignment.Left, inW);

        string sub = $"{GetRarityLabel(hover.Rarity)} · {EquipmentCatalog.GetClassReqLabel(hover.ClassReq)}";
        if (hover.Slot == EquipSlot.Weapon)
            sub += hover.Category == WeaponCategory.Bow ? " · 左手长弓"
                : (hover.Category == WeaponCategory.Arrow ? " · 右手箭矢"
                : (hover.IsOffHandOnly ? " · 副手" : (hover.HandType == HandType.TwoHand ? " · 双手" : " · 单手")));
        if (hover.ArmorClass != ArmorClass.None) sub += $" · {EquipmentCatalog.GetArmorClassLabel(hover.ArmorClass)}";
        sub += $" · Lv.{hover.LevelReq}";
        DrawStringShadow(new Vector2(inX, ty + 34f), sub, 10, new Color("#e7d5b4"), HorizontalAlignment.Left, inW);

        if (p != null)
        {
            string viewerRole = _world.Players.Count > 1
                ? $"{pIdx + 1}P {GetClassDisplayName(p.Class)}"
                : GetClassDisplayName(p.Class);
            string wearTxt = tipWear.CanWear
                ? $"✓ {viewerRole} 可穿戴"
                : $"✕ {viewerRole} 不可穿戴：{tipWear.DetailReason}";
            DrawStringShadow(new Vector2(inX, ty + 47f), wearTxt, 9, tipWear.CanWear ? new Color("#4ade80") : new Color("#fca5a5"), HorizontalAlignment.Left, inW);
            DrawStringShadow(new Vector2(inX, ty + 59f), cmpTargetText, 9, isSelfWorn ? new Color("#fde047") : new Color("#cbd5e1"), HorizontalAlignment.Left, inW);
        }

        float cy = ty + headerH + 14f;
        float colW = (inW - 8f) * 0.5f; // 124f per column
        for (int si = 0; si < statRows.Count; si++)
        {
            int col = si % 2;
            int row = si / 2;
            float sx = inX + col * (colW + 8f);
            float sy = cy + row * 15.5f;
            var cell = statRows[si];
            DrawStringShadow(new Vector2(sx, sy), cell.BaseTxt, 10, new Color("#fef3c7"));
            if (!string.IsNullOrEmpty(cell.ParenTxt))
            {
                float bw = _font != null ? _font.GetStringSize(cell.BaseTxt, HorizontalAlignment.Left, -1, 10).X : cell.BaseTxt.Length * 8.5f;
                DrawStringShadow(new Vector2(sx + bw + 1.5f, sy), cell.ParenTxt, 10, cell.ParenCol, HorizontalAlignment.Left, MathF.Max(26f, colW - bw - 1.5f));
            }
        }
        cy += gridRowCount * 15.5f + 3f;

        if (affixLines > 0)
        {
            DrawMultilineString(_font, new Vector2(inX, cy), affixStr, HorizontalAlignment.Left, inW, 9, 3, new Color("#93c5fd"));
            cy += affixLines * 13f + 3f;
        }
        if (hover.IsGodWeapon)
        {
            DrawMultilineString(_font, new Vector2(inX, cy), godPasStr, HorizontalAlignment.Left, inW, 9, 3, new Color("#fbbf24"));
            cy += godPasLines * 13f + 2f;
            DrawStringShadow(new Vector2(inX, cy), $"注灵 Lv.{hover.InfuseLevel}/5（主属性 +{(int)(ForgeAndEconomyService.GetInfuseStatBonusPct(hover.InfuseLevel) * 100f)}%）", 9, new Color("#fde68a"), HorizontalAlignment.Left, inW);
            cy += 14f;
        }
        if (hasSet && setDef != null)
        {
            int ownedPieces = 0;
            if (p != null && !string.IsNullOrEmpty(hover.SetId))
                ownedPieces = StatAggregator.GetActiveSetCounts(p).GetValueOrDefault(hover.SetId, 0);
            DrawStringShadow(new Vector2(inX, cy), $"【{setDef.Name}】({ownedPieces}/4件)", 10, new Color("#c084fc"), HorizontalAlignment.Left, inW);
            cy += 14f;
            DrawMultilineString(_font, new Vector2(inX, cy), setDef.TwoPieceDesc, HorizontalAlignment.Left, inW, 9, 2, ownedPieces >= 2 ? new Color("#86efac") : new Color("#a8a29e"));
            cy += setTwoLines * 12.5f;
            DrawMultilineString(_font, new Vector2(inX, cy), setDef.FourPieceDesc, HorizontalAlignment.Left, inW, 9, 2, ownedPieces >= 4 ? new Color("#86efac") : new Color("#a8a29e"));
            cy += setFourLines * 12.5f + 3f;
        }

        int maxS = hover.EffectiveMaxSockets;
        string zeroSockTxt = hover.Category == WeaponCategory.Arrow ? "宝石孔位：初阶箭矢 (0孔·精良起开孔)" : "宝石孔位：副手装备 (0孔)";
        DrawStringShadow(new Vector2(inX, cy), maxS == 0 ? zeroSockTxt : $"宝石孔位 ({hover.SocketedGems.Count}/{maxS})：", 9, new Color("#e7d5b4"));
        if (maxS > 0)
        {
            for (int si = 0; si < maxS; si++)
            {
                Vector2 sc = new(inX + 94f + si * 18f, cy - 3.5f);
                if (si < hover.SocketedGems.Count) DrawSocketGemIcon(hover.SocketedGems[si], sc, 14f);
                else DrawArc(sc, 5.2f, 0f, MathF.Tau, 14, new Color("#c89b4b"), 1.1f, true);
            }
            if (hover.SocketedGems.Count > 0)
            {
                var gParts = new List<string>(hover.SocketedGems.Count);
                for (int gi = 0; gi < hover.SocketedGems.Count; gi++)
                {
                    var gSpec = GemCatalog.Get(hover.SocketedGems[gi]);
                    if (gSpec != null) gParts.Add(gSpec.StatText);
                }
                if (gParts.Count > 0)
                {
                    float gx = inX + 98f + maxS * 18f;
                    DrawStringShadow(new Vector2(gx, cy), string.Join("/", gParts), 8, new Color("#86efac"), HorizontalAlignment.Left, MathF.Max(30f, inW - (gx - inX)));
                }
            }
        }
        cy += 13f;

        DrawLine(new Vector2(inX, cy - 5f), new Vector2(tx + boxW - padX, cy - 5f), new Color(0.78f, 0.60f, 0.30f, 0.24f), 1.0f);
        string actionHint = fromShop ? "点击兑换" : "右键菜单";
        DrawStringShadow(new Vector2(inX, cy + 7f), $"售价 {hover.SellValue}G · 拆解 +{hover.DismantleEnergyValue}灵能 · {actionHint}", 9, new Color("#fde047"), HorizontalAlignment.Left, inW);
    }

    // ─── Sculpted ui_modal_frame.png Dismantle Secondary Confirmation Dialog ─
    private void DrawDismantleConfirmModal()
    {
        if (!_dismantleConfirmOpen) return;
        DrawRect(new Rect2(0, 0, 1280f, 720f), new Color(0.03f, 0.01f, 0.01f, 0.62f));

        Rect2 box = new(370f, 190f, 540f, 340f);
        if (_texUiModalFrame != null)
        {
            DrawTextureRect(_texUiModalFrame, new Rect2(box.Position + new Vector2(5f, 7f), box.Size), false, new Color(0f, 0f, 0f, 0.48f));
            DrawTextureRect(_texUiModalFrame, box, false);
        }
        else
        {
            DrawChamferedPlaque(box, 10f, new Color(0.26f, 0.14f, 0.07f, 0.98f));
            DrawChamferedOutline(box, 10f, new Color("#c89b4b"), 1.6f);
        }

        DrawStringShadow(new Vector2(450f, 226f), "高阶装备拆解确认", 17, new Color("#fef08a"), HorizontalAlignment.Center, 380f);
        Rect2 closeGem = GetModalRubyCloseRect(box);
        if (closeGem.HasPoint(_mousePos) && _texSoftRadialGlow != null)
            DrawTextureRect(_texSoftRadialGlow, closeGem.Grow(5f), false, new Color(1f, 0.92f, 0.48f, 0.44f));

        DrawMultilineString(_font, new Vector2(438f, 304f), _dismantleConfirmSummary, HorizontalAlignment.Center, 404f, 14, -1, new Color("#451a03"));
        DrawString(_font, new Vector2(438f, 394f), "提示：已镶嵌宝石 100% 无损退回 · 强化晶石返还 60%", HorizontalAlignment.Center, 404f, 11, new Color("#166534"));

        Rect2 okBtn = new(476f, 434f, 148f, 38f);
        Rect2 noBtn = new(656f, 434f, 148f, 38f);
        DrawCarvedWoodButton(okBtn, "确认拆解", true);
        DrawCarvedWoodButton(noBtn, "取消", false);
    }

    private bool HandleDismantleConfirmClick(Vector2 mp)
    {
        if (!_dismantleConfirmOpen) return false;
        Rect2 box = new(370f, 190f, 540f, 340f);
        Rect2 okBtn = new(476f, 434f, 148f, 38f);
        Rect2 noBtn = new(656f, 434f, 148f, 38f);
        Rect2 closeGem = GetModalRubyCloseRect(box);
        if (okBtn.HasPoint(mp))
        {
            string? prevUuid = (_bagSelectedIdx >= 0 && _bagSelectedIdx < _world.SharedInventory.Count) ? _world.SharedInventory[_bagSelectedIdx].Uuid : null;
            var res = _world.DismantleSelectedItems(_bagDismantleSelected);
            _bagMessage = res.Message;
            _bagDismantleSelected.Clear();
            _bagDismantleMode = false;
            _dismantleConfirmOpen = false;
            ReselectBagItemByUuid(prevUuid);
            MarkAutoSaveDirty();
            UpdateHoverItem();
            PlaySfx("forge_ok", 0f, -3f, 0);
            QueueRedraw();
            return true;
        }
        if (noBtn.HasPoint(mp) || closeGem.HasPoint(mp) || !box.HasPoint(mp))
        {
            _dismantleConfirmOpen = false;
            PlaySfx("ui_click", 0f, -5f, 0);
            QueueRedraw();
            return true;
        }
        return true;
    }

    private static float ScoreItemForUpgradeCheck(ItemInstance it, PlayerClass viewerClass)
    {
        if (it.Slot == EquipSlot.Weapon && it.Category == WeaponCategory.Bow)
            return it.Atk * 0.7f + (it.AttackSpeed - 1f) * 145f + it.BowRangeBonus * 140f + it.Crit * 210f + it.EffectiveMaxSockets * 10f + (it.IsGodWeapon ? 35f + it.InfuseLevel * 12f : 0f);
        if (it.Slot == EquipSlot.Weapon && it.Category == WeaponCategory.Arrow)
            return it.Atk * 1.45f + it.ArrowPierce * 22f + it.Crit * 180f + (it.WeaponSubKind == 0 ? 16f : 10f) + it.EffectiveMaxSockets * 10f + (it.IsGodWeapon ? 35f + it.InfuseLevel * 12f : 0f);
        float offStat = viewerClass == PlayerClass.Mage ? it.Mag * 1.4f + it.Atk * 0.25f : it.Atk * 1.4f + it.Mag * 0.25f;
        return offStat + it.Def * 1.1f + it.BonusHp * 0.16f + it.BonusMp * 0.12f + it.Crit * 190f + it.LifeSteal * 220f + it.BowRangeBonus * 125f + it.ArrowPierce * 22f + it.MoveSpeedBonus * 120f + it.EffectiveMaxSockets * 9f;
    }

    private bool IsBagItemUpgradeForViewer(ItemInstance candidate, PlayerEntity? viewer, int pIdx)
    {
        if (viewer == null || _world.IsItemEquippedByAnyPlayer(candidate.Uuid)) return false;
        ItemInstance? cur = null;
        if (candidate.Slot == EquipSlot.Weapon)
        {
            if (candidate.IsOffHandOnly)
                cur = GetEquippedItemInSlot(pIdx, EquipSlot.Weapon, true);
            else
                cur = GetEquippedItemInSlot(pIdx, EquipSlot.Weapon, false);
        }
        else if (viewer.EquippedGear.TryGetValue(candidate.Slot, out var eqId) && !string.IsNullOrEmpty(eqId))
        {
            cur = _world.SharedInventory.FirstOrDefault(x => x.Uuid == eqId);
        }
        if (cur == null)
        {
            if (candidate.Slot == EquipSlot.Weapon && candidate.IsOffHandOnly && viewer.Class != PlayerClass.Archer)
            {
                var lo = viewer.Loadouts[viewer.ActiveLoadoutIndex];
                if (lo.IsTwoHanded) return false;
            }
            return true;
        }
        return ScoreItemForUpgradeCheck(candidate, viewer.Class) > ScoreItemForUpgradeCheck(cur, viewer.Class) + 3.5f;
    }
}
