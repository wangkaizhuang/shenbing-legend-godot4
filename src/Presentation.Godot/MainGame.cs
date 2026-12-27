using Godot;
using ShenbingLegend.Core.Simulation;

namespace ShenbingLegend.Presentation.Godot;

public partial class MainGame : Node2D
{
    private enum ScreenMode { Title, Playing, ForgeModal, BagModal, PetModal, WorldMapModal, SaveLoadModal, KeybindModal, ShopModal }

    private sealed class FloatingText
    {
        public Vector2 Pos;
        public Vector2 PrevPos;
        public Vector2 Vel = new(0f, -1.15f);
        public float TextWidth = 36f;
        public string Text = "";
        public Color Color;
        public float Scale = 1f;
        public int TicksLeft = 50;
        public int MaxTicks = 48;
    }

    private void SpawnFloatingCombatText(float worldX, float worldY, string label, Color col, float fScale, int fTicks, bool allowFan = true)
    {
        if (_floats.Count >= 48) _floats.RemoveAt(0);
        int ptSz = Math.Clamp((int)(13.5f * Math.Clamp(fScale, 0.85f, 1.65f) * 1.12f), 11, 24);
        float textW = _font != null
            ? MathF.Max(24f, _font.GetStringSize(label, HorizontalAlignment.Left, -1, ptSz).X)
            : MathF.Max(24f, label.Length * ptSz * 0.75f);
        int fanSlot = allowFan ? ((_floats.Count % 5) - 2) : 0;
        float fx = worldX + fanSlot * 14f - textW * 0.5f;
        float fy = worldY;
        float sepY = 17.5f * MathF.Max(1f, fScale * 0.88f);
        for (int shifts = 0; shifts < 8; shifts++)
        {
            bool hit = false;
            for (int fi = Math.Max(0, _floats.Count - 20); fi < _floats.Count; fi++)
            {
                var other = _floats[fi];
                bool overlapX = fx < other.Pos.X + other.TextWidth + 6f && (fx + textW + 6f) > other.Pos.X;
                if (overlapX && MathF.Abs(other.Pos.Y - fy) < sepY)
                {
                    fy -= sepY;
                    hit = true;
                    break;
                }
            }
            if (!hit) break;
        }
        Vector2 fStart = new(fx, fy);
        float fanVx = allowFan ? (fanSlot * 0.22f) : 0f;
        _floats.Add(new FloatingText
        {
            Pos = fStart,
            PrevPos = fStart,
            Vel = new Vector2(fanVx, fScale >= 1.35f ? -1.45f : -1.15f),
            TextWidth = textW,
            Text = label,
            Color = col,
            Scale = fScale,
            TicksLeft = fTicks,
            MaxTicks = fTicks
        });
    }

    private sealed class VfxBurst
    {
        public string Kind = "";
        public string Text = "";
        public Vector2 Pos;
        public float Radius;
        public float AngleRad;
        public int Facing = 1;
        public int Ticks;
        public int MaxTicks = 18;
    }

    private sealed class VfxParticle
    {
        public Vector2 Pos;
        public Vector2 PrevPos;
        public Vector2 Vel;
        public float Gravity;
        public float Size;
        public Color Color;
        public int TicksLeft;
        public int MaxTicks;
    }

    private sealed class AfterimageGhost
    {
        public Texture2D Sheet = null!;
        public int FrameIdx;
        public int TotalFrames = 5;
        public Vector2 FootPos;
        public float DrawSize;
        public bool FlipH;
        public Color Tint;
        public int TicksLeft;
        public int MaxTicks;
    }

    private SimulationWorld _world = new();
    private readonly InputRouter _input = new();
    private ScreenMode _mode = ScreenMode.Title;

    private PlayerClass _selectedClass = PlayerClass.Mage;
    private PlayerClass _selectedP2Class = PlayerClass.Swordsman;
    private bool _coopMode = false;
    private int _saveDeleteConfirmSlot = 0;
    private static readonly Rect2 BtnTitleP2ClassRect = new(768f, 608f, 176f, 34f);
    private static readonly Rect2 BtnSaveDelConfirmOkRect = new(476f, 434f, 148f, 38f);
    private static readonly Rect2 BtnSaveDelConfirmCancelRect = new(656f, 434f, 148f, 38f);
    private bool _useLuckyGem = false;
    private bool _codexModalOpen = false;
    private bool _onboardingHintDismissed = false;
    private readonly Vector2[] _plaqueBuf8 = new Vector2[8];
    private readonly Vector2[] _plaqueBuf9 = new Vector2[9];
    private string _forgeMessage = "按 [Enter] 强化当前武器，按 [L] 切换幸运宝石，按 [F/Esc] 返回战斗";

    private float _camX = 0f;
    private float _shakeMag = 0f;
    private ulong _lastCritShakeMs = 0;
    private float _hudPlayerHpTrail = 1f;
    private float _hudPet1HpTrail = 1f;
    private float _hudPet2HpTrail = 1f;
    private float _hudPlayer2HpTrail = 1f;
    private float _hudBossHpTrail = 1f;
    private Vector2 _worldRenderOffset = Vector2.Zero;
    private Transform2D _activeWorldXf = Transform2D.Identity;
    private sealed class LootFeedEntry { public string Text = ""; public Color DotColor; public int TicksLeft = 210; }
    private readonly List<FloatingText> _floats = new();
    private readonly List<LootFeedEntry> _lootFeed = new();
    private bool _settingsMenuOpen = false;
    private readonly List<VfxBurst> _bursts = new();
    private readonly List<VfxParticle> _particles = new();
    private readonly List<AfterimageGhost> _ghosts = new();
    private readonly Dictionary<int, List<Vector2>> _orbTrails = new();
    private readonly HashSet<int> _lockedIds = new();
    private readonly Dictionary<int, int> _attackAnimTicks = new();
    private readonly Dictionary<int, int> _attackAnimMaxTicks = new();
    private readonly Dictionary<int, float> _walkPhase = new();
    private readonly Dictionary<int, int> _walkStopGraceTicks = new();

    private Font _font = null!;
    private Texture2D? _texSwordsman;
    private Texture2D? _texMage;
    private Texture2D? _sheetSwordsman;
    private Image? _baseSwordsmanImg, _baseMageImg, _maskSwordsmanImg, _maskMageImg;
    private Image? _pdHelmetT1Img, _pdHelmetT2Img, _pdHelmetT3Img, _pdHelmetT4Img;
    private Texture2D? _texHelmetT1, _texHelmetT2, _texHelmetT3, _texHelmetT4;
    private Texture2D? _texWpGreatswordLegend, _texWpSwordEpic, _texWpStaffLegend;
    private readonly Dictionary<int, Texture2D> _equippedSheetCache = new();
    private Texture2D? _sheetMage;
    private Texture2D? _sheetSlime;
    private Texture2D? _sheetMushroom;
    private Texture2D? _sheetRabbit;
    private Texture2D? _sheetTreant;
    private Texture2D? _sheetSnake;
    private Texture2D? _sheetMonkey;
    private Texture2D? _sheetGolem;
    private Texture2D? _sheetShadow;
    private Texture2D? _sheetElemental;
    private Texture2D? _sheetBossMushroom;
    private Texture2D? _sheetBossStrongRabbit;
    private Texture2D? _sheetBossBaDaLu;
    private Texture2D? _sheetBossTreantKing;
    private Texture2D? _sheetBossRedEyeSnake;
    private Texture2D? _sheetBossMonkeyKing;
    private Texture2D? _sheetBossStoneGolem;
    private Texture2D? _sheetBossDarkAssassin;
    private Texture2D? _sheetBossElementalLord;
    private Texture2D? _texSpiritMoon;
    private Texture2D? _texSpiritWater;
    private readonly Texture2D?[] _texSpiritStoneForms  = new Texture2D?[4];
    private readonly Texture2D?[] _texSpiritMoonForms   = new Texture2D?[4];
    private readonly Texture2D?[] _texSpiritWaterForms  = new Texture2D?[4];
    private readonly Texture2D?[] _texSpiritDragonForms  = new Texture2D?[4];
    private readonly Texture2D?[] _texSpiritTigerForms   = new Texture2D?[4];
    private readonly Texture2D?[] _texSpiritDragonSheets = new Texture2D?[4];
    private readonly Texture2D?[] _texSpiritTigerSheets  = new Texture2D?[4];
    private readonly Texture2D?[] _texSpiritStoneHurtForms = new Texture2D?[4];
    private readonly Texture2D?[] _texSpiritMoonHurtForms  = new Texture2D?[4];
    private readonly Texture2D?[] _texSpiritWaterHurtForms = new Texture2D?[4];
    private Texture2D? _vfxPetHurtEmoteSheet;
    private Texture2D? _vfxPfxStunStars;
    private Texture2D? _vfxPfxBluntHit;
    private Texture2D? _texSpiritStone;
    private Texture2D? _texBgGrassland;
    private Texture2D? _texBgForestSwamp;
    private Texture2D? _texBgRockTotem;
    private Texture2D? _texBgElementalCastle;
    private Texture2D? _vfxHeavySlash;
    private Texture2D? _vfxWhirlwind;
    private Texture2D? _vfxThrust;
    private Texture2D? _vfxEarthShatter;
    private Texture2D? _vfxEarthSpike;
    private Texture2D? _vfxFirePillar;
    private Texture2D? _vfxBlink;
    private Texture2D? _vfxPortal;
    private Texture2D? _vfxPetStoneRoll;
    private Texture2D? _vfxPetStoneFist;
    private Texture2D? _vfxPetStoneFan;
    private Texture2D? _vfxPetStoneQuake;
    private Texture2D? _vfxPetMoonDew;
    private Texture2D? _vfxPetMoonSpear;
    private Texture2D? _vfxPetMoonPrism;
    private Texture2D? _vfxPetMoonRing;
    private Texture2D? _vfxPetWaterSprout;
    private Texture2D? _vfxPetWaterLotus;
    private Texture2D? _vfxPetWaterShield;
    private Texture2D? _vfxPetDragonBreath;
    private Texture2D? _vfxPetDragonTornado;
    private Texture2D? _vfxPetTigerClaw;
    private Texture2D? _vfxPetTigerWheel;
    private Texture2D? _vfxPetTigerRoar;
    private Texture2D? _tileGroundGrass, _tilePlatGrass;
    private Texture2D? _tileGroundForest, _tilePlatForest;
    private Texture2D? _tileGroundRock, _tilePlatRock;
    private Texture2D? _tileGroundCastle, _tilePlatCastle;
    private Texture2D? _propBlacksmithNpc, _propKeeperNpc;
    private Texture2D? _vfxStarWheel;
    private Texture2D? _vfxHitImpact;
    private Texture2D? _texWpSword;
    private Texture2D? _texWpGreatsword;
    private Texture2D? _texWpShield;
    private Texture2D? _texWpWand;
    private Texture2D? _texWpTome;
    private Texture2D? _texWpStaff;
    private Texture2D? _eqHelmet, _eqArmor, _eqCape, _eqBoots, _eqRing;
    private Texture2D? _texUiBagPanel;
    private Texture2D? _texUiSlotLock;
    private Texture2D? _texUiForgePanel;
    private Texture2D? _texUiTitleScreen;
    private Texture2D? _texMatCrystalLow;
    private Texture2D? _texMatCrystalMid;
    private Texture2D? _texMatCrystalHigh;
    private Texture2D? _texMatLuckyGem;
    private Texture2D? _texLootCoin;
    private Texture2D? _texGemAtk;
    private Texture2D? _texGemMag;
    private Texture2D? _texGemCrit;
    private Texture2D? _texGemCritDmg;
    private Texture2D? _texGemHpDef;
    private Texture2D? _texGemDef;
    private Texture2D? _texGemMp;
    private Texture2D? _texGemSpd;
    private Texture2D? _texUiModalFrame;
    private int _forgeTab = 0; // 0 = 装备强化, 1 = 宝石镶嵌
    private int _forgeGemTierTab = 1; // 1 = 1阶, 2 = 2阶, 3 = 3阶
    private static readonly Rect2 BtnForgeTabEnhRect = new(702f, 192f, 80f, 28f);
    private static readonly Rect2 BtnForgeTabGemRect = new(788f, 192f, 80f, 28f);
    private static readonly Rect2 BtnForgeGemT1Rect  = new(702f, 244f, 58f, 24f);
    private static readonly Rect2 BtnForgeGemT2Rect  = new(766f, 244f, 58f, 24f);
    private static readonly Rect2 BtnForgeGemT3Rect  = new(830f, 244f, 58f, 24f);
    private static readonly Rect2 BtnForgeOpenResetRect = new(774f, 486f, 128f, 36f);
    private int _bagMatSubTab = 0; // 0 = 强化晶石, 1 = 属性镶嵌宝石 (switched via top [晶石]/[宝石] bookmark tabs!)
    private int _bagGemTierTab = 1; // 1 = 1阶, 2 = 2阶, 3 = 3阶
    private static readonly Rect2 BtnBagGemT1Rect   = new(700f, 196f, 64f, 25f);
    private static readonly Rect2 BtnBagGemT2Rect   = new(770f, 196f, 64f, 25f);
    private static readonly Rect2 BtnBagGemT3Rect   = new(840f, 196f, 64f, 25f);
    private static Rect2 GetBagCrystalCardRect(int mi) => new(702f + (mi % 2) * 192f, 212f + (mi / 2) * 96f, 184f, 84f);
    // Right-click context menu on equipment
    private string? _ctxMenuItemUuid = null;
    private Vector2 _ctxMenuPos = Vector2.Zero;
    private bool _ctxMenuFromPaperDoll = false;
    private EquipSlot _ctxMenuSlot = EquipSlot.Weapon;
    private bool _ctxMenuIsLeft = false;
    private int _ctxMenuPlayerIdx = 0;
    // Dual-mode Equipment Reset Confirmation Modal (aligned to sculpted ui_modal_frame.png)
    private string? _resetModalItemUuid = null;
    private bool _resetOptEnhance = true;
    private bool _resetOptGems = true;
    private static readonly Rect2 BtnResetCloseRect     = new(889f, 182f, 44f, 44f);
    private static readonly Rect2 BtnResetOptEnhRect    = new(414f, 260f, 444f, 62f);
    private static readonly Rect2 BtnResetOptGemsRect   = new(414f, 330f, 444f, 62f);
    private static readonly Rect2 BtnResetConfirmOkRect = new(466f, 472f, 160f, 38f);
    private static readonly Rect2 BtnResetConfirmNoRect = new(654f, 472f, 160f, 38f);
    private static readonly Vector2 ForgePanelPos = new(0f, 0f);
    private static readonly Vector2 ForgePanelSize = new(1280f, 720f);
    private static readonly Rect2 BtnForgeCloseRect = new(1006f, 88f, 70f, 70f);
    private static readonly Rect2 BtnForgeGemRect   = new(413f, 356f, 60f, 60f);
    private static readonly Rect2 BtnForgeDoRect    = new(718f, 484f, 138f, 38f);
    private static readonly Vector2[] ForgeCrystalCenters =
    {
        new(316f, 272f),
        new(330f, 370f),
        new(567f, 272f),
        new(553f, 371f)
    };
    private static readonly Rect2 BtnForgeCrystalMinusRect = new(896f, 358f, 30f, 26f);
    private static readonly Rect2 BtnForgeCrystalPlusRect  = new(934f, 358f, 30f, 26f);
    private static readonly float[] ForgeSlotXs     = { 359f, 442f, 526f, 609f, 692f, 775f, 859f };
    private int _forgeCrystalCount = 1;
    private Texture2D? _texUiPlayerHud;
    private Texture2D? _texUiPetHud;
    private Texture2D? _texUiBossHud;
    private Texture2D? _texUiWorldMap;
    private Texture2D? _texUiWorldMapScroll;
    private Texture2D? _texUiMapDiffClasp;
    private Texture2D? _texUiMapUtilClasp;
    private Texture2D? _texUiMapCloseRuby;
    private float _mapUiSec = 0f;
    private int _lastHoveredMapChapter = -1;
    private Texture2D? _texUiSettingsPanel;
    private readonly Texture2D?[] _texMapLandmark = new Texture2D?[13];
    private readonly Texture2D?[] _texMapLandmarkGlow = new Texture2D?[13];
    private readonly Image?[] _imgMapLandmark = new Image?[13];
    private readonly float[] _mapPuzzleLift = new float[13];
    private Texture2D? _iconSwHeavy;
    private Texture2D? _iconSwWhirl;
    private Texture2D? _iconSwThrust;
    private Texture2D? _iconSwEarth;
    private Texture2D? _iconMgSpike;
    private Texture2D? _iconMgFire;
    private Texture2D? _iconMgBlink;
    private Texture2D? _iconMgStar;
    private Texture2D? _iconPotHp;
    private Texture2D? _iconPotMp;

    private bool _enterPrev, _spacePrev, _leftPrev, _rightPrev, _tabPrev, _fPrev, _escPrev, _lPrev, _bPrev, _upPrev, _downPrev, _k1Prev, _k2Prev, _xPrev, _rPrev, _delPrev, _f5Prev, _f8Prev, _f9Prev, _gPrev, _oPrev, _pSwitchPrev, _p2SwitchPrev;

    // Local Save/Load & Toast state
    private SaveManager _saveManager = null!;
    private bool _hasLocalSave = false;
    private string _saveSummary = "";
    private bool _stageClearAutoSaved = false;
    private string _toastText = "";
    private Color _toastColor = new Color("#4ade80");
    private int _toastTicks = 0;

    // Audio Engine (Pooled SFX + Looping BGM)
    private bool _audioMuted = false;
    private bool _demoRecordMode = false;
    private int _demoTick = 0;
    private AudioStreamPlayer? _bgmPlayer;
    private readonly AudioStreamPlayer[] _sfxPool = new AudioStreamPlayer[10];
    private int _sfxCursor = 0;
    private int _sfxPlayedThisTick = 0;
    private readonly Dictionary<string, AudioStream> _sfxBank = new();
    private readonly Dictionary<string, ulong> _sfxLastPlayedMs = new();

    private static readonly Rect2 BtnTitleModeRect = new(526f, 608f, 228f, 34f);
    private static readonly Rect2 BtnTitleStartRect = new(469f, 661f, 166f, 44f);
    private static readonly Rect2 BtnTitleLoadRect = new(645f, 661f, 166f, 44f);
    private static readonly Rect2 BtnTitleKeybindRect = new(405f, 656f, 52f, 52f);
    private static readonly Rect2 BtnTitleMuteRect = new(824f, 658f, 50f, 50f);
    private static readonly Rect2 BtnTitleSwordsmanArch = new(146f, 206f, 300f, 396f);
    private static readonly Rect2 BtnTitleMageArch = new(834f, 206f, 300f, 396f);
    private static readonly Rect2 BtnHudGearRect = new(682f, 10f, 40f, 40f);
    private static readonly Rect2 SettingsPanelRect = new(497f, 112f, 286f, 396f);
    private static readonly Rect2 BtnSettingsCloseRect = new(747f, 124f, 28f, 28f);
    private Rect2 GetTitleModeRect() => BtnTitleModeRect;
    private static Rect2 GetTitleP2ClassRect() => BtnTitleP2ClassRect;
    private static Rect2 GetBagGemSlotRect(int gi) => new(706f + (gi % 4) * 93f, 236f + (gi / 4) * 134f, 87f, 124f);
    private static readonly Rect2 BtnHudInfHeroRect = new(534f, 196f, 212f, 46f);
    private static readonly Rect2 BtnHudPetSurvRect = new(534f, 252f, 212f, 46f);
    private static readonly Rect2 BtnHudInfPetRect = new(534f, 308f, 212f, 46f);
    private static readonly Rect2 BtnHudSaveRect = new(534f, 366f, 101f, 28f);
    private static readonly Rect2 BtnHudLoadRect = new(645f, 366f, 101f, 28f);
    private static readonly Rect2 BtnHudReturnMapRect = new(534f, 400f, 101f, 28f);
    private static readonly Rect2 BtnHudReturnTownRect = new(645f, 400f, 101f, 28f);
    private static readonly Rect2 BtnHudMuteRect = new(578f, 434f, 124f, 28f);
    private static readonly Rect2 BtnFailRetryRect = new(478f, 430f, 152f, 38f);
    private static readonly Rect2 BtnFailTownRect = new(650f, 430f, 152f, 38f);
    private static readonly Rect2 WorldMapDiffClaspRect = new(452f, 4f, 468f, 72f);
    private static readonly Rect2 WorldMapUtilClaspRect = new(184f, 16f, 236f, 56f);
    private static Rect2 GetWorldMapDifficultyTabRect(int idx) => new(WorldMapDiffClaspRect.Position.X + 34f + idx * 104f, WorldMapDiffClaspRect.Position.Y + 19f, 89f, 35f);
    private static readonly Rect2 BtnMapNightmareRect = new(452f + 34f + 3 * 104f, 4f + 19f, 89f, 35f); // aliases Hell (idx 3)
    private static readonly Rect2 BtnMapCodexRect     = new(184f + 30f, 16f + 8f, 82f, 30f);
    private static readonly Rect2 BtnMapUnlockAllRect = new(184f + 125f, 16f + 8f, 82f, 30f);
    private static readonly Rect2 BtnMapCloseRect     = new(1196f, 20f, 54f, 54f);
    private static readonly Rect2 BtnBagLoadoutSwapRect = new(510f, 155f, 94f, 24f);
    private static readonly Rect2 BtnForgeTab0ResetRect = new(864f, 484f, 76f, 38f);
    private static readonly Rect2 BtnCodexCloseRect   = new(1010f, 118f, 56f, 56f);
    private static readonly Rect2 PetModalFrameRect   = new(114f, 22f, 1076f, 676f);
    private static readonly Rect2 LargeModalFrameRect = new(66f, 18f, 1148f, 684f);
    private static Rect2 GetModalRubyCloseRect(Rect2 panel)
        => new(panel.Position.X + panel.Size.X * 0.902f - 29f, panel.Position.Y + panel.Size.Y * 0.145f - 29f, 58f, 58f);
    private static readonly Rect2 BtnForgeStripPrevRect = new(320f, 610f, 28f, 38f);
    private static readonly Rect2 BtnForgeStripNextRect = new(932f, 610f, 28f, 38f);

    // ─── Separated 3-Bar Bottom Combat HUD & Minimap Quick-Menu Helpers (Single Source of Truth) ───
    private const float HudBottomDockScale = 0.62f;
    private const float HudBottomDockY = 626f;

    private static Rect2 GetHudSkillDockRect(int playerIndex)
    {
        float w = 594f * HudBottomDockScale; // 368.28px
        float h = 148f * HudBottomDockScale; // 91.76px
        float x = playerIndex == 0 ? 14f : (1280f - 14f - w);
        return new Rect2(x, HudBottomDockY, w, h);
    }

    private static Rect2 GetHudSkillSlotRect(int playerIndex, int skillIndex)
    {
        float s = HudBottomDockScale;
        Rect2 dock = GetHudSkillDockRect(playerIndex);
        float sz = 72f * s;
        return new Rect2(dock.Position.X + (138f + skillIndex * 82f) * s, dock.Position.Y + 38f * s, sz, sz);
    }

    private static Rect2 GetHudSkillUpgradeRect(int playerIndex, int skillIndex)
    {
        Rect2 sr = GetHudSkillSlotRect(playerIndex, skillIndex);
        return new Rect2(sr.End.X - 15f, sr.Position.Y - 14f, 16f, 16f);
    }

    private static Rect2 GetHudItemDockRect(bool isCoop)
    {
        float s = HudBottomDockScale;
        float w = (isCoop ? 426f : 262f) * s; // 264.12px (2P) or 162.44px (1P)
        float h = 148f * s;
        return new Rect2(640f - w * 0.5f, HudBottomDockY, w, h);
    }

    private static Rect2 GetHudItemSlotRect(int slotIndex, bool isCoop)
    {
        float s = HudBottomDockScale;
        Rect2 dock = GetHudItemDockRect(isCoop);
        float sz = 72f * s;
        return new Rect2(dock.Position.X + (54f + slotIndex * 82f) * s, dock.Position.Y + 38f * s, sz, sz);
    }

    private Rect2 GetQuickDockTileRect(int idx)
    {
        bool hasBoss = _world.Enemies.Any(e => e.IsBoss && !e.Dead);
        float trayY = hasBoss ? 226f : 148f;
        const float tileW = 42f, tileH = 44f, gap = 3f;
        float startX = 1268f - (6 * tileW + 5 * gap);
        return new Rect2(startX + idx * (tileW + gap), trayY, tileW, tileH);
    }

    // Sculpted Open-Grimoire Bag Modal (aligned pixel-perfect to 1280x720 ui_bag_panel.png)
    private static readonly Vector2 BagPanelPos = new(0f, 0f);
    private static readonly Vector2 BagPanelSize = new(1280f, 720f);
    private static readonly Rect2 BtnBagCloseRect = new(1116f, 67f, 72f, 72f);
    private static Rect2 GetHeroSideBookmarkHitRect(int pi, int activePi, float panelLeftX, float topY)
    {
        float cardX = pi == activePi ? (panelLeftX - 99f) : (panelLeftX - 86f);
        return new Rect2(cardX, topY + pi * 102f, panelLeftX - cardX, 94f);
    }
    private static readonly Rect2 BagPetSlotRect  = new(540f, 490f, 64f, 64f);
    private static readonly Rect2 BtnBagTabEquipRect   = new(683f, 136f, 81f, 38f);
    // Unified 5-button bottom carved-wood toolbar (一键整理 / 卖白装 / 一键出售 / 多选出售 / 批量拆解)
    private static readonly Rect2 BtnBagActionSortRect      = new(704f, 600f, 71f, 28f);
    private static readonly Rect2 BtnBagActionSellWhiteRect = new(779f, 600f, 67f, 28f);
    private static readonly Rect2 BtnBagActionBatchSellRect = new(850f, 600f, 71f, 28f);
    private static readonly Rect2 BtnBagActionMultiSellRect = new(925f, 600f, 71f, 28f);
    private static readonly Rect2 BtnBagTabSortRect     = BtnBagActionSortRect;
    private static readonly Rect2 BtnBagTabSellRect     = BtnBagActionMultiSellRect;
    private static readonly Rect2 BtnBagSellConfirmRect = new(902f, 601f, 94f, 27f);
    private static readonly Rect2 BtnBagSellCancelRect  = new(1001f, 601f, 68f, 27f);
    private static readonly Rect2 BtnBagPagePrevRect    = new(724f, 574f, 26f, 21f);
    private static readonly Rect2 BtnBagPageNextRect    = new(1028f, 574f, 26f, 21f);
    private static Rect2 GetBagPageBtnRect(int pageIdx) => new(753.5f + pageIdx * 27.3f, 574f, 24.5f, 21f);

    // Click-to-select Sell Mode & Bag Slot Gold-Unlock Modal state
    private bool _sellSelectMode = false;
    private readonly HashSet<string> _sellSelectedUuids = new();
    private bool _bagUnlockConfirmOpen = false;
    private int _bagUnlockClickedSlot = -1;

    // Shared Pet System Modal (48-slot multi-page grid bag supporting duplicate captures!) & Grand Acquisition Banner state
    private ScreenMode _petReturnMode = ScreenMode.Playing;
    private int _petViewPlayer = 0;
    private int _petBagPage = 0;
    private int _petSelectedIdx = 0;
    private string _petAcquireBannerText = "";
    private string _petAcquireBannerLineId = "";
    private int _petAcquireBannerTicks = 0;
    private static readonly Rect2 BtnPetCloseRect   = new(1055f, 91f, 58f, 58f);
    private bool _exitPortalLatched = false;
    private bool _stageFailAutoSaved = false;

    private static readonly Rect2 BtnPetDeployRect   = new(194f, 506f, 144f, 31f);
    private static readonly Rect2 BtnPetFeedExpRect  = new(344f, 506f, 146f, 31f);
    private static readonly Rect2 BtnPetFeedStarRect = new(194f, 542f, 144f, 31f);
    private static readonly Rect2 BtnPetReleaseRect  = new(344f, 542f, 146f, 31f);
    private static readonly Rect2 BtnPetBatchModeRect    = new(1008f, 156f, 90f, 27f);
    private static readonly Rect2 BtnPetBatchConfirmRect = new(896f, 534f, 112f, 30f);
    private static readonly Rect2 BtnPetBatchCancelRect  = new(1016f, 534f, 84f, 30f);
    private static readonly Rect2 BtnPetPagePrevRect = new(548f, 536f, 34f, 26f);
    private static readonly Rect2 BtnPetPageNextRect = new(702f, 536f, 34f, 26f);
    private bool _petReleaseSelectMode = false;
    private readonly HashSet<string> _petReleaseSelectedIds = new();
    private bool _petReleaseConfirmOpen = false;
    private readonly List<string> _petReleaseConfirmIds = new();
    private static readonly Rect2 BtnPetRelConfirmOkRect = new(466f, 472f, 160f, 38f);
    private static readonly Rect2 BtnPetRelConfirmNoRect = new(654f, 472f, 160f, 38f);
    private string? _petCtxSpiritId = null;
    private Vector2 _petCtxPos = Vector2.Zero;
    private const float PetCtxW = 168f;
    private const float PetCtxItemH = 32f;
    private Rect2 GetPetCtxMenuRect() => new(_petCtxPos.X, _petCtxPos.Y, PetCtxW, 44f + 3 * PetCtxItemH);
    private Rect2 GetPetCtxOptionRect(int idx) => new(_petCtxPos.X + 16f, _petCtxPos.Y + 24f + idx * PetCtxItemH, PetCtxW - 32f, PetCtxItemH - 2f);
    private static Rect2 GetPetPageBtnRect(int pg) => new(590f + pg * 36f, 536f, 30f, 26f);
    private static Rect2 GetPetCellRect(int i)
    {
        int col = i % 4;
        int row = i / 4;
        return new Rect2(548f + col * 142f, 200f + row * 80f, 132f, 72f);
    }
    private int _bagViewPlayer = 0;
    private int _bagTab = 0; // 0 = Equipment (Page 1/2), 1 = Materials & Enhancement Crystals
    private int _bagSelectedMatIdx = 0;
    private int _pendingSellMode = 0; // 0=none, 1=sell selected item, 2=scalable vertical rarity batch sell
    private string _pendingSellSummary = "";
    private readonly HashSet<Rarity> _sellSelectedRarities = new() { Rarity.Common };
    private static readonly Rarity[] BatchSellRarityOrder = { Rarity.Common, Rarity.Uncommon, Rarity.Rare, Rarity.Epic, Rarity.Legend };
    private static readonly Rect2 BtnSellQuickLowRect     = new(414f, 224f, 148f, 28f);
    private static readonly Rect2 BtnSellQuickClearRect   = new(570f, 224f, 104f, 28f);
    private static readonly Rect2 BtnSellConfirmOkRect    = new(470f, 488f, 152f, 38f);
    private static readonly Rect2 BtnSellConfirmCancelRect = new(658f, 488f, 152f, 38f);
    private static Rect2 GetBatchSellRowRect(int rowIdx) => new(414f, 260f + rowIdx * 36f, 452f, 32f);

    // Multi-slot Save/Load (造梦西游3 style) & Keybind modal state
    private ScreenMode _modalReturnMode = ScreenMode.Playing;
    private int _activeSaveSlot = 1;
    private int _autoSaveDebounceTicks = 0;
    private double _periodicAutoSaveTimerSec = 0.0;
    public const double PeriodicAutoSaveIntervalSec = 30.0;
    private int _bossPhase2BannerTicks = 0;
    private string _bossPhase2BannerText = "";
    private ScreenMode _prevScreenMode = ScreenMode.Title;
    private void MarkAutoSaveDirty() { if (_world.Players.Count > 0) _autoSaveDebounceTicks = 45; }
    private readonly SaveDataV2?[] _slotPeeks = new SaveDataV2?[SaveManager.MaxSlots];
    private readonly bool[] _slotCorrupt = new bool[SaveManager.MaxSlots];
    private readonly bool[] _slotNewerVersion = new bool[SaveManager.MaxSlots];
    private readonly bool[] _slotRecovered = new bool[SaveManager.MaxSlots];
    private int _bagSwitchPulseTicks = 0;
    private const string DefaultBagGuideMsg = "悬浮查看属性 · 点击/拖拽穿戴 · 右键菜单 · [Tab]切换1P/2P刷新可用状态";

    private static (Rect2 Card, Rect2 BtnLoad, Rect2 BtnDel) GetSaveSlotLayout(int slot)
    {
        int idx = Math.Clamp(slot - 1, 0, SaveManager.MaxSlots - 1);
        int col = idx % 5;
        int row = idx / 5;
        float cx = 144f + col * 201f;
        float cy = 146f + row * 222f;
        return (
            new Rect2(cx, cy, 190f, 212f),
            new Rect2(cx + 10f, cy + 164f, 106f, 32f),
            new Rect2(cx + 122f, cy + 164f, 58f, 32f)
        );
    }

    private static (bool CanWear, bool ClassOk, bool LevelOk, string ShortBadge, string DetailReason) EvaluateItemWearability(ItemInstance item, PlayerEntity? viewer)
    {
        if (viewer == null)
            return (true, true, true, "", "");
        bool classOk = EquipmentCatalog.CanClassWear(item, viewer.Class);
        bool levelOk = viewer.Level >= item.LevelReq;
        if (!classOk)
        {
            bool mageCan = EquipmentCatalog.CanClassWear(item, PlayerClass.Mage);
            string shortTag = mageCan ? "限法" : "限剑";
            string reqClass = mageCan ? "星灵法师" : "疾风剑圣";
            string detail = !levelOk
                ? $"仅限 {reqClass} 穿戴（且需 Lv.{item.LevelReq}）"
                : $"仅限 {reqClass} 穿戴";
            return (false, false, levelOk, shortTag, detail);
        }
        if (!levelOk)
        {
            return (false, true, false, $"Lv.{item.LevelReq}", $"等级不足（需 Lv.{item.LevelReq}，当前 Lv.{viewer.Level}）");
        }
        return (true, true, true, "", "");
    }

    private void SwitchBagViewPlayer(int targetIdx)
    {
        if (_world.Players.Count <= 1) return;
        int clamped = Math.Clamp(targetIdx, 0, _world.Players.Count - 1);
        if (_bagViewPlayer != clamped)
            _bagSwitchPulseTicks = 22;
        _bagViewPlayer = clamped;
        _ctxMenuItemUuid = null;
        ResetPotionTransientState();
        var vp = _world.Players[clamped];
        string clsLabel = vp.Class == PlayerClass.Mage ? "星灵法师" : "疾风剑圣";
        int wearCnt = 0;
        for (int i = 0; i < _world.SharedInventory.Count; i++)
        {
            if (EvaluateItemWearability(_world.SharedInventory[i], vp).CanWear)
                wearCnt++;
        }
        _bagMessage = $"已切换至 {clamped + 1}P {clsLabel}(Lv.{vp.Level}) · 背包可用状态已刷新（可穿戴 {wearCnt}/{_world.SharedInventory.Count} 件）";
        PlaySfx("ui_click", 0f, -4f, 0);
        UpdateHoverItem();
        QueueRedraw();
    }
    private int _keybindTab = 0; // 0 = 1P, 1 = 2P
    private string? _rebindingActionId = null;
    private string _keyConfigPath = "";
    private static readonly Rect2 BtnModalCloseRect = new(1072f, 88f, 60f, 60f);
    private static readonly Rect2 BtnKbTabP1Rect = new(156f, 144f, 92f, 28f);
    private static readonly Rect2 BtnKbTabP2Rect = new(256f, 144f, 92f, 28f);
    private static readonly Rect2 BtnKbResetRect = new(944f, 144f, 106f, 28f);
    private static Rect2 GetKeybindRowBtnRect(float rx, float ry) => new(rx + 324f, ry + 4.5f, 120f, 30f);
    private int _bagSelectedIdx = 0;
    private int _bagPage = 0;
    private string? _dragItemUuid;
    private string? _dragItemPressUuid;
    private Vector2 _dragItemPressPos;
    private int _dragFromPaperDollPlayer = -1;
    private EquipSlot _dragFromSlot = EquipSlot.Weapon;
    private bool _dragFromLeftHand = false;
    private float _prevCamX;
    private float _renderInterpFrac = 1f;
    private float _simRenderSec = 0f;
    private readonly Vector2[] _prevHeroPos = new Vector2[4];
    private readonly bool[] _prevHeroPosValid = new bool[4];
    private readonly Dictionary<int, Vector2> _prevEnemyPos = new();
    private readonly Dictionary<string, Vector2> _prevPetPos = new();
    private readonly Dictionary<int, Vector2> _prevProjPos = new();
    private readonly Dictionary<int, Vector2> _prevOrbPos = new();
    private readonly Dictionary<int, Vector2> _prevLootPos = new();
    private readonly Dictionary<string, bool> _petMovingState = new();

    private Vector2 GetInterpVec<TKey>(Dictionary<TKey, Vector2> prevMap, TKey key, Vec2 cur) where TKey : notnull
    {
        Vector2 cv = new(cur.X, cur.Y);
        if (_renderInterpFrac >= 0.999f || !prevMap.TryGetValue(key, out Vector2 pv))
            return cv;
        if (MathF.Abs(cv.X - pv.X) > 64f || MathF.Abs(cv.Y - pv.Y) > 64f)
            return cv;
        return pv.Lerp(cv, _renderInterpFrac);
    }

    private sealed class DyingEnemyGhost
    {
        public Vector2 FootPos;
        public bool IsBoss;
        public BossKind BossKind;
        public MobVisualKind VisualKind;
        public int Facing;
        public string Name = "";
        public int TicksLeft;
        public int MaxTicks;
    }
    private readonly List<DyingEnemyGhost> _dyingEnemies = new(24);
    private readonly EnemyEntity _ghostLookupDummy = new();
    private ItemInstance? _hoverItem;
    private Vector2 _mousePos = Vector2.Zero;
    private string _bagMessage = DefaultBagGuideMsg;

    public override void _Ready()
    {
        _font = new SystemFont
        {
            FontNames = new[] { "Microsoft YaHei", "SimHei", "PingFang SC", "Noto Sans CJK SC", "Segoe UI", "Arial" },
            Antialiasing = TextServer.FontAntialiasing.Gray
        };

        _texSwordsman = LoadSprite("res://assets/sprites/hero_swordsman.png");
        _texMage = LoadSprite("res://assets/sprites/hero_mage.png");
        _sheetSwordsman = LoadSprite("res://assets/sprites/hero_swordsman_sheet.png");
        _sheetMage = LoadSprite("res://assets/sprites/hero_mage_sheet.png");
        _baseSwordsmanImg = _sheetSwordsman?.GetImage();
        _baseMageImg = _sheetMage?.GetImage();
        _maskSwordsmanImg = LoadSprite("res://assets/sprites/hero_swordsman_mask.png")?.GetImage();
        _maskMageImg = LoadSprite("res://assets/sprites/hero_mage_mask.png")?.GetImage();
        _texHelmetT1 = LoadSprite("res://assets/sprites/pd_helmet_t1_iron.png");
        _texHelmetT2 = LoadSprite("res://assets/sprites/pd_helmet_knight.png");
        _texHelmetT3 = LoadSprite("res://assets/sprites/pd_helmet_t3_horned.png");
        _texHelmetT4 = LoadSprite("res://assets/sprites/pd_helmet_t4_crown.png");
        _pdHelmetT1Img = _texHelmetT1?.GetImage();
        _pdHelmetT2Img = _texHelmetT2?.GetImage();
        _pdHelmetT3Img = _texHelmetT3?.GetImage();
        _pdHelmetT4Img = _texHelmetT4?.GetImage();
        _texWpGreatswordLegend = LoadSprite("res://assets/sprites/wp_greatsword_legend.png");
        _texWpSwordEpic = LoadSprite("res://assets/sprites/wp_sword_epic.png");
        LoadNewGearSprites();
        _texWpStaffLegend = LoadSprite("res://assets/sprites/wp_staff_legend.png");
        _sheetSlime = LoadSprite("res://assets/sprites/enemy_slime_sheet.png");
        _sheetMushroom = LoadSprite("res://assets/sprites/enemy_mushroom_sheet.png");
        _sheetRabbit = LoadSprite("res://assets/sprites/enemy_rabbit_sheet.png");
        _sheetTreant = LoadSprite("res://assets/sprites/enemy_treant_sheet.png");
        _sheetSnake = LoadSprite("res://assets/sprites/enemy_snake_sheet.png");
        _sheetMonkey = LoadSprite("res://assets/sprites/enemy_monkey_sheet.png");
        _sheetGolem = LoadSprite("res://assets/sprites/enemy_golem_sheet.png");
        _sheetShadow = LoadSprite("res://assets/sprites/enemy_shadow_sheet.png");
        _sheetElemental = LoadSprite("res://assets/sprites/enemy_elemental_sheet.png");
        _sheetBossMushroom = LoadSprite("res://assets/sprites/boss_mushroom_king_sheet.png");
        _sheetBossStrongRabbit = LoadSprite("res://assets/sprites/boss_strong_rabbit_sheet.png");
        _sheetBossBaDaLu = LoadSprite("res://assets/sprites/boss_badalu_sheet.png");
        _sheetBossTreantKing = LoadSprite("res://assets/sprites/boss_treant_king_sheet.png");
        _sheetBossRedEyeSnake = LoadSprite("res://assets/sprites/boss_red_eye_snake_sheet.png");
        _sheetBossMonkeyKing = LoadSprite("res://assets/sprites/boss_monkey_king_sheet.png");
        _sheetBossStoneGolem = LoadSprite("res://assets/sprites/boss_stone_golem_sheet.png");
        _sheetBossDarkAssassin = LoadSprite("res://assets/sprites/boss_dark_assassin_sheet.png");
        _sheetBossElementalLord = LoadSprite("res://assets/sprites/boss_elemental_lord_sheet.png");
        _texSpiritStone = LoadSprite("res://assets/sprites/spirit_stone_golem.png");
        _texSpiritMoon = LoadSprite("res://assets/sprites/spirit_purple_moon.png");
        _texSpiritWater = LoadSprite("res://assets/sprites/spirit_water_fairy.png");
        for (int fi = 0; fi < 4; fi++)
        {
            _texSpiritStoneForms[fi]  = LoadSprite($"res://assets/sprites/spirit_stone_{fi + 1}.png")  ?? _texSpiritStone;
            _texSpiritMoonForms[fi]   = LoadSprite($"res://assets/sprites/spirit_moon_{fi + 1}.png")   ?? _texSpiritMoon;
            _texSpiritWaterForms[fi]  = LoadSprite($"res://assets/sprites/spirit_water_{fi + 1}.png")  ?? _texSpiritWater;
            _texSpiritDragonForms[fi]  = LoadSprite($"res://assets/sprites/spirit_dragon_{fi + 1}.png")       ?? _texSpiritDragonForms[0];
            _texSpiritTigerForms[fi]   = LoadSprite($"res://assets/sprites/spirit_tiger_{fi + 1}.png")        ?? _texSpiritTigerForms[0];
            _texSpiritDragonSheets[fi] = LoadSprite($"res://assets/sprites/spirit_dragon_{fi + 1}_sheet.png") ?? _texSpiritDragonSheets[0];
            _texSpiritTigerSheets[fi]  = LoadSprite($"res://assets/sprites/spirit_tiger_{fi + 1}_sheet.png")  ?? _texSpiritTigerSheets[0];
            _texSpiritStoneHurtForms[fi] = LoadSprite($"res://assets/sprites/spirit_stone_{fi + 1}_hurt.png") ?? _texSpiritStoneForms[fi];
            _texSpiritMoonHurtForms[fi]  = LoadSprite($"res://assets/sprites/spirit_moon_{fi + 1}_hurt.png")  ?? _texSpiritMoonForms[fi];
            _texSpiritWaterHurtForms[fi] = LoadSprite($"res://assets/sprites/spirit_water_{fi + 1}_hurt.png") ?? _texSpiritWaterForms[fi];
        }
        _vfxPetHurtEmoteSheet = LoadSprite("res://assets/sprites/vfx_pet_hurt_emote_sheet.png");
        _vfxPfxStunStars = LoadSprite("res://assets/sprites/vfx_pfx_stun_stars.png");
        _vfxPfxBluntHit = LoadSprite("res://assets/sprites/vfx_pfx_blunt_hit.png");
        _texBgGrassland = LoadSprite("res://assets/sprites/bg_grassland.png");
        _texBgForestSwamp = LoadSprite("res://assets/sprites/bg_forest_swamp.png");
        _texBgRockTotem = LoadSprite("res://assets/sprites/bg_rock_totem.png");
        _texBgElementalCastle = LoadSprite("res://assets/sprites/bg_elemental_castle.png");
        _vfxHeavySlash = LoadSprite("res://assets/sprites/vfx_heavy_slash.png");
        _vfxWhirlwind = LoadSprite("res://assets/sprites/vfx_whirlwind.png");
        _vfxThrust = LoadSprite("res://assets/sprites/vfx_thrust.png");
        _vfxEarthShatter = LoadSprite("res://assets/sprites/vfx_earth_shatter.png");
        _vfxEarthSpike = LoadSprite("res://assets/sprites/vfx_earth_spike.png");
        _vfxFirePillar = LoadSprite("res://assets/sprites/vfx_fire_pillar.png");
        _vfxBlink = LoadSprite("res://assets/sprites/vfx_blink.png");
        _vfxPortal = LoadSprite("res://assets/sprites/vfx_portal.png");
        _vfxPetStoneRoll = LoadSprite("res://assets/sprites/vfx_pet_stone_roll.png");
        _vfxPetStoneFist = LoadSprite("res://assets/sprites/vfx_pet_stone_fist.png");
        _vfxPetStoneFan = LoadSprite("res://assets/sprites/vfx_pet_stone_fan.png");
        _vfxPetStoneQuake = LoadSprite("res://assets/sprites/vfx_pet_stone_quake.png");
        _vfxPetMoonDew = LoadSprite("res://assets/sprites/vfx_pet_moon_dew.png");
        _vfxPetMoonSpear = LoadSprite("res://assets/sprites/vfx_pet_moon_spear.png");
        _vfxPetMoonPrism = LoadSprite("res://assets/sprites/vfx_pet_moon_prism.png");
        _vfxPetMoonRing = LoadSprite("res://assets/sprites/vfx_pet_moon_ring.png");
        _vfxPetWaterSprout = LoadSprite("res://assets/sprites/vfx_pet_water_sprout.png");
        _vfxPetWaterLotus = LoadSprite("res://assets/sprites/vfx_pet_water_lotus.png");
        _vfxPetWaterShield = LoadSprite("res://assets/sprites/vfx_pet_water_shield.png");
        _vfxPetDragonBreath = LoadSprite("res://assets/sprites/vfx_pet_dragon_breath.png");
        _vfxPetDragonTornado = LoadSprite("res://assets/sprites/vfx_pet_dragon_tornado.png");
        _vfxPetTigerClaw = LoadSprite("res://assets/sprites/vfx_pet_tiger_claw.png");
        _vfxPetTigerWheel = LoadSprite("res://assets/sprites/vfx_pet_tiger_wheel.png");
        _vfxPetTigerRoar = LoadSprite("res://assets/sprites/vfx_pet_tiger_roar.png");
        _tileGroundGrass = LoadSprite("res://assets/sprites/tile_ground_grass.png");
        _tilePlatGrass = LoadSprite("res://assets/sprites/tile_plat_grass.png");
        _tileGroundForest = LoadSprite("res://assets/sprites/tile_ground_forest.png");
        _tilePlatForest = LoadSprite("res://assets/sprites/tile_plat_forest.png");
        _tileGroundRock = LoadSprite("res://assets/sprites/tile_ground_rock.png");
        _tilePlatRock = LoadSprite("res://assets/sprites/tile_plat_rock.png");
        _tileGroundCastle = LoadSprite("res://assets/sprites/tile_ground_castle.png");
        _tilePlatCastle = LoadSprite("res://assets/sprites/tile_plat_castle.png");
        _propBlacksmithNpc = LoadSprite("res://assets/sprites/prop_blacksmith_npc.png");
        _propKeeperNpc = LoadSprite("res://assets/sprites/prop_keeper_npc.png");
        _vfxStarWheel = LoadSprite("res://assets/sprites/vfx_star_wheel.png");
        _vfxHitImpact = LoadSprite("res://assets/sprites/vfx_hit_impact_solid.png");
        _texWpSword = LoadSprite("res://assets/sprites/wp_sword.png");
        _texWpGreatsword = LoadSprite("res://assets/sprites/wp_greatsword.png");
        _texWpShield = LoadSprite("res://assets/sprites/wp_shield.png");
        _texWpWand = LoadSprite("res://assets/sprites/wp_wand.png");
        _texWpTome = LoadSprite("res://assets/sprites/wp_tome.png");
        _eqHelmet = LoadSprite("res://assets/sprites/eq_helmet.png");
        _eqArmor = LoadSprite("res://assets/sprites/eq_armor.png");
        _eqCape = LoadSprite("res://assets/sprites/eq_cape.png");
        _eqBoots = LoadSprite("res://assets/sprites/eq_boots.png");
        _eqRing = LoadSprite("res://assets/sprites/eq_ring.png");
        _texUiBagPanel = LoadSprite("res://assets/sprites/ui_bag_panel.png");
        _texUiSlotLock = LoadSprite("res://assets/sprites/ui_slot_lock.png");
        _texUiForgePanel = LoadSprite("res://assets/sprites/ui_forge_panel.png");
        _texUiTitleScreen = LoadSprite("res://assets/sprites/ui_title_screen.png");
        _texMatCrystalLow = LoadSprite("res://assets/sprites/mat_crystal_low.png");
        _texMatCrystalMid = LoadSprite("res://assets/sprites/mat_crystal_mid.png");
        _texMatCrystalHigh = LoadSprite("res://assets/sprites/mat_crystal_high.png");
        _texMatLuckyGem = LoadSprite("res://assets/sprites/mat_lucky_gem.png");
        _texLootCoin = LoadSprite("res://assets/sprites/loot_gold_coin.png");
        _texGemAtk = LoadSprite("res://assets/sprites/gem_atk.png");
        _texGemMag = LoadSprite("res://assets/sprites/gem_mag.png");
        _texGemCrit = LoadSprite("res://assets/sprites/gem_crit.png");
        _texGemCritDmg = LoadSprite("res://assets/sprites/gem_critdmg.png");
        _texGemHpDef = LoadSprite("res://assets/sprites/gem_hpdef.png");
        _texGemDef = LoadSprite("res://assets/sprites/gem_def.png");
        _texGemMp = LoadSprite("res://assets/sprites/gem_mp.png");
        _texGemSpd = LoadSprite("res://assets/sprites/gem_spd.png");
        _texUiModalFrame = LoadSprite("res://assets/sprites/ui_modal_frame.png");
        _texWpStaff = LoadSprite("res://assets/sprites/wp_staff.png");
        _texUiPlayerHud = LoadSprite("res://assets/sprites/ui_hud_player_panel.png");
        _texUiPetHud = LoadSprite("res://assets/sprites/ui_hud_pet_panel.png");
        _texUiBossHud = LoadSprite("res://assets/sprites/ui_hud_boss_panel.png");
        LoadPotionUiAssets();
        LoadFusionAssets();
        _texUiWorldMap = null; // retired draft asset; active world map uses _texUiWorldMapScroll
        _texUiWorldMapScroll = LoadSprite("res://assets/sprites/ui_world_map_scroll.png");
        _texUiMapDiffClasp = LoadSprite("res://assets/sprites/ui_map_difficulty_clasp.png");
        _texUiMapUtilClasp = LoadSprite("res://assets/sprites/ui_map_utility_clasp.png");
        _texUiMapCloseRuby = LoadSprite("res://assets/sprites/ui_map_close_ruby.png");
        _texUiSettingsPanel = LoadSprite("res://assets/sprites/ui_settings_panel.png");
        for (int ci = 0; ci < 13; ci++)
        {
            _texMapLandmark[ci] = LoadSprite($"res://assets/sprites/map_landmark_{ci}.png");
            _texMapLandmarkGlow[ci] = LoadSprite($"res://assets/sprites/map_landmark_glow_{ci}.png");
            _imgMapLandmark[ci] = _texMapLandmark[ci]?.GetImage();
        }
        _iconSwHeavy = LoadSprite("res://assets/sprites/icon_sw_heavy_slash.png");
        _iconSwWhirl = LoadSprite("res://assets/sprites/icon_sw_whirlwind.png");
        _iconSwThrust = LoadSprite("res://assets/sprites/icon_sw_thrust.png");
        _iconSwEarth = LoadSprite("res://assets/sprites/icon_sw_earth_shatter.png");
        _iconMgSpike = LoadSprite("res://assets/sprites/icon_mg_earth_spike.png");
        _iconMgFire = LoadSprite("res://assets/sprites/icon_mg_fire_pillar.png");
        _iconMgBlink = LoadSprite("res://assets/sprites/icon_mg_blink.png");
        _iconMgStar = LoadSprite("res://assets/sprites/icon_mg_star_wheel.png");
        _iconPotHp = LoadSprite("res://assets/sprites/icon_potion_hp.png");
        _iconPotMp = LoadSprite("res://assets/sprites/icon_potion_mp.png");

        string saveDir = System.IO.Path.Combine(OS.GetUserDataDir(), "saves");
        _saveManager = new SaveManager(saveDir);
        _keyConfigPath = System.IO.Path.Combine(saveDir, "keybindings.json");
        _input.LoadFromFile(_keyConfigPath);
        RefreshSaveSummary();
        InitAudio();
        if (System.Environment.GetEnvironmentVariable("SHENBING_DEMO_RECORD") == "1")
            _demoRecordMode = true;
        foreach (var arg in OS.GetCmdlineUserArgs())
            if (arg == "--demo-record") _demoRecordMode = true;
        InitAutoUpdater();
        InitGearAuditIfEnabled();
        InitCombatAuditIfEnabled();
        InitFusionAuditIfEnabled();
    }



    private void InitAudio()
    {
        for (int i = 0; i < _sfxPool.Length; i++)
        {
            var sp = new AudioStreamPlayer();
            AddChild(sp);
            _sfxPool[i] = sp;
        }

        string[] sfxKeys =
        {
            "slash", "heavy_slash", "earth_shatter", "magic_cast", "blink",
            "hit", "crit", "block", "pickup_coin", "pickup_loot",
            "heal", "levelup", "forge_ok", "forge_fail", "ui_click"
        };
        foreach (var k in sfxKeys)
        {
            string resPath = $"res://assets/audio/sfx_{k}.wav";
            if (ResourceLoader.Exists(resPath))
            {
                var st = GD.Load<AudioStream>(resPath);
                if (st != null) _sfxBank[k] = st;
            }
        }

        _bgmPlayer = new AudioStreamPlayer { VolumeDb = -13f };
        AddChild(_bgmPlayer);
        string bgmPath = "res://assets/audio/bgm_adventure.wav";
        if (ResourceLoader.Exists(bgmPath))
        {
            var bgm = GD.Load<AudioStream>(bgmPath);
            if (bgm is AudioStreamWav wav)
            {
                wav.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
                wav.LoopBegin = 0;
                wav.LoopEnd = wav.Data.Length / 2;
            }
            if (bgm != null)
            {
                _bgmPlayer.Stream = bgm;
                _bgmPlayer.Finished += () => { if (!_audioMuted && _bgmPlayer != null) _bgmPlayer.Play(); };
                _bgmPlayer.Play();
            }
        }
    }

    private void PlaySfx(string key, float pitchJitter = 0.05f, float volDb = -4f, ulong minGapMs = 35)
    {
        if (_audioMuted || !_sfxBank.TryGetValue(key, out var stream)) return;
        if (key != "ui_click" && _sfxPlayedThisTick >= 3) return;
        ulong now = Time.GetTicksMsec();
        if (_sfxLastPlayedMs.TryGetValue(key, out ulong last) && now - last < minGapMs) return;
        _sfxLastPlayedMs[key] = now;
        if (key != "ui_click") _sfxPlayedThisTick++;

        AudioStreamPlayer? player = null;
        for (int i = 0; i < _sfxPool.Length; i++)
        {
            int idx = (_sfxCursor + i) % _sfxPool.Length;
            if (!_sfxPool[idx].Playing)
            {
                player = _sfxPool[idx];
                _sfxCursor = (idx + 1) % _sfxPool.Length;
                break;
            }
        }
        if (player == null)
        {
            player = _sfxPool[_sfxCursor];
            _sfxCursor = (_sfxCursor + 1) % _sfxPool.Length;
        }
        player.Stream = stream;
        player.VolumeDb = volDb;
        player.PitchScale = pitchJitter > 0f ? 1f + (float)GD.RandRange(-pitchJitter, pitchJitter) : 1f;
        player.Play();
    }

    private void ToggleAudioMute()
    {
        _audioMuted = !_audioMuted;
        if (_bgmPlayer != null)
        {
            if (_audioMuted) _bgmPlayer.Stop();
            else if (_bgmPlayer.Stream != null) _bgmPlayer.Play();
        }
        ShowToast(_audioMuted ? "已静音 (按 F8 恢复音效)" : "已开启音效与背景音乐", _audioMuted ? new Color("#94a3b8") : new Color("#4ade80"));
        if (!_audioMuted) PlaySfx("ui_click", 0f, -5f, 0);
    }

    private void ShowToast(string msg, Color color)
    {
        _toastText = msg;
        _toastColor = color;
        _toastTicks = 180;
        QueueRedraw();
    }

    private void RefreshSaveSummary()
    {
        _hasLocalSave = false;
        _saveSummary = "";
        for (int s = 1; s <= SaveManager.MaxSlots; s++)
        {
            var (peekData, status) = _saveManager.LoadWithStatus("standard", s);
            _slotPeeks[s - 1] = status is SaveLoadStatus.Ok or SaveLoadStatus.RecoveredFromBackup ? peekData : null;
            _slotCorrupt[s - 1] = status == SaveLoadStatus.Corrupt;
            _slotNewerVersion[s - 1] = status == SaveLoadStatus.NewerVersion;
            _slotRecovered[s - 1] = status == SaveLoadStatus.RecoveredFromBackup;
            if (_slotPeeks[s - 1] != null && !_hasLocalSave)
            {
                _hasLocalSave = true;
                _saveSummary = _saveManager.TryPeekSummary("standard", s) ?? $"存档{s}可用";
            }
        }
    }

    private void OpenSaveLoadModal(ScreenMode returnTo)
    {
        CancelAllHeroCharges();
        RefreshSaveSummary();
        _modalReturnMode = returnTo;
        _settingsMenuOpen = false;
        _mode = ScreenMode.SaveLoadModal;
        if (returnTo == ScreenMode.Playing) _world.IsPaused = true;
        PlaySfx("ui_click", 0f, -5f, 0);
        QueueRedraw();
    }

    private void OpenKeybindModal(ScreenMode returnTo)
    {
        CancelAllHeroCharges();
        _modalReturnMode = returnTo;
        _rebindingActionId = null;
        _settingsMenuOpen = false;
        _mode = ScreenMode.KeybindModal;
        if (returnTo == ScreenMode.Playing) _world.IsPaused = true;
        PlaySfx("ui_click", 0f, -5f, 0);
        QueueRedraw();
    }

    private void SaveGameToSlot(int slot, bool isAuto = false, bool silent = false)
    {
        if (_world.Players.Count == 0) return;
        try
        {
            _activeSaveSlot = Math.Clamp(slot, 1, SaveManager.MaxSlots);
            var data = _world.ExportSaveData("standard");
            _saveManager.SaveAtomic(data, _activeSaveSlot);
            _slotPeeks[_activeSaveSlot - 1] = data;
            _slotCorrupt[_activeSaveSlot - 1] = false;
            _slotNewerVersion[_activeSaveSlot - 1] = false;
            _slotRecovered[_activeSaveSlot - 1] = false;
            _hasLocalSave = true;
            if (!silent)
            {
                if (!isAuto) PlaySfx("pickup_loot", 0f, -4f, 0);
                string tag = isAuto ? $"自动保存至【存档{_activeSaveSlot}】" : $"已保存至【存档{_activeSaveSlot}】";
                ShowToast($"{tag} · 金币 {_world.SharedGold}G", new Color("#4ade80"));
            }
            else if (_toastTicks <= 0)
            {
                _toastText = $"已自动保存 · 存档 {_activeSaveSlot}";
                _toastColor = new Color("#86efac");
                _toastTicks = 75;
                QueueRedraw();
            }
        }
        catch
        {
            PlaySfx("forge_fail", 0f, -4f, 0);
            ShowToast("存档保存失败，请检查磁盘写入权限", new Color("#f87171"));
        }
    }

    private void SaveGameNow(bool isAuto = false)
    {
        if (_activeSaveSlot <= 0)
        {
            if (isAuto) return;
            OpenSaveLoadModal(ScreenMode.Playing);
            ShowToast("当前10个存档槽均已满，请先清空一个旧档位以启用自动存档", new Color("#fde047"));
            return;
        }
        SaveGameToSlot(_activeSaveSlot, isAuto, silent: false);
    }

    private void FlushPendingAutoSave(bool force = false)
    {
        if (_autoSaveDebounceTicks <= 0) return;
        if (!force && _mode != ScreenMode.Playing) return;
        _autoSaveDebounceTicks = 0;
        if (_activeSaveSlot > 0 && _world.Players.Count > 0 && !_demoRecordMode && !_gearAuditMode && !_combatAuditMode)
            SaveGameToSlot(_activeSaveSlot, isAuto: true, silent: true);
    }

    private ItemInstance? FindBagItemByUuid(string? uuid)
    {
        if (string.IsNullOrEmpty(uuid)) return null;
        for (int i = 0; i < _world.SharedInventory.Count; i++)
            if (_world.SharedInventory[i].Uuid == uuid) return _world.SharedInventory[i];
        return null;
    }

    private void ReselectBagItemByUuid(string? prevUuid)
    {
        if (_world.SharedInventory.Count == 0)
        {
            _bagSelectedIdx = 0;
            _bagPage = Math.Clamp(_bagPage, 0, SimulationWorld.TotalBagPages - 1);
            return;
        }
        var bagItems = _world.GetUnequippedBagItems();
        if (!string.IsNullOrEmpty(prevUuid))
        {
            for (int i = 0; i < _world.SharedInventory.Count; i++)
            {
                if (_world.SharedInventory[i].Uuid == prevUuid)
                {
                    _bagSelectedIdx = i;
                    int uIdx = bagItems.FindIndex(x => x.Uuid == prevUuid);
                    if (uIdx >= 0) _bagPage = Math.Clamp(uIdx / SimulationWorld.BagPageSize, 0, SimulationWorld.TotalBagPages - 1);
                    return;
                }
            }
        }
        _bagSelectedIdx = Math.Clamp(_bagSelectedIdx, 0, _world.SharedInventory.Count - 1);
        _bagPage = Math.Clamp(_bagPage, 0, SimulationWorld.TotalBagPages - 1);
    }

    private void ResetPresentationFx()
    {
        _floats.Clear();
        _bursts.Clear();
        _particles.Clear();
        _ghosts.Clear();
        _dyingEnemies.Clear();
        _orbTrails.Clear();
        _attackAnimTicks.Clear();
        _attackAnimMaxTicks.Clear();
        _walkPhase.Clear();
        _walkStopGraceTicks.Clear();
        _petMovingState.Clear();
        _prevEnemyPos.Clear();
        _prevPetPos.Clear();
        _prevProjPos.Clear();
        _prevOrbPos.Clear();
        _prevLootPos.Clear();
        Array.Clear(_prevHeroPosValid);
        _prevCamX = _camX;
        _renderInterpFrac = 1f;
        _shakeMag = 0f;
    }

    private void ResetBagTransientState()
    {
        _dragItemUuid = null;
        _dragItemPressUuid = null;
        _dragFromPaperDollPlayer = -1;
        _hoverItem = null;
        _ctxMenuItemUuid = null;
        _pendingSellMode = 0;
        _sellSelectMode = false;
        _sellSelectedUuids.Clear();
        _resetModalItemUuid = null;
        _bagDismantleMode = false;
        _bagDismantleSelected.Clear();
        _dismantleConfirmOpen = false;
        _dismantleConfirmSummary = "";
        _bagUnlockConfirmOpen = false;
        _bagUnlockClickedSlot = -1;
        ResetPotionTransientState();
    }

    private void LoadGameFromSlot(int slot)
    {
        var (data, status) = _saveManager.LoadWithStatus("standard", slot);
        if (status == SaveLoadStatus.NewerVersion)
        {
            PlaySfx("forge_fail", 0f, -4f, 0);
            ShowToast($"🔒 【存档{slot}】由更高版本游戏创建，已保护原档，请更新客户端", new Color("#fde047"));
            return;
        }
        if (status == SaveLoadStatus.Corrupt)
        {
            PlaySfx("forge_fail", 0f, -4f, 0);
            ShowToast($"⚠ 【存档{slot}】文件已损坏（校验失败），无法读取", new Color("#f87171"));
            return;
        }
        if (data == null || data.Players.Count == 0)
        {
            PlaySfx("forge_fail", 0f, -4f, 0);
            ShowToast($"【存档{slot}】为空，请先保存进度", new Color("#facc15"));
            return;
        }
        _activeSaveSlot = Math.Clamp(slot, 1, SaveManager.MaxSlots);
        _saveDeleteConfirmSlot = 0;
        _petSelectedIdx = 0;
        _petBagPage = 0;
        _petReleaseSelectMode = false;
        _petReleaseSelectedIds.Clear();
        _petReleaseConfirmOpen = false;
        _petReleaseConfirmIds.Clear();
        _petCtxSpiritId = null;
        _bagSelectedIdx = 0;
        _bagPage = 0;
        _shopSelectedGodUuid = null;
        ResetBagTransientState();
        _world = new SimulationWorld();
        _world.ApplySaveData(data);
        _coopMode = _world.Players.Count > 1;
        _selectedClass = _world.Players[0].Class;
        if (_world.Players.Count > 1) _selectedP2Class = _world.Players[1].Class;
        _camX = 0f;
        _simRenderSec = 0f;
        ResetPresentationFx();
        _hudPlayerHpTrail = 1f;
        _hudPlayer2HpTrail = 1f;
        _hudBossHpTrail = 1f;
        _stageClearAutoSaved = false;
        _autoSaveDebounceTicks = 0;
        _periodicAutoSaveTimerSec = 0.0;
        _input.ResetState();
        _mode = ScreenMode.Playing;
        _world.IsPaused = false;
        PlaySfx("pickup_loot", 0f, -4f, 0);
        ShowToast(status == SaveLoadStatus.RecoveredFromBackup ? $"已从备份恢复【存档{slot}】· 返回原色广场" : $"已读取【存档{slot}】· 返回原色广场", new Color("#38bdf8"));
    }

    private void LoadGameNow() => OpenSaveLoadModal(_mode == ScreenMode.Title ? ScreenMode.Title : ScreenMode.Playing);

    private static Texture2D? LoadSprite(string resPath)
    {
        if (ResourceLoader.Exists(resPath))
            return GD.Load<Texture2D>(resPath);
        if (global::Godot.FileAccess.FileExists(resPath))
        {
            byte[] bytes = global::Godot.FileAccess.GetFileAsBytes(resPath);
            if (bytes != null && bytes.Length > 0)
            {
                var pckImg = new Image();
                if (pckImg.LoadPngFromBuffer(bytes) == Error.Ok && !pckImg.IsEmpty())
                    return ImageTexture.CreateFromImage(pckImg);
            }
        }
        string absPath = ProjectSettings.GlobalizePath(resPath);
        if (System.IO.File.Exists(absPath))
        {
            var img = Image.LoadFromFile(absPath);
            if (img != null && !img.IsEmpty())
                return ImageTexture.CreateFromImage(img);
        }
        return null;
    }

    private static float EaseOutCubic(float t) => 1f - MathF.Pow(1f - Math.Clamp(t, 0f, 1f), 3f);
    private static float EaseOutBack(float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * MathF.Pow(t - 1f, 3f) + c1 * MathF.Pow(t - 1f, 2f);
    }

    private void StartNewGame()
    {
        _world = new SimulationWorld();
        _world.AddPlayer(_selectedClass, _selectedClass == PlayerClass.Mage ? "奥术法师" : "疾风剑圣");
        if (_coopMode)
        {
            var p2Cls = _selectedP2Class;
            _world.AddPlayer(p2Cls, p2Cls == PlayerClass.Mage ? "2P·星灵法师" : "2P·圣盾剑士");
        }
        _world.LoadChapter(0);
        _bagSelectedIdx = 0;
        _bagPage = 0;
        _shopSelectedGodUuid = null;
        _petSelectedIdx = 0;
        _petBagPage = 0;
        _petReleaseSelectMode = false;
        _petReleaseSelectedIds.Clear();
        _petReleaseConfirmOpen = false;
        _petReleaseConfirmIds.Clear();
        _petCtxSpiritId = null;
        _codexModalOpen = false;
        _hudPlayerHpTrail = 1f;
        _hudPlayer2HpTrail = 1f;
        _hudBossHpTrail = 1f;
        _camX = 0f;
        _simRenderSec = 0f;
        ResetPresentationFx();
        // Pick first empty save slot (1..10); if all 10 slots are occupied, set 0 so auto-save never overwrites Slot 1!
        int freeSlot = 0;
        for (int s = 1; s <= SaveManager.MaxSlots; s++)
        {
            if (!_saveManager.HasSave("standard", s)) { freeSlot = s; break; }
        }
        _activeSaveSlot = freeSlot;
        _autoSaveDebounceTicks = 0;
        _periodicAutoSaveTimerSec = 0.0;
        _input.ResetState();
        _stageClearAutoSaved = false;
        _mode = ScreenMode.Playing;
        if (_activeSaveSlot > 0 && !_demoRecordMode && !_gearAuditMode && !_combatAuditMode)
            SaveGameToSlot(_activeSaveSlot, isAuto: true, silent: true);
        else if (_activeSaveSlot == 0 && !_demoRecordMode && !_gearAuditMode && !_combatAuditMode)
            ShowToast("提示：10个存档槽已满，按 [F9] 清空任一旧档即可自动开启保存", new Color("#fde047"));
        PlaySfx("ui_click", 0f, -4f, 0);
    }

    private static readonly Rect2 BagGridAreaRect = new(686f, 186f, 406f, 396f);
    private static readonly Rect2 BtnPrevPageRect  = BtnBagPagePrevRect;
    private static readonly Rect2 BtnNextPageRect  = BtnBagPageNextRect;
    private static readonly Rect2 BtnSortBagRect   = BtnBagTabSortRect;
    private static readonly Rect2 BtnSellSelRect   = BtnBagSellConfirmRect;
    private static readonly Rect2 BtnSellWhiteRect = BtnBagActionSellWhiteRect;

    public override void _Input(InputEvent @event)
    {
        if (HandleUpdateModalInput(@event)) return;
        if (@event is InputEventKey potIk && HandlePotionBagKeyboard(potIk)) return;
        if (_mode == ScreenMode.KeybindModal && _rebindingActionId != null && @event is InputEventKey ik && ik.Pressed && !ik.Echo)
        {
            Key pk = ik.PhysicalKeycode != Key.None ? ik.PhysicalKeycode : ik.Keycode;
            if (pk == Key.Escape)
            {
                _escPrev = true;
                _rebindingActionId = null;
                ShowToast("已取消改键", new Color("#cbd5e1"));
            }
            else if (pk != Key.None)
            {
                string? warn = _input.SetKey(_rebindingActionId, pk);
                _input.SaveToFile(_keyConfigPath);
                PlaySfx("pickup_loot", 0f, -5f, 0);
                if (warn != null)
                    ShowToast($"键位已设为 [{InputRouter.FormatKeyName(pk)}]（⚠ {warn}）", new Color("#fbbf24"));
                else
                    ShowToast($"键位已更新为 [{InputRouter.FormatKeyName(pk)}]", new Color("#4ade80"));
                _rebindingActionId = null;
            }
            QueueRedraw();
            return;
        }
        if (_mode == ScreenMode.Playing && !_world.IsPaused && !_settingsMenuOpen && @event is InputEventKey playIk && !playIk.Echo)
        {
            Key pk = playIk.PhysicalKeycode != Key.None ? playIk.PhysicalKeycode : playIk.Keycode;
            if (pk != Key.None)
                _input.NotifyKeyEvent(pk, playIk.Pressed);
        }

        if (@event is InputEventMouseButton rmbPet && rmbPet.Pressed && rmbPet.ButtonIndex == MouseButton.Right && _mode == ScreenMode.PetModal)
        {
            if (_petReleaseConfirmOpen) return;
            Vector2 rmp = rmbPet.Position;
            int rpStart = _petBagPage * 16;
            for (int i = 0; i < 16; i++)
            {
                int idx = rpStart + i;
                if (idx < _world.SharedOwnedSpirits.Count && GetPetCellRect(i).HasPoint(rmp))
                {
                    _petSelectedIdx = idx;
                    _petCtxSpiritId = _world.SharedOwnedSpirits[idx].Id;
                    _petCtxPos = new Vector2(Math.Clamp(rmp.X + 6f, 168f, 960f), Math.Clamp(rmp.Y + 6f, 144f, 492f));
                    PlaySfx("ui_click", 0f, -5f, 0);
                    QueueRedraw();
                    return;
                }
            }
            _petCtxSpiritId = null;
            QueueRedraw();
            return;
        }
        if (@event is InputEventMouseButton mbGlobal && mbGlobal.ButtonIndex == MouseButton.Left && mbGlobal.Pressed)
        {
            Vector2 mp = mbGlobal.Position;
            if (_mode == ScreenMode.Title)
            {
                if (BtnTitleUpdateRect.HasPoint(mp)) { OpenUpdateModal(); return; }
                if (GetTitleModeRect().HasPoint(mp)) { _coopMode = !_coopMode; PlaySfx("ui_click", 0f, -5f, 0); QueueRedraw(); return; }
                if (_coopMode && GetTitleP2ClassRect().HasPoint(mp)) { _selectedP2Class = _selectedP2Class == PlayerClass.Mage ? PlayerClass.Swordsman : PlayerClass.Mage; PlaySfx("ui_click", 0f, -5f, 0); QueueRedraw(); return; }
                if (BtnTitleStartRect.HasPoint(mp)) { StartNewGame(); return; }
                if (BtnTitleLoadRect.HasPoint(mp)) { OpenSaveLoadModal(ScreenMode.Title); return; }
                if (BtnTitleKeybindRect.HasPoint(mp)) { OpenKeybindModal(ScreenMode.Title); return; }
                if (BtnTitleMuteRect.HasPoint(mp)) { ToggleAudioMute(); return; }
                if (BtnTitleSwordsmanArch.HasPoint(mp)) { _selectedClass = PlayerClass.Swordsman; PlaySfx("ui_click", 0f, -5f, 0); QueueRedraw(); return; }
                if (BtnTitleMageArch.HasPoint(mp)) { _selectedClass = PlayerClass.Mage; PlaySfx("ui_click", 0f, -5f, 0); QueueRedraw(); return; }
                return;
            }
            if (_mode == ScreenMode.ShopModal)
            {
                HandleShopModalClick(mp);
                return;
            }
            if (_mode == ScreenMode.PetModal)
            {
                int vpi = Math.Clamp(_petViewPlayer, 0, Math.Max(0, _world.Players.Count - 1));
                // 0a) Handle Pet Release Secondary Confirmation Dialog first if open
                if (_petReleaseConfirmOpen)
                {
                    if (BtnPetRelConfirmOkRect.HasPoint(mp))
                    {
                        if (_petReleaseConfirmIds.Count == 1)
                        {
                            var r = _world.ReleaseSharedSpirit(_petReleaseConfirmIds[0]);
                            ShowToast(r.Message, r.Ok ? new Color("#fbbf24") : new Color("#fca5a5"));
                        }
                        else if (_petReleaseConfirmIds.Count > 1)
                        {
                            var res = _world.ReleaseSelectedSpirits(new HashSet<string>(_petReleaseConfirmIds));
                            ShowToast(res.Message, res.ReleasedCount > 0 ? new Color("#fbbf24") : new Color("#fca5a5"));
                        }
                        _petReleaseConfirmOpen = false;
                        _petReleaseConfirmIds.Clear();
                        _petReleaseSelectMode = false;
                        _petReleaseSelectedIds.Clear();
                        _petSelectedIdx = Math.Clamp(_petSelectedIdx, 0, Math.Max(0, _world.SharedOwnedSpirits.Count - 1));
                        _petBagPage = Math.Clamp(_petBagPage, 0, Math.Max(0, (_world.SharedOwnedSpirits.Count - 1) / 16));
                        PlaySfx("ui_click", 0f, -4f, 0);
                        QueueRedraw();
                        return;
                    }
                    if (BtnPetRelConfirmNoRect.HasPoint(mp) || BtnResetCloseRect.HasPoint(mp) || !new Rect2(330f, 140f, 620f, 440f).HasPoint(mp))
                    {
                        _petReleaseConfirmOpen = false;
                        _petReleaseConfirmIds.Clear();
                        PlaySfx("ui_click", 0f, -5f, 0);
                        QueueRedraw();
                        return;
                    }
                    return;
                }
                // 0) Handle Right-Click Context Menu first if open
                if (_petCtxSpiritId != null)
                {
                    var ctxSp = _world.SharedOwnedSpirits.FirstOrDefault(x => x.Id == _petCtxSpiritId);
                    if (ctxSp != null && GetPetCtxMenuRect().HasPoint(mp))
                    {
                        if (GetPetCtxOptionRect(0).HasPoint(mp))
                        {
                            var curPl = _world.Players.Count > vpi ? _world.Players[vpi] : null;
                            if (curPl != null && curPl.IsPetFusionBusy)
                            {
                                ShowToast("灵宠化铠合体期间无法切换或召回灵宠", new Color("#fca5a5"));
                            }
                            else
                            {
                                var curA = curPl?.ActiveSpirit;
                                if (curA != null && curA.Id == ctxSp.Id)
                                {
                                    var r = _world.RecallActiveSpirit(vpi);
                                    ShowToast(r.Message, r.Ok ? new Color("#cbd5e1") : new Color("#fca5a5"));
                                }
                                else
                                {
                                    var d = _world.DeploySharedSpirit(vpi, ctxSp.Id);
                                    ShowToast(d.Message, d.Ok ? new Color("#c084fc") : new Color("#fca5a5"));
                                }
                            }
                        }
                        else if (GetPetCtxOptionRect(1).HasPoint(mp))
                        {
                            OpenPetReleaseConfirm(new[] { ctxSp.Id });
                        }
                        else if (GetPetCtxOptionRect(2).HasPoint(mp))
                        {
                            _petReleaseSelectMode = true;
                            _petReleaseSelectedIds.Clear();
                            if (!_world.Players.Any(pl => pl.ActiveSpirit?.Id == ctxSp.Id))
                                _petReleaseSelectedIds.Add(ctxSp.Id);
                            ShowToast("已进入批量放生模式：点击勾选多只宠物后点「确认放生」", new Color("#fde047"));
                        }
                        _petCtxSpiritId = null;
                        PlaySfx("ui_click", 0f, -4f, 0);
                        QueueRedraw();
                        return;
                    }
                    _petCtxSpiritId = null;
                    QueueRedraw();
                    return;
                }
                if (BtnPetCloseRect.HasPoint(mp) || GetModalRubyCloseRect(PetModalFrameRect).HasPoint(mp))
                {
                    _petReleaseConfirmOpen = false;
                    _petReleaseConfirmIds.Clear();
                    _petReleaseSelectMode = false;
                    _petReleaseSelectedIds.Clear();
                    _petCtxSpiritId = null;
                    _mode = _petReturnMode;
                    if (_mode == ScreenMode.Playing) _world.IsPaused = false;
                    PlaySfx("ui_click", 0f, -5f, 0);
                    QueueRedraw();
                    return;
                }
                if (_world.Players.Count > 1 && GetHeroSideBookmarkHitRect(0, vpi, 134f, 150f).HasPoint(mp))
                {
                    _petViewPlayer = 0;
                    PlaySfx("ui_click", 0f, -5f, 0);
                    QueueRedraw();
                    return;
                }
                if (_world.Players.Count > 1 && GetHeroSideBookmarkHitRect(1, vpi, 134f, 150f).HasPoint(mp))
                {
                    _petViewPlayer = 1;
                    PlaySfx("ui_click", 0f, -5f, 0);
                    QueueRedraw();
                    return;
                }
                // Batch Release Mode toggle & Confirm/Cancel
                if (BtnPetBatchModeRect.HasPoint(mp))
                {
                    _petReleaseSelectMode = !_petReleaseSelectMode;
                    _petReleaseSelectedIds.Clear();
                    ShowToast(_petReleaseSelectMode ? "批量放生模式：点击未出战宠物多选，点「确认放生」清除" : "已退出批量放生模式", new Color("#fde047"));
                    PlaySfx("ui_click", 0f, -5f, 0);
                    QueueRedraw();
                    return;
                }
                if (_petReleaseSelectMode && BtnPetBatchConfirmRect.HasPoint(mp))
                {
                    OpenPetReleaseConfirm(_petReleaseSelectedIds);
                    PlaySfx("ui_click", 0f, -4f, 0);
                    QueueRedraw();
                    return;
                }
                if (_petReleaseSelectMode && BtnPetBatchCancelRect.HasPoint(mp))
                {
                    _petReleaseSelectMode = false;
                    _petReleaseSelectedIds.Clear();
                    PlaySfx("ui_click", 0f, -5f, 0);
                    QueueRedraw();
                    return;
                }
                // Pagination buttons (3 pages x 16 = 48 slots)
                if (BtnPetPagePrevRect.HasPoint(mp))
                {
                    _petBagPage = Math.Max(0, _petBagPage - 1);
                    PlaySfx("ui_click", 0f, -5f, 0);
                    QueueRedraw();
                    return;
                }
                if (BtnPetPageNextRect.HasPoint(mp))
                {
                    _petBagPage = Math.Min(2, _petBagPage + 1);
                    PlaySfx("ui_click", 0f, -5f, 0);
                    QueueRedraw();
                    return;
                }
                for (int pg = 0; pg < 3; pg++)
                {
                    if (GetPetPageBtnRect(pg).HasPoint(mp))
                    {
                        _petBagPage = pg;
                        PlaySfx("ui_click", 0f, -5f, 0);
                        QueueRedraw();
                        return;
                    }
                }
                // Grid cell selection (or multi-select toggle in Batch Release Mode!)
                int pStart = _petBagPage * 16;
                for (int i = 0; i < 16; i++)
                {
                    int idx = pStart + i;
                    if (idx < _world.SharedOwnedSpirits.Count && GetPetCellRect(i).HasPoint(mp))
                    {
                        var clickedSp = _world.SharedOwnedSpirits[idx];
                        _petSelectedIdx = idx;
                        if (_petReleaseSelectMode)
                        {
                            if (_world.Players.Any(pl => pl.ActiveSpirit?.Id == clickedSp.Id))
                            {
                                ShowToast($"【{clickedSp.Name}】正在出战中，无法勾选放生", new Color("#fca5a5"));
                                PlaySfx("ui_click", 0f, -6f, 0);
                            }
                            else if (!_petReleaseSelectedIds.Remove(clickedSp.Id))
                            {
                                _petReleaseSelectedIds.Add(clickedSp.Id);
                                PlaySfx("ui_click", 0f, -4f, 0);
                            }
                            else
                            {
                                PlaySfx("ui_click", 0f, -5f, 0);
                            }
                            QueueRedraw();
                            return;
                        }
                        PlaySfx("ui_click", 0f, -5f, 0);
                        QueueRedraw();
                        return;
                    }
                }
                // Left panel Deploy/Recall & Release buttons
                if (_petSelectedIdx >= 0 && _petSelectedIdx < _world.SharedOwnedSpirits.Count)
                {
                    var selSp = _world.SharedOwnedSpirits[_petSelectedIdx];
                    if (BtnPetDeployRect.HasPoint(mp))
                    {
                        bool ownerAlive = _world.Players.Count <= vpi || _world.Players[vpi].State != HfState.Dead;
                        bool ownerFusing = _world.Players.Count > vpi && _world.Players[vpi].IsPetFusionBusy;
                        if (!ownerAlive || ownerFusing)
                        {
                            ShowToast(ownerFusing ? "灵宠化铠合体期间无法切换或召回灵宠" : "角色阵亡期间无法调整出战灵宠", new Color("#fca5a5"));
                            PlaySfx("forge_fail", 0f, -5f, 0);
                            QueueRedraw();
                            return;
                        }
                        var curActive = _world.Players.Count > vpi ? _world.Players[vpi].ActiveSpirit : null;
                        if (curActive != null && curActive.Id == selSp.Id)
                        {
                            var r = _world.RecallActiveSpirit(vpi);
                            ShowToast(r.Message, new Color("#cbd5e1"));
                        }
                        else
                        {
                            var d = _world.DeploySharedSpirit(vpi, selSp.Id);
                            if (d.Ok && d.Spirit != null)
                                ShowToast(d.Message, new Color("#c084fc"));
                        }
                        PlaySfx("ui_click", 0f, -4f, 0);
                        QueueRedraw();
                        return;
                    }
                    if (BtnPetFeedExpRect.HasPoint(mp))
                    {
                        bool useCrystalFallback = _world.SpiritEnergy < 45 && (_world.LowCrystals > 0 || _world.MidCrystals > 0 || _world.HighCrystals > 0);
                        var feedRes = _world.FeedSpiritExp(selSp.Id, useCrystalFallback);
                        if (feedRes.Ok) MarkAutoSaveDirty();
                        ShowToast(feedRes.Message, feedRes.Ok ? new Color("#86efac") : new Color("#fca5a5"));
                        PlaySfx(feedRes.Ok ? "levelup" : "forge_fail", 0f, -4f, 0);
                        QueueRedraw();
                        return;
                    }
                    if (BtnPetFeedStarRect.HasPoint(mp))
                    {
                        string keepPetId = selSp.Id;
                        var res = _world.FeedDuplicateSpirit(keepPetId);
                        if (res.Ok)
                        {
                            _petReleaseSelectedIds.RemoveWhere(id => !_world.SharedOwnedSpirits.Any(s => s.Id == id));
                            int newIdx = _world.SharedOwnedSpirits.FindIndex(s => s.Id == keepPetId);
                            if (newIdx >= 0)
                            {
                                _petSelectedIdx = newIdx;
                                _petBagPage = Math.Clamp(newIdx / 16, 0, 2);
                            }
                            else
                            {
                                _petSelectedIdx = Math.Clamp(_petSelectedIdx, 0, Math.Max(0, _world.SharedOwnedSpirits.Count - 1));
                                _petBagPage = Math.Clamp(_petBagPage, 0, Math.Max(0, (_world.SharedOwnedSpirits.Count - 1) / 16));
                            }
                            MarkAutoSaveDirty();
                        }
                        ShowToast(res.Message, res.Ok ? new Color("#f0abfc") : new Color("#fca5a5"));
                        PlaySfx(res.Ok ? "pickup_loot" : "forge_fail", 0f, -4f, 0);
                        QueueRedraw();
                        return;
                    }
                    if (BtnPetReleaseRect.HasPoint(mp))
                    {
                        OpenPetReleaseConfirm(new[] { selSp.Id });
                        PlaySfx("ui_click", 0f, -5f, 0);
                        QueueRedraw();
                        return;
                    }
                }
                return;
            }
            if (_mode == ScreenMode.SaveLoadModal)
            {
                if (_saveDeleteConfirmSlot > 0)
                {
                    if (BtnSaveDelConfirmOkRect.HasPoint(mp))
                    {
                        int delSlot = _saveDeleteConfirmSlot;
                        _saveDeleteConfirmSlot = 0;
                        _saveManager.DeleteSave("standard", delSlot);
                        if (_activeSaveSlot == delSlot)
                            _activeSaveSlot = 0;
                        else if (_modalReturnMode == ScreenMode.Playing && _activeSaveSlot <= 0 && _world.Players.Count > 0)
                        {
                            _activeSaveSlot = delSlot;
                            _periodicAutoSaveTimerSec = 0.0;
                            SaveGameToSlot(_activeSaveSlot, isAuto: true, silent: true);
                        }
                        RefreshSaveSummary();
                        PlaySfx("ui_click", 0f, -5f, 0);
                        ShowToast(_activeSaveSlot == delSlot ? $"已清空并绑定【存档{delSlot}】为当前自动存档槽" : $"已清空【存档{delSlot}】", new Color("#fca5a5"));
                        QueueRedraw();
                        return;
                    }
                    Rect2 delCloseR = new(854f, 222f, 40f, 40f);
                    Rect2 delBox = new(370f, 190f, 540f, 340f);
                    if (BtnSaveDelConfirmCancelRect.HasPoint(mp) || BtnModalCloseRect.HasPoint(mp) || delCloseR.HasPoint(mp) || !delBox.HasPoint(mp))
                    {
                        _saveDeleteConfirmSlot = 0;
                        PlaySfx("ui_click", 0f, -5f, 0);
                        QueueRedraw();
                        return;
                    }
                    return;
                }
                if (BtnModalCloseRect.HasPoint(mp) || GetModalRubyCloseRect(LargeModalFrameRect).HasPoint(mp))
                {
                    _mode = _modalReturnMode;
                    if (_mode == ScreenMode.Playing) _world.IsPaused = false;
                    PlaySfx("ui_click", 0f, -5f, 0);
                    QueueRedraw();
                    return;
                }
                for (int s = 1; s <= SaveManager.MaxSlots; s++)
                {
                    var (slotCardRect, btnLoad, btnDel) = GetSaveSlotLayout(s);
                    if (_slotNewerVersion[s - 1] && GetSaveSlotNewerVersionButtonRect(slotCardRect).HasPoint(mp))
                    {
                        OpenUpdateModal();
                        return;
                    }
                    if (_slotPeeks[s - 1] != null && btnLoad.HasPoint(mp))
                    {
                        LoadGameFromSlot(s);
                        QueueRedraw();
                        return;
                    }
                    if ((_slotPeeks[s - 1] != null || _slotCorrupt[s - 1]) && btnDel.HasPoint(mp))
                    {
                        _saveDeleteConfirmSlot = s;
                        PlaySfx("ui_click", 0f, -5f, 0);
                        QueueRedraw();
                        return;
                    }
                }
                return;
            }
            if (_mode == ScreenMode.KeybindModal)
            {
                if (BtnModalCloseRect.HasPoint(mp) || GetModalRubyCloseRect(LargeModalFrameRect).HasPoint(mp))
                {
                    _rebindingActionId = null;
                    _mode = _modalReturnMode;
                    if (_mode == ScreenMode.Playing) _world.IsPaused = false;
                    PlaySfx("ui_click", 0f, -5f, 0);
                    QueueRedraw();
                    return;
                }
                if (BtnKbTabP1Rect.HasPoint(mp)) { _keybindTab = 0; _rebindingActionId = null; PlaySfx("ui_click", 0f, -5f, 0); QueueRedraw(); return; }
                if (BtnKbTabP2Rect.HasPoint(mp)) { _keybindTab = 1; _rebindingActionId = null; PlaySfx("ui_click", 0f, -5f, 0); QueueRedraw(); return; }
                if (BtnKbResetRect.HasPoint(mp))
                {
                    _input.ResetDefaults();
                    _input.SaveToFile(_keyConfigPath);
                    _rebindingActionId = null;
                    PlaySfx("pickup_loot", 0f, -5f, 0);
                    ShowToast("已恢复全部默认键位！", new Color("#fde047"));
                    QueueRedraw();
                    return;
                }
                var specs = _keybindTab == 0 ? InputRouter.P1Specs : InputRouter.P2Specs;
                for (int i = 0; i < specs.Length; i++)
                {
                    Rect2 rowR = GetKeybindRowRect(i, specs.Length);
                    Rect2 keyBtn = GetKeybindRowBtnRectFromRow(rowR);
                    if (keyBtn.HasPoint(mp))
                    {
                        _rebindingActionId = specs[i].Id;
                        PlaySfx("ui_click", 0f, -5f, 0);
                        ShowToast($"请按下新按键绑定【{specs[i].Label}】（按 Esc 取消）", new Color("#fde047"));
                        QueueRedraw();
                        return;
                    }
                }
                return;
            }
            if (_mode == ScreenMode.Playing)
            {
                if (_world.StageFailed)
                {
                    Rect2 failCloseSeal = new(854f, 222f, 40f, 40f);
                    if (BtnFailRetryRect.HasPoint(mp))
                    {
                        _world.IsPaused = false;
                        _settingsMenuOpen = false;
                        CancelAllHeroCharges();
                        _world.LoadChapter(_world.CurrentChapter);
                        _camX = 0f;
                        ResetPresentationFx();
                        _stageClearAutoSaved = false;
                        _stageFailAutoSaved = false;
                        _exitPortalLatched = false;
                        PlaySfx("ui_click", 0f, -4f, 0);
                        ShowToast("重整旗鼓，重新挑战本关！", new Color("#facc15"));
                        QueueRedraw();
                        return;
                    }
                    if (BtnFailTownRect.HasPoint(mp) || failCloseSeal.HasPoint(mp))
                    {
                        _world.IsPaused = false;
                        _settingsMenuOpen = false;
                        CancelAllHeroCharges();
                        _world.LoadChapter(0);
                        _camX = 0f;
                        ResetPresentationFx();
                        _stageClearAutoSaved = false;
                        _stageFailAutoSaved = false;
                        _exitPortalLatched = false;
                        PlaySfx("blink", 0f, -4f, 0);
                        ShowToast("已返回原色村休整", new Color("#7dd3fc"));
                        QueueRedraw();
                        return;
                    }
                    return;
                }
                // Unified Stacked Dual-Row HUD: Top Row Skill '+' upgrades & Bottom Row Item Belt click-to-use
                for (int pi = 0; pi < _world.Players.Count; pi++)
                {
                    var pl = _world.Players[pi];
                    if (pl.SkillPoints > 0)
                    {
                        for (int si = 0; si < 4; si++)
                        {
                            if (pl.SkillLevels[si] >= 5) continue;
                            if (GetHudDualSkillUpgradeRect(pi, si).HasPoint(mp))
                            {
                                var res = _world.UpgradeSkill(pi, si);
                                if (res.Ok) MarkAutoSaveDirty();
                                PlaySfx(res.Ok ? "levelup" : "forge_fail", 0f, -4f, 0);
                                ShowToast(res.Message, res.Ok ? new Color("#4ade80") : new Color("#facc15"));
                                QueueRedraw();
                                return;
                            }
                        }
                    }
                    for (int isi = 0; isi < PlayerEntity.MaxItemBeltSlots; isi++)
                    {
                        if (GetHudDualItemSlotRect(pi, isi).HasPoint(mp))
                        {
                            if (pl.State != HfState.Dead && !pl.ItemBelt[isi].IsEmpty)
                            {
                                pl.PendingUseItemSlot = isi;
                                PlaySfx("ui_click", 0f, -5f, 0);
                            }
                            return;
                        }
                    }
                }
                // Top-right Minimap Quick-Access Toolbar (0=商店, 1=背包, 2=宠物, 3=地图, 4=按键, 5=读档)
                if (!_settingsMenuOpen)
                {
                    if (GetQuickDockTileRect(0).HasPoint(mp)) { OpenShopModal(); return; }
                    if (GetQuickDockTileRect(1).HasPoint(mp))
                    {
                        _settingsMenuOpen = false;
                        _mode = ScreenMode.BagModal;
                        _world.IsPaused = true;
                        _bagViewPlayer = Math.Clamp(_bagViewPlayer, 0, Math.Max(0, _world.Players.Count - 1));
                        _bagMessage = DefaultBagGuideMsg;
                        _bagSelectedIdx = Math.Clamp(_bagSelectedIdx, 0, Math.Max(0, _world.SharedInventory.Count - 1));
                        _bagPage = Math.Clamp(_bagPage, 0, SimulationWorld.TotalBagPages - 1);
                        PlaySfx("ui_click", 0f, -5f, 0);
                        QueueRedraw();
                        return;
                    }
                    if (GetQuickDockTileRect(2).HasPoint(mp)) { OpenPetModal(ScreenMode.Playing, 0); return; }
                    if (GetQuickDockTileRect(3).HasPoint(mp)) { _settingsMenuOpen = false; _mode = ScreenMode.WorldMapModal; _world.IsPaused = true; PlaySfx("ui_click", 0f, -5f, 0); QueueRedraw(); return; }
                    if (GetQuickDockTileRect(4).HasPoint(mp)) { OpenKeybindModal(ScreenMode.Playing); return; }
                    if (GetQuickDockTileRect(5).HasPoint(mp)) { OpenSaveLoadModal(ScreenMode.Playing); return; }
                }

                if (!_settingsMenuOpen)
                {
                    bool isCoopHud = _world.Players.Count > 1;
                    float hudSc = isCoopHud ? 0.88f : 1.0f;
                    for (int pi = 0; pi < _world.Players.Count; pi++)
                    {
                        var hudPl = _world.Players[pi];
                        var hudSp = hudPl.ActiveSpirit;
                        if (hudSp != null && IsRoyalFusionCapableLine(hudSp.LineId) && GetPetHudFusionButtonRect(pi, hudSc).HasPoint(mp))
                        {
                            var fRes = _world.TryActivatePetFusion(hudPl, emitVisualFeedback: true);
                            PlaySfx(fRes.Ok ? "levelup" : "forge_fail", 0f, -3.5f, 0);
                            if (!fRes.Ok) ShowToast(fRes.Message, new Color("#facc15"));
                            QueueRedraw();
                            return;
                        }
                        float ox = pi == 0 ? 10f : 324f;
                        float petK = (304f * hudSc) / 362f;
                        Vector2 spPortC = new(ox + 38f * hudSc + 39.1f * petK, 8f + 81.5f * hudSc + 33.7f * petK);
                        Vector2 spLegacyC = new(ox + 76f * hudSc, 8f + 66f * hudSc);
                        if ((hudSp != null && mp.DistanceTo(spPortC) <= 21f * hudSc) || mp.DistanceTo(spLegacyC) <= 18f * hudSc)
                        {
                            OpenPetModal(ScreenMode.Playing, pi);
                            return;
                        }
                    }
                }

                if (BtnHudGearRect.HasPoint(mp)) { _settingsMenuOpen = !_settingsMenuOpen; _world.IsPaused = _settingsMenuOpen; CancelAllHeroCharges(); PlaySfx("ui_click", 0f, -5f, 0); QueueRedraw(); return; }
                if (_settingsMenuOpen)
                {
                    if (BtnSettingsCloseRect.HasPoint(mp)) { _settingsMenuOpen = false; _world.IsPaused = false; _input.ResetState(); PlaySfx("ui_click", 0f, -5f, 0); QueueRedraw(); return; }
                    if (BtnHudSaveRect.HasPoint(mp)) { OpenSaveLoadModal(ScreenMode.Playing); return; }
                    if (BtnHudLoadRect.HasPoint(mp)) { OpenKeybindModal(ScreenMode.Playing); return; }
                    if (BtnHudReturnMapRect.HasPoint(mp))
                    {
                        _settingsMenuOpen = false;
                        _mode = ScreenMode.WorldMapModal;
                        _world.IsPaused = true;
                        PlaySfx("ui_click", 0f, -5f, 0);
                        QueueRedraw();
                        return;
                    }
                    if (BtnHudReturnTownRect.HasPoint(mp))
                    {
                        _settingsMenuOpen = false;
                        _world.IsPaused = false;
                        _world.LoadChapter(0);
                        _camX = 0f;
                        ResetPresentationFx();
                        _stageClearAutoSaved = false;
                        _stageFailAutoSaved = false;
                        _exitPortalLatched = false;
                        _input.ResetState();
                        PlaySfx("blink", 0f, -4f, 0);
                        ShowToast("已返回新手村 · 原色广场", new Color("#7dd3fc"));
                        QueueRedraw();
                        return;
                    }
                    if (BtnHudMuteAdjustedRect.HasPoint(mp)) { ToggleAudioMute(); return; }
                    if (BtnHudUpdateRect.HasPoint(mp)) { OpenUpdateModal(); return; }
                    if (BtnHudInfHeroRect.HasPoint(mp))
                    {
                        _world.SetInfiniteHeroRevive(!_world.InfiniteHeroRevive);
                        PlaySfx("ui_click", 0f, -4f, 0);
                        ShowToast(_world.InfiniteHeroRevive ? "练习无限复活：已开启（阵亡3秒满血重生）" : "已恢复原版规则：无免费复活（靠复活药水与队友救援）",
                            _world.InfiniteHeroRevive ? new Color("#4ade80") : new Color("#fbbf24"));
                        QueueRedraw();
                        return;
                    }
                    if (BtnHudPetSurvRect.HasPoint(mp))
                    {
                        _world.SetPetSurvivalMode(!_world.PetSurvivalMode);
                        PlaySfx("ui_click", 0f, -4f, 0);
                        ShowToast(_world.PetSurvivalMode ? "宠物生存模式：已开启（宠物参与受击与灵魂充能）" : "宠物生存模式：已关闭（宠物无敌跟随与拾取）",
                            _world.PetSurvivalMode ? new Color("#38bdf8") : new Color("#a3e635"));
                        QueueRedraw();
                        return;
                    }
                    if (BtnHudInfPetRect.HasPoint(mp))
                    {
                        if (_world.PetSurvivalMode)
                        {
                            _world.SetInfinitePetRevive(!_world.InfinitePetRevive);
                            PlaySfx("ui_click", 0f, -4f, 0);
                            ShowToast(_world.InfinitePetRevive ? "宠物无限复活：已开启（倒地化作魂茧4秒重生）" : "宠物无限复活：已关闭（阵亡后休眠至本关结束）",
                                _world.InfinitePetRevive ? new Color("#c084fc") : new Color("#fb923c"));
                            QueueRedraw();
                        }
                        return;
                    }
                    if (!SettingsPanelRect.HasPoint(mp)) { _settingsMenuOpen = false; _world.IsPaused = false; _input.ResetState(); QueueRedraw(); }
                }
                else
                {
                    if (!_onboardingHintDismissed && _world.CurrentChapter <= 1)
                    {
                        Rect2 hintR = new(392f, 594f, 496f, 28f);
                        if (hintR.HasPoint(mp))
                        {
                            _onboardingHintDismissed = true;
                            PlaySfx("ui_click", 0f, -6f, 0);
                            QueueRedraw();
                            return;
                        }
                    }
                    if (_world.IsSafeTown)
                    {
                        float wx = mp.X + _camX;
                        if (wx >= 445f && wx <= 595f && mp.Y >= SimulationWorld.GroundY - 195f && mp.Y <= SimulationWorld.GroundY + 10f)
                        {
                            _mode = ScreenMode.ForgeModal;
                            _world.IsPaused = true;
                            PlaySfx("ui_click", 0f, -4f, 0);
                            QueueRedraw();
                            return;
                        }
                        if (wx >= 885f && wx <= 1035f && mp.Y >= SimulationWorld.GroundY - 195f && mp.Y <= SimulationWorld.GroundY + 10f)
                        {
                            _mode = ScreenMode.BagModal;
                            _world.IsPaused = true;
                            PlaySfx("ui_click", 0f, -4f, 0);
                            QueueRedraw();
                            return;
                        }
                        if (wx >= 1750f && wx <= 1970f && mp.Y >= SimulationWorld.GroundY - 220f && mp.Y <= SimulationWorld.GroundY + 16f)
                        {
                            _mode = ScreenMode.WorldMapModal;
                            _world.IsPaused = true;
                            PlaySfx("blink", 0f, -4f, 0);
                            QueueRedraw();
                            return;
                        }
                    }
                }
                return;
            }
            if (_mode == ScreenMode.ForgeModal)
            {
                if (_resetModalItemUuid != null)
                {
                    HandleResetModalClick(mp);
                    return;
                }
                if (BtnForgeCloseRect.HasPoint(mp))
                {
                    _resetModalItemUuid = null;
                    _mode = ScreenMode.Playing;
                    _world.IsPaused = false;
                    PlaySfx("ui_click", 0f, -5f, 0);
                    QueueRedraw();
                    return;
                }
                if (BtnForgeTabEnhRect.HasPoint(mp))
                {
                    _forgeTab = 0;
                    PlaySfx("ui_click", 0f, -5f, 0);
                    QueueRedraw();
                    return;
                }
                if (BtnForgeTabGemRect.HasPoint(mp))
                {
                    _forgeTab = 1;
                    PlaySfx("ui_click", 0f, -5f, 0);
                    QueueRedraw();
                    return;
                }
                if (_forgeTab == 0)
                {
                    var fTargetTop = GetForgeTargetItem();
                    if (BtnForgeTab0ResetRect.HasPoint(mp) && fTargetTop != null && (fTargetTop.EnhanceLevel > 0 || fTargetTop.SocketedGems.Count > 0))
                    {
                        OpenResetModalForItem(fTargetTop);
                        PlaySfx("ui_click", 0f, -5f, 0);
                        QueueRedraw();
                        return;
                    }
                    if (fTargetTop != null && fTargetTop.EnhanceLevel >= 5 && fTargetTop.EnhanceLevel < 10)
                    {
                        for (int ci = 0; ci < 4; ci++)
                        {
                            if (mp.DistanceTo(ForgeCrystalCenters[ci]) <= 34f)
                            {
                                _forgeCrystalCount = (ci + 1 == _forgeCrystalCount && _forgeCrystalCount > 1) ? ci : (ci + 1);
                                _forgeMessage = $"已配置放入 {_forgeCrystalCount} 颗强化晶石（每多1颗额外 +12% 成功率）";
                                PlaySfx("ui_click", 0f, -5f, 0);
                                QueueRedraw();
                                return;
                            }
                        }
                        if (BtnForgeCrystalMinusRect.HasPoint(mp))
                        {
                            _forgeCrystalCount = Math.Max(1, _forgeCrystalCount - 1);
                            PlaySfx("ui_click", 0f, -5f, 0);
                            QueueRedraw();
                            return;
                        }
                        if (BtnForgeCrystalPlusRect.HasPoint(mp))
                        {
                            _forgeCrystalCount = Math.Min(4, _forgeCrystalCount + 1);
                            PlaySfx("ui_click", 0f, -5f, 0);
                            QueueRedraw();
                            return;
                        }
                    }
                    if (BtnForgeGemRect.HasPoint(mp))
                    {
                        if (_world.LuckyGems <= 0)
                        {
                            _useLuckyGem = false;
                            _forgeMessage = "当前背包暂无幸运宝石（通关奖励或前往神兵商店购买）";
                            PlaySfx("forge_fail", 0f, -5f, 0);
                        }
                        else
                        {
                            _useLuckyGem = !_useLuckyGem;
                            _forgeMessage = _useLuckyGem ? "已放入幸运宝石（成功率额外 +25%！）" : "已取下幸运宝石";
                            PlaySfx("ui_click", 0f, -4f, 0);
                        }
                        QueueRedraw();
                        return;
                    }
                    if (BtnForgeDoRect.HasPoint(mp))
                    {
                        var fTarget = GetForgeTargetItem();
                        if (fTarget != null && fTarget.EnhanceLevel < 10)
                            ExecuteForgeEnhance();
                        QueueRedraw();
                        return;
                    }
                }
                else
                {
                    if (BtnForgeGemT1Rect.HasPoint(mp)) { _forgeGemTierTab = 1; PlaySfx("ui_click", 0f, -5f, 0); QueueRedraw(); return; }
                    if (BtnForgeGemT2Rect.HasPoint(mp)) { _forgeGemTierTab = 2; PlaySfx("ui_click", 0f, -5f, 0); QueueRedraw(); return; }
                    if (BtnForgeGemT3Rect.HasPoint(mp)) { _forgeGemTierTab = 3; PlaySfx("ui_click", 0f, -5f, 0); QueueRedraw(); return; }
                    var tierGems = GemCatalog.ByTier(_forgeGemTierTab);
                    var target = GetForgeTargetItem();
                    if (target != null && target.SocketedGems.Count > 0)
                    {
                        for (int ci = 0; ci < Math.Min(4, target.SocketedGems.Count); ci++)
                        {
                            if (mp.DistanceTo(ForgeCrystalCenters[ci]) <= 34f)
                            {
                                OpenResetModalForItem(target);
                                _resetOptEnhance = false;
                                _resetOptGems = true;
                                PlaySfx("ui_click", 0f, -5f, 0);
                                QueueRedraw();
                                return;
                            }
                        }
                    }
                    for (int gi = 0; gi < tierGems.Length; gi++)
                    {
                        int col = gi % 2;
                        int row = gi / 2;
                        Rect2 tileR = new(700f + col * 140f, 276f + row * 53f, 134f, 47f);
                        var gSpec = tierGems[gi];
                        int gStock = _world.SocketGemBag.GetValueOrDefault(gSpec.Id);
                        bool hasSynthBtn = gSpec.Tier < 3 && gStock >= 3;
                        Rect2 synthR = new(tileR.Position.X + tileR.Size.X - 60f, tileR.Position.Y + 24f, 56f, 19f);
                        Rect2 synthGuardR = synthR.Grow(3f);
                        if (hasSynthBtn && synthR.HasPoint(mp))
                        {
                            var (ok, msg) = _world.SynthesizeGem(gSpec.Id);
                            _forgeMessage = msg;
                            if (ok) MarkAutoSaveDirty();
                            PlaySfx(ok ? "forge_ok" : "forge_fail", 0.03f, -3f, 0);
                            QueueRedraw();
                            return;
                        }
                        if (tileR.HasPoint(mp) && !(hasSynthBtn && synthGuardR.HasPoint(mp)) && target != null)
                        {
                            var (ok, msg) = _world.SocketGemIntoItem(target.Uuid, gSpec.Id);
                            _forgeMessage = msg;
                            if (ok) MarkAutoSaveDirty();
                            PlaySfx(ok ? "forge_ok" : "forge_fail", 0.03f, -3f, 0);
                            QueueRedraw();
                            return;
                        }
                    }
                    if (BtnForgeOpenResetRect.HasPoint(mp) && target != null && (target.EnhanceLevel > 0 || target.SocketedGems.Count > 0))
                    {
                        OpenResetModalForItem(target);
                        PlaySfx("ui_click", 0f, -5f, 0);
                        QueueRedraw();
                        return;
                    }
                }
                if (BtnForgeStripPrevRect.HasPoint(mp) && _world.SharedInventory.Count > 7)
                {
                    int curPage = _bagSelectedIdx / 7;
                    int totalPages = (_world.SharedInventory.Count + 6) / 7;
                    int nextPage = (curPage - 1 + totalPages) % totalPages;
                    _bagSelectedIdx = Math.Min(_world.SharedInventory.Count - 1, nextPage * 7);
                    PlaySfx("ui_click", 0f, -5f, 0);
                    QueueRedraw();
                    return;
                }
                if (BtnForgeStripNextRect.HasPoint(mp) && _world.SharedInventory.Count > 7)
                {
                    int curPage = _bagSelectedIdx / 7;
                    int totalPages = (_world.SharedInventory.Count + 6) / 7;
                    int nextPage = (curPage + 1) % totalPages;
                    _bagSelectedIdx = Math.Min(_world.SharedInventory.Count - 1, nextPage * 7);
                    PlaySfx("ui_click", 0f, -5f, 0);
                    QueueRedraw();
                    return;
                }
                int pageBase = (_bagSelectedIdx / 7) * 7;
                for (int si = 0; si < 7; si++)
                {
                    Rect2 sr = new(ForgeSlotXs[si], 598f, 62f, 62f);
                    int idx = pageBase + si;
                    if (idx < _world.SharedInventory.Count && sr.HasPoint(mp))
                    {
                        _bagSelectedIdx = idx;
                        _forgeMessage = $"已选中【{_world.SharedInventory[idx].Name}】，可点击晶石槽调整数量后强化";
                        PlaySfx("ui_click", 0f, -5f, 0);
                        QueueRedraw();
                        return;
                    }
                }
                return;
            }
            if (_mode == ScreenMode.WorldMapModal)
            {
                if (_codexModalOpen)
                {
                    Rect2 codexPanel = new(148f, 66f, 984f, 588f);
                    Rect2 codexRubyClose = new(1024f, 108f, 48f, 48f);
                    if (BtnCodexCloseRect.HasPoint(mp) || codexRubyClose.HasPoint(mp) || !codexPanel.HasPoint(mp))
                    {
                        _codexModalOpen = false;
                        PlaySfx("ui_click", 0f, -5f, 0);
                        QueueRedraw();
                    }
                    return;
                }
                for (int di = 0; di < 4; di++)
                {
                    if (GetWorldMapDifficultyTabRect(di).HasPoint(mp))
                    {
                        StageDifficulty targetDiff = (StageDifficulty)di;
                        var dRes = _world.TrySetDifficulty(targetDiff);
                        PlaySfx(dRes.Ok ? "ui_click" : "forge_fail", 0f, -4f, 0);
                        Color tCol = !dRes.Ok ? new Color("#facc15") : targetDiff switch
                        {
                            StageDifficulty.Easy => new Color("#4ade80"),
                            StageDifficulty.Hard => new Color("#fb923c"),
                            StageDifficulty.Hell => new Color("#f87171"),
                            _                    => new Color("#fde047")
                        };
                        ShowToast(dRes.Message, tCol);
                        QueueRedraw();
                        return;
                    }
                }
                if (BtnMapCodexRect.HasPoint(mp))
                {
                    _codexModalOpen = true;
                    PlaySfx("ui_click", 0f, -4f, 0);
                    QueueRedraw();
                    return;
                }
                if (BtnMapCloseRect.HasPoint(mp))
                {
                    _mode = ScreenMode.Playing;
                    _world.IsPaused = false;
                    PlaySfx("ui_click", 0f, -5f, 0);
                    QueueRedraw();
                    return;
                }
                if (BtnMapUnlockAllRect.HasPoint(mp))
                {
                    _world.UnlockAllStagesAndDifficulties();
                    PlaySfx("pickup_loot", 0f, -4f, 0);
                    ShowToast("已解锁全部 13 张地图与【简单/普通/困难/地狱】四档难度！", new Color("#fde047"));
                    QueueRedraw();
                    return;
                }
                int clickedCh = PickHoveredWorldMapChapter(mp);
                if (clickedCh >= 0)
                {
                    int ch = clickedCh;
                    {
                        if (_world.CanEnterChapterAtDifficulty(ch, _world.CurrentDifficulty, out string denyReason))
                        {
                            _world.LoadChapter(ch);
                            _stageClearAutoSaved = false;
                            _stageFailAutoSaved = false;
                            _exitPortalLatched = false;
                            _camX = 0f;
                            ResetPresentationFx();
                            _mode = ScreenMode.Playing;
                            _world.IsPaused = false;
                            PlaySfx("blink", 0f, -4f, 0);
                            string diffTag = ch > 0 ? $"【{SimulationWorld.GetDifficultyLabel(_world.CurrentDifficulty)}】" : "";
                            ShowToast($"已传送至 {diffTag}{SimulationWorld.GetChapterName(ch)}", new Color("#38bdf8"));
                        }
                        else
                        {
                            PlaySfx("forge_fail", 0f, -5f, 0);
                            ShowToast(denyReason, new Color("#facc15"));
                        }
                        QueueRedraw();
                        return;
                    }
                }
                return;
            }
        }
        if (@event is InputEventMouseMotion mm)
        {
            _mousePos = mm.Position;
            if (_mode == ScreenMode.BagModal)
            {
                if (_dragItemPressUuid != null && _dragItemUuid == null && mm.Position.DistanceTo(_dragItemPressPos) >= 6f)
                {
                    _dragItemUuid = _dragItemPressUuid;
                }
                HandlePotionBagMouse(@event);
                UpdateHoverItem();
            }
            if (_mode is ScreenMode.BagModal or ScreenMode.ShopModal or ScreenMode.ForgeModal or ScreenMode.PetModal or ScreenMode.KeybindModal or ScreenMode.SaveLoadModal or ScreenMode.WorldMapModal or ScreenMode.Playing)
                QueueRedraw();
            return;
        }
        if (_mode != ScreenMode.BagModal) return;
        if (HandlePotionBagMouse(@event)) return;
        if (@event is InputEventMouseButton mb && mb.ButtonIndex == MouseButton.Right && mb.Pressed)
        {
            _mousePos = mb.Position;
            if (_dragItemUuid != null || _dragItemPressUuid != null)
            {
                _dragItemUuid = null;
                _dragItemPressUuid = null;
                _dragFromPaperDollPlayer = -1;
                _bagMessage = "已取消装备拖拽";
                PlaySfx("ui_click", 0f, -6f, 0);
                UpdateHoverItem();
                QueueRedraw();
                return;
            }
            Vector2 bagMp = ScreenToBag(_mousePos);
            if (_pendingSellMode != 0 || _resetModalItemUuid != null) return;
            // Right-click on paper-doll slot -> open equipment context menu
            for (int pi = 0; pi < _world.Players.Count; pi++)
            {
                foreach (var (slot, isLeft, rect) in GetPaperDollSlots(pi))
                {
                    if (rect.HasPoint(bagMp))
                    {
                        var eq = GetEquippedItemInSlot(pi, slot, isLeft);
                        if (eq != null)
                        {
                            _ctxMenuItemUuid = eq.Uuid;
                            _ctxMenuPos = new Vector2(Math.Clamp(_mousePos.X + 4f, 40f, 1028f), Math.Clamp(_mousePos.Y + 4f, 56f, 386f));
                            _ctxMenuFromPaperDoll = true;
                            _ctxMenuSlot = slot;
                            _ctxMenuIsLeft = isLeft;
                            _ctxMenuPlayerIdx = pi;
                            int bi = _world.SharedInventory.FindIndex(x => x.Uuid == eq.Uuid);
                            if (bi >= 0) _bagSelectedIdx = bi;
                            PlaySfx("ui_click", 0f, -5f, 0);
                            QueueRedraw();
                            return;
                        }
                    }
                }
            }
            // Right-click on bag cell -> open equipment context menu on unequipped bag item (respecting _bagPage)
            if (_bagTab == 0 && !_bagUnlockConfirmOpen)
            {
                var bagItems = _world.GetUnequippedBagItems();
                int pageStart = _bagPage * SimulationWorld.BagPageSize;
                for (int i = 0; i < SimulationWorld.BagPageSize; i++)
                {
                    int gIdx = pageStart + i;
                    if (gIdx >= _world.UnlockedBagSlots || gIdx >= bagItems.Count) break;
                    if (GetBagCellRect(i).HasPoint(bagMp))
                    {
                        var it = bagItems[gIdx];
                        int fullIdx = _world.SharedInventory.FindIndex(x => x.Uuid == it.Uuid);
                        if (fullIdx >= 0) _bagSelectedIdx = fullIdx;
                        _ctxMenuItemUuid = it.Uuid;
                        _ctxMenuPos = new Vector2(Math.Clamp(_mousePos.X + 4f, 40f, 1028f), Math.Clamp(_mousePos.Y + 4f, 56f, 386f));
                        _ctxMenuFromPaperDoll = false;
                        _ctxMenuPlayerIdx = Math.Clamp(_bagViewPlayer, 0, Math.Max(0, _world.Players.Count - 1));
                        PlaySfx("ui_click", 0f, -5f, 0);
                        QueueRedraw();
                        return;
                    }
                }
            }
            _ctxMenuItemUuid = null;
            QueueRedraw();
        }
        else if (@event is InputEventMouseButton mbL && mbL.ButtonIndex == MouseButton.Left)
        {
            _mousePos = mbL.Position;
            Vector2 bagMp = ScreenToBag(_mousePos);
            if (mbL.Pressed)
            {
                if (_resetModalItemUuid != null)
                {
                    HandleResetModalClick(_mousePos);
                    return;
                }
                if (_ctxMenuItemUuid != null)
                {
                    if (HandleBagContextMenuClick(_mousePos)) return;
                    _ctxMenuItemUuid = null;
                    QueueRedraw();
                    return;
                }
                if (_pendingSellMode != 0)
                {
                    if (_pendingSellMode == 2)
                    {
                        if (BtnSellQuickLowRect.HasPoint(_mousePos))
                        {
                            _sellSelectedRarities.Clear();
                            _sellSelectedRarities.Add(Rarity.Common);
                            _sellSelectedRarities.Add(Rarity.Uncommon);
                            _sellSelectedRarities.Add(Rarity.Rare);
                            PlaySfx("ui_click", 0f, -5f, 0);
                            QueueRedraw();
                            return;
                        }
                        if (BtnSellQuickClearRect.HasPoint(_mousePos))
                        {
                            _sellSelectedRarities.Clear();
                            PlaySfx("ui_click", 0f, -5f, 0);
                            QueueRedraw();
                            return;
                        }
                        var (_, _, perRarityClick) = _world.PreviewBatchSellBySet(_sellSelectedRarities);
                        for (int ri = 0; ri < BatchSellRarityOrder.Length; ri++)
                        {
                            if (GetBatchSellRowRect(ri).HasPoint(_mousePos))
                            {
                                var r = BatchSellRarityOrder[ri];
                                if (perRarityClick.TryGetValue(r, out var info) && info.Count <= 0)
                                {
                                    _sellSelectedRarities.Remove(r);
                                    return;
                                }
                                if (!_sellSelectedRarities.Add(r)) _sellSelectedRarities.Remove(r);
                                PlaySfx("ui_click", 0f, -5f, 0);
                                QueueRedraw();
                                return;
                            }
                        }
                    }
                    Rect2 okBtn = _pendingSellMode == 1 ? new Rect2(476f, 434f, 148f, 38f) : BtnSellConfirmOkRect;
                    Rect2 cancelBtn = _pendingSellMode == 1 ? new Rect2(656f, 434f, 148f, 38f) : BtnSellConfirmCancelRect;
                    Rect2 closeSeal = _pendingSellMode == 1 ? new Rect2(854f, 222f, 40f, 40f) : new Rect2(889f, 162f, 44f, 44f);
                    string? prevSellUuid = (_bagSelectedIdx >= 0 && _bagSelectedIdx < _world.SharedInventory.Count) ? _world.SharedInventory[_bagSelectedIdx].Uuid : null;
                    if (okBtn.HasPoint(_mousePos))
                    {
                        if (_pendingSellMode == 1 && _bagSelectedIdx >= 0 && _bagSelectedIdx < _world.SharedInventory.Count)
                        {
                            var res = _world.SellItemFromSharedBag(_world.SharedInventory[_bagSelectedIdx].Uuid);
                            _bagMessage = res.Message;
                            if (res.Ok) MarkAutoSaveDirty();
                            PlaySfx("pickup_coin", 0f, -4f, 0);
                        }
                        else if (_pendingSellMode == 2)
                        {
                            var res = _world.SellUnequippedByRaritySet(_sellSelectedRarities);
                            _bagMessage = res.Message;
                            if (res.SoldCount > 0) MarkAutoSaveDirty();
                            PlaySfx("pickup_coin", 0f, -4f, 0);
                        }
                        _pendingSellMode = 0;
                        ReselectBagItemByUuid(prevSellUuid);
                        UpdateHoverItem();
                        QueueRedraw();
                        return;
                    }
                    Rect2 sellDlgRect = _pendingSellMode == 1 ? new Rect2(370f, 190f, 540f, 340f) : new Rect2(330f, 120f, 620f, 480f);
                    if (cancelBtn.HasPoint(_mousePos) || closeSeal.HasPoint(_mousePos) || !sellDlgRect.HasPoint(_mousePos))
                    {
                        _pendingSellMode = 0;
                        PlaySfx("ui_click", 0f, -5f, 0);
                        QueueRedraw();
                        return;
                    }
                    return;
                }
                if (_bagUnlockConfirmOpen) { HandleBagUnlockConfirmClick(_mousePos); return; }
                if (_dismantleConfirmOpen) { HandleDismantleConfirmClick(_mousePos); return; }
                if (BtnBagQuickShopRect.HasPoint(bagMp)) { OpenShopModal(ScreenMode.BagModal); return; }
                if (_bagTab == 0 && !_sellSelectMode && !_bagDismantleMode && BtnBagDismantleToggleRect.HasPoint(bagMp))
                {
                    _bagDismantleMode = true;
                    _bagDismantleSelected.Clear();
                    _dragItemUuid = null;
                    _bagMessage = "已进入批量拆解模式：点击背包装备多选，点击底部「确认拆解」换取灵能";
                    PlaySfx("ui_click", 0f, -5f, 0);
                    QueueRedraw();
                    return;
                }
                if (_bagDismantleMode && _bagTab == 0 && BtnBagSellCancelRect.HasPoint(bagMp))
                {
                    _bagDismantleMode = false;
                    _bagDismantleSelected.Clear();
                    PlaySfx("ui_click", 0f, -5f, 0);
                    QueueRedraw();
                    return;
                }
                if (_bagDismantleMode && _bagTab == 0 && BtnBagSellConfirmRect.HasPoint(bagMp))
                {
                    var pv = _world.PreviewDismantleSelected(_bagDismantleSelected);
                    if (pv.Count == 0)
                    {
                        _bagMessage = "请先点击选择要拆解的未穿戴装备";
                        PlaySfx("forge_fail", 0f, -5f, 0);
                    }
                    else if (pv.HasHighRisk)
                    {
                        CloseAllBagSecondaryModals();
                        _dismantleConfirmOpen = true;
                        _dismantleConfirmSummary = $"所选 {pv.Count} 件含高阶或已强化装备，确认拆解？\n预计获得 +{pv.Energy} 灵能" + (pv.RefundCrystals > 0 ? $" + {pv.RefundCrystals} 强化晶石" : "");
                        PlaySfx("ui_click", 0f, -5f, 0);
                    }
                    else
                    {
                        string? prevDisUuid = (_bagSelectedIdx >= 0 && _bagSelectedIdx < _world.SharedInventory.Count) ? _world.SharedInventory[_bagSelectedIdx].Uuid : null;
                        var res = _world.DismantleSelectedItems(_bagDismantleSelected);
                        _bagMessage = res.Message;
                        _bagDismantleSelected.Clear();
                        _bagDismantleMode = false;
                        ReselectBagItemByUuid(prevDisUuid);
                        MarkAutoSaveDirty();
                        UpdateHoverItem();
                        PlaySfx("forge_ok", 0f, -4f, 0);
                    }
                    QueueRedraw();
                    return;
                }
                if (_bagDismantleMode && _bagTab == 0)
                {
                    var bagItems = _world.GetUnequippedBagItems();
                    int pageStart = _bagPage * SimulationWorld.BagPageSize;
                    for (int ci = 0; ci < SimulationWorld.BagPageSize; ci++)
                    {
                        int gIdx = pageStart + ci;
                        if (gIdx >= _world.UnlockedBagSlots || gIdx >= bagItems.Count) break;
                        if (GetBagCellRect(ci).HasPoint(bagMp))
                        {
                            var it = bagItems[gIdx];
                            if (it.IsLocked)
                            {
                                ShowToast($"【{it.Name}】已锁定保护，请先右键解除锁定", new Color("#fde047"));
                                PlaySfx("forge_fail", 0f, -5f, 0);
                            }
                            else
                            {
                                if (!_bagDismantleSelected.Remove(it.Uuid)) _bagDismantleSelected.Add(it.Uuid);
                                PlaySfx("ui_click", 0f, -6f, 0);
                            }
                            QueueRedraw();
                            return;
                        }
                    }
                }
                if (BtnBagCloseRect.HasPoint(bagMp))
                {
                    ResetBagTransientState();
                    _mode = ScreenMode.Playing;
                    _world.IsPaused = false;
                    PlaySfx("ui_click", 0f, -5f, 0);
                    QueueRedraw();
                    return;
                }
                int curBagPi = Math.Clamp(_bagViewPlayer, 0, Math.Max(0, _world.Players.Count - 1));
                if (_world.Players.Count > 1 && GetHeroSideBookmarkHitRect(0, curBagPi, 114f, 174f).HasPoint(bagMp))
                {
                    SwitchBagViewPlayer(0);
                    return;
                }
                if (_world.Players.Count > 1 && GetHeroSideBookmarkHitRect(1, curBagPi, 114f, 174f).HasPoint(bagMp))
                {
                    SwitchBagViewPlayer(1);
                    return;
                }
                if (BtnBagLoadoutSwapRect.HasPoint(bagMp) && _world.Players.Count > 0)
                {
                    int vpi = Math.Clamp(_bagViewPlayer, 0, _world.Players.Count - 1);
                    var vp = _world.Players[vpi];
                    vp.ActiveLoadoutIndex = 1 - vp.ActiveLoadoutIndex;
                    _world.RecalcAllPlayerVitals();
                    MarkAutoSaveDirty();
                    _bagMessage = $"已切换 {vpi + 1}P 至武器组 {(vp.ActiveLoadoutIndex == 0 ? "I" : "II")}（战斗中按 [{_input.GetKeyLabel(vpi == 0 ? "p1_swap" : "p2_swap")}] 快捷切换）";
                    PlaySfx("ui_click", 0f, -4f, 0);
                    UpdateHoverItem();
                    QueueRedraw();
                    return;
                }
                if (BagPetSlotRect.HasPoint(bagMp))
                {
                    int vpi = Math.Clamp(_bagViewPlayer, 0, Math.Max(0, _world.Players.Count - 1));
                    OpenPetModal(ScreenMode.BagModal, vpi);
                    return;
                }
                // 1. Sculpted Parchment Bookmark Tab 0 (装备; tabs 药水/晶石/宝石 are handled in HandlePotionBagMouse)
                if (BtnBagTabEquipRect.HasPoint(bagMp))
                {
                    _bagTab = 0;
                    _dragItemUuid = null;
                    _dragFromPaperDollPlayer = -1;
                    ResetPotionTransientState();
                    _bagMessage = $"装备背包 · 第 {_bagPage + 1}/{SimulationWorld.TotalBagPages} 页";
                    PlaySfx("ui_click", 0f, -5f, 0);
                    UpdateHoverItem();
                    QueueRedraw();
                    return;
                }
                if (_bagTab == 0 && !_sellSelectMode && !_bagDismantleMode)
                {
                    if (BtnBagActionSortRect.HasPoint(bagMp))
                    {
                        string? prevSortUuid = (_bagSelectedIdx >= 0 && _bagSelectedIdx < _world.SharedInventory.Count) ? _world.SharedInventory[_bagSelectedIdx].Uuid : null;
                        _bagMessage = _world.SortSharedInventory();
                        ReselectBagItemByUuid(prevSortUuid);
                        MarkAutoSaveDirty();
                        ShowToast(_bagMessage, new Color("#fde047"));
                        PlaySfx("ui_click", 0f, -5f, 0);
                        UpdateHoverItem();
                        QueueRedraw();
                        return;
                    }
                    if (BtnBagActionSellWhiteRect.HasPoint(bagMp))
                    {
                        string? prevWhiteUuid = (_bagSelectedIdx >= 0 && _bagSelectedIdx < _world.SharedInventory.Count) ? _world.SharedInventory[_bagSelectedIdx].Uuid : null;
                        var res = _world.SellAllCommonUnequipped();
                        _bagMessage = res.Message;
                        if (res.SoldCount > 0) MarkAutoSaveDirty();
                        ShowToast(res.Message, res.SoldCount > 0 ? new Color("#4ade80") : new Color("#fde047"));
                        PlaySfx(res.SoldCount > 0 ? "pickup_coin" : "ui_click", 0f, -4f, 0);
                        ReselectBagItemByUuid(prevWhiteUuid);
                        UpdateHoverItem();
                        QueueRedraw();
                        return;
                    }
                    if (BtnBagActionBatchSellRect.HasPoint(bagMp))
                    {
                        if (_sellSelectedRarities.Count == 0)
                        {
                            _sellSelectedRarities.Add(Rarity.Common);
                            _sellSelectedRarities.Add(Rarity.Uncommon);
                        }
                        CloseAllBagSecondaryModals();
                        _pendingSellMode = 2;
                        PlaySfx("ui_click", 0f, -5f, 0);
                        QueueRedraw();
                        return;
                    }
                    if (BtnBagActionMultiSellRect.HasPoint(bagMp))
                    {
                        _sellSelectMode = true;
                        _sellSelectedUuids.Clear();
                        _bagDismantleMode = false;
                        _bagDismantleSelected.Clear();
                        _dragItemUuid = null;
                        _bagMessage = "多选出售模式：点击背包装备勾选，完成后点击底部「确认出售」";
                        PlaySfx("ui_click", 0f, -5f, 0);
                        UpdateHoverItem();
                        QueueRedraw();
                        return;
                    }
                }
                if (_bagTab == 0)
                {
                    if (BtnBagPagePrevRect.HasPoint(bagMp))
                    {
                        _bagPage = Math.Max(0, _bagPage - 1);
                        PlaySfx("ui_click", 0f, -5f, 0);
                        UpdateHoverItem();
                        QueueRedraw();
                        return;
                    }
                    if (BtnBagPageNextRect.HasPoint(bagMp))
                    {
                        _bagPage = Math.Min(SimulationWorld.TotalBagPages - 1, _bagPage + 1);
                        PlaySfx("ui_click", 0f, -5f, 0);
                        UpdateHoverItem();
                        QueueRedraw();
                        return;
                    }
                    for (int pg = 0; pg < SimulationWorld.TotalBagPages; pg++)
                    {
                        if (GetBagPageBtnRect(pg).HasPoint(bagMp))
                        {
                            _bagPage = pg;
                            PlaySfx("ui_click", 0f, -5f, 0);
                            UpdateHoverItem();
                            QueueRedraw();
                            return;
                        }
                    }
                    if (_sellSelectMode)
                    {
                        if (BtnBagSellConfirmRect.HasPoint(bagMp))
                        {
                            string? prevBarSellUuid = (_bagSelectedIdx >= 0 && _bagSelectedIdx < _world.SharedInventory.Count) ? _world.SharedInventory[_bagSelectedIdx].Uuid : null;
                            if (_sellSelectedUuids.Count > 0)
                            {
                                var res = _world.SellSelectedItems(_sellSelectedUuids);
                                _bagMessage = res.Message;
                                if (res.SoldCount > 0) MarkAutoSaveDirty();
                                ShowToast(res.Message, new Color("#fde047"));
                                PlaySfx("pickup_coin", 0f, -4f, 0);
                            }
                            else
                            {
                                _bagMessage = "请先点击勾选要出售的装备";
                                PlaySfx("ui_click", 0f, -6f, 0);
                            }
                            _sellSelectMode = false;
                            _sellSelectedUuids.Clear();
                            ReselectBagItemByUuid(prevBarSellUuid);
                            UpdateHoverItem();
                            QueueRedraw();
                            return;
                        }
                        if (BtnBagSellCancelRect.HasPoint(bagMp))
                        {
                            _sellSelectMode = false;
                            _sellSelectedUuids.Clear();
                            _bagMessage = "已取消出售多选";
                            PlaySfx("ui_click", 0f, -5f, 0);
                            QueueRedraw();
                            return;
                        }
                    }
                }
                if (_bagTab == 1)
                {
                    if (_bagMatSubTab == 1)
                    {
                        if (BtnBagGemT1Rect.HasPoint(bagMp)) { _bagGemTierTab = 1; PlaySfx("ui_click", 0f, -5f, 0); QueueRedraw(); return; }
                        if (BtnBagGemT2Rect.HasPoint(bagMp)) { _bagGemTierTab = 2; PlaySfx("ui_click", 0f, -5f, 0); QueueRedraw(); return; }
                        if (BtnBagGemT3Rect.HasPoint(bagMp)) { _bagGemTierTab = 3; PlaySfx("ui_click", 0f, -5f, 0); QueueRedraw(); return; }
                        for (int gi = 0; gi < 8; gi++)
                        {
                            Rect2 gr = GetBagGemSlotRect(gi);
                            if (gr.HasPoint(bagMp))
                            {
                                _bagSelectedMatIdx = gi;
                                PlaySfx("ui_click", 0f, -5f, 0);
                                QueueRedraw();
                                return;
                            }
                        }
                        return;
                    }
                    for (int mi = 0; mi < 4; mi++)
                    {
                        Rect2 mr = GetBagCrystalCardRect(mi);
                        if (mr.HasPoint(bagMp))
                        {
                            _bagSelectedMatIdx = mi;
                            PlaySfx("ui_click", 0f, -5f, 0);
                            QueueRedraw();
                            return;
                        }
                    }
                }

                // 2. Click locked bag slot to open Gold Unlock Confirmation, OR drag item from unlocked slot / Paper-Doll
                if (_bagTab == 0)
                {
                    var unequippedBag = _world.GetUnequippedBagItems();
                    int curPageStart = _bagPage * SimulationWorld.BagPageSize;
                    for (int i = 0; i < SimulationWorld.BagPageSize; i++)
                    {
                        if (!GetBagCellRect(i).HasPoint(bagMp)) continue;
                        int gIdx = curPageStart + i;

                        if (gIdx >= _world.UnlockedBagSlots)
                        {
                            if (!_sellSelectMode && !_bagDismantleMode)
                            {
                                CloseAllBagSecondaryModals();
                                _bagUnlockClickedSlot = gIdx;
                                _bagUnlockConfirmOpen = true;
                                PlaySfx("ui_click", 0f, -4f, 0);
                                QueueRedraw();
                            }
                            return;
                        }

                        if (gIdx >= unequippedBag.Count) break;
                        var clickedItem = unequippedBag[gIdx];
                        int fullIdx = _world.SharedInventory.FindIndex(x => x.Uuid == clickedItem.Uuid);
                        if (fullIdx >= 0) _bagSelectedIdx = fullIdx;
                        if (_sellSelectMode)
                        {
                            if (clickedItem.IsLocked)
                            {
                                ShowToast($"【{clickedItem.Name}】已锁定保护，无法勾选出售", new Color("#fde047"));
                                PlaySfx("forge_fail", 0f, -5f, 0);
                            }
                            else if (!_sellSelectedUuids.Remove(clickedItem.Uuid))
                            {
                                _sellSelectedUuids.Add(clickedItem.Uuid);
                                PlaySfx("ui_click", 0f, -4f, 0);
                            }
                            else
                            {
                                PlaySfx("ui_click", 0f, -5f, 0);
                            }
                            QueueRedraw();
                            return;
                        }
                        int curViewPi = Math.Clamp(_bagViewPlayer, 0, Math.Max(0, _world.Players.Count - 1));
                        var curViewer = _world.Players.Count > 0 ? _world.Players[curViewPi] : null;
                        var clickWear = EvaluateItemWearability(clickedItem, curViewer);
                        if (mbL.DoubleClick && !_bagDismantleMode)
                        {
                            _dragItemUuid = null;
                            _dragItemPressUuid = null;
                            _dragFromPaperDollPlayer = -1;
                            var eqRes = _world.EquipFromSharedBag(curViewPi, clickedItem.Uuid, clickedItem.Slot, clickedItem.IsOffHandOnly);
                            _bagMessage = eqRes.Message;
                            if (eqRes.Ok) { MarkAutoSaveDirty(); PlaySfx("ui_click", 0f, -4f, 0); }
                            else { ShowToast(eqRes.Message, new Color("#fca5a5")); PlaySfx("forge_fail", 0f, -5f, 0); }
                            UpdateHoverItem();
                            QueueRedraw();
                            return;
                        }
                        PlaySfx(clickWear.CanWear ? "ui_click" : "forge_fail", 0f, -6f, 0);
                        _dragItemPressUuid = clickedItem.Uuid;
                        _dragItemPressPos = _mousePos;
                        _dragItemUuid = null;
                        _dragFromPaperDollPlayer = -1;
                        QueueRedraw();
                        return;
                    }
                }

                // 3. Double-click Paper-Doll slot to quick-unequip, or start 6px reverse drag back to bag!
                for (int pi = 0; pi < _world.Players.Count; pi++)
                {
                    foreach (var (slot, isLeft, rect) in GetPaperDollSlots(pi))
                    {
                        if (rect.HasPoint(bagMp))
                        {
                            var eq = GetEquippedItemInSlot(pi, slot, isLeft);
                            if (eq != null)
                            {
                                if (mbL.DoubleClick)
                                {
                                    _dragItemUuid = null;
                                    _dragItemPressUuid = null;
                                    _dragFromPaperDollPlayer = -1;
                                    var uRes = _world.UnequipSlot(pi, slot, isLeft);
                                    _bagMessage = uRes.Message;
                                    if (uRes.Ok) { MarkAutoSaveDirty(); PlaySfx("ui_click", 0f, -4f, 0); }
                                    else { ShowToast(uRes.Message, new Color("#fca5a5")); PlaySfx("forge_fail", 0f, -5f, 0); }
                                    UpdateHoverItem();
                                    QueueRedraw();
                                    return;
                                }
                                _dragItemPressUuid = eq.Uuid;
                                _dragItemPressPos = _mousePos;
                                _dragItemUuid = null;
                                _dragFromPaperDollPlayer = pi;
                                _dragFromSlot = slot;
                                _dragFromLeftHand = isLeft;
                                QueueRedraw();
                                return;
                            }
                        }
                    }
                }
            }
            else if (_dragItemUuid != null || _dragItemPressUuid != null)
            {
                if (_dragItemUuid == null)
                {
                    _dragItemPressUuid = null;
                    _dragFromPaperDollPlayer = -1;
                    UpdateHoverItem();
                    QueueRedraw();
                    return;
                }
                _dragItemPressUuid = null;
                bool handled = false;
                if (_dragFromPaperDollPlayer >= 0 && BagGridAreaRect.HasPoint(bagMp))
                {
                    var res = _world.UnequipSlot(_dragFromPaperDollPlayer, _dragFromSlot, _dragFromLeftHand);
                    _bagMessage = res.Message;
                    if (res.Ok) MarkAutoSaveDirty();
                    else ShowToast(res.Message, new Color("#fca5a5"));
                    handled = true;
                }

                if (!handled)
                {
                    for (int pi = 0; pi < _world.Players.Count; pi++)
                    {
                        foreach (var (slot, isLeft, rect) in GetPaperDollSlots(pi))
                        {
                            if (rect.HasPoint(bagMp))
                            {
                                if (pi == _dragFromPaperDollPlayer && slot == _dragFromSlot && isLeft == _dragFromLeftHand)
                                {
                                    handled = true;
                                    break;
                                }
                                var res = _world.EquipFromSharedBag(pi, _dragItemUuid, slot, isLeft);
                                _bagMessage = res.Message;
                                if (res.Ok) MarkAutoSaveDirty();
                                else ShowToast(res.Message, new Color("#fca5a5"));
                                handled = true;
                                break;
                            }
                        }
                        if (handled) break;
                    }
                }

                _dragItemUuid = null;
                _dragFromPaperDollPlayer = -1;
                UpdateHoverItem();
                QueueRedraw();
            }
        }
    }

    private ItemInstance? GetEquippedItemInSlot(int playerIndex, EquipSlot slot, bool isLeft)
    {
        if (playerIndex < 0 || playerIndex >= _world.Players.Count) return null;
        var p = _world.Players[playerIndex];
        var lo = p.Loadouts[p.ActiveLoadoutIndex];
        string? eqUuid = slot == EquipSlot.Weapon
            ? (lo.IsTwoHanded ? lo.TwoHandUuid : (isLeft ? lo.LeftHandUuid : lo.RightHandUuid))
            : p.EquippedGear.GetValueOrDefault(slot);
        return eqUuid != null ? _world.SharedInventory.FirstOrDefault(x => x.Uuid == eqUuid) : null;
    }

    private void UpdateHoverItem()
    {
        _hoverItem = null;
        _hoverItemScreenRect = default;
        Vector2 bagMp = ScreenToBag(_mousePos);
        if (_bagTab == 0)
        {
            var bagItems = _world.GetUnequippedBagItems();
            int pageStart = _bagPage * SimulationWorld.BagPageSize;
            for (int i = 0; i < SimulationWorld.BagPageSize; i++)
            {
                int gIdx = pageStart + i;
                if (gIdx >= _world.UnlockedBagSlots || gIdx >= bagItems.Count) break;
                Rect2 cell = GetBagCellRect(i);
                if (cell.HasPoint(bagMp))
                {
                    _hoverItem = bagItems[gIdx];
                    _hoverItemScreenRect = BagRectToScreen(cell);
                    return;
                }
            }
        }
        for (int pi = 0; pi < _world.Players.Count; pi++)
        {
            foreach (var (slot, isLeft, rect) in GetPaperDollSlots(pi))
            {
                if (rect.HasPoint(bagMp))
                {
                    _hoverItem = GetEquippedItemInSlot(pi, slot, isLeft);
                    _hoverItemScreenRect = BagRectToScreen(rect);
                    return;
                }
            }
        }
    }

    private static Rect2 GetBagCellRect(int idx)
    {
        int col = idx % SimulationWorld.BagGridColumns;
        int row = idx / SimulationWorld.BagGridColumns;
        // 100% TRUE 1:1 SQUARE cells (58x58, 4px gap, 6x6 = 368x368 square grid)!
        return new Rect2(705f + col * 62f, 197f + row * 62f, 58f, 58f);
    }

    private List<(EquipSlot Slot, bool IsLeftHand, Rect2 Rect)> GetPaperDollSlots(int playerIndex)
    {
        if (playerIndex != Math.Clamp(_bagViewPlayer, 0, Math.Max(0, _world.Players.Count - 1)))
            return new List<(EquipSlot, bool, Rect2)>();
        return new List<(EquipSlot, bool, Rect2)>
        {
            (EquipSlot.Helmet, false, new Rect2(181f, 188f, 64f, 64f)),
            (EquipSlot.Armor,  false, new Rect2(181f, 289f, 64f, 64f)),
            (EquipSlot.Cape,   false, new Rect2(181f, 390f, 64f, 64f)),
            (EquipSlot.Boots,  false, new Rect2(181f, 490f, 64f, 64f)),
            (EquipSlot.Weapon, false, new Rect2(540f, 188f, 64f, 64f)),
            (EquipSlot.Weapon, true,  new Rect2(540f, 289f, 64f, 64f)),
            (EquipSlot.Ring,     false, new Rect2(540f, 390f, 64f, 64f)),
            (EquipSlot.Necklace, false, new Rect2(334f, 503f, 48f, 48f)),
            (EquipSlot.Talisman, false, new Rect2(404f, 503f, 48f, 48f))
        };
    }


    private void RunSkillShowcaseTick()
    {
        // Trigger each of the 8 skills (4 Swordsman + 4 Mage) cleanly on screen for live peak-frame capture!
        if (_demoTick == 5)
        {
            _selectedClass = PlayerClass.Swordsman;
            _coopMode = false;
            StartNewGame();
            _world.LoadChapter(1);
            _world.Players[0].Pos = new Vec2(460f, SimulationWorld.GroundY - _world.Players[0].Height);
            _world.Players[0].Facing = 1;
            _world.Players[0].Mp = _world.Players[0].MaxMp;
            if (_world.Enemies.Count > 0)
            {
                _world.Enemies[0].Pos = new Vec2(552f, SimulationWorld.GroundY - _world.Enemies[0].Height);
                _world.Enemies[0].Hp = _world.Enemies[0].MaxHp = 9999f;
            }
            if (_world.Enemies.Count > 1)
            {
                _world.Enemies[1].Pos = new Vec2(405f, SimulationWorld.GroundY - _world.Enemies[1].Height);
                _world.Enemies[1].Hp = _world.Enemies[1].MaxHp = 9999f;
            }
        }
        else if (_demoTick == 25) // 1. 剑术师 · 重斩
        {
            var p = _world.Players[0]; p.Mp = p.MaxMp; p.SkillCooldowns[0] = 0; p.Pos = new Vec2(460f, SimulationWorld.GroundY - p.Height); p.Facing = 1;
            _world.StepTick(new InputFrame { SkillSlotPressed = 1 }, default);
        }
        else if (_demoTick == 60) // 2. 剑术师 · 旋风斩
        {
            var p = _world.Players[0]; p.Mp = p.MaxMp; p.SkillCooldowns[1] = 0; p.Pos = new Vec2(490f, SimulationWorld.GroundY - p.Height); p.Facing = 1;
            _world.StepTick(new InputFrame { SkillSlotPressed = 2 }, default);
        }
        else if (_demoTick == 95) // 3. 剑术师 · 突刺
        {
            var p = _world.Players[0]; p.Mp = p.MaxMp; p.SkillCooldowns[2] = 0; p.Pos = new Vec2(420f, SimulationWorld.GroundY - p.Height); p.Facing = 1;
            _world.StepTick(new InputFrame { SkillSlotPressed = 3 }, default);
        }
        else if (_demoTick == 130) // 4. 剑术师 · 大地崩坏
        {
            var p = _world.Players[0]; p.Mp = p.MaxMp; p.SkillCooldowns[3] = 0; p.Pos = new Vec2(480f, SimulationWorld.GroundY - p.Height); p.Facing = 1;
            _world.StepTick(new InputFrame { SkillSlotPressed = 4 }, default);
        }
        else if (_demoTick == 180) // Switch to Mage
        {
            _selectedClass = PlayerClass.Mage;
            _coopMode = false;
            StartNewGame();
            _world.LoadChapter(1);
            _world.Players[0].Pos = new Vec2(450f, SimulationWorld.GroundY - _world.Players[0].Height);
            _world.Players[0].Facing = 1;
            _world.Players[0].Mp = _world.Players[0].MaxMp;
            if (_world.Enemies.Count > 0)
            {
                _world.Enemies[0].Pos = new Vec2(548f, SimulationWorld.GroundY - _world.Enemies[0].Height);
                _world.Enemies[0].Hp = _world.Enemies[0].MaxHp = 9999f;
            }
            if (_world.Enemies.Count > 1)
            {
                _world.Enemies[1].Pos = new Vec2(365f, SimulationWorld.GroundY - _world.Enemies[1].Height);
                _world.Enemies[1].Hp = _world.Enemies[1].MaxHp = 9999f;
            }
        }
        else if (_demoTick == 200) // 5. 法师 · 地突
        {
            var p = _world.Players[0]; p.Mp = p.MaxMp; p.SkillCooldowns[0] = 0; p.Pos = new Vec2(450f, SimulationWorld.GroundY - p.Height); p.Facing = 1;
            _world.StepTick(new InputFrame { SkillSlotPressed = 1 }, default);
        }
        else if (_demoTick == 235) // 6. 法师 · 豪火柱
        {
            var p = _world.Players[0]; p.Mp = p.MaxMp; p.SkillCooldowns[1] = 0; p.Pos = new Vec2(450f, SimulationWorld.GroundY - p.Height); p.Facing = 1;
            _world.StepTick(new InputFrame { SkillSlotPressed = 2 }, default);
        }
        else if (_demoTick == 275) // 7. 法师 · 闪现
        {
            var p = _world.Players[0]; p.Mp = p.MaxMp; p.SkillCooldowns[2] = 0; p.Pos = new Vec2(380f, SimulationWorld.GroundY - p.Height); p.Facing = 1;
            _world.StepTick(new InputFrame { SkillSlotPressed = 3 }, default);
        }
        else if (_demoTick == 310) // 8. 法师 · 星轮
        {
            var p = _world.Players[0]; p.Mp = p.MaxMp; p.SkillCooldowns[3] = 0; p.Pos = new Vec2(450f, SimulationWorld.GroundY - p.Height); p.Facing = 1;
            _world.StepTick(new InputFrame { SkillSlotPressed = 4 }, default);
        }

        // Exact peak-frame live viewport captures for visual inspection
        string? capDir = System.Environment.GetEnvironmentVariable("SHENBING_CAPTURE_DIR");
        if (!string.IsNullOrEmpty(capDir))
        {
            string? fname = _demoTick switch
            {
                29 => "sk_sw_1_heavyslash.png",
                70 => "sk_sw_2_whirlwind.png",
                100 => "sk_sw_3_thrust.png",
                214 => "sk_mg_1_earthspike.png",
                243 => "sk_mg_2_firepillar.png",
                278 => "sk_mg_3_teleport.png",
                319 => "sk_mg_4a_ring.png",
                337 => "sk_mg_4b_scatter.png",
                _ => null
            };
            if (fname == null && _demoTick > 130 && _demoTick < 178)
            {
                foreach (var b in _bursts)
                {
                    if (b.Kind == "earth_shatter" && b.Ticks == 5)
                    {
                        fname = "sk_sw_4_earthshatter.png";
                        break;
                    }
                }
            }
            if (fname != null)
            {
                var img = GetViewport().GetTexture().GetImage();
                img.SavePng(System.IO.Path.Combine(capDir, fname));
            }
            if (_demoTick >= 348)
            {
                GetTree().Quit();
            }
        }
    }

    private int _videoFrameIdx = 0;

    private void RunBossV9VerifyTick()
    {
        string outDir = "/working_dir/c_5237a371ff0dc7b4/artifacts/file_generation/ttl=63d/intermediate/v9_verify_shots";
        System.IO.Directory.CreateDirectory(outDir);
        if (_demoTick == 2)
        {
            _coopMode = false;
            _selectedClass = PlayerClass.Swordsman;
            StartNewGame();
            _world.CurrentDifficulty = StageDifficulty.Hard;
            _world.LoadChapter(2);
            var p1 = _world.Players[0];
            p1.MaxHp = 50000f; p1.Hp = 50000f;
            p1.Pos = new Vec2(360f, SimulationWorld.GroundY - p1.Height);
            p1.Facing = 1;
            _camX = 110f;
            _world.Enemies.Clear();
            var slime = _world.SpawnEnemy("绿野史莱姆", 510f, 320f, false, BossKind.None, MobVisualKind.Slime);
            slime.Hp = 210f;
            var mush = _world.SpawnEnemy("毒孢蘑菇", 620f, 360f, false, BossKind.None, MobVisualKind.Mushroom);
            mush.Facing = -1; mush.MobRangedPendingDir = -1; mush.MobRangedWindupTicks = 7; mush.MobRangedWindupMaxTicks = 14;
            var elem = _world.SpawnEnemy("精锐·赤焰精灵", 735f, 440f, false, BossKind.None, MobVisualKind.Elemental);
            elem.Facing = -1; elem.MobRangedCdTicks = 120; elem.MobPostAttackHoldTicks = 8;
            _world.Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, IsMagical = true, Pos = new Vec2(705f, SimulationWorld.GroundY - 31f), Vel = new Vec2(-5.4f, 0f), Radius = 10f, LifeTicks = 80, Style = "mob_elem" });
            _toastTicks = 0; _toastText = "";
        }
        else if (_demoTick == 8)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/v9_01_mobs_ranged_hpbar.png");
            // Scene 2: MushroomKing centered ground-slam shockwave clamped at GroundY
            _world.LoadChapter(2);
            var p1 = _world.Players[0];
            p1.MaxHp = 50000f; p1.Hp = 50000f;
            _world.Enemies.Clear(); _world.Projectiles.Clear(); _bursts.Clear();
            var mk = _world.SpawnEnemy("剧毒蘑菇王", 720f, 4200f, true, BossKind.MushroomKing, MobVisualKind.Mushroom);
            mk.Pos = new Vec2(720f, SimulationWorld.GroundY - mk.Height);
            mk.Facing = -1;
            mk.BossSlamWarnTicks = 3; mk.BossSlamWarnMaxTicks = 28;
            p1.Pos = new Vec2(470f, SimulationWorld.GroundY - p1.Height);
            p1.Facing = 1;
            _camX = 160f;
            _toastTicks = 0; _toastText = "";
        }
        else if (_demoTick == 15)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/v9_02_mushroom_king_slam.png");
            // Scene 3: RedEyeSnake casting pose (frame 2) + fang-anchored boss_venom + surface-clamped PoisonCloud
            _world.LoadChapter(6);
            var p1 = _world.Players[0];
            p1.MaxHp = 50000f; p1.Hp = 50000f;
            _world.Enemies.Clear(); _world.Projectiles.Clear(); _world.PoisonClouds.Clear(); _bursts.Clear();
            var sn = _world.SpawnEnemy("腹地红眼蛇", 780f, 6800f, true, BossKind.RedEyeSnake, MobVisualKind.Snake);
            sn.Pos = new Vec2(780f, SimulationWorld.GroundY - sn.Height);
            sn.Facing = -1; sn.BossPhase = 2; sn.Hp = 3100f;
            sn.BossSkillCdTicks = 0;
            p1.Pos = new Vec2(480f, SimulationWorld.GroundY - p1.Height);
            p1.Facing = 1;
            _camX = 180f;
            _toastTicks = 0; _toastText = "";
        }
        else if (_demoTick == 39)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/v9_03_snake_venom_poison.png");
            // Scene 4: StoneGolem slam telegraph + sky-to-ground falling meteor comet
            _world.LoadChapter(9);
            var p1 = _world.Players[0];
            p1.MaxHp = 50000f; p1.Hp = 50000f;
            _world.Enemies.Clear(); _world.Projectiles.Clear(); _world.PoisonClouds.Clear(); _world.Meteors.Clear(); _bursts.Clear();
            var sg = _world.SpawnEnemy("巨岩领主", 810f, 9200f, true, BossKind.StoneGolem, MobVisualKind.Golem);
            sg.Pos = new Vec2(810f, SimulationWorld.GroundY - sg.Height);
            sg.Facing = -1;
            sg.BossSlamWarnTicks = 10; sg.BossSlamWarnMaxTicks = 30;
            _world.Meteors.Add(new MeteorWarning { OwnerPlayerIndex = -1, X = 520f, Y = SimulationWorld.GroundY, DelayTicks = 22, MaxDelayTicks = 44, MagSnapshot = 80f });
            p1.Pos = new Vec2(420f, SimulationWorld.GroundY - p1.Height);
            p1.Facing = 1;
            _camX = 180f;
            _toastTicks = 0; _toastText = "";
        }
        else if (_demoTick == 44)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/v9_04_golem_slam_meteor.png");
            // Scene 5: DarkAssassin cross-tier BossBlinkTargetY lock telegraph
            _world.LoadChapter(10);
            var p1 = _world.Players[0];
            p1.MaxHp = 50000f; p1.Hp = 50000f;
            _world.Enemies.Clear(); _world.Projectiles.Clear(); _world.Meteors.Clear(); _bursts.Clear();
            var da = _world.SpawnEnemy("暗影刺客", 860f, 10500f, true, BossKind.DarkAssassin, MobVisualKind.Shadow);
            da.Pos = new Vec2(860f, SimulationWorld.GroundY - da.Height);
            da.Facing = -1;
            p1.Pos = new Vec2(500f, SimulationWorld.GroundY - p1.Height);
            p1.Facing = 1;
            da.BossSkillCdTicks = 0;
            _camX = 190f;
            _toastTicks = 0; _toastText = "";
        }
        else if (_demoTick == 56)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/v9_05_assassin_blink_lock.png");
            // Scene 6: ElementalLord Phase-2 arcane star-burst aura + skimming frost/dark orbs + enemy_death poof dissolve
            _world.LoadChapter(11);
            var p1 = _world.Players[0];
            p1.MaxHp = 50000f; p1.Hp = 50000f;
            _world.Enemies.Clear(); _world.Projectiles.Clear(); _world.Meteors.Clear(); _bursts.Clear();
            var el = _world.SpawnEnemy("元素领主", 820f, 12800f, true, BossKind.ElementalLord, MobVisualKind.Elemental);
            el.Pos = new Vec2(820f, SimulationWorld.GroundY - el.Height);
            el.Facing = -1; el.BossPhase = 2; el.Hp = 5400f;
            el.BossCastWindupTicks = 8; el.BossCastWindupMaxTicks = 20; el.BossPendingSkillCode = 92;
            _world.Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, IsMagical = true, Homing = true, HomingSpeed = 4.5f, Pos = new Vec2(630f, SimulationWorld.GroundY - 22f), Vel = new Vec2(-6.5f, 0f), Radius = 14f, LifeTicks = 90, Style = "boss_ice_orb" });
            _world.Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, IsMagical = true, Homing = true, HomingSpeed = 5.2f, Pos = new Vec2(700f, SimulationWorld.GroundY - 64f), Vel = new Vec2(-5.4f, -0.6f), Radius = 14f, LifeTicks = 110, Style = "boss_dark_orb" });
            _world.VisualEvents.Add(new CombatVisualEvent { Kind = "enemy_death", X = 545f, Y = SimulationWorld.GroundY - 42f, Radius = (float)MobVisualKind.Elemental, Facing = -1, Text = "赤焰精灵" });
            p1.Pos = new Vec2(430f, SimulationWorld.GroundY - p1.Height);
            p1.Facing = 1;
            _camX = 180f;
            _toastTicks = 0; _toastText = "";
        }
        else if (_demoTick == 62)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/v9_06_elemental_lord_arcane.png");
            GetTree().Quit();
        }
    }

    private void RunCleanVerifyTick()
    {
        string outDir = "/working_dir/c_5237a371ff0dc7b4/artifacts/file_generation/ttl=63d/output";
        System.IO.Directory.CreateDirectory(outDir);
        if (_demoTick == 1)
        {
            _toastTicks = 0; _toastText = "";
            _mode = ScreenMode.Title;
            _selectedClass = PlayerClass.Swordsman;
            QueueRedraw();
        }
        else if (_demoTick == 8)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/01_title_select.png");
            _coopMode = false;
            _selectedClass = PlayerClass.Swordsman;
            StartNewGame();
            _world.LoadChapter(1);
            var p1 = _world.Players[0];
            p1.Pos = new Vec2(560f, SimulationWorld.GroundY - p1.Height);
            p1.Facing = 1;
            p1.HurtRecoilTicks = 22;
            p1.HurtDir = -1;
            _world.Loots.Add(new LootDrop { Id = 901, Kind = LootKind.Equipment, Pos = new Vec2(630f, SimulationWorld.GroundY - 10f), Item = new ItemInstance { Name = "圣骑士胸甲", Slot = EquipSlot.Armor, Rarity = Rarity.Epic, Def = 18 } });
            _world.Loots.Add(new LootDrop { Id = 902, Kind = LootKind.Equipment, Pos = new Vec2(685f, SimulationWorld.GroundY - 10f), Item = new ItemInstance { Name = "苍穹头盔", Slot = EquipSlot.Helmet, Rarity = Rarity.Rare, Def = 12 } });
            _world.Loots.Add(new LootDrop { Id = 903, Kind = LootKind.Equipment, Pos = new Vec2(740f, SimulationWorld.GroundY - 10f), Item = new ItemInstance { Name = "蓝宝石之戒", Slot = EquipSlot.Ring, Rarity = Rarity.Legend, Crit = 0.08f } });
            _camX = 120f;
            SaveGameToSlot(1, false);
            _toastTicks = 0; _toastText = "";
        }
        if (_mode == ScreenMode.Playing && _demoTick > 8 && _demoTick < 14)
            _world.StepTick(default, default);

        if (_demoTick == 14)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/02_combat_drops_pet.png");
            _settingsMenuOpen = true;
            QueueRedraw();
        }
        else if (_demoTick == 20)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/06_settings_menu.png");
            _settingsMenuOpen = false;
            _mode = ScreenMode.BagModal;
            _world.IsPaused = true;
            QueueRedraw();
        }
        else if (_demoTick == 26)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/03_bag_ui.png");
            _bagTab = 1;
            _bagSelectedMatIdx = 0;
            QueueRedraw();
        }
        else if (_demoTick == 32)
        {
            _bagMatSubTab = 1;
            _bagSelectedMatIdx = 0;
            QueueRedraw();
        }
        else if (_demoTick == 36)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/03b_bag_materials.png");
            // Prepare an enhanced + gem-socketed Epic weapon (斩龙巨剑 idx=2) so Context Menu, Reset Modal & Gem Socket Tab look rich!
            if (_world.SharedInventory.Count > 2)
            {
                var wp = _world.SharedInventory[2];
                wp.EnhanceLevel = 3;
                wp.SpentLowCrystals = 9;
                if (wp.SocketedGems.Count == 0)
                {
                    wp.SocketedGems.Add("atk_1");
                    wp.SocketedGems.Add("crit_1");
                }
                _bagSelectedIdx = 2;
                _bagTab = 0;
                _ctxMenuItemUuid = wp.Uuid;
                _ctxMenuPos = new Vector2(860f, 286f);
                _ctxMenuFromPaperDoll = false;
                _mousePos = new Vector2(930f, 366f);
            }
            QueueRedraw();
        }
        else if (_demoTick == 42)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/09_bag_context_menu.png");
            _ctxMenuItemUuid = null;
            if (_world.SharedInventory.Count > 2)
                OpenResetModalForItem(_world.SharedInventory[2]);
            QueueRedraw();
        }
        else if (_demoTick == 48)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/10_reset_dual_modal.png");
            _resetModalItemUuid = null;
            _mode = ScreenMode.ForgeModal;
            _forgeTab = 1;
            _forgeGemTierTab = 1;
            _forgeMessage = "点击右侧属性宝石即可镶嵌，不同属性宝石颜色与造型各异";
            QueueRedraw();
        }
        else if (_demoTick == 54)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/11_forge_gem_socket.png");
            _forgeTab = 0;
            _bagSelectedIdx = 0;
            _forgeCrystalCount = 4;
            _useLuckyGem = true;
            QueueRedraw();
        }
        else if (_demoTick == 60)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/05_forge_ui.png");
            // Capture 03_bag_ui.png again with live equipped gear + hover tooltip + 6-page pagination!
            _mode = ScreenMode.BagModal;
            _bagTab = 0;
            _bagPage = 0;
            _sellSelectMode = false;
            _sellSelectedUuids.Clear();
            _ctxMenuItemUuid = null;
            _resetModalItemUuid = null;
            // Equip an Epic weapon + helmet + cape so Paper-Doll live visual sync is super clear!
            if (_world.Players.Count > 0 && _world.SharedInventory.Count > 2)
            {
                _world.EquipFromSharedBag(0, _world.SharedInventory[2].Uuid, EquipSlot.Weapon, false);
                foreach (var it in _world.SharedInventory)
                    if (it.Slot is EquipSlot.Helmet or EquipSlot.Cape or EquipSlot.Armor or EquipSlot.Boots)
                        _world.EquipFromSharedBag(0, it.Uuid, it.Slot, false);
            }
            // Hover over slot 2 to showcase sleek dark-espresso hover tooltip
            _mousePos = BagToScreen(GetBagCellRect(2).GetCenter());
            UpdateHoverItem();
            QueueRedraw();
        }
        else if (_demoTick == 66)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/03_bag_ui.png");
            // Enter interactive Click-to-Select Sell Mode and check 3 unequipped items
            _sellSelectMode = true;
            _sellSelectedUuids.Clear();
            foreach (var it in _world.SharedInventory)
            {
                if (string.IsNullOrEmpty(GetEquippedOwnerTag(it.Uuid)))
                {
                    _sellSelectedUuids.Add(it.Uuid);
                    if (_sellSelectedUuids.Count >= 3) break;
                }
            }
            _hoverItem = null;
            _mousePos = new Vector2(200f, 100f);
            QueueRedraw();
        }
        else if (_demoTick == 72)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/03c_bag_sell_select.png");
            _sellSelectMode = false;
            _sellSelectedUuids.Clear();
            // Demonstrate capturing multiple instances of the same species (2x 紫月兽 + 1x 沃特宝) in the 48-slot Pet Bag!
            _world.TryUnlockSharedSpirit("purple_moon", false);
            _world.TryUnlockSharedSpirit("purple_moon", false);
            _world.TryUnlockSharedSpirit("water_fairy", false);
            if (_world.SharedOwnedSpirits.Count > 0)
                _world.DeploySharedSpirit(0, _world.SharedOwnedSpirits[0].Id);
            _petSelectedIdx = 0;
            _petBagPage = 0;
            OpenPetModal(ScreenMode.Playing, 0);
            QueueRedraw();
        }
        else if (_demoTick == 76)
        {
            // Open sleek right-click context menu on #2 紫月兽!
            if (_world.SharedOwnedSpirits.Count > 1)
            {
                _petSelectedIdx = 1;
                _petCtxSpiritId = _world.SharedOwnedSpirits[1].Id;
                _petCtxPos = GetPetCellRect(1).GetCenter() + new Vector2(12f, 8f);
                _mousePos = GetPetCtxOptionRect(2).GetCenter();
            }
            QueueRedraw();
        }
        else if (_demoTick == 80)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/12_pet_system_modal.png");
            // Enter multi-select Batch Release mode and check #2 紫月兽 + #3 沃特宝!
            _petCtxSpiritId = null;
            _petReleaseSelectMode = true;
            _petReleaseSelectedIds.Clear();
            for (int i = 1; i < _world.SharedOwnedSpirits.Count; i++)
                _petReleaseSelectedIds.Add(_world.SharedOwnedSpirits[i].Id);
            _mousePos = new Vector2(200f, 100f);
            QueueRedraw();
        }
        else if (_demoTick == 84)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/12b_pet_batch_release.png");
            // Open Secondary Confirmation Dialog for the 2 checked pets!
            OpenPetReleaseConfirm(_petReleaseSelectedIds);
            QueueRedraw();
        }
        else if (_demoTick == 87)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/12c_pet_release_confirm.png");
            _petReleaseConfirmOpen = false;
            _petReleaseConfirmIds.Clear();
            _petReleaseSelectMode = false;
            _petReleaseSelectedIds.Clear();
            // Return to combat & showcase grand floating Boss pet acquisition banner!
            _mode = ScreenMode.Playing;
            _world.IsPaused = false;
            _petAcquireBannerText = "恭喜你获取到了【紫月兽】！";
            _petAcquireBannerLineId = "purple_moon";
            _petAcquireBannerTicks = 175;
            QueueRedraw();
        }
        else if (_demoTick == 90)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/13_pet_acquire_banner.png");
            // Open Unified Equipment & God-Weapon Shop (Tab 2: 神兵秘库 + 神兵注灵)
            OpenShopModal();
            _shopTab = 2;
            _shopClassFilter = 0;
            QueueRedraw();
        }
        else if (_demoTick == 94)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/14_shop_god_infuse.png");
            // Switch to Tab 1 (套装进阶: 金币 + 灵能组合)
            _shopTab = 1;
            QueueRedraw();
        }
        else if (_demoTick == 98)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/15_shop_sets_dual.png");
            // Open Bag Modal with new weapons/armor + hover tooltip + dismantle mode visible
            _mode = ScreenMode.BagModal;
            _bagTab = 0;
            _bagPage = 0;
            _bagDismantleMode = true;
            _bagDismantleSelected.Clear();
            foreach (var it in _world.SharedInventory)
            {
                if (!_world.IsItemEquippedByAnyPlayer(it.Uuid) && _bagDismantleSelected.Count < 2)
                    _bagDismantleSelected.Add(it.Uuid);
            }
            var hoverSample = _world.SharedInventory.FirstOrDefault(x => x.IsGodWeapon) ?? _world.SharedInventory.LastOrDefault();
            _hoverItem = hoverSample;
            _mousePos = new Vector2(740f, 310f);
            QueueRedraw();
        }
        else if (_demoTick == 102)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/16_bag_new_gear_dismantle.png");
            _hoverItem = null;
            _dismantleConfirmSummary = "即将拆解【凤凰烈焰巨剑 +3】，返还 +300灵能、2颗强化晶石、2颗镶嵌宝石，是否确认？";
            _dismantleConfirmOpen = true;
            QueueRedraw();
        }
        else if (_demoTick == 106)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/17_dismantle_confirm_modal.png");
            GD.Print("[SCREENSHOTS_ALL_CLEAN_DONE]");
            GetTree().Quit();
        }
    }

    private void RunVideoShowcaseTick()
    {
        string? capDir = System.Environment.GetEnvironmentVariable("SHENBING_CAPTURE_DIR");
        InputFrame v1 = default, v2 = default;

        if (_demoTick == 4)
        {
            _selectedClass = PlayerClass.Swordsman;
            _coopMode = true;
            StartNewGame();
            _world.HighestUnlockedChapter = SimulationWorld.TotalChapters;
            DemoWarpChapter(0);
            _world.Players[0].Pos = new Vec2(330f, SimulationWorld.GroundY - _world.Players[0].Height);
            _world.Players[1].Pos = new Vec2(260f, SimulationWorld.GroundY - _world.Players[1].Height);
            _camX = 0f;
        }
        else if (_demoTick > 10 && _demoTick < 148)
        {
            // Walk smoothly through Safe Village past Blacksmith Forge & Bag Keeper NPCs!
            v1.MoveX = 1; v2.MoveX = 1;
            if (_demoTick == 90) v1.JumpPressed = true;
            if (_demoTick == 104) v2.JumpPressed = true;
        }
        else if (_demoTick == 150)
        {
            // Chapter 1: Grassland combat + 4-rarity loot drops + sprint run-attack + skills
            DemoWarpChapter(1);
            var p1 = _world.Players[0]; var p2 = _world.Players[1];
            p1.Pos = new Vec2(220f, SimulationWorld.GroundY - p1.Height); p1.Facing = 1; p1.Mp = p1.MaxMp;
            p2.Pos = new Vec2(160f, SimulationWorld.GroundY - p2.Height); p2.Facing = 1; p2.Mp = p2.MaxMp;
            _camX = 0f;
            _world.Loots.Add(new LootDrop { Id = 951, Pos = new Vec2(430f, SimulationWorld.GroundY - 6f), Kind = LootKind.Equipment, Item = new ItemInstance { TemplateId = "wp_short_sword", Name = "铁剑", HandType = HandType.OneHand, Category = WeaponCategory.Sword, Rarity = Rarity.Common, Atk = 14 } });
            _world.Loots.Add(new LootDrop { Id = 952, Pos = new Vec2(490f, SimulationWorld.GroundY - 6f), Kind = LootKind.Equipment, Item = new ItemInstance { TemplateId = "wp_holy_shield", Name = "圆盾", HandType = HandType.OneHand, Category = WeaponCategory.Shield, Rarity = Rarity.Rare, Def = 28 } });
            _world.Loots.Add(new LootDrop { Id = 953, Pos = new Vec2(550f, SimulationWorld.GroundY - 6f), Kind = LootKind.Equipment, Item = new ItemInstance { TemplateId = "wp_void_staff", Name = "大法杖", HandType = HandType.TwoHand, Category = WeaponCategory.Staff, Rarity = Rarity.Epic, Mag = 88, EnhanceLevel = 7 } });
            _world.Loots.Add(new LootDrop { Id = 954, Pos = new Vec2(610f, SimulationWorld.GroundY - 6f), Kind = LootKind.Equipment, Item = new ItemInstance { TemplateId = "wp_dragon_gs", Name = "炎龙巨剑", HandType = HandType.TwoHand, Category = WeaponCategory.Greatsword, Rarity = Rarity.Legend, Atk = 98, EnhanceLevel = 9 } });
            if (_world.Enemies.Count > 0) _world.Enemies[0].Pos = new Vec2(520f, SimulationWorld.GroundY - _world.Enemies[0].Height);
            if (_world.Enemies.Count > 1) _world.Enemies[1].Pos = new Vec2(680f, SimulationWorld.GroundY - _world.Enemies[1].Height);
        }
        else if (_demoTick >= 165 && _demoTick <= 205)
        {
            // Double-tap Sprint + Run Attack!
            v1.MoveX = 1; v1.SprintHeld = true;
            v2.MoveX = 1; v2.SprintHeld = true;
            if (_demoTick == 184) { v1.AttackPressed = true; v2.AttackPressed = true; }
        }
        else if (_demoTick == 215)
        {
            // Equip 2H Legend Greatsword & 2H Staff live!
            var gs = new ItemInstance { TemplateId = "wp_dragon_gs", Name = "传说·炎龙巨剑", HandType = HandType.TwoHand, Category = WeaponCategory.Greatsword, Rarity = Rarity.Legend, Atk = 98, EnhanceLevel = 9 };
            var st = new ItemInstance { TemplateId = "wp_void_staff", Name = "传说·星陨大法杖", HandType = HandType.TwoHand, Category = WeaponCategory.Staff, Rarity = Rarity.Legend, Mag = 104, EnhanceLevel = 9 };
            _world.SharedInventory.Add(gs); _world.SharedInventory.Add(st);
            _world.EquipFromSharedBag(0, gs.Uuid, EquipSlot.Weapon, false);
            _world.EquipFromSharedBag(1, st.Uuid, EquipSlot.Weapon, false);
        }
        else if (_demoTick == 235) { _world.Players[0].Mp = _world.Players[0].MaxMp; _world.Players[1].Mp = _world.Players[1].MaxMp; v1.SkillSlotPressed = 1; v2.SkillSlotPressed = 2; } // 重斩 + 豪火柱
        else if (_demoTick == 290) { _world.Players[0].Mp = _world.Players[0].MaxMp; _world.Players[1].Mp = _world.Players[1].MaxMp; v1.SkillSlotPressed = 2; v2.SkillSlotPressed = 4; } // 旋风斩 + 星轮
        else if (_demoTick == 355) { _world.Players[0].Mp = _world.Players[0].MaxMp; _world.Players[1].Mp = _world.Players[1].MaxMp; v1.SkillSlotPressed = 3; v2.SkillSlotPressed = 1; } // 突刺 + 地突
        else if (_demoTick == 420)
        {
            // Chapter 6: Forest/Swamp Biome + Animated 3-frame Mobs & Treant King Boss
            DemoWarpChapter(6);
            _world.Players[0].Pos = new Vec2(460f, SimulationWorld.GroundY - _world.Players[0].Height); _world.Players[0].Facing = 1;
            _world.Players[1].Pos = new Vec2(380f, SimulationWorld.GroundY - _world.Players[1].Height); _world.Players[1].Facing = 1;
            _camX = 120f;
        }
        else if (_demoTick == 455) { _world.Players[0].Mp = _world.Players[0].MaxMp; _world.Players[1].Mp = _world.Players[1].MaxMp; v1.SkillSlotPressed = 4; v2.SkillSlotPressed = 3; } // 大地崩坏 + 闪现
        else if (_demoTick >= 500 && _demoTick <= 555)
        {
            v1.MoveX = 1; v1.SprintHeld = true;
            if (_demoTick == 518) v1.AttackPressed = true;
            if (_demoTick == 536) { _world.Players[1].Mp = _world.Players[1].MaxMp; v2.SkillSlotPressed = 2; }
        }
        else if (_demoTick == 600)
        {
            // Chapter 12: Elemental Castle + Shadow Assassins, Elementals & Elemental Lord Boss
            DemoWarpChapter(12);
            _world.Players[0].Pos = new Vec2(500f, SimulationWorld.GroundY - _world.Players[0].Height); _world.Players[0].Facing = 1;
            _world.Players[1].Pos = new Vec2(420f, SimulationWorld.GroundY - _world.Players[1].Height); _world.Players[1].Facing = 1;
            _camX = 150f;
        }
        else if (_demoTick == 640) { _world.Players[0].Mp = _world.Players[0].MaxMp; _world.Players[1].Mp = _world.Players[1].MaxMp; v1.SkillSlotPressed = 2; v2.SkillSlotPressed = 4; } // 旋风斩 + 星轮
        else if (_demoTick == 710) { _world.Players[0].Mp = _world.Players[0].MaxMp; _world.Players[1].Mp = _world.Players[1].MaxMp; v1.SkillSlotPressed = 4; v2.SkillSlotPressed = 2; } // 大地崩坏 + 豪火柱
        else if (_demoTick == 765) { _world.Players[0].Mp = _world.Players[0].MaxMp; _world.Players[1].Mp = _world.Players[1].MaxMp; v1.SkillSlotPressed = 3; v2.SkillSlotPressed = 3; } // 突刺 + 闪现

        if (_demoTick > 4)
        {
            foreach (var p in _world.Players) { p.Hp = p.MaxHp; }
            _world.StepTick(v1, v2);
            if (!string.IsNullOrEmpty(capDir) && _demoTick >= 8 && _demoTick % 2 == 0)
            {
                string fn = System.IO.Path.Combine(capDir, $"frame_{_videoFrameIdx:D4}.jpg");
                GetViewport().GetTexture().GetImage().SaveJpg(fn, 0.90f);
                _videoFrameIdx++;
            }
        }
        if (_demoTick >= 820) GetTree().Quit();
    }

    private void RunEquipShowcaseTick()
    {
        string? capDir = System.Environment.GetEnvironmentVariable("SHENBING_CAPTURE_DIR");
        if (_demoTick == 5)
        {
            _selectedClass = PlayerClass.Swordsman;
            _coopMode = true;
            StartNewGame();
            _world.LoadChapter(1);
            var p1 = _world.Players[0];
            var p2 = _world.Players[1];
            p1.Pos = new Vec2(410f, SimulationWorld.GroundY - p1.Height); p1.Facing = 1;
            p2.Pos = new Vec2(500f, SimulationWorld.GroundY - p2.Height); p2.Facing = 1;
            // Keep enemies far away so both heroes stand calmly for crisp close-up equipment inspection!
            foreach (var e in _world.Enemies) { e.Pos = new Vec2(1650f, SimulationWorld.GroundY - e.Height); }
            p1.ActiveSpirits.Clear();
            p2.ActiveSpirits.Clear();

            // Spawn 4 iconic ground weapon drops right in front of the heroes!
            var dropGs = new ItemInstance { TemplateId = "wp_short_sword", Name = "普通·冒险铁剑", HandType = HandType.OneHand, Category = WeaponCategory.Sword, Rarity = Rarity.Common, Atk = 14 };
            var dropShield = new ItemInstance { TemplateId = "wp_holy_shield", Name = "稀有·精钢圆盾", HandType = HandType.OneHand, Category = WeaponCategory.Shield, Rarity = Rarity.Rare, Def = 28 };
            var dropStaff = new ItemInstance { TemplateId = "wp_void_staff", Name = "史诗·虚空大法杖", HandType = HandType.TwoHand, Category = WeaponCategory.Staff, Rarity = Rarity.Epic, Mag = 88, EnhanceLevel = 7 };
            var dropTome = new ItemInstance { TemplateId = "wp_dragon_gs", Name = "传说·炎龙巨剑", HandType = HandType.TwoHand, Category = WeaponCategory.Greatsword, Rarity = Rarity.Legend, Atk = 98, EnhanceLevel = 9 };
            _world.Loots.Clear();
            _world.Loots.Add(new LootDrop { Id = 901, Pos = new Vec2(585f, SimulationWorld.GroundY - 6f), Kind = LootKind.Equipment, Item = dropGs });
            _world.Loots.Add(new LootDrop { Id = 902, Pos = new Vec2(665f, SimulationWorld.GroundY - 6f), Kind = LootKind.Equipment, Item = dropShield });
            _world.Loots.Add(new LootDrop { Id = 903, Pos = new Vec2(745f, SimulationWorld.GroundY - 6f), Kind = LootKind.Equipment, Item = dropStaff });
            _world.Loots.Add(new LootDrop { Id = 904, Pos = new Vec2(825f, SimulationWorld.GroundY - 6f), Kind = LootKind.Equipment, Item = dropTome });
        }
        else if (_demoTick == 20 && !string.IsNullOrEmpty(capDir))
        {
            // Panel 1: Ground weapon icons + Heroes holding starter 1H Loadout (Sword+Shield & Wand+Tome)
            GetViewport().GetTexture().GetImage().SavePng(System.IO.Path.Combine(capDir, "eq_1_drops_and_1h.png"));
        }
        else if (_demoTick == 35)
        {
            // Equip the dropped Legend Greatsword on Swordsman (P1) & Epic Grand Staff on Mage (P2)!
            var legendGs = new ItemInstance { TemplateId = "wp_dragon_gs", Name = "传说·炎龙巨剑", HandType = HandType.TwoHand, Category = WeaponCategory.Greatsword, Rarity = Rarity.Legend, Atk = 98, EnhanceLevel = 9 };
            var legendStaff = new ItemInstance { TemplateId = "wp_void_staff", Name = "传说·星陨大法杖", HandType = HandType.TwoHand, Category = WeaponCategory.Staff, Rarity = Rarity.Legend, Mag = 104, EnhanceLevel = 9 };
            var epicCape = new ItemInstance { TemplateId = "eq_epic_cape", Name = "史诗·炽焰披风", Slot = EquipSlot.Cape, Rarity = Rarity.Epic, Def = 18 };
            _world.SharedInventory.Add(legendGs);
            _world.SharedInventory.Add(legendStaff);
            _world.SharedInventory.Add(epicCape);
            _world.EquipFromSharedBag(0, legendGs.Uuid, EquipSlot.Weapon, false);
            _world.EquipFromSharedBag(0, epicCape.Uuid, EquipSlot.Cape, false);
            _world.EquipFromSharedBag(1, legendStaff.Uuid, EquipSlot.Weapon, false);
            _world.Loots.Clear();
        }
        else if (_demoTick == 50 && !string.IsNullOrEmpty(capDir))
        {
            // Panel 2: Same two heroes NOW visibly wielding Legend 2H Greatsword (+Cape) & Legend 2H Grand Staff!
            GetViewport().GetTexture().GetImage().SavePng(System.IO.Path.Combine(capDir, "eq_2_equipped_2h.png"));
        }
        else if (_demoTick == 65)
        {
            // Panel 3: Open Backpack modal showing equipped Legend 2H Greatsword in 2H slot!
            _mode = ScreenMode.BagModal;
        }
        else if (_demoTick == 78 && !string.IsNullOrEmpty(capDir))
        {
            GetViewport().GetTexture().GetImage().SavePng(System.IO.Path.Combine(capDir, "eq_3_backpack.png"));
        }
        else if (_demoTick == 90)
        {
            // Panel 4: Attack swing with equipped Legend 2H Greatsword & Legend 2H Grand Staff!
            _mode = ScreenMode.Playing;
            _attackAnimTicks[0] = 10;
            _attackAnimTicks[1] = 10;
        }
        else if (_demoTick == 95 && !string.IsNullOrEmpty(capDir))
        {
            GetViewport().GetTexture().GetImage().SavePng(System.IO.Path.Combine(capDir, "eq_4_combat_swing.png"));
            GetTree().Quit();
        }
    }

    private void DemoWarpChapter(int ch)
    {
        _world.IsPaused = false;
        _mode = ScreenMode.Playing;
        _world.HighestUnlockedChapter = SimulationWorld.TotalChapters;
        _world.LoadChapter(ch);
        // Position players near enemies & Boss so the showcase immediately frames action
        float targetX = 1480f;
        foreach (var e in _world.Enemies)
        {
            if (e.IsBoss && !e.Dead) { targetX = MathF.Max(300f, e.Pos.X - 240f); break; }
        }
        for (int i = 0; i < _world.Players.Count; i++)
        {
            var pl = _world.Players[i];
            pl.Pos = new Vec2(targetX - i * 85f, SimulationWorld.GroundY - pl.Height);
            pl.Hp = pl.MaxHp;
            pl.Mp = pl.MaxMp;
        }
        _camX = Math.Clamp(targetX - 420f, 0f, _world.WorldWidth - 1280f);
        ShowToast($"实机演示：第{ch}关 · {SimulationWorld.GetChapterName(ch)}", new Color("#fde047"));
    }

    private void RunDemoDirectorTick()
    {
        _demoTick++;
        if (System.Environment.GetEnvironmentVariable("SHENBING_ROYAL_PETS_LIVE") == "1")
        {
            RunRoyalPetsLiveCaptureTick();
            return;
        }
        if (System.Environment.GetEnvironmentVariable("SHENBING_SKILL_SHOWCASE") == "1")
        {
            RunSkillShowcaseTick();
            return;
        }
        if (System.Environment.GetEnvironmentVariable("SHENBING_VIDEO_SHOWCASE") == "1")
        {
            RunVideoShowcaseTick();
            return;
        }
        if (System.Environment.GetEnvironmentVariable("SHENBING_BOSS_V9_VERIFY") == "1")
        {
            RunBossV9VerifyTick();
            return;
        }
        if (System.Environment.GetEnvironmentVariable("SHENBING_CLEAN_VERIFY") == "1")
        {
            RunCleanVerifyTick();
            return;
        }
        if (System.Environment.GetEnvironmentVariable("SHENBING_EQUIP_SHOWCASE") == "1")
        {
            RunEquipShowcaseTick();
            return;
        }
        if (System.Environment.GetEnvironmentVariable("SHENBING_BIOME_SHOWCASE") == "1")
        {
            if (_demoTick == 8)
            {
                _selectedClass = PlayerClass.Swordsman;
                _coopMode = true;
                StartNewGame();
                _world.HighestUnlockedChapter = SimulationWorld.TotalChapters;
                DemoWarpChapter(0);
                _world.Players[0].Pos = new Vec2(690, SimulationWorld.GroundY - _world.Players[0].Height);
                _world.Players[1].Pos = new Vec2(760, SimulationWorld.GroundY - _world.Players[1].Height);
                _camX = 120f;
            }
            else if (_demoTick == 20) { var cd = System.Environment.GetEnvironmentVariable("SHENBING_CAPTURE_DIR"); if (!string.IsNullOrEmpty(cd)) GetViewport().GetTexture().GetImage().SavePng(System.IO.Path.Combine(cd, "b1_village.png")); }
            else if (_demoTick == 26)
            {
                DemoWarpChapter(1);
                _world.Players[0].Pos = new Vec2(126, SimulationWorld.GroundY - _world.Players[0].Height);
                _world.Players[1].Pos = new Vec2(210, SimulationWorld.GroundY - _world.Players[1].Height);
                _camX = 0f;
            }
            else if (_demoTick == 38) { var cd = System.Environment.GetEnvironmentVariable("SHENBING_CAPTURE_DIR"); if (!string.IsNullOrEmpty(cd)) GetViewport().GetTexture().GetImage().SavePng(System.IO.Path.Combine(cd, "b2_grassland_portal.png")); }
            else if (_demoTick == 44)
            {
                DemoWarpChapter(6);
                _world.Players[0].Pos = new Vec2(460, SimulationWorld.GroundY - _world.Players[0].Height);
                _world.Players[1].Pos = new Vec2(540, SimulationWorld.GroundY - _world.Players[1].Height);
                _camX = 120f;
            }
            else if (_demoTick == 56) { var cd = System.Environment.GetEnvironmentVariable("SHENBING_CAPTURE_DIR"); if (!string.IsNullOrEmpty(cd)) GetViewport().GetTexture().GetImage().SavePng(System.IO.Path.Combine(cd, "b3_forest_swamp.png")); }
            else if (_demoTick == 62)
            {
                DemoWarpChapter(12);
                _world.Players[0].Pos = new Vec2(460, SimulationWorld.GroundY - _world.Players[0].Height);
                _world.Players[1].Pos = new Vec2(540, SimulationWorld.GroundY - _world.Players[1].Height);
                _camX = 120f;
            }
            else if (_demoTick == 74) { var cd = System.Environment.GetEnvironmentVariable("SHENBING_CAPTURE_DIR"); if (!string.IsNullOrEmpty(cd)) GetViewport().GetTexture().GetImage().SavePng(System.IO.Path.Combine(cd, "b4_castle.png")); }
            else if (_demoTick >= 80) GetTree().Quit();
            return;
        }
        if (_demoTick == 90)
        {
            _selectedClass = PlayerClass.Swordsman;
            _coopMode = true;
            StartNewGame();
            _world.HighestUnlockedChapter = SimulationWorld.TotalChapters;
            DemoWarpChapter(1);
        }
        else if (System.Environment.GetEnvironmentVariable("SHENBING_DEMO_SHOW_REVIVE") == "1" && _demoTick == 150)
        {
            _settingsMenuOpen = true;
            _world.SetInfiniteHeroRevive(true);
            _world.SetPetSurvivalMode(true);
            _world.SetInfinitePetRevive(true);
            if (_world.Players.Count >= 1)
            {
                var p1 = _world.Players[0];
                // Put 1P's pet into glowing Spirit Cocoon mid-recharge (60% progress)
                if (p1.ActiveSpirits.Count > 0)
                {
                    p1.ActiveSpirits[0].Hp = 0f;
                    p1.ActiveSpirits[0].DownedTicks = 96;
                }
                // Trigger a Hero Holy Revive burst on 1P!
                p1.ReviveFlashTicks = 38;
                _bursts.Add(new VfxBurst { Kind = "hero_revive", Pos = new Vector2(p1.Pos.X + p1.Width * 0.5f, p1.Pos.Y + p1.Height), Radius = 110f, MaxTicks = 54, Ticks = 18 });
                SpawnSkillParticles("hero_revive", new Vector2(p1.Pos.X + p1.Width * 0.5f, p1.Pos.Y + p1.Height), 110f, 1);
                _floats.Add(new FloatingText { Pos = new Vector2(p1.Pos.X + 8f, p1.Pos.Y - 26f), Text = "圣光重生!", Color = new Color("#fde047"), Scale = 1.25f, TicksLeft = 60, MaxTicks = 60 });
            }
            if (_world.Players.Count >= 2)
            {
                var p2 = _world.Players[1];
                // Trigger a Pet Revive rune burst on 2P's pet!
                if (p2.ActiveSpirits.Count > 0)
                {
                    var sp2 = p2.ActiveSpirits[0];
                    sp2.Hp = sp2.MaxHp;
                    sp2.DownedTicks = 0;
                    sp2.ReviveFlashTicks = 36;
                    float demoPetLineR = sp2.IsHealer ? 1f : (sp2.LineId == "stone_golem" ? 2f : (sp2.LineId == "frost_dragon" ? 4f : (sp2.LineId == "flame_tiger" ? 5f : 3f)));
                    _bursts.Add(new VfxBurst { Kind = "pet_revive", Pos = new Vector2(sp2.Pos.X, sp2.Pos.Y), Radius = demoPetLineR, MaxTicks = 44, Ticks = 14 });
                    SpawnSkillParticles("pet_revive", new Vector2(sp2.Pos.X, sp2.Pos.Y), demoPetLineR, 1);
                    _floats.Add(new FloatingText { Pos = new Vector2(sp2.Pos.X - 18f, sp2.Pos.Y - 28f), Text = $"{sp2.Name} 重生!", Color = new Color("#e879f9"), Scale = 1.15f, TicksLeft = 60, MaxTicks = 60 });
                }
            }
            ShowToast("角色无限复活 & 宠物魂茧重生已开启", new Color("#4ade80"));
        }
        else if (_demoTick == 360)
        {
            _mode = ScreenMode.WorldMapModal;
            _world.IsPaused = true;
            PlaySfx("ui_click", 0f, -5f, 0);
        }
        else if (_demoTick == 465)
        {
            DemoWarpChapter(4); // 吧嗒路 (跳跳兔 + 吧嗒路BOSS)
        }
        else if (_demoTick == 735)
        {
            DemoWarpChapter(6); // 通天藤林 (树精卫兵 + 树妖王BOSS + 雾霭森林背景)
        }
        else if (_demoTick == 975)
        {
            _mode = ScreenMode.BagModal;
            _world.IsPaused = true;
            PlaySfx("ui_click", 0f, -5f, 0);
        }
        else if (_demoTick == 1065)
        {
            DemoWarpChapter(9); // 岩石丘陵 (小石怪 + 石怪BOSS + 岩石图腾背景)
        }
        else if (_demoTick == 1275)
        {
            DemoWarpChapter(11); // 元素城堡 (元素守卫 + 元素领主BOSS + 元素城堡背景)
        }
    }

    private InputFrame BuildDemoInput(int idx)
    {
        if (System.Environment.GetEnvironmentVariable("SHENBING_ROYAL_PETS_LIVE") == "1")
            return BuildRoyalPetsLiveInput(idx);
        InputFrame f = default;
        if (idx >= _world.Players.Count) return f;
        var pl = _world.Players[idx];
        // Keep demo heroes energized so skills & VFX fire non-stop
        if (pl.Hp < pl.MaxHp * 0.45f) pl.Hp = pl.MaxHp;
        if (pl.Mp < pl.MaxMp * 0.35f) pl.Mp = pl.MaxMp;

        // Find nearest alive enemy (prefer Boss)
        EnemyEntity? target = null;
        float bestDist = 99999f;
        foreach (var e in _world.Enemies)
        {
            if (e.Dead) continue;
            float d = MathF.Abs(e.Pos.X - pl.Pos.X) - (e.IsBoss ? 120f : 0f);
            if (d < bestDist) { bestDist = d; target = e; }
        }
        if (target == null)
        {
            f.MoveX = pl.Pos.X < 1900f ? 1 : -1;
            return f;
        }

        float dx = target.Pos.X - pl.Pos.X;
        float desiredDist = idx == 0 ? 75f : 230f;
        if (MathF.Abs(dx) > desiredDist)
            f.MoveX = dx > 0 ? 1 : -1;
        else if (idx == 1 && MathF.Abs(dx) < 120f)
            f.MoveX = dx > 0 ? -1 : 1;

        int phase = (_demoTick + idx * 65) % 240;
        if (phase == 28) f.SkillSlotPressed = 1;
        else if (phase == 92) f.SkillSlotPressed = 2;
        else if (phase == 156) f.SkillSlotPressed = 3;
        else if (phase == 216) f.SkillSlotPressed = 4;
        else if (phase % 26 == 0) f.AttackPressed = true;

        if ((_demoTick + idx * 71) % 160 == 0) f.JumpPressed = true;
        return f;
    }

    public override void _Process(double delta)
    {
        float dt = Math.Clamp((float)delta, 0.0005f, 0.10f);
        if (_mode == ScreenMode.Playing && !_world.IsPaused && !_settingsMenuOpen)
            _simRenderSec += dt;
        if (_mode == ScreenMode.WorldMapModal)
        {
            float clampedDt = Math.Min(dt, 0.033f);
            _mapUiSec += clampedDt;
            Vector2 probePos = (_demoRecordMode && _mousePos.LengthSquared() < 4f) ? WorldMapArtCenters[11] : _mousePos;
            int hoveredCh = _codexModalOpen ? -1 : PickHoveredWorldMapChapter(probePos);
            _lastHoveredMapChapter = hoveredCh;
            float alpha = _demoRecordMode ? 0.42f : (1f - MathF.Exp(-14f * clampedDt));
            for (int ch = 0; ch <= SimulationWorld.TotalChapters; ch++)
            {
                float target = (ch == hoveredCh) ? 1f : 0f;
                float next = Mathf.Lerp(_mapPuzzleLift[ch], target, alpha);
                if (MathF.Abs(next - target) < 0.004f) next = target;
                _mapPuzzleLift[ch] = next;
            }
        }
        // Keep UI micro-animations, breathing glows, blinking text carets, toasts, and interpolated combat camera/sprites silky at native monitor refresh rate!
        if (!_gearAuditMode && !_combatAuditMode)
            QueueRedraw();
    }

    public override void _PhysicsProcess(double delta)
    {
        _sfxPlayedThisTick = 0;
        bool enterNow = Input.IsPhysicalKeyPressed(Key.Enter) || Input.IsPhysicalKeyPressed(Key.KpEnter);
        bool spaceNow = Input.IsPhysicalKeyPressed(Key.Space);
        bool leftNow = Input.IsPhysicalKeyPressed(Key.Left) || Input.IsPhysicalKeyPressed(Key.A);
        bool rightNow = Input.IsPhysicalKeyPressed(Key.Right) || Input.IsPhysicalKeyPressed(Key.D);
        bool tabNow = Input.IsPhysicalKeyPressed(Key.Tab);
        bool fNow = Input.IsPhysicalKeyPressed(Key.F);
        bool escNow = Input.IsPhysicalKeyPressed(Key.Escape);
        bool lNow = Input.IsPhysicalKeyPressed(Key.L);
        bool bNow = Input.IsPhysicalKeyPressed(Key.B);
        bool upNow = Input.IsPhysicalKeyPressed(Key.Up) || Input.IsPhysicalKeyPressed(Key.W);
        bool downNow = Input.IsPhysicalKeyPressed(Key.Down) || Input.IsPhysicalKeyPressed(Key.S);
        bool k1Now = Input.IsPhysicalKeyPressed(Key.Key1);
        bool k2Now = Input.IsPhysicalKeyPressed(Key.Key2);
        bool xNow = Input.IsPhysicalKeyPressed(Key.X);
        bool rNow = Input.IsPhysicalKeyPressed(Key.R);
        bool delNow = Input.IsPhysicalKeyPressed(Key.Delete) || Input.IsPhysicalKeyPressed(Key.Backspace);
        bool f5Now = Input.IsPhysicalKeyPressed(Key.F5);
        bool f8Now = Input.IsPhysicalKeyPressed(Key.F8);
        bool f9Now = Input.IsPhysicalKeyPressed(Key.F9);
        bool gNow = Input.IsPhysicalKeyPressed(Key.G);
        bool oNow = Input.IsPhysicalKeyPressed(Key.O);
        bool pSwitchNow = Input.IsPhysicalKeyPressed(_input.GetKey("p1_sp_switch"));
        bool p2SwitchNow = Input.IsPhysicalKeyPressed(_input.GetKey("p2_sp_switch"));

        bool enterEdge = enterNow && !_enterPrev;
        bool spaceEdge = spaceNow && !_spacePrev;
        bool leftEdge = leftNow && !_leftPrev;
        bool rightEdge = rightNow && !_rightPrev;
        bool tabEdge = tabNow && !_tabPrev;
        bool fEdge = fNow && !_fPrev;
        bool escEdge = escNow && !_escPrev;
        bool lEdge = lNow && !_lPrev;
        bool bEdge = bNow && !_bPrev;
        bool upEdge = upNow && !_upPrev;
        bool downEdge = downNow && !_downPrev;
        bool k1Edge = k1Now && !_k1Prev;
        bool k2Edge = k2Now && !_k2Prev;
        bool xEdge = xNow && !_xPrev;
        bool rEdge = rNow && !_rPrev;
        bool delEdge = delNow && !_delPrev;
        bool f5Edge = f5Now && !_f5Prev;
        bool f8Edge = f8Now && !_f8Prev;
        bool f9Edge = f9Now && !_f9Prev;
        bool gEdge = gNow && !_gPrev;
        bool oEdge = oNow && !_oPrev;
        bool pSwitchEdge = pSwitchNow && !_pSwitchPrev;
        bool p2SwitchEdge = p2SwitchNow && !_p2SwitchPrev;

        _enterPrev = enterNow; _spacePrev = spaceNow; _leftPrev = leftNow; _rightPrev = rightNow;
        _tabPrev = tabNow; _fPrev = fNow; _escPrev = escNow; _lPrev = lNow;
        _bPrev = bNow; _upPrev = upNow; _downPrev = downNow; _k1Prev = k1Now; _k2Prev = k2Now; _xPrev = xNow; _rPrev = rNow; _delPrev = delNow;
        _f5Prev = f5Now; _f8Prev = f8Now; _f9Prev = f9Now; _gPrev = gNow; _oPrev = oNow;
        _pSwitchPrev = pSwitchNow; _p2SwitchPrev = p2SwitchNow;

        if (_toastTicks > 0) _toastTicks--;
        if (_potQtyCapFlashTicks > 0) _potQtyCapFlashTicks--;
        if (_petAcquireBannerTicks > 0 && _mode == ScreenMode.Playing && !_settingsMenuOpen) _petAcquireBannerTicks--;
        if (_bagSwitchPulseTicks > 0)
        {
            _bagSwitchPulseTicks--;
            if (_mode == ScreenMode.BagModal) QueueRedraw();
        }
        if (_mode != _prevScreenMode)
        {
            _input.ResetState();
            FlushPendingAutoSave();
            _prevScreenMode = _mode;
        }
        if (_autoSaveDebounceTicks > 0)
        {
            _autoSaveDebounceTicks--;
            if (_autoSaveDebounceTicks == 0) FlushPendingAutoSave(force: true);
        }
        if (_mode != ScreenMode.Title && _world.Players.Count > 0 && _activeSaveSlot > 0 && !_demoRecordMode && !_gearAuditMode && !_combatAuditMode)
        {
            _periodicAutoSaveTimerSec += delta;
            if (_periodicAutoSaveTimerSec >= PeriodicAutoSaveIntervalSec)
            {
                _periodicAutoSaveTimerSec -= PeriodicAutoSaveIntervalSec;
                _autoSaveDebounceTicks = 0;
                SaveGameToSlot(_activeSaveSlot, isAuto: true, silent: true);
            }
        }
        if (f8Edge) ToggleAudioMute();

        TickAutoUpdater();
        if (_updateUiAuditMode)
        {
            QueueRedraw();
            return;
        }
        if (_updateModalOpen)
        {
            QueueRedraw();
            return;
        }

        if (_demoRecordMode)
        {
            RunDemoDirectorTick();
            if (_mode != ScreenMode.Playing)
            {
                QueueRedraw();
                return;
            }
        }

        if (_gearAuditMode)
        {
            RunGearAuditTick();
            QueueRedraw();
            return;
        }

        if (_combatAuditMode)
        {
            RunCombatAuditTick();
            QueueRedraw();
            return;
        }

        if (_mode == ScreenMode.Title)
        {
            if (leftEdge || rightEdge)
            {
                _selectedClass = _selectedClass == PlayerClass.Mage ? PlayerClass.Swordsman : PlayerClass.Mage;
                PlaySfx("ui_click", 0f, -5f, 0);
            }
            if (tabEdge) { _coopMode = !_coopMode; PlaySfx("ui_click", 0f, -5f, 0); }
            if (f9Edge) { OpenSaveLoadModal(ScreenMode.Title); return; }
            if (enterEdge || spaceEdge)
                StartNewGame();
            QueueRedraw();
            return;
        }

        if (_mode == ScreenMode.SaveLoadModal || _mode == ScreenMode.KeybindModal)
        {
            if (escEdge && _rebindingActionId == null)
            {
                if (_mode == ScreenMode.SaveLoadModal && _saveDeleteConfirmSlot > 0)
                {
                    _saveDeleteConfirmSlot = 0;
                    PlaySfx("ui_click", 0f, -5f, 0);
                    QueueRedraw();
                    return;
                }
                _mode = _modalReturnMode;
                if (_mode == ScreenMode.Playing) _world.IsPaused = false;
                PlaySfx("ui_click", 0f, -5f, 0);
                QueueRedraw();
            }
            return;
        }

        if (_mode == ScreenMode.ShopModal)
        {
            if (escEdge || oEdge)
            {
                if (_shopDupPickerOpen)
                {
                    _shopDupPickerOpen = false;
                }
                else
                {
                    _shopDupPickerOpen = false;
                    _mode = _shopReturnMode;
                    _world.IsPaused = (_mode != ScreenMode.Playing);
                }
                PlaySfx("ui_click", 0f, -5f, 0);
                QueueRedraw();
            }
            return;
        }

        if (_mode == ScreenMode.WorldMapModal)
        {
            if ((escEdge || gEdge) && _codexModalOpen)
            {
                _codexModalOpen = false;
                PlaySfx("ui_click", 0f, -5f, 0);
                QueueRedraw();
                return;
            }
            if (gEdge || escEdge)
            {
                _codexModalOpen = false;
                _mode = ScreenMode.Playing;
                _world.IsPaused = false;
                PlaySfx("ui_click", 0f, -5f, 0);
                QueueRedraw();
            }
            return;
        }

        if (_mode == ScreenMode.ForgeModal)
        {
            if ((escEdge || fEdge) && _resetModalItemUuid != null)
            {
                _resetModalItemUuid = null;
                PlaySfx("ui_click", 0f, -5f, 0);
                QueueRedraw();
                return;
            }
            if (fEdge || escEdge)
            {
                _resetModalItemUuid = null;
                _mode = ScreenMode.Playing;
                _world.IsPaused = false;
            }
            else if (lEdge && _resetModalItemUuid == null)
            {
                if (_world.LuckyGems <= 0)
                {
                    _useLuckyGem = false;
                    _forgeMessage = "当前背包暂无幸运宝石（通关奖励或前往神兵商店购买）";
                    PlaySfx("forge_fail", 0f, -5f, 0);
                }
                else
                {
                    _useLuckyGem = !_useLuckyGem;
                    _forgeMessage = _useLuckyGem ? "已开启幸运宝石（成功率 +25%）" : "已关闭幸运宝石（按基础概率强化）";
                    PlaySfx("ui_click", 0f, -4f, 0);
                }
                QueueRedraw();
            }
            else if ((leftEdge || rightEdge) && _resetModalItemUuid == null && _world.SharedInventory.Count > 0)
            {
                int dir = rightEdge ? 1 : -1;
                _bagSelectedIdx = (_bagSelectedIdx + dir + _world.SharedInventory.Count) % _world.SharedInventory.Count;
                _bagPage = _bagSelectedIdx / 24;
                var nextT = GetForgeTargetItem();
                _forgeMessage = nextT != null ? $"已切换强化目标：【{nextT.Name} +{nextT.EnhanceLevel}】" : _forgeMessage;
                QueueRedraw();
            }
            else if (enterEdge && _resetModalItemUuid == null && _forgeTab == 0 && _world.Players.Count > 0 && (GetForgeTargetItem()?.EnhanceLevel ?? 10) < 10)
            {
                ExecuteForgeEnhance();
                QueueRedraw();
            }
            return;
        }

        if (_mode == ScreenMode.PetModal)
        {
            if (_petReleaseConfirmOpen)
            {
                if (escEdge)
                {
                    _petReleaseConfirmOpen = false;
                    _petReleaseConfirmIds.Clear();
                    PlaySfx("ui_click", 0f, -5f, 0);
                    QueueRedraw();
                }
                return;
            }
            if (escEdge && _petCtxSpiritId != null)
            {
                _petCtxSpiritId = null;
                PlaySfx("ui_click", 0f, -5f, 0);
                QueueRedraw();
                return;
            }
            if (escEdge || pSwitchEdge || p2SwitchEdge)
            {
                _petReleaseSelectMode = false;
                _petReleaseSelectedIds.Clear();
                _petCtxSpiritId = null;
                _mode = _petReturnMode;
                if (_mode == ScreenMode.Playing) _world.IsPaused = false;
                PlaySfx("ui_click", 0f, -5f, 0);
                QueueRedraw();
            }
            else if (tabEdge && _world.Players.Count > 1)
            {
                _petViewPlayer = 1 - Math.Clamp(_petViewPlayer, 0, 1);
                PlaySfx("ui_click", 0f, -4f, 0);
                QueueRedraw();
            }
            return;
        }
        if (_mode == ScreenMode.BagModal)
        {
            if (_potQtyModalOpen || _potReplaceConfirmOpen || _potionCtxId != null)
            {
                if (escEdge)
                {
                    if (_potReplaceConfirmOpen) _potReplaceConfirmOpen = false;
                    else if (_potQtyModalOpen) _potQtyModalOpen = false;
                    else _potionCtxId = null;
                    PlaySfx("ui_click", 0f, -5f, 0);
                    QueueRedraw();
                }
                return;
            }
            if (escEdge && (_dragItemUuid != null || _dragItemPressUuid != null || _dragPotionId != null || _dragPotionPressId != null))
            {
                _dragItemUuid = null;
                _dragItemPressUuid = null;
                _dragFromPaperDollPlayer = -1;
                CancelPotionDragOnly();
                _bagMessage = "已取消拖拽";
                PlaySfx("ui_click", 0f, -6f, 0);
                QueueRedraw();
                return;
            }
            bool hasBagOverlay = _bagUnlockConfirmOpen || _resetModalItemUuid != null || _dismantleConfirmOpen || _pendingSellMode != 0 || _ctxMenuItemUuid != null;
            if ((escEdge || bEdge) && hasBagOverlay)
            {
                if (_bagUnlockConfirmOpen) _bagUnlockConfirmOpen = false;
                else if (_resetModalItemUuid != null) _resetModalItemUuid = null;
                else if (_dismantleConfirmOpen) _dismantleConfirmOpen = false;
                else if (_pendingSellMode != 0) _pendingSellMode = 0;
                else _ctxMenuItemUuid = null;
                PlaySfx("ui_click", 0f, -5f, 0);
                QueueRedraw();
                return;
            }
            if (bEdge || escEdge)
            {
                ResetBagTransientState();
                _mode = ScreenMode.Playing;
                _world.IsPaused = false;
            }
            else if (hasBagOverlay)
            {
                if (enterEdge && _bagUnlockConfirmOpen)
                    HandleBagUnlockConfirmClick(new Vector2(550f, 450f));
            }
            else if ((upEdge || downEdge || leftEdge || rightEdge) && _bagTab == 0)
            {
                var navBag = _world.GetUnequippedBagItems();
                int visCnt = Math.Min(_world.UnlockedBagSlots, navBag.Count);
                if (visCnt > 0)
                {
                    string? curUuid = (_bagSelectedIdx >= 0 && _bagSelectedIdx < _world.SharedInventory.Count) ? _world.SharedInventory[_bagSelectedIdx].Uuid : null;
                    int curSub = curUuid != null ? navBag.FindIndex(0, visCnt, x => x.Uuid == curUuid) : 0;
                    if (curSub < 0) curSub = 0;
                    int step = upEdge ? -SimulationWorld.BagGridColumns : (downEdge ? SimulationWorld.BagGridColumns : (leftEdge ? -1 : 1));
                    int nxtSub = ((curSub + step) % visCnt + visCnt) % visCnt;
                    _bagPage = Math.Clamp(nxtSub / SimulationWorld.BagPageSize, 0, SimulationWorld.TotalBagPages - 1);
                    int fullIdx = _world.SharedInventory.FindIndex(x => x.Uuid == navBag[nxtSub].Uuid);
                    if (fullIdx >= 0) _bagSelectedIdx = fullIdx;
                }
            }

            else if (tabEdge && !_bagUnlockConfirmOpen && _world.Players.Count > 1 && _pendingSellMode == 0 && !_dismantleConfirmOpen && _resetModalItemUuid == null)
            {
                SwitchBagViewPlayer(1 - Math.Clamp(_bagViewPlayer, 0, 1));
            }
            else if (enterEdge && _bagUnlockConfirmOpen)
            {
                HandleBagUnlockConfirmClick(new Vector2(550f, 450f));
            }
            else if (enterEdge && !_bagUnlockConfirmOpen && _pendingSellMode == 0 && !_dismantleConfirmOpen && _resetModalItemUuid == null && _bagSelectedIdx >= 0 && _bagSelectedIdx < _world.SharedInventory.Count)
            {
                int targetPi = Math.Clamp(_bagViewPlayer, 0, Math.Max(0, _world.Players.Count - 1));
                var it = _world.SharedInventory[_bagSelectedIdx];
                var res = _world.EquipFromSharedBag(targetPi, it.Uuid, it.Slot, it.IsOffHandOnly);
                _bagMessage = res.Message;
                if (res.Ok) MarkAutoSaveDirty();
                else ShowToast(res.Message, new Color("#fca5a5"));
            }
            else if (k1Edge && _pendingSellMode == 0 && !_dismantleConfirmOpen && _resetModalItemUuid == null && _bagSelectedIdx >= 0 && _bagSelectedIdx < _world.SharedInventory.Count)
            {
                var it = _world.SharedInventory[_bagSelectedIdx];
                var res = _world.EquipFromSharedBag(0, it.Uuid, it.Slot, it.IsOffHandOnly);
                _bagMessage = res.Message;
                if (res.Ok) MarkAutoSaveDirty();
            }
            else if (k2Edge && _pendingSellMode == 0 && !_dismantleConfirmOpen && _resetModalItemUuid == null && _world.Players.Count > 1 && _bagSelectedIdx >= 0 && _bagSelectedIdx < _world.SharedInventory.Count)
            {
                var it = _world.SharedInventory[_bagSelectedIdx];
                var res = _world.EquipFromSharedBag(1, it.Uuid, it.Slot, it.IsOffHandOnly);
                _bagMessage = res.Message;
                if (res.Ok) MarkAutoSaveDirty();
            }
            else if (xEdge && _pendingSellMode == 0 && !_dismantleConfirmOpen && _resetModalItemUuid == null && _world.Players.Count > 1)
            {
                bool swapped = _world.SwapMainWeaponsBetweenPlayers();
                _bagMessage = swapped ? "已一键互换 1P 与 2P 主手武器！" : "当前无法互换主手武器（请检查职业与等级需求）";
                if (swapped) MarkAutoSaveDirty();
            }
            else if (rEdge && _pendingSellMode == 0 && !_dismantleConfirmOpen && _resetModalItemUuid == null)
            {
                string? prevUuid = (_bagSelectedIdx >= 0 && _bagSelectedIdx < _world.SharedInventory.Count) ? _world.SharedInventory[_bagSelectedIdx].Uuid : null;
                _bagMessage = _world.SortSharedInventory();
                ReselectBagItemByUuid(prevUuid);
                MarkAutoSaveDirty();
            }
            else if (delEdge && _pendingSellMode == 0 && !_dismantleConfirmOpen && _resetModalItemUuid == null && _bagSelectedIdx >= 0 && _bagSelectedIdx < _world.SharedInventory.Count)
            {
                string? prevUuid = _world.SharedInventory[_bagSelectedIdx].Uuid;
                var res = _world.SellItemFromSharedBag(prevUuid);
                _bagMessage = res.Message;
                if (res.Ok) MarkAutoSaveDirty();
                ReselectBagItemByUuid(prevUuid);
            }
            QueueRedraw();
            return;
        }

        if (_world.StageFailed)
        {
            if (!_stageFailAutoSaved)
            {
                _stageFailAutoSaved = true;
                SaveGameNow(true);
            }
            if (enterEdge)
            {
                _world.IsPaused = false;
                _settingsMenuOpen = false;
                CancelAllHeroCharges();
                _world.LoadChapter(_world.CurrentChapter);
                _camX = 0f;
                ResetPresentationFx();
                _stageClearAutoSaved = false;
                _stageFailAutoSaved = false;
                _exitPortalLatched = false;
                PlaySfx("ui_click", 0f, -4f, 0);
                ShowToast("重整旗鼓，重新挑战本关！", new Color("#facc15"));
            }
            else if (escEdge)
            {
                _world.IsPaused = false;
                _settingsMenuOpen = false;
                CancelAllHeroCharges();
                _world.LoadChapter(0);
                _camX = 0f;
                ResetPresentationFx();
                _stageClearAutoSaved = false;
                _stageFailAutoSaved = false;
                _exitPortalLatched = false;
                PlaySfx("blink", 0f, -4f, 0);
                ShowToast("已返回原色村休整", new Color("#7dd3fc"));
            }
            QueueRedraw();
            return;
        }

        if (oEdge)
        {
            OpenShopModal();
            return;
        }

        if (bEdge)
        {
            CancelAllHeroCharges();
            _settingsMenuOpen = false;
            _mode = ScreenMode.BagModal;
            _world.IsPaused = true;
            _bagMessage = DefaultBagGuideMsg;
            _bagSelectedIdx = Math.Clamp(_bagSelectedIdx, 0, Math.Max(0, _world.SharedInventory.Count - 1));
            _bagPage = Math.Clamp(_bagPage, 0, SimulationWorld.TotalBagPages - 1);
            QueueRedraw();
            return;
        }

        if (fEdge)
        {
            bool anyNearSmith = false;
            bool anyNearKeeper = false;
            bool anyNearPortal = false;
            for (int pi = 0; pi < _world.Players.Count; pi++)
            {
                var pl = _world.Players[pi];
                if (pl.State == HfState.Dead) continue;
                float cx = pl.Pos.X + pl.Width * 0.5f;
                if (MathF.Abs(cx - 520f) <= 165f) anyNearSmith = true;
                else if (MathF.Abs(cx - 960f) <= 165f) anyNearKeeper = true;
                if (cx > 1680f) anyNearPortal = true;
            }
            if (_world.IsSafeTown && anyNearSmith)
            {
                CancelAllHeroCharges();
                _settingsMenuOpen = false;
                _mode = ScreenMode.ForgeModal;
                _world.IsPaused = true;
                PlaySfx("ui_click", 0f, -4f, 0);
                QueueRedraw();
                return;
            }
            else if (_world.IsSafeTown && anyNearKeeper)
            {
                _settingsMenuOpen = false;
                _mode = ScreenMode.BagModal;
                _world.IsPaused = true;
                PlaySfx("ui_click", 0f, -4f, 0);
                QueueRedraw();
                return;
            }
            else if (_world.IsSafeTown && anyNearPortal)
            {
                _settingsMenuOpen = false;
                _mode = ScreenMode.WorldMapModal;
                _world.IsPaused = true;
                PlaySfx("blink", 0f, -4f, 0);
                QueueRedraw();
                return;
            }
            else
            {
                PlaySfx("forge_fail", 0f, -5f, 0);
                ShowToast(_world.IsSafeTown ? "走近铁匠铺 / 仓库管理员 / 右侧传送门即可按 [F] 交互" : "请返回原色村铁匠铺处按 [F] 强化装备", new Color("#facc15"));
            }
        }
        if (pSwitchEdge && _world.Players.Count > 0)
        {
            OpenPetModal(ScreenMode.Playing, 0);
            return;
        }
        if (p2SwitchEdge && _world.Players.Count > 1)
        {
            OpenPetModal(ScreenMode.Playing, 1);
            return;
        }
        if (f5Edge) SaveGameNow(false);
        if (f9Edge) { OpenSaveLoadModal(ScreenMode.Playing); return; }
        if (escEdge)
        {

            _settingsMenuOpen = !_settingsMenuOpen;
            _world.IsPaused = _settingsMenuOpen;
            _input.ResetState();
            PlaySfx("ui_click", 0f, -5f, 0);
            QueueRedraw();
            return;
        }
        if (_world.StageCleared && !_stageClearAutoSaved)
        {
            _stageClearAutoSaved = true;
            PlaySfx("levelup", 0f, -2f, 0);
            SaveGameNow(true);
        }
        if (gEdge)
        {
            _settingsMenuOpen = false;
            _mode = ScreenMode.WorldMapModal;
            _world.IsPaused = true;
            PlaySfx("ui_click", 0f, -5f, 0);
            QueueRedraw();
            return;
        }
        if (_world.IsSafeTown && enterEdge && _world.Players.Any(pl => pl.State != HfState.Dead && pl.Pos.X > 1650f))
        {
            _mode = ScreenMode.WorldMapModal;
            _world.IsPaused = true;
            PlaySfx("blink", 0f, -4f, 0);
            QueueRedraw();
            return;
        }
        if (!_world.IsSafeTown && _world.StageCleared && _world.Players.Count > 0)
        {
            bool anyNearExit = false;
            bool anyAtExit = false;
            bool allResetClear = true;
            for (int pi = 0; pi < _world.Players.Count; pi++)
            {
                var pl = _world.Players[pi];
                if (pl.State == HfState.Dead) continue;
                if (pl.Pos.X > _world.WorldWidth - 175f) anyNearExit = true;
                if (pl.Pos.X >= _world.WorldWidth - 108f) anyAtExit = true;
                if (pl.Pos.X >= _world.WorldWidth - 148f) allResetClear = false;
            }
            if (allResetClear) _exitPortalLatched = false;
            if ((enterEdge && anyNearExit) || (anyAtExit && !_exitPortalLatched))
            {
                _exitPortalLatched = true;
                _mode = ScreenMode.WorldMapModal;
                _world.IsPaused = true;
                PlaySfx("blink", 0f, -4f, 0);
                QueueRedraw();
                return;
            }
        }
        // Portal traversal is handled at left/right portals so players can keep grinding seamlessly after unlocking.

        _prevCamX = _camX;
        for (int pi = 0; pi < _world.Players.Count && pi < _prevHeroPos.Length; pi++)
        {
            _prevHeroPos[pi] = new Vector2(_world.Players[pi].Pos.X, _world.Players[pi].Pos.Y);
            _prevHeroPosValid[pi] = true;
            var spPrev = _world.Players[pi].ActiveSpirit;
            if (spPrev != null)
                _prevPetPos[spPrev.Id] = new Vector2(spPrev.Pos.X, spPrev.Pos.Y);
        }
        _prevEnemyPos.Clear();
        for (int ei = 0; ei < _world.Enemies.Count; ei++)
        {
            var ePrev = _world.Enemies[ei];
            if (!ePrev.Dead) _prevEnemyPos[ePrev.Id] = new Vector2(ePrev.Pos.X, ePrev.Pos.Y);
        }
        _prevProjPos.Clear();
        for (int pri = 0; pri < _world.Projectiles.Count; pri++)
        {
            var prPrev = _world.Projectiles[pri];
            if (prPrev.Active) _prevProjPos[prPrev.Id] = new Vector2(prPrev.Pos.X, prPrev.Pos.Y);
        }
        _prevOrbPos.Clear();
        for (int oi = 0; oi < _world.Orbs.Pool.Length; oi++)
        {
            var oPrev = _world.Orbs.Pool[oi];
            if (oPrev.Active) _prevOrbPos[oi] = new Vector2(oPrev.Pos.X, oPrev.Pos.Y);
        }
        _prevLootPos.Clear();
        for (int li = 0; li < _world.Loots.Count; li++)
        {
            var lPrev = _world.Loots[li];
            _prevLootPos[lPrev.Id] = new Vector2(lPrev.Pos.X, lPrev.Pos.Y);
        }

        _world.SyncCameraX(_camX);
        var p1 = _demoRecordMode ? BuildDemoInput(0) : _input.SampleP1(_world.Players.Count > 0 ? _world.Players[0].Class : _selectedClass);
        var p2 = _demoRecordMode ? BuildDemoInput(1) : _input.SampleP2(_world.Players.Count > 1 ? _world.Players[1].Class : PlayerClass.Swordsman);
        _world.StepTick(p1, p2);
        for (int pi = 0; pi < _world.Players.Count; pi++)
        {
            // Snap interpolation origin across instant teleports (Blink / leash) so neither heroes nor pets slide across screen!
            if (pi < _prevHeroPos.Length &&
                (MathF.Abs(_world.Players[pi].Pos.X - _prevHeroPos[pi].X) > 48f || MathF.Abs(_world.Players[pi].Pos.Y - _prevHeroPos[pi].Y) > 48f))
            {
                _prevHeroPos[pi] = new Vector2(_world.Players[pi].Pos.X, _world.Players[pi].Pos.Y);
            }
            var spNow = _world.Players[pi].ActiveSpirit;
            if (spNow != null && _prevPetPos.TryGetValue(spNow.Id, out Vector2 pp) &&
                (MathF.Abs(spNow.Pos.X - pp.X) > 48f || MathF.Abs(spNow.Pos.Y - pp.Y) > 48f))
            {
                _prevPetPos[spNow.Id] = new Vector2(spNow.Pos.X, spNow.Pos.Y);
            }
        }
        for (int ei = 0; ei < _world.Enemies.Count; ei++)
        {
            var eNow = _world.Enemies[ei];
            if (!eNow.Dead && _prevEnemyPos.TryGetValue(eNow.Id, out Vector2 ep) &&
                (eNow.SkipNextInterp || MathF.Abs(eNow.Pos.X - ep.X) > 48f || MathF.Abs(eNow.Pos.Y - ep.Y) > 48f))
            {
                _prevEnemyPos[eNow.Id] = new Vector2(eNow.Pos.X, eNow.Pos.Y);
                eNow.SkipNextInterp = false;
            }
        }

        // Update multi-frame walk phase & ASPD-paced attack/cast animation timers (paused cleanly during HitstopTicks!)
        for (int i = 0; i < _world.Players.Count; i++)
        {
            var pl = _world.Players[i];
            var inp = i == 0 ? p1 : p2;
            int atkT = _attackAnimTicks.GetValueOrDefault(pl.PlayerIndex, 0);
            if (pl.State == HfState.Attack || pl.State == HfState.SkillCast || inp.SkillSlotPressed > 0 ||
                _world.GetWhirlTicks(pl.PlayerIndex) > 0 || _world.GetDashTicks(pl.PlayerIndex) > 0)
            {
                int curCd = _world.GetAttackCooldown(pl.PlayerIndex);
                int maxCd = pl.State == HfState.Attack
                    ? Math.Clamp(_world.GetLastAttackMaxCooldown(pl.PlayerIndex), 8, 18)
                    : 18;
                _attackAnimMaxTicks[pl.PlayerIndex] = maxCd;
                atkT = (pl.State == HfState.Attack && curCd > 0) ? Math.Clamp(curCd + 2, 6, maxCd) : maxCd;
            }
            else if (atkT > 0 && pl.HitstopTicks <= 0)
            {
                atkT--;
            }
            _attackAnimTicks[pl.PlayerIndex] = atkT;

            float wp = _walkPhase.GetValueOrDefault(pl.PlayerIndex, 0f);
            if (pl.OnGround && MathF.Abs(pl.Vel.X) > 0.3f)
            {
                wp += MathF.Abs(pl.Vel.X) * 0.048f;
                _walkStopGraceTicks[pl.PlayerIndex] = 3;
            }
            else if (pl.OnGround)
            {
                int grace = _walkStopGraceTicks.GetValueOrDefault(pl.PlayerIndex, 0);
                if (grace > 0) _walkStopGraceTicks[pl.PlayerIndex] = grace - 1;
                else wp = 0f;
            }
            _walkPhase[pl.PlayerIndex] = wp;

            // Spawn sprite afterimage ghosts during 突刺, 旋风斩, 大地崩坏 dive (matching active Royal Fusion Armor sheet!)
            int dT = _world.GetDashTicks(pl.PlayerIndex);
            int wT = _world.GetWhirlTicks(pl.PlayerIndex);
            int esP = _world.GetEarthShatterPhase(pl.PlayerIndex);
            int ghostDesiredFrame = esP == 2 ? 3 : 4;
            var pSheet = ResolveHeroRenderSheet(pl, ghostDesiredFrame, out int ghostRenderFrame, out int ghostTotalFrames);
            if (pSheet != null)
            {
                Vector2 fp = new(pl.Pos.X + pl.Width * 0.5f, pl.Pos.Y + pl.Height + 5f);
                if (dT > 0)
                {
                    _ghosts.Add(new AfterimageGhost { Sheet = pSheet, FrameIdx = ghostRenderFrame, TotalFrames = ghostTotalFrames, FootPos = fp, DrawSize = 68f, FlipH = pl.Facing < 0, Tint = new Color(0.38f, 0.88f, 1f, 0.55f), TicksLeft = 10, MaxTicks = 10 });
                }
                else if (wT > 0 && wT % 2 == 0)
                {
                    bool spinFlip = MathF.Cos(wT * 0.65f) < 0f;
                    _ghosts.Add(new AfterimageGhost { Sheet = pSheet, FrameIdx = ghostRenderFrame, TotalFrames = ghostTotalFrames, FootPos = fp, DrawSize = 66f, FlipH = spinFlip, Tint = new Color(0.52f, 0.92f, 1f, 0.36f), TicksLeft = 7, MaxTicks = 7 });
                }
                else if (esP == 2)
                {
                    _ghosts.Add(new AfterimageGhost { Sheet = pSheet, FrameIdx = ghostRenderFrame, TotalFrames = ghostTotalFrames, FootPos = fp, DrawSize = 66f, FlipH = pl.Facing < 0, Tint = new Color(1f, 0.55f, 0.15f, 0.65f), TicksLeft = 9, MaxTicks = 9 });
                }
            }
        }

        foreach (var ev in _world.VisualEvents)
        {
            if (ev.Kind == "enemy_death")
            {
                bool isBoss = ev.Radius >= 1000f;
                int rawKind = (int)MathF.Round(isBoss ? (ev.Radius - 1000f) : ev.Radius);
                float h = isBoss ? 68f : 34f;
                float w = isBoss ? 66f : 32f;
                int mt = isBoss ? 40 : 20;
                if (_dyingEnemies.Count >= 24) _dyingEnemies.RemoveAt(0);
                _dyingEnemies.Add(new DyingEnemyGhost
                {
                    FootPos = new Vector2(ev.X + w * 0.5f, ev.Y + h),
                    IsBoss = isBoss,
                    BossKind = isBoss ? (BossKind)rawKind : BossKind.None,
                    VisualKind = isBoss ? MobVisualKind.Slime : (MobVisualKind)rawKind,
                    Facing = ev.Facing,
                    Name = ev.Text,
                    TicksLeft = mt,
                    MaxTicks = mt
                });
                continue;
            }
            if (ev.Kind == "pet_acquire")
            {
                _petAcquireBannerText = ev.Text;
                int specIdx = Math.Clamp((int)MathF.Round(ev.Radius), 0, PetCatalog.All.Length - 1);
                _petAcquireBannerLineId = PetCatalog.All[specIdx].LineId;
                _petAcquireBannerTicks = 210;
                PlaySfx("levelup", 0f, -1f, 0);
                _shakeMag = MathF.Max(_shakeMag, 4.0f);
                continue;
            }
            if (ev.Kind == "sfx_coin") { PlaySfx("pickup_coin", 0.07f, -5f, 40); continue; }
            if (ev.Kind == "loot_feed")
            {
                Color dot = ev.Text.Contains("神兵") || ev.Text.Contains("传说") ? new Color("#f59e0b")
                    : (ev.Text.Contains("幸运") ? new Color("#38bdf8")
                    : (ev.Text.Contains("金币") ? new Color("#facc15") : new Color("#4ade80")));
                _lootFeed.Add(new LootFeedEntry { Text = ev.Text, DotColor = dot, TicksLeft = 200 });
                if (_lootFeed.Count > 4) _lootFeed.RemoveAt(0);
                continue;
            }
            if (ev.Kind == "sfx_loot") { PlaySfx("pickup_loot", 0.04f, -4f, 60); continue; }
            if (ev.Kind == "toast") { ShowToast(ev.Text, new Color("#fde047")); continue; }

            if (ev.Kind == "crit") PlaySfx("crit", 0.06f, -3f, 45);
            else if (ev.Kind == "dmg") PlaySfx("hit", 0.08f, -6f, 45);
            else if (ev.Kind == "block") PlaySfx("block", 0.05f, -4f, 50);
            else if (ev.Kind == "heal") PlaySfx("heal", 0.04f, -6f, 80);
            else if (ev.Kind is "levelup" or "hero_revive" or "pet_mutate") PlaySfx("levelup", 0f, -1.5f, 120);
            else if (ev.Kind == "pet_revive") PlaySfx("heal", 0.04f, -3f, 80);
            else if (ev.Kind == "pet_down") PlaySfx("block", 0.05f, -5f, 60);
            else if (ev.Kind == "pet_dmg") PlaySfx("hit", 0.10f, -5.0f, 50);
            else if (ev.Kind is "slash" or "whirl_spark" or "thrust_spark" or "tiger_claw_burst") PlaySfx("slash", 0.08f, -4.5f, 55);
            else if (ev.Kind is "heavy_slash" or "pet_quake" or "tiger_roar" or "tiger_emperor_roar") PlaySfx("heavy_slash", 0.05f, ev.Kind == "tiger_emperor_roar" ? -1.5f : -2.5f, 65);
            else if (ev.Kind == "earth_shatter") PlaySfx("earth_shatter", 0.04f, -1f, 80);
            else if (ev.Kind is "earth_spike" or "fire_pillar" or "star_summon" or "nova" or "meteor" or "star_nova" or "dragon_breath" or "dragon_emperor_breath") PlaySfx("magic_cast", 0.06f, ev.Kind == "dragon_emperor_breath" ? -1.5f : -3.5f, 60);
            else if (ev.Kind is "god_holy_wave" or "god_dragon_flame" or "god_shadow_rend" or "god_nightfall_fang" or "god_dragon_cleave" or "god_star_burst" or "god_phoenix_nova" or "god_eclipse_siph") PlaySfx("crit", 0.04f, -2f, 40);
            else if (ev.Kind == "blink") PlaySfx("blink", 0.05f, -4f, 60);
            else if (ev.Kind == "star_hit") PlaySfx("hit", 0.10f, -7f, 40);
            else if (ev.Kind == "fusion_cast_start")
            {
                PlaySfx("levelup", 0f, -1.5f, 60);
                _shakeMag = MathF.Max(_shakeMag, 3.2f);
                Color fc = ev.Radius < 1.5f ? new Color("#7dd3fc") : new Color("#fde047");
                SpawnFloatingCombatText(ev.X, ev.Y - 62f, ev.Text, fc, 1.32f, 64, allowFan: false);
                continue;
            }
            else if (ev.Kind == "fusion_touchdown")
            {
                PlaySfx("magic_cast", 0.04f, -2.5f, 40);
                _shakeMag = MathF.Max(_shakeMag, 3.6f);
                _bursts.Add(new VfxBurst { Kind = ev.Kind, Pos = new Vector2(ev.X, ev.Y), Radius = ev.Radius, Facing = ev.Facing, MaxTicks = 20 });
                continue;
            }
            else if (ev.Kind == "fusion_dragon_jump")
            {
                PlaySfx("slash", 0.10f, -7.5f, 35);
                _bursts.Add(new VfxBurst { Kind = ev.Kind, Pos = new Vector2(ev.X, ev.Y), Radius = ev.Radius, Facing = ev.Facing, MaxTicks = 15 });
                continue;
            }
            else if (ev.Kind is "fusion_frost_slash" or "fusion_tiger_slash")
            {
                PlaySfx("slash", 0.07f, -4.0f, 45);
                _bursts.Add(new VfxBurst { Kind = ev.Kind, Pos = new Vector2(ev.X, ev.Y), Radius = ev.Radius, Facing = ev.Facing, MaxTicks = 14 });
                continue;
            }
            else if (ev.Kind == "fusion_revert")
            {
                PlaySfx("heal", 0.04f, -4.5f, 60);
                continue;
            }

            if (ev.Kind is "hero_revive" or "pet_revive" or "pet_down")
            {
                int mt = ev.Kind == "hero_revive" ? 54 : (ev.Kind == "pet_revive" ? 44 : 22);
                _bursts.Add(new VfxBurst
                {
                    Kind = ev.Kind,
                    Pos = new Vector2(ev.X, ev.Y),
                    Radius = ev.Radius,
                    Facing = 1,
                    MaxTicks = mt
                });
                SpawnSkillParticles(ev.Kind, new Vector2(ev.X, ev.Y), ev.Radius, 1);
                Color fcol = ev.Kind == "hero_revive" ? new Color("#fde047")
                    : (ev.Kind == "pet_revive" ? new Color("#e879f9") : new Color("#93c5fd"));
                Vector2 revFloatPos = new(ev.X - 24f, ev.Y - (ev.Kind == "hero_revive" ? 68f : 26f));
                _floats.Add(new FloatingText
                {
                    Pos = revFloatPos,
                    PrevPos = revFloatPos,
                    Vel = new Vector2(0f, -0.95f),
                    Text = ev.Text,
                    Color = fcol,
                    Scale = ev.Kind == "hero_revive" ? 1.28f : 1.05f,
                    TicksLeft = ev.Kind == "hero_revive" ? 68 : 54,
                    MaxTicks = ev.Kind == "hero_revive" ? 68 : 54
                });
                if (ev.Kind == "hero_revive") _shakeMag = MathF.Max(_shakeMag, 4.5f);
                continue;
            }
            if (ev.Kind is "dmg" or "player_dmg" or "crit" or "miss" or "heal" or "block" or "levelup" or "pet_dmg" or "burn_dmg" or "poison_dmg" or "codex_unlock" or "pet_mutate")
            {
                if (ev.Kind == "codex_unlock")
                    ShowToast(ev.Text, new Color("#fde047"));
                if (ev.Kind == "pet_mutate")
                {
                    ShowToast(ev.Text, new Color("#f0abfc"));
                    _bursts.Add(new VfxBurst { Kind = "star_nova", Pos = new Vector2(ev.X, ev.Y), Radius = ev.Radius > 0 ? ev.Radius : 96f, Facing = 1, MaxTicks = 42 });
                    SpawnSkillParticles("pet_revive", new Vector2(ev.X, ev.Y), 84f, 1);
                }
                if (ev.Kind == "pet_dmg")
                {
                    _bursts.Add(new VfxBurst
                    {
                        Kind = "pet_hit_burst",
                        Pos = new Vector2(ev.X, ev.Y + 12f),
                        Radius = ev.Radius,
                        Facing = ev.Facing == 0 ? 1 : ev.Facing,
                        MaxTicks = 18
                    });
                }
                var col = ev.Kind switch
                {
                    "player_dmg" => new Color("#ff6b6b"),
                    "crit" => new Color("#fde047"),
                    "heal" => new Color("#4ade80"),
                    "miss" => new Color("#94a3b8"),
                    "block" => new Color("#38bdf8"),
                    "levelup" => new Color("#fbbf24"),
                    "codex_unlock" => new Color("#fde047"),
                    "pet_mutate" => new Color("#f0abfc"),
                    "pet_dmg" => new Color("#fb923c"),
                    "burn_dmg" => new Color("#f97316"),
                    "poison_dmg" => new Color("#84cc16"),
                    _ => new Color("#ffffff")
                };
                int fTicks = ev.Kind is "levelup" or "pet_mutate" ? 75 : 48;
                float fScale = ev.Kind == "levelup" ? 1.55f : (ev.Kind == "pet_mutate" ? 1.38f : (ev.Kind == "crit" ? 1.42f : 1.0f));
                bool allowFan = ev.Kind is not ("levelup" or "pet_mutate");
                SpawnFloatingCombatText(ev.X, ev.Y, ev.Text, col, fScale, fTicks, allowFan);
                if (ev.Kind == "crit" && Time.GetTicksMsec() - _lastCritShakeMs >= 133)
                {
                    _lastCritShakeMs = Time.GetTicksMsec();
                    _shakeMag = MathF.Max(_shakeMag, 2.8f);
                }
            }
            else if (ev.Kind == "boss_phase2")
            {
                _bossPhase2BannerTicks = 150;
                _bossPhase2BannerText = string.IsNullOrEmpty(ev.Text) ? "BOSS 进入狂暴二阶段！" : ev.Text;
                _shakeMag = MathF.Max(_shakeMag, 10f);
                _bursts.Add(new VfxBurst
                {
                    Kind = "boss_phase2",
                    Text = ev.Text,
                    Pos = new Vector2(ev.X, ev.Y + 36f),
                    Radius = MathF.Max(96f, ev.Radius),
                    Facing = ev.Facing,
                    MaxTicks = 34
                });
            }
            else if (ev.Kind is "hit_spark" or "enemy_proj_hit" or "slash" or "heavy_slash" or "run_attack" or "whirl_spark" or "thrust_spark" or "earth_charge" or "earth_shatter" or "earth_spike" or "fire_pillar" or "blink" or "blink_streak" or "star_summon" or "star_hit" or "nova" or "meteor" or "star_nova" or "pet_quake" or "dragon_breath" or "dragon_emperor_breath" or "tiger_claw_burst" or "tiger_roar" or "tiger_emperor_roar" or "poise_break" or "boss_blink_warn" or "god_aegis" or "god_codex" or "god_banner" or "god_holy_wave" or "god_dragon_flame" or "god_shadow_rend" or "god_nightfall_fang" or "god_dragon_cleave" or "god_star_burst" or "god_phoenix_nova" or "god_eclipse_siph")
            {
                int mt = ev.Kind switch
                {
                    "earth_shatter" => 32,
                    "dragon_emperor_breath" => 32,
                    "tiger_emperor_roar" => 32,
                    "tiger_roar" => 26,
                    "tiger_claw_burst" => 16,
                    "boss_blink_warn" => 27,
                    "poise_break" => 26,
                    "pet_quake" => 26,
                    "star_nova" => 24,
                    "dragon_breath" => 22,
                    "run_attack" => 16,
                    "meteor" => 24,
                    "nova" => 22,
                    "fire_pillar" => 30,
                    "earth_spike" => 24,
                    "star_summon" => 22,
                    "heavy_slash" => 18,
                    "blink" => 18,
                    "blink_streak" => 14,
                    "star_hit" => 16,
                    "whirl_spark" => 14,
                    "thrust_spark" => 12,
                    "hit_spark" => 11,
                    "enemy_proj_hit" => 16,
                    "earth_charge" => 12,
                    "god_aegis" => 24,
                    "god_codex" => 24,
                    "god_banner" => 26,
                    "god_holy_wave" => 24,
                    "god_dragon_flame" => 26,
                    "god_shadow_rend" => 22,
                    "god_nightfall_fang" => 22,
                    "god_dragon_cleave" => 26,
                    "god_star_burst" => 22,
                    "god_phoenix_nova" => 26,
                    "god_eclipse_siph" => 24,
                    _ => 14
                };
                float burstAngle = 0f;
                if ((ev.Kind == "dragon_breath" || ev.Kind == "dragon_emperor_breath") && !string.IsNullOrEmpty(ev.Text))
                    float.TryParse(ev.Text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out burstAngle);
                _bursts.Add(new VfxBurst
                {
                    Kind = ev.Kind,
                    Text = ev.Text,
                    Pos = new Vector2(ev.X, ev.Y),
                    Radius = ev.Radius,
                    AngleRad = burstAngle,
                    Facing = ev.Facing,
                    MaxTicks = mt
                });
                SpawnSkillParticles(ev.Kind, new Vector2(ev.X, ev.Y), ev.Radius, ev.Facing);
                if (ev.Kind == "poise_break") _shakeMag = MathF.Max(_shakeMag, 8.5f);
                else if (ev.Kind == "earth_shatter") _shakeMag = MathF.Max(_shakeMag, 12f);
                else if (ev.Kind == "heavy_slash") _shakeMag = MathF.Max(_shakeMag, 7f);
                else if (ev.Kind is "fire_pillar" or "earth_spike" or "pet_quake" or "dragon_emperor_breath" or "tiger_roar" or "tiger_emperor_roar") _shakeMag = MathF.Max(_shakeMag, 4.5f);
                else if (ev.Kind == "star_nova") _shakeMag = MathF.Max(_shakeMag, 2.5f);
                else if (ev.Kind == "blink_streak")
                {
                    // Authentic 2011 Flash Teleport: clean instant vertical-light warp without running ghosts
                }
            }
        }
        _world.VisualEvents.Clear();

        if (_bossPhase2BannerTicks > 0) _bossPhase2BannerTicks--;
        for (int i = _floats.Count - 1; i >= 0; i--)
        {
            var fl = _floats[i];
            fl.PrevPos = fl.Pos;
            fl.Pos += fl.Vel;
            fl.Vel.X *= 0.94f;
            fl.Vel.Y = Mathf.Lerp(fl.Vel.Y, -0.68f, 0.12f);
            fl.TicksLeft--;
            if (fl.TicksLeft <= 0) _floats.RemoveAt(i);
        }
        for (int i = _lootFeed.Count - 1; i >= 0; i--)
        {
            _lootFeed[i].TicksLeft--;
            if (_lootFeed[i].TicksLeft <= 0) _lootFeed.RemoveAt(i);
        }
        for (int i = _bursts.Count - 1; i >= 0; i--)
        {
            _bursts[i].Ticks++;
            if (_bursts[i].Ticks >= _bursts[i].MaxTicks) _bursts.RemoveAt(i);
        }
        for (int i = _particles.Count - 1; i >= 0; i--)
        {
            var pt = _particles[i];
            pt.PrevPos = pt.Pos;
            pt.Vel.Y += pt.Gravity;
            pt.Pos += pt.Vel;
            pt.TicksLeft--;
            if (pt.TicksLeft <= 0) _particles.RemoveAt(i);
        }
        for (int i = _ghosts.Count - 1; i >= 0; i--)
        {
            _ghosts[i].TicksLeft--;
            if (_ghosts[i].TicksLeft <= 0) _ghosts.RemoveAt(i);
        }
        for (int i = _dyingEnemies.Count - 1; i >= 0; i--)
        {
            _dyingEnemies[i].TicksLeft--;
            if (_dyingEnemies[i].TicksLeft <= 0) _dyingEnemies.RemoveAt(i);
        }

        for (int i = 0; i < _world.Orbs.Pool.Length; i++)
        {
            var o = _world.Orbs.Pool[i];
            if (!o.Active) { _orbTrails.Remove(i); continue; }
            if (!_orbTrails.TryGetValue(i, out var trail)) { trail = new List<Vector2>(); _orbTrails[i] = trail; }
            trail.Add(new Vector2(o.Pos.X, o.Pos.Y));
            if (trail.Count > 10) trail.RemoveAt(0);
        }

        // Cap VFX lists to keep 60fps silky smooth even in intense 2P + Boss fights
        if (_particles.Count > 180) _particles.RemoveRange(0, _particles.Count - 180);
        if (_ghosts.Count > 24) _ghosts.RemoveRange(0, _ghosts.Count - 24);
        if (_bursts.Count > 32) _bursts.RemoveRange(0, _bursts.Count - 32);
        if (_floats.Count > 48) _floats.RemoveRange(0, _floats.Count - 48);

        // Smoothly update HUD HP damage-trail bars (Player 1, Player 2, Boss)
        if (_world.Players.Count > 0)
        {
            float r1 = Math.Clamp(_world.Players[0].Hp / MathF.Max(1f, _world.Players[0].MaxHp), 0f, 1f);
            _hudPlayerHpTrail = r1 > _hudPlayerHpTrail ? r1 : Mathf.Lerp(_hudPlayerHpTrail, r1, 0.08f);
            var sp1 = _world.Players[0].ActiveSpirit;
            float pr1 = sp1 != null ? Math.Clamp(sp1.Hp / MathF.Max(1f, sp1.MaxHp), 0f, 1f) : 1f;
            _hudPet1HpTrail = pr1 > _hudPet1HpTrail ? pr1 : Mathf.Lerp(_hudPet1HpTrail, pr1, 0.08f);
        }
        if (_world.Players.Count > 1)
        {
            float r2 = Math.Clamp(_world.Players[1].Hp / MathF.Max(1f, _world.Players[1].MaxHp), 0f, 1f);
            _hudPlayer2HpTrail = r2 > _hudPlayer2HpTrail ? r2 : Mathf.Lerp(_hudPlayer2HpTrail, r2, 0.08f);
            var sp2 = _world.Players[1].ActiveSpirit;
            float pr2 = sp2 != null ? Math.Clamp(sp2.Hp / MathF.Max(1f, sp2.MaxHp), 0f, 1f) : 1f;
            _hudPet2HpTrail = pr2 > _hudPet2HpTrail ? pr2 : Mathf.Lerp(_hudPet2HpTrail, pr2, 0.08f);
        }
        EnemyEntity? activeBoss = null;
        for (int i = 0; i < _world.Enemies.Count; i++)
            if (_world.Enemies[i].IsBoss && !_world.Enemies[i].Dead) { activeBoss = _world.Enemies[i]; break; }
        if (activeBoss != null)
        {
            float rb = Math.Clamp(activeBoss.Hp / MathF.Max(1f, activeBoss.MaxHp), 0f, 1f);
            _hudBossHpTrail = rb > _hudBossHpTrail ? rb : Mathf.Lerp(_hudBossHpTrail, rb, 0.07f);
        }
        else _hudBossHpTrail = 1f;

        // Zero-LINQ camera tracking living players with 2P rescue deadzone & smooth slew limit
        if (_world.Players.Count > 0)
        {
            float sumX = 0f;
            int aliveCnt = 0;
            PlayerEntity? alivePl = null;
            PlayerEntity? deadPl = null;
            for (int i = 0; i < _world.Players.Count; i++)
            {
                var pl = _world.Players[i];
                if (pl.State != HfState.Dead) { sumX += pl.Pos.X + pl.Width * 0.5f; aliveCnt++; alivePl = pl; }
                else deadPl = pl;
            }
            if (aliveCnt == 0)
            {
                for (int i = 0; i < _world.Players.Count; i++) sumX += _world.Players[i].Pos.X + _world.Players[i].Width * 0.5f;
                aliveCnt = _world.Players.Count;
            }
            float avgX = sumX / aliveCnt;
            float lookAhead = _world.Players.Count == 1 ? _world.Players[0].Facing * 64f : 0f;
            float targetCam = Math.Clamp(avgX + lookAhead - 640f, 0f, _world.MaxCameraX);

            // 2P Rescue Deadzone: keep camera steady while alive player walks inside viewport toward a screen-pinned downed partner!
            if (_world.Players.Count >= 2 && aliveCnt == 1 && alivePl != null && deadPl != null)
            {
                float aliveCenterX = alivePl.Pos.X + alivePl.Width * 0.5f;
                bool aliveInsideSafeView = aliveCenterX >= _camX + 64f && aliveCenterX <= _camX + 1216f;
                bool movingTowardSoul = (deadPl.Pos.X < alivePl.Pos.X && targetCam < _camX) ||
                                        (deadPl.Pos.X > alivePl.Pos.X && targetCam > _camX);
                if (aliveInsideSafeView && movingTowardSoul)
                    targetCam = _camX;
            }

            float nextCam = Mathf.Lerp(_camX, targetCam, 0.11f);
            _camX = Math.Clamp(_camX + Math.Clamp(nextCam - _camX, -14f, 14f), 0f, _world.MaxCameraX);
            _world.SyncCameraX(_camX);
        }
        _shakeMag *= 0.82f;
        if (_shakeMag < 0.2f) _shakeMag = 0f;

        QueueRedraw();
    }

    public override void _Draw()
    {
        _fusionRenderedDraws++;
        if (_mode == ScreenMode.Title || ((_mode == ScreenMode.SaveLoadModal || _mode == ScreenMode.KeybindModal) && _modalReturnMode == ScreenMode.Title))
        {
            _worldRenderOffset = Vector2.Zero;
            DrawTitleScreen();
            if (_mode == ScreenMode.SaveLoadModal) DrawSaveLoadModal();
            if (_mode == ScreenMode.KeybindModal) DrawKeybindModal();
            DrawUpdateModal();
            DrawToastBanner();
            return;
        }

        bool interpActive = _mode == ScreenMode.Playing && !_world.IsPaused && !_settingsMenuOpen && !_demoRecordMode && !_gearAuditMode && !_combatAuditMode;
        float interpFrac = interpActive ? Math.Clamp((float)Engine.GetPhysicsInterpolationFraction(), 0f, 1f) : 1f;
        _renderInterpFrac = interpFrac;
        float renderCamX = Mathf.Lerp(_prevCamX, _camX, interpFrac);
        bool shakeActive = _shakeMag > 0f && _mode == ScreenMode.Playing && !_world.IsPaused && !_settingsMenuOpen;
        float shakeX = shakeActive ? MathF.Sin(_simRenderSec * 90f) * _shakeMag * 0.65f : 0f;
        float shakeY = shakeActive ? MathF.Cos(_simRenderSec * 130f) * _shakeMag : 0f;
        _worldRenderOffset = new Vector2(-renderCamX + shakeX, shakeY);

        DrawBackground(renderCamX);

        if (_previewWorldZoom > 1.01f)
        {
            float z = _previewWorldZoom;
            _activeWorldXf = new Transform2D(0f, new Vector2(z, z), 0f, new Vector2(640f, 475f) - _previewWorldFocus * z);
        }
        else
        {
            _activeWorldXf = new Transform2D(0f, _worldRenderOffset);
        }
        DrawSetTransformMatrix(_activeWorldXf);
        DrawTerrainAndPlatforms();
        if (_world.IsSafeTown) DrawSafeVillageProps(); else DrawWildPortals();
        DrawPoisonClouds();
        DrawLoots();
        DrawMeteorWarnings();
        DrawDyingEnemyGhosts();
        foreach (var e in _world.Enemies) if (!e.Dead) DrawEnemySprite(e);
        DrawAfterimages();
        DrawWaveLockBarrier();
        for (int pi = 0; pi < _world.Players.Count; pi++)
        {
            var sp = _world.Players[pi].ActiveSpirit;
            if (sp != null && !_world.Players[pi].IsPetFusionBusy) DrawSpiritSprite(sp);
        }
        for (int pi = 0; pi < _world.Players.Count; pi++)
        {
            DrawPlayerSprite(_world.Players[pi]);
        }
        DrawProjectilesAndOrbs();
        DrawBursts();
        DrawParticles();
        DrawFloatingTexts();

        _activeWorldXf = Transform2D.Identity;
        DrawSetTransform(Vector2.Zero);
        DrawHud();
        if (_world.StageCleared && !_world.IsSafeTown && !_settingsMenuOpen) DrawStageClearBanner();
        if (!_onboardingHintDismissed && _world.CurrentChapter <= 1 && _mode == ScreenMode.Playing && !_settingsMenuOpen)
        {
            Rect2 hintR = new(382f, 591f, 516f, 34f);
            DrawRibbonBanner(hintR, new Color(1f, 1f, 1f, 0.94f));
            DrawStringShadow(new Vector2(hintR.Position.X + 24f, hintR.Position.Y + 21.5f),
                "A/D 移动 · J 攻击 · K 跳跃 · L 突进 · C 换武 · 1-4 技能  [点击隐藏]",
                11, new Color("#fef3c7"), HorizontalAlignment.Center, hintR.Size.X - 48f);
        }
        if (_world.ShowGoPrompt) DrawWaveGoPrompt();
        if (_world.StageFailed) DrawStageFailedModal();
        if (_mode == ScreenMode.ForgeModal) DrawForgeModal();
        if (_mode == ScreenMode.BagModal) DrawBagModal();
        if (_mode == ScreenMode.ShopModal) DrawShopModal();
        if (_mode == ScreenMode.PetModal) DrawPetModal();
        if (_mode == ScreenMode.WorldMapModal) DrawWorldMapModal();
        if (_petAcquireBannerTicks > 0 && _mode == ScreenMode.Playing) DrawPetAcquireBanner();
        if (_mode == ScreenMode.SaveLoadModal) DrawSaveLoadModal();
        if (_mode == ScreenMode.KeybindModal) DrawKeybindModal();
        DrawUpdateModal();
        DrawToastBanner();
    }

    private void DrawBackground(float camX)
    {
        int ch = _mode == ScreenMode.Title ? 1 : _world.CurrentChapter;
        Texture2D? bgTex = ch switch
        {
            0 or 1 or 2 or 4 => _texBgGrassland,
            3 or 5 or 6 or 7 or 8 => _texBgForestSwamp ?? _texBgGrassland,
            9 or 10 => _texBgRockTotem ?? _texBgGrassland,
            _ => _texBgElementalCastle ?? _texBgGrassland
        };
        Color tint = ch switch
        {
            0 => new Color(1.0f, 0.98f, 0.92f),  // 原色村：暖阳安全村
            1 => Colors.White,                   // 原色广场：明媚草原
            2 => new Color(0.92f, 1.0f, 0.90f),  // 原色村的树林：翠绿林地
            3 => new Color(0.95f, 1.0f, 0.94f),  // 茂密林宇：苍翠密林
            4 => new Color(0.98f, 0.93f, 0.84f), // 吧嗒路：古石驿道
            5 => new Color(0.88f, 0.96f, 1.0f),  // 雾霭森林：幽蓝迷雾
            6 => Colors.White,                   // 通天藤林：巨藤古林
            7 => new Color(0.84f, 0.88f, 0.74f), // 枯藤沼泽：暗沼枯林
            8 => new Color(0.78f, 0.88f, 0.82f), // 藤梯沼泽：深沼藤梯
            9 => Colors.White,                   // 岩石丘陵：赤岩黄昏
            10 => new Color(0.88f, 0.80f, 0.98f),// 图腾山丘：暮紫图腾
            _ => Colors.White                    // 元素城堡：奥术星殿
        };

        if (bgTex != null)
        {
            float scroll = (camX * 0.35f) % 1280f;
            DrawTextureRect(bgTex, new Rect2(-scroll, 0, 1280, 720), false, tint);
            DrawTextureRect(bgTex, new Rect2(1280 - scroll, 0, 1280, 720), false, tint);
        }
        else
        {
            DrawRect(new Rect2(0, 0, 1280, 720), new Color("#38bdf8"));
        }
    }

    private void DrawTerrainAndPlatforms()
    {
        int ch = _world.CurrentChapter;
        (Texture2D? gTex, Texture2D? pTex, Color deepSoil, Color tint) = ch switch
        {
            0 or 1 or 2 => (_tileGroundGrass, _tilePlatGrass, new Color("#4a2d18"), Colors.White),
            3 or 5 or 6 => (_tileGroundForest ?? _tileGroundGrass, _tilePlatForest ?? _tilePlatGrass, new Color("#262218"), Colors.White),
            4 => (_tileGroundRock ?? _tileGroundGrass, _tilePlatRock ?? _tilePlatGrass, new Color("#4a3728"), new Color(0.95f, 0.93f, 0.88f)),
            7 or 8 => (_tileGroundForest ?? _tileGroundGrass, _tilePlatForest ?? _tilePlatGrass, new Color("#212416"), new Color(0.86f, 0.92f, 0.78f)),
            9 => (_tileGroundRock ?? _tileGroundGrass, _tilePlatRock ?? _tilePlatGrass, new Color("#4f2c1b"), Colors.White),
            10 => (_tileGroundRock ?? _tileGroundGrass, _tilePlatRock ?? _tilePlatGrass, new Color("#2f1f3a"), new Color(0.88f, 0.78f, 1.0f)),
            _ => (_tileGroundCastle ?? _tileGroundGrass, _tilePlatCastle ?? _tilePlatGrass, new Color("#1c263b"), Colors.White)
        };

        DrawRect(new Rect2(0, SimulationWorld.GroundY + 26f, _world.WorldWidth, 160f), deepSoil);

        if (gTex != null)
        {
            float tileW = 540f;
            float tileH = tileW * (gTex.GetHeight() / (float)gTex.GetWidth());
            float yTop = SimulationWorld.GroundY - 22f;
            for (float x = 0f; x < _world.WorldWidth; x += tileW)
            {
                DrawTextureRect(gTex, new Rect2(x, yTop, tileW + 1f, tileH), false, tint);
            }
        }
        else
        {
            DrawRect(new Rect2(0, SimulationWorld.GroundY, _world.WorldWidth, 160), deepSoil);
        }

        foreach (var pl in _world.OneWayPlatforms)
        {
            if (pTex != null)
            {
                float drawW = pl.W + 26f;
                float drawH = Math.Clamp(drawW * (pTex.GetHeight() / (float)pTex.GetWidth()), 46f, 78f);
                float drawX = pl.X - 13f;
                float drawY = pl.Y - 6f;
                DrawTextureRect(pTex, new Rect2(drawX + 4f, drawY + 11f, drawW + 2f, drawH + 2f), false, new Color(0.03f, 0.05f, 0.09f, 0.18f));
                DrawTextureRect(pTex, new Rect2(drawX + 2f, drawY + 6f, drawW, drawH), false, new Color(0.02f, 0.04f, 0.08f, 0.28f));
                DrawTextureRect(pTex, new Rect2(drawX, drawY, drawW, drawH), false, tint);
            }
            else
            {
                DrawRect(new Rect2(pl.X, pl.Y, pl.W, pl.H), deepSoil);
            }
        }
    }

    private void DrawPortalVisual(Vector2 footPos, Color tint, string? prompt)
    {
        float t = Time.GetTicksMsec() * 0.004f;
        float pulse = 0.92f + 0.08f * MathF.Sin(t * 2.2f);
        float w = 86f * pulse;
        float h = 124f * pulse;
        if (_vfxPortal != null)
            DrawVfxCentered(_vfxPortal, footPos + new Vector2(0f, -h * 0.46f), w, h, false, tint);
        else if (_texSoftRadialGlow != null)
            DrawVfxCentered(_texSoftRadialGlow, footPos + new Vector2(0f, -54f), 76f, 96f, false, tint);

        if (!string.IsNullOrEmpty(prompt))
        {
            float pw = prompt.Length * 9.5f + 22f;
            float px = Math.Clamp(footPos.X - pw * 0.5f, 8f, _world.WorldWidth - pw - 8f);
            DrawRoundedWarmPanel(new Rect2(px, footPos.Y - h - 22f, pw, 22f), new Color(0.12f, 0.08f, 0.06f, 0.86f), new Color("#e7c36a"));
            DrawStringShadow(new Vector2(px + 10f, footPos.Y - h - 7f), prompt, 11, new Color("#fef08a"));
        }
    }

    private void DrawSafeVillageProps()
    {
        float gy = SimulationWorld.GroundY + 4f;
        if (_propBlacksmithNpc != null)
        {
            float h = 166f;
            float w = h * (_propBlacksmithNpc.GetWidth() / (float)_propBlacksmithNpc.GetHeight());
            DrawTextureRect(_propBlacksmithNpc, new Rect2(520f - w * 0.5f, gy - h, w, h), false);
            bool nearSmith = _world.Players.Any(p => MathF.Abs((p.Pos.X + p.Width * 0.5f) - 520f) <= 165f);
            string smithLabel = nearSmith ? "神兵铁匠铺 [按F强化]" : "神兵铁匠铺";
            float pw = nearSmith ? 166f : 112f;
            Rect2 smithSign = new(520f - pw * 0.5f, gy - h - 27f, pw, 26f);
            DrawRibbonBanner(smithSign);
            DrawStringShadow(new Vector2(smithSign.Position.X, smithSign.Position.Y + 17.5f), smithLabel, 11, new Color("#fde047"), HorizontalAlignment.Center, smithSign.Size.X);
        }

        if (_propKeeperNpc != null)
        {
            float h = 162f;
            float w = h * (_propKeeperNpc.GetWidth() / (float)_propKeeperNpc.GetHeight());
            DrawTextureRect(_propKeeperNpc, new Rect2(960f - w * 0.5f, gy - h, w, h), false);
            bool nearKeeper = _world.Players.Any(p => MathF.Abs((p.Pos.X + p.Width * 0.5f) - 960f) <= 165f);
            string keeperLabel = nearKeeper ? "背包管家 [按F/B整理]" : "背包管家 [按B整理]";
            Rect2 keeperSign = new(960f - 82f, gy - h - 27f, 164f, 26f);
            DrawRibbonBanner(keeperSign);
            DrawStringShadow(new Vector2(keeperSign.Position.X, keeperSign.Position.Y + 17.5f), keeperLabel, 11, new Color("#fef3c7"), HorizontalAlignment.Center, keeperSign.Size.X);
        }

        bool nearPortal = _world.Players.Any(p => p.Pos.X > 1650f);
        DrawPortalVisual(new Vector2(1860f, gy), Colors.White, nearPortal ? "[Enter / G] 开启世界地图" : "冒险传送门");
    }

    private void DrawWildPortals()
    {
        float gy = SimulationWorld.GroundY + 4f;
        // Only right-side exit portal in combat stages (return to map/village is cleanly in Settings menu)
        bool canAdvance = _world.StageCleared;
        bool nearRight = _world.Players.Any(p => p.Pos.X > _world.WorldWidth - 175f);
        Color rightTint = canAdvance ? Colors.White : new Color(1f, 0.55f, 0.35f, 0.55f);
        string? rightPrompt = nearRight
            ? (canAdvance
                ? "步入传送门 / [Enter] 返回世界大地图"
                : (_world.HasBoss ? "击败本关 Boss 开启出口传送门" : "清空全部波次开启出口传送门"))
            : null;
        DrawPortalVisual(new Vector2(_world.WorldWidth - 88f, gy), rightTint, rightPrompt);
    }

    private void DrawPoisonClouds()
    {
        float tSec = (_world.CurrentTick / 60f);
        foreach (var c in _world.PoisonClouds)
        {
            bool inGrace = c.ActivationGraceTicks > 0;
            float gracePulse = inGrace ? (0.52f + 0.26f * MathF.Sin(tSec * 16f)) : 1.0f;
            float a = Math.Clamp(c.TicksLeft / 45f, 0f, 1f) * gracePulse;
            float drift = MathF.Sin(tSec * 2.0f + c.X * 0.03f) * 4.5f;
            float surfY = _world.GetSurfaceYBelow(c.X, c.Y + 26f);
            Vector2 gAnchor = new(c.X, MathF.Min(surfY, SimulationWorld.GroundY - 2f));
            float riseFactor = inGrace ? Math.Clamp(1f - (c.ActivationGraceTicks / 45f) * 0.55f, 0.45f, 1f) : 1.0f;
            if (_texSoftRadialGlow != null)
            {
                Color baseWash = inGrace ? new Color(0.88f, 0.96f, 0.28f, 0.26f * a) : new Color(0.32f, 0.90f, 0.20f, 0.28f * a);
                DrawVfxCentered(_texSoftRadialGlow, gAnchor + new Vector2(0f, -5f), c.Radius * 2.15f, 28f, false, baseWash);
            }
            if (_vfxPfxPoisonCloud != null)
            {
                float loopA = ((tSec * 0.30f + c.X * 0.004f) % 1f + 1f) % 1f;
                float loopB = ((tSec * 0.24f + 0.47f + c.X * 0.003f) % 1f + 1f) % 1f;
                float scX = (c.Radius * 2.15f) / 230f;
                Color miasmaCol = inGrace
                    ? new Color(1.12f, 0.98f, 0.44f, 0.80f * a)
                    : new Color(0.95f, 1.06f, 0.88f, 0.94f * a);
                DrawPixelfxFrame(_vfxPfxPoisonCloud, 256, 100, 4, 0, 39, loopA, gAnchor + new Vector2(drift, 0f), scX * 1.08f, false, miasmaCol, 0.50f, 0.96f, 0f, scX * 1.06f * riseFactor);
                DrawPixelfxFrame(_vfxPfxPoisonCloud, 256, 100, 4, 0, 39, loopB, gAnchor + new Vector2(-drift * 0.7f, -2f), scX * 0.92f, true, new Color(miasmaCol.R, miasmaCol.G, miasmaCol.B, miasmaCol.A * 0.78f), 0.50f, 0.96f, 0f, scX * 0.94f * riseFactor);
            }
            else if (_texPoisonMistPuff != null)
            {
                DrawVfxCentered(_texPoisonMistPuff, new Vector2(c.X + drift, surfY - 22f), c.Radius * 1.9f, c.Radius * 0.95f, false, new Color(0.45f, 0.95f, 0.32f, 0.52f * a));
            }
        }
    }

    private void DrawSpriteAnchoredBottom(Texture2D tex, Vector2 footPos, float drawW, float drawH, bool flipH, Color modulate, float tiltRad = 0f)
    {
        float sx = flipH ? -1f : 1f;
        var local = new Transform2D(tiltRad, footPos) * Transform2D.Identity.Scaled(new Vector2(sx, 1f));
        DrawSetTransformMatrix(_activeWorldXf * local);
        DrawTextureRect(tex, new Rect2(-drawW * 0.5f, -drawH, drawW, drawH), false, modulate);
        DrawSetTransformMatrix(_activeWorldXf);
    }

    private void DrawVfxCentered(Texture2D tex, Vector2 centerPos, float drawW, float drawH, bool flipH, Color modulate, float rotRad = 0f)
    {
        float sx = flipH ? -1f : 1f;
        var local = new Transform2D(rotRad, centerPos) * Transform2D.Identity.Scaled(new Vector2(sx, 1f));
        DrawSetTransformMatrix(_activeWorldXf * local);
        DrawTextureRect(tex, new Rect2(-drawW * 0.5f, -drawH * 0.5f, drawW, drawH), false, modulate);
        DrawSetTransformMatrix(_activeWorldXf);
    }

    private void DrawPixelfxFrame(Texture2D sheet, int frameW, int frameH, int cols, int firstFrame, int lastFrame, float progress01, Vector2 worldPos, float scale, bool flipH, Color modulate, float pivotXNorm = 0.5f, float pivotYNorm = 0.5f, float rotRad = 0f, float scaleY = 0f)
    {
        int span = Math.Max(1, lastFrame - firstFrame);
        int idx = firstFrame + Math.Clamp((int)MathF.Floor(progress01 * (span + 0.999f)), 0, span);
        int col = idx % cols;
        int row = idx / cols;
        var srcRect = new Rect2(col * frameW, row * frameH, frameW, frameH);
        float drawW = frameW * scale;
        float drawH = frameH * (scaleY > 0.001f ? scaleY : scale);
        float sx = flipH ? -1f : 1f;
        var local = new Transform2D(rotRad, worldPos) * Transform2D.Identity.Scaled(new Vector2(sx, 1f));
        DrawSetTransformMatrix(_activeWorldXf * local);
        DrawTextureRectRegion(sheet, new Rect2(-drawW * pivotXNorm, -drawH * pivotYNorm, drawW, drawH), srcRect, modulate);
        DrawSetTransformMatrix(_activeWorldXf);
    }

    private static (float R, float G, float B, float Boost) GetPartRecolorTint(Rarity r, bool isBoots = false) => r switch
    {
        Rarity.Common => isBoots ? (1.02f, 0.62f, 0.32f, 1.16f) : (0.96f, 0.84f, 0.66f, 1.12f),
        Rarity.Rare   => (0.40f, 0.76f, 1.18f, 1.32f),
        Rarity.Epic   => (0.76f, 0.44f, 1.12f, 1.35f),
        Rarity.Legend => (1.16f, 0.88f, 0.30f, 1.36f),
        Rarity.Mythic => (1.18f, 0.36f, 0.32f, 1.34f),
        _             => (1.00f, 1.00f, 1.00f, 1.00f)
    };

    private ItemInstance? GetEquippedSlotItem(PlayerEntity p, EquipSlot slot)
    {
        if (p.EquippedGear.TryGetValue(slot, out var uuid) && !string.IsNullOrEmpty(uuid))
            return FindBagItemByUuid(uuid);
        return null;
    }

    /// <summary>
    /// Returns a pixel-accurate equipment-recolored 5-frame hero sprite sheet cached by equipment combination.
    /// Armor (R), Cape (G), Boots (B), and Mage Hat (R+G) transform directly inside the original anime art with ZERO clipping!
    /// </summary>
    private Texture2D? GetEquippedHeroSheet(PlayerEntity p)
    {
        bool isMage = p.Class == PlayerClass.Mage;
        var fallback = isMage ? _sheetMage : _sheetSwordsman;
        var baseImg = isMage ? _baseMageImg : _baseSwordsmanImg;
        var maskImg = isMage ? _maskMageImg : _maskSwordsmanImg;
        if (baseImg == null || maskImg == null) return fallback;

        var eqHelm  = GetEquippedSlotItem(p, EquipSlot.Helmet);
        var eqArmor = GetEquippedSlotItem(p, EquipSlot.Armor);
        var eqCape  = GetEquippedSlotItem(p, EquipSlot.Cape);
        var eqBoots = GetEquippedSlotItem(p, EquipSlot.Boots);

        int hKey = eqHelm != null ? (int)eqHelm.Rarity : -1;
        int aKey = eqArmor != null ? (int)eqArmor.Rarity : -1;
        int cKey = eqCape != null ? (int)eqCape.Rarity : -1;
        int bKey = eqBoots != null ? (int)eqBoots.Rarity : -1;

        if (hKey < 0 && aKey < 0 && cKey < 0 && bKey < 0)
            return fallback;

        int cacheKey = (isMage ? 1 : 0) | ((hKey + 1) << 1) | ((aKey + 1) << 5) | ((cKey + 1) << 9) | ((bKey + 1) << 13);
        if (_equippedSheetCache.TryGetValue(cacheKey, out var cached))
            return cached;

        var baked = (Image)baseImg.Duplicate();
        if (baked.GetFormat() != Image.Format.Rgba8)
            baked.Convert(Image.Format.Rgba8);

        int w = baked.GetWidth();
        int h = baked.GetHeight();
        var srcBytes = baked.GetData();
        byte[] mskBytes;
        if (maskImg.GetFormat() == Image.Format.Rgba8)
        {
            mskBytes = maskImg.GetData();
        }
        else
        {
            var mCopy = (Image)maskImg.Duplicate();
            mCopy.Convert(Image.Format.Rgba8);
            mskBytes = mCopy.GetData();
        }

        var hTint = hKey >= 0 ? GetPartRecolorTint((Rarity)hKey) : (1f, 1f, 1f, 1f);
        var aTint = aKey >= 0 ? GetPartRecolorTint((Rarity)aKey) : (1f, 1f, 1f, 1f);
        var cTint = cKey >= 0 ? GetPartRecolorTint((Rarity)cKey) : (1f, 1f, 1f, 1f);
        var bTint = bKey >= 0 ? GetPartRecolorTint((Rarity)bKey, isBoots: true) : (1f, 1f, 1f, 1f);

        int totalPx = w * h;
        for (int i = 0; i < totalPx; i++)
        {
            int o = i * 4;
            byte ma = mskBytes[o + 3];
            if (ma < 128) continue;
            byte sa = srcBytes[o + 3];
            if (sa < 20) continue;

            byte mr = mskBytes[o];
            byte mg = mskBytes[o + 1];
            byte mb = mskBytes[o + 2];

            bool apply = false;
            (float R, float G, float B, float Boost) tn = (1f, 1f, 1f, 1f);
            if (mr > 128 && mg > 128)
            {
                if (hKey >= 0) { apply = true; tn = hTint; }
            }
            else if (mr > 128)
            {
                if (aKey >= 0) { apply = true; tn = aTint; }
            }
            else if (mg > 128)
            {
                if (cKey >= 0) { apply = true; tn = cTint; }
            }
            else if (mb > 128)
            {
                if (bKey >= 0) { apply = true; tn = bTint; }
            }

            if (!apply) continue;
            float lum = (0.299f * srcBytes[o] + 0.587f * srcBytes[o + 1] + 0.114f * srcBytes[o + 2]);
            srcBytes[o]     = (byte)Math.Clamp((int)(lum * tn.R * tn.Boost), 0, 255);
            srcBytes[o + 1] = (byte)Math.Clamp((int)(lum * tn.G * tn.Boost), 0, 255);
            srcBytes[o + 2] = (byte)Math.Clamp((int)(lum * tn.B * tn.Boost), 0, 255);
        }

        // For Swordsman with Helmet equipped: select 1 of 4 COMPLETELY DIFFERENT hand-painted open-face helmet models by tier!
        if (!isMage && hKey >= 0)
        {
            (Image? hImg, int hs, float xFrac, int yOff, float hr, float hg, float hb) = (Rarity)hKey switch
            {
                Rarity.Common   => (_pdHelmetT1Img, 104, 0.65f, -2,  1.00f, 1.00f, 1.00f),
                Rarity.Uncommon => (_pdHelmetT2Img ?? _pdHelmetT1Img, 126, 0.59f, -20, 0.92f, 1.00f, 0.94f),
                Rarity.Rare     => (_pdHelmetT2Img, 126, 0.59f, -20, 0.96f, 1.00f, 1.06f),
                Rarity.Epic   => (_pdHelmetT3Img, 136, 0.66f, -24, 1.00f, 1.00f, 1.00f),
                Rarity.Legend => (_pdHelmetT4Img, 136, 0.69f, -24, 1.00f, 1.00f, 1.00f),
                Rarity.Mythic => (_pdHelmetT4Img, 136, 0.69f, -24, 1.16f, 0.80f, 0.76f),
                _             => (_pdHelmetT2Img, 126, 0.59f, -20, 1.00f, 1.00f, 1.00f)
            };
            if (hImg != null)
            {
                int hw = Math.Max(1, (int)MathF.Round(hs * hImg.GetWidth() / (float)hImg.GetHeight()));
                var hRes = (Image)hImg.Duplicate();
                if (hRes.GetFormat() != Image.Format.Rgba8) hRes.Convert(Image.Format.Rgba8);
                hRes.Resize(hw, hs, Image.Interpolation.Lanczos);
                var hBytes = hRes.GetData();

                (int fcx, int htop)[] fMeta = { (144, 20), (148, 22), (149, 24), (148, 30), (147, 33) };
                for (int fi = 0; fi < 5; fi++)
                {
                    int fx0 = fi * 256;
                    int fcx = fMeta[fi].fcx;
                    int htop = fMeta[fi].htop;
                    int yLimit = Math.Min(h, htop + 52);
                    int xMin = Math.Max(0, fcx - 48);
                    int xMax = Math.Min(255, fcx + 46);
                    for (int py = 0; py < yLimit; py++)
                    {
                        for (int px = xMin; px <= xMax; px++)
                        {
                            int o = (py * w + (fx0 + px)) * 4;
                            byte a = srcBytes[o + 3];
                            if (a == 0) continue;
                            byte rr = srcBytes[o], gg = srcBytes[o + 1], bb = srcBytes[o + 2];
                            bool isSkin = rr > 175 && gg > 120 && bb > 90 && rr > gg && gg > bb;
                            bool isEyeWhite = rr > 200 && gg > 200 && bb > 200;
                            if (!isSkin && !isEyeWhite)
                                srcBytes[o + 3] = 0;
                        }
                    }
                    int ox = (int)MathF.Round(fcx - hw * xFrac);
                    int oy = htop + yOff;
                    for (int hy = 0; hy < hs; hy++)
                    {
                        int dy = oy + hy;
                        if (dy < 0 || dy >= h) continue;
                        for (int hx = 0; hx < hw; hx++)
                        {
                            int dx = ox + hx;
                            if (dx < 0 || dx >= 256) continue;
                            int ho = (hy * hw + hx) * 4;
                            byte ha = hBytes[ho + 3];
                            if (ha < 6) continue;
                            float sa = ha / 255f;
                            float sr = Math.Clamp(hBytes[ho] * hr, 0f, 255f);
                            float sg = Math.Clamp(hBytes[ho + 1] * hg, 0f, 255f);
                            float sb = Math.Clamp(hBytes[ho + 2] * hb, 0f, 255f);

                            int dIdx = (dy * w + (fx0 + dx)) * 4;
                            float da = srcBytes[dIdx + 3] / 255f;
                            float outA = sa + da * (1f - sa);
                            if (outA > 0.001f)
                            {
                                srcBytes[dIdx]     = (byte)Math.Clamp((int)((sr * sa + srcBytes[dIdx]     * da * (1f - sa)) / outA), 0, 255);
                                srcBytes[dIdx + 1] = (byte)Math.Clamp((int)((sg * sa + srcBytes[dIdx + 1] * da * (1f - sa)) / outA), 0, 255);
                                srcBytes[dIdx + 2] = (byte)Math.Clamp((int)((sb * sa + srcBytes[dIdx + 2] * da * (1f - sa)) / outA), 0, 255);
                                srcBytes[dIdx + 3] = (byte)Math.Clamp((int)(outA * 255f), 0, 255);
                            }
                        }
                    }
                }
            }
        }

        baked.SetData(w, h, false, Image.Format.Rgba8, srcBytes);
        var tex = ImageTexture.CreateFromImage(baked);
        _equippedSheetCache[cacheKey] = tex;
        return tex;
    }

    /// <summary>
    /// Draws lightweight, 1:1 uniform-scale, right-facing (→) per-frame anchored gear accents
    /// (open-face knight brow-crown / mage hat crest, independent L/R ankle wings, and ring star glint).
    /// Armor, Cape, Boots body, and Mage Hat are pixel-recolored directly on the sprite sheet — ZERO clipping!
    /// </summary>
    private void DrawHeroGearAccentsLocal(PlayerEntity p, int frameIdx, float sizeX, float sizeY, float animPhase, Color tint)
    {
        // Armor, Helmet, Cape, and Boots are 100% pixel-baked into the hand-painted sprite sheet (BuildHeroEquippedSheet).
        // Zero raw programmatic DrawColoredPolygon sticker triangles! Subtle soft star-spark shimmer for Legend/MythicMage Hat crest only:
        if (p.Class == PlayerClass.Mage)
        {
            var helm = GetEquippedSlotItem(p, EquipSlot.Helmet);
            if (helm != null && helm.Rarity >= Rarity.Legend && _texStarSpark != null)
            {
                (float hcx, float htop) = frameIdx switch
                {
                    1 => (0.056f, -0.918f),
                    2 => (0.053f, -0.918f),
                    3 => (0.060f, -0.918f),
                    4 => (0.080f, -0.906f),
                    _ => (0.040f, -0.922f)
                };
                Vector2 gc = new(hcx * sizeX, (htop + 0.21f) * sizeY);
                float pulse = 0.75f + 0.25f * MathF.Sin(animPhase * 0.35f);
                float sz = sizeY * 0.11f * pulse;
                Color c = GetRarityColor(helm.Rarity);
                DrawTextureRect(_texStarSpark, new Rect2(gc.X - sz * 0.5f, gc.Y - sz * 0.5f, sz, sz), false, new Color(c.R, c.G, c.B, 0.82f * tint.A));
            }
        }
    }

    private void DrawSpriteFrameAnchoredBottom(Texture2D sheet, int frameIdx, int totalFrames, Vector2 footPos, float drawW, float drawH, bool flipH, Color modulate, float tiltRad = 0f)
    {
        float cellW = sheet.GetWidth() / (float)totalFrames;
        float cellH = sheet.GetHeight();
        var srcRect = new Rect2(frameIdx * cellW + 0.5f, 0f, MathF.Max(1f, cellW - 1.0f), cellH);

        float sx = flipH ? -1f : 1f;
        var local = new Transform2D(tiltRad, footPos) * Transform2D.Identity.Scaled(new Vector2(sx, 1f));
        DrawSetTransformMatrix(_activeWorldXf * local);
        DrawTextureRectRegion(sheet, new Rect2(-drawW * 0.5f, -drawH, drawW, drawH), srcRect, modulate);
        DrawSetTransformMatrix(_activeWorldXf);
    }

    private void DrawPlayerSprite(PlayerEntity p)
    {
        bool canInterp = _mode == ScreenMode.Playing && !_world.IsPaused && !_settingsMenuOpen && !_demoRecordMode && !_gearAuditMode && !_combatAuditMode
            && p.PlayerIndex >= 0 && p.PlayerIndex < _prevHeroPosValid.Length && _prevHeroPosValid[p.PlayerIndex];
        float frac = canInterp ? Math.Clamp((float)Engine.GetPhysicsInterpolationFraction(), 0f, 1f) : 1f;
        float px = canInterp ? Mathf.Lerp(_prevHeroPos[p.PlayerIndex].X, p.Pos.X, frac) : p.Pos.X;
        float py = canInterp ? Mathf.Lerp(_prevHeroPos[p.PlayerIndex].Y, p.Pos.Y, frac) : p.Pos.Y;
        float cx = px + p.Width * 0.5f;
        float footY = py + p.Height;
        if (p.State == HfState.Dead)
        {
            float tSec = _simRenderSec;
            float soulBob = MathF.Sin(tSec * 4.2f) * 5f;
            bool canRevive = p.SoulReviveTicks > 0;
            float prog = canRevive ? (1f - Math.Clamp(p.SoulReviveTicks / 180f, 0f, 1f)) : 0f;

            // Painted sacred lotus cradle & soft golden glow beneath floating spirit (zero code rings)
            if (_texSoftRadialGlow != null)
                DrawVfxCentered(_texSoftRadialGlow, new Vector2(cx, footY - 3f), 64f, 20f, false, new Color(1f, 0.88f, 0.42f, canRevive ? 0.38f : 0.18f));
            if (_vfxPetWaterLotus != null)
                DrawSpriteAnchoredBottom(_vfxPetWaterLotus, new Vector2(cx, footY + 3f), 58f, 30f, false, new Color(1f, 0.92f, 0.62f, canRevive ? (0.48f + prog * 0.32f) : 0.28f));

            // Ethereal translucent spirit silhouette of the hero
            var ghostSheet = p.Class == PlayerClass.Mage ? _sheetMage : _sheetSwordsman;
            if (ghostSheet != null)
            {
                Color ghostTint = canRevive ? new Color(1.0f, 0.96f, 0.78f, 0.52f) : new Color(0.72f, 0.78f, 0.88f, 0.38f);
                float gfw = ghostSheet.GetWidth() / 5f;
                float gfh = ghostSheet.GetHeight();
                Rect2 gSrc = new(0f, 0f, gfw, gfh);
                Rect2 gDst = new(p.Facing < 0 ? (cx + 32f) : (cx - 32f), footY - 72f + soulBob, p.Facing < 0 ? -64f : 64f, 64f);
                DrawTextureRectRegion(ghostSheet, gDst, gSrc, ghostTint);
            }

            bool partnerRescuing = _world.Players.Count >= 2 && p.PartnerReviveTicks > 0;
            if (_world.Players.Count >= 2)
            {
                PlayerEntity? rescuer = null;
                bool anyPartnerAlive = false;
                for (int ai = 0; ai < _world.Players.Count; ai++)
                {
                    var ally = _world.Players[ai];
                    if (ally.PlayerIndex == p.PlayerIndex || ally.State == HfState.Dead) continue;
                    anyPartnerAlive = true;
                    if ((ally.Hurtbox.Center - p.Hurtbox.Center).Length() <= 115f) { rescuer = ally; break; }
                }
                if (anyPartnerAlive && !canRevive && _vfxBlink != null)
                {
                    float beaconA = partnerRescuing ? 0.56f : 0.26f;
                    DrawSpriteAnchoredBottom(_vfxBlink, new Vector2(cx, footY + 2f), 64f, 110f, false, new Color(1f, 0.92f, 0.52f, beaconA));
                }
                float pProg = Math.Clamp(p.PartnerReviveTicks / (float)SimulationWorld.PartnerReviveRequiredTicks, 0f, 1f);
                Vector2 soulCenter = new(cx, footY - 36f + soulBob);
                if (rescuer != null && _texSoftRadialGlow != null)
                {
                    Vector2 allyCenter = new(rescuer.Pos.X + rescuer.Width * 0.5f, rescuer.Pos.Y + rescuer.Height * 0.45f);
                    for (int bi = 0; bi < 6; bi++)
                    {
                        float u = ((tSec * 1.4f + bi / 6f) % 1f);
                        Vector2 mp = allyCenter.Lerp(soulCenter, u) + new Vector2(0f, -MathF.Sin(u * MathF.PI) * 14f);
                        float ma = MathF.Sin(u * MathF.PI) * 0.85f;
                        DrawVfxCentered(_texSoftRadialGlow, mp, 13f, 13f, false, new Color(1f, 0.86f, 0.32f, ma));
                        DrawFlashStar4(mp, 4.5f, 1.4f, new Color("#fde047"), Colors.White, u * 3f);
                    }
                }
                if (partnerRescuing)
                {
                    bool inGrace = rescuer == null && p.PartnerReviveGraceTicks > 0;
                    float gPulse = inGrace ? (0.45f + 0.55f * MathF.Abs(MathF.Sin(tSec * 12f))) : 1f;
                    Color wingTint = inGrace ? new Color(1f, 0.65f, 0.22f, 0.78f * gPulse) : new Color(1f, 0.96f, 0.68f, 0.45f + pProg * 0.50f);
                    if (_vfxPfxResurrection != null)
                        DrawPixelfxFrame(_vfxPfxResurrection, 192, 160, 7, 13, 28, pProg, new Vector2(cx, footY + 4f), 0.74f + pProg * 0.22f, false, wingTint, 0.50f, 0.88f);
                }
            }

            float reqSec = SimulationWorld.PartnerReviveRequiredTicks / 60f;
            bool rescuerOutside = partnerRescuing && !_world.Players.Any(a => a.PlayerIndex != p.PlayerIndex && a.State != HfState.Dead && (a.Hurtbox.Center - p.Hurtbox.Center).Length() <= 115f);
            string lbl = partnerRescuing
                ? (rescuerOutside
                    ? (p.PartnerReviveGraceTicks > 0
                        ? $"救援缓冲中 {p.PartnerReviveTicks / 60f:0.0}s / {reqSec:0.0}s (快回圈内!)"
                        : $"救援中断·回退中 {p.PartnerReviveTicks / 60f:0.0}s / {reqSec:0.0}s")
                    : $"队友救援中 {p.PartnerReviveTicks / 60f:0.0}s / {reqSec:0.0}s (不可打断)")
                : (!canRevive
                    ? (_world.Players.Count >= 2 ? $"[{p.PlayerIndex + 1}P] 倒地 · 队友靠近{reqSec:0}秒可复活" : $"[{p.PlayerIndex + 1}P] 已阵亡")
                    : (_world.InfiniteHeroRevive
                        ? $"圣光复活 {p.SoulReviveTicks / 60f:0.0}s"
                        : $"复活(余{p.RemainingRevives}) {p.SoulReviveTicks / 60f:0.0}s"));
            DrawStringShadow(new Vector2(cx - 110f, footY - 78f + soulBob), lbl, 12,
                (partnerRescuing || canRevive) ? new Color("#fef08a") : new Color("#cbd5e1"), HorizontalAlignment.Center, 220f);
            return;
        }
        Color invulnTint = p.HurtRecoilTicks > 14
            ? new Color(1.45f, 0.72f, 0.72f, 1.0f)
            : ((p.InvulnTicks > 0 && (p.InvulnTicks / 4) % 2 == 0) ? new Color(1.26f, 1.18f, 1.18f, 1.0f) : Colors.White);
        int dir = p.Facing;
        float t = _simRenderSec * 12f;
        int atkAnim = _attackAnimTicks.GetValueOrDefault(p.PlayerIndex, 0);
        int atkMax = Math.Max(8, _attackAnimMaxTicks.GetValueOrDefault(p.PlayerIndex, 18));
        bool running = MathF.Abs(p.Vel.X) > 0.3f && p.OnGround;

        // Multi-frame animation selector (0..4 standard + Frame 5 dedicated Legs-Together Poised Levitation Pose during 1.5s rising cast!)
        int frameIdx;
        if (p.IsPetFusionCasting)
        {
            float castU = p.FusionCastProgress01;
            frameIdx = (castU >= 0.03f && castU < 0.92f) ? 5 : 0;
        }
        else if (atkAnim > 0)
        {
            frameIdx = atkAnim > (atkMax * 2 / 3) ? 3 : 4;
        }
        else if (!p.OnGround)
        {
            frameIdx = 2;
        }
        else if (running)
        {
            int step = ((int)MathF.Floor(_walkPhase.GetValueOrDefault(p.PlayerIndex, 0f))) % 4;
            frameIdx = step switch { 1 => 1, 3 => 2, _ => 0 };
        }
        else
        {
            frameIdx = 0;
        }

        float bob = p.IsPetFusionCasting ? 0f : (running ? MathF.Abs(MathF.Sin(t)) * 3.5f : (atkAnim > 0 ? 0f : MathF.Sin(t * 0.35f) * 1.4f));
        float stretchY = p.IsPetFusionCasting ? 1f : (!p.OnGround ? (p.Vel.Y < 0 ? 1.06f : 0.95f) : 1f);
        float stretchX = 1f / stretchY;
        float tilt = p.IsPetFusionCasting ? 0f : (atkAnim > 0 ? 0f : (running ? dir * 0.03f : 0f));

        // Clean flat ground shadow ellipse anchored to ground surface (scales softly with levitation altitude!)
        float shadowSurfY = p.IsPetFusionCasting
            ? _world.GetSurfaceYBelow(cx, p.FusionCastBaseY + p.Height + 2f)
            : (p.OnGround ? footY : _world.GetSurfaceYBelow(cx, footY + 2f));
        float heroAlt = MathF.Max(0f, shadowSurfY - footY);
        float heroShScale = Math.Clamp(1f - heroAlt / 180f, 0.52f, 1f);
        DrawPerspectiveEllipseFilled(new Vector2(cx, shadowSurfY + 2f), 15f * heroShScale, 3.8f * heroShScale, new Color(0f, 0f, 0f, 0.22f * heroShScale));

        // Water Fairy Form 3/4 (莲华甘露) & Subtle 30s Potion Buff Underlays drawn UNDER hero boots!
        float petBuffSec = _simRenderSec;
        if (p.PetMistTicks > 0)
        {
            float mFade = Math.Clamp(p.PetMistTicks / 24f, 0.25f, 1f);
            float lotusPulse = 0.97f + 0.04f * MathF.Sin(petBuffSec * 3.0f);
            if (_vfxPetWaterLotus != null)
                DrawSpriteAnchoredBottom(_vfxPetWaterLotus, new Vector2(cx, footY + 4f), 64f * lotusPulse, 33f * lotusPulse, false, new Color(1f, 1f, 1f, 0.72f * mFade));
        }
        bool isBerserk = p.Statuses.Any(s => s.Type == StatusType.Berserk);
        if (isBerserk)
            invulnTint = new Color(invulnTint.R * 1.08f, invulnTint.G * 0.92f, invulnTint.B * 0.92f, invulnTint.A);

        int whirlT = _world.GetWhirlTicks(p.PlayerIndex);
        int dashT = _world.GetDashTicks(p.PlayerIndex);
        int esPhase = _world.GetEarthShatterPhase(p.PlayerIndex);

        // Smooth attack anticipation & follow-through easing
        float smoothLunge = 0f;
        float smoothTilt = tilt;
        if (!p.IsPetFusionCasting && atkAnim > 0 && whirlT <= 0 && dashT <= 0 && esPhase <= 0)
        {
            float ap = Math.Clamp(1f - (atkAnim / (float)atkMax), 0f, 1f);
            if (ap < 0.32f)
            {
                float e = EaseOutCubic(ap / 0.32f);
                smoothLunge = -dir * 7f * e;
                smoothTilt = -dir * 0.10f * e;
            }
            else
            {
                float e = EaseOutCubic((ap - 0.32f) / 0.68f);
                smoothLunge = dir * 14f * (1f - e * 0.45f);
                smoothTilt = dir * 0.12f * (1f - e * 0.6f);
            }
        }

        // Expressive Hit-Recoil Posture: backward lean, impact squash & stagger jitter (preserves active weapon swing pose if attacking!)
        if (p.HurtRecoilTicks > 0)
        {
            float hr = Math.Clamp(p.HurtRecoilTicks / 24f, 0f, 1f);
            float recoilCurve = MathF.Sin(hr * MathF.PI * 0.85f);
            smoothTilt += p.HurtDir * (0.28f * recoilCurve);
            smoothLunge += MathF.Sin(p.HurtRecoilTicks * 2.2f) * 3.2f * hr + p.HurtDir * 5.0f * hr;
            stretchX *= (1f + 0.14f * hr);
            stretchY *= (1f - 0.12f * hr);
            if (atkAnim <= 0 && whirlT <= 0 && dashT <= 0 && esPhase <= 0)
                frameIdx = 2; // airborne/recoil limb frame only when not mid-swing
        }

        // Classic understated Earth Shatter downward motion streak (no circular ring)
        if (esPhase > 0)
        {
            frameIdx = esPhase == 1 ? 3 : 4;
            if (esPhase == 2 && _vfxThrust != null)
                DrawVfxCentered(_vfxThrust, new Vector2(cx + dir * 8f, footY - 36f), 66f, 28f, false, new Color(1f, 0.84f, 0.32f, 0.72f), MathF.PI * 0.5f);
        }

        float windFootX = cx + smoothLunge * 0.65f;
        float windFootY = footY - (!p.OnGround ? bob : bob * 0.35f);
        DrawHeroPotionBuffUnderlay(p, windFootX, windFootY, dir, running, petBuffSec);

        // V7 100% Hand-Painted Ascension Transformation BACK Layer (ground rune circle, spiraling light pillar, golden feather wings & starburst!)
        DrawFusionCastBackVfx(p, cx, footY, shadowSurfY, 63f);

        float spinScaleX = 1f;
        bool flipSprite = dir < 0;
        float whirlPhase = (whirlT - (1f - frac)) * 0.58f;
        if (!p.IsPetFusionCasting)
        {
            if (whirlT > 0)
            {
                float c = MathF.Cos(whirlPhase);
                flipSprite = c < 0f;
                spinScaleX = Math.Clamp(MathF.Abs(c), 0.38f, 1.0f);
                frameIdx = 4;
            }
            else if (dashT > 0)
            {
                frameIdx = 4;
                smoothTilt = dir * 0.14f;
            }
        }
        var sheet = ResolveHeroRenderSheet(p, frameIdx, out int renderFrameIdx, out int sheetTotalFrames);
        Color heroMod = GetFusionHeroModulate(p, invulnTint);

        if (sheet != null)
        {
            // Smooth Q-version hero size (eliminates jarring +8px 1-frame size pop on frameIdx 4!)
            float atkEaseScale = (!p.IsPetFusionCasting && atkAnim > 0 && whirlT <= 0 && dashT <= 0) ? (1f + 0.035f * MathF.Sin(Math.Clamp(1f - atkAnim / (float)atkMax, 0f, 1f) * MathF.PI)) : 1f;
            float baseSize = 63f * atkEaseScale;
            float drawW = baseSize * stretchX * spinScaleX;
            float drawH = baseSize * stretchY;
            Vector2 heroFoot = new Vector2(cx + smoothLunge * 0.65f, footY - bob + 1f);
            float sxHero = flipSprite ? -1f : 1f;
            var heroLocalXf = _activeWorldXf
                * new Transform2D(smoothTilt, heroFoot)
                * Transform2D.Identity.Scaled(new Vector2(sxHero, 1f));

            // 0a) Royal Fusion Back Attachment (S-Curved Non-Fan Wyvern Wings or Seamless Waist-Anchored Blazing Tail & Shoulder Flames!)
            if (p.IsFusionArmorVisible)
            {
                DrawSetTransformMatrix(heroLocalXf);
                DrawFusionBackAttachmentLocal(p, frameIdx, drawW, drawH, heroMod);
                DrawSetTransformMatrix(_activeWorldXf);
            }

            // 0b) 神力药水 (身上淡淡红光) form-hugging silhouette underlay!
            if (p.BuffPowerTicks > 0)
            {
                DrawSetTransformMatrix(heroLocalXf);
                DrawHeroPotionRedBodyAuraLocal(p, sheet, renderFrameIdx, drawW, drawH, petBuffSec, isOverlayPass: false);
                DrawSetTransformMatrix(_activeWorldXf);
            }

            // 1) Hero sprite frame (Base 5-frame, Base Legs-Together Levitate 1-frame, or Royal Fusion 6-frame sheet!)
            DrawSpriteFrameAnchoredBottom(sheet, renderFrameIdx, sheetTotalFrames, heroFoot, drawW, drawH, flipSprite, heroMod, smoothTilt);

            // 2) Fitted 1:1 uniform-scale per-frame gear accents (suppressed while Royal Fusion Armor is active) + 神力轻红覆光 + 嗜血药水(眼睛泛红光)!
            DrawSetTransformMatrix(heroLocalXf);
            DrawHeroPotionRedBodyAuraLocal(p, sheet, renderFrameIdx, drawW, drawH, petBuffSec, isOverlayPass: true);
            if (!p.IsFusionArmorVisible)
                DrawHeroGearAccentsLocal(p, frameIdx, drawW, drawH, t, heroMod);
            DrawHeroPotionRedEyesLocal(p, frameIdx, drawW, drawH, petBuffSec);
            DrawSetTransformMatrix(_activeWorldXf);

            // 4) Real-time equipped weapon & off-hand visual overlay (continuous smooth cosine sweep during 旋风斩 without sign-flip snap!)
            float weaponTilt = whirlT > 0 ? (-0.42f * MathF.Cos(whirlPhase)) : smoothTilt;
            DrawEquippedWeaponOverlay(p, heroFoot, frameIdx, flipSprite, weaponTilt, t);

            // 5) V7 100% Hand-Painted Ascension Transformation FRONT Layer + Active Fusion Ambient / Clean Revert Shimmer!
            DrawFusionCastFrontVfx(p, cx, footY, shadowSurfY, drawH);
            DrawActiveFusionAmbientVfx(p, cx, footY, petBuffSec);

            // Crisp 2011 Flash hit-impact star & soft sweat droplets (no raw white circle + system font '><'!)
            if (p.HurtRecoilTicks > 0)
            {
                float hr = Math.Clamp(p.HurtRecoilTicks / 24f, 0f, 1f);
                Vector2 facePos = heroFoot + new Vector2(p.HurtDir * 4f, -48f - (1f - hr) * 6f);
                for (int sd = 0; sd < 2; sd++)
                {
                    float ang = (p.HurtDir > 0 ? -0.55f : MathF.PI + 0.55f) + (sd == 0 ? -0.35f : 0.25f);
                    float dist = (1f - hr) * 24f + 10f;
                    Vector2 dp = facePos + new Vector2(MathF.Cos(ang) * dist, MathF.Sin(ang) * dist + (1f - hr) * (1f - hr) * 14f);
                    if (_texSoftRadialGlow != null)
                        DrawVfxCentered(_texSoftRadialGlow, dp, 9f * hr + 3f, 9f * hr + 3f, false, new Color(0.62f, 0.90f, 1f, 0.85f * hr));
                }
                if (p.HurtRecoilTicks > 14)
                {
                    float sp = (p.HurtRecoilTicks - 14) / 10f;
                    Vector2 hitPt = heroFoot + new Vector2(-p.HurtDir * 10f, -32f);
                    DrawFlashStar4(hitPt, 19f * sp + 5f, 4.8f * sp + 1.5f, new Color(1f, 0.58f, 0.22f, 0.90f * sp), new Color(1f, 1f, 0.94f, 0.98f * sp), 0.38f);
                }
            }
        }

        // Authentic 2011 Flash Whirlwind (旋风斩): proportioned tornado & airy gusts that never obscure nearby enemy hurt poses!
        if (whirlT > 0)
        {
            float whirlMax = 42f + Math.Clamp(p.SkillLevels[1], 1, 5) * 6f;
            float wp = Math.Clamp(1f - (whirlT / whirlMax), 0f, 1f);
            float fade = wp < 0.10f ? EaseOutCubic(wp / 0.10f) : (wp > 0.84f ? (1f - wp) / 0.16f : 1f);
            bool flipTornado = ((whirlT / 3) % 2) == 1;
            float swell = 0.94f + 0.08f * MathF.Sin(whirlT * 0.85f);
            if (_vfxWhirlwind != null)
                DrawSpriteAnchoredBottom(_vfxWhirlwind, new Vector2(cx, footY + 4f), 156f * swell, 88f * swell, flipTornado, new Color(0.92f, 0.98f, 1f, 0.56f * fade));
            var windTex = flipTornado ? (_vfxPotWindPuff2 ?? _vfxPotWindPuff1) : (_vfxPotWindPuff1 ?? _vfxPotWindPuff2);
            if (windTex != null)
                DrawSpriteAnchoredBottom(windTex, new Vector2(cx, footY + 4f), 148f * swell, 34f, !flipTornado, new Color(0.84f, 0.96f, 1f, 0.52f * fade));
        }

        // Authentic 2011 Flash Piercing Thrust (突刺): extended horizontal reach while keeping vertical height slim (38px)!
        if (dashT > 0)
        {
            float dashMax = 12f + Math.Clamp(p.SkillLevels[2], 1, 5) * 4f;
            float dp = Math.Clamp(1f - (dashT / dashMax), 0f, 1f);
            float ext = EaseOutCubic(Math.Min(1f, dp * 2.4f));
            float fade = dp > 0.74f ? (1f - dp) / 0.26f : 1f;
            float drawW = 114f + ext * 42f;
            float drawH = 38f * (0.90f + ext * 0.12f);
            Vector2 lanceCenter = new(cx + dir * (drawW * 0.44f + 10f), footY - 26f);
            if (_vfxThrust != null)
                DrawVfxCentered(_vfxThrust, lanceCenter, drawW, drawH, dir < 0, new Color(1f, 1f, 1f, fade * 0.82f));
        }

        // Hand-painted translucent hollow-center Mana Shield bubble with final-0.75s warning blink (zero DrawArc lines)
        if (p.ManaShieldPool > 0f && _vfxPetWaterShield != null)
        {
            int msLeft = _world.GetManaShieldTicks(p.PlayerIndex);
            float msBlink = (msLeft > 0 && msLeft < 45) ? (0.48f + 0.45f * MathF.Sin(petBuffSec * 14f)) : 1f;
            Vector2 sc = new(cx, footY - 30f);
            float pulse = (0.38f + 0.08f * MathF.Sin(t * 1.6f)) * msBlink;
            DrawVfxCentered(_vfxPetWaterShield, sc, 62f, 61f, true, new Color(0.74f, 0.68f, 1.0f, pulse));
        }

        // Subtle perimeter wisps for 30s Potion Buffs (hollow center, keeps hero face & gear 100% clear!)
        DrawHeroPotionBuffWisps(p, windFootX, windFootY, dir, petBuffSec);

        // Water Fairy Form 3/4 (莲华甘露): gentle rising healing mist motes in front of hero (real-time seconds)
        if (p.PetMistTicks > 0)
        {
            float mFade = Math.Clamp(p.PetMistTicks / 24f, 0.25f, 1f);
            for (int mi = 0; mi < 3; mi++)
            {
                float phase = ((petBuffSec * 0.85f + mi * 0.33f) % 1f);
                float mx = cx + MathF.Sin(petBuffSec * 2.4f + mi * 2.1f) * 14f;
                float my = footY - 6f - phase * 42f;
                float ma = MathF.Sin(phase * MathF.PI) * 0.62f * mFade;
                if (_texSoftRadialGlow != null)
                    DrawVfxCentered(_texSoftRadialGlow, new Vector2(mx, my), 7.5f, 7.5f, false, new Color(0.55f, 0.98f, 0.84f, ma));
            }
        }

        // Water Fairy Form 4 (圣泉庇护): delicate translucent hollow-center water shield bubble (real-time seconds, 68x67px margin)
        if (p.PetShieldTicks > 0)
        {
            Vector2 sc = new(cx, footY - 30f);
            float warnBlink = p.PetShieldTicks < 45 ? (0.50f + 0.42f * MathF.Sin(petBuffSec * 12f)) : 1f;
            float shieldPulse = 0.98f + 0.025f * MathF.Sin(petBuffSec * 2.6f);
            float alpha = (0.70f + 0.08f * MathF.Sin(petBuffSec * 2.8f)) * warnBlink;
            if (_vfxPetWaterShield != null)
                DrawVfxCentered(_vfxPetWaterShield, sc, 68f * shieldPulse, 67f * shieldPulse, false, new Color(1f, 1f, 1f, alpha));
        }

        // Flame Tiger Form 4 (虎魄嗜血 · 8s, 12% omnivamp + 6% potion synergy): subtle crimson-gold boot ripple + 2 delicate rising blood-flame sparks (coupled with Bloodthirst crimson eyes!)
        if (p.TigerVampTicks > 0)
        {
            float tWarn = p.TigerVampTicks < 45 ? (0.48f + 0.44f * MathF.Sin(petBuffSec * 13f)) : 1f;
            float tBreath = 0.96f + 0.04f * MathF.Sin(petBuffSec * 3.1f);
            DrawPerspectiveEllipseFilled(new Vector2(cx, footY + 2f), 22f * tBreath, 4.8f, new Color(0.98f, 0.24f, 0.28f, 0.22f * tWarn));
            if (_vfxPetWaterLotus != null)
                DrawSpriteAnchoredBottom(_vfxPetWaterLotus, new Vector2(cx, footY + 4f), 46f * tBreath, 15f, true, new Color(1.0f, 0.34f, 0.28f, 0.32f * tWarn));
            if (_texSoftRadialGlow != null)
            {
                for (int vi = 0; vi < 2; vi++)
                {
                    float phase = (petBuffSec * 0.85f + vi * 0.5f) % 1f;
                    float side = vi == 0 ? -1f : 1f;
                    float vx = cx + side * 16f + MathF.Sin(petBuffSec * 2.8f + vi * 2.4f) * 3.0f;
                    float vy = footY - 6f - phase * 38f;
                    float va = MathF.Sin(phase * MathF.PI) * 0.52f * tWarn;
                    DrawVfxCentered(_texSoftRadialGlow, new Vector2(vx, vy), 9f, 9f, false, new Color(1.0f, 0.26f, 0.24f, va * 0.78f));
                    DrawFlashStar4(new Vector2(vx, vy), 2.8f, 0.8f, new Color(1f, 0.62f, 0.28f, va), new Color(1f, 0.94f, 0.86f, va), petBuffSec * 2.2f);
                }
            }
        }

        // Ice Dragon Form 4 (龙鳞霜环 · 7s, 12% DR): light, translucent ground frost ripple under boots + 3 delicate rising ice-crystal motes (NO solid ring around torso!)
        if (p.DragonScaleShieldTicks > 0)
        {
            float dWarn = p.DragonScaleShieldTicks < 45 ? (0.48f + 0.44f * MathF.Sin(petBuffSec * 13f)) : 1f;
            float breath = 0.96f + 0.04f * MathF.Sin(petBuffSec * 2.6f);
            DrawPerspectiveEllipseFilled(new Vector2(cx, footY + 2f), 24f * breath, 5.2f, new Color(0.45f, 0.88f, 1f, 0.24f * dWarn));
            if (_vfxPetWaterLotus != null)
                DrawSpriteAnchoredBottom(_vfxPetWaterLotus, new Vector2(cx, footY + 4f), 50f * breath, 17f, false, new Color(0.76f, 0.96f, 1f, 0.36f * dWarn));
            if (_texSoftRadialGlow != null)
            {
                DrawVfxCentered(_texSoftRadialGlow, new Vector2(cx, footY - 26f), 48f, 48f, false, new Color(0.55f, 0.90f, 1f, 0.13f * dWarn));
                for (int fi = 0; fi < 3; fi++)
                {
                    float phase = (petBuffSec * 0.72f + fi * 0.333f) % 1f;
                    float side = fi == 0 ? -1f : (fi == 1 ? 1f : 0.45f * MathF.Sin(petBuffSec * 1.8f));
                    float fx = cx + side * 19f + MathF.Sin(petBuffSec * 2.5f + fi * 2.1f) * 3.5f;
                    float fy = footY - 6f - phase * 42f;
                    float fa = MathF.Sin(phase * MathF.PI) * 0.54f * dWarn;
                    DrawVfxCentered(_texSoftRadialGlow, new Vector2(fx, fy), 10f, 10f, false, new Color(0.42f, 0.88f, 1f, fa * 0.75f));
                    DrawFlashStar4(new Vector2(fx, fy), 4.8f, 1.4f, new Color(0.68f, 0.95f, 1f, fa * 0.85f), new Color(1f, 1f, 1f, fa), petBuffSec * 1.5f + fi);
                }
            }
        }

        // Compact, delicate overhead Level + Name tag (font 9, 12px slim sheer pill seated neatly above chibi head)
        float nameLift = (p.PetShieldTicks > 0 || p.ManaShieldPool > 0f) ? 4f : 0f;
        string label = $"Lv.{p.Level} {p.Name}";
        float nameW = _font != null ? Math.Clamp(_font.GetStringSize(label, HorizontalAlignment.Left, -1, 9).X + 7f, 36f, 114f) : 72f;
        Rect2 namePill = new(cx - nameW * 0.5f, footY - 73f - bob - nameLift, nameW, 12f);
        DrawChamferedPlaque(namePill, 2.5f, new Color(0.08f, 0.04f, 0.02f, 0.28f));
        DrawStringShadow(new Vector2(cx - 60f, footY - 64f - bob - nameLift), label, 9, p.PlayerIndex == 1 ? new Color("#bae6fd") : new Color("#fef08a"), HorizontalAlignment.Center, 120f);

        // Overhead filigree charge bar for Mage Dragon-Charge Staff (flashes brightly at 100%, or shows brief reset cue when interrupted)
        if (p.IsCharging && p.ChargeProgress > 0f)
            DrawHeroChargeBar(p, cx, footY - 82f - bob - nameLift, t);
        else if (p.ChargeInterruptedLock)
            DrawStringShadow(new Vector2(cx - 56f, footY - 78f - bob - nameLift), "松开普攻重蓄", 9, new Color("#fca5a5"), HorizontalAlignment.Center, 112f);
    }

    private void DrawHeroChargeBar(PlayerEntity p, float cx, float cy, float animT)
    {
        float prog = Math.Clamp(p.ChargeProgress, 0f, 1f);
        bool isFull = prog >= 0.92f;
        float flash = isFull ? (0.5f + 0.5f * MathF.Sin(p.ChargeFullFlashTicks * 0.45f)) : 0f;

        float barW = 64f;
        float barH = 9f;
        var outer = new Rect2(cx - barW * 0.5f, cy - barH * 0.5f, barW, barH);

        // Soft full-charge outer aura shimmer when 100% charged
        if (isFull)
        {
            var auraRect = outer.Grow(2.5f + flash * 1.8f);
            DrawChamferedPlaque(auraRect, 4f, new Color(1f, 0.92f, 0.48f, 0.24f + flash * 0.34f));
        }

        // Antique espresso chamfered bar body + slim 1.2px bronze/gold trim
        DrawChamferedPlaque(outer, 3f, new Color(0.11f, 0.08f, 0.06f, 0.92f));
        Color rimCol = isFull
            ? new Color(1f, 0.94f + flash * 0.06f, 0.55f + flash * 0.45f, 0.98f)
            : new Color("#d4a45a");
        DrawChamferedOutline(outer, 3f, rimCol, 1.3f);

        // Energy fill inside trough: smooth cyan -> turquoise -> luminous gold (flashing white-gold at full)
        float innerW = (barW - 4f) * prog;
        if (innerW > 1f)
        {
            var fillRect = new Rect2(outer.Position.X + 2f, outer.Position.Y + 2f, innerW, barH - 4f);
            Color fillCol = isFull
                ? new Color(1f, 0.88f + flash * 0.12f, 0.38f + flash * 0.58f, 0.98f)
                : new Color(0.18f + prog * 0.65f, 0.76f + prog * 0.16f, 0.96f - prog * 0.42f, 0.96f);
            DrawChamferedPlaque(fillRect, 2f, fillCol);
            // Delicate top specular sheen strip
            var sheen = new Rect2(fillRect.Position.X + 1f, fillRect.Position.Y, Math.Max(1f, fillRect.Size.X - 2f), 2f);
            DrawRect(sheen, new Color(1f, 1f, 1f, isFull ? (0.45f + flash * 0.45f) : 0.38f), true);
        }

        if (innerW > 1f && _texUiBarGloss != null)
            DrawTextureRect(_texUiBarGloss, new Rect2(outer.Position.X + 2f, outer.Position.Y + 2f, innerW, barH - 4f), false);

        // Soft painted star-spark endcaps & full-charge flare (zero raw DrawColoredPolygon / cross DrawLine!)
        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 gp = new(side < 0 ? outer.Position.X - 1f : outer.End.X + 1f, cy);
            Color gemCol = isFull ? new Color(1f, 0.95f, 0.65f + flash * 0.35f, 1f) : new Color("#38bdf8");
            DrawFlashStar4(gp, isFull ? (5.5f + flash * 1.5f) : 4.2f, 1.6f, gemCol, Colors.White, animT * 0.1f);
        }

        if (isFull)
        {
            Vector2 sp = new(outer.End.X + 1f, cy - 1f);
            DrawFlashStar4(sp, 8.5f + flash * 4.5f, 2.4f, new Color("#fde047"), Colors.White, animT * 0.18f);
            DrawStringShadow(new Vector2(cx - 16f, cy - 9f), "满蓄!", 11,
                new Color(1f, 0.95f, 0.55f + flash * 0.45f, 0.80f + flash * 0.20f));
        }
    }

    private Texture2D? GetEnemySheet(EnemyEntity e)
    {
        if (e.IsBoss)
        {
            return e.BossKind switch
            {
                BossKind.StrongRabbit => _sheetBossStrongRabbit ?? _sheetBossMushroom,
                BossKind.BaDaLu => _sheetBossBaDaLu ?? _sheetBossMushroom,
                BossKind.TreantKing => _sheetBossTreantKing ?? _sheetBossMushroom,
                BossKind.RedEyeSnake => _sheetBossRedEyeSnake ?? _sheetBossMushroom,
                BossKind.MonkeyKing => _sheetBossMonkeyKing ?? _sheetBossMushroom,
                BossKind.StoneGolem => _sheetBossStoneGolem ?? _sheetBossMushroom,
                BossKind.DarkAssassin => _sheetBossDarkAssassin ?? _sheetBossMushroom,
                BossKind.ElementalLord => _sheetBossElementalLord ?? _sheetBossMushroom,
                _ => _sheetBossMushroom
            };
        }
        return e.VisualKind switch
        {
            MobVisualKind.Slime => _sheetSlime,
            MobVisualKind.Mushroom => _sheetMushroom,
            MobVisualKind.Rabbit => _sheetRabbit ?? _sheetSlime,
            MobVisualKind.Treant => _sheetTreant ?? _sheetMushroom,
            MobVisualKind.Snake => _sheetSnake ?? _sheetSlime,
            MobVisualKind.Monkey => _sheetMonkey ?? _sheetMushroom,
            MobVisualKind.Golem => _sheetGolem ?? _sheetMushroom,
            MobVisualKind.Shadow => _sheetShadow ?? _sheetMushroom,
            MobVisualKind.Elemental => _sheetElemental ?? _sheetSlime,
            _ => _sheetMushroom
        };
    }

    private void DrawDyingEnemyGhosts()
    {
        for (int i = 0; i < _dyingEnemies.Count; i++)
        {
            var g = _dyingEnemies[i];
            float p = 1f - Math.Clamp(g.TicksLeft / (float)Math.Max(1, g.MaxTicks), 0f, 1f);
            float alpha = Math.Clamp(1f - p * p, 0f, 1f);
            _ghostLookupDummy.IsBoss = g.IsBoss;
            _ghostLookupDummy.BossKind = g.BossKind;
            _ghostLookupDummy.VisualKind = g.VisualKind;
            var sheet = GetEnemySheet(_ghostLookupDummy);
            if (sheet == null) continue;
            int totalFrames = Math.Max(2, (int)MathF.Round(sheet.GetWidth() / (float)Math.Max(1, sheet.GetHeight())));
            float baseSz = g.IsBoss ? 108f : (g.VisualKind == MobVisualKind.Slime ? 44f : 54f);
            float dw = baseSz * (1f + p * 0.20f);
            float dh = baseSz * MathF.Max(0.30f, 1f - p * 0.52f);
            float driftX = -g.Facing * EaseOutCubic(p) * (g.IsBoss ? 14f : 10f);
            float rise = p * (g.IsBoss ? 16f : 9f);
            float flash = p < 0.22f ? 1.62f : 1.12f;
            float shY = MathF.Min(_world.GetSurfaceYBelow(g.FootPos.X + driftX, g.FootPos.Y), SimulationWorld.GroundY - 2f);
            DrawPerspectiveEllipseFilled(new Vector2(g.FootPos.X + driftX, shY), (g.IsBoss ? 32f : 16f) * (1f - p * 0.5f), g.IsBoss ? 6.5f : 3.8f, new Color(0f, 0f, 0f, 0.22f * alpha));
            DrawSpriteFrameAnchoredBottom(sheet, Math.Max(1, totalFrames - 1), totalFrames, new Vector2(g.FootPos.X + driftX, g.FootPos.Y - rise + 2f), dw, dh, g.Facing > 0, new Color(flash, flash * 0.96f, flash * 0.92f, alpha), -g.Facing * p * 0.26f);
            if (_vfxPfxPoof != null)
                DrawPixelfxFrame(_vfxPfxPoof, 112, 92, 4, 3, 12, p, new Vector2(g.FootPos.X + driftX, MathF.Min(g.FootPos.Y, SimulationWorld.GroundY - 2f)), g.IsBoss ? 0.92f : 0.56f, g.Facing < 0, new Color(1f, 0.96f, 0.90f, (1f - p) * 0.72f), 0.50f, 0.92f);
        }
    }

    private void DrawEnemySprite(EnemyEntity e)
    {
        Vector2 ep = GetInterpVec(_prevEnemyPos, e.Id, e.Pos);
        float cx = ep.X + e.Width * 0.5f;
        float footY = ep.Y + e.Height;
        float t = _simRenderSec * 8.0f + e.Id;
        float sinT = MathF.Sin(t);
        bool frozen = !e.IsBoss && e.FreezeTicks > 0;
        bool hasBurn = false, hasSlow = false, hasStun = false;
        for (int si = 0; si < e.Statuses.Count; si++)
        {
            var st = e.Statuses[si].Type;
            if (st == StatusType.Freeze && !e.IsBoss) frozen = true;
            else if (st == StatusType.Burn) hasBurn = true;
            else if (st == StatusType.Slow) hasSlow = true;
            else if (st == StatusType.Stun && !e.IsBoss) hasStun = true;
        }
        bool bossInWindup = e.IsBoss && !frozen && e.ArmorBreakTicks <= 0 && (e.BossSlamWarnTicks > 0 || e.BossCastWindupTicks > 0 || e.BossBlinkWarnTicks > 0 || e.MobAttackWindupTicks > 0);
        bool bossInRelease = e.IsBoss && !frozen && e.ArmorBreakTicks <= 0 && !bossInWindup && (e.BossPostCastHoldTicks > 0 || e.BossChannelTicks > 0);
        bool mobInWindup = !e.IsBoss && !frozen && (e.MobAttackWindupTicks > 0 || e.MobRangedWindupTicks > 0);
        bool mobInFollowThrough = !e.IsBoss && !frozen && !mobInWindup && e.MobPostAttackHoldTicks > 0;
        bool disableHop = e.IsBoss || frozen || hasStun || mobInWindup || mobInFollowThrough || e.HitstunTicks > 0 || MathF.Abs(e.Vel.Y) > 0.01f;
        float hopAmp = e.VisualKind is MobVisualKind.Slime or MobVisualKind.Rabbit ? 9.5f : (e.VisualKind is MobVisualKind.Golem or MobVisualKind.Treant ? 4.5f : 7.0f);
        float hop = (disableHop || MathF.Abs(e.Vel.X) <= 0.18f) ? 0f : MathF.Abs(sinT) * hopAmp;

        Texture2D? sheet = GetEnemySheet(e);
        int totalFrames = sheet != null ? Math.Max(2, (int)MathF.Round(sheet.GetWidth() / (float)Math.Max(1, sheet.GetHeight()))) : 2;
        int frameIdx;
        int hurtFrameIdx = Math.Max(1, totalFrames - 1);
        if (e.IsBoss)
        {
            bool bossAirborne = MathF.Abs(e.Vel.Y) > 0.35f || e.Pos.Y + e.Height < _world.GetSurfaceYBelow(cx, footY) - 4f;
            bool bossWalking = !frozen && MathF.Abs(e.Vel.X) > 0.25f && !bossAirborne;
            if (totalFrames >= 5)
            {
                // 5 帧重制 BOSS 图集 (0:待机, 1:地面迈步, 2:双手高举过顶蓄力前摇/腾空跃起, 3:双手砸地/释放与收招硬直, 4:专属受击后仰吃痛帧)
                frameIdx = (bossInWindup || (bossAirborne && e.Vel.Y < -0.5f))
                    ? 2
                    : ((bossInRelease || (bossAirborne && e.Vel.Y >= -0.5f)) ? 3 : (bossWalking && MathF.Sin(_simRenderSec * 9.5f + e.Id) > 0f ? 1 : 0));
            }
            else
            {
                // 4 帧法系/潜行 BOSS 图集 (0..2:待机/潜行蓄势/施法释放, 3:专属受击后仰吃痛帧)
                if (bossInWindup)
                {
                    frameIdx = e.BossKind switch
                    {
                        BossKind.BaDaLu => 2,
                        BossKind.ElementalLord => 2,
                        BossKind.RedEyeSnake => 2,
                        BossKind.DarkAssassin => 1,
                        _ => 1
                    };
                }
                else if (bossInRelease)
                {
                    frameIdx = 2;
                }
                else
                {
                    frameIdx = (bossWalking && MathF.Sin(_simRenderSec * 9.5f + e.Id) > 0f) ? 1 : 0;
                }
            }
        }
        else
        {
            bool isAttacking = mobInWindup || mobInFollowThrough;
            bool mobMoving = !frozen && MathF.Abs(e.Vel.X) > 0.20f;
            // 野怪图集尾帧 (totalFrames - 1) 为专属受击吃痛帧；常规动作仅使用前 totalFrames - 1 帧！
            if (totalFrames >= 4)
                frameIdx = mobInFollowThrough ? 2 : (mobInWindup ? 1 : ((mobMoving && MathF.Abs(sinT) > 0.35f) ? 1 : 0));
            else
                frameIdx = (!frozen && ((mobMoving && MathF.Abs(sinT) > 0.52f) || isAttacking)) ? 1 : 0;
        }

        float rawGroundY = _world.GetSurfaceYBelow(cx, footY);
        float groundShadowY = MathF.Min(rawGroundY, SimulationWorld.GroundY - 2f);
        float alt = MathF.Max(0f, rawGroundY - footY);
        float shScale = Math.Clamp(1f - alt / 220f, 0.45f, 1f);
        DrawPerspectiveEllipseFilled(new Vector2(cx, groundShadowY), e.Width * 0.52f * shScale, (e.IsBoss ? 7.5f : 4.2f) * shScale, new Color(0f, 0f, 0f, 0.28f * shScale));
        if (e.IsBoss && e.BossPhase >= 2)
        {
            float p2Loop = (_simRenderSec * 1.25f) % 1f;
            float p2Pulse = 0.72f + 0.28f * MathF.Sin(_simRenderSec * 9.0f);
            bool arcaneLord = e.BossKind == BossKind.ElementalLord;
            if (_texSoftRadialGlow != null)
            {
                Color p2Glow = arcaneLord ? new Color(0.46f, 0.72f, 1.0f, 0.32f * p2Pulse) : new Color(0.95f, 0.16f, 0.18f, 0.30f * p2Pulse);
                DrawVfxCentered(_texSoftRadialGlow, new Vector2(cx, groundShadowY - 2f), e.Width * 1.65f, 26f, false, p2Glow);
            }
            if (arcaneLord && _vfxGodStarBurst != null)
                DrawPixelfxFrame(_vfxGodStarBurst, 208, 150, 5, 2, 16, p2Loop, new Vector2(cx, groundShadowY), 0.76f, false, new Color(0.76f, 0.88f, 1.08f, 0.74f * p2Pulse), 0.50f, 0.84f);
            else if (_vfxGodDragonFlame != null)
                DrawPixelfxFrame(_vfxGodDragonFlame, 224, 128, 6, 15, 27, p2Loop, new Vector2(cx, groundShadowY + 2f), 0.72f, false, new Color(1f, 0.52f, 0.42f, 0.76f * p2Pulse), 0.50f, 0.82f);
        }
        if (e.IsBoss && e.BossBlinkWarnTicks > 0)
        {
            float bp = 1f - Math.Clamp(e.BossBlinkWarnTicks / MathF.Max(1f, e.BossBlinkWarnMaxTicks), 0f, 1f);
            float dstX = e.BossBlinkTargetX + e.Width * 0.5f;
            float dstSurfY = e.BossBlinkTargetY > 0f
                ? e.BossBlinkTargetY
                : _world.GetSurfaceYBelow(dstX, e.Pos.Y + e.Height);
            Vector2 dstGround = new(dstX, MathF.Min(dstSurfY, SimulationWorld.GroundY - 2f));
            if (_vfxBlink != null)
                DrawSpriteAnchoredBottom(_vfxBlink, dstGround, 58f * (1.12f - bp * 0.24f), 98f * (0.55f + bp * 0.45f), false, new Color(0.86f, 0.38f, 1f, 0.45f + bp * 0.42f));
            if (_vfxGodShadowRend != null)
                DrawPixelfxFrame(_vfxGodShadowRend, 128, 96, 4, 1, 7, bp, dstGround + new Vector2(0f, -18f), 0.96f, e.Facing < 0, new Color(1f, 0.72f, 1f, 0.65f + bp * 0.30f), 0.54f, 0.78f);
            if (_texSoftRadialGlow != null)
            {
                Vector2 srcBody = new(cx, footY - 34f);
                Vector2 dstBody = dstGround + new Vector2(0f, -34f);
                for (int wi = 1; wi <= 5; wi++)
                {
                    float u = wi / 6f;
                    Vector2 wpPos = srcBody.Lerp(dstBody, u) + new Vector2(0f, -MathF.Sin(u * MathF.PI) * 16f);
                    DrawVfxCentered(_texSoftRadialGlow, wpPos, 15f, 11f, false, new Color(0.78f, 0.26f, 0.95f, (0.24f + bp * 0.32f) * MathF.Sin(u * MathF.PI)));
                }
            }
        }

        // Boss Ground-Slam anticipation: trembling molten ground fractures & dust clouds matching 175px AOE radius & clamped to arena floor!
        if (e.IsBoss && e.BossSlamWarnTicks > 0)
        {
            float wp = Math.Clamp(1f - (e.BossSlamWarnTicks / MathF.Max(1f, e.BossSlamWarnMaxTicks)), 0f, 1f);
            bool whiteHot = wp >= 0.85f;
            Vector2 slamCenter = new(cx, groundShadowY);
            if (_texSoftRadialGlow != null)
            {
                Color heatCol = whiteHot ? new Color(1f, 0.92f, 0.62f, 0.46f) : new Color(0.96f, 0.28f, 0.10f, 0.20f + wp * 0.24f);
                DrawVfxCentered(_texSoftRadialGlow, slamCenter + new Vector2(0f, -4f), 348f, 36f, false, heatCol);
            }
            if (_vfxPfxQuake != null)
            {
                Color crackTint = whiteHot ? new Color(1.25f, 1.12f, 0.86f, 0.96f) : new Color(1.08f, 0.76f, 0.56f, 0.62f + wp * 0.34f);
                DrawPixelfxFrame(_vfxPfxQuake, 288, 104, 4, 2, 13, wp, slamCenter, 1.22f, false, crackTint, 0.50f, 0.95f, 0f, 0.92f);
            }
            var puffTex = _vfxPotWindPuff1 ?? _vfxPotWindPuff2;
            if (puffTex != null)
            {
                float puffSpread = 162f - wp * 44f;
                float puffAlpha = (0.36f + wp * 0.44f);
                DrawSpriteAnchoredBottom(puffTex, slamCenter + new Vector2(-puffSpread, 0f), 78f, 30f, false, new Color(1f, 0.86f, 0.68f, puffAlpha));
                DrawSpriteAnchoredBottom(puffTex, slamCenter + new Vector2(puffSpread, 0f), 78f, 30f, true, new Color(1f, 0.86f, 0.68f, puffAlpha));
            }
        }

        Color kindTint = e.BossEnrageTicks > 0 ? new Color(1.12f, 0.82f, 0.78f, 1f)
            : (hasBurn ? new Color(1.15f, 0.84f, 0.68f, 1f)
            : (hasSlow ? new Color(0.76f, 0.90f, 1.12f, 1f)
            : (hasStun ? new Color(1.12f, 1.06f, 0.74f, 1f) : Colors.White)));
        bool showEnemyHurtPose = !frozen && (e.IsBoss
            ? ((e.HurtRecoilTicks > 0 || e.HitstunTicks > 0) && (!bossInWindup && !bossInRelease || e.ArmorBreakTicks > 0))
            : (e.HurtRecoilTicks > 0 || e.HitstunTicks > 0));
        float flash01 = Math.Clamp(e.HitFlashTicks / 10f, 0f, 1f);
        float recoilMax = e.IsBoss ? (e.ArmorBreakTicks > 0 ? 22f : 14f) : 18f;
        float recoil01 = Math.Clamp(e.HurtRecoilTicks / recoilMax, 0f, 1f);
        float stun01 = Math.Clamp(e.HitstunTicks / 18f, 0f, 1f);
        float hurtCurve = MathF.Max(recoil01 * recoil01, MathF.Max(flash01 * flash01 * 0.65f, stun01 * 0.45f));
        int effHurtDir = e.HurtDir != 0 ? e.HurtDir : -e.Facing;
        float hurtShakeX = e.HitFlashTicks > 0 ? (MathF.Sin(e.HitFlashTicks * 2.8f) * flash01 * (e.IsBoss ? 4.8f : 5.8f)) : 0f;
        float recoilShiftX = effHurtDir * (e.IsBoss ? (e.ArmorBreakTicks > 0 ? 8.5f : 4.5f) : 7.5f) * hurtCurve;
        float attackPoseLungeX = 0f;
        if (!e.IsBoss && !showEnemyHurtPose)
        {
            if (e.MobAttackWindupTicks > 0)
            {
                float wp = 1f - Math.Clamp(e.MobAttackWindupTicks / MathF.Max(1f, e.MobAttackWindupMaxTicks), 0f, 1f);
                attackPoseLungeX = -e.Facing * 3.5f * MathF.Sin(wp * MathF.PI * 0.85f);
            }
            else if (e.MobRangedWindupTicks > 0)
            {
                float rwp = 1f - Math.Clamp(e.MobRangedWindupTicks / MathF.Max(1f, e.MobRangedWindupMaxTicks), 0f, 1f);
                attackPoseLungeX = -e.Facing * 3.0f * rwp;
            }
            else if (e.MobPostAttackHoldTicks > 0)
            {
                float hp = Math.Clamp(e.MobPostAttackHoldTicks / 10f, 0f, 1f);
                attackPoseLungeX = e.Facing * 5.2f * hp;
            }
        }
        else if (e.IsBoss && e.BossKind == BossKind.DarkAssassin && e.BossPostCastHoldTicks > 0 && !bossInWindup)
        {
            attackPoseLungeX = e.Facing * 6.5f * Math.Clamp(e.BossPostCastHoldTicks / 18f, 0f, 1f);
        }
        float enemyTiltRad = !frozen
            ? (effHurtDir * (e.IsBoss
                ? ((bossInWindup || bossInRelease) ? 0.068f : (e.ArmorBreakTicks > 0 ? 0.20f : 0.115f))
                : 0.24f) * hurtCurve)
            : 0f;

        // 仅在受击前 2 帧短促高光爆闪，随后立即恢复清晰原色；暗影刺客闪现蓄势末段融入暗影半透明残影过渡！
        float blinkFadeAlpha = 1f;
        if (e.IsBoss && e.BossBlinkWarnTicks > 0)
        {
            float bProg = 1f - Math.Clamp(e.BossBlinkWarnTicks / MathF.Max(1f, e.BossBlinkWarnMaxTicks), 0f, 1f);
            if (bProg > 0.65f) blinkFadeAlpha = Math.Clamp(1f - ((bProg - 0.65f) / 0.35f) * 0.58f, 0.42f, 1f);
        }
        Color mod = e.HitFlashTicks > 8
            ? new Color(1.92f, 1.82f, 1.70f, blinkFadeAlpha)
            : (e.HitFlashTicks > 5
                ? new Color(1.22f, 1.08f, 1.04f, blinkFadeAlpha)
                : (frozen ? new Color(0.55f, 0.92f, 1.0f, blinkFadeAlpha)
                    : (e.IsBoss && e.BossPhase >= 2
                        ? (e.BossKind == BossKind.ElementalLord ? new Color(0.92f, 0.96f, 1.12f, blinkFadeAlpha) : new Color(1.0f, 0.80f, 0.75f, blinkFadeAlpha))
                        : new Color(kindTint.R, kindTint.G, kindTint.B, blinkFadeAlpha))));
        float windupTremorX = (bossInWindup || mobInWindup) ? (MathF.Sin(_simRenderSec * 42f + e.Id) * (e.IsBoss ? 1.4f : 0.9f)) : 0f;
        float drawSize = e.IsBoss ? 106f : (e.VisualKind == MobVisualKind.Slime ? 44f : 54f);
        float squashW = 1f, squashH = 1f;
        if (!e.IsBoss && recoil01 > 0.01f)
        {
            if (recoil01 > 0.68f)
            {
                float sq = (recoil01 - 0.68f) / 0.32f;
                squashW = 1f + 0.15f * sq;
                squashH = 1f - 0.12f * sq;
            }
            else if (recoil01 > 0.28f)
            {
                float rb = MathF.Sin(((recoil01 - 0.28f) / 0.40f) * MathF.PI);
                squashW = 1f - 0.07f * rb;
                squashH = 1f + 0.08f * rb;
            }
        }
        else if (!e.IsBoss && mobInWindup)
        {
            squashW = 1.06f;
            squashH = 0.94f;
        }
        else if (!e.IsBoss && mobInFollowThrough)
        {
            float fp = Math.Clamp(e.MobPostAttackHoldTicks / 10f, 0f, 1f);
            squashW = 1f + 0.07f * fp;
            squashH = 1f - 0.05f * fp;
        }
        else if (e.IsBoss && e.BossBlinkWarnTicks > 0)
        {
            float bp = 1f - Math.Clamp(e.BossBlinkWarnTicks / MathF.Max(1f, e.BossBlinkWarnMaxTicks), 0f, 1f);
            squashW = 1f + 0.07f * bp;
            squashH = 1f - 0.08f * bp;
        }
        else if (e.IsBoss && (e.BossKind == BossKind.MonkeyKing || e.BossKind == BossKind.StrongRabbit) && MathF.Abs(e.Vel.Y) > 1.2f)
        {
            float airStretch = Math.Clamp(MathF.Abs(e.Vel.Y) / 11f, 0f, 0.08f);
            squashW = 1f - airStretch * 0.7f;
            squashH = 1f + airStretch;
        }
        else if (e.IsBoss && recoil01 > 0.55f && !bossInWindup && !bossInRelease)
        {
            float bsq = (recoil01 - 0.55f) / 0.45f;
            squashW = 1f + 0.06f * bsq;
            squashH = 1f - 0.045f * bsq;
        }
        float drawW = drawSize * squashW;
        float drawH = drawSize * squashH;
        if (e.IsBoss && e.BossCastWindupTicks > 0 && _texSoftRadialGlow != null)
        {
            float cw = 1f - Math.Clamp(e.BossCastWindupTicks / MathF.Max(1f, e.BossCastWindupMaxTicks), 0f, 1f);
            Color cGlow = e.BossKind switch
            {
                BossKind.MushroomKing => new Color(1f, 0.34f, 0.58f, 0.24f + cw * 0.30f),
                BossKind.StrongRabbit => new Color(1f, 0.64f, 0.20f, 0.24f + cw * 0.30f),
                BossKind.BaDaLu => new Color(1f, 0.92f, 0.42f, 0.24f + cw * 0.30f),
                BossKind.RedEyeSnake => new Color(0.32f, 0.96f, 0.42f, 0.24f + cw * 0.30f),
                BossKind.DarkAssassin or BossKind.TreantKing => new Color(0.82f, 0.36f, 1f, 0.24f + cw * 0.30f),
                BossKind.ElementalLord => new Color(0.45f, 0.86f, 1f, 0.26f + cw * 0.32f),
                _ => new Color(1f, 0.56f, 0.22f, 0.24f + cw * 0.30f)
            };
            Vector2 chargePos = new(cx + e.Facing * 18f, footY - (e.BossKind is BossKind.StoneGolem or BossKind.TreantKing ? 86f : 58f));
            DrawVfxCentered(_texSoftRadialGlow, chargePos, 36f + cw * 26f, 36f + cw * 26f, false, cGlow);
        }
        else if (!e.IsBoss && e.MobRangedWindupTicks > 0 && _texSoftRadialGlow != null)
        {
            float mw = 1f - Math.Clamp(e.MobRangedWindupTicks / MathF.Max(1f, e.MobRangedWindupMaxTicks), 0f, 1f);
            bool isElem = e.VisualKind == MobVisualKind.Elemental;
            Color mCol = isElem ? new Color(1f, 0.52f, 0.28f, 0.22f + mw * 0.34f) : new Color(1f, 0.34f, 0.62f, 0.22f + mw * 0.34f);
            Vector2 mPos = new(cx + e.Facing * (isElem ? 18f : 15f), footY - (isElem ? 31f : 26f));
            DrawVfxCentered(_texSoftRadialGlow, mPos, 20f + mw * 16f, 20f + mw * 16f, false, mCol);
        }
        if (sheet != null)
        {
            int renderFrame = showEnemyHurtPose ? hurtFrameIdx : frameIdx;
            DrawSpriteFrameAnchoredBottom(sheet, renderFrame, totalFrames, new Vector2(cx + hurtShakeX + recoilShiftX + windupTremorX + attackPoseLungeX, footY - hop + 2f), drawW, drawH, e.Facing > 0, mod, enemyTiltRad);
        }
        // 野怪与 BOSS 受击飞汗/冲击星与破防眩晕星环反馈
        if (!frozen && e.HurtRecoilTicks > 0 && _vfxPetHurtEmoteSheet != null)
        {
            float hpProg = 1f - recoil01;
            if (hpProg < 0.78f)
            {
                float emA = hpProg < 0.52f ? 0.92f : ((0.78f - hpProg) / 0.26f * 0.92f);
                float emSc = (e.IsBoss ? 1.05f : 0.82f) * (0.76f + MathF.Sin((hpProg / 0.78f) * MathF.PI) * 0.30f);
                Vector2 emAnchor = new(cx + recoilShiftX + effHurtDir * (drawW * 0.28f + hpProg * 11f), footY - drawH * 0.82f - MathF.Sin((hpProg / 0.78f) * MathF.PI) * 6f);
                DrawSpriteFrameAnchoredBottom(_vfxPetHurtEmoteSheet, e.IsBoss ? 1 : 3, 4, emAnchor, 21f * emSc, 21f * emSc, effHurtDir < 0, new Color(1f, 1f, 1f, emA));
            }
        }
        if ((hasStun || (e.IsBoss && e.ArmorBreakTicks > 0)) && _vfxPfxStunStars != null)
        {
            float stLoop = ((_simRenderSec * 1.45f) + e.Id * 0.19f) % 1f;
            DrawPixelfxFrame(_vfxPfxStunStars, 60, 64, 8, 0, 59, stLoop, new Vector2(cx, footY - drawH * 0.94f), e.IsBoss ? 1.25f : 0.86f, false, new Color(1f, 1f, 1f, 0.95f), 0.50f, 0.28f);
        }
        if (e.HasAnyBurn && _texSoftRadialGlow != null)
        {
            int bStacks = Math.Max(1, e.GetTigerBurnStacks());
            float bSec = _simRenderSec;
            DrawVfxCentered(_texSoftRadialGlow, new Vector2(cx, footY - drawH * 0.42f), drawW * 0.82f, drawH * 0.72f, false, new Color(1f, 0.38f, 0.12f, 0.12f + bStacks * 0.04f));
            int flameCnt = Math.Clamp(bStacks, 1, 3);
            for (int bi = 0; bi < flameCnt; bi++)
            {
                float ph = (bSec * (0.95f + bi * 0.18f) + bi * 0.37f + (e.Id % 7) * 0.13f) % 1f;
                float ox = MathF.Sin(bSec * 3.4f + bi * 2.2f + e.Id) * (drawW * 0.28f);
                float oy = footY - 8f - ph * (drawH * 0.78f);
                float fa = MathF.Sin(ph * MathF.PI) * (0.52f + bStacks * 0.10f);
                DrawVfxCentered(_texSoftRadialGlow, new Vector2(cx + ox, oy), 11f + bStacks * 1.5f, 14f + bStacks * 1.8f, false, new Color(1f, 0.42f, 0.10f, fa * 0.72f));
                DrawVfxCentered(_texSoftRadialGlow, new Vector2(cx + ox, oy - 1.5f), 5.5f, 7.5f, false, new Color(1f, 0.90f, 0.38f, fa * 0.88f));
            }
        }
        if (e.BossChannelTicks > 0)
        {
            float cp = 1f - Math.Clamp(e.BossChannelTicks / MathF.Max(1f, e.BossChannelMaxTicks), 0f, 1f);
            float swirl = 0.90f + 0.14f * MathF.Sin((_world.CurrentTick / 60f) * 10f);
            float chanGroundY = MathF.Min(footY, SimulationWorld.GroundY - 2f);
            if (_vfxPetWaterLotus != null)
                DrawSpriteAnchoredBottom(_vfxPetWaterLotus, new Vector2(cx, chanGroundY + 1f), 96f * swirl, 46f * swirl, false, new Color(0.72f, 1f, 0.82f, 0.55f + cp * 0.35f));
            if (_vfxPetWaterSprout != null)
                DrawVfxCentered(_vfxPetWaterSprout, new Vector2(cx, chanGroundY - 46f - cp * 10f), 74f * swirl, 70f * swirl, ((_world.CurrentTick / 8) % 2) == 1, new Color(0.84f, 1f, 0.86f, 0.52f + cp * 0.40f));
            Rect2 castBg = new(cx - 46f, footY - drawH - 18f, 92f, 11f);
            DrawNineSliceTexture(_texUiDarkWoodPlaque, castBg.Grow(1.5f), 28f, 5f);
            Color castFill = cp > 0.72f ? new Color("#ef4444") : new Color("#f59e0b");
            DrawGlossyBar(castBg.Grow(-1.5f), cp, cp, new Color("#1c0e09"), castFill);
        }
        if (e.ArmorBreakTicks > 0)
        {
            float abSec = _simRenderSec;
            float abPulse = 0.72f + 0.28f * MathF.Sin(abSec * 10f);
            if (_vfxPfxQuake != null)
                DrawPixelfxFrame(_vfxPfxQuake, 288, 104, 4, 14, 20, (abSec * 0.8f) % 1f, new Vector2(cx, MathF.Min(footY, SimulationWorld.GroundY - 2f)), 0.52f, false, new Color(1.15f, 0.96f, 0.42f, 0.82f * abPulse), 0.50f, 0.95f);
            for (int si = 0; si < 2; si++)
            {
                float sa = abSec * 4.5f + si * MathF.PI;
                Vector2 spPos = new(cx + MathF.Cos(sa) * 24f, footY - drawH - 4f + MathF.Sin(sa) * 6f);
                DrawFlashStar4(spPos, 8f, 2.4f, new Color("#f59e0b"), new Color("#fef9c3"), sa);
            }
            DrawStringShadow(new Vector2(cx - 46f, footY - drawH - 22f), $"破防虚弱 {e.ArmorBreakTicks / 60f:0.0}s", 11, new Color("#fde047"), HorizontalAlignment.Center, 92f);
        }
        // Hand-painted & PixelFX hurt-reaction impact spark on staggered monster (zero raw DrawLine sticks!)
        if (e.HitFlashTicks > 0)
        {
            float hp01 = Math.Clamp(1f - e.HitFlashTicks / 10f, 0f, 1f);
            float hy = footY - drawH * 0.62f - hop;
            float hx = cx + hurtShakeX + recoilShiftX + (e.Facing > 0 ? -drawW * 0.28f : drawW * 0.28f);
            bool flipImp = e.Facing > 0;
            if (_vfxPfxHitSpark != null)
                DrawPixelfxFrame(_vfxPfxHitSpark, 136, 80, 2, 0, 3, hp01, new Vector2(hx, hy), e.IsBoss ? 0.82f : 0.62f, flipImp, new Color(1f, 0.96f, 0.82f, 0.92f), 0.32f, 0.60f);
            else if (_vfxHitImpact != null)
                DrawVfxCentered(_vfxHitImpact, new Vector2(hx, hy), e.IsBoss ? 44f : 32f, e.IsBoss ? 44f : 32f, flipImp, new Color(1f, 0.96f, 0.85f, 0.86f * (1f - hp01 * 0.5f)));
        }

        if (!e.IsBoss)
        {
            float bw = 54f, bh = 9f;
            float bx = cx - bw * 0.5f, by = footY - drawH - 11f - hop;
            float ratio = Math.Clamp(e.Hp / MathF.Max(1f, e.MaxHp), 0f, 1f);
            Rect2 barR = new Rect2(bx, by, bw, bh);
            DrawNineSliceTexture(_texUiDarkWoodPlaque, barR.Grow(1.5f), 24f, 4f, new Color(1f, 1f, 1f, 0.94f));
            DrawGlossyBar(barR.Grow(-1.5f), ratio, ratio, new Color("#1c0d08"), new Color("#dc2626"));
        }
    }

    private void DrawSpiritSprite(SpiritInstance sp)
    {
        Vector2 pos = GetInterpVec(_prevPetPos, sp.Id, sp.Pos);
        float tSec = _simRenderSec;
        int evoForm = sp.EvolutionForm;
        var tex = GetPetFormTexture(sp);
        bool canFly = PetCatalog.CanFly(sp.LineId);
        Color elemCol = sp.LineId == "frost_dragon"
            ? new Color("#7dd3fc")
            : (sp.LineId == "flame_tiger"
                ? new Color("#fb923c")
                : (sp.IsHealer ? new Color("#38bdf8") : (sp.LineId == "stone_golem" ? new Color("#fb923c") : new Color("#c084fc"))));

        // 1. DOWNED PET SPIRIT RESTING STATE (4.0s auto-revive when InfinitePetRevive is on, otherwise rests until resurrected)
        if (sp.DownedTicks > 0)
        {
            float bob = MathF.Sin(tSec * 5.2f) * 3.5f;
            Vector2 cPos = pos + new Vector2(0f, bob);
            float maxRev = 240f;
            bool infiniteOn = _world.InfinitePetRevive && sp.DownedTicks <= 240;
            float prog = infiniteOn ? (1f - Math.Clamp(sp.DownedTicks / maxRev, 0f, 1f)) : 0f;

            if (_texSoftRadialGlow != null)
                DrawVfxCentered(_texSoftRadialGlow, cPos, 42f, 42f, false, new Color(1f, 0.92f, 0.65f, 0.30f));
            float downSurfY = _world.GetSurfaceYBelow(pos.X, pos.Y + 18f);
            float downSz = evoForm switch { 1 => 28f, 2 => 35f, 3 => 42f, _ => 48f };
            float downFootY = MathF.Min(cPos.Y + downSz * 0.45f, downSurfY);
            if (_vfxPetWaterLotus != null)
                DrawSpriteAnchoredBottom(_vfxPetWaterLotus, new Vector2(cPos.X, downFootY + 3f), (downSz + 6f) + prog * 10f, (downSz * 0.52f) + prog * 5f, false, new Color(1f, 0.94f, 0.70f, infiniteOn ? (0.42f + prog * 0.32f) : 0.25f));

            if (tex != null)
                DrawSpriteAnchoredBottom(tex, new Vector2(cPos.X, downFootY), downSz, downSz, sp.Facing < 0, new Color(1f, 0.96f, 0.84f, 0.45f));

            string tag = infiniteOn ? $"复活 {sp.DownedTicks / 60f:0.0}s" : (sp.DownedTicks >= 9999 ? "随主阵亡" : "休眠");
            DrawStringShadow(new Vector2(cPos.X - 36f, downFootY - downSz - 4f), tag, 10, infiniteOn ? new Color("#fef08a") : new Color("#cbd5e1"), HorizontalAlignment.Center, 72f);
            return;
        }

        // 2. ALIVE PET — Walk/Hop Stride, Attack Lunge/Cast, Coin-Absorb Intake Bounce, Hit Recoil
        float revScale = 1f;
        if (sp.ReviveFlashTicks > 0)
        {
            float rf = sp.ReviveFlashTicks / 45f;
            revScale = 1f + MathF.Sin(rf * MathF.PI) * 0.24f;
            if (_texSoftRadialGlow != null)
                DrawVfxCentered(_texSoftRadialGlow, pos, 44f * revScale, 44f * revScale, false, new Color(1f, 0.92f, 0.55f, rf * 0.42f));
        }

        float moveSpd = MathF.Abs(sp.Vel.X);
        bool prevMov = _petMovingState.GetValueOrDefault(sp.Id, false);
        bool isMoving = prevMov ? (moveSpd > 0.20f) : (moveSpd > 0.48f);
        _petMovingState[sp.Id] = isMoving;
        float hopOffsetY = 0f;
        float stretchX = 1f;
        float stretchY = 1f;
        float actionOffsetX = 0f;
        float actionOffsetY = 0f;
        float petTiltRad = 0f;
        int animSheetFrame = -1;
        int animTotalFrames = sp.LineId == "flame_tiger" ? 9 : 7;
        int formIdx0 = Math.Clamp(evoForm - 1, 0, 3);
        Texture2D? animSheetTex = sp.LineId == "frost_dragon" ? _texSpiritDragonSheets[formIdx0]
            : (sp.LineId == "flame_tiger" ? _texSpiritTigerSheets[formIdx0] : null);
        if (sp.HurtRecoilTicks > 0 && animSheetTex == null)
        {
            tex = sp.LineId == "stone_golem" ? (_texSpiritStoneHurtForms[formIdx0] ?? tex)
                : ((sp.IsHealer || sp.LineId == "water_fairy") ? (_texSpiritWaterHurtForms[formIdx0] ?? tex)
                : (_texSpiritMoonHurtForms[formIdx0] ?? tex));
        }

        // Locomotion motion:
        // - Ice Dragon (canFly == true): steady zero-jitter torso glide with calm 4-step wingbeat (0:Up -> 1:Mid -> 2:Down -> 1:Mid, 3:Open-Jaw Breath!)
        // - Flame Tiger (8-frame sheet):
        //     0 = Calm Pause/Sit ("停一停")
        //     1 -> 2 -> 3 -> 4 = Grounded 4-Step Scissor Walk ("走一走": Wide Stride -> High Curled Paw -> Belly Cross-Under -> Forward Step)
        //     5 -> 1 -> 6 -> 3 = Full Predator Bounding Gallop ("遇敌狂奔": Coiled Belly Tuck -> Landing Reach -> Full Extended Leap -> Cross Pushoff)
        //     7 = Mid-Air Open-Jaw Claw Pounce ("近身飞扑攻击")
        if (canFly)
        {
            if (sp.ActionAnimTicks > 0 && sp.ActionAnimKind is 40 or 41 or 42 or 43 or 44)
            {
                // 前中段保持双翼后张、龙口大张喷吐技能 (Frame 5)；最后 8 ticks 闭口收翼原地悬停收招 (Frame 2)，收招完才允许飞走！
                int recoverHold = sp.ActionAnimKind == 40 ? 4 : 8;
                animSheetFrame = sp.ActionAnimTicks > recoverHold ? 5 : 2;
                hopOffsetY = 0f;
                petTiltRad = 0f;
            }
            else
            {
                // 10-slot progressive wingbeat across 5 distinct angles (0:+50° -> 1:+24° -> 2:0° -> 3:-30° -> 4:-58° -> 3 -> 2 -> 1)
                int step10 = ((int)MathF.Floor(sp.WalkPhase) % 10 + 10) % 10;
                animSheetFrame = step10 switch
                {
                    0 or 1 => 0,
                    2 => 1,
                    3 => 2,
                    4 => 3,
                    5 or 6 => 4,
                    7 => 3,
                    8 => 2,
                    _ => 1
                };
                hopOffsetY = 0f;
                petTiltRad = sp.Facing * Math.Clamp(sp.Vel.X * sp.Facing * 0.010f, -0.03f, 0.065f);
            }
        }
        else if (sp.LineId == "stone_golem")
        {
            float stride = MathF.Abs(MathF.Sin(sp.WalkPhase));
            hopOffsetY = isMoving ? (-stride * 7.5f) : 0f;
            if (isMoving) { stretchX = 1f + (1f - stride) * 0.08f; stretchY = 1f - (1f - stride) * 0.07f; }
            else { float br = MathF.Sin(sp.WalkPhase) * 0.02f; stretchX = 1f - br; stretchY = 1f + br; }
        }
        else if (sp.LineId == "flame_tiger")
        {
            bool tigerSprinting = sp.TigerGaitMode == 2 && moveSpd > 1.4f;
            if (sp.ActionAnimTicks > 0 && sp.ActionAnimKind is 50 or 51 or 52 or 53 or 54)
            {
                animSheetFrame = sp.ActionAnimTicks > 6 ? 7 : 0; // Pounce/Roar -> brief planted recovery hold before moving!
            }
            else if (tigerSprinting)
            {
                int step4 = ((int)MathF.Floor(sp.WalkPhase) % 4 + 4) % 4;
                animSheetFrame = step4 switch { 0 => 5, 1 => 1, 2 => 6, _ => 3 };
                float boundArc = MathF.Max(0f, MathF.Sin(sp.WalkPhase * MathF.PI * 0.5f));
                hopOffsetY = -boundArc * 2.4f;
                petTiltRad = sp.Facing * 0.025f;
            }
            else if (moveSpd > 0.18f)
            {
                // 走一走：真实四足交替迈步 (1:前后迈开 -> 2:抬爪屈膝 -> 3:腹下交叉换腿 -> 4:迈爪前踏)
                int walkStep4 = ((int)MathF.Floor(sp.WalkPhase) % 4 + 4) % 4;
                animSheetFrame = 1 + walkStep4;
                hopOffsetY = 0f;
            }
            else
            {
                // 停一停：原地驻足/乖巧坐姿小憩 (Frame 0)
                animSheetFrame = 0;
                hopOffsetY = 0f;
                float br = MathF.Sin(sp.WalkPhase) * 0.010f;
                stretchX = 1f - br; stretchY = 1f + br;
            }
        }
        else
        {
            hopOffsetY = -4.5f + MathF.Sin(sp.WalkPhase) * (isMoving ? 3.4f : 2.2f);
            if (isMoving) { stretchX = 1.05f; stretchY = 0.96f; }
        }

        // 1) Compute action pose offsets & squash/stretch first so drawn body center (auraCenter) is exact across Forms 1..4
        if (sp.ActionAnimTicks > 0)
        {
            int ak = sp.ActionAnimKind;
            if (ak == 10)
            {
                float jab = MathF.Sin(Math.Clamp(1f - sp.ActionAnimTicks / 14f, 0f, 1f) * MathF.PI);
                actionOffsetX = sp.Facing * (12f * jab);
                stretchX = 1f + 0.12f * jab; stretchY = 1f - 0.08f * jab;
            }
            else if (ak == 20)
            {
                float puff = MathF.Sin(Math.Clamp(1f - sp.ActionAnimTicks / 13f, 0f, 1f) * MathF.PI);
                actionOffsetX = sp.Facing * (4.5f * puff);
                stretchX = 1f + 0.10f * puff; stretchY = 1f - 0.08f * puff;
            }
            else if (ak == 30)
            {
                float hop = MathF.Sin(Math.Clamp(1f - sp.ActionAnimTicks / 14f, 0f, 1f) * MathF.PI);
                actionOffsetY = -6f * hop;
                stretchX = 1f + 0.08f * hop; stretchY = 1f - 0.06f * hop;
            }
            else if (ak == 40)
            {
                // 原地悬停轻吐冰牙：仅在发弹瞬间极轻微后坐 1.5px，身体定身不漂移
                float pNorm = Math.Clamp(1f - sp.ActionAnimTicks / 18f, 0f, 1f);
                actionOffsetX = pNorm < 0.35f ? (-sp.Facing * 1.6f * MathF.Sin((pNorm / 0.35f) * MathF.PI)) : 0f;
                actionOffsetY = 0f;
            }
            else if (ak == 11)
            {
                float lunge = MathF.Sin((1f - sp.ActionAnimTicks / 18f) * MathF.PI);
                actionOffsetX = sp.Facing * (18f * lunge);
                actionOffsetY = -5f * lunge;
                stretchX = 1f + 0.16f * lunge; stretchY = 1f - 0.16f * lunge;
            }
            else if (ak == 12)
            {
                float hit = MathF.Abs(MathF.Sin((1f - sp.ActionAnimTicks / 22f) * MathF.PI * 2f));
                actionOffsetX = sp.Facing * (10f + 7f * hit);
                actionOffsetY = -3f * hit;
                stretchX = 1f + 0.14f * hit; stretchY = 1f - 0.08f * hit;
            }
            else if (ak == 13 || ak == 1)
            {
                float pNorm = 1f - sp.ActionAnimTicks / 24f;
                if (pNorm < 0.28f) { float w = pNorm / 0.28f; actionOffsetX = -sp.Facing * 9f * w; stretchX = 0.88f; stretchY = 1.14f; }
                else if (pNorm < 0.70f)
                {
                    float l = MathF.Sin(((pNorm - 0.28f) / 0.42f) * MathF.PI);
                    actionOffsetX = sp.Facing * (19f * l); actionOffsetY = -5f * l;
                    stretchX = 1f + 0.22f * l; stretchY = 1f - 0.12f * l;
                }
                else { float r = (1f - pNorm) / 0.30f; actionOffsetX = sp.Facing * 5f * r; }
            }
            else if (ak == 14)
            {
                float pNorm = 1f - sp.ActionAnimTicks / 28f;
                if (pNorm < 0.34f)
                {
                    float u = MathF.Sin((pNorm / 0.34f) * MathF.PI * 0.5f);
                    actionOffsetY = -25f * u; actionOffsetX = sp.Facing * 9f * u;
                    stretchX = 0.90f; stretchY = 1.16f;
                }
                else if (pNorm < 0.464f)
                {
                    float slamT = (pNorm - 0.34f) / 0.124f;
                    actionOffsetY = -25f * (1f - slamT * slamT);
                    actionOffsetX = sp.Facing * (9f + 5f * slamT);
                    stretchX = 0.94f + 0.24f * slamT; stretchY = 1.12f - 0.28f * slamT;
                }
                else
                {
                    float rec = (pNorm - 0.464f) / 0.536f;
                    actionOffsetY = 0f;
                    actionOffsetX = sp.Facing * 14f * (1f - rec * 0.55f);
                    float sq = MathF.Max(0f, 1f - rec / 0.55f);
                    stretchX = 1.0f + 0.24f * sq * sq; stretchY = 1.0f - 0.20f * sq * sq;
                }
            }
            else if (ak == 21)
            {
                float puff = MathF.Sin((1f - sp.ActionAnimTicks / 16f) * MathF.PI);
                actionOffsetX = sp.Facing * (4f * puff);
                stretchX = 1f + 0.14f * puff; stretchY = 1f - 0.10f * puff;
            }
            else if (ak == 22 || ak == 2)
            {
                float pulseCast = MathF.Sin((1f - sp.ActionAnimTicks / 18f) * MathF.PI);
                actionOffsetX = -sp.Facing * (5f * pulseCast); actionOffsetY = -5f * pulseCast;
                stretchX = 1f - 0.08f * pulseCast; stretchY = 1f + 0.12f * pulseCast;
            }
            else if (ak == 23)
            {
                float pNorm = 1f - sp.ActionAnimTicks / 22f;
                float lift = MathF.Sin(pNorm * MathF.PI);
                actionOffsetY = -12f * lift;
                stretchX = 1f + 0.12f * MathF.Cos(pNorm * MathF.PI * 2f); stretchY = 1f + 0.08f * lift;
            }
            else if (ak == 24)
            {
                float ascend = MathF.Sin((1f - sp.ActionAnimTicks / 26f) * MathF.PI);
                actionOffsetY = -16f * ascend;
                stretchX = 1f + 0.14f * ascend; stretchY = 1f + 0.08f * ascend;
            }
            else if (ak == 31)
            {
                float hop = MathF.Sin((1f - sp.ActionAnimTicks / 20f) * MathF.PI);
                actionOffsetY = -10f * hop;
                stretchX = 1f - 0.08f * hop; stretchY = 1f + 0.14f * hop;
            }
            else if (ak == 32 || ak == 3)
            {
                float hop = MathF.Sin((1f - sp.ActionAnimTicks / 26f) * MathF.PI);
                actionOffsetY = -12f * hop; stretchX = 1f - 0.06f * hop; stretchY = 1f + 0.10f * hop;
            }
            else if (ak == 33)
            {
                actionOffsetY = -14f * MathF.Sin((1f - sp.ActionAnimTicks / 26f) * MathF.PI);
            }
            else if (ak == 34)
            {
                actionOffsetY = -12f * MathF.Sin((1f - sp.ActionAnimTicks / 32f) * MathF.PI);
            }
            else if (ak is 41 or 42 or 43 or 44)
            {
                // 冰龙主动技原地悬停施法：零纵向脱离（确保龙口 100% 咬合龙息喷口不漂移），仅起手瞬间有 2px 吐息反冲顿感！
                float tot = ak == 44 ? 44f : (ak == 43 ? 34f : 32f);
                float pNorm = Math.Clamp(1f - sp.ActionAnimTicks / tot, 0f, 1f);
                actionOffsetX = pNorm < 0.22f ? (-sp.Facing * 2.2f * MathF.Sin((pNorm / 0.22f) * MathF.PI)) : 0f;
                actionOffsetY = 0f;
            }
            else if (ak == 50) // 赤焰华虎 3s普攻【烈焰撕咬】
            {
                float pounce = MathF.Sin(Math.Clamp(1f - sp.ActionAnimTicks / 14f, 0f, 1f) * MathF.PI);
                actionOffsetX = sp.Facing * (11f * pounce);
                actionOffsetY = -4f * pounce;
                stretchX = 1f + 0.13f * pounce; stretchY = 1f - 0.07f * pounce;
            }
            else if (ak == 51) // 1阶 豆豆虎：《火爪飞扑》
            {
                float leap = MathF.Sin(Math.Clamp(1f - sp.ActionAnimTicks / 18f, 0f, 1f) * MathF.PI);
                actionOffsetX = sp.Facing * (16f * leap);
                actionOffsetY = -10f * leap;
                stretchX = 1f + 0.15f * leap; stretchY = 1f - 0.08f * leap;
            }
            else if (ak == 52) // 2阶 烈焰战虎：《炎轮冲锋》
            {
                float rush = MathF.Sin(Math.Clamp(1f - sp.ActionAnimTicks / 22f, 0f, 1f) * MathF.PI);
                actionOffsetX = sp.Facing * (14f * rush);
                actionOffsetY = -5f * rush;
                stretchX = 1f + 0.16f * rush; stretchY = 1f - 0.10f * rush;
            }
            else if (ak is 53 or 54) // 3阶《爆炎虎啸破》/ 4阶《焚天虎皇破》：四足稳扎地面咆哮，放完收招后才可移动！
            {
                float tot = ak == 54 ? 42f : 34f;
                float pNorm = Math.Clamp(1f - sp.ActionAnimTicks / tot, 0f, 1f);
                actionOffsetX = pNorm < 0.25f ? (sp.Facing * 3.0f * MathF.Sin((pNorm / 0.25f) * MathF.PI)) : 0f;
                actionOffsetY = 0f;
            }
        }

        float absorbAp = 0f;
        if (sp.IsAbsorbingLoot || sp.AbsorbPulseTicks > 0)
        {
            absorbAp = sp.AbsorbPulseTicks > 0 ? MathF.Sin((sp.AbsorbPulseTicks / 14f) * MathF.PI) : 0.35f;
            stretchX *= 1f + absorbAp * 0.12f;
            stretchY *= 1f - absorbAp * 0.08f;
        }

        float hurtNorm = Math.Clamp(sp.HurtRecoilTicks / 28f, 0f, 1f);
        if (sp.HurtRecoilTicks > 0)
        {
            if (sp.LineId == "frost_dragon") animSheetFrame = 6;
            else if (sp.LineId == "flame_tiger") animSheetFrame = 8;
            float hurtCurve = hurtNorm * hurtNorm;
            petTiltRad = sp.HurtDir * (0.24f * hurtCurve);
            if (hurtNorm > 0.72f)
            {
                float sq = (hurtNorm - 0.72f) / 0.28f;
                stretchX *= 1f + 0.14f * sq;
                stretchY *= 1f - 0.12f * sq;
            }
            else if (hurtNorm > 0.32f)
            {
                float rb = MathF.Sin(((hurtNorm - 0.32f) / 0.40f) * MathF.PI);
                stretchX *= 1f - 0.06f * rb;
                stretchY *= 1f + 0.08f * rb;
            }
        }
        float jitterX = sp.HitFlashTicks > 0 ? (MathF.Sin(sp.HitFlashTicks * 2.7f) * (sp.HitFlashTicks / 12f) * 3.8f) : 0f;
        Vector2 drawPos = pos + new Vector2(jitterX + actionOffsetX, hopOffsetY + actionOffsetY);
        // Capped so even Form-4 Ultimate pets stay compact (at most matching the hero's ~56px stature, never blocking player sightlines!)
        float petBaseSz = evoForm switch
        {
            1 => 32f,
            2 => 40f,
            3 => 48f,
            _ => (sp.LineId == "stone_golem" || sp.LineId == "purple_moon") ? 58f : 56f
        };
        float szW = petBaseSz * revScale * stretchX;
        float szH = petBaseSz * revScale * stretchY;
        float surfBelowY = _world.GetSurfaceYBelow(pos.X, pos.Y + 18f);
        float pawPadShift = sp.LineId == "flame_tiger" ? (szH * (4.2f / 160f)) : 0f;
        float petBottomY = canFly
            ? MathF.Min(drawPos.Y + szH * 0.46f, surfBelowY)
            : (MathF.Min(pos.Y + 18f + hopOffsetY + actionOffsetY, surfBelowY) + pawPadShift);
        Vector2 auraCenter = new(drawPos.X, petBottomY - szH * 0.48f);

        float altitude = MathF.Max(0f, surfBelowY - (petBottomY - pawPadShift));
        float shadowScale = canFly
            ? Math.Clamp(1f - altitude / 230f, 0.42f, 1.0f)
            : Math.Clamp(1f - altitude / 95f, 0.68f, 1.05f);
        float shadowCentX = (sp.LineId == "frost_dragon" && evoForm == 3) ? (sp.Facing * 5.5f)
            : ((sp.LineId == "flame_tiger" && evoForm == 2) ? (-sp.Facing * 2.5f) : 0f);
        DrawPerspectiveEllipseFilled(new Vector2(pos.X + actionOffsetX * 0.6f + shadowCentX, surfBelowY), (10.0f + evoForm * 1.3f) * shadowScale, 3.4f * shadowScale, new Color(0f, 0f, 0f, 0.18f * shadowScale));

        // 2) Ground-anchored underlays & back aura motes (drawn cleanly behind the pet body)
        if (sp.ActionAnimTicks > 0)
        {
            int ak = sp.ActionAnimKind;
            if (ak == 11 && _vfxPetStoneRoll != null)
            {
                float lunge = MathF.Sin((1f - sp.ActionAnimTicks / 18f) * MathF.PI);
                float sc = 0.86f + 0.20f * lunge;
                DrawSpriteAnchoredBottom(_vfxPetStoneRoll, new Vector2(pos.X + sp.Facing * (4f + 8f * lunge), surfBelowY + 4f), 58f * sc, 36f * sc, sp.Facing < 0, new Color(1f, 1f, 1f, 0.86f * lunge));
            }
            else if (ak == 24 && _vfxPetMoonRing != null)
            {
                float ascend = MathF.Sin((1f - sp.ActionAnimTicks / 26f) * MathF.PI);
                DrawSpriteAnchoredBottom(_vfxPetMoonRing, new Vector2(pos.X, surfBelowY + 4f), 66f + ascend * 16f, 51f + ascend * 12f, false, new Color(1f, 1f, 1f, 0.66f * ascend));
            }
            else if ((ak == 32 || ak == 3) && _vfxPetWaterLotus != null)
            {
                float pNorm = 1f - sp.ActionAnimTicks / 26f;
                DrawSpriteAnchoredBottom(_vfxPetWaterLotus, new Vector2(pos.X, surfBelowY + 4f), 48f + pNorm * 20f, 25f + pNorm * 10f, false, new Color(0.68f, 0.96f, 1f, 0.72f * (1f - pNorm * 0.72f)));
            }
            else if (ak == 33 && _vfxPetWaterLotus != null)
            {
                float pNorm = 1f - sp.ActionAnimTicks / 26f;
                DrawSpriteAnchoredBottom(_vfxPetWaterLotus, new Vector2(pos.X, surfBelowY + 4f), 62f + pNorm * 22f, 32f + pNorm * 12f, false, new Color(1f, 1f, 1f, 0.80f * (1f - pNorm * 0.72f)));
            }
            else if (ak == 34 && _vfxPetWaterLotus != null)
            {
                float pNorm = 1f - sp.ActionAnimTicks / 32f;
                float fade = 1f - pNorm * 0.80f;
                DrawSpriteAnchoredBottom(_vfxPetWaterLotus, new Vector2(pos.X, surfBelowY + 5f), 86f + pNorm * 44f, 44f + pNorm * 22f, true, new Color(0.62f, 0.96f, 1f, 0.54f * fade));
                DrawSpriteAnchoredBottom(_vfxPetWaterLotus, new Vector2(pos.X, surfBelowY + 4f), 62f + pNorm * 22f, 32f + pNorm * 12f, false, new Color(1f, 0.98f, 0.90f, 0.82f * fade));
            }
            else if (ak == 44 && _texSoftRadialGlow != null)
            {
                float majesty = MathF.Sin(Math.Clamp(1f - sp.ActionAnimTicks / 34f, 0f, 1f) * MathF.PI);
                DrawVfxCentered(_texSoftRadialGlow, auraCenter, 78f + majesty * 18f, 56f + majesty * 14f, false, new Color(0.68f, 0.94f, 1f, 0.22f * majesty));
            }
            else if ((ak == 53 || ak == 54) && _texSoftRadialGlow != null)
            {
                float denom = ak == 54 ? 34f : 26f;
                float amp = MathF.Sin(Math.Clamp(1f - sp.ActionAnimTicks / denom, 0f, 1f) * MathF.PI);
                DrawVfxCentered(_texSoftRadialGlow, auraCenter, 74f + amp * 20f, 54f + amp * 14f, false, new Color(1f, 0.45f, 0.14f, 0.24f * amp));
            }
        }
        if ((sp.IsAbsorbingLoot || sp.AbsorbPulseTicks > 0) && _texSoftRadialGlow != null)
            DrawVfxCentered(_texSoftRadialGlow, auraCenter, 36f + absorbAp * 16f, 36f + absorbAp * 16f, false, new Color(1f, 0.92f, 0.45f, 0.26f + absorbAp * 0.20f));

        // Refined subtle aura scaled tightly to compact pet stature
        float stSec = Time.GetTicksMsec() * 0.003f;
        Color starAuraCol = sp.LineId == "frost_dragon"
            ? (evoForm >= 4 ? new Color("#7dd3fc") : new Color("#bae6fd"))
            : (sp.LineId == "flame_tiger"
                ? (evoForm >= 4 ? new Color("#fb923c") : new Color("#fdba74"))
                : (evoForm >= 4 ? new Color("#f0abfc") : (sp.StarLevel >= 2 ? new Color("#38bdf8") : new Color("#fde047"))));
        if (sp.StarLevel > 0 || evoForm >= 4)
        {
            float pulseS = 0.88f + 0.12f * MathF.Sin(stSec * 2.2f);
            float softR = (11f + evoForm * 2.3f) * pulseS;
            if (_texSoftRadialGlow != null)
                DrawVfxCentered(_texSoftRadialGlow, auraCenter, softR * 2.2f, softR * 2.2f, false, new Color(starAuraCol.R, starAuraCol.G, starAuraCol.B, evoForm >= 4 ? 0.20f : 0.14f));
            int moteCnt = evoForm >= 4 ? 3 : Math.Min(2, sp.StarLevel);
            for (int mi = 0; mi < moteCnt; mi++)
            {
                float a = stSec * 1.6f + mi * (MathF.Tau / moteCnt);
                if (MathF.Sin(a) < 0f && _texSoftRadialGlow != null)
                {
                    Vector2 mp = new(auraCenter.X + MathF.Cos(a) * (14f + evoForm * 2.2f), auraCenter.Y + MathF.Sin(a) * 6f);
                    DrawVfxCentered(_texSoftRadialGlow, mp, 6.8f, 6.8f, false, new Color(starAuraCol.R, starAuraCol.G, starAuraCol.B, 0.46f));
                    DrawVfxCentered(_texSoftRadialGlow, mp, 3.2f, 3.2f, false, new Color("#fef9c3"));
                }
            }
        }

        // 3) Pet sprite anchored cleanly at petBottomY (3 帧短促高亮闪白后立即恢复原色以清晰呈现 "> <" 受击挤眼表情！)
        Color petTint = sp.HitFlashTicks > 9
            ? new Color(1.92f, 1.78f, 1.68f, 1f)
            : (sp.HitFlashTicks > 5
                ? new Color(1.22f, 1.06f, 1.04f, 1f)
                : ((sp.InvulnTicks > 0 && sp.HurtRecoilTicks <= 8 && (sp.InvulnTicks / 4) % 2 == 0)
                    ? new Color(1f, 1f, 1f, 0.70f)
                    : Colors.White));
        if (animSheetTex != null && animSheetFrame >= 0)
        {
            DrawSpriteFrameAnchoredBottom(animSheetTex, animSheetFrame, animTotalFrames, new Vector2(drawPos.X, petBottomY), szW, szH, sp.Facing < 0, petTint, petTiltRad);
        }
        else if (tex != null)
        {
            DrawSpriteAnchoredBottom(tex, new Vector2(drawPos.X, petBottomY), szW, szH, sp.Facing < 0, petTint, petTiltRad);
        }

        // 3b) 冒险王风格灵宠受击表情特效：手绘飞溅冷汗珠 + 痛感十字/小星星 + 头顶盘旋眩晕星环（零程序化几何圆形/文字！）
        if (sp.HurtRecoilTicks > 0)
        {
            float hpProg = 1f - hurtNorm;
            float emFade = hurtNorm < 0.25f ? (hurtNorm / 0.25f) : 1f;
            Vector2 headCrown = new(drawPos.X + sp.HurtDir * 3f, petBottomY - szH * 0.92f);
            if (_vfxPfxStunStars != null)
            {
                float starLoop = ((_simRenderSec * 1.45f) + ((sp.Id?.GetHashCode() ?? 0) & 7) * 0.13f) % 1f;
                float starSc = Math.Clamp(petBaseSz / 46f, 0.72f, 1.05f);
                DrawPixelfxFrame(_vfxPfxStunStars, 60, 64, 8, 0, 59, starLoop, headCrown + new Vector2(0f, -2f), starSc, false, new Color(1f, 1f, 1f, 0.94f * emFade), 0.50f, 0.28f);
            }
            if (_vfxPetHurtEmoteSheet != null)
            {
                float sweatArcX = sp.HurtDir * (szW * 0.34f + hpProg * 15f);
                float sweatArcY = -2f - MathF.Sin(Math.Clamp(hpProg * 1.25f, 0f, 1f) * MathF.PI) * 9f + hpProg * 6f;
                float sweatSc = (0.78f + MathF.Sin(Math.Clamp(hpProg * 1.4f, 0f, 1f) * MathF.PI) * 0.28f) * Math.Clamp(petBaseSz / 44f, 0.78f, 1.08f);
                DrawSpriteFrameAnchoredBottom(_vfxPetHurtEmoteSheet, 0, 4, headCrown + new Vector2(sweatArcX, sweatArcY + 12f), 22f * sweatSc, 22f * sweatSc, sp.HurtDir < 0, new Color(1f, 1f, 1f, 0.96f * emFade));

                if (hpProg < 0.62f)
                {
                    float popT = hpProg / 0.62f;
                    float popSc = (0.65f + MathF.Sin(popT * MathF.PI) * 0.48f) * Math.Clamp(petBaseSz / 46f, 0.76f, 1.04f);
                    float popA = popT < 0.72f ? 0.96f : ((1f - popT) / 0.28f * 0.96f);
                    int popFrame = (((sp.Id?.GetHashCode() ?? 0) & 1) == 0 ? 1 : 2);
                    DrawSpriteFrameAnchoredBottom(_vfxPetHurtEmoteSheet, popFrame, 4, headCrown + new Vector2(-sp.HurtDir * (szW * 0.28f), 8f - popT * 4f), 19f * popSc, 19f * popSc, false, new Color(1f, 1f, 1f, popA));
                }
            }
        }

        // 4) Foreground muzzle/fist/cast VFX anchored directly to drawn body center (auraCenter) so zero vertical drift or self-occlusion occurs!
        if (sp.ActionAnimTicks > 0)
        {
            int ak = sp.ActionAnimKind;
            float fwdX = szW * 0.34f;
            if (ak == 10 && _vfxPetStoneFist != null)
            {
                float jab = MathF.Sin(Math.Clamp(1f - sp.ActionAnimTicks / 14f, 0f, 1f) * MathF.PI);
                DrawVfxCentered(_vfxPetStoneFist, auraCenter + new Vector2(sp.Facing * (fwdX + 8f * jab), 1f), 40f, 21f, sp.Facing < 0, new Color(1f, 1f, 1f, 0.78f * jab));
            }
            else if (ak == 20 && _vfxPetMoonDew != null)
            {
                float puff = MathF.Sin(Math.Clamp(1f - sp.ActionAnimTicks / 13f, 0f, 1f) * MathF.PI);
                DrawVfxCentered(_vfxPetMoonDew, auraCenter + new Vector2(sp.Facing * (fwdX + 2f), -1f), 17f + puff * 5f, 15f + puff * 4f, sp.Facing < 0, new Color(1f, 1f, 1f, 0.58f * puff));
            }
            else if (ak == 30 && _vfxPetWaterSprout != null)
            {
                float hop = MathF.Sin(Math.Clamp(1f - sp.ActionAnimTicks / 14f, 0f, 1f) * MathF.PI);
                DrawVfxCentered(_vfxPetWaterSprout, auraCenter + new Vector2(sp.Facing * fwdX, -1f), 25f + hop * 6f, 23f + hop * 5f, sp.Facing < 0, new Color(0.82f, 0.98f, 1f, 0.68f * hop));
            }
            else if (ak == 40 && _texSoftRadialGlow != null)
            {
                float snap = MathF.Sin(Math.Clamp(1f - sp.ActionAnimTicks / 14f, 0f, 1f) * MathF.PI);
                DrawVfxCentered(_texSoftRadialGlow, auraCenter + new Vector2(sp.Facing * (fwdX + 4f), -2f), 20f + snap * 6f, 16f + snap * 4f, false, new Color(0.68f, 0.94f, 1f, 0.36f * snap));
            }
            else if (ak == 12 && _vfxPetStoneFist != null)
            {
                float wave = MathF.Sin((1f - sp.ActionAnimTicks / 22f) * MathF.PI * 2f);
                float hit = MathF.Abs(wave);
                float fy = wave >= 0f ? -6f : 4f;
                DrawVfxCentered(_vfxPetStoneFist, auraCenter + new Vector2(sp.Facing * (fwdX + 9f * hit), fy), 50f * (0.88f + 0.15f * hit), 27f * (0.88f + 0.15f * hit), sp.Facing < 0, new Color(1f, 1f, 1f, 0.86f * Math.Clamp(hit + 0.20f, 0f, 1f)));
            }
            else if ((ak == 13 || ak == 1) && _vfxPetStoneFan != null)
            {
                float pNorm = 1f - sp.ActionAnimTicks / 24f;
                if (pNorm >= 0.28f && pNorm < 0.70f)
                {
                    float l = MathF.Sin(((pNorm - 0.28f) / 0.42f) * MathF.PI);
                    DrawVfxCentered(_vfxPetStoneFan, auraCenter + new Vector2(sp.Facing * (fwdX + 8f + l * 10f), -2f), 60f * (0.84f + 0.20f * l), 50f * (0.84f + 0.20f * l), sp.Facing < 0, new Color(1f, 1f, 1f, 0.86f * l));
                }
            }
            else if (ak == 21 && _vfxPetMoonDew != null)
            {
                float puff = MathF.Sin((1f - sp.ActionAnimTicks / 16f) * MathF.PI);
                DrawVfxCentered(_vfxPetMoonDew, auraCenter + new Vector2(sp.Facing * (fwdX + 2f), -1f), 20f + puff * 6f, 17f + puff * 5f, sp.Facing < 0, new Color(1f, 1f, 1f, 0.62f * puff));
            }
            else if ((ak == 22 || ak == 2) && _vfxPetMoonDew != null)
            {
                float pulseCast = MathF.Sin((1f - sp.ActionAnimTicks / 18f) * MathF.PI);
                DrawVfxCentered(_vfxPetMoonDew, auraCenter + new Vector2(sp.Facing * (fwdX + 5f), -2f), 24f + pulseCast * 8f, 21f + pulseCast * 7f, sp.Facing < 0, new Color(0.86f, 0.96f, 1f, 0.62f * pulseCast));
            }
            else if (ak == 23 && _vfxPetMoonRing != null)
            {
                float lift = MathF.Sin((1f - sp.ActionAnimTicks / 22f) * MathF.PI);
                DrawVfxCentered(_vfxPetMoonRing, auraCenter, 38f + lift * 10f, 28f + lift * 8f, false, new Color(0.88f, 0.84f, 1f, 0.44f * lift));
            }
            else if (ak == 31 && _vfxPetWaterSprout != null)
            {
                float hop = MathF.Sin((1f - sp.ActionAnimTicks / 20f) * MathF.PI);
                DrawVfxCentered(_vfxPetWaterSprout, auraCenter + new Vector2(0f, -4f * hop), 34f + hop * 10f, 33f + hop * 9f, false, new Color(1f, 1f, 1f, 0.80f * hop));
            }
            else if ((ak == 32 || ak == 3) && _vfxPetWaterSprout != null)
            {
                float hop = MathF.Sin((1f - sp.ActionAnimTicks / 26f) * MathF.PI);
                DrawVfxCentered(_vfxPetWaterSprout, auraCenter + new Vector2(0f, -2f), 36f + hop * 9f, 34f + hop * 8f, false, new Color(0.84f, 1f, 1f, 0.74f * hop));
            }
            else if (ak == 34 && _vfxPetWaterSprout != null)
            {
                float hover = MathF.Sin((1f - sp.ActionAnimTicks / 32f) * MathF.PI);
                DrawVfxCentered(_vfxPetWaterSprout, auraCenter + new Vector2(0f, -4f - hover * 4f), 44f + hover * 12f, 42f + hover * 11f, false, new Color(0.86f, 1f, 1f, 0.76f * hover));
            }
            else if (ak == 42 && _vfxPetMoonRing != null)
            {
                float gust = MathF.Sin(Math.Clamp(1f - sp.ActionAnimTicks / 24f, 0f, 1f) * MathF.PI);
                DrawVfxCentered(_vfxPetMoonRing, auraCenter + new Vector2(sp.Facing * (fwdX * 0.7f), 2f), 42f + gust * 10f, 22f + gust * 6f, false, new Color(0.72f, 0.95f, 1f, 0.28f * gust));
            }
            else if (ak == 43 && _vfxPetMoonRing != null)
            {
                float lift = MathF.Sin(Math.Clamp(1f - sp.ActionAnimTicks / 26f, 0f, 1f) * MathF.PI);
                DrawVfxCentered(_vfxPetMoonRing, auraCenter, 48f + lift * 12f, 30f + lift * 8f, false, new Color(0.76f, 0.96f, 1f, 0.30f * lift));
            }
            else if ((ak == 50 || ak == 51) && _vfxPetTigerClaw != null)
            {
                float denom = ak == 51 ? 18f : 14f;
                float swp = MathF.Sin(Math.Clamp(1f - sp.ActionAnimTicks / denom, 0f, 1f) * MathF.PI);
                float cSz = ak == 51 ? 46f : 36f;
                DrawVfxCentered(_vfxPetTigerClaw, auraCenter + new Vector2(sp.Facing * (fwdX + 8f * swp), -2f), cSz, cSz * 0.84f, sp.Facing < 0, new Color(1f, 0.96f, 0.88f, 0.72f * swp));
            }
            else if (ak == 52 && _vfxPetTigerWheel != null)
            {
                float rush = MathF.Sin(Math.Clamp(1f - sp.ActionAnimTicks / 22f, 0f, 1f) * MathF.PI);
                DrawVfxCentered(_vfxPetTigerWheel, auraCenter + new Vector2(sp.Facing * (fwdX * 0.7f), 0f), 44f + rush * 8f, 32f + rush * 6f, sp.Facing < 0, new Color(1f, 0.95f, 0.86f, 0.42f * rush));
            }
        }
        if (sp.AbsorbPulseTicks > 0 && _vfxPfxCollectBurst != null)
        {
            float ringProg = Math.Clamp(1f - sp.AbsorbPulseTicks / 14f, 0f, 1f);
            DrawPixelfxFrame(_vfxPfxCollectBurst, 112, 108, 4, 4, 10, ringProg, new Vector2(drawPos.X, petBottomY), 0.54f, false, new Color(1f, 0.96f, 0.65f, 0.85f * (1f - ringProg * 0.5f)), 0.50f, 0.87f);
        }

        if (sp.StarLevel > 0 || evoForm >= 4)
        {
            int moteCnt = evoForm >= 4 ? 3 : Math.Min(2, sp.StarLevel);
            for (int mi = 0; mi < moteCnt; mi++)
            {
                float a = stSec * 1.6f + mi * (MathF.Tau / moteCnt);
                if (MathF.Sin(a) >= 0f && _texSoftRadialGlow != null)
                {
                    Vector2 mp = new(auraCenter.X + MathF.Cos(a) * (14f + evoForm * 2.2f), auraCenter.Y + MathF.Sin(a) * 6f);
                    DrawVfxCentered(_texSoftRadialGlow, mp, 7.2f, 7.2f, false, new Color(starAuraCol.R, starAuraCol.G, starAuraCol.B, 0.50f));
                    DrawVfxCentered(_texSoftRadialGlow, mp, 3.4f, 3.4f, false, Colors.White);
                }
            }
        }

        // 灵宠血条已整合至顶部人物状态栏下方副槽，战场内不再头顶挂血条跟随，保持受击表情与画面绝对干净！
    }

    private void DrawProjectilesAndOrbs()
    {
        foreach (var pr in _world.Projectiles)
        {
            Vector2 pos = GetInterpVec(_prevProjPos, pr.Id, pr.Pos);
            if (pr.Style == "dragon_head_rush")
            {
                bool flipH = pr.Vel.X < 0;
                float bobY = MathF.Sin(pr.MultiHitTick * 0.32f) * 2.5f;
                float fadeOut = (pr.MaxTravelDist > 0f && pr.TravelledDist > pr.MaxTravelDist * 0.86f)
                    ? Math.Clamp((pr.MaxTravelDist - pr.TravelledDist) / (pr.MaxTravelDist * 0.14f), 0.15f, 1f)
                    : 1f;
                float drawW = pr.IsFullCharge ? 94f : 74f;
                float drawH = _vfxDragonHeadRush != null ? drawW * (_vfxDragonHeadRush.GetHeight() / MathF.Max(1f, _vfxDragonHeadRush.GetWidth())) : drawW * 0.88f;
                float spiritAlpha = 0.80f * fadeOut;
                if (_vfxDragonHeadRush != null)
                {
                    DrawVfxCentered(_vfxDragonHeadRush, pos + new Vector2(0f, bobY - 4f), drawW, drawH, flipH, new Color(0.86f, 0.96f, 1f, spiritAlpha));
                }
                // Delicate airy frost-mist motes drifting behind the compact dragon head
                float dir = flipH ? -1f : 1f;
                for (int k = 0; k < 3; k++)
                {
                    float ox = -dir * (30f + k * 15f + ((pr.MultiHitTick * 4 + k * 11) % 14));
                    float oy = MathF.Sin(pr.MultiHitTick * 0.38f + k * 1.9f) * 11f - 4f;
                    if (_texSoftRadialGlow != null)
                        DrawVfxCentered(_texSoftRadialGlow, pos + new Vector2(ox, oy), 7f, 7f, false, new Color(0.76f, 0.95f, 1f, 0.55f * fadeOut));
                }
            }
            else if (pr.Style == "slash_wave")
            {
                bool flipW = pr.Vel.X < 0f;
                if (_vfxGodHolyWave != null)
                {
                    DrawPixelfxFrame(_vfxGodHolyWave, 136, 104, 4, 1, 8, 0.45f, pos + new Vector2(0f, 6f), 0.96f, flipW, new Color(1f, 0.96f, 0.78f, 0.95f), 0.48f, 0.68f);
                }
                else
                {
                    float startA = flipW ? MathF.PI - 1.05f : -1.05f;
                    float endA = flipW ? MathF.PI + 1.05f : 1.05f;
                    DrawFlashCrescentArc(pos, pr.Radius, 12f, startA, endA, 18, new Color(1f, 0.88f, 0.36f, 0.85f));
                    DrawFlashCrescentArc(pos, pr.Radius + 2f, 5f, startA + 0.1f, endA - 0.1f, 16, Colors.White);
                }
            }
            else
            {
                Color c = pr.Style switch
                {
                    "ice_bead" => new Color("#bae6fd"),
                    "ice_freeze" => new Color("#67e8f9"),
                    "ice_prism" => new Color("#a5b4fc"),
                    "ice_star" => new Color("#e879f9"),
                    "golem_shard" => new Color("#c084fc"),
                    "water_drop" => new Color("#38bdf8"),
                    "dragon_fang" => new Color("#7dd3fc"),
                    "dragon_tornado" => new Color("#bae6fd"),
                    "tiger_fang" => new Color("#fb923c"),
                    "tiger_wheel" or "fusion_tiger_wheel" => new Color("#f97316"),
                    "fusion_frost_wheel" => new Color("#7dd3fc"),
                    "staff_orb" => new Color("#fb923c"),
                    "scythe_wave" => new Color("#e879f9"),
                    "spirit_bolt" => new Color("#c084fc"),
                    "boss_spore" or "mob_spore" => new Color("#f43f5e"),
                    "mob_elem" => new Color("#fb7185"),
                    "boss_carrot" => new Color("#ef4444"),
                    "boss_light" => new Color("#f97316"),
                    "boss_dark_orb" => new Color("#d946ef"),
                    "boss_shadow_star" => new Color("#e11d48"),
                    "boss_boulder" => new Color("#b45309"),
                    "boss_venom" => new Color("#22c55e"),
                    "boss_ice_orb" => new Color("#38bdf8"),
                    _ => pr.IsEnemy ? new Color("#ef4444") : new Color("#38bdf8")
                };
                if (pr.IsEnemy && pr.Style == "boss_boulder")
                {
                    float spinR = _simRenderSec * 11f * (pr.Vel.X >= 0 ? 1f : -1f);
                    Vector2 ev = new(pr.Vel.X, pr.Vel.Y);
                    Vector2 back = ev.LengthSquared() > 0.1f ? -ev.Normalized() : Vector2.Left;
                    var puffTex = _vfxPotWindPuff1 ?? _texSoftRadialGlow;
                    if (puffTex != null)
                    {
                        for (int ti = 1; ti <= 2; ti++)
                            DrawVfxCentered(puffTex, pos + back * (ti * 11f), 26f - ti * 5f, 15f - ti * 3f, pr.Vel.X < 0, new Color(0.84f, 0.72f, 0.54f, 0.42f - ti * 0.12f));
                    }
                    var rockTex = _vfxPfxBoulderRock ?? _texBoulderRock;
                    if (rockTex != null)
                        DrawVfxCentered(rockTex, pos, pr.Radius * 2.6f, pr.Radius * 2.6f, false, Colors.White, spinR);
                }
                else if (pr.IsEnemy && pr.Style == "boss_ice_orb")
                {
                    float loopP = (_simRenderSec * (60f / 36f)) % 1f;
                    Vector2 ev = new(pr.Vel.X, pr.Vel.Y);
                    Vector2 back = ev.LengthSquared() > 0.1f ? -ev.Normalized() : Vector2.Left;
                    if (_texSoftRadialGlow != null)
                    {
                        for (int ti = 1; ti <= 2; ti++)
                            DrawVfxCentered(_texSoftRadialGlow, pos + back * (ti * 8f), 22f - ti * 4f, 18f - ti * 3f, false, new Color(0.35f, 0.88f, 1.0f, 0.38f - ti * 0.12f));
                        // Soft feathered crimson-violet danger glow (NO raw DrawArc circle!)
                        DrawVfxCentered(_texSoftRadialGlow, pos, pr.Radius * 3.4f, pr.Radius * 3.4f, false, new Color(0.92f, 0.22f, 0.48f, 0.44f));
                    }
                    if (_vfxPfxIceCrystal != null)
                        DrawPixelfxFrame(_vfxPfxIceCrystal, 96, 100, 6, 0, 29, loopP, pos, 0.56f, false, Colors.White, 0.50f, 0.52f);
                    else if (_vfxPetMoonDew != null)
                        DrawVfxCentered(_vfxPetMoonDew, pos, pr.Radius * 2.3f, pr.Radius * 2.1f, false, Colors.White);
                }
                else if (pr.IsEnemy)
                {
                    Vector2 ev = new(pr.Vel.X, pr.Vel.Y);
                    float rot = ev.LengthSquared() > 0.01f ? MathF.Atan2(ev.Y, ev.X) : 0f;
                    float loopFast = (_simRenderSec * (60f / 18f)) % 1f;
                    float loopMid  = (_simRenderSec * (60f / 28f)) % 1f;
                    if (pr.Style == "boss_dark_orb" && _vfxPfxVoidOrb != null)
                    {
                        float orbScale = pr.WindupHoldTicks > 0 ? (0.24f + (1f - Math.Clamp(pr.WindupHoldTicks / 18f, 0f, 1f)) * 0.28f) : 0.52f;
                        DrawPixelfxFrame(_vfxPfxVoidOrb, 168, 160, 6, 0, 7, loopMid, pos, orbScale, false, new Color(1.08f, 0.90f, 1.12f, 0.96f), 0.50f, 0.52f);
                    }
                    else if (pr.Style == "boss_shadow_star" && _vfxPfxShadowDisc != null)
                    {
                        DrawPixelfxFrame(_vfxPfxShadowDisc, 120, 52, 2, 0, 4, loopFast, pos, 0.62f, false, new Color(1.12f, 0.42f, 0.86f, 0.96f), 0.77f, 0.50f, rot);
                    }
                    else if (pr.Style == "boss_carrot" && _vfxPfxArrow != null)
                    {
                        DrawPixelfxFrame(_vfxPfxArrow, 112, 32, 2, 0, 5, loopFast, pos, 0.74f, false, new Color(1.18f, 0.64f, 0.22f, 0.98f), 0.82f, 0.50f, rot);
                    }
                    else if (pr.Style == "boss_venom" && _vfxPfxFireball != null)
                    {
                        Vector2 back = ev.LengthSquared() > 0.1f ? -ev.Normalized() : Vector2.Left;
                        if (_vfxPfxPoof != null)
                            DrawPixelfxFrame(_vfxPfxPoof, 112, 92, 4, 4, 8, loopMid, pos + back * 10f, 0.36f, false, new Color(0.35f, 1.10f, 0.45f, 0.55f), 0.50f, 0.62f);
                        DrawPixelfxFrame(_vfxPfxFireball, 136, 56, 3, 0, 11, loopFast, pos, 0.58f, false, new Color(0.42f, 1.18f, 0.52f, 0.96f), 0.82f, 0.50f, rot);
                    }
                    else if (pr.Style is "boss_light" or "mob_elem" && _vfxPfxFireball != null)
                    {
                        Color fbTint = pr.Style == "boss_light" ? new Color(1.12f, 1.04f, 0.68f, 0.96f) : Colors.White;
                        DrawPixelfxFrame(_vfxPfxFireball, 136, 56, 3, 0, 11, loopFast, pos, pr.Style == "boss_light" ? 0.64f : 0.54f, false, fbTint, 0.82f, 0.50f, rot);
                    }
                    else if (_vfxPetMoonDew != null)
                    {
                        // boss_spore / mob_spore: wobbling toxic-crimson fungal pod + trailing spore puff
                        Vector2 back = ev.LengthSquared() > 0.1f ? -ev.Normalized() : Vector2.Left;
                        if (_vfxPfxPoof != null)
                            DrawPixelfxFrame(_vfxPfxPoof, 112, 92, 4, 4, 8, loopMid, pos + back * 10f, 0.34f, false, new Color(1.05f, 0.38f, 0.68f, 0.55f), 0.50f, 0.62f);
                        DrawVfxCentered(_vfxPetMoonDew, pos, pr.Radius * 2.3f, pr.Radius * 2.0f, false, new Color(1.15f, 0.42f, 0.68f, 0.95f), _simRenderSec * 7f);
                    }
                }
                else if (pr.Style is "ice_bead" or "golem_shard" or "ice_freeze" or "ice_prism" or "ice_star" or "water_drop" or "dragon_fang" or "dragon_tornado" or "tiger_fang" or "tiger_wheel" or "fusion_frost_wheel" or "fusion_tiger_wheel")
                {
                    Vector2 pv = new Vector2(pr.Vel.X, pr.Vel.Y);
                    Vector2 fwd = pv.LengthSquared() > 0.01f ? pv.Normalized() : Vector2.Right;
                    float rot = MathF.Atan2(fwd.Y, fwd.X);
                    if (pr.Style == "fusion_frost_wheel" && (_vfxFusionFrostWheel != null || _vfxStarWheel != null))
                    {
                        var fwTex = _vfxFusionFrostWheel ?? _vfxStarWheel!;
                        float spinAng = _simRenderSec * 15f * (pr.Vel.X >= 0f ? 1f : -1f) + pr.Id;
                        if (_texSoftRadialGlow != null)
                        {
                            for (int ti = 1; ti <= 3; ti++)
                                DrawVfxCentered(_texSoftRadialGlow, pos - fwd * (ti * 7.5f), 26f - ti * 4.5f, 18f - ti * 3f, false, new Color(0.45f, 0.90f, 1f, 0.40f - ti * 0.10f), rot);
                            DrawVfxCentered(_texSoftRadialGlow, pos, 44f, 44f, false, new Color(0.42f, 0.88f, 1f, 0.34f));
                        }
                        DrawVfxCentered(fwTex, pos, 36f, 36f, false, Colors.White, spinAng);
                    }
                    else if (pr.Style == "fusion_tiger_wheel" && _vfxPetTigerWheel != null)
                    {
                        float spinAng = _simRenderSec * 15f * (pr.Vel.X >= 0f ? 1f : -1f) + pr.Id;
                        if (_texSoftRadialGlow != null)
                        {
                            for (int ti = 1; ti <= 3; ti++)
                                DrawVfxCentered(_texSoftRadialGlow, pos - fwd * (ti * 7.5f), 28f - ti * 4.5f, 19f - ti * 3f, false, new Color(1f, 0.46f, 0.12f, 0.42f - ti * 0.10f), rot);
                            DrawVfxCentered(_texSoftRadialGlow, pos, 46f, 36f, false, new Color(1f, 0.45f, 0.12f, 0.32f), rot);
                        }
                        DrawVfxCentered(_vfxPetTigerWheel, pos, 46f, 34f, pr.Vel.X < 0f, new Color(1f, 0.97f, 0.90f, 0.92f), spinAng * 0.18f);
                    }
                    else if (pr.Style == "tiger_wheel" && _vfxPetTigerWheel != null)
                    {
                        float pitchAngle = MathF.Atan2(fwd.Y, MathF.Max(0.05f, MathF.Abs(fwd.X)));
                        float wheelWobble = MathF.Sin(_simRenderSec * 18f + pr.Id) * 0.08f;
                        float wheelRot = (pr.Vel.X < 0f ? -pitchAngle : pitchAngle) + wheelWobble;
                        if (_texSoftRadialGlow != null)
                            DrawVfxCentered(_texSoftRadialGlow, pos, 56f, 40f, false, new Color(1f, 0.45f, 0.12f, 0.24f), rot);
                        DrawVfxCentered(_vfxPetTigerWheel, pos, 54f, 38f, pr.Vel.X < 0f, new Color(1f, 0.97f, 0.90f, 0.74f), wheelRot);
                    }
                    else if (pr.Style == "tiger_fang" && _vfxPetTigerClaw != null)
                    {
                        if (_texSoftRadialGlow != null)
                            DrawVfxCentered(_texSoftRadialGlow, pos - fwd * 6f, 24f, 16f, false, new Color(1f, 0.48f, 0.14f, 0.24f), rot);
                        DrawVfxCentered(_vfxPetTigerClaw, pos, 38f, 32f, pr.Vel.X < 0f, new Color(1f, 0.97f, 0.90f, 0.74f));
                    }
                    else if (pr.Style == "dragon_tornado" && _vfxPetDragonTornado != null)
                    {
                        bool flipT = ((int)(_simRenderSec * 15f) % 2) == 1;
                        float swayX = MathF.Sin(_simRenderSec * 14f + pr.Id) * 2.0f;
                        float swell = 0.95f + 0.06f * MathF.Sin(_simRenderSec * 10f + pr.Id);
                        if (_texSoftRadialGlow != null)
                            DrawVfxCentered(_texSoftRadialGlow, pos + new Vector2(0f, 16f), 42f, 12f, false, new Color(0.56f, 0.92f, 1f, 0.20f));
                        DrawVfxCentered(_vfxPetDragonTornado, pos + new Vector2(swayX, -4f), 48f * swell, 64f * swell, flipT, new Color(0.92f, 0.98f, 1f, 0.58f));
                    }
                    else if (pr.Style == "dragon_fang" && _vfxPetMoonSpear != null)
                    {
                        if (_texSoftRadialGlow != null)
                            DrawVfxCentered(_texSoftRadialGlow, pos - fwd * 8f, 18f, 9f, false, new Color(0.52f, 0.90f, 1f, 0.22f), rot);
                        DrawVfxCentered(_vfxPetMoonSpear, pos, 36f, 14f, false, new Color(0.88f, 0.98f, 1f, 0.68f), rot);
                    }
                    else if (pr.Style == "water_drop" && _vfxPetMoonDew != null)
                    {
                        if (_texSoftRadialGlow != null)
                            DrawVfxCentered(_texSoftRadialGlow, pos - fwd * 7f, 16f, 12f, false, new Color(0.28f, 0.86f, 1f, 0.34f));
                        DrawVfxCentered(_vfxPetMoonDew, pos, 21f, 18f, false, new Color(0.76f, 0.98f, 1f, 0.92f), rot);
                    }
                    else if (pr.Style == "ice_bead" && _vfxPetMoonDew != null)
                    {
                        float dewSpin = _simRenderSec * 4.0f;
                        DrawVfxCentered(_vfxPetMoonDew, pos, 24f, 21f, false, new Color(1f, 1f, 1f, 0.92f), dewSpin);
                    }
                    else if (pr.Style == "ice_freeze" && _vfxPetMoonSpear != null)
                    {
                        DrawVfxCentered(_vfxPetMoonSpear, pos, 44f, 18f, false, new Color(1f, 1f, 1f, 0.92f), rot);
                    }
                    else if (pr.Style == "ice_prism" && _vfxPetMoonPrism != null)
                    {
                        DrawVfxCentered(_vfxPetMoonPrism, pos, 40f, 19f, false, new Color(1f, 1f, 1f, 0.92f), rot);
                    }
                    else if (pr.Style == "golem_shard" && _vfxPetMoonPrism != null)
                    {
                        DrawVfxCentered(_vfxPetMoonPrism, pos, 36f, 17f, false, new Color(1.0f, 0.62f, 1.0f, 0.88f), rot);
                    }
                    else if (pr.Style == "ice_star" && _vfxPetMoonPrism != null)
                    {
                        // Form 4 piercing aurora star: crisp cyan-magenta crystal prism + subtle frost core
                        DrawVfxCentered(_vfxPetMoonPrism, pos, 48f, 23f, false, new Color(1.0f, 0.86f, 1.0f, 0.94f), rot);
                        if (_vfxPetMoonDew != null)
                            DrawVfxCentered(_vfxPetMoonDew, pos, 22f, 19f, false, new Color(0.95f, 0.78f, 1.0f, 0.66f), _simRenderSec * 12.0f);
                    }
                    else if (_texSoftRadialGlow != null)
                    {
                        DrawVfxCentered(_texSoftRadialGlow, pos, (pr.Radius + 4.5f) * 2.2f, (pr.Radius + 4.5f) * 2.2f, false, new Color(c.R, c.G, c.B, 0.36f));
                        DrawVfxCentered(_texSoftRadialGlow, pos, pr.Radius * 2.0f, pr.Radius * 2.0f, false, c);
                        DrawVfxCentered(_texSoftRadialGlow, pos, pr.Radius * 1.0f, pr.Radius * 1.0f, false, Colors.White);
                    }
                }
                else
                {
                    Vector2 pv = new(pr.Vel.X, pr.Vel.Y);
                    if (pv.LengthSquared() > 0.5f && _texSoftRadialGlow != null)
                    {
                        Vector2 back = -pv.Normalized();
                        for (int ti = 1; ti <= 3; ti++)
                        {
                            float szT = (pr.Radius * 2.0f) * (1f - ti * 0.18f);
                            DrawVfxCentered(_texSoftRadialGlow, pos + back * (ti * 6.5f), szT, szT * 0.80f, false, new Color(c.R, c.G, c.B, 0.44f - ti * 0.10f));
                        }
                    }
                    if (_texSoftRadialGlow != null)
                    {
                        DrawVfxCentered(_texSoftRadialGlow, pos, (pr.Radius + 7f) * 2.2f, (pr.Radius + 7f) * 2.2f, false, new Color(c.R, c.G, c.B, 0.42f));
                        DrawVfxCentered(_texSoftRadialGlow, pos, pr.Radius * 2.0f, pr.Radius * 2.0f, false, c);
                        DrawVfxCentered(_texSoftRadialGlow, pos, pr.Radius * 1.1f, pr.Radius * 1.1f, false, Colors.White);
                    }
                }
            }
        }

        _lockedIds.Clear();
        var lockedIds = _lockedIds;
        for (int i = 0; i < _world.Orbs.Pool.Length; i++)
        {
            var o = _world.Orbs.Pool[i];
            if (!o.Active) continue;
            if (o.TargetEnemyId >= 0) lockedIds.Add(o.TargetEnemyId);

            bool frostOrb = o.FusionTheme == 1;
            bool tigerOrb = o.FusionTheme == 2;
            Color trCol = frostOrb ? new Color(0.45f, 0.90f, 1f, 1f) : (tigerOrb ? new Color(1f, 0.44f, 0.10f, 1f) : new Color(1f, 0.54f, 0.18f, 1f));
            if (_orbTrails.TryGetValue(i, out var trail) && trail.Count > 1 && _texSoftRadialGlow != null)
            {
                for (int k = 1; k < trail.Count; k++)
                {
                    float ratio = (float)k / trail.Count;
                    float szB = 7f + ratio * 12f;
                    DrawVfxCentered(_texSoftRadialGlow, trail[k], szB, szB * 0.82f, false, new Color(trCol.R, trCol.G, trCol.B, ratio * 0.44f));
                }
            }
            Vector2 p = GetInterpVec(_prevOrbPos, i, o.Pos);
            float pulse = 0.92f + 0.10f * MathF.Sin(_simRenderSec * 25f + i * 1.3f);
            float sc = pulse;
            // Textured Star-Wheel orb: Frost-Dragon -> hand-painted frost wheel; Flame-Tiger -> blazing tiger flame wheel; Base -> star wheel!
            Vector2 vDir = new(o.Vel.X, o.Vel.Y);
            if (o.Phase == OrbPhase.Homing && vDir.LengthSquared() > 0.5f && _texSoftRadialGlow != null)
            {
                Vector2 back = -vDir.Normalized();
                for (int ti = 1; ti <= 3; ti++)
                    DrawVfxCentered(_texSoftRadialGlow, p + back * (ti * 6.5f), (24f - ti * 4.5f) * sc, (18f - ti * 3f) * sc, false, new Color(trCol.R, trCol.G, trCol.B, 0.46f - ti * 0.11f));
            }
            if (_texSoftRadialGlow != null)
            {
                Color coreHalo = frostOrb ? new Color(0.38f, 0.88f, 1f, 0.44f) : (tigerOrb ? new Color(1f, 0.36f, 0.06f, 0.48f) : new Color(1f, 0.36f, 0.08f, 0.45f));
                DrawVfxCentered(_texSoftRadialGlow, p, 36f * sc, 36f * sc, false, coreHalo);
            }
            if (frostOrb && _vfxFusionFrostWheel != null)
                DrawVfxCentered(_vfxFusionFrostWheel, p, 30f * sc, 30f * sc, false, Colors.White, _simRenderSec * 14f + i);
            else if (tigerOrb && _vfxPetTigerWheel != null)
                DrawVfxCentered(_vfxPetTigerWheel, p, 36f * sc, 28f * sc, o.Vel.X < 0f, new Color(1f, 0.97f, 0.90f, 0.95f), _simRenderSec * 13f + i);
            else if (_vfxStarWheel != null)
                DrawVfxCentered(_vfxStarWheel, p, 26f * sc, 26f * sc, false, Colors.White, _simRenderSec * 14f + i);
            else if (_texSoftRadialGlow != null)
                DrawVfxCentered(_texSoftRadialGlow, p, 18f * sc, 18f * sc, false, new Color(1f, 0.92f, 0.55f, 0.96f));
        }

        float spin = _simRenderSec * 3.2f;
        foreach (var e in _world.Enemies)
        {
            if (e.Dead || !lockedIds.Contains(e.Id)) continue;
            Vector2 epLock = GetInterpVec(_prevEnemyPos, e.Id, e.Pos);
            Vector2 c = new(epLock.X + e.Width * 0.5f, epLock.Y + e.Height * 0.5f - 12f);
            if (_vfxStarWheel != null)
                DrawVfxCentered(_vfxStarWheel, c, 34f, 34f, false, new Color(1f, 0.90f, 0.42f, 0.52f), spin);
            DrawFlashStar4(c, 8.5f, 2.4f, new Color("#f59e0b"), new Color("#fef9c3"), -spin);
        }
    }

    private void DrawMeteorWarnings()
    {
        foreach (var m in _world.Meteors)
        {
            float pulse = 0.5f + 0.5f * MathF.Sin(_simRenderSec * 13f);
            float prog = Math.Clamp(1f - m.DelayTicks / MathF.Max(1f, m.MaxDelayTicks), 0.05f, 1f);
            bool isEnemyMeteor = m.OwnerPlayerIndex < 0;
            Vector2 gCenter = new(m.X, MathF.Min(m.Y, SimulationWorld.GroundY - 2f));
            if (isEnemyMeteor)
            {
                if (_texSoftRadialGlow != null)
                    DrawVfxCentered(_texSoftRadialGlow, gCenter + new Vector2(0f, -4f), 164f, 28f, false, new Color(0.96f, 0.24f, 0.12f, 0.22f + prog * 0.30f));
                if (_vfxPfxQuake != null)
                {
                    Color fCol = prog > 0.82f ? new Color(1.22f, 1.08f, 0.78f, 0.95f) : new Color(1.10f, 0.62f, 0.46f, 0.58f + prog * 0.34f);
                    DrawPixelfxFrame(_vfxPfxQuake, 288, 104, 4, 2, 12, prog, gCenter, 0.66f, false, fCol, 0.50f, 0.95f);
                }
                if (_vfxPfxMeteor != null)
                {
                    // Continuous sky-to-ground diagonal descent using airborne comet frames 0..2 (never stalls on floor before impact!)
                    float skyRem = 1f - prog;
                    Vector2 cometAnchor = gCenter + new Vector2(skyRem * 46f, -skyRem * 148f);
                    float cometLoop = (_simRenderSec * 9f + m.X * 0.01f) % 1f;
                    DrawPixelfxFrame(_vfxPfxMeteor, 272, 232, 7, 0, 2, cometLoop, cometAnchor, 0.86f + prog * 0.12f, false, Colors.White, 0.55f, 0.86f);
                }
            }
            else
            {
                if (_vfxPetMoonRing != null)
                    DrawSpriteAnchoredBottom(_vfxPetMoonRing, gCenter + new Vector2(0f, 2f), 110f * (0.72f + prog * 0.28f), 66f * (0.72f + prog * 0.28f), false, new Color(0.84f, 0.96f, 1f, 0.38f + prog * 0.36f + pulse * 0.08f));
                float fy = m.Y - m.DelayTicks * 18f;
                Vector2 mPos = new(m.X, fy);
                if (_texSoftRadialGlow != null)
                {
                    for (int ti = 1; ti <= 3; ti++)
                        DrawVfxCentered(_texSoftRadialGlow, mPos + new Vector2(0f, -ti * 12f), 38f - ti * 5f, 44f - ti * 5f, false, new Color(0.28f, 0.82f, 1f, 0.42f - ti * 0.10f));
                }
                if (_vfxStarWheel != null)
                    DrawVfxCentered(_vfxStarWheel, mPos, 38f, 38f, false, new Color(0.82f, 0.96f, 1f, 0.95f), _simRenderSec * 9.5f);
            }
        }
    }

    private void DrawLoots()
    {
        float lootMs = _simRenderSec * 1000f;
        float pulse = 0.72f + 0.28f * MathF.Sin(lootMs * 0.008f);
        foreach (var l in _world.Loots)
        {
            Vector2 pos = GetInterpVec(_prevLootPos, l.Id, l.Pos);
            // Smooth curved comet trail + shrink-and-melt absorption transition (no stiff straight line!)
            float absorbScale = 1f;
            float absorbAlpha = 1f;
            if (l.AbsorbPlayerIndex >= 0 && l.AbsorbPlayerIndex < _world.Players.Count)
            {
                var owner = _world.Players[l.AbsorbPlayerIndex];
                var pet = owner.ActiveSpirit;
                bool petAlive = pet != null && pet.DownedTicks <= 0 && !owner.IsPetFusionBusy;
                Vector2 targetPos = petAlive ? new Vector2(pet!.Pos.X, pet.Pos.Y - 10f) : new Vector2(owner.Hurtbox.Center.X, owner.Hurtbox.Center.Y);
                Vector2 startPos = new(l.AbsorbStartPos.X, l.AbsorbStartPos.Y);
                float u = Math.Clamp(l.AbsorbProgress, 0f, 1f);
                absorbScale = u < 0.48f ? 1f : Math.Clamp(1f - (u - 0.48f) * 1.40f, 0.24f, 1f);
                absorbAlpha = u < 0.72f ? 1f : Math.Clamp(1f - (u - 0.72f) / 0.28f, 0.08f, 1f);
                Color trailCol = l.Kind == LootKind.Gold ? new Color(1f, 0.90f, 0.35f, 1f) : new Color(0.62f, 0.92f, 1f, 1f);
                float swirlDir = (l.Id % 2 == 0) ? 1f : -1f;
                Vector2 prevPt = pos;
                for (int td = 1; td <= 4; td++)
                {
                    float tu = Math.Clamp(u - td * 0.055f, 0f, 1f);
                    float te = tu * tu * (2.2f - 1.2f * tu);
                    float tl = MathF.Sin(tu * MathF.PI) * 38f;
                    float ts = MathF.Sin(tu * MathF.PI * 1.5f) * swirlDir * 10f * (1f - tu);
                    Vector2 pt = new(startPos.X + (targetPos.X - startPos.X) * te + ts, startPos.Y + (targetPos.Y - startPos.Y) * te - tl);
                    float a = (1f - td * 0.22f) * 0.62f * absorbAlpha;
                    if (_texSoftRadialGlow != null)
                        DrawVfxCentered(_texSoftRadialGlow, pt, (9.5f - td * 1.2f) * absorbScale, (9.5f - td * 1.2f) * absorbScale, false, new Color(trailCol.R, trailCol.G, trailCol.B, a * 1.15f));
                    prevPt = pt;
                }
            }
            if (l.Kind == LootKind.Gold)
            {
                float spinSpeed = l.AbsorbPlayerIndex >= 0 ? 0.011f : 0.0055f;
                float spinCos = MathF.Cos(lootMs * spinSpeed + l.Id * 1.15f);
                float spinW = MathF.Max(0.28f, MathF.Abs(spinCos));
                float bobY = l.AbsorbPlayerIndex >= 0 ? 0f : (MathF.Sin(lootMs * 0.006f + l.Id) * 2.5f - 6f);
                Vector2 cp = pos + new Vector2(0f, bobY);
                if (l.AbsorbPlayerIndex < 0)
                    DrawPerspectiveEllipseFilled(new Vector2(pos.X, pos.Y + 4f), 8.5f * spinW, 2.6f, new Color(0f, 0f, 0f, 0.22f));
                if (_texLootCoin != null)
                {
                    float sz = 24f * absorbScale;
                    float w = sz * spinW;
                    Color coinTint = spinW < 0.48f
                        ? new Color(1.06f, 0.92f, 0.68f, absorbAlpha)
                        : new Color(1f, 1f, 1f, absorbAlpha);
                    DrawTextureRect(_texLootCoin, new Rect2(cp.X - w * 0.5f, cp.Y - sz * 0.5f, w, sz), false, coinTint);
                    if (spinW > 0.90f && absorbAlpha > 0.5f)
                    {
                        float gl = (spinW - 0.90f) / 0.10f * absorbAlpha;
                        Vector2 gp = cp + new Vector2(-sz * 0.22f, -sz * 0.24f);
                        DrawFlashStar4(gp, 5.0f * gl, 1.5f * gl, new Color(1f, 0.94f, 0.55f, 0.85f * gl), Colors.White);
                    }
                }
            }
            else if (l.Kind == LootKind.HpPotion)
            {
                float bob = l.AbsorbPlayerIndex >= 0 ? 0f : MathF.Sin(lootMs * 0.005f + l.Id) * 2.2f;
                float sz = 22f * absorbScale;
                if (_iconPotHp != null)
                    DrawTextureRect(_iconPotHp, new Rect2(pos.X - sz * 0.5f, pos.Y - sz + bob, sz, sz), false, new Color(1f, 1f, 1f, absorbAlpha));
                else
                {
                    DrawRect(new Rect2(pos.X - 5f * absorbScale, pos.Y - 9f * absorbScale + bob, 10f * absorbScale, 11f * absorbScale), new Color(0.86f, 0.15f, 0.15f, absorbAlpha));
                    DrawRect(new Rect2(pos.X - 3f * absorbScale, pos.Y - 13f * absorbScale + bob, 6f * absorbScale, 4f * absorbScale), new Color(0.89f, 0.91f, 0.94f, absorbAlpha));
                }
            }
            else if (l.Kind == LootKind.MpPotion)
            {
                float bob = l.AbsorbPlayerIndex >= 0 ? 0f : MathF.Sin(lootMs * 0.005f + l.Id) * 2.2f;
                float sz = 22f * absorbScale;
                if (_iconPotMp != null)
                    DrawTextureRect(_iconPotMp, new Rect2(pos.X - sz * 0.5f, pos.Y - sz + bob, sz, sz), false, new Color(1f, 1f, 1f, absorbAlpha));
                else
                {
                    DrawRect(new Rect2(pos.X - 5f * absorbScale, pos.Y - 9f * absorbScale + bob, 10f * absorbScale, 11f * absorbScale), new Color(0.15f, 0.39f, 0.92f, absorbAlpha));
                    DrawRect(new Rect2(pos.X - 3f * absorbScale, pos.Y - 13f * absorbScale + bob, 6f * absorbScale, 4f * absorbScale), new Color(0.89f, 0.91f, 0.94f, absorbAlpha));
                }
            }
            else if (l.Kind == LootKind.SocketGem && !string.IsNullOrEmpty(l.GemId))
            {
                float bob = l.AbsorbPlayerIndex >= 0 ? 0f : MathF.Sin(lootMs * 0.005f + l.Id) * 3.0f;
                Vector2 cp = pos + new Vector2(0f, -13f * absorbScale + bob);
                DrawSocketGemIcon(l.GemId, cp, 28f * absorbScale);
            }
            else if (l.Kind is LootKind.LuckyGem or LootKind.LowCrystal or LootKind.MidCrystal or LootKind.HighCrystal)
            {
                Texture2D? cTex = l.Kind switch
                {
                    LootKind.LowCrystal  => _texMatCrystalLow,
                    LootKind.MidCrystal  => _texMatCrystalMid,
                    LootKind.HighCrystal => _texMatCrystalHigh,
                    _                    => _texMatLuckyGem
                };
                Color auraCol = l.Kind switch
                {
                    LootKind.LowCrystal  => new Color(0.20f, 0.88f, 0.42f, 0.32f * pulse * absorbAlpha),
                    LootKind.MidCrystal  => new Color(0.22f, 0.72f, 1.00f, 0.34f * pulse * absorbAlpha),
                    LootKind.HighCrystal => new Color(0.76f, 0.34f, 1.00f, 0.36f * pulse * absorbAlpha),
                    _                    => new Color(1.00f, 0.84f, 0.24f, 0.38f * pulse * absorbAlpha)
                };
                float bob = l.AbsorbPlayerIndex >= 0 ? 0f : MathF.Sin(lootMs * 0.005f + l.Id) * 3.0f;
                Vector2 cp = pos + new Vector2(0f, -12f * absorbScale + bob);
                float sz = 26f * absorbScale;
                if (_texSoftRadialGlow != null)
                    DrawVfxCentered(_texSoftRadialGlow, cp, 38f * pulse * absorbScale, 38f * pulse * absorbScale, false, auraCol);
                if (cTex != null)
                    DrawTextureRect(cTex, new Rect2(cp.X - sz * 0.5f, cp.Y - sz * 0.5f, sz, sz), false, new Color(1f, 1f, 1f, absorbAlpha));
            }
            else
            {
                Rarity r = l.Item?.Rarity ?? Rarity.Common;
                float tSec = _simRenderSec + l.Id * 0.7f;
                float bobY = l.AbsorbPlayerIndex >= 0 ? 0f : MathF.Sin(tSec * 4.8f) * 3.5f;
                Vector2 gPos = new Vector2(pos.X, MathF.Min(pos.Y, SimulationWorld.GroundY - 2f));
                Vector2 iconPos = pos + new Vector2(0f, -14f + bobY);

                // Distinct ARPG rarity ground aura + feathered light shaft (hidden while flying into player on pickup)
                if (l.AbsorbPlayerIndex < 0)
                {
                    if (r == Rarity.Legend)
                    {
                        DrawPerspectiveEllipseFilled(gPos, 26f * pulse, 7.0f, new Color(1f, 0.72f, 0.16f, 0.46f * pulse));
                        DrawFlashBeamPillar(gPos, 11f * pulse, 92f, new Color(1f, 0.50f, 0.08f, 0.22f * pulse), new Color(1f, 0.84f, 0.32f, 0.34f * pulse), new Color(1f, 0.98f, 0.80f, 0.54f * pulse));
                        if (_texSoftRadialGlow != null)
                            DrawVfxCentered(_texSoftRadialGlow, iconPos, 48f * pulse, 48f * pulse, false, new Color(1f, 0.58f, 0.10f, 0.34f * pulse));
                    }
                    else if (r == Rarity.Epic)
                    {
                        DrawPerspectiveEllipseFilled(gPos, 21f * pulse, 5.6f, new Color(0.76f, 0.38f, 1f, 0.38f * pulse));
                        DrawFlashBeamPillar(gPos, 8f * pulse, 64f, new Color(0.65f, 0.22f, 0.96f, 0.18f * pulse), new Color(0.84f, 0.50f, 1f, 0.28f * pulse), new Color(0.96f, 0.86f, 1f, 0.42f * pulse));
                        if (_texSoftRadialGlow != null)
                            DrawVfxCentered(_texSoftRadialGlow, iconPos, 42f * pulse, 42f * pulse, false, new Color(0.78f, 0.38f, 1f, 0.30f * pulse));
                    }
                    else if (r == Rarity.Rare)
                    {
                        DrawPerspectiveEllipseFilled(gPos, 17f, 4.6f, new Color(0.28f, 0.78f, 1f, 0.32f));
                        DrawFlashBeamPillar(gPos, 5.5f, 38f, new Color(0.18f, 0.68f, 0.98f, 0.14f), new Color(0.58f, 0.88f, 1f, 0.22f), new Color(0.92f, 0.98f, 1f, 0.34f));
                        if (_texSoftRadialGlow != null)
                            DrawVfxCentered(_texSoftRadialGlow, iconPos, 34f, 34f, false, new Color(0.26f, 0.78f, 1f, 0.24f));
                    }
                    else
                    {
                        DrawPerspectiveEllipseFilled(gPos, 11f, 3.2f, new Color(0.92f, 0.95f, 1f, 0.18f));
                        if (_texSoftRadialGlow != null)
                            DrawVfxCentered(_texSoftRadialGlow, iconPos, 26f, 26f, false, new Color(0.94f, 0.96f, 1f, 0.20f));
                    }
                }

                // Draw weapon with TRUE silhouette rarity edge-glow and absorption shrink
                if (l.Item != null)
                    DrawItemMiniIcon(l.Item, iconPos, 1.15f * absorbScale, -0.32f, gripPivot: false, edgeGlowRarity: l.AbsorbPlayerIndex < 0 ? r : null, edgeGlowPulse: pulse);
                if (_world.IsSharedBagFull && l.AbsorbPlayerIndex < 0)
                {
                    Vector2 mpScreen = GetViewport().GetMousePosition();
                    Vector2 dropScreen = pos - new Vector2(_camX, 0f);
                    bool mouseNear = mpScreen.DistanceTo(dropScreen) <= 48f;
                    bool playerNear = _world.Players.Any(pl => pl.State != HfState.Dead &&
                        MathF.Abs(pl.Hurtbox.Center.X - l.Pos.X) <= 74f && MathF.Abs(pl.Hurtbox.Center.Y - l.Pos.Y) <= 88f);
                    if (mouseNear || playerNear)
                    {
                        Rect2 tipR = new(pos.X - 68f, iconPos.Y - 40f, 136f, 22f);
                        DrawChamferedPlaque(tipR, 5f, new Color(0.22f, 0.07f, 0.05f, 0.94f));
                        DrawChamferedOutline(tipR, 5f, new Color("#f87171"), 1.3f);
                        DrawString(_font, new Vector2(tipR.Position.X, tipR.Position.Y + 15f), "背包已满，无法拾取", HorizontalAlignment.Center, tipR.Size.X, 11, new Color("#fecaca"));
                    }
                }

                // Subtle rarity sparkle accents (Epic: 2 orbiting violet motes; Legend: rotating golden 4-pt glint)
                if (r == Rarity.Legend)
                {
                    DrawFlashStar4(iconPos + new Vector2(11f, -12f), 9.5f * pulse, 2.2f, new Color(1f, 0.78f, 0.22f, 0.85f), new Color(1f, 1f, 0.94f, 0.96f), tSec * 1.4f);
                }
                else if (r == Rarity.Epic)
                {
                    Vector2 m1 = iconPos + new Vector2(MathF.Cos(tSec * 2.4f) * 14f, MathF.Sin(tSec * 2.4f) * 8f);
                    if (_texSoftRadialGlow != null)
                        DrawVfxCentered(_texSoftRadialGlow, m1, 8.5f, 8.5f, false, new Color(0.92f, 0.74f, 1f, 0.92f));
                }
            }
        }
    }

    private void SpawnSkillParticles(string kind, Vector2 pos, float radius, int facing)
    {
        if (kind == "hero_revive")
        {
            for (int i = 0; i < 24; i++)
            {
                float ang = (i / 24f) * MathF.Tau;
                float spd = 1.6f + (i % 4) * 1.1f;
                _particles.Add(new VfxParticle
                {
                    Pos = pos + new Vector2(MathF.Cos(ang) * 18f, -10f - (i % 5) * 12f),
                    Vel = new Vector2(MathF.Cos(ang) * spd, -2.2f - (i % 3) * 1.1f),
                    Size = 3.5f + (i % 3) * 1.6f,
                    Color = i % 2 == 0 ? new Color("#fde047") : new Color("#fef9c3"),
                    TicksLeft = 34 + (i % 12),
                    MaxTicks = 34 + (i % 12)
                });
            }
            return;
        }
        if (kind is "pet_revive" or "pet_down")
        {
            Color pc = radius < 1.5f ? new Color("#38bdf8")
                : (radius < 2.5f ? new Color("#fb923c")
                : (radius < 3.5f ? new Color("#e879f9")
                : (radius < 4.5f ? new Color("#7dd3fc") : new Color("#f97316"))));
            int cnt = kind == "pet_revive" ? 18 : 10;
            for (int i = 0; i < cnt; i++)
            {
                float ang = (i / (float)cnt) * MathF.Tau;
                float spd = kind == "pet_revive" ? (2.2f + (i % 3) * 1.0f) : 1.5f;
                _particles.Add(new VfxParticle
                {
                    Pos = pos,
                    Vel = new Vector2(MathF.Cos(ang) * spd, MathF.Sin(ang) * spd - (kind == "pet_revive" ? 1.4f : 0f)),
                    Size = 3.0f + (i % 3) * 1.2f,
                    Color = i % 3 == 0 ? Colors.White : pc,
                    TicksLeft = 26 + (i % 10),
                    MaxTicks = 26 + (i % 10)
                });
            }
            return;
        }
        if (kind == "heavy_slash")
        {
            for (int i = 0; i < 14; i++)
                _particles.Add(new VfxParticle { Pos = pos + new Vector2((float)GD.RandRange(-16, 16), (float)GD.RandRange(-24, 24)), Vel = new Vector2(facing * (float)GD.RandRange(3, 10), (float)GD.RandRange(-6, 3)), Gravity = 0.28f, Size = (float)GD.RandRange(2f, 4f), Color = i % 2 == 0 ? new Color("#fde047") : new Color("#fb923c"), TicksLeft = 22, MaxTicks = 22 });
        }
        else if (kind == "whirl_spark")
        {
            for (int i = 0; i < 6; i++)
                _particles.Add(new VfxParticle { Pos = pos + new Vector2((float)GD.RandRange(-radius * 0.7f, radius * 0.7f), (float)GD.RandRange(-26, 20)), Vel = new Vector2((float)GD.RandRange(-5, 5), (float)GD.RandRange(-4, -1)), Gravity = 0.08f, Size = (float)GD.RandRange(2.5f, 5f), Color = i % 2 == 0 ? new Color("#38bdf8") : new Color("#fef08a"), TicksLeft = 16, MaxTicks = 16 });
        }
        else if (kind == "thrust_spark")
        {
            for (int i = 0; i < 8; i++)
                _particles.Add(new VfxParticle { Pos = pos + new Vector2((float)GD.RandRange(-12, 24), (float)GD.RandRange(-16, 16)), Vel = new Vector2(-facing * (float)GD.RandRange(2, 7), (float)GD.RandRange(-2.5f, 2.5f)), Gravity = 0.04f, Size = (float)GD.RandRange(2.5f, 5f), Color = new Color("#7dd3fc"), TicksLeft = 16, MaxTicks = 16 });
        }
        else if (kind == "earth_shatter")
        {
            for (int i = 0; i < 18; i++)
                _particles.Add(new VfxParticle { Pos = pos + new Vector2((float)GD.RandRange(-130f, 130f), -4f), Vel = new Vector2((float)GD.RandRange(-2.5f, 2.5f), (float)GD.RandRange(-8.5f, -3.5f)), Gravity = 0.14f, Size = (float)GD.RandRange(2.0f, 3.8f), Color = i % 2 == 0 ? new Color("#fef08a") : Colors.White, TicksLeft = 26, MaxTicks = 26 });
        }
        else if (kind == "earth_spike")
        {
            for (int i = 0; i < 8; i++)
                _particles.Add(new VfxParticle { Pos = pos + new Vector2((float)GD.RandRange(-16, 16), -12f), Vel = new Vector2((float)GD.RandRange(-3.2f, 3.2f), (float)GD.RandRange(-7.5f, -2.5f)), Gravity = 0.30f, Size = (float)GD.RandRange(2f, 3.5f), Color = i % 2 == 0 ? new Color("#fbbf24") : new Color("#fef3c7"), TicksLeft = 20, MaxTicks = 20 });
        }
        else if (kind == "fire_pillar")
        {
            for (int i = 0; i < 9; i++)
                _particles.Add(new VfxParticle { Pos = pos + new Vector2((float)GD.RandRange(-18, 18), (float)GD.RandRange(-105, -8)), Vel = new Vector2((float)GD.RandRange(-1.4f, 1.4f), (float)GD.RandRange(-6.2f, -2.2f)), Gravity = -0.04f, Size = (float)GD.RandRange(1.8f, 3.4f), Color = i % 2 == 0 ? new Color("#fde047") : new Color("#fb7185"), TicksLeft = 24, MaxTicks = 24 });
        }
        else if (kind is "blink" or "star_hit" or "star_summon")
        {
            int cnt = kind == "blink" ? 7 : 9;
            for (int i = 0; i < cnt; i++)
            {
                float a = i * MathF.Tau / cnt;
                float spd = (float)GD.RandRange(1.8f, 4.5f);
                _particles.Add(new VfxParticle { Pos = pos, Vel = new Vector2(MathF.Cos(a) * spd, MathF.Sin(a) * spd - (kind == "blink" ? 1.8f : 0f)), Gravity = 0.01f, Size = (float)GD.RandRange(2.0f, 3.6f), Color = i % 2 == 0 ? new Color("#fef08a") : new Color("#fb923c"), TicksLeft = 15, MaxTicks = 15 });
            }
        }
    }

    private void DrawAfterimages()
    {
        foreach (var g in _ghosts)
        {
            float a = (float)g.TicksLeft / g.MaxTicks * g.Tint.A;
            DrawSpriteFrameAnchoredBottom(g.Sheet, g.FrameIdx, Math.Max(1, g.TotalFrames), g.FootPos, g.DrawSize, g.DrawSize, g.FlipH, new Color(g.Tint.R, g.Tint.G, g.Tint.B, a));
        }
    }

    private void DrawParticles()
    {
        foreach (var pt in _particles)
        {
            Vector2 pPos = (pt.PrevPos != Vector2.Zero && _renderInterpFrac < 0.999f)
                ? pt.PrevPos.Lerp(pt.Pos, _renderInterpFrac)
                : pt.Pos;
            float ratio = (float)pt.TicksLeft / pt.MaxTicks;
            float sz = pt.Size * (0.45f + ratio * 0.65f) * 2.8f;
            if (_texSoftRadialGlow != null)
                DrawVfxCentered(_texSoftRadialGlow, pPos, sz, sz, false, new Color(pt.Color.R, pt.Color.G, pt.Color.B, ratio * 0.95f));
        }
    }

    private void DrawBursts()
    {
        foreach (var b in _bursts)
        {
            float p = (float)b.Ticks / b.MaxTicks;
            if (b.Kind == "hero_revive")
            {
                float env = MathF.Sin(Math.Clamp(p, 0f, 1f) * MathF.PI);
                if (_texSoftRadialGlow != null)
                    DrawVfxCentered(_texSoftRadialGlow, new Vector2(b.Pos.X, b.Pos.Y - 56f), 84f, 146f, false, new Color(1f, 0.90f, 0.45f, env * 0.42f));
                if (_vfxBlink != null)
                    DrawVfxCentered(_vfxBlink, new Vector2(b.Pos.X, b.Pos.Y - 62f), 74f, 136f, false, new Color(1f, 0.95f, 0.68f, env * 0.78f));
                if (_vfxPfxResurrection != null)
                    DrawPixelfxFrame(_vfxPfxResurrection, 192, 160, 7, 13, 42, Math.Clamp(p, 0f, 1f), new Vector2(b.Pos.X, b.Pos.Y + 4f), 0.96f, false, new Color(1f, 0.98f, 0.88f, Math.Clamp(1.25f - p, 0f, 1f)), 0.50f, 0.88f);
                continue;
            }
            if (b.Kind == "pet_revive")
            {
                float env = MathF.Sin(Math.Clamp(p, 0f, 1f) * MathF.PI);
                if (_texSoftRadialGlow != null)
                    DrawVfxCentered(_texSoftRadialGlow, new Vector2(b.Pos.X, b.Pos.Y - 8f), 56f, 76f, false, new Color(1f, 0.92f, 0.52f, env * 0.36f));
                if (_vfxPfxResurrection != null)
                    DrawPixelfxFrame(_vfxPfxResurrection, 192, 160, 7, 13, 42, Math.Clamp(p, 0f, 1f), new Vector2(b.Pos.X, b.Pos.Y + 18f), 0.66f, false, new Color(1f, 0.98f, 0.88f, Math.Clamp(1.25f - p, 0f, 1f)), 0.50f, 0.88f);
                continue;
            }
            if (b.Kind == "pet_down")
            {
                float fade = 1f - p;
                if (_vfxPfxPoof != null)
                    DrawPixelfxFrame(_vfxPfxPoof, 112, 92, 4, 3, 12, p, new Vector2(b.Pos.X, b.Pos.Y + 14f), 0.58f, false, new Color(0.90f, 0.96f, 1f, fade * 0.85f), 0.50f, 0.87f);
                continue;
            }
            float ease = EaseOutCubic(p);
            float alpha = p < 0.15f ? (p / 0.15f) : Math.Clamp(1f - ((p - 0.15f) / 0.85f), 0f, 1f);

            if (b.Kind == "hit_spark")
            {
                float pop = p < 0.25f ? (0.65f + (p / 0.25f) * 0.45f) : (1.10f - (p - 0.25f) * 0.45f);
                float fade = p < 0.45f ? 1f : (1f - (p - 0.45f) / 0.55f);
                float rOuter = Math.Clamp(b.Radius * 0.62f, 16f, 24f) * pop;
                if (_vfxHitImpact != null && p < 0.55f)
                    DrawVfxCentered(_vfxHitImpact, b.Pos, rOuter * 2.0f, rOuter * 2.0f, b.Facing < 0, new Color(1f, 0.96f, 0.84f, (1f - p / 0.55f) * 0.78f));
                if (_vfxPfxHitSpark != null)
                    DrawPixelfxFrame(_vfxPfxHitSpark, 136, 80, 2, 0, 4, p, b.Pos, 0.54f, b.Facing < 0, new Color(1f, 0.98f, 0.88f, fade * 0.92f), 0.32f, 0.65f);
                else
                    DrawFlashStar4(b.Pos, rOuter, rOuter * 0.24f, new Color(1f, 0.84f, 0.38f, fade * 0.72f), new Color(1f, 1f, 1f, fade * 0.96f), (b.Pos.X * 0.03f) % 0.8f);
            }
            else if (b.Kind == "enemy_proj_hit")
            {
                float fade = 1f - p;
                Color hitTint = b.Text switch
                {
                    "boss_ice_orb" => new Color(0.62f, 0.95f, 1.12f, 1f),
                    "boss_dark_orb" or "boss_shadow_star" => new Color(0.96f, 0.62f, 1.15f, 1f),
                    "boss_venom" => new Color(0.56f, 1.12f, 0.62f, 1f),
                    "boss_spore" or "mob_spore" => new Color(1.12f, 0.58f, 0.78f, 1f),
                    "boss_boulder" => new Color(1.02f, 0.86f, 0.64f, 1f),
                    _ => new Color(1.08f, 0.92f, 0.76f, 1f)
                };
                Vector2 hitAnchor = new(b.Pos.X, MathF.Min(b.Pos.Y, SimulationWorld.GroundY - 2f));
                if (_vfxPfxPoof != null)
                    DrawPixelfxFrame(_vfxPfxPoof, 112, 92, 4, 3, 11, p, hitAnchor + new Vector2(0f, 4f), 0.56f, b.Facing < 0, new Color(hitTint.R, hitTint.G, hitTint.B, fade * 0.88f), 0.50f, 0.90f);
                if (_vfxPfxHitSpark != null)
                    DrawPixelfxFrame(_vfxPfxHitSpark, 136, 80, 2, 0, 4, p, hitAnchor, 0.58f, b.Facing < 0, new Color(hitTint.R, hitTint.G, hitTint.B, fade * 0.94f), 0.32f, 0.65f);
            }
            else if (b.Kind == "run_attack")
            {
                // Authentic 2011 Flash 跑攻冲刺风刃光效 (compact translucent spiral wind-blade burst)
                float groundY = SimulationWorld.GroundY - 2f;
                Vector2 c = new Vector2(b.Pos.X + b.Facing * (15f + ease * 20f), MathF.Min(b.Pos.Y, groundY - 22f));
                float fade = 1f - p;
                if (_vfxThrust != null)
                    DrawVfxCentered(_vfxThrust, c, 76f + ease * 18f, 30f * (0.85f + fade * 0.22f), b.Facing < 0, new Color(1f, 0.96f, 0.80f, fade * 0.80f));
            }
            else if (b.Kind == "fusion_frost_slash")
            {
                float rScale = b.Radius > 1f ? Math.Clamp(b.Radius / 58f, 0.86f, 1.24f) : 1.05f;
                Vector2 c = b.Pos + new Vector2(b.Facing * (8f + ease * 11f), -2f);
                float szW = (76f + ease * 16f) * rScale;
                float szH = szW * 0.87f;
                var slashTex = _vfxFusionFrostSlash ?? _texSoftSlashArc;
                if (slashTex != null)
                {
                    DrawVfxCentered(slashTex, c, szW, szH, b.Facing < 0, new Color(0.84f, 0.97f, 1f, alpha * 0.94f));
                }
            }
            else if (b.Kind == "fusion_tiger_slash")
            {
                float rScale = b.Radius > 1f ? Math.Clamp(b.Radius / 56f, 0.86f, 1.22f) : 1.02f;
                Vector2 c = b.Pos + new Vector2(b.Facing * (8f + ease * 10f), -2f);
                float sz = (66f + ease * 14f) * rScale;
                if (_texSoftSlashArc != null)
                    DrawVfxCentered(_texSoftSlashArc, c, sz * 1.05f, sz * 0.92f, b.Facing < 0, new Color(1f, 0.52f, 0.14f, alpha * 0.52f));
                if (_vfxPetTigerClaw != null)
                    DrawVfxCentered(_vfxPetTigerClaw, c + new Vector2(b.Facing * 3f, 0f), sz * 0.92f, sz * 0.78f, b.Facing < 0, new Color(1f, 0.96f, 0.86f, alpha * 0.92f));
            }
            else if (b.Kind == "fusion_dragon_jump")
            {
                float fade = 1f - p * 0.85f;
                var puffTex = b.Radius > 1.5f ? (_vfxFusionPuffIce1 ?? _vfxFusionPuffIce2) : (_vfxFusionPuffIce2 ?? _vfxFusionPuffIce1);
                if (puffTex != null)
                {
                    float w = 62f + ease * 32f;
                    float h = 24f + ease * 10f;
                    DrawVfxCentered(puffTex, b.Pos + new Vector2(0f, -2f + ease * 5f), w, h, b.Facing < 0, new Color(0.92f, 0.99f, 1f, fade * 0.88f));
                }
            }
            else if (b.Kind == "fusion_touchdown")
            {
                float fade = 1f - p * 0.88f;
                bool isDrg = b.Radius < 1.5f;
                var puffTex = isDrg ? _vfxFusionPuffIce2 : _vfxFusionPuffFire2;
                if (puffTex != null)
                {
                    float w = 78f + ease * 58f;
                    float h = 26f + ease * 16f;
                    DrawVfxCentered(puffTex, b.Pos + new Vector2(0f, -3f), w, h, false, new Color(1f, 1f, 1f, fade * 0.86f));
                }
            }
            else if (b.Kind == "slash")
            {
                // Feathered translucent white-gold normal slash arc proportioned cleanly to hero & weapon reach!
                float rScale = b.Radius > 1f ? Math.Clamp(b.Radius / 56f, 0.82f, 1.14f) : 1.0f;
                Vector2 c = b.Pos + new Vector2(b.Facing * (6f + ease * 8f), -2f);
                float sz = (68f + ease * 13f) * rScale;
                if (_texSoftSlashArc != null)
                {
                    DrawVfxCentered(_texSoftSlashArc, c, sz, sz * 0.92f, b.Facing < 0, new Color(1f, 0.90f, 0.50f, alpha * 0.48f));
                    DrawVfxCentered(_texSoftSlashArc, c + new Vector2(b.Facing * 2.0f, 0f), sz * 0.95f, sz * 0.84f, b.Facing < 0, new Color(1f, 1f, 1f, alpha * 0.82f));
                }
            }
            else if (b.Kind == "heavy_slash")
            {
                // Authentic 2011 Flash 重斩: compact height (72~84px) & translucent, gliding forward cleanly across the extended 220px strike zone!
                float rScale = b.Radius > 1f ? Math.Clamp(b.Radius / 134f, 0.42f, 1.0f) : 1.0f;
                bool isHeroHeavySkill = b.Radius >= 120f;
                float groundY = MathF.Min(b.Pos.Y + 30f * rScale, SimulationWorld.GroundY - 2f);
                float fade = p < 0.62f ? 1f : (1f - (p - 0.62f) / 0.38f);
                float drawW = (94f + ease * 20f) * rScale;
                float drawH = (72f + ease * 12f) * rScale;
                float fwdGlide = isHeroHeavySkill ? (4f + ease * 36f) : ((6f + ease * 12f) * rScale);
                Vector2 c = new(b.Pos.X + b.Facing * fwdGlide, MathF.Min(b.Pos.Y - 4f * rScale, groundY - drawH * 0.46f));
                if (_texSoftSlashArc != null)
                    DrawVfxCentered(_texSoftSlashArc, c, drawW * 1.06f, drawH * 1.06f, b.Facing < 0, new Color(1f, 0.80f, 0.24f, fade * 0.38f), b.Facing >= 0 ? -0.22f : 0.22f);
                if (_vfxHeavySlash != null)
                    DrawVfxCentered(_vfxHeavySlash, c, drawW, drawH, b.Facing < 0, new Color(1f, 0.98f, 0.90f, fade * 0.80f));
                else if (_texSoftSlashArc != null)
                    DrawVfxCentered(_texSoftSlashArc, c + new Vector2(b.Facing * 3f, 0f), drawW, drawH * 0.92f, b.Facing < 0, new Color(1f, 1f, 1f, fade * 0.82f), b.Facing >= 0 ? -0.20f : 0.20f);
                Vector2 skimPos = new(c.X + b.Facing * (drawW * 0.34f), groundY);
                DrawPerspectiveEllipseFilled(skimPos, 16f * rScale * fade, 3.8f * rScale, new Color(1f, 0.92f, 0.56f, fade * 0.34f));
            }
            else if (b.Kind == "whirl_spark")
            {
                float fade = 1f - p;
                var windTex = _vfxPotWindPuff2 ?? _vfxPotWindPuff1;
                if (windTex != null)
                    DrawVfxCentered(windTex, b.Pos + new Vector2(0f, -8f), 96f + p * 20f, 26f, ((b.Ticks / 3) % 2) == 1, new Color(0.82f, 0.96f, 1f, fade * 0.42f));
            }
            else if (b.Kind == "thrust_spark")
            {
                float fade = 1f - p;
                if (_vfxThrust != null)
                    DrawVfxCentered(_vfxThrust, b.Pos + new Vector2(b.Facing * 14f, -6f), 68f + p * 18f, 21f, b.Facing < 0, new Color(0.84f, 0.97f, 1f, fade * 0.48f));
            }
            else if (b.Kind == "earth_shatter")
            {
                // Hand-painted & PixelFX ground slam: punchy low-slung quake & shockwaves without an oversized 225px dust wall obscuring the arena!
                float rScale = b.Radius > 1f ? Math.Clamp(b.Radius / 155f, 0.78f, 1.08f) : 1.0f;
                float travel = EaseOutCubic(Math.Min(1f, p * 1.45f));
                float fade = p < 0.62f ? 1f : (1f - (p - 0.62f) / 0.38f);
                float surfY = _world.GetSurfaceYBelow(b.Pos.X, b.Pos.Y);
                Vector2 gPos = new Vector2(b.Pos.X, MathF.Min(surfY, SimulationWorld.GroundY - 2f));

                if (_texSoftRadialGlow != null)
                    DrawVfxCentered(_texSoftRadialGlow, gPos + new Vector2(0f, -5f), (105f + travel * 145f) * rScale, 24f, false, new Color(1f, 0.68f, 0.18f, fade * 0.22f));

                if (_vfxPfxQuake != null)
                    DrawPixelfxFrame(_vfxPfxQuake, 288, 104, 4, 6, 25, p, gPos, 0.92f * rScale, false, new Color(1f, 0.96f, 0.88f, fade * 0.84f), 0.50f, 0.95f);

                if (_vfxPfxGroundSlam != null)
                    DrawPixelfxFrame(_vfxPfxGroundSlam, 288, 208, 5, 6, 24, p, gPos, 0.72f * rScale, false, new Color(1f, 0.95f, 0.86f, fade * 0.72f), 0.50f, 0.90f);

                bool isHeroUltimate = b.Radius >= 240f;
                float waveDist = isHeroUltimate ? (38f + travel * 176f) : ((34f + travel * 92f) * rScale);
                float rise = MathF.Min(1f, p * 4.5f);
                float drawW = (86f + travel * (isHeroUltimate ? 26f : 20f)) * rise * rScale;
                float drawH = (50f - travel * 8f) * rise * rScale;
                if (_vfxEarthShatter != null)
                {
                    for (int dir = -1; dir <= 1; dir += 2)
                    {
                        Vector2 wc = gPos + new Vector2(dir * waveDist, -drawH * 0.48f);
                        DrawVfxCentered(_vfxEarthShatter, wc, drawW, drawH, dir < 0, new Color(1f, 1f, 1f, fade * 0.82f));
                    }
                }
            }
            else if (b.Kind == "earth_spike")
            {
                // Authentic 2011 Flash 地突: crisp luminous crystal spires (~1.5x hero height) anchored to cast surface!
                float rise = EaseOutBack(Math.Min(1f, p * 3.2f));
                float fade = p < 0.66f ? 1f : (1f - (p - 0.66f) / 0.34f);
                float spSurfY = _world.GetSurfaceYBelow(b.Pos.X, b.Pos.Y);
                Vector2 gPos = new Vector2(b.Pos.X, MathF.Min(spSurfY, SimulationWorld.GroundY - 2f));
                DrawPerspectiveEllipseFilled(gPos, 21f * rise, 5.5f, new Color(1f, 0.68f, 0.18f, fade * 0.26f));
                float drawW = 62f * Math.Clamp(rise, 0.4f, 1.06f);
                float drawH = 82f * rise;
                if (_vfxEarthSpike != null)
                    DrawVfxCentered(_vfxEarthSpike, gPos + new Vector2(0f, -drawH * 0.46f), drawW, drawH, b.Facing < 0, new Color(1f, 1f, 1f, fade * 0.86f));
            }
            else if (b.Kind == "fire_pillar")
            {
                // Translucent 2011 Flash spiraling flame pillar proportioned cleanly so burning enemies inside stay visible!
                float rise = p < 0.18f ? EaseOutCubic(p / 0.18f) : 1.0f;
                float fade = p > 0.70f ? (1f - (p - 0.70f) / 0.30f) : 1.0f;
                float flickerW = 1.0f + MathF.Sin(b.Ticks * 0.72f + b.Pos.X * 0.1f) * 0.06f;
                float flickerH = 1.0f + MathF.Cos(b.Ticks * 0.65f + b.Pos.X * 0.1f) * 0.05f;
                bool flipFlame = ((b.Ticks / 5) + (b.Facing < 0 ? 1 : 0)) % 2 == 1;
                float fpSurfY = _world.GetSurfaceYBelow(b.Pos.X, b.Pos.Y);
                Vector2 gPos = new Vector2(b.Pos.X, MathF.Min(fpSurfY, SimulationWorld.GroundY - 2f));
                DrawPerspectiveEllipseFilled(gPos, 20f * rise, 5.5f, new Color(1f, 0.38f, 0.08f, fade * 0.28f));
                float drawW = 52f * flickerW;
                float drawH = 126f * rise * flickerH;
                if (_vfxFirePillar != null)
                    DrawVfxCentered(_vfxFirePillar, gPos + new Vector2(0f, -drawH * 0.48f), drawW, drawH, flipFlame, new Color(1f, 1f, 1f, fade * 0.80f));
            }
            else if (b.Kind == "blink")
            {
                // Authentic 2011 Flash 闪现: proportioned vertical warp column matching hero/pet stature!
                bool isPetBlink = b.Radius > 0f && b.Radius <= 38f;
                float sc = isPetBlink ? 0.74f : 1.0f;
                float fade = 1f - p;
                float rise = p < 0.20f ? EaseOutCubic(p / 0.20f) : 1.0f;
                Vector2 gPos = new Vector2(b.Pos.X, MathF.Min(b.Pos.Y + (isPetBlink ? 16f : 26f), SimulationWorld.GroundY - 2f));
                float drawW = 54f * sc * (0.88f + p * 0.16f);
                float drawH = 94f * sc * rise;
                if (_vfxBlink != null)
                    DrawVfxCentered(_vfxBlink, gPos + new Vector2(0f, -drawH * 0.46f), drawW, drawH, false, new Color(1f, 1f, 1f, fade * (isPetBlink ? 0.76f : 0.84f)));
            }
            else if (b.Kind == "dragon_breath")
            {
                // 1阶 霜鳞幼龙《寒霜龙息》：喷口精确锁定幼龙颌口 b.Pos，随俯仰角射向地面/高台目标（清透半透明寒雾）
                float grow = EaseOutCubic(Math.Min(1f, p * 2.2f));
                float fade = p < 0.56f ? 1f : (1f - (p - 0.56f) / 0.44f);
                float dir = b.Facing >= 0 ? 1f : -1f;
                float rot = dir >= 0f ? b.AngleRad : -b.AngleRad;
                Vector2 fwd = new(dir * MathF.Cos(b.AngleRad), MathF.Sin(b.AngleRad));
                float drawW = 116f * (0.74f + 0.28f * grow);
                float drawH = 74f * (0.78f + 0.24f * grow);
                // Nozzle in vfx_pet_dragon_breath.png sits at x = 35/256 = 0.137 (0.363 * drawW behind sprite center)
                Vector2 bc = b.Pos + fwd * (drawW * 0.363f);
                if (_vfxPetDragonBreath != null)
                    DrawVfxCentered(_vfxPetDragonBreath, bc, drawW, drawH, dir < 0, new Color(0.94f, 0.99f, 1f, fade * 0.52f), rot);
            }
            else if (b.Kind == "dragon_emperor_breath")
            {
                // 4阶 天穹冰霜龙皇《凛冬龙皇破》(15s终极奥义)：喷口精确锁定龙皇双颚 b.Pos，清透极光寒雾流 + 细碎星芒
                float grow = EaseOutCubic(Math.Min(1f, p * 2.3f));
                float fade = p < 0.60f ? 1f : (1f - (p - 0.60f) / 0.40f);
                float dir = b.Facing >= 0 ? 1f : -1f;
                float rot = dir >= 0f ? b.AngleRad : -b.AngleRad;
                Vector2 fwd = new(dir * MathF.Cos(b.AngleRad), MathF.Sin(b.AngleRad));
                float drawW = 128f * (0.78f + 0.24f * grow);
                float drawH = 78f * (0.82f + 0.20f * grow);
                Vector2 bc = b.Pos + fwd * (drawW * 0.363f);
                if (_texSoftRadialGlow != null)
                    DrawVfxCentered(_texSoftRadialGlow, bc, 184f * grow, 82f * grow, false, new Color(0.45f, 0.88f, 1f, fade * 0.18f), rot);
                if (_vfxPetDragonBreath != null)
                    DrawVfxCentered(_vfxPetDragonBreath, bc, drawW, drawH, dir < 0, new Color(0.96f, 0.99f, 1f, fade * 0.54f), rot);
                if (_vfxGodStarBurst != null)
                    DrawPixelfxFrame(_vfxGodStarBurst, 208, 150, 5, 2, 18, p, bc + fwd * 30f + new Vector2(0f, 8f), 0.68f, dir < 0, new Color(0.82f, 0.97f, 1f, fade * 0.42f), 0.50f, 0.78f);
            }
            else if (b.Kind == "tiger_claw_burst")
            {
                float grow = EaseOutCubic(Math.Min(1f, p * 2.4f));
                float fade = 1f - p;
                float dir = b.Facing >= 0 ? 1f : -1f;
                if (_vfxPetTigerClaw != null)
                    DrawVfxCentered(_vfxPetTigerClaw, b.Pos + new Vector2(dir * (8f * grow), 0f), 54f * (0.80f + 0.25f * grow), 44f * (0.80f + 0.25f * grow), dir < 0, new Color(1f, 0.96f, 0.88f, fade * 0.66f));
            }
            else if (b.Kind == "tiger_roar" || b.Kind == "tiger_emperor_roar")
            {
                // 3阶《爆炎虎啸破》/ 4阶《焚天虎皇破》(15s终极奥义)：半透明通透烈焰浪潮贴地掀起，绝不遮挡怪物与跳字！
                bool isEmp = b.Kind == "tiger_emperor_roar";
                float grow = EaseOutCubic(Math.Min(1f, p * 2.3f));
                float fade = p < 0.58f ? 1f : (1f - (p - 0.58f) / 0.42f);
                float dir = b.Facing >= 0 ? 1f : -1f;
                Vector2 gPos = new(b.Pos.X + dir * (14f * grow), MathF.Min(b.Pos.Y, SimulationWorld.GroundY - 2f));
                float w = (isEmp ? 134f : 104f) * (0.76f + 0.26f * grow);
                float h = (isEmp ? 88f : 68f) * (0.78f + 0.24f * grow);
                if (_texSoftRadialGlow != null)
                    DrawVfxCentered(_texSoftRadialGlow, gPos + new Vector2(0f, -h * 0.35f), w * 1.15f, h * 0.72f, false, new Color(1f, 0.42f, 0.12f, fade * (isEmp ? 0.22f : 0.16f)));
                if (_vfxPetTigerRoar != null)
                    DrawSpriteAnchoredBottom(_vfxPetTigerRoar, gPos, w, h, dir < 0, new Color(1f, 0.97f, 0.90f, fade * (isEmp ? 0.58f : 0.52f)));
                if (isEmp && _vfxGodPhoenixNova != null)
                    DrawPixelfxFrame(_vfxGodPhoenixNova, 216, 136, 4, 0, 7, p, gPos + new Vector2(dir * 18f, -24f), 0.76f, dir < 0, new Color(1f, 0.90f, 0.68f, fade * 0.44f), 0.39f, 0.78f);
            }
            else if (b.Kind == "star_summon")
            {
                float fade = p < 0.65f ? 1f : (1f - (p - 0.65f) / 0.35f);
                Vector2 rc = new Vector2(b.Pos.X, MathF.Min(b.Pos.Y + 8f, SimulationWorld.GroundY - 12f));
                if (_vfxGodStarBurst != null)
                    DrawPixelfxFrame(_vfxGodStarBurst, 208, 150, 5, 2, 16, p, rc, 0.66f, false, new Color(1f, 0.84f, 0.48f, fade * 0.86f), 0.50f, 0.78f);
            }
            else if (b.Kind == "star_hit")
            {
                float pfxAlpha = p < 0.82f ? 0.95f : (1f - p) / 0.18f * 0.95f;
                if (_vfxGodPhoenixNova != null)
                    DrawPixelfxFrame(_vfxGodPhoenixNova, 216, 136, 4, 0, 7, p, b.Pos + new Vector2(0f, -6f), 0.72f, false, new Color(1f, 0.96f, 0.78f, pfxAlpha), 0.39f, 0.78f);
            }
            else if (b.Kind == "god_holy_wave")
            {
                // pixelfx melee/sword-slash: naturally curves convex-right ')' when flipH=false
                float pfxAlpha = p < 0.82f ? 0.98f : (1f - p) / 0.18f * 0.98f;
                float dir = b.Facing >= 0 ? 1f : -1f;
                Vector2 wc = b.Pos + new Vector2(dir * (10f + ease * 72f), 10f);
                if (_vfxGodHolyWave != null)
                    DrawPixelfxFrame(_vfxGodHolyWave, 136, 104, 4, 1, 8, p, wc, 0.92f, dir < 0, new Color(1f, 1f, 1f, pfxAlpha * 0.86f), 0.48f, 0.68f);
            }
            else if (b.Kind == "god_dragon_flame")
            {
                // pixelfx fire/fire-ring: crisp expanding pixel flame ring on the ground
                float pfxAlpha = p < 0.82f ? 0.84f : (1f - p) / 0.18f * 0.84f;
                if (_vfxGodDragonFlame != null)
                    DrawPixelfxFrame(_vfxGodDragonFlame, 224, 128, 6, 5, 30, p, b.Pos + new Vector2(0f, 14f), 0.78f, false, new Color(1f, 1f, 1f, pfxAlpha), 0.50f, 0.72f);
            }
            else if (b.Kind == "god_shadow_rend")
            {
                // pixelfx melee/claw-swipe (light=0): crisp crimson tear slashes, zero white glare
                float pfxAlpha = p < 0.82f ? 0.84f : (1f - p) / 0.18f * 0.84f;
                if (_vfxGodShadowRend != null)
                    DrawPixelfxFrame(_vfxGodShadowRend, 128, 96, 4, 1, 9, p, b.Pos + new Vector2(0f, 12f), 0.84f, b.Facing < 0, new Color(1f, 1f, 1f, pfxAlpha), 0.54f, 0.78f);
            }
            else if (b.Kind == "god_nightfall_fang")
            {
                // 暗夜星陨神匕专属：星紫残影突袭斩 + 星辉散射（修正 240x156 图集 120x52 UV 切片，零越界！）
                float pfxAlpha = p < 0.82f ? 0.84f : (1f - p) / 0.18f * 0.84f;
                if (_vfxPfxShadowDisc != null && p < 0.75f)
                    DrawPixelfxFrame(_vfxPfxShadowDisc, 120, 52, 2, 0, 4, p / 0.75f, b.Pos, 0.68f, b.Facing < 0, new Color(0.82f, 0.64f, 1f, pfxAlpha * 0.78f), 0.50f, 0.50f);
                if (_vfxGodShadowRend != null)
                    DrawPixelfxFrame(_vfxGodShadowRend, 128, 96, 4, 1, 9, p, b.Pos + new Vector2(0f, 10f), 0.80f, b.Facing < 0, new Color(0.76f, 0.62f, 1.18f, pfxAlpha), 0.54f, 0.78f);
            }
            else if (b.Kind == "god_dragon_cleave")
            {
                // 裂空龙皇神斧专属：熔金裂地重劈震波（修正 1440x1456 图集 288x208 UV 切片并贴地钳制！）
                float pfxAlpha = p < 0.80f ? 0.84f : (1f - p) / 0.20f * 0.84f;
                float clSurfY = _world.GetSurfaceYBelow(b.Pos.X, b.Pos.Y);
                Vector2 clPos = new(b.Pos.X, MathF.Min(clSurfY, SimulationWorld.GroundY - 2f));
                if (_vfxPfxQuake != null)
                    DrawPixelfxFrame(_vfxPfxQuake, 288, 104, 4, 3, 20, p, clPos, 0.70f, b.Facing < 0, new Color(1.15f, 0.86f, 0.48f, pfxAlpha), 0.50f, 0.95f);
                if (_vfxPfxGroundSlam != null)
                    DrawPixelfxFrame(_vfxPfxGroundSlam, 288, 208, 5, 6, 24, p, clPos, 0.66f, b.Facing < 0, new Color(1.08f, 0.92f, 0.68f, pfxAlpha * 0.88f), 0.50f, 0.90f);
            }
            else if (b.Kind == "god_star_burst")
            {
                // pixelfx arcane/mana-burst: crisp sky-cyan & gold starburst ring + twinkling pixel stars
                float pfxAlpha = p < 0.84f ? 0.84f : (1f - p) / 0.16f * 0.84f;
                if (_vfxGodStarBurst != null)
                    DrawPixelfxFrame(_vfxGodStarBurst, 208, 150, 5, 2, 18, p, b.Pos + new Vector2(0f, 14f), 0.74f, false, new Color(1f, 1f, 1f, pfxAlpha), 0.50f, 0.78f);
            }
            else if (b.Kind == "god_phoenix_nova")
            {
                // pixelfx impacts/crit-hit: crisp golden-coral starburst nova
                float pfxAlpha = p < 0.82f ? 0.86f : (1f - p) / 0.18f * 0.86f;
                if (_vfxGodPhoenixNova != null)
                    DrawPixelfxFrame(_vfxGodPhoenixNova, 216, 136, 4, 0, 8, p, b.Pos + new Vector2(0f, 8f), 0.80f, false, new Color(1f, 1f, 1f, pfxAlpha), 0.39f, 0.72f);
            }
            else if (b.Kind == "god_eclipse_siph")
            {
                // pixelfx melee/sword-slash (soft moonlit lilac-silver, light=0.02): airy translucent crescent
                float pfxAlpha = p < 0.82f ? 0.62f : (1f - p) / 0.18f * 0.62f;
                if (_vfxGodEclipseSiph != null)
                    DrawPixelfxFrame(_vfxGodEclipseSiph, 136, 104, 4, 1, 8, p, b.Pos + new Vector2(0f, 10f), 0.84f, b.Facing < 0, new Color(1f, 1f, 1f, pfxAlpha), 0.55f, 0.68f);
            }
            else if (b.Kind == "pet_hit_burst")
            {
                float fade = p < 0.72f ? 1f : (1f - p) / 0.28f;
                int lineCode = (int)MathF.Round(b.Radius);
                Color sparkTint = lineCode switch
                {
                    4 => new Color("#bae6fd"), // frost_dragon
                    5 => new Color("#fdba74"), // flame_tiger
                    2 => new Color("#fcd34d"), // stone_golem
                    1 => new Color("#67e8f9"), // water_fairy
                    _ => new Color("#e9d5ff")  // purple_moon
                };
                if (_vfxPfxBluntHit != null)
                    DrawPixelfxFrame(_vfxPfxBluntHit, 128, 88, 5, 1, 16, p, b.Pos + new Vector2(0f, 6f), 0.54f, b.Facing < 0, new Color(1f, 0.96f, 0.88f, fade * 0.86f), 0.50f, 0.68f);
                if (_vfxPfxHitSpark != null && p < 0.65f)
                    DrawPixelfxFrame(_vfxPfxHitSpark, 136, 80, 2, 0, 3, p / 0.65f, b.Pos + new Vector2(-b.Facing * 8f, -12f), 0.56f, b.Facing < 0, new Color(sparkTint.R, sparkTint.G, sparkTint.B, (1f - p / 0.65f) * 0.95f), 0.50f, 0.50f);
            }
            else if (b.Kind == "meteor")
            {
                float fade = p < 0.72f ? 1f : (1f - p) / 0.28f;
                Vector2 mGround = new(b.Pos.X, MathF.Min(b.Pos.Y, SimulationWorld.GroundY - 2f));
                if (_vfxPfxQuake != null)
                    DrawPixelfxFrame(_vfxPfxQuake, 288, 104, 4, 6, 22, p, mGround, 0.60f, false, new Color(1.10f, 0.88f, 0.72f, fade * 0.82f), 0.50f, 0.95f);
                if (_vfxPfxMeteor != null)
                    DrawPixelfxFrame(_vfxPfxMeteor, 272, 232, 7, 6, 26, p, mGround, 0.78f, false, new Color(1f, 1f, 1f, fade * 0.90f), 0.55f, 0.985f);
            }
            else if (b.Kind == "nova")
            {
                float fade = 1f - p;
                float rad = MathF.Max(48f, b.Radius) * (0.35f + ease * 0.75f);
                DrawPerspectiveEllipseFilled(b.Pos, rad * 0.75f, rad * 0.24f, new Color(1f, 0.86f, 0.38f, fade * 0.30f));
                if (_vfxGodPhoenixNova != null)
                    DrawPixelfxFrame(_vfxGodPhoenixNova, 216, 136, 4, 0, 8, p, b.Pos + new Vector2(0f, 8f), 0.86f, false, new Color(1f, 0.96f, 0.82f, fade * 0.92f), 0.39f, 0.72f);
            }
            else if (b.Kind is "boss_phase2" or "poise_break" or "boss_blink_warn" or "god_aegis" or "god_codex" or "god_banner")
            {
                float fade = 1f - p;
                if (b.Kind == "boss_phase2")
                {
                    bool arcaneP2 = b.Text.Contains("元素");
                    Vector2 p2Ground = new(b.Pos.X, MathF.Min(b.Pos.Y + 6f, SimulationWorld.GroundY - 2f));
                    if (arcaneP2 && _vfxGodStarBurst != null)
                        DrawPixelfxFrame(_vfxGodStarBurst, 208, 150, 5, 2, 18, p, p2Ground, 1.18f, false, new Color(0.74f, 0.88f, 1.15f, fade * 0.96f), 0.50f, 0.84f);
                    else if (_vfxGodDragonFlame != null)
                        DrawPixelfxFrame(_vfxGodDragonFlame, 224, 128, 6, 8, 30, p, p2Ground, 1.24f, false, new Color(1f, 0.55f, 0.55f, fade * 0.96f), 0.50f, 0.84f);
                    if (_vfxGodPhoenixNova != null && p < 0.7f)
                        DrawPixelfxFrame(_vfxGodPhoenixNova, 216, 136, 4, 0, 8, p / 0.7f, b.Pos + new Vector2(0f, -12f), 0.95f, false, arcaneP2 ? new Color(0.68f, 0.82f, 1.15f, (1f - p / 0.7f) * 0.85f) : new Color(1f, 0.48f, 0.42f, (1f - p / 0.7f) * 0.85f), 0.39f, 0.72f);
                }
                else if (b.Kind == "poise_break")
                {
                    if (_vfxHitImpact != null && p < 0.5f)
                        DrawVfxCentered(_vfxHitImpact, b.Pos + new Vector2(0f, -10f), 68f, 68f, false, new Color(1f, 0.95f, 0.65f, (1f - p * 2f) * 0.85f));
                    if (_vfxGodPhoenixNova != null)
                        DrawPixelfxFrame(_vfxGodPhoenixNova, 216, 136, 4, 0, 8, p, b.Pos + new Vector2(0f, 10f), 1.10f, false, new Color(1f, 0.96f, 0.65f, fade * 0.98f), 0.39f, 0.72f);
                }
                else if (b.Kind == "boss_blink_warn")
                {
                    // Handled directly at target surface via DrawEnemySprite (_vfxBlink + _vfxGodShadowRend, zero duplicate circle!)
                }
                else if (b.Kind == "god_aegis")
                {
                    if (_vfxGodStarBurst != null)
                        DrawPixelfxFrame(_vfxGodStarBurst, 208, 150, 5, 2, 18, p, b.Pos + new Vector2(0f, 14f), 0.98f, false, new Color(1f, 0.95f, 0.68f, fade * 0.96f), 0.50f, 0.78f);
                }
                else if (b.Kind == "god_codex")
                {
                    if (_vfxGodStarBurst != null)
                        DrawPixelfxFrame(_vfxGodStarBurst, 208, 150, 5, 2, 18, p, b.Pos + new Vector2(0f, 12f), 0.82f, false, new Color(0.78f, 0.94f, 1f, fade * 0.92f), 0.50f, 0.78f);
                }
                else if (b.Kind == "god_banner")
                {
                    if (_vfxGodStarBurst != null)
                        DrawPixelfxFrame(_vfxGodStarBurst, 208, 150, 5, 2, 18, p, b.Pos + new Vector2(0f, 10f), 0.92f, false, new Color(1f, 0.90f, 0.45f, fade * 0.94f), 0.50f, 0.78f);
                    DrawFlashStar4(b.Pos + new Vector2(0f, -34f - ease * 14f), 18f * fade + 6f, 4.5f, new Color("#f59e0b"), new Color("#fef9c3"), p * 2.2f);
                }
            }
            else if (b.Kind == "earth_charge")
            {
                float fade = 1f - p;
                var puffTex = _vfxPotWindPuff1 ?? _vfxPotWindPuff2;
                if (puffTex != null)
                    DrawSpriteAnchoredBottom(puffTex, b.Pos + new Vector2(0f, 4f), 96f * (1.1f - p * 0.35f), 28f, false, new Color(1f, 0.88f, 0.48f, fade * 0.75f));
            }
            else if (b.Kind == "star_nova")
            {
                float fade = p < 0.68f ? 1f : (1f - p) / 0.32f;
                float drawW = Math.Clamp(b.Radius * 1.08f, 68f, 128f) * (0.50f + ease * 0.52f);
                float drawH = drawW * (248f / 320f);
                Vector2 gPos = new(b.Pos.X, MathF.Min(b.Pos.Y, SimulationWorld.GroundY - 2f));
                if (_vfxPetMoonRing != null)
                    DrawSpriteAnchoredBottom(_vfxPetMoonRing, gPos, drawW, drawH, false, new Color(1f, 1f, 1f, fade * 0.76f));
            }
            else if (b.Kind == "pet_quake")
            {
                float fade = p < 0.70f ? 1f : (1f - p) / 0.30f;
                float rise = MathF.Min(1f, p * 4.5f);
                float drawW = Math.Clamp(b.Radius * 1.12f, 74f, 132f) * (0.58f + ease * 0.44f);
                float drawH = drawW * (240f / 320f) * (0.55f + 0.45f * rise);
                Vector2 gPos = new(b.Pos.X, MathF.Min(b.Pos.Y, SimulationWorld.GroundY - 2f));
                if (_vfxPetStoneQuake != null)
                    DrawSpriteAnchoredBottom(_vfxPetStoneQuake, gPos, drawW, drawH, b.Facing < 0, new Color(1f, 1f, 1f, fade * 0.78f));
            }
        }
    }

    private void DrawFloatingTexts()
    {
        foreach (var f in _floats)
        {
            Vector2 fPos = (f.PrevPos != Vector2.Zero && _renderInterpFrac < 0.999f)
                ? f.PrevPos.Lerp(f.Pos, _renderInterpFrac)
                : f.Pos;
            float alpha = Math.Clamp(f.TicksLeft / 16f, 0f, 1f) * 0.92f;
            float age = Math.Max(0, f.MaxTicks - f.TicksLeft);
            float pop = age < 6 ? (1.18f - age * 0.030f) : 1.0f;
            bool isMiss = f.Text.Contains("MISS") || f.Text.Contains("闪避");
            float basePt = isMiss ? 11.5f : 13.5f;
            int sz = Math.Clamp((int)(basePt * Math.Clamp(f.Scale, 0.85f, 1.65f) * pop), 11, 24);
            Color outline = new Color(0.08f, 0.03f, 0.02f, alpha * 0.82f);
            DrawString(_font, fPos + new Vector2(-1f, 0), f.Text, HorizontalAlignment.Left, -1, sz, outline);
            DrawString(_font, fPos + new Vector2(1f, 0), f.Text, HorizontalAlignment.Left, -1, sz, outline);
            DrawString(_font, fPos + new Vector2(0, -1f), f.Text, HorizontalAlignment.Left, -1, sz, outline);
            DrawString(_font, fPos + new Vector2(0, 1.2f), f.Text, HorizontalAlignment.Left, -1, sz, outline);
            DrawString(_font, fPos, f.Text, HorizontalAlignment.Left, -1, sz, new Color(f.Color.R, f.Color.G, f.Color.B, alpha));
        }
    }

    private void DrawHud()
    {
        if (_world.Players.Count == 0) return;
        string chName = SimulationWorld.GetChapterName(_world.CurrentChapter);
        bool isCoop = _world.Players.Count > 1;

        // 1. TOP-LEFT ORNATE PLAYER HUD FRAMES (compact 0.88x scale in 2P mode for generous top breathing room!)
        float hudScale = isCoop ? 0.88f : 1.0f;
        DrawPlayerUnitFrame(_world.Players[0], 10f, _hudPlayerHpTrail, false, chName, hudScale);
        if (isCoop)
        {
            DrawPlayerUnitFrame(_world.Players[1], 324f, _hudPlayer2HpTrail, true, "2P", hudScale);
            // Off-screen 2P directional indicator arrow
            for (int pi = 0; pi < _world.Players.Count; pi++)
            {
                var tp = _world.Players[pi];
                float sx = tp.Pos.X - _camX;
                if (sx < -24f || sx > 1304f)
                {
                    bool onLeft = sx < 0f;
                    float ax = onLeft ? 16f : 1144f;
                    float minAy = onLeft ? 140f : 316f;
                    float ay = Math.Clamp(tp.Pos.Y, minAy, 520f);
                    string tag = tp.State == HfState.Dead
                        ? (onLeft ? $"◀ {pi + 1}P 倒地!" : $"{pi + 1}P 倒地! ▶")
                        : (onLeft ? $"◀ {pi + 1}P" : $"{pi + 1}P ▶");
                    Color bg = tp.State == HfState.Dead ? new Color(0.65f, 0.12f, 0.12f, 0.90f) : new Color(0.14f, 0.24f, 0.42f, 0.88f);
                    DrawRoundedWarmPanel(new Rect2(ax, ay, 118f, 26f), bg, new Color("#fde047"));
                    DrawStringShadow(new Vector2(ax, ay + 18f), tag, 12, new Color("#fef08a"), HorizontalAlignment.Center, 118f);
                }
            }
        }
        if (_bossPhase2BannerTicks > 0)
        {
            float fadeOut = Math.Clamp(_bossPhase2BannerTicks / 24f, 0f, 1f);
            float fadeIn = Math.Clamp((150f - _bossPhase2BannerTicks + 1f) / 10f, 0f, 1f);
            float alpha = MathF.Min(fadeIn, fadeOut);
            float p2Y = (_world.StageCleared && !_world.IsSafeTown) ? 186f : 134f;
            Rect2 bRect = new(404f, p2Y, 472f, 44f);
            DrawRibbonBanner(bRect, new Color(1f, 1f, 1f, alpha));
            DrawStringShadow(new Vector2(bRect.Position.X + 28f, bRect.Position.Y + 28f), _bossPhase2BannerText, 16, new Color(1f, 0.92f, 0.55f, alpha), HorizontalAlignment.Center, bRect.Size.X - 56f);
        }

        // 2. HAND-PAINTED BRASS & RUBY GEAR SETTINGS MEDALLION at BtnHudGearRect (zero raw "设" circle!)
        {
            bool gearHov = BtnHudGearRect.HasPoint(_mousePos);
            if ((gearHov || _settingsMenuOpen) && _texSoftRadialGlow != null)
                DrawTextureRect(_texSoftRadialGlow, BtnHudGearRect.Grow(8f), false, new Color(1f, 0.86f, 0.36f, _settingsMenuOpen ? 0.45f : 0.32f));
            if (_texUiSettingsMedallion != null)
            {
                Color gearTint = _settingsMenuOpen
                    ? new Color(1.16f, 1.08f, 0.94f, 1f)
                    : (gearHov ? new Color(1.10f, 1.06f, 0.98f, 1f) : Colors.White);
                DrawTextureRect(_texUiSettingsMedallion, BtnHudGearRect, false, gearTint);
            }
        }

        if (_settingsMenuOpen)
        {
            DrawRect(new Rect2(0f, 0f, 1280f, 720f), new Color(0.03f, 0.02f, 0.01f, 0.62f));
            // Hand-painted 2011 Flash RPG carved mahogany & parchment settings window!
            if (_texUiSettingsPanel != null)
            {
                DrawTextureRect(_texUiSettingsPanel, new Rect2(SettingsPanelRect.Position + new Vector2(5f, 7f), SettingsPanelRect.Size), false, new Color(0f, 0f, 0f, 0.42f));
                DrawTextureRect(_texUiSettingsPanel, SettingsPanelRect, false);
            }
            else
            {
                DrawRoundedWarmPanel(SettingsPanelRect, new Color(0.92f, 0.85f, 0.72f, 0.98f), new Color("#8b5a2b"));
            }

            // Carved wooden top banner title + subtle hover glow aligned directly over painted close button on ui_settings_panel.png
            DrawStringShadow(new Vector2(SettingsPanelRect.Position.X, SettingsPanelRect.Position.Y + 67f), "冒险设置", 15, new Color("#fef08a"), HorizontalAlignment.Center, SettingsPanelRect.Size.X);
            if (BtnSettingsCloseRect.HasPoint(_mousePos))
                DrawArc(BtnSettingsCloseRect.GetCenter(), 14f, 0f, MathF.Tau, 20, new Color(1f, 0.92f, 0.48f, 0.90f), 1.8f);

            // 3 Game-Art Parchment Rows with Antique Brass & Glowing Crystal Gem Toggles (zero code-like rectangles!)
            DrawParchmentGemToggleRow(BtnHudInfHeroRect, "角色无限复活",
                _world.InfiniteHeroRevive ? "练习模式：阵亡3秒满血重生" : "原版规则：靠复活药/队友救援",
                _world.InfiniteHeroRevive, true, new Color("#22c55e"));
            DrawParchmentGemToggleRow(BtnHudPetSurvRect, "宠物生存模式",
                _world.PetSurvivalMode ? "参战受击并显示血条" : "无敌跟随 · 自动拾取",
                _world.PetSurvivalMode, true, new Color("#0ea5e9"));
            DrawParchmentGemToggleRow(BtnHudInfPetRect, "宠物无限复活",
                !_world.PetSurvivalMode ? "需先开启宠物生存模式" : (_world.InfinitePetRevive ? "原地倒计时4秒复活" : "阵亡休眠至过关"),
                _world.InfinitePetRevive && _world.PetSurvivalMode, _world.PetSurvivalMode, new Color("#a855f7"));

            // Carved wooden action buttons at the bottom of the parchment scroll
            DrawCarvedWoodButton(BtnHudSaveRect, "读取存档[F9]", false);
            DrawCarvedWoodButton(BtnHudLoadRect, "按键设置", false);
            DrawCarvedWoodButton(BtnHudReturnMapRect, "返回世界地图", false);
            DrawCarvedWoodButton(BtnHudReturnTownRect, "返回新手村", false);
            DrawCarvedWoodButton(BtnHudMuteAdjustedRect, _audioMuted ? "音效：关[F8]" : "音效：开[F8]", !_audioMuted);
            DrawCarvedWoodButton(BtnHudUpdateRect, HasDetectedRemoteUpdate ? "★发现新版" : "版本更新", HasDetectedRemoteUpdate);
        }

        // 3. TOP-RIGHT ORNATE BOSS MULTI-BAR HUD
        var boss = _world.Enemies.FirstOrDefault(e => e.IsBoss && !e.Dead);
        if (boss != null)
        {
            const int totalBars = 3;
            float totalRatio = Math.Clamp(boss.Hp / MathF.Max(1f, boss.MaxHp), 0f, 1f);
            float scaled = totalRatio * totalBars;
            int activeBarIdx = Math.Clamp((int)MathF.Ceiling(scaled), 1, totalBars);
            float barFrac = scaled - (activeBarIdx - 1);
            if (totalRatio <= 0f) barFrac = 0f;

            float trailScaled = Math.Clamp(_hudBossHpTrail, 0f, 1f) * totalBars;
            float trailFrac = Math.Clamp(trailScaled - (activeBarIdx - 1), barFrac, 1f);

            Color[] barColors = { new Color("#dc2626"), new Color("#f59e0b"), new Color("#22c55e") };
            Color currFill = barColors[activeBarIdx - 1];
            Color underFill = activeBarIdx > 1 ? barColors[activeBarIdx - 2] : new Color("#1a0c0e");

            float panelX = 776f, panelY = 4f, panelW = 492f, panelH = 123f;
            float barX = panelX + 68f, barY = panelY + 54f, barW = 282f, barH = 14f;
            Vector2 bCenter = new Vector2(1203.5f, 68f);

            var bossPortraitSheet = GetEnemySheet(boss);
            if (_texUiBossHud != null)
                DrawTextureRect(_texUiBossHud, new Rect2(panelX, panelY, panelW, panelH), false);

            Color effUnder = activeBarIdx > 1 ? new Color(underFill.R * 0.72f, underFill.G * 0.72f, underFill.B * 0.72f, 1f) : underFill;
            DrawGlossyBar(new Rect2(barX, barY, barW, barH), barFrac, trailFrac, effUnder, currFill);

            DrawCircle(bCenter, 24f, new Color("#240a0e"));
            if (bossPortraitSheet != null)
            {
                int bFrames = Math.Max(2, (int)MathF.Round(bossPortraitSheet.GetWidth() / (float)Math.Max(1, bossPortraitSheet.GetHeight())));
                float bfw = bossPortraitSheet.GetWidth() / (float)bFrames;
                float bfh = bossPortraitSheet.GetHeight();
                Rect2 bossSrc = new Rect2(bfw * 0.16f, bfh * 0.08f, bfw * 0.68f, bfh * 0.68f);
                DrawTextureRectRegion(bossPortraitSheet, new Rect2(bCenter.X - 19f, bCenter.Y - 19f, 38f, 38f), bossSrc);
            }
            DrawArc(bCenter, 24.5f, 0f, MathF.Tau, 28, new Color("#d4a24c"), 2.0f, true);

            Rect2 bossNamePlaque = new(barX - 2f, barY - 24f, barW + 4f, 18f);
            DrawChamferedPlaque(bossNamePlaque, 4f, new Color(0.16f, 0.08f, 0.04f, 0.82f));
            DrawChamferedOutline(bossNamePlaque, 4f, new Color(0.84f, 0.65f, 0.30f, 0.62f), 0.9f);
            DrawStringShadow(new Vector2(barX + 6f, barY - 10.5f), boss.Name, 13, new Color("#fef08a"));
            DrawStringShadow(new Vector2(barX, barY + 10.5f), $"{(int)boss.Hp}/{(int)boss.MaxHp}", 10, Colors.White, HorizontalAlignment.Center, barW);
            DrawStringShadow(new Vector2(barX + barW - 36f, barY - 10.5f), $"×{activeBarIdx}", 14, new Color("#fde047"));

            // Visible Boss Poise (韧性 / 破防虚弱) Bar directly beneath Boss HP bar!
            Rect2 poiseBg = new(barX, barY + barH + 5f, barW, 8f);
            DrawChamferedPlaque(poiseBg, 2.5f, new Color(0.10f, 0.05f, 0.03f, 0.88f));
            if (boss.ArmorBreakTicks > 0)
            {
                float abFrac = Math.Clamp(boss.ArmorBreakTicks / MathF.Max(1f, boss.ArmorBreakMaxTicks), 0f, 1f);
                DrawChamferedPlaque(new Rect2(poiseBg.Position.X + 1f, poiseBg.Position.Y + 1f, (poiseBg.Size.X - 2f) * abFrac, 6f), 2f, new Color("#fde047"));
                DrawStringShadow(new Vector2(barX, poiseBg.End.Y + 12f), $"★ 霸体击破 · 易伤虚弱 {boss.ArmorBreakTicks / 60f:0.0}s", 10, new Color("#fef08a"), HorizontalAlignment.Center, barW);
            }
            else
            {
                float pFrac = Math.Clamp(boss.BossPoise / 100f, 0f, 1f);
                if (pFrac > 0.01f)
                    DrawChamferedPlaque(new Rect2(poiseBg.Position.X + 1f, poiseBg.Position.Y + 1f, (poiseBg.Size.X - 2f) * pFrac, 6f), 2f, pFrac >= 0.70f ? new Color("#fb923c") : new Color("#eab308"));
            }
            DrawChamferedOutline(poiseBg, 2.5f, new Color(0.82f, 0.64f, 0.30f, 0.75f), 0.9f);

            if (boss.BossChannelTicks > 0)
            {
                float chPulse = 0.65f + 0.35f * MathF.Sin(Time.GetTicksMsec() * 0.022f);
                float warnY = boss.ArmorBreakTicks > 0 ? 104f : 89f;
                Rect2 warnRib = new(barX, warnY, barW, 17f);
                DrawChamferedPlaque(warnRib, 4f, new Color(0.72f, 0.14f, 0.08f, 0.86f * chPulse));
                DrawChamferedOutline(warnRib, 4f, new Color("#fde047"), 1.1f);
                DrawStringShadow(new Vector2(warnRib.Position.X, warnRib.Position.Y + 12.5f), "⚠ BOSS 蓄力中 · 技能打断破防", 10, new Color("#fef9c3"), HorizontalAlignment.Center, warnRib.Size.X);
            }
        }

        if (!_settingsMenuOpen)
        {
            DrawMinimap(boss != null);
            DrawQuickAccessToolbar();
        }

        // 4. CLEAN SIDE LOOT FEED (above right skill bar)
        DrawLootFeed();

        // 5. COMPACT UNIFIED STACKED 4x2 COMBAT HUD:
        //    1P on Bottom-Left, 2P on Bottom-Right; Top Row = 4 Skills, Bottom Row = 4 Item Belt Slots
        DrawUnifiedPlayerActionAndItemDock(_world.Players[0], 0);
        if (isCoop && _world.Players.Count > 1)
        {
            DrawUnifiedPlayerActionAndItemDock(_world.Players[1], 1);
        }
        DrawHoveredHudPotionTooltip();
    }

    private void DrawMinimap(bool hasBossHud)
    {
        float mw = 220f;
        float mh = 90f;
        float mx = 1280f - mw - 12f;
        float my = hasBossHud ? 129f : 51f;

        // Hand-painted carved mahogany & aged parchment cartographic scroll (440x188 -> 220x90)
        if (_texUiMinimapScroll != null)
        {
            if (_world.IsSafeTown)
            {
                // In Safe Town, render only the upper scroll plaque (src y=0..146) without the wave progress clasp
                DrawTextureRectRegion(_texUiMinimapScroll, new Rect2(mx, my + 4f, mw, 70f), new Rect2(0f, 0f, 440f, 146f));
                my += 4f;
            }
            else
            {
                DrawTextureRect(_texUiMinimapScroll, new Rect2(mx, my, mw, mh), false);
            }
        }
        else
        {
            DrawNineSliceTexture(_texUiDarkWoodPlaque, new Rect2(mx, my, mw, 70f), 32f, 12f);
        }

        string rawName = SimulationWorld.GetChapterName(_world.CurrentChapter);
        int dot = rawName.IndexOf('·');
        string shortName = dot >= 0 ? rawName[(dot + 1)..].Trim() : rawName;
        if (shortName.Contains('(')) shortName = shortName[..shortName.IndexOf('(')].Trim();
        if (!_world.IsSafeTown)
        {
            DrawStringShadow(new Vector2(mx + 14f, my + 18f), shortName, 10, new Color("#fef08a"), HorizontalAlignment.Left, mw - 68f);
            Color dFg = _world.CurrentDifficulty switch
            {
                StageDifficulty.Easy => new Color("#86efac"),
                StageDifficulty.Hard => new Color("#fed7aa"),
                StageDifficulty.Hell => new Color("#fca5a5"),
                _                    => new Color("#fde68a")
            };
            Rect2 dPill = new(mx + mw - 50f, my + 5.5f, 38f, 15f);
            DrawThreeSliceHoriz(_world.CurrentDifficulty == StageDifficulty.Hell ? _texUiBtnCrimson : _texUiBtnDark, dPill, 28f, 7f);
            DrawStringShadow(new Vector2(dPill.Position.X, dPill.Position.Y + 11.2f), SimulationWorld.GetDifficultyLabel(_world.CurrentDifficulty), 9, dFg, HorizontalAlignment.Center, dPill.Size.X);
        }
        else
        {
            DrawStringShadow(new Vector2(mx + 14f, my + 18f), shortName, 10, new Color("#fef08a"), HorizontalAlignment.Left, mw - 28f);
        }

        // Parchment map viewport inset inside painted scroll (src x=24..416, y=48..134 -> dst x+13..mw-26, y+23..+63)
        float ix = mx + 13f;
        float iy = my + 24f;
        float iw = mw - 26f;
        float ih = 38f;

        float sx = (iw - 6f) / _world.WorldWidth;
        float sy = (ih - 4f) / 400f;
        float MapX(float wx) => ix + 3f + Math.Clamp(wx, 0f, _world.WorldWidth) * sx;
        float MapY(float wy) => iy + 2f + Math.Clamp(wy - 200f, 0f, 400f) * sy;

        // Soft warm golden parchment highlight band for active camera viewport (zero 8-line L-brackets!)
        float camX0 = MapX(_camX);
        float camX1 = MathF.Min(ix + iw - 3f, camX0 + 1280f * sx);
        DrawRect(new Rect2(camX0, iy + 1f, MathF.Max(12f, camX1 - camX0), ih - 2f), new Color(1f, 0.94f, 0.72f, 0.34f));

        float gy = MapY(SimulationWorld.GroundY);
        DrawRect(new Rect2(ix + 3f, gy - 0.8f, iw - 6f, 1.6f), new Color(0.38f, 0.22f, 0.10f, 0.65f));
        foreach (var pl in _world.OneWayPlatforms)
        {
            float py = MapY(pl.Y);
            float px0 = MapX(pl.X), px1 = MapX(pl.X + pl.W);
            DrawRect(new Rect2(px0, py - 0.8f, MathF.Max(3f, px1 - px0), 1.6f), new Color(0.55f, 0.34f, 0.16f, 0.68f));
        }

        Vector2 portalPt = new(MapX(_world.IsSafeTown ? 1860f : (_world.WorldWidth - 88f)), gy - 3f);
        DrawFlashStar4(portalPt, 5.2f, 1.8f, _world.IsSafeTown ? new Color("#0284c7") : new Color("#d97706"), Colors.White, 0.4f);

        foreach (var e in _world.Enemies)
        {
            if (e.Dead) continue;
            Vector2 ep = new(MapX(e.Pos.X), MapY(e.Pos.Y + e.Height * 0.5f));
            if (e.IsBoss)
            {
                if (_texSoftRadialGlow != null)
                    DrawTextureRect(_texSoftRadialGlow, new Rect2(ep.X - 6f, ep.Y - 6f, 12f, 12f), false, new Color(0.95f, 0.18f, 0.18f, 0.75f));
                DrawFlashStar4(ep, 5.8f, 2.0f, new Color("#dc2626"), new Color("#fde047"), 0f);
            }
            else if (_texSoftRadialGlow != null)
            {
                DrawTextureRect(_texSoftRadialGlow, new Rect2(ep.X - 3.6f, ep.Y - 3.6f, 7.2f, 7.2f), false, new Color("#b91c1c"));
            }
        }

        for (int i = 0; i < _world.Players.Count; i++)
        {
            var p = _world.Players[i];
            Vector2 pp = new(MapX(p.Pos.X), MapY(p.Pos.Y + p.Height * 0.5f));
            Color pc = i == 0 ? new Color("#16a34a") : new Color("#2563eb");
            if (_texSoftRadialGlow != null)
                DrawTextureRect(_texSoftRadialGlow, new Rect2(pp.X - 5f, pp.Y - 5f, 10f, 10f), false, new Color(1f, 0.96f, 0.76f, 0.90f));
            DrawFlashStar4(pp, 4.8f, 1.8f, pc, Colors.White, 0f);
        }

        if (!_world.IsSafeTown)
        {
            string huntInfo = _world.StageCleared
                ? "本关已通关 · 按 [Enter] 返回地图"
                : (_world.ShowGoPrompt ? $"波次 {_world.CurrentWave}/{_world.TotalWaves} · 已清空" : $"波次 {_world.CurrentWave}/{_world.TotalWaves} · 剩余 {_world.AliveEnemyCount} 只");
            DrawStringShadow(new Vector2(mx + 14f, my + 84.2f), huntInfo, 10,
                _world.StageCleared ? new Color("#86efac") : (_world.ShowGoPrompt ? new Color("#fde047") : new Color("#f5ebd6")),
                HorizontalAlignment.Center, mw - 28f);
        }
    }

    private void DrawCircleIconButton(Rect2 rect, string glyph, Color fill, Color rim)
    {
        Vector2 c = rect.GetCenter();
        float r = rect.Size.X * 0.5f;
        DrawCircle(c + new Vector2(0, 2f), r, new Color(0, 0, 0, 0.45f));
        DrawCircle(c, r, fill);
        DrawArc(c, r, 0, MathF.Tau, 24, rim, 2.2f);
        DrawArc(c, r - 3f, 0, MathF.Tau, 24, new Color(rim.R, rim.G, rim.B, 0.45f), 1f);
        DrawStringShadow(new Vector2(c.X - 6.5f, c.Y + 5f), glyph, 13, new Color("#fef3c7"));
    }

    private void DrawRoundedWarmPanel(Rect2 r, Color fill, Color border)
    {
        float c = MathF.Min(9f, MathF.Min(r.Size.X, r.Size.Y) * 0.28f);
        DrawChamferedPlaque(new Rect2(r.Position + new Vector2(2.5f, 3.5f), r.Size), c, new Color(0.05f, 0.02f, 0.01f, 0.38f * fill.A));
        DrawChamferedPlaque(r, c, fill);
        DrawChamferedOutline(r, c, border, 1.9f);
        if (r.Size.X >= 36f && r.Size.Y >= 24f)
        {
            Rect2 inner = new(r.Position + new Vector2(3f, 3f), r.Size - new Vector2(6f, 6f));
            DrawChamferedOutline(inner, MathF.Max(2f, c - 2.5f), new Color(border.R, border.G, border.B, 0.36f * border.A), 1.0f);
        }
        if (r.Size.X >= 140f && r.Size.Y >= 48f)
        {
            Color stud = new(border.R, border.G, border.B, 0.85f * border.A);
            DrawCircle(r.Position + new Vector2(8f, 8f), 2.1f, stud);
            DrawCircle(new Vector2(r.End.X - 8f, r.Position.Y + 8f), 2.1f, stud);
            DrawCircle(new Vector2(r.Position.X + 8f, r.End.Y - 8f), 2.1f, stud);
            DrawCircle(r.End - new Vector2(8f, 8f), 2.1f, stud);
        }
    }

    private void DrawLootFeed()
    {
        if (_lootFeed.Count == 0) return;
        float baseY = 592f;
        for (int i = 0; i < _lootFeed.Count; i++)
        {
            var entry = _lootFeed[_lootFeed.Count - 1 - i];
            float alpha = Math.Clamp(entry.TicksLeft / 35f, 0f, 1f);
            float y = baseY - i * 24f;
            float w = Math.Clamp(entry.Text.Length * 11f + 32f, 118f, 240f);
            float x = 1264f - w;
            Rect2 lfR = new Rect2(x, y - 16f, w, 20f);
            DrawChamferedPlaque(lfR, 5f, new Color(0.16f, 0.10f, 0.05f, 0.80f * alpha));
            DrawChamferedOutline(lfR, 5f, new Color(0.78f, 0.60f, 0.30f, 0.62f * alpha), 1.0f);
            DrawCircle(new Vector2(x + 10f, y - 6f), 4f, new Color(entry.DotColor.R, entry.DotColor.G, entry.DotColor.B, alpha));
            DrawString(_font, new Vector2(x + 20f, y - 2f), entry.Text, HorizontalAlignment.Left, -1, 11, new Color(1f, 0.96f, 0.86f, alpha));
        }
    }

    private void DrawPlayerUnitFrame(PlayerEntity p, float ox, float hpTrail, bool isP2, string subLabel, float sc)
    {
        float panelW = 344f * sc;
        float panelH = 84f * sc;
        float panelY = 8f;
        Vector2 pCenter = new Vector2(ox + 48f * sc, panelY + 42f * sc);

        DrawCircle(pCenter, 27f * sc, isP2 ? new Color("#1c2636") : new Color("#2b170c"));
        var pSheet = p.IsFusionArmorVisible ? (GetFusionArmorSheet(p) ?? (p.Class == PlayerClass.Mage ? _sheetMage : _sheetSwordsman)) : (p.Class == PlayerClass.Mage ? _sheetMage : _sheetSwordsman);
        if (pSheet != null)
        {
            int portFrames = Math.Max(1, (int)MathF.Round(pSheet.GetWidth() / MathF.Max(1f, pSheet.GetHeight())));
            float fw = pSheet.GetWidth() / (float)portFrames;
            float fh = pSheet.GetHeight();
            Rect2 srcPortrait = new Rect2(fw * 0.16f, fh * 0.05f, fw * 0.68f, fh * 0.68f);
            DrawTextureRectRegion(pSheet, new Rect2(pCenter.X - 21f * sc, pCenter.Y - 22f * sc, 42f * sc, 42f * sc), srcPortrait);
        }

        if (_texUiPlayerHud != null)
        {
            Color frameTint = isP2 ? new Color(0.86f, 0.94f, 1.0f) : Colors.White;
            DrawTextureRect(_texUiPlayerHud, new Rect2(ox, panelY, panelW, panelH), false, frameTint);
        }

        // Glossy HP bar seated pixel-perfectly inside painted trough (with Low-HP <25% pulsing urgency)
        float hpR = Math.Clamp(p.Hp / MathF.Max(1f, p.MaxHp), 0f, 1f);
        float hpX = ox + 109f * sc, hpY = panelY + 28.3f * sc, hpW = 210f * sc, hpH = 9.4f * sc;
        bool lowHp = hpR > 0f && hpR < 0.25f;
        float urgPulse = 0.55f + 0.45f * MathF.Sin(Time.GetTicksMsec() * 0.018f);
        DrawGlossyBar(new Rect2(hpX, hpY, hpW, hpH), hpR, hpTrail, new Color("#1c0d0f"),
            lowHp ? new Color(0.95f, 0.14f + 0.20f * urgPulse, 0.14f) : new Color("#dc2626"));
        if (lowHp && _texSoftRadialGlow != null)
            DrawTextureRect(_texSoftRadialGlow, new Rect2(hpX - 6f, hpY - 4f, hpW + 12f, hpH + 8f), false, new Color(1f, 0.22f, 0.22f, 0.36f * urgPulse));
        {
            string hpTxt = $"{(int)p.Hp}/{(int)p.MaxHp}";
            int hpFs = sc < 0.95f ? 8 : 9;
            Vector2 hpBase = new(hpX, hpY + 8.5f * sc);
            Color hpOut = new(0.08f, 0.02f, 0.01f, 0.94f);
            DrawString(_font, hpBase + new Vector2(-1f, 0f), hpTxt, HorizontalAlignment.Center, hpW, hpFs, hpOut);
            DrawString(_font, hpBase + new Vector2(1f, 0f), hpTxt, HorizontalAlignment.Center, hpW, hpFs, hpOut);
            DrawString(_font, hpBase + new Vector2(0f, -1f), hpTxt, HorizontalAlignment.Center, hpW, hpFs, hpOut);
            DrawString(_font, hpBase + new Vector2(0f, 1f), hpTxt, HorizontalAlignment.Center, hpW, hpFs, hpOut);
            DrawString(_font, hpBase, hpTxt, HorizontalAlignment.Center, hpW, hpFs, lowHp ? new Color("#fecaca") : Colors.White);
        }

        // Glossy MP bar seated pixel-perfectly inside painted trough (with Low-MP <15% soft pulse)
        float mpR = Math.Clamp(p.Mp / MathF.Max(1f, p.MaxMp), 0f, 1f);
        float mpX = ox + 109f * sc, mpY = panelY + 46.3f * sc, mpW = 209.5f * sc, mpH = 9.4f * sc;
        bool lowMp = mpR < 0.15f;
        DrawGlossyBar(new Rect2(mpX, mpY, mpW, mpH), mpR, mpR, new Color("#0c1528"), new Color("#2563eb"));
        if (lowMp && _texSoftRadialGlow != null)
            DrawTextureRect(_texSoftRadialGlow, new Rect2(mpX - 5f, mpY - 3f, mpW + 10f, mpH + 6f), false, new Color(0.32f, 0.68f, 1f, 0.30f * urgPulse));
        DrawStringShadow(new Vector2(mpX, mpY + 8.5f * sc), $"{(int)p.Mp}/{(int)p.MaxMp}", sc < 0.95f ? 8 : 9, Colors.White, HorizontalAlignment.Center, mpW);

        // Slim EXP bar
        float expR = Math.Clamp((float)p.Exp / MathF.Max(1f, p.ExpNext), 0f, 1f);
        DrawRect(new Rect2(ox + 109f * sc, panelY + 62f * sc, 198f * sc, 4f * sc), new Color("#121f14"));
        DrawRect(new Rect2(ox + 109f * sc, panelY + 62f * sc, 198f * sc * expR, 4f * sc), new Color("#84cc16"));

        string header = isP2 ? (p.Name.StartsWith("2P", StringComparison.OrdinalIgnoreCase) ? p.Name : $"2P · {p.Name}") : $"{p.Name}  ·  {_world.SharedGold}G";
        float hdrW = 196f * sc;
        Rect2 hdrPill = new Rect2(ox + 106f * sc, panelY + 7f * sc, hdrW, 17f * sc);
        DrawChamferedPlaque(hdrPill, 4f, new Color(0.14f, 0.08f, 0.04f, 0.82f));
        DrawChamferedOutline(hdrPill, 4f, new Color("#9e7236"), 0.9f);
        DrawStringShadow(new Vector2(hdrPill.Position.X + 7f * sc, hdrPill.Position.Y + 12.5f * sc), header, sc < 0.95f ? 9 : 10, isP2 ? new Color("#bae6fd") : new Color("#fef08a"), HorizontalAlignment.Left, hdrW - 14f * sc);

        // Golden Level Gem Medallion
        Vector2 lvC = new Vector2(ox + 22f * sc, panelY + 66f * sc);
        DrawCircle(lvC, 12f * sc, new Color("#451a03"));
        DrawCircle(lvC, 10f * sc, isP2 ? new Color("#0369a1") : new Color("#b45309"));
        DrawArc(lvC, 10.5f * sc, 0, MathF.Tau, 20, new Color("#fde047"), 1.6f);
        DrawStringShadow(new Vector2(lvC.X - 10f * sc, lvC.Y + 3.8f * sc), $"{p.Level}", sc < 0.95f ? 9 : 10, new Color("#fef9c3"), HorizontalAlignment.Center, 20f * sc);

        // Standalone Miniature Pet Unit Frame seated directly beneath the Player Unit Frame:
        // Left = Hand-Painted Carved-Gold Circular Pet Portrait Medallion + Lv Badge; Right = Single-Trough Carved-Mahogany Pet HP Bar!
        var firstSp = p.ActiveSpirit;
        bool spDown = firstSp != null && firstSp.DownedTicks > 0;
        float chipAnchorY = panelY + panelH - 4f;
        if (firstSp != null)
        {
            float petTrail = isP2 ? _hudPet2HpTrail : _hudPet1HpTrail;
            bool petFlashing = firstSp.HitFlashTicks > 0;
            bool petWincing = !spDown && firstSp.HurtRecoilTicks > 0;

            // ui_hud_pet_panel.png is 362x68: rendered at 304x57.1 * sc (k = 0.83978 * sc), right-aligned flush with Hero Unit Frame (ox + 342 * sc)
            float petX = ox + 38f * sc;
            float petY = panelY + 81.5f * sc;
            float petW = 304f * sc;
            float petH = 57.1f * sc;
            float k = petW / 362f;
            Vector2 petPortC = new(petX + 39.1f * k, petY + 33.7f * k);

            // 1) Circular dark backdrop & corresponding Pet Portrait drawn BEHIND _texUiPetHud so the carved gold ring frames it cleanly!
            DrawCircle(petPortC, 19.6f * sc, isP2 ? new Color("#172334") : new Color("#26140a"));
            int evoIdx = Math.Clamp(firstSp.EvolutionForm - 1, 0, 3);
            Color iconMod = spDown
                ? new Color(0.55f, 0.48f, 0.42f, 0.62f)
                : (petFlashing ? new Color(1.52f, 1.38f, 1.28f, 1f) : Colors.White);
            float iconSz = 33.4f * sc;
            Rect2 iconDst = new(petPortC.X - iconSz * 0.48f, petPortC.Y - iconSz * 0.50f, iconSz, iconSz);
            if (petWincing && firstSp.LineId == "frost_dragon" && _texSpiritDragonSheets[evoIdx] != null)
            {
                var dSheet = _texSpiritDragonSheets[evoIdx]!;
                float fw = dSheet.GetWidth() / 7f, fh = dSheet.GetHeight();
                DrawTextureRectRegion(dSheet, iconDst, new Rect2(6f * fw + fw * 0.11f, fh * 0.12f, fw * 0.78f, fh * 0.78f), iconMod);
            }
            else if (petWincing && firstSp.LineId == "flame_tiger" && _texSpiritTigerSheets[evoIdx] != null)
            {
                var tSheet = _texSpiritTigerSheets[evoIdx]!;
                float fw = tSheet.GetWidth() / 9f, fh = tSheet.GetHeight();
                DrawTextureRectRegion(tSheet, iconDst, new Rect2(8f * fw + fw * 0.02f, fh * 0.16f, fw * 0.78f, fh * 0.78f), iconMod);
            }
            else
            {
                Texture2D? spTex = null;
                if (petWincing)
                {
                    spTex = (firstSp.IsHealer || firstSp.LineId == "water_fairy") ? _texSpiritWaterHurtForms[evoIdx]
                        : (firstSp.LineId == "stone_golem" ? _texSpiritStoneHurtForms[evoIdx] : _texSpiritMoonHurtForms[evoIdx]);
                }
                spTex ??= GetPetFormTexture(firstSp);
                if (spTex != null)
                {
                    float tw = spTex.GetWidth(), th = spTex.GetHeight();
                    DrawTextureRectRegion(spTex, iconDst, new Rect2(tw * 0.08f, th * 0.10f, tw * 0.84f, th * 0.84f), iconMod);
                }
            }

            // 2) Hand-Painted Carved-Mahogany & Golden Dragon-Filigree Companion Pet HUD Frame
            if (_texUiPetHud != null)
            {
                Color petFrameTint = petFlashing
                    ? new Color(1.22f, 1.14f, 0.96f, 1f)
                    : (isP2 ? new Color(0.86f, 0.94f, 1.0f, 1f) : Colors.White);
                DrawTextureRect(_texUiPetHud, new Rect2(petX, petY, petW, petH), false, petFrameTint);
            }
            else
            {
                DrawChamferedPlaque(new Rect2(petX + 34f * k, petY + 6f * k, petW - 36f * k, petH - 12f * k), 4.5f * sc, new Color("#26140a"));
            }

            // Subtle inner mode / revive-charge ring inside the circular gold bezel
            float innerRingR = 17.8f * sc;
            if (spDown && _world.InfinitePetRevive && firstSp.DownedTicks <= 240)
            {
                float prog = 1f - Math.Clamp(firstSp.DownedTicks / 240f, 0f, 1f);
                DrawArc(petPortC, innerRingR, -MathF.PI * 0.5f, -MathF.PI * 0.5f + prog * MathF.Tau, 24, new Color("#fde047"), 1.9f * sc, true);
            }
            else
            {
                Color spModeCol = spDown ? new Color(0.55f, 0.45f, 0.35f, 0.55f) : (p.SpiritMode switch
                {
                    SpiritMode.Attack => new Color(0.98f, 0.45f, 0.09f, 0.72f),
                    SpiritMode.Assist => new Color(0.22f, 0.74f, 0.97f, 0.72f),
                    _ => new Color(0.29f, 0.87f, 0.50f, 0.72f)
                });
                DrawArc(petPortC, innerRingR, 0f, MathF.Tau, 24, spModeCol, 1.25f * sc, true);
            }

            // 3) Top Pet Name & Tactical Mode Header Pill + Clickable Royal Fusion Action Pill ([R] 化铠)
            bool hasFusionBtn = IsRoyalFusionCapableLine(firstSp.LineId);
            string modeWord = p.SpiritMode switch { SpiritMode.Attack => "攻击", SpiritMode.Assist => "辅助", _ => "跟随" };
            string petHeader = $"{firstSp.Name} · {modeWord}";
            float pHdrW = (hasFusionBtn ? 133f : 172f) * sc;
            Rect2 pHdrPill = new(petX + 70f * k, petY + 4.8f * k, pHdrW, 14.2f * sc);
            DrawChamferedPlaque(pHdrPill, 3.5f * sc, new Color(0.14f, 0.08f, 0.04f, 0.84f));
            DrawChamferedOutline(pHdrPill, 3.5f * sc, new Color("#9e7236"), 0.85f);
            DrawStringShadow(new Vector2(pHdrPill.Position.X + 5f * sc, pHdrPill.Position.Y + 10.6f * sc), petHeader, sc < 0.95f ? 8 : 9,
                isP2 ? new Color("#bae6fd") : new Color("#fef08a"), HorizontalAlignment.Left, pHdrW - 10f * sc);
            if (hasFusionBtn)
                DrawPetHudFusionPill(p, firstSp, sc);

            // 4) Glossy Emerald Pet HP Bar seated pixel-perfectly inside the single carved trough (X=70.5..327.5, Y=26.8..39.8 in 362x68)
            float pBarX = petX + 70.5f * k;
            float pBarY = petY + 26.8f * k;
            float pBarW = 257.0f * k;
            float pBarH = 13.0f * k;
            DrawRect(new Rect2(pBarX, pBarY, pBarW, pBarH), new Color("#0c1811"));

            string centerHpTxt;
            Color hpTxtCol = Colors.White;
            if (p.IsPetFusionBusy)
            {
                bool isDrgFuse = p.FusionPetLineId == "frost_dragon";
                float fuseRatio = p.IsPetFusionCasting
                    ? Math.Clamp(p.FusionCastProgress01, 0.06f, 1f)
                    : Math.Clamp(p.FusionActiveTicks / (float)PlayerEntity.PetFusionActiveDurationTicks, 0f, 1f);
                Color fuseFill = isDrgFuse ? new Color("#0284c7") : new Color("#ea580c");
                Color fuseHi   = isDrgFuse ? new Color(0.78f, 0.96f, 1f, 0.45f) : new Color(1f, 0.92f, 0.72f, 0.45f);
                DrawRect(new Rect2(pBarX, pBarY, pBarW * fuseRatio, pBarH), fuseFill);
                if (fuseRatio > 0.01f)
                    DrawRect(new Rect2(pBarX, pBarY + 1f, pBarW * fuseRatio, 3.3f * sc), fuseHi);
                centerHpTxt = p.IsPetFusionCasting
                    ? $"无敌化铠升空中 {p.FusionCastTicks / 60f:0.0}s"
                    : $"{(isDrgFuse ? "冰龙化铠合体" : "猛虎化铠合体")} · {p.FusionActiveTicks / 60f:0.0}s";
                hpTxtCol = new Color("#fef9c3");
            }
            else if (!_world.PetSurvivalMode)
            {
                DrawRect(new Rect2(pBarX, pBarY, pBarW, pBarH), new Color("#0f766e"));
                DrawRect(new Rect2(pBarX, pBarY + 1f, pBarW, 3.3f * sc), new Color(0.75f, 1f, 0.94f, 0.38f));
                centerHpTxt = "无敌守护";
            }
            else if (spDown)
            {
                if (_world.InfinitePetRevive && firstSp.DownedTicks <= 240)
                {
                    float revProg = 1f - Math.Clamp(firstSp.DownedTicks / 240f, 0f, 1f);
                    DrawRect(new Rect2(pBarX, pBarY, pBarW * revProg, pBarH), new Color("#7e22ce"));
                    if (revProg > 0.01f)
                        DrawRect(new Rect2(pBarX, pBarY + 1f, pBarW * revProg, 3.3f * sc), new Color(0.95f, 0.82f, 1f, 0.40f));
                    centerHpTxt = $"复活充能 {firstSp.DownedTicks / 60f:0.0}s";
                }
                else
                {
                    centerHpTxt = "休眠待命";
                }
                hpTxtCol = new Color("#e9d5ff");
            }
            else
            {
                float pHpR = Math.Clamp(firstSp.Hp / MathF.Max(1f, firstSp.MaxHp), 0f, 1f);
                bool pLow = pHpR > 0f && pHpR < 0.25f;
                Color pFill = petFlashing
                    ? new Color("#fb923c")
                    : (pHpR > 0.50f ? new Color("#16a34a") : (pHpR > 0.25f ? new Color("#d97706") : new Color(0.92f, 0.16f + 0.18f * urgPulse, 0.16f)));
                DrawGlossyBar(new Rect2(pBarX, pBarY, pBarW, pBarH), pHpR, petTrail, new Color("#0c1811"), pFill);
                if (pLow && _texSoftRadialGlow != null)
                    DrawTextureRect(_texSoftRadialGlow, new Rect2(pBarX - 5f, pBarY - 3f, pBarW + 10f, pBarH + 6f), false, new Color(1f, 0.25f, 0.25f, 0.34f * urgPulse));
                centerHpTxt = $"{(int)MathF.Ceiling(firstSp.Hp)}/{(int)MathF.Round(firstSp.MaxHp)}";
                if (pLow) hpTxtCol = new Color("#fecaca");
            }

            int pHpFs = sc < 0.95f ? 8 : 9;
            Vector2 pHpBase = new(pBarX, pBarY + 9.2f * sc);
            Color pHpOut = new(0.05f, 0.08f, 0.03f, 0.95f);
            DrawString(_font, pHpBase + new Vector2(-1f, 0f), centerHpTxt, HorizontalAlignment.Center, pBarW, pHpFs, pHpOut);
            DrawString(_font, pHpBase + new Vector2(1f, 0f), centerHpTxt, HorizontalAlignment.Center, pBarW, pHpFs, pHpOut);
            DrawString(_font, pHpBase + new Vector2(0f, -1f), centerHpTxt, HorizontalAlignment.Center, pBarW, pHpFs, pHpOut);
            DrawString(_font, pHpBase + new Vector2(0f, 1f), centerHpTxt, HorizontalAlignment.Center, pBarW, pHpFs, pHpOut);
            DrawString(_font, pHpBase, centerHpTxt, HorizontalAlignment.Center, pBarW, pHpFs, hpTxtCol);

            // 5) Mini Golden Level Gem Medallion tucked at bottom-left of Pet Portrait (matching Hero's Lv medallion!)
            Vector2 pLvC = petPortC + new Vector2(-16.5f * sc, 13.5f * sc);
            DrawCircle(pLvC, 8.2f * sc, new Color("#451a03"));
            DrawCircle(pLvC, 6.8f * sc, isP2 ? new Color("#0369a1") : new Color("#b45309"));
            DrawArc(pLvC, 7.2f * sc, 0f, MathF.Tau, 18, new Color("#fde047"), 1.3f * sc);
            DrawStringShadow(new Vector2(pLvC.X - 8f * sc, pLvC.Y + 3.1f * sc), $"{firstSp.Level}", sc < 0.95f ? 7 : 8, new Color("#fef9c3"), HorizontalAlignment.Center, 16f * sc);

            chipAnchorY = petY + petH - 2f * sc;
        }

        // Compact active 30s Potion Buff chips + status/debuff chips below unit frame (shifted cleanly below Pet HP sub-bar!)
        float chipBaseX = ox + 106f * sc;
        float statusChipStartX = DrawHudActivePotionBuffChips(p, chipBaseX, chipAnchorY, sc);
        if (p.Statuses.Count > 0)
        {
            bool hasPotChips = statusChipStartX > chipBaseX + 2f;
            float sx = (hasPotChips && _world.Players.Count > 1) ? chipBaseX : statusChipStartX;
            float sy = (hasPotChips && _world.Players.Count > 1) ? (chipAnchorY + 18f * sc) : chipAnchorY;
            int shown = 0;
            foreach (var st in p.Statuses)
            {
                if (st.RemainingTicks <= 0 || shown >= 4) continue;
                (string tag, Color bg) = st.Type switch
                {
                    StatusType.Burn => ("灼", new Color("#c2410c")),
                    StatusType.Poison => ("毒", new Color("#4d7c0f")),
                    StatusType.Slow => ("缓", new Color("#0369a1")),
                    StatusType.Freeze => ("冻", new Color("#0284c7")),
                    StatusType.Stun => ("晕", new Color("#a16207")),
                    StatusType.Berserk => ("狂", new Color("#b91c1c")),
                    StatusType.ManaShield => ("盾", new Color("#1d4ed8")),
                    StatusType.SuperArmor => ("霸", new Color("#7c2d12")),
                    StatusType.Invulnerable => ("无", new Color("#ca8a04")),
                    _ => ("态", new Color("#6b4423"))
                };
                Rect2 chip = new(sx + shown * (42f * sc), sy, 38f * sc, 15f * sc);
                DrawChamferedPlaque(chip, 3f, bg);
                DrawChamferedOutline(chip, 3f, new Color("#fef08a"), 0.8f);
                DrawStringShadow(new Vector2(chip.Position.X, chip.Position.Y + 11.5f * sc), $"{tag}{Math.Max(1, (int)MathF.Ceiling(st.RemainingTicks / 60f))}s", sc < 0.95f ? 8 : 9, Colors.White, HorizontalAlignment.Center, chip.Size.X);
                shown++;
            }
        }
    }

    private void DrawParchmentGemToggleRow(Rect2 r, string label, string sub, bool isOn, bool enabled, Color gemColor)
    {
        // Warm parchment storybook ink text (no harsh boxes!)
        Color titleInk = enabled ? new Color("#3b2110") : new Color("#8c7a64");
        Color subInk = enabled ? new Color("#785538") : new Color("#a1907a");
        if (_font != null)
        {
            DrawString(_font, r.Position + new Vector2(4f, 19f), label, HorizontalAlignment.Left, -1, 14, titleInk);
            DrawString(_font, r.Position + new Vector2(4f, 35f), sub, HorizontalAlignment.Left, -1, 10, subInk);
        }

        // Antique engraved bronze medallion & inlaid crystal gem switch on the right
        Vector2 gc = new(r.End.X - 24f, r.Position.Y + 21f);
        // Outer recessed brass bezel
        DrawCircle(gc + new Vector2(0f, 1.5f), 14.5f, new Color(0.24f, 0.14f, 0.06f, 0.45f));
        DrawCircle(gc, 14f, new Color("#6b4423"));
        DrawCircle(gc, 11.5f, new Color("#c59b49"));
        DrawCircle(gc, 9.5f, new Color("#2c1b10"));

        if (enabled && isOn)
        {
            DrawCircle(gc, 8.8f, new Color(gemColor.R * 0.55f, gemColor.G * 0.55f, gemColor.B * 0.55f, 1f));
            DrawCircle(gc, 7.2f, gemColor);
            DrawCircle(gc + new Vector2(-2.2f, -2.5f), 2.8f, new Color(1f, 1f, 1f, 0.78f));
            DrawArc(gc, 13.8f, 0f, MathF.Tau, 24, new Color("#fde047"), 1.4f);
            DrawString(_font, new Vector2(gc.X - 36f, gc.Y + 4f), "开", HorizontalAlignment.Right, 18f, 11, new Color("#15803d"));
        }
        else
        {
            DrawCircle(gc, 7.6f, enabled ? new Color("#4a3b2c") : new Color("#6e6254"));
            DrawCircle(gc + new Vector2(-2f, -2f), 2.0f, new Color(1f, 1f, 1f, 0.18f));
            DrawString(_font, new Vector2(gc.X - 36f, gc.Y + 4f), "关", HorizontalAlignment.Right, 18f, 11, new Color("#785538"));
        }

        // Subtle sepia parchment divider rule below each row
        DrawLine(new Vector2(r.Position.X + 2f, r.End.Y + 3f), new Vector2(r.End.X - 2f, r.End.Y + 3f),
            new Color(0.58f, 0.42f, 0.24f, 0.36f), 1.1f);
    }

    private void DrawCarvedWoodButton(Rect2 r, string label, bool highlightStyle, bool enabled = true, bool dangerStyle = false)
    {
        bool hov = enabled && r.HasPoint(_mousePos);
        Texture2D? btnTex = !enabled
            ? _texUiBtnDisabled
            : (dangerStyle ? _texUiBtnCrimson : (highlightStyle ? _texUiBtnGold : _texUiBtnDark));
        Color mod = !enabled
            ? new Color(0.92f, 0.90f, 0.88f, 0.95f)
            : (hov ? new Color(1.12f, 1.08f, 0.98f, 1f) : Colors.White);

        if (_texSoftRadialGlow != null)
            DrawTextureRect(_texSoftRadialGlow, new Rect2(r.Position - new Vector2(3f, 1f), r.Size + new Vector2(6f, 6f)), false, new Color(0f, 0f, 0f, 0.28f));
        if (btnTex != null)
        {
            float cap = MathF.Min(18f, r.Size.Y * 0.48f);
            DrawThreeSliceHoriz(btnTex, r, 40f, cap, mod);
        }

        int btnFs = (r.Size.X < 60f && label.Length >= 3) ? 10 : ((r.Size.X < 92f && label.Length >= 5) ? 10 : ((r.Size.X < 84f && label.Length >= 4) ? 11 : 12));
        Color fg = !enabled ? new Color("#a8a096") : (dangerStyle ? new Color("#fee2e2") : (highlightStyle || hov ? new Color("#fef9c3") : new Color("#f7ebd2")));
        DrawStringShadow(new Vector2(r.Position.X + 3f, r.Position.Y + r.Size.Y * 0.67f), label, btnFs, fg, HorizontalAlignment.Center, MathF.Max(12f, r.Size.X - 6f));
    }

    private void DrawCompactTabPill(Rect2 r, string label, bool active, bool enabled = true)
    {
        bool hov = enabled && r.HasPoint(_mousePos);
        Rect2 drawR = active ? new Rect2(r.Position.X, r.Position.Y - 1.5f, r.Size.X, r.Size.Y + 1.5f) : r;
        Texture2D? tabTex = !enabled ? _texUiBtnDisabled : (active ? _texUiBtnGold : _texUiBtnDark);
        Color mod = !enabled ? new Color(0.90f, 0.88f, 0.86f, 0.92f) : (hov ? new Color(1.12f, 1.07f, 0.98f, 1f) : Colors.White);
        if (tabTex != null)
            DrawThreeSliceHoriz(tabTex, drawR, 38f, MathF.Min(14f, drawR.Size.Y * 0.45f), mod);

        int fs = drawR.Size.X < 52f && label.Length >= 3 ? 10 : 11;
        Color fg = !enabled ? new Color("#8e857c") : (active ? new Color("#fef08a") : (hov ? new Color("#fef3c7") : new Color("#e7d5b4")));
        DrawStringShadow(new Vector2(drawR.Position.X + 2f, drawR.Position.Y + drawR.Size.Y * 0.67f), label, fs, fg, HorizontalAlignment.Center, MathF.Max(10f, drawR.Size.X - 4f));
    }

    private void DrawChamferedPlaque(Rect2 r, float c, Color fill)
    {
        float cc = MathF.Min(c, MathF.Min(r.Size.X, r.Size.Y) * 0.4f);
        _plaqueBuf8[0] = new(r.Position.X + cc, r.Position.Y);
        _plaqueBuf8[1] = new(r.End.X - cc, r.Position.Y);
        _plaqueBuf8[2] = new(r.End.X, r.Position.Y + cc);
        _plaqueBuf8[3] = new(r.End.X, r.End.Y - cc);
        _plaqueBuf8[4] = new(r.End.X - cc, r.End.Y);
        _plaqueBuf8[5] = new(r.Position.X + cc, r.End.Y);
        _plaqueBuf8[6] = new(r.Position.X, r.End.Y - cc);
        _plaqueBuf8[7] = new(r.Position.X, r.Position.Y + cc);
        DrawColoredPolygon(_plaqueBuf8, fill);
    }

    private void DrawChamferedOutline(Rect2 r, float c, Color stroke, float width)
    {
        float cc = MathF.Min(c, MathF.Min(r.Size.X, r.Size.Y) * 0.4f);
        _plaqueBuf9[0] = new(r.Position.X + cc, r.Position.Y);
        _plaqueBuf9[1] = new(r.End.X - cc, r.Position.Y);
        _plaqueBuf9[2] = new(r.End.X, r.Position.Y + cc);
        _plaqueBuf9[3] = new(r.End.X, r.End.Y - cc);
        _plaqueBuf9[4] = new(r.End.X - cc, r.End.Y);
        _plaqueBuf9[5] = new(r.Position.X + cc, r.End.Y);
        _plaqueBuf9[6] = new(r.Position.X, r.End.Y - cc);
        _plaqueBuf9[7] = new(r.Position.X, r.Position.Y + cc);
        _plaqueBuf9[8] = new(r.Position.X + cc, r.Position.Y);
        DrawPolyline(_plaqueBuf9, stroke, width, true);
    }

    private (Color Primary, Color Accent, Color Glow) GetWeaponVisualPalette(ItemInstance item)
    {
        return item.Rarity switch
        {
            Rarity.Legend => (new Color("#f59e0b"), new Color("#fef08a"), new Color(1f, 0.42f, 0.10f, 0.55f)),
            Rarity.Epic => (new Color("#a855f7"), new Color("#e9d5ff"), new Color(0.76f, 0.34f, 1f, 0.48f)),
            Rarity.Rare => (new Color("#38bdf8"), new Color("#e0f2fe"), new Color(0.22f, 0.76f, 1f, 0.42f)),
            _ => (new Color("#cbd5e1"), new Color("#f8fafc"), new Color(0.9f, 0.94f, 1f, 0.25f))
        };
    }

    private Texture2D? GetWeaponTexture(ItemInstance item)
    {
        if (_texWpDragonStaff != null && (item.GodPassiveId == "dragon_charge_rush" || item.Name.Contains("苍龙")))
            return _texWpDragonStaff;
        return GetWeaponTexture(item.Category, item.Rarity);
    }

    private Texture2D? GetWeaponTexture(WeaponCategory cat, Rarity rarity = Rarity.Common) => cat switch
    {
        WeaponCategory.Sword => (EquipmentCatalog.GetRarityRank(rarity) >= 3 && _texWpSwordEpic != null) ? _texWpSwordEpic : _texWpSword,
        WeaponCategory.Greatsword => (EquipmentCatalog.GetRarityRank(rarity) >= 4 && _texWpGreatswordLegend != null) ? _texWpGreatswordLegend : _texWpGreatsword,
        WeaponCategory.Axe => _texWpAxe ?? _texWpGreatsword ?? _texWpGreatswordLegend ?? _texWpSword,
        WeaponCategory.DualBlades => _texWpDualBlades ?? _texWpSword,
        WeaponCategory.Dagger => _texWpDagger ?? _texWpDualBlades ?? _texWpSword,
        WeaponCategory.Shield => _texWpShield,
        WeaponCategory.Wand => _texWpWand,
        WeaponCategory.Tome => _texWpTome,
        WeaponCategory.OrbFocus => _texWpOrbFocus ?? _texGemMag ?? _texWpTome,
        WeaponCategory.Staff => (EquipmentCatalog.GetRarityRank(rarity) >= 3 && _texWpStaffLegend != null) ? _texWpStaffLegend : _texWpStaff,
        WeaponCategory.Scythe => _texWpScythe ?? _texWpStaff,
        WeaponCategory.Banner => _texWpBanner ?? _texWpShield,
        _ => _texWpSword
    };

    private Texture2D? GetHelmetIconTexture(Rarity rarity, ArmorClass ac = ArmorClass.None)
    {
        if (ac == ArmorClass.Cloth && _eqHelmetCloth != null) return _eqHelmetCloth;
        return rarity switch
        {
            Rarity.Common   => _texHelmetT1 ?? _eqHelmet,
            Rarity.Uncommon => _texHelmetT2 ?? _texHelmetT1 ?? _eqHelmet,
            Rarity.Rare     => _texHelmetT2 ?? _eqHelmet,
            Rarity.Epic     => _texHelmetT3 ?? _eqHelmet,
            Rarity.Legend   => _texHelmetT4 ?? _eqHelmet,
            Rarity.Mythic   => _texHelmetT4 ?? _eqHelmet,
            _               => _eqHelmet
        };
    }

    private void DrawItemMiniIcon(ItemInstance item, Vector2 pos, float scale = 1f, float rotRad = 0f, bool gripPivot = false, Rarity? edgeGlowRarity = null, float edgeGlowPulse = 1f, bool flipH = false)
    {
        var (pri, acc, glow) = GetWeaponVisualPalette(item);
        Color dark = new Color("#1e1b2e");
        Color gold = new Color("#f59e0b");

        if (item.Slot == EquipSlot.Weapon)
        {
            var tex = GetWeaponTexture(item);
            if (tex != null)
            {
                Vector2 tSz = tex.GetSize();
                float targetH = item.Category switch
                {
                    WeaponCategory.Greatsword => 44f,
                    WeaponCategory.Axe => 43f,
                    WeaponCategory.Staff => 46f,
                    WeaponCategory.Scythe => 44f,
                    WeaponCategory.Banner => 42f,
                    WeaponCategory.DualBlades => 38f,
                    WeaponCategory.Sword => 34f,
                    WeaponCategory.Dagger => 29f,
                    WeaponCategory.Wand => 30f,
                    WeaponCategory.Shield => 22f,
                    WeaponCategory.Tome => 20f,
                    WeaponCategory.OrbFocus => 25f,
                    _ => 30f
                } * scale;
                float drawW = targetH * (tSz.X / MathF.Max(1f, tSz.Y));
                float drawH = targetH;

                // Pivot at grip (~76% down) when held in hand, or centered when floating on ground / Shield / Tome
                float pivotY = (gripPivot && item.Category is not (WeaponCategory.Shield or WeaponCategory.Tome or WeaponCategory.OrbFocus))
                    ? drawH * 0.78f
                    : drawH * 0.50f;

                var xform = new Transform2D(rotRad, pos) * Transform2D.Identity.Scaled(new Vector2(flipH ? -1f : 1f, 1f));
                DrawSetTransformMatrix(_activeWorldXf * xform);

                // Keep crisp hand-drawn colors intact, adding subtle warm/violet/ice tint only when rarity diverges
                Color mod = Colors.White;
                if (item.Rarity == Rarity.Legend && item.Category != WeaponCategory.Greatsword)
                    mod = new Color(1.08f, 0.96f, 0.80f, 1f);
                else if (item.Rarity == Rarity.Epic && item.Category != WeaponCategory.Tome)
                    mod = new Color(1.02f, 0.90f, 1.12f, 1f);

                // Per-rarity luminous silhouette edge glow right around the weapon contour!
                if (edgeGlowRarity.HasValue)
                {
                    Rarity er = edgeGlowRarity.Value;
                    (Color gCol, float gRad, float gAlpha) = er switch
                    {
                        Rarity.Legend => (new Color(1f, 0.72f, 0.14f, 1f), 3.4f * edgeGlowPulse, 0.78f),
                        Rarity.Epic   => (new Color(0.80f, 0.40f, 1f, 1f), 2.7f * edgeGlowPulse, 0.68f),
                        Rarity.Rare   => (new Color(0.28f, 0.82f, 1f, 1f), 2.1f, 0.55f),
                        _             => (new Color(0.95f, 0.97f, 1f, 1f), 1.4f, 0.34f)
                    };
                    // 6-direction silhouette halo so the exact edge of the blade/staff/shield glows cleanly!
                    Color glowTint = new Color(gCol.R * 2.2f, gCol.G * 2.2f, gCol.B * 2.2f, gAlpha);
                    for (int k = 0; k < 6; k++)
                    {
                        float a = k * MathF.Tau / 6f;
                        float ox = MathF.Cos(a) * gRad;
                        float oy = MathF.Sin(a) * gRad;
                        DrawTextureRect(tex, new Rect2(-drawW * 0.5f + ox, -pivotY + oy, drawW, drawH), false, glowTint);
                    }
                }
                DrawTextureRect(tex, new Rect2(-drawW * 0.5f, -pivotY, drawW, drawH), false, mod);
                DrawSetTransformMatrix(_activeWorldXf);
                return;
            }
        }

        Texture2D? eqTex = item.Slot switch
        {
            EquipSlot.Helmet => GetHelmetIconTexture(item.Rarity, item.ArmorClass),
            EquipSlot.Armor  => item.ArmorClass == ArmorClass.Cloth ? (_eqArmorCloth ?? _eqArmor)
                              : (item.ArmorClass == ArmorClass.Light ? (_eqArmorLight ?? _eqArmor) : _eqArmor),
            EquipSlot.Cape   => _eqCape,
            EquipSlot.Boots  => item.ArmorClass == ArmorClass.Cloth ? (_eqBootsCloth ?? _eqBoots) : _eqBoots,
            EquipSlot.Necklace => _eqNecklace ?? _eqRing,
            EquipSlot.Talisman => _eqTalisman ?? _eqRing,
            _                  => _eqRing
        };
        if (eqTex != null)
        {
            Vector2 tSz = eqTex.GetSize();
            float targetH = 30f * scale;
            float drawW = targetH * (tSz.X / MathF.Max(1f, tSz.Y));
            float drawH = targetH;
            var eqXform = new Transform2D(rotRad * 0.35f, pos);
            DrawSetTransformMatrix(_activeWorldXf * eqXform);

            if (edgeGlowRarity.HasValue)
            {
                Rarity er = edgeGlowRarity.Value;
                (Color gCol, float gRad, float gAlpha) = er switch
                {
                    Rarity.Legend => (new Color(1f, 0.72f, 0.14f, 1f), 3.0f * edgeGlowPulse, 0.72f),
                    Rarity.Epic   => (new Color(0.80f, 0.40f, 1f, 1f), 2.4f * edgeGlowPulse, 0.62f),
                    Rarity.Rare   => (new Color(0.28f, 0.82f, 1f, 1f), 1.9f, 0.50f),
                    _             => (new Color(0.95f, 0.97f, 1f, 1f), 1.2f, 0.30f)
                };
                Color glowTint = new Color(gCol.R * 2.1f, gCol.G * 2.1f, gCol.B * 2.1f, gAlpha);
                for (int k = 0; k < 6; k++)
                {
                    float a = k * MathF.Tau / 6f;
                    DrawTextureRect(eqTex, new Rect2(-drawW * 0.5f + MathF.Cos(a) * gRad, -drawH * 0.5f + MathF.Sin(a) * gRad, drawW, drawH), false, glowTint);
                }
            }
            Color eqMod = item.SetId switch
            {
                "frost_mystic"    => new Color(0.66f, 0.88f, 1.18f, 1f),
                "blood_shadow"    => new Color(1.12f, 0.78f, 0.82f, 1f),
                "beast_sovereign" => new Color(0.84f, 1.08f, 0.86f, 1f),
                "sky_knight"      => new Color(0.92f, 1.00f, 1.12f, 1f),
                _                 => Colors.White
            };
            DrawTextureRect(eqTex, new Rect2(-drawW * 0.5f, -drawH * 0.5f, drawW, drawH), false, eqMod);
            DrawSetTransformMatrix(_activeWorldXf);
            return;
        }
        DrawCircle(pos, 8f * scale, GetRarityColor(item.Rarity));
    }

    private void DrawEquippedWeaponOverlay(PlayerEntity p, Vector2 heroFoot, int frameIdx, bool flipH, float tiltRad, float animT)
    {
        var lo = p.Loadouts[p.ActiveLoadoutIndex];
        ItemInstance? mainItem = lo.IsTwoHanded
            ? _world.SharedInventory.FirstOrDefault(x => x.Uuid == lo.TwoHandUuid)
            : _world.SharedInventory.FirstOrDefault(x => x.Uuid == lo.RightHandUuid);
        ItemInstance? offItem = lo.IsTwoHanded
            ? null
            : _world.SharedInventory.FirstOrDefault(x => x.Uuid == lo.LeftHandUuid);

        float dir = flipH ? -1f : 1f;
        float shimmer = 0.72f + 0.28f * MathF.Sin(animT * 1.8f);

        // 1. Main-Hand or Two-Handed Weapon anchored accurately to each of the 5 animation frames!
        if (mainItem != null)
        {
            Vector2 localOff;
            float baseAng;
            if (p.Class == PlayerClass.Swordsman)
            {
                (localOff, baseAng) = frameIdx switch
                {
                    1 => (new Vector2(11f, -18f), 0.72f),
                    2 => (new Vector2(13f, -24f), 0.56f),
                    3 => (new Vector2(-15f, -34f), -0.48f),
                    4 => (new Vector2(21f, -26f), 1.24f),
                    5 => (new Vector2(10f, -19f), 0.56f),
                    _ => (new Vector2(11f, -18f), 0.62f)
                };
            }
            else
            {
                (localOff, baseAng) = frameIdx switch
                {
                    1 => (new Vector2(10f, -18f), 0.62f),
                    2 => (new Vector2(12f, -21f), 0.48f),
                    3 => (new Vector2(-15f, -28f), -0.42f),
                    4 => (new Vector2(18f, -24f), 1.18f),
                    5 => (new Vector2(9f, -18f), 0.50f),
                    _ => (new Vector2(8f, -16f), 0.54f)
                };
            }

            Vector2 wPos = heroFoot + new Vector2(localOff.X * dir, localOff.Y);
            bool isDragonStaffArt = mainItem.GodPassiveId == "dragon_charge_rush" || mainItem.Name.Contains("苍龙");
            float artAngOff = isDragonStaffArt ? -0.785f : 0f;
            float wRot = flipH ? (-(baseAng + artAngOff) + tiltRad) : ((baseAng + artAngOff) + tiltRad);
            float glintRot = flipH ? (-baseAng + tiltRad) : (baseAng + tiltRad);
            float wScale = mainItem.HandType == HandType.TwoHand ? 1.18f : 1.00f;
            bool asymFlip = flipH && (isDragonStaffArt || mainItem.Category is WeaponCategory.Scythe or WeaponCategory.Banner or WeaponCategory.DualBlades or WeaponCategory.Dagger);

            DrawItemMiniIcon(mainItem, wPos, wScale, wRot, gripPivot: true, flipH: asymFlip);
            // In-world DualBlades visibly wields a synchronized 2nd blade in the off-hand during idle, run & attack!
            if (mainItem.Category == WeaponCategory.DualBlades)
            {
                (Vector2 offBLocal, float offBAng) = frameIdx switch
                {
                    1 => (new Vector2(-11f, -18f), -0.64f),
                    2 => (new Vector2(-13f, -20f), -0.52f),
                    3 => (new Vector2(14f, -28f), 0.44f),
                    4 => (new Vector2(-18f, -24f), -1.16f),
                    _ => (new Vector2(-10f, -17f), -0.58f)
                };
                Vector2 b2Pos = heroFoot + new Vector2(offBLocal.X * dir, offBLocal.Y);
                float b2Rot = flipH ? (-offBAng + tiltRad) : (offBAng + tiltRad);
                DrawItemMiniIcon(mainItem, b2Pos, 1.06f, b2Rot, gripPivot: true, flipH: !flipH);
            }
            // Restrained blade-edge enhancement glint (zero circular blobs or light pollution)
            if (mainItem.EnhanceLevel >= 5 || mainItem.Rarity >= Rarity.Legend)
            {
                Color edgeCol = mainItem.EnhanceLevel >= 9
                    ? new Color(1f, 0.72f, 0.28f, 0.34f)
                    : (mainItem.EnhanceLevel >= 7
                        ? new Color(0.82f, 0.56f, 1f, 0.30f)
                        : new Color(0.45f, 0.86f, 1f, 0.26f));
                Vector2 tipDir = new Vector2(MathF.Sin(glintRot), -MathF.Cos(glintRot));
                float bladeLen = mainItem.HandType == HandType.TwoHand ? 28f : 20f;
                Vector2 bStart = wPos + tipDir * 6f;
                Vector2 bEnd = wPos + tipDir * bladeLen;
                DrawLine(bStart, bEnd, new Color(edgeCol.R, edgeCol.G, edgeCol.B, edgeCol.A * shimmer), 1.8f, true);
                float travel = 0.25f + 0.65f * (0.5f + 0.5f * MathF.Sin(animT * 1.4f));
                Vector2 glintPos = bStart.Lerp(bEnd, travel);
                float gr = 3.4f * shimmer;
                Vector2 perpDir = new Vector2(-tipDir.Y, tipDir.X);
                Color gCol = new Color(1f, 1f, 1f, 0.62f * shimmer);
                DrawLine(glintPos - tipDir * gr, glintPos + tipDir * gr, gCol, 1.2f, true);
                DrawLine(glintPos - perpDir * (gr * 0.75f), glintPos + perpDir * (gr * 0.75f), gCol, 1.2f, true);
            }
        }

        // 2. Off-Hand Shield / Floating Tome / Dual-Wield Blade (only when NOT using a 2H weapon!)
        if (offItem != null)
        {
            Vector2 offLocal;
            float offAng = 0f;
            if (p.Class == PlayerClass.Swordsman)
            {
                offLocal = frameIdx switch
                {
                    1 => new Vector2(-10f, -18f),
                    2 => new Vector2(-11f, -19f),
                    3 => new Vector2(14f, -20f),
                    4 => new Vector2(-4f, -22f),
                    _ => new Vector2(-10f, -18f)
                };
                if (offItem.Category == WeaponCategory.Sword) offAng = flipH ? 0.65f : -0.65f;
            }
            else
            {
                float floatBob = MathF.Sin(animT * 1.5f) * 3f;
                offLocal = frameIdx switch
                {
                    3 => new Vector2(17f, -18f + floatBob),
                    4 => new Vector2(13f, -36f + floatBob),
                    _ => new Vector2(18f, -29f + floatBob)
                };
            }
            if (offItem.Category == WeaponCategory.Banner)
            {
                offLocal = new Vector2(-14f, -30f);
                offAng = (flipH ? 0.08f : -0.08f) + MathF.Sin(animT * 2.2f) * 0.06f;
            }
            Vector2 oPos = heroFoot + new Vector2(offLocal.X * dir, offLocal.Y);
            float offScale = offItem.Category == WeaponCategory.Banner ? 1.12f : (offItem.Category == WeaponCategory.Shield ? 1.00f : 0.95f);
            DrawItemMiniIcon(offItem, oPos, offScale, offAng, gripPivot: offItem.Category == WeaponCategory.Sword, flipH: flipH && offItem.Category == WeaponCategory.Banner);
        }
    }



    private void DrawFlashStar4(Vector2 center, float outerR, float innerR, Color outerCol, Color coreCol, float rotRad = 0f)
    {
        if (outerR <= 1f || _texStarSpark == null) return;
        float sz = outerR * 2.35f;
        DrawVfxCentered(_texStarSpark, center, sz, sz, false, outerCol, rotRad);
        DrawVfxCentered(_texStarSpark, center, sz * 0.60f, sz * 0.60f, false, coreCol, rotRad);
    }

    private void DrawFlashCrescentArc(Vector2 center, float radius, float thickness, float startAng, float endAng, int segs, Color col, float maxY = SimulationWorld.GroundY - 2f)
    {
        if (thickness <= 0.5f || _texSoftSlashArc == null) return;
        float midAng = (startAng + endAng) * 0.5f;
        float sz = (radius + thickness * 0.5f) * 2.1f;
        Vector2 drawCenter = new(center.X, MathF.Min(center.Y, maxY - sz * 0.32f));
        DrawVfxCentered(_texSoftSlashArc, drawCenter, sz, sz, false, col, midAng);
    }

    private void DrawFlashBeamPillar(Vector2 basePos, float halfW, float height, Color outerCol, Color midCol, Color coreCol)
    {
        if (height <= 2f || halfW <= 0.5f || _texSoftRadialGlow == null) return;
        Vector2 colCenter = basePos + new Vector2(0f, -height * 0.48f);
        DrawVfxCentered(_texSoftRadialGlow, colCenter, halfW * 3.4f, height * 1.18f, false, outerCol);
        DrawVfxCentered(_texSoftRadialGlow, colCenter, halfW * 2.1f, height * 1.06f, false, midCol);
        DrawVfxCentered(_texSoftRadialGlow, basePos + new Vector2(0f, -height * 0.44f), halfW * 0.95f, height * 0.96f, false, coreCol);
    }

    private void DrawPerspectiveEllipseFilled(Vector2 center, float rx, float ry, Color col)
    {
        if (rx < 1.5f || ry < 1.5f || _texSoftRadialGlow == null) return;
        DrawTextureRect(_texSoftRadialGlow, new Rect2(center.X - rx * 1.08f, center.Y - ry * 1.08f, rx * 2.16f, ry * 2.16f), false, col);
    }

    private void DrawStageFailedModal()
    {
        DrawRect(new Rect2(0, 0, 1280, 720), new Color(0.05f, 0.02f, 0.02f, 0.68f));
        Rect2 panel = new(370f, 190f, 540f, 340f);
        if (_texUiModalFrame != null)
        {
            DrawTextureRect(_texUiModalFrame, new Rect2(panel.Position + new Vector2(6f, 8f), panel.Size), false, new Color(0f, 0f, 0f, 0.50f));
            DrawTextureRect(_texUiModalFrame, panel, false);
        }
        else
        {
            DrawRoundedWarmPanel(panel, new Color(0.18f, 0.09f, 0.06f, 0.97f), new Color("#d9a94e"));
        }
        DrawStringShadow(new Vector2(450f, 228f), "全员阵亡 · 挑战失败", 20, new Color("#fef08a"), HorizontalAlignment.Center, 380f);
        Rect2 failCloseR = new(854f, 222f, 40f, 40f);
        if (failCloseR.HasPoint(_mousePos))
            DrawArc(failCloseR.GetCenter(), 18f, 0f, MathF.Tau, 22, new Color(1f, 0.92f, 0.48f, 0.88f), 2.0f);
        DrawString(_font, new Vector2(436f, 326f), "全员力竭阵亡（未携带或未就绪复活药水）", HorizontalAlignment.Center, 408f, 15, new Color("#7f1d1d"));
        DrawString(_font, new Vector2(436f, 358f), "（可在顶部「设」设置面板中随时开启无限复活）", HorizontalAlignment.Center, 408f, 12, new Color("#5c3317"));
        DrawCarvedWoodButton(BtnFailRetryRect, "重开本关 [Enter]", true);
        DrawCarvedWoodButton(BtnFailTownRect, "返回原色村 [Esc]", false);
    }

    private void DrawStringShadow(Vector2 pos, string text, int fontSize, Color color, HorizontalAlignment align = HorizontalAlignment.Left, float width = -1f)
    {
        DrawString(_font, pos + new Vector2(1.2f, 1.2f), text, align, width, fontSize, new Color(0f, 0f, 0f, 0.82f));
        DrawString(_font, pos, text, align, width, fontSize, color);
    }

    private void DrawTitleScreen()
    {
        if (_texUiTitleScreen != null)
        {
            DrawTextureRect(_texUiTitleScreen, new Rect2(0, 0, 1280, 720), false);
        }
        else
        {
            DrawBackground(0f);
            DrawRect(new Rect2(0, 0, 1280, 720), new Color(0.04f, 0.07f, 0.14f, 0.52f));
        }

        // Top Winged Golden Crest Title (30pt fitted cleanly inside 260px winged crest banner!)
        DrawString(_font, new Vector2(512f, 126f), "冒险王之神兵传奇", HorizontalAlignment.Center, 260f, 30, new Color("#5c1d06"));
        DrawString(_font, new Vector2(510f, 124f), "冒险王之神兵传奇", HorizontalAlignment.Center, 260f, 30, new Color("#fef3c7"));

        // Left & Right Hand-Painted Arched Pedestals for Swordsman & Mage
        DrawClassCard(146f, 206f, PlayerClass.Swordsman, _sheetSwordsman, "疾风剑圣", "单手剑盾 / 双手巨剑", "重斩 · 旋风斩 · 突刺 · 大地崩坏");
        DrawClassCard(834f, 206f, PlayerClass.Mage, _sheetMage, "星灵法师", "短杖魔典 / 虚空法杖", "地突 · 豪火柱 · 闪现 · 星轮");

        // Bottom Carved Bronze Center Plaque: keep 1P/2P toggle anchored over the painted bronze plaque (526,608,228,34)!
        Rect2 modeRect = GetTitleModeRect();
        if (modeRect.HasPoint(_mousePos))
            DrawChamferedOutline(modeRect, 6f, new Color("#fde047"), 1.6f);
        string modeText = _coopMode ? "双人同屏 (2P) · 点击切换" : "单人冒险 (1P) · 点击切换";
        DrawStringShadow(new Vector2(modeRect.Position.X, modeRect.Position.Y + 23f),
            modeText, 14, new Color("#fef08a"), HorizontalAlignment.Center, modeRect.Size.X);
        if (_coopMode)
        {
            Rect2 p2Rect = GetTitleP2ClassRect();
            string p2Label = _selectedP2Class == PlayerClass.Mage ? "2P职业：星灵法师 ⇄" : "2P职业：疾风剑圣 ⇄";
            DrawCarvedWoodButton(p2Rect, p2Label, true);
        }

        // Bottom Carved Wooden Action Bar: Start New Adventure & Load 3-Slot Save
        DrawCarvedWoodButton(BtnTitleStartRect, "开始新冒险 [Enter]", true);
        DrawCarvedWoodButton(BtnTitleLoadRect, "读取存档 [F9]", false);

        // Left & Right Square Carved Wooden Dock Sockets: Keybinds & Audio (centered in 52x52 / 50x50 sockets)
        if (BtnTitleKeybindRect.HasPoint(_mousePos))
            DrawChamferedOutline(BtnTitleKeybindRect, 6f, new Color("#fde047"), 1.5f);
        if (BtnTitleMuteRect.HasPoint(_mousePos))
            DrawChamferedOutline(BtnTitleMuteRect, 6f, new Color("#fde047"), 1.5f);
        DrawStringShadow(new Vector2(BtnTitleKeybindRect.Position.X, BtnTitleKeybindRect.Position.Y + 31f),
            "按键", 14, new Color("#fef08a"), HorizontalAlignment.Center, BtnTitleKeybindRect.Size.X);
        DrawStringShadow(new Vector2(BtnTitleMuteRect.Position.X, BtnTitleMuteRect.Position.Y + 30f),
            _audioMuted ? "静音" : "音效", 14,
            _audioMuted ? new Color("#d6c2a3") : new Color("#fef08a"), HorizontalAlignment.Center, BtnTitleMuteRect.Size.X);

        if (_hasLocalSave && !string.IsNullOrEmpty(_saveSummary))
            DrawStringShadow(new Vector2(452f, 592f), $"最近存档：{_saveSummary}", 12, new Color("#fef9c3"), HorizontalAlignment.Center, 376f);

        DrawTitleUpdateBadgeButton();
    }

    private void DrawHudMiniButton(Rect2 rect, string label, Color bg, Color border)
    {
        DrawChamferedPlaque(rect, 5f, new Color(bg.R, bg.G, bg.B, 0.88f));
        DrawChamferedOutline(rect, 5f, new Color(border.R, border.G, border.B, 0.82f), 1.2f);
        DrawStringShadow(new Vector2(rect.Position.X, rect.Position.Y + rect.Size.Y * 0.64f), label, 11, new Color("#fef3c7"), HorizontalAlignment.Center, rect.Size.X);
    }

    private void DrawToastBanner()
    {
        if (_toastTicks <= 0 || string.IsNullOrEmpty(_toastText)) return;
        float fadeOut = Math.Clamp(_toastTicks / 30f, 0f, 1f);
        float fadeIn = Math.Clamp((180f - _toastTicks + 1f) / 10f, 0f, 1f);
        float alpha = MathF.Min(fadeIn, fadeOut);
        float measuredToastW = _font != null ? _font.GetStringSize(_toastText, HorizontalAlignment.Left, -1, 12).X : (_toastText.Length * 13f);
        float w = Math.Clamp(measuredToastW + 38f, 220f, 680f);
        bool bossActive = _world.Enemies.Any(e => e.IsBoss && !e.Dead);
        float ty;
        if (_mode != ScreenMode.Playing)
        {
            // Seat modal toasts cleanly along the bottom margin so they never overlap map landmarks or stage hover tooltips!
            ty = _mode == ScreenMode.WorldMapModal ? 676f : 648f;
        }
        else if (_settingsMenuOpen)
        {
            ty = 516f;
        }
        else
        {
            float cursorY = bossActive ? 136f : 108f;
            if (_world.StageCleared && !_world.IsSafeTown) cursorY = MathF.Max(cursorY, 180f);
            if (_bossPhase2BannerTicks > 0) cursorY = MathF.Max(cursorY, ((_world.StageCleared && !_world.IsSafeTown) ? 178f : 132f) + 46f);
            if (_petAcquireBannerTicks > 0) cursorY = MathF.Max(cursorY + 116f, 300f);
            ty = cursorY;
        }
        float bw = w + 36f;
        Rect2 box = new(640f - bw * 0.5f, ty, bw, 32f);
        DrawRibbonBanner(box, new Color(1f, 1f, 1f, alpha));
        DrawStringShadow(new Vector2(box.Position.X + 18f, box.Position.Y + 21f), _toastText, 12, new Color(1f, 0.95f, 0.78f, alpha), HorizontalAlignment.Center, box.Size.X - 36f);
    }

    private void DrawClassCard(float x, float y, PlayerClass cls, Texture2D? sheet, string title, string sub, string skills)
    {
        bool sel = _selectedClass == cls;
        float centerX = x + 150f;
        float pedY = y + 324f;
        float pulse = 0.78f + 0.22f * MathF.Sin(Time.GetTicksMsec() * 0.006f);

        // Hand-painted golden lotus & soft halo pedestal when this class is selected (zero code rings)
        if (sel)
        {
            DrawPerspectiveEllipseFilled(new Vector2(centerX, pedY + 4f), 78f * pulse, 22f * pulse, new Color(1f, 0.84f, 0.25f, 0.34f));
            if (_vfxPetWaterLotus != null)
                DrawSpriteAnchoredBottom(_vfxPetWaterLotus, new Vector2(centerX, pedY + 14f), 144f * pulse, 52f * pulse, false, new Color(1f, 0.94f, 0.62f, 0.68f));
        }

        // Top arch parchment class title & selection badge
        DrawString(_font, new Vector2(x + 30f, y + 104f), title, HorizontalAlignment.Center, 240f, 24, sel ? new Color("#7c2d12") : new Color("#5c3317"));
        DrawString(_font, new Vector2(x + 30f, y + 128f), sub, HorizontalAlignment.Center, 240f, 12, new Color("#78350f"));
        if (sel)
        {
            Rect2 badge = new(centerX - 48f, y + 136f, 96f, 22f);
            DrawChamferedPlaque(badge, 5f, new Color("#9a3412"));
            DrawChamferedOutline(badge, 5f, new Color("#fde047"), 1.4f);
            DrawStringShadow(new Vector2(badge.Position.X, badge.Position.Y + 16f), "★ 已选定", 12, new Color("#fef08a"), HorizontalAlignment.Center, badge.Size.X);
        }

        // Live animated Hero Sprite standing directly on the golden magic circle pedestal!
        if (sheet != null)
        {
            int frameIdx = 0;
            if (sel)
            {
                int tick = (int)((Time.GetTicksMsec() / 240UL) % 8UL);
                frameIdx = tick switch { 0 => 0, 1 => 1, 2 => 0, 3 => 2, 4 => 3, 5 => 4, 6 => 4, _ => 0 };
            }
            float cellW = sheet.GetWidth() / 5f;
            float cellH = sheet.GetHeight();
            var srcRect = new Rect2(frameIdx * cellW, 0, cellW, cellH);
            float drawSz = sel ? 174f : 158f;
            float bob = sel ? MathF.Sin(Time.GetTicksMsec() * 0.005f) * 3f : 0f;
            Color tint = sel ? Colors.White : new Color(0.86f, 0.82f, 0.78f, 0.94f);
            DrawTextureRectRegion(sheet, new Rect2(centerX - drawSz * 0.5f, pedY - drawSz + 14f + bob, drawSz, drawSz), srcRect, tint);
        }

        // Skill tags neatly centered on the lower pedestal stone rim
        DrawStringShadow(new Vector2(x + 20f, y + 382f), skills, 11, sel ? new Color("#fef08a") : new Color("#e7e5e4"), HorizontalAlignment.Center, 260f);
    }

    private void DrawStageClearBanner()
    {
        bool hasBossHud = _world.Enemies.Any(e => e.IsBoss && !e.Dead);
        float by = hasBossHud ? 132f : 104f;
        Rect2 bRect = new(364f, by, 552f, 66f);
        DrawRibbonBanner(bRect);
        string diffTitle = SimulationWorld.GetDifficultyLabel(_world.CurrentDifficulty);
        if (_world.CurrentChapter == 11)
        {
            bool hellReady = _world.IsDifficultyGloballySelectable(StageDifficulty.Hell);
            string hellSub = hellReady
                ? "全大陆【地狱难度】已解锁！前往右侧传送门或按 [Enter] 开启高倍掉宝挑战"
                : "通关【困难难度】第11关即可开启全大陆【地狱难度】 · 按 [Enter] 返回大地图";
            DrawStringShadow(new Vector2(bRect.Position.X + 36f, by + 27f), $"★ 【{diffTitle}难度】终章通关！元素领主已伏诛 ★", 16, new Color("#fde047"), HorizontalAlignment.Center, bRect.Size.X - 72f);
            DrawStringShadow(new Vector2(bRect.Position.X + 36f, by + 48f), hellSub, 11, new Color("#86efac"), HorizontalAlignment.Center, bRect.Size.X - 72f);
        }
        else
        {
            string subHint = _world.CurrentDifficulty == StageDifficulty.Normal
                ? "本关【困难难度】已解锁！步入右侧传送门或按 [Enter] 返回世界大地图"
                : "前往右侧传送门步入或按 [Enter] 返回世界大地图";
            DrawStringShadow(new Vector2(bRect.Position.X + 36f, by + 27f), $"★ 【{diffTitle}难度】挑战成功 · 全部波次已清空 ★", 16, new Color("#fef08a"), HorizontalAlignment.Center, bRect.Size.X - 72f);
            DrawStringShadow(new Vector2(bRect.Position.X + 36f, by + 48f), subHint, 11, new Color("#86efac"), HorizontalAlignment.Center, bRect.Size.X - 72f);
        }
    }

    private void DrawWaveLockBarrier()
    {
        if (!_world.IsWaveLocked || _world.CurrentZoneMaxX >= _world.WorldWidth - 10f) return;
        float bx = _world.CurrentZoneMaxX - 8f;
        // Only show a gentle hint when player approaches the wave boundary (no ugly full-screen yellow line cutting the trees!)
        // Show subtle lock hint when player approaches the barrier
        if (_world.Players.Any(pl => pl.State != HfState.Dead && MathF.Abs(pl.Pos.X - bx) < 280f))
        {
            DrawStringShadow(new Vector2(bx - 128f, SimulationWorld.GroundY - 118f), $"击败剩余 {_world.AliveEnemyCount} 只敌人解锁前进", 12, new Color("#fde047"));
        }
    }

    private void DrawWaveGoPrompt()
    {
        float t = Time.GetTicksMsec() * 0.0085f;
        float bobX = MathF.Sin(t) * 7.5f;
        float pulse = 0.82f + 0.18f * MathF.Sin(t * 1.35f);
        // Positioned cleanly on the right below the Quick-Access Toolbar (even during Boss waves where toolbar ends at y=274)
        Vector2 center = new(1196f + bobX, 312f);

        if (_texSoftRadialGlow != null)
        {
            DrawTextureRect(_texSoftRadialGlow, new Rect2(center.X - 72f, center.Y - 34f, 144f, 68f), false,
                new Color(1f, 0.82f, 0.22f, 0.26f * pulse));
        }

        if (_texUiWaveGoArrow != null)
        {
            float sc = 0.45f * (0.97f + 0.03f * pulse); // 260x99 -> ~117x44.5 crisp floating emblem
            Vector2 sz = _texUiWaveGoArrow.GetSize() * sc;
            Rect2 dst = new(center - sz * 0.5f, sz);
            DrawTextureRect(_texUiWaveGoArrow, new Rect2(dst.Position + new Vector2(2f, 3f), dst.Size), false, new Color(0f, 0f, 0f, 0.38f * pulse));
            DrawTextureRect(_texUiWaveGoArrow, dst, false, new Color(1f, 1f, 1f, 0.88f + 0.12f * pulse));
        }
        else
        {
            DrawStringShadow(new Vector2(center.X - 54f, center.Y + 10f), "GO →", 28, new Color(1f, 0.92f, 0.32f, pulse), HorizontalAlignment.Center, 108f);
        }
    }

    private void DrawQuickAccessToolbar()
    {
        // Compact carved-walnut quick-menu bar tucked beneath the top-right Minimap,
        // keeping the entire bottom HUD strip 100% dedicated to [1P技能栏 | 物品栏 | 2P技能栏]!
        var sp = _world.Players.Count > 0
            ? (_world.Players[0].ActiveSpirit ?? (_world.Players.Count > 1 ? _world.Players[1].ActiveSpirit : null))
            : null;
        string petKey = _input.GetKeyLabel("p1_sp_switch");
        Rect2 r0 = GetQuickDockTileRect(0);
        Rect2 r5 = GetQuickDockTileRect(5);
        Rect2 tray = new(r0.Position.X - 6f, r0.Position.Y - 5f, (r5.End.X - r0.Position.X) + 12f, r0.Size.Y + 10f);
        DrawNineSliceTexture(_texUiDarkWoodPlaque, tray, 32f, 10f, new Color(1f, 1f, 1f, 0.94f));
        DrawDockTile(r0,                       "商店", "O",    _iconHudShop ?? _texWpBanner);
        DrawDockTile(GetQuickDockTileRect(1),  "背包", "B",    _eqArmor);
        Texture2D? petDockIcon = GetPetFormTexture(sp) ?? (_world.SharedOwnedSpirits.Count > 0 ? GetPetFormTexture(_world.SharedOwnedSpirits[0]) : (_texSpiritMoonForms[0] ?? _texSpiritMoon));
        DrawDockTile(GetQuickDockTileRect(2),  "宠物", petKey, petDockIcon);
        DrawDockTile(GetQuickDockTileRect(3),  "地图", "G",    _iconHudMap);
        DrawDockTile(GetQuickDockTileRect(4),  "按键", "",     _iconHudKeys);
        DrawDockTile(r5,                       "读档", "F9",   _iconHudSave);
    }

    private void DrawDockTile(Rect2 rect, string label, string keyBadge, Texture2D? icon)
    {
        bool hov = rect.HasPoint(_mousePos);
        if (_texUiSlotCell != null)
            DrawTextureRect(_texUiSlotCell, rect, false, hov ? new Color(1.16f, 1.12f, 1.04f, 1f) : Colors.White);
        else
            DrawChamferedPlaque(rect, 5f, new Color(0.20f, 0.12f, 0.06f, 0.94f));
        if (hov)
            DrawChamferedOutline(rect, 5f, new Color("#fde047"), 1.4f);

        float iconSz = MathF.Min(24f, rect.Size.X - 16f);
        if (icon != null)
            DrawTextureRect(icon, new Rect2(rect.Position.X + (rect.Size.X - iconSz) * 0.5f, rect.Position.Y + 3f, iconSz, iconSz), false);

        if (!string.IsNullOrEmpty(keyBadge))
        {
            float pw = keyBadge.Length > 1 ? 16f : 12f;
            Rect2 pill = new(rect.End.X - pw - 2f, rect.Position.Y + 2f, pw, 11.5f);
            DrawChamferedPlaque(pill, 2.5f, new Color(0.16f, 0.08f, 0.03f, 0.92f));
            DrawChamferedOutline(pill, 2.5f, new Color("#c89b4b"), 0.8f);
            DrawString(_font, new Vector2(pill.Position.X, pill.Position.Y + 9.2f), keyBadge, HorizontalAlignment.Center, pill.Size.X, 7, new Color("#fef08a"));
        }

        DrawStringShadow(new Vector2(rect.Position.X, rect.End.Y - 4.5f), label, 9, new Color("#fef3c7"), HorizontalAlignment.Center, rect.Size.X);
    }

    private void DrawItemUiIcon(ItemInstance item, Vector2 center, float boxSize, Color? modulate = null)
    {
        Color tint = modulate ?? Colors.White;
        Texture2D? tex = item.Slot == EquipSlot.Weapon
            ? GetWeaponTexture(item)
            : item.Slot switch
            {
                EquipSlot.Helmet => GetHelmetIconTexture(item.Rarity, item.ArmorClass),
                EquipSlot.Armor  => item.ArmorClass == ArmorClass.Cloth ? (_eqArmorCloth ?? _eqArmor)
                                  : (item.ArmorClass == ArmorClass.Light ? (_eqArmorLight ?? _eqArmor) : _eqArmor),
                EquipSlot.Cape   => _eqCape,
                EquipSlot.Boots  => item.ArmorClass == ArmorClass.Cloth ? (_eqBootsCloth ?? _eqBoots) : _eqBoots,
                EquipSlot.Necklace => _eqNecklace ?? _eqRing,
                EquipSlot.Talisman => _eqTalisman ?? _eqRing,
                _                  => _eqRing
            };
        if (tex == null)
        {
            Color fallback = GetRarityColor(item.Rarity);
            DrawCircle(center, boxSize * 0.28f, new Color(fallback.R * tint.R, fallback.G * tint.G, fallback.B * tint.B, fallback.A * tint.A));
            return;
        }
        Vector2 tSz = tex.GetSize();
        float maxDim = boxSize * 0.78f;
        float ratio = tSz.X / MathF.Max(1f, tSz.Y);
        float dw = ratio >= 1f ? maxDim : maxDim * ratio;
        float dh = ratio >= 1f ? maxDim / ratio : maxDim;
        DrawTextureRect(tex, new Rect2(center.X - dw * 0.5f, center.Y - dh * 0.5f, dw, dh), false, tint);
    }

    private ItemInstance? GetForgeTargetItem()
    {
        if (_world.SharedInventory.Count == 0) return null;
        int idx = Math.Clamp(_bagSelectedIdx, 0, _world.SharedInventory.Count - 1);
        return _world.SharedInventory[idx];
    }

    private int GetCrystalStockForTier(int tier) => tier switch
    {
        1 => _world.LowCrystals,
        2 => _world.MidCrystals,
        _ => _world.HighCrystals
    };

    private void SetCrystalStockForTier(int tier, int val)
    {
        if (tier == 1) _world.LowCrystals = val;
        else if (tier == 2) _world.MidCrystals = val;
        else _world.HighCrystals = val;
    }

    private Texture2D? GetCrystalTextureForTier(int tier) => tier switch
    {
        1 => _texMatCrystalLow,
        2 => _texMatCrystalMid,
        _ => _texMatCrystalHigh
    };

    private Texture2D? GetGemTexture(GemKind kind) => kind switch
    {
        GemKind.Atk     => _texGemAtk,
        GemKind.Mag     => _texGemMag,
        GemKind.Crit    => _texGemCrit,
        GemKind.CritDmg => _texGemCritDmg,
        GemKind.Hp      => _texGemHpDef,
        GemKind.Def     => _texGemDef,
        GemKind.Mp      => _texGemMp,
        _               => _texGemSpd
    };

    private static Color GetGemColor(GemKind kind) => kind switch
    {
        GemKind.Atk     => new Color("#ef4444"),
        GemKind.Mag     => new Color("#38bdf8"),
        GemKind.Crit    => new Color("#f59e0b"),
        GemKind.CritDmg => new Color("#f97316"),
        GemKind.Hp      => new Color("#22c55e"),
        GemKind.Def     => new Color("#94a3b8"),
        GemKind.Mp      => new Color("#a855f7"),
        _               => new Color("#2dd4bf")
    };

    private void DrawSocketGemIcon(string gemId, Vector2 center, float size)
    {
        var spec = GemCatalog.Get(gemId);
        if (spec == null) return;
        Color gc = GetGemColor(spec.Kind);
        float pulse = 0.85f + 0.15f * MathF.Sin(Time.GetTicksMsec() * 0.006f + spec.Tier);

        // Tier-distinguished feathered halo & metallic rim: 1阶=柔和暖光, 2阶=璀璨秘银环, 3阶=圣金辉光
        if (spec.Tier >= 3)
        {
            if (_texSoftRadialGlow != null)
                DrawTextureRect(_texSoftRadialGlow, new Rect2(center.X - size * 0.68f * pulse, center.Y - size * 0.68f * pulse, size * 1.36f * pulse, size * 1.36f * pulse), false, new Color(1.0f, 0.84f, 0.22f, 0.45f));
            DrawArc(center, size * 0.50f, 0f, MathF.Tau, 24, new Color("#fde047"), 2.0f, true);
        }
        else if (spec.Tier == 2)
        {
            if (_texSoftRadialGlow != null)
                DrawTextureRect(_texSoftRadialGlow, new Rect2(center.X - size * 0.60f * pulse, center.Y - size * 0.60f * pulse, size * 1.20f * pulse, size * 1.20f * pulse), false, new Color(gc.R, gc.G, gc.B, 0.38f));
            DrawArc(center, size * 0.46f, 0f, MathF.Tau, 20, new Color("#f5ebd6"), 1.5f, true);
        }
        else if (_texSoftRadialGlow != null)
        {
            DrawTextureRect(_texSoftRadialGlow, new Rect2(center.X - size * 0.52f, center.Y - size * 0.52f, size * 1.04f, size * 1.04f), false, new Color(gc.R, gc.G, gc.B, 0.28f));
        }

        var tex = GetGemTexture(spec.Kind);
        if (tex != null)
            DrawTextureRect(tex, new Rect2(center.X - size * 0.46f, center.Y - size * 0.46f, size * 0.92f, size * 0.92f), false);
        else if (_texSoftRadialGlow != null)
            DrawTextureRect(_texSoftRadialGlow, new Rect2(center.X - size * 0.36f, center.Y - size * 0.36f, size * 0.72f, size * 0.72f), false, gc);

        // Crisp tier pip badge bottom-right (1/2/3阶)
        if (size >= 28f)
        {
            Color badgeBg = spec.Tier == 3 ? new Color("#92400e") : (spec.Tier == 2 ? new Color("#1e3a8a") : new Color("#4a2511"));
            Color badgeFg = spec.Tier == 3 ? new Color("#fef08a") : Colors.White;
            Rect2 br = new(center.X + size * 0.16f, center.Y + size * 0.20f, 20f, 13f);
            DrawChamferedPlaque(br, 2f, badgeBg);
            DrawString(_font, new Vector2(br.Position.X, br.Position.Y + 10.5f), $"{spec.Tier}阶", HorizontalAlignment.Center, 20f, 8, badgeFg);
        }
    }

    private void OpenResetModalForItem(ItemInstance item)
    {
        if (_mode == ScreenMode.BagModal) CloseAllBagSecondaryModals();
        _resetModalItemUuid = item.Uuid;
        bool hasEnh = item.EnhanceLevel > 0;
        bool hasGems = item.SocketedGems.Count > 0;
        if (_mode == ScreenMode.ForgeModal)
        {
            // Tab-aware safe default: opening Reset on Gem tab only selects un-socket gems; opening on Enhance tab only selects enhance reset!
            if (_forgeTab == 1 && hasGems) { _resetOptEnhance = false; _resetOptGems = true; }
            else if (_forgeTab == 0 && hasEnh) { _resetOptEnhance = true; _resetOptGems = false; }
            else { _resetOptEnhance = hasEnh; _resetOptGems = !hasEnh && hasGems; }
        }
        else
        {
            _resetOptEnhance = hasEnh && !hasGems;
            _resetOptGems = hasGems;
        }
    }

    private void HandleResetModalClick(Vector2 mp)
    {
        var item = _world.SharedInventory.FirstOrDefault(x => x.Uuid == _resetModalItemUuid);
        if (item == null) { _resetModalItemUuid = null; QueueRedraw(); return; }

        if (BtnResetOptEnhRect.HasPoint(mp) && item.EnhanceLevel > 0)
        {
            _resetOptEnhance = !_resetOptEnhance;
            PlaySfx("ui_click", 0f, -5f, 0);
            QueueRedraw();
            return;
        }
        if (BtnResetOptGemsRect.HasPoint(mp) && item.SocketedGems.Count > 0)
        {
            _resetOptGems = !_resetOptGems;
            PlaySfx("ui_click", 0f, -5f, 0);
            QueueRedraw();
            return;
        }
        bool canConfirmReset = (_resetOptEnhance && item.EnhanceLevel > 0) || (_resetOptGems && item.SocketedGems.Count > 0);
        if (BtnResetConfirmOkRect.HasPoint(mp) && canConfirmReset)
        {
            var (ok, msg) = _world.ResetEquipmentItem(item.Uuid, _resetOptEnhance, _resetOptGems);
            if (_mode == ScreenMode.ForgeModal) _forgeMessage = msg;
            else _bagMessage = msg;
            PlaySfx(ok ? "forge_ok" : "forge_fail", 0.03f, -3f, 0);
            if (ok)
            {
                MarkAutoSaveDirty();
                _resetModalItemUuid = null;
            }
            QueueRedraw();
            return;
        }
        Rect2 resetDlg = new(330f, 140f, 620f, 440f);
        if (BtnResetConfirmNoRect.HasPoint(mp) || BtnResetCloseRect.HasPoint(mp) || !resetDlg.HasPoint(mp))
        {
            _resetModalItemUuid = null;
            PlaySfx("ui_click", 0f, -5f, 0);
            QueueRedraw();
            return;
        }
    }

    private Rect2 GetCtxMenuItemRect(int rowIdx) => new(_ctxMenuPos.X + 16f, _ctxMenuPos.Y + 56f + rowIdx * 30f + (rowIdx >= 5 ? 8f : 0f), 192f, 27f);

    private bool HandleBagContextMenuClick(Vector2 mp)
    {
        var item = FindBagItemByUuid(_ctxMenuItemUuid);
        if (item == null) { _ctxMenuItemUuid = null; return false; }
        Rect2 menuRect = new(_ctxMenuPos.X, _ctxMenuPos.Y, 224f, 318f);
        if (!menuRect.HasPoint(mp)) return false;

        bool isEq = _world.IsItemEquippedByAnyPlayer(item.Uuid);
        bool canSocket = item.EffectiveMaxSockets > 0;
        bool canReset = item.EnhanceLevel > 0 || item.SocketedGems.Count > 0;

        // Row 0: 装备 / 卸下
        if (GetCtxMenuItemRect(0).HasPoint(mp))
        {
            if (_ctxMenuFromPaperDoll)
            {
                var res = _world.UnequipSlot(_ctxMenuPlayerIdx, _ctxMenuSlot, _ctxMenuIsLeft);
                _bagMessage = res.Message;
            }
            else if (isEq)
            {
                // Find which player & slot holds it and unequip
                bool unequipped = false;
                for (int pi = 0; pi < _world.Players.Count && !unequipped; pi++)
                {
                    foreach (var (sl, isL, _) in GetPaperDollSlots(pi))
                    {
                        var eq = GetEquippedItemInSlot(pi, sl, isL);
                        if (eq?.Uuid == item.Uuid)
                        {
                            _bagMessage = _world.UnequipSlot(pi, sl, isL).Message;
                            unequipped = true;
                            break;
                        }
                    }
                    if (!unequipped)
                    {
                        if (_world.IsSharedBagFull)
                        {
                            _bagMessage = "共享背包已满，请先整理或扩容槽位后再卸下备用武器";
                            unequipped = true;
                        }
                        else
                        {
                            var pl = _world.Players[pi];
                            for (int li = 0; li < pl.Loadouts.Length && !unequipped; li++)
                            {
                                if (pl.Loadouts[li].RightHandUuid == item.Uuid)
                                {
                                    pl.Loadouts[li].RightHandUuid = null;
                                    _bagMessage = $"已从 {pi + 1}P 备用方案 {li + 1} 卸下【{item.Name}】";
                                    unequipped = true;
                                }
                                else if (pl.Loadouts[li].LeftHandUuid == item.Uuid)
                                {
                                    pl.Loadouts[li].LeftHandUuid = null;
                                    _bagMessage = $"已从 {pi + 1}P 备用方案 {li + 1} 卸下【{item.Name}】";
                                    unequipped = true;
                                }
                                else if (pl.Loadouts[li].TwoHandUuid == item.Uuid)
                                {
                                    pl.Loadouts[li].TwoHandUuid = null;
                                    pl.Loadouts[li].IsTwoHanded = false;
                                    _bagMessage = $"已从 {pi + 1}P 备用方案 {li + 1} 卸下【{item.Name}】";
                                    unequipped = true;
                                }
                            }
                            if (unequipped) _world.RecalcAllPlayerVitals();
                        }
                    }
                }
            }
            else
            {
                var ctxViewer = (_ctxMenuPlayerIdx >= 0 && _ctxMenuPlayerIdx < _world.Players.Count) ? _world.Players[_ctxMenuPlayerIdx] : null;
                var ctxWear = EvaluateItemWearability(item, ctxViewer);
                if (!ctxWear.CanWear)
                {
                    _bagMessage = $"【{item.Name}】{ctxWear.DetailReason}";
                    _ctxMenuItemUuid = null;
                    PlaySfx("forge_fail", 0f, -5f, 0);
                    QueueRedraw();
                    return true;
                }
                var res = _world.EquipFromSharedBag(_ctxMenuPlayerIdx, item.Uuid, item.Slot, item.IsOffHandOnly);
                _bagMessage = res.Message;
            }
            MarkAutoSaveDirty();
            _ctxMenuItemUuid = null;
            PlaySfx("ui_click", 0f, -4f, 0);
            UpdateHoverItem();
            QueueRedraw();
            return true;
        }
        // Row 1: 强化 -> jump to Forge Enhance tab
        if (GetCtxMenuItemRect(1).HasPoint(mp))
        {
            int idx = _world.SharedInventory.FindIndex(x => x.Uuid == item.Uuid);
            if (idx >= 0) _bagSelectedIdx = idx;
            _ctxMenuItemUuid = null;
            _forgeTab = 0;
            _mode = ScreenMode.ForgeModal;
            _forgeMessage = $"已锁定【{item.Name}】，放入强化晶石点击强化";
            PlaySfx("ui_click", 0f, -4f, 0);
            QueueRedraw();
            return true;
        }
        // Row 2: 镶嵌 -> jump to Forge Gem Socket tab
        if (GetCtxMenuItemRect(2).HasPoint(mp))
        {
            if (!canSocket) { _bagMessage = "副手装备无宝石孔位，其他装备（白装起）均可镶嵌"; _ctxMenuItemUuid = null; PlaySfx("forge_fail", 0f, -5f, 0); QueueRedraw(); return true; }
            int idx = _world.SharedInventory.FindIndex(x => x.Uuid == item.Uuid);
            if (idx >= 0) _bagSelectedIdx = idx;
            _ctxMenuItemUuid = null;
            _forgeTab = 1;
            _mode = ScreenMode.ForgeModal;
            _forgeMessage = $"已进入宝石镶嵌：点击右侧属性宝石即可嵌入空孔";
            PlaySfx("ui_click", 0f, -4f, 0);
            QueueRedraw();
            return true;
        }
        // Row 3: 重置 -> open Dual-Mode Reset Confirmation Modal
        if (GetCtxMenuItemRect(3).HasPoint(mp))
        {
            if (!canReset) { _bagMessage = "该装备未强化且未镶嵌宝石，无需重置"; _ctxMenuItemUuid = null; PlaySfx("forge_fail", 0f, -5f, 0); QueueRedraw(); return true; }
            OpenResetModalForItem(item);
            _ctxMenuItemUuid = null;
            PlaySfx("ui_click", 0f, -4f, 0);
            QueueRedraw();
            return true;
        }
        // Row 4: 锁定 / 解除锁定（防误卖、防误拆、防神兵误吞）
        if (GetCtxMenuItemRect(4).HasPoint(mp))
        {
            var res = _world.ToggleItemLock(item.Uuid);
            _bagMessage = res.Message;
            MarkAutoSaveDirty();
            if (item.IsLocked)
            {
                _sellSelectedUuids.Remove(item.Uuid);
                _bagDismantleSelected.Remove(item.Uuid);
            }
            _ctxMenuItemUuid = null;
            PlaySfx("ui_click", 0f, -4f, 0);
            UpdateHoverItem();
            QueueRedraw();
            return true;
        }
        // Row 5: 出售 -> open Sell Confirmation Modal (blocked if equipped or locked)
        if (GetCtxMenuItemRect(5).HasPoint(mp))
        {
            if (isEq) { _bagMessage = "该装备正在穿戴中，请先卸下再出售"; _ctxMenuItemUuid = null; PlaySfx("forge_fail", 0f, -5f, 0); QueueRedraw(); return true; }
            if (item.IsLocked) { _bagMessage = "该装备已锁定保护，请先解除锁定再出售"; _ctxMenuItemUuid = null; PlaySfx("forge_fail", 0f, -5f, 0); QueueRedraw(); return true; }
            int idx = _world.SharedInventory.FindIndex(x => x.Uuid == item.Uuid);
            if (idx >= 0) _bagSelectedIdx = idx;
            CloseAllBagSecondaryModals();
            _pendingSellMode = 1;
            _pendingSellSummary = $"确认出售【{item.Name}】？可获得 {item.SellValue} 共享金币";
            _ctxMenuItemUuid = null;
            PlaySfx("ui_click", 0f, -4f, 0);
            QueueRedraw();
            return true;
        }
        // Row 6: 拆解装备 -> 100%宝石返还 + 60%晶石返还 + 装备灵能 (史诗/神兵/已强化走二次确认)
        if (GetCtxMenuItemRect(6).HasPoint(mp))
        {
            if (isEq) { _bagMessage = "该装备正在穿戴中，请先卸下再拆解"; _ctxMenuItemUuid = null; PlaySfx("forge_fail", 0f, -5f, 0); QueueRedraw(); return true; }
            if (item.IsLocked) { _bagMessage = "该装备已锁定保护，请先解除锁定再拆解"; _ctxMenuItemUuid = null; PlaySfx("forge_fail", 0f, -5f, 0); QueueRedraw(); return true; }
            _bagDismantleSelected.Clear();
            _bagDismantleSelected.Add(item.Uuid);
            bool needConfirm = item.Rarity == Rarity.Epic || item.IsGodWeapon || item.EnhanceLevel > 0;
            if (needConfirm)
            {
                var prev = ForgeAndEconomyService.PreviewDismantle(item);
                int cRef = prev.RefundLow + prev.RefundMid + prev.RefundHigh;
                CloseAllBagSecondaryModals();
                _dismantleConfirmSummary = $"即将拆解【{item.Name}】，返还 +{prev.Energy}灵能" + (cRef > 0 ? $"、{cRef}颗晶石" : "") + (prev.GemCount > 0 ? $"、{prev.GemCount}颗镶嵌宝石" : "") + "，是否确认？";
                _dismantleConfirmOpen = true;
                _bagMessage = $"请确认拆解【{item.Name}】";
            }
            else
            {
                string? prevCtxDisUuid = (_bagSelectedIdx >= 0 && _bagSelectedIdx < _world.SharedInventory.Count) ? _world.SharedInventory[_bagSelectedIdx].Uuid : null;
                var res = _world.DismantleSelectedItems(_bagDismantleSelected);
                _bagMessage = res.Message;
                _bagDismantleSelected.Clear();
                ReselectBagItemByUuid(prevCtxDisUuid);
                MarkAutoSaveDirty();
                PlaySfx("forge_ok", 0f, -4f, 0);
            }
            _ctxMenuItemUuid = null;
            PlaySfx("ui_click", 0f, -4f, 0);
            UpdateHoverItem();
            QueueRedraw();
            return true;
        }
        return true;
    }

    private void DrawMiniCtxIcon(int idx, Vector2 c, Color col)
    {
        switch (idx)
        {
            case 0: // Sword / equip emblem
                DrawLine(c + new Vector2(-4f, 4f), c + new Vector2(4f, -4f), col, 2.0f);
                DrawLine(c + new Vector2(-4f, -1f), c + new Vector2(1f, 4f), col, 1.6f);
                break;
            case 1: // Anvil / forge hammer emblem (chamfered head, zero raw rect)
                DrawLine(c + new Vector2(-3.5f, 4.5f), c + new Vector2(1.5f, -1.5f), col, 1.8f);
                DrawPolygon(new[] { c + new Vector2(-1f, -5f), c + new Vector2(5f, -3f), c + new Vector2(3.5f, 0f), c + new Vector2(-2.5f, -2f) }, new[] { col });
                break;
            case 2: // Faceted gem diamond emblem
                DrawPolygon(new[] { c + new Vector2(0, -5f), c + new Vector2(5f, 0), c + new Vector2(0, 5f), c + new Vector2(-5f, 0) }, new[] { col });
                break;
            case 3: // Reset twin-arc emblem
                DrawArc(c, 4.5f, 0.3f, MathF.PI * 1.65f, 12, col, 1.8f, true);
                DrawCircle(c + new Vector2(4.2f, -1.5f), 1.6f, col);
                break;
            case 4: // Ornate padlock medallion emblem
                DrawArc(c + new Vector2(0f, -2.2f), 2.8f, MathF.PI, MathF.Tau, 10, col, 1.6f, true);
                DrawChamferedPlaque(new Rect2(c.X - 4.2f, c.Y - 1.5f, 8.4f, 6.5f), 2f, col);
                break;
            default: // Gold coin / dismantle emblem
                DrawCircle(c, 4.5f, new Color(col.R, col.G, col.B, 0.28f));
                DrawArc(c, 4.5f, 0f, MathF.Tau, 14, col, 1.6f, true);
                break;
        }
    }

    private void DrawBagContextMenu()
    {
        if (_ctxMenuItemUuid == null) return;
        var item = FindBagItemByUuid(_ctxMenuItemUuid);
        if (item == null) return;

        bool isEq = _world.IsItemEquippedByAnyPlayer(item.Uuid);
        bool canSocket = item.EffectiveMaxSockets > 0;
        bool canReset = item.EnhanceLevel > 0 || item.SocketedGems.Count > 0;

        // Hand-painted carved mahogany & antique-gold context menu plaque (_texUiContextMenu)
        Rect2 box = new(_ctxMenuPos.X, _ctxMenuPos.Y, 224f, 318f);
        if (_texSoftRadialGlow != null)
            DrawTextureRect(_texSoftRadialGlow, new Rect2(box.Position - new Vector2(10f, 8f), box.Size + new Vector2(22f, 22f)), false, new Color(0f, 0f, 0f, 0.46f));
        if (_texUiContextMenu != null)
            DrawNineSliceTexture(_texUiContextMenu, box, 68f, 26f);
        else
            DrawSculptedTooltipFrame(box, 0.46f);

        Color rCol = GetRarityColor(item.Rarity);
        DrawStringShadow(new Vector2(box.Position.X + 20f, box.Position.Y + 42f), item.Name, 12, rCol, HorizontalAlignment.Center, box.Size.X - 40f);

        bool blockedDanger = isEq || item.IsLocked;
        string blockReason = isEq ? "穿戴中" : "已锁定";
        var ctxViewer = (_ctxMenuPlayerIdx >= 0 && _ctxMenuPlayerIdx < _world.Players.Count) ? _world.Players[_ctxMenuPlayerIdx] : null;
        var ctxWear = EvaluateItemWearability(item, ctxViewer);
        string equipRowLbl = (_ctxMenuFromPaperDoll || isEq)
            ? "卸下装备"
            : (ctxWear.CanWear
                ? (_world.Players.Count > 1 ? $"装备穿戴 ({_ctxMenuPlayerIdx + 1}P)" : "装备穿戴")
                : (!ctxWear.ClassOk ? $"不可穿戴 ({ctxWear.ShortBadge})" : $"等级不足 ({ctxWear.ShortBadge})"));
        bool equipRowEnabled = _ctxMenuFromPaperDoll || isEq || ctxWear.CanWear;
        var rows = new (string Label, bool Enabled, bool Danger)[]
        {
            (equipRowLbl, equipRowEnabled, false),
            ("铁匠铺强化", true, false),
            (canSocket ? $"宝石镶嵌 ({item.SocketedGems.Count}/{item.EffectiveMaxSockets})" : "宝石镶嵌 (无孔)", canSocket, false),
            (canReset ? "重置 (强化/宝石)" : "重置 (无可重置)", canReset, false),
            (item.IsLocked ? "解除锁定" : "锁定装备", true, false),
            (blockedDanger ? $"出售 ({blockReason})" : $"出售 (+{item.SellValue}G)", !blockedDanger, true),
            (blockedDanger ? $"拆解 ({blockReason})" : $"拆解 (+{item.DismantleEnergyValue}灵能)", !blockedDanger, true)
        };

        for (int i = 0; i < rows.Length; i++)
        {
            Rect2 r = GetCtxMenuItemRect(i);
            bool hov = rows[i].Enabled && r.HasPoint(_mousePos);
            if (i == 5)
            {
                float sy = r.Position.Y - 5f;
                DrawLine(new Vector2(box.Position.X + 14f, sy), new Vector2(box.End.X - 14f, sy), new Color(0.84f, 0.65f, 0.30f, 0.32f), 1.0f);
            }

            if (hov)
            {
                DrawThreeSliceHoriz(rows[i].Danger ? _texUiBtnCrimson : _texUiBtnGold, r, 32f, 9f, new Color(1f, 1f, 1f, 0.85f));
            }

            Color textCol = !rows[i].Enabled
                ? new Color("#78695a")
                : (hov ? new Color("#fef08a") : (rows[i].Danger ? new Color("#fca5a5") : new Color("#f5ebd6")));
            Color iconCol = !rows[i].Enabled
                ? new Color("#6b5d4f")
                : (hov ? new Color("#fde047") : (rows[i].Danger ? new Color("#f87171") : new Color("#d9a94e")));

            DrawMiniCtxIcon(i, new Vector2(r.Position.X + 16f, r.GetCenter().Y), iconCol);
            DrawString(_font, new Vector2(r.Position.X + 29f, r.Position.Y + 18.5f), rows[i].Label, HorizontalAlignment.Left, r.Size.X - 34f, 12, textCol);
        }
    }

    private void DrawDualModeResetModal()
    {
        if (_resetModalItemUuid == null) return;
        var item = _world.SharedInventory.FirstOrDefault(x => x.Uuid == _resetModalItemUuid);
        if (item == null) return;

        DrawRect(new Rect2(0, 0, 1280, 720), new Color(0.03f, 0.02f, 0.01f, 0.72f));
        Rect2 dlg = new(330f, 140f, 620f, 440f);
        if (_texUiModalFrame != null)
        {
            DrawTextureRect(_texUiModalFrame, new Rect2(dlg.Position + new Vector2(6f, 8f), dlg.Size), false, new Color(0f, 0f, 0f, 0.50f));
            DrawTextureRect(_texUiModalFrame, dlg, false);
        }
        else
        {
            DrawChamferedPlaque(dlg, 14f, new Color("#4a2511"));
        }

        // Title seated directly on the painted crimson silk ribbon banner; ruby close seal uses painted art + hover ring!
        DrawStringShadow(new Vector2(440f, 184f), $"装备重置 · {item.Name}", 18, new Color("#fef08a"), HorizontalAlignment.Center, 400f);
        if (BtnResetCloseRect.HasPoint(_mousePos))
            DrawArc(BtnResetCloseRect.GetCenter(), 20f, 0f, MathF.Tau, 24, new Color(1f, 0.92f, 0.48f, 0.90f), 2.2f);

        DrawString(_font, new Vector2(414f, 249f), "两种重置模式相互独立，可单选或同时勾选：", HorizontalAlignment.Left, -1, 12, new Color("#5c3317"));

        bool hasEnh = item.EnhanceLevel > 0;
        bool hasGems = item.SocketedGems.Count > 0;
        var prev = ForgeAndEconomyService.PreviewReset(item, _resetOptEnhance && hasEnh, _resetOptGems && hasGems);

        void DrawOptionMedallion(Rect2 r, bool enabled, bool checkedOn, string title, string sub, Color subCol)
        {
            // Recessed mahogany-bronze engraved inlay matching the game's fantasy wood/parchment style
            Color bg = checkedOn
                ? new Color(0.32f, 0.17f, 0.08f, 0.90f)
                : new Color(0.36f, 0.21f, 0.10f, enabled ? 0.20f : 0.10f);
            Color border = checkedOn
                ? new Color("#fbbf24")
                : new Color(0.55f, 0.36f, 0.16f, enabled ? 0.55f : 0.30f);

            DrawChamferedPlaque(r, 7f, bg);
            DrawChamferedOutline(r, 7f, border, checkedOn ? 2.0f : 1.2f);
            if (checkedOn)
                DrawChamferedOutline(new Rect2(r.Position + new Vector2(3f, 3f), r.Size - new Vector2(6f, 6f)), 5f, new Color(0.98f, 0.78f, 0.30f, 0.35f), 1.0f);

            // Ornate gilded jewel seal checkbox (instead of flat green square)
            Vector2 sc = new(r.Position.X + 30f, r.GetCenter().Y);
            DrawCircle(sc, 14f, checkedOn ? new Color("#b45309") : new Color(0.45f, 0.28f, 0.14f, 0.55f));
            DrawArc(sc, 14f, 0f, MathF.Tau, 20, checkedOn ? new Color("#fde047") : new Color("#8b5a2b"), 1.6f, true);
            if (checkedOn)
            {
                DrawCircle(sc, 10.5f, new Color("#15803d"));
                DrawStringShadow(new Vector2(sc.X - 10f, sc.Y + 6f), "✓", 14, new Color("#fef08a"), HorizontalAlignment.Center, 20f);
            }
            else
            {
                DrawCircle(sc, 9.5f, new Color(0.18f, 0.10f, 0.05f, 0.55f));
            }

            Color titleCol = !enabled ? new Color("#8c7358") : (checkedOn ? new Color("#fef3c7") : new Color("#451a03"));
            Color descCol = !enabled ? new Color("#9a8268") : (checkedOn ? new Color("#fde68a") : subCol);
            DrawString(_font, new Vector2(r.Position.X + 54f, r.Position.Y + 25f), title, HorizontalAlignment.Left, r.Size.X - 64f, 14, titleCol);
            DrawString(_font, new Vector2(r.Position.X + 54f, r.Position.Y + 47f), sub, HorizontalAlignment.Left, r.Size.X - 64f, 11, descCol);
        }

        bool enhOn = _resetOptEnhance && hasEnh;
        DrawOptionMedallion(
            BtnResetOptEnhRect, hasEnh, enhOn,
            hasEnh ? $"模式一：重置强化等级（+{item.EnhanceLevel} → +0）" : "模式一：重置强化等级（当前 +0，无需重置）",
            "按 75% 返还对应阶位强化晶石，已镶嵌的宝石原样保留",
            new Color("#15803d"));

        bool gemOn = _resetOptGems && hasGems;
        DrawOptionMedallion(
            BtnResetOptGemsRect, hasGems, gemOn,
            hasGems ? $"模式二：无损卸下全部镶嵌宝石（共 {item.SocketedGems.Count} 颗）" : "模式二：无损卸下镶嵌宝石（当前未镶嵌宝石）",
            "100% 完整退回背包「属性宝石库」，当前强化等级保持不变",
            new Color("#0369a1"));

        // Engraved refund preview tray with actual gem icons (inset inside parchment x=414..858)
        Rect2 sumBox = new(414f, 400f, 444f, 62f);
        DrawChamferedPlaque(sumBox, 6f, new Color(0.32f, 0.18f, 0.08f, 0.16f));
        DrawChamferedOutline(sumBox, 6f, new Color(0.62f, 0.42f, 0.20f, 0.45f), 1.1f);
        var refundParts = new List<string>();
        if (prev.RefundLow > 0) refundParts.Add($"低级晶石×{prev.RefundLow}");
        if (prev.RefundMid > 0) refundParts.Add($"中级晶石×{prev.RefundMid}");
        if (prev.RefundHigh > 0) refundParts.Add($"高级晶石×{prev.RefundHigh}");
        if (prev.ReturnedGems.Count > 0)
        {
            var gNames = prev.ReturnedGems.Select(id => GemCatalog.Get(id)?.Name ?? id);
            refundParts.Add(string.Join("、", gNames));
        }
        string refundTxt = refundParts.Count > 0 ? "预计返还：" + string.Join(" + ", refundParts) : "请至少勾选一种重置模式";
        DrawString(_font, new Vector2(422f, 424f), refundTxt, HorizontalAlignment.Left, 436f, 11, new Color("#451a03"));
        float feeMaxW = prev.ReturnedGems.Count > 0 ? 316f : 436f;
        DrawString(_font, new Vector2(422f, 449f), $"重置手续费：{prev.GoldFee}G  （当前共享金币：{_world.SharedGold}G）", HorizontalAlignment.Left, feeMaxW, 12,
            _world.SharedGold >= prev.GoldFee ? new Color("#15803d") : new Color("#b91c1c"));

        // Preview mini gem sprites on right edge of refund tray when gems will be returned
        for (int ri = 0; ri < Math.Min(4, prev.ReturnedGems.Count); ri++)
        {
            DrawSocketGemIcon(prev.ReturnedGems[ri], new Vector2(846f - ri * 28f, 443f), 22f);
        }

        DrawCarvedWoodButton(BtnResetConfirmOkRect, "确认重置", enhOn || gemOn);
        DrawCarvedWoodButton(BtnResetConfirmNoRect, "取消", false);
    }

    private void ExecuteForgeEnhance()
    {
        MarkAutoSaveDirty();
        var target = GetForgeTargetItem();
        if (target == null) return;
        int tier = ForgeAndEconomyService.GetRequiredCrystalTier(target.EnhanceLevel);
        int gold = _world.SharedGold;
        int stock = GetCrystalStockForTier(tier);
        int lucky = _world.LuckyGems;
        int used = Math.Clamp(_forgeCrystalCount, 1, 4);
        var (ok, msg) = _world.Forge.EnhanceWithCrystals(target, ref gold, ref stock, used, ref lucky, _useLuckyGem && lucky > 0);
        _world.SharedGold = gold;
        SetCrystalStockForTier(tier, stock);
        _world.LuckyGems = lucky;
        if (_world.LuckyGems <= 0) _useLuckyGem = false;
        if (ok) { _world.RecalcAllPlayerVitals(); PlaySfx("forge_ok", 0.03f, -3f, 0); }
        else { PlaySfx("forge_fail", 0.03f, -3f, 0); }
        _forgeMessage = msg;
    }

    private void DrawForgeModal()
    {
        DrawRect(new Rect2(0, 0, 1280, 720), new Color(0.04f, 0.03f, 0.02f, 0.78f));

        // 1. Sculpted Classic 《冒险王》 Hand-Painted Blacksmith Forge Frame (non-rectangular transparent silhouette)
        if (_texUiForgePanel != null)
        {
            DrawTextureRect(_texUiForgePanel, new Rect2(new Vector2(6f, 8f), ForgePanelSize), false, new Color(0f, 0f, 0f, 0.45f));
            DrawTextureRect(_texUiForgePanel, new Rect2(ForgePanelPos, ForgePanelSize), false);
        }

        // Top crimson winged ribbon title & subtle hover ring over painted ruby close medallion
        DrawStringShadow(new Vector2(440f, 104f), "铁匠铺 · 神兵强化", 24, new Color("#fef08a"), HorizontalAlignment.Center, 400f);
        if (BtnForgeCloseRect.HasPoint(_mousePos) && _resetModalItemUuid == null)
            DrawArc(BtnForgeCloseRect.GetCenter(), 27f, 0f, MathF.Tau, 24, new Color(1f, 0.92f, 0.48f, 0.88f), 2.2f);

        var target = GetForgeTargetItem();
        float pulse = 0.82f + 0.18f * MathF.Sin(Time.GetTicksMsec() * 0.006f);

        int reqTier = target != null ? ForgeAndEconomyService.GetRequiredCrystalTier(target.EnhanceLevel) : 1;
        int crystalStock = GetCrystalStockForTier(reqTier);
        bool fixedSingleCrystalStage = target != null && target.EnhanceLevel < 5;
        int usedCrystals = fixedSingleCrystalStage ? 1 : Math.Clamp(_forgeCrystalCount, 1, 4);
        var crysTex = GetCrystalTextureForTier(reqTier);
        Color crysGlow = reqTier switch
        {
            1 => new Color(0.24f, 0.92f, 0.48f, 0.42f * pulse),
            2 => new Color(0.24f, 0.76f, 1.00f, 0.45f * pulse),
            _ => new Color(0.78f, 0.36f, 1.00f, 0.48f * pulse)
        };

        // Top-right Compact Bookmark Tabs on Parchment: 强化 | 镶嵌
        DrawCompactTabPill(BtnForgeTabEnhRect, "强化", _forgeTab == 0);
        DrawCompactTabPill(BtnForgeTabGemRect, "镶嵌", _forgeTab == 1);

        // 2. Central Golden Equipment Socket (402, 224, 82x82)
        Rect2 mainSocket = new(402f, 224f, 82f, 82f);
        Vector2 mainC = mainSocket.GetCenter();

        float tetherSec = Time.GetTicksMsec() * 0.0016f;
        if (_forgeTab == 0)
        {
            for (int ci = 0; ci < 4; ci++)
            {
                bool activeSlot = ci < usedCrystals && ci < crystalStock;
                if (activeSlot && _texSoftRadialGlow != null)
                {
                    for (int mi = 0; mi < 5; mi++)
                    {
                        float u = ((tetherSec + mi * 0.20f + ci * 0.13f) % 1f);
                        Vector2 mp = ForgeCrystalCenters[ci].Lerp(mainC, u);
                        float ma = MathF.Sin(u * MathF.PI);
                        DrawTextureRect(_texSoftRadialGlow, new Rect2(mp.X - 7f, mp.Y - 7f, 14f, 14f), false, new Color(crysGlow.R, crysGlow.G, crysGlow.B, 0.68f * ma));
                        DrawFlashStar4(mp, 4.2f, 1.4f, new Color(crysGlow.R, crysGlow.G, crysGlow.B, 0.85f * ma), Colors.White, u * 3f);
                    }
                    QueueRedraw();
                }
            }
        }
        else if (target != null && _texSoftRadialGlow != null)
        {
            for (int ci = 0; ci < target.SocketedGems.Count && ci < 4; ci++)
            {
                var gs = GemCatalog.Get(target.SocketedGems[ci]);
                Color gc = gs != null ? GetGemColor(gs.Kind) : new Color("#fde047");
                for (int mi = 0; mi < 5; mi++)
                {
                    float u = ((tetherSec + mi * 0.20f + ci * 0.15f) % 1f);
                    Vector2 mp = ForgeCrystalCenters[ci].Lerp(mainC, u);
                    float ma = MathF.Sin(u * MathF.PI);
                    DrawTextureRect(_texSoftRadialGlow, new Rect2(mp.X - 7f, mp.Y - 7f, 14f, 14f), false, new Color(gc.R, gc.G, gc.B, 0.70f * ma));
                    DrawFlashStar4(mp, 4.2f, 1.4f, new Color(gc.R, gc.G, gc.B, 0.88f * ma), Colors.White, u * 3f);
                }
                QueueRedraw();
            }
        }

        if (target != null)
        {
            Color rCol = GetRarityColor(target.Rarity);
            if (_texSoftRadialGlow != null)
                DrawTextureRect(_texSoftRadialGlow, new Rect2(mainC.X - 44f * pulse, mainC.Y - 44f * pulse, 88f * pulse, 88f * pulse), false, new Color(rCol.R, rCol.G, rCol.B, 0.38f));
            DrawItemUiIcon(target, mainC, 72f);
            if (target.EnhanceLevel > 0)
            {
                DrawChamferedPlaque(new Rect2(mainSocket.End.X - 30f, mainSocket.Position.Y + 2f, 28f, 16f), 3f, new Color(0.16f, 0.08f, 0.03f, 0.90f));
                DrawStringShadow(new Vector2(mainSocket.End.X - 30f, mainSocket.Position.Y + 14f), $"+{target.EnhanceLevel}", 11, new Color("#fde047"), HorizontalAlignment.Center, 28f);
            }
        }

        if (_forgeTab == 0)
        {
            // 3. 4 Circular Enhancement Crystal Sockets
            for (int ci = 0; ci < 4; ci++)
            {
                Vector2 cc = ForgeCrystalCenters[ci];
                bool filled = ci < usedCrystals;
                bool hasEnough = ci < crystalStock;
                if (filled && hasEnough)
                {
                    if (_texSoftRadialGlow != null)
                        DrawTextureRect(_texSoftRadialGlow, new Rect2(cc.X - 30f * pulse, cc.Y - 30f * pulse, 60f * pulse, 60f * pulse), false, crysGlow);
                    if (crysTex != null)
                        DrawTextureRect(crysTex, new Rect2(cc.X - 21f, cc.Y - 21f, 42f, 42f), false);
                }
                else if (filled && !hasEnough)
                {
                    if (crysTex != null)
                        DrawTextureRect(crysTex, new Rect2(cc.X - 18f, cc.Y - 18f, 36f, 36f), false, new Color(1f, 0.45f, 0.45f, 0.35f));
                    DrawStringShadow(new Vector2(cc.X - 16f, cc.Y + 4f), "不足", 10, new Color("#fca5a5"), HorizontalAlignment.Center, 32f);
                }
                else
                {
                    DrawString(_font, new Vector2(cc.X - 16f, cc.Y + 4f), "晶石", HorizontalAlignment.Center, 32f, 10, new Color(0.85f, 0.74f, 0.56f, 0.55f));
                }
            }

            // 4. Diamond Lucky Gem Socket
            Vector2 gemC = BtnForgeGemRect.GetCenter();
            if (_useLuckyGem && _world.LuckyGems > 0)
            {
                if (_texSoftRadialGlow != null)
                    DrawTextureRect(_texSoftRadialGlow, new Rect2(gemC.X - 28f * pulse, gemC.Y - 28f * pulse, 56f * pulse, 56f * pulse), false, new Color(1f, 0.85f, 0.25f, 0.45f));
                if (_texMatLuckyGem != null)
                    DrawTextureRect(_texMatLuckyGem, new Rect2(gemC.X - 20f, gemC.Y - 20f, 40f, 40f), false);
            }
            else if (_texMatLuckyGem != null)
            {
                DrawTextureRect(_texMatLuckyGem, new Rect2(gemC.X - 16f, gemC.Y - 16f, 32f, 32f), false, new Color(1f, 1f, 1f, 0.22f));
            }
            DrawStringShadow(new Vector2(gemC.X - 78f, gemC.Y + 40f), $"幸运宝石 ×{_world.LuckyGems} (点切+25%)", 10, new Color("#fef08a"), HorizontalAlignment.Center, 156f);
            DrawChamferedPlaque(new Rect2(258f, 542f, 370f, 22f), 5f, new Color(0.12f, 0.06f, 0.03f, 0.80f));
            DrawStringShadow(new Vector2(262f, 557f), _forgeMessage, 11, new Color("#fef3c7"), HorizontalAlignment.Center, 362f);

            // 5. Right Parchment: Enhancement Stats & Progress
            if (target != null)
            {
                string title = $"{target.Name}  +{target.EnhanceLevel}";
                DrawString(_font, new Vector2(692f, 232f), title, HorizontalAlignment.Center, 290f, 16, new Color("#451a03"));
                DrawString(_font, new Vector2(692f, 249f), $"[{GetRarityLabel(target.Rarity)}]  ·  最高可强化至 +10", HorizontalAlignment.Center, 290f, 10, new Color("#92400e"));

                Rect2 statBox = new(702f, 258f, 272f, 82f);
                DrawChamferedPlaque(statBox, 6f, new Color(0.45f, 0.28f, 0.12f, 0.11f));
                DrawChamferedOutline(statBox, 6f, new Color(0.58f, 0.38f, 0.18f, 0.45f), 1.2f);

                var nxt = ForgeAndEconomyService.PreviewNextStats(target);
                int nextLv = Math.Min(10, target.EnhanceLevel + 1);

                string prevTitle = target.EnhanceLevel >= 10 ? "★ 已强化至满级 (+10)" : $"强化属性预览（+{target.EnhanceLevel}  →  +{nextLv}）";
                DrawString(_font, new Vector2(714f, 274f), prevTitle, HorizontalAlignment.Left, -1, 11, new Color("#78350f"));

                float sy = 291f;
                if (target.Atk > 0)
                {
                    DrawString(_font, new Vector2(716f, sy), $"物理攻击：{(int)target.Atk}", HorizontalAlignment.Left, -1, 11, new Color("#451a03"));
                    if (target.EnhanceLevel < 10) DrawString(_font, new Vector2(842f, sy), $"→  {(int)nxt.Atk} (+{(int)(nxt.Atk - target.Atk)})", HorizontalAlignment.Left, -1, 11, new Color("#15803d"));
                    sy += 15.5f;
                }
                if (target.Mag > 0)
                {
                    DrawString(_font, new Vector2(716f, sy), $"魔法攻击：{(int)target.Mag}", HorizontalAlignment.Left, -1, 11, new Color("#451a03"));
                    if (target.EnhanceLevel < 10) DrawString(_font, new Vector2(842f, sy), $"→  {(int)nxt.Mag} (+{(int)(nxt.Mag - target.Mag)})", HorizontalAlignment.Left, -1, 11, new Color("#15803d"));
                    sy += 15.5f;
                }
                if (target.Def > 0)
                {
                    DrawString(_font, new Vector2(716f, sy), $"物理防御：{(int)target.Def}", HorizontalAlignment.Left, -1, 11, new Color("#451a03"));
                    if (target.EnhanceLevel < 10) DrawString(_font, new Vector2(842f, sy), $"→  {(int)nxt.Def} (+{(int)(nxt.Def - target.Def)})", HorizontalAlignment.Left, -1, 11, new Color("#15803d"));
                    sy += 15.5f;
                }
                if (target.BonusHp > 0 && sy <= 338f)
                {
                    DrawString(_font, new Vector2(716f, sy), $"最大生命：{(int)target.BonusHp}", HorizontalAlignment.Left, -1, 11, new Color("#451a03"));
                    if (target.EnhanceLevel < 10) DrawString(_font, new Vector2(842f, sy), $"→  {(int)nxt.Hp} (+{(int)(nxt.Hp - target.BonusHp)})", HorizontalAlignment.Left, -1, 11, new Color("#15803d"));
                    sy += 15.5f;
                }
                if (target.BonusMp > 0 && sy <= 338f)
                {
                    DrawString(_font, new Vector2(716f, sy), $"最大魔法：{(int)target.BonusMp}", HorizontalAlignment.Left, -1, 11, new Color("#451a03"));
                    if (target.EnhanceLevel < 10) DrawString(_font, new Vector2(842f, sy), $"→  {(int)nxt.Mp} (+{(int)(nxt.Mp - target.BonusMp)})", HorizontalAlignment.Left, -1, 11, new Color("#15803d"));
                }

                string stoneName = ForgeAndEconomyService.GetCrystalTierName(reqTier);
                Rect2 crysRow = new(702f, 348f, 272f, 48f);
                DrawChamferedPlaque(crysRow, 6f, new Color(0.45f, 0.28f, 0.12f, 0.10f));
                if (crysTex != null)
                    DrawTextureRect(crysTex, new Rect2(708f, 354f, 34f, 34f), false);
                DrawString(_font, new Vector2(746f, 368f), $"{stoneName}", HorizontalAlignment.Left, -1, 12, new Color("#451a03"));
                Color stockCol = crystalStock >= usedCrystals ? new Color("#15803d") : new Color("#b91c1c");
                string crysUsageTxt = fixedSingleCrystalStage ? $"必成固定 1 颗 · 现有 {crystalStock}" : $"放入 {usedCrystals}/4 颗 · 现有 {crystalStock}";
                DrawString(_font, new Vector2(746f, 387f), crysUsageTxt, HorizontalAlignment.Left, 146f, 10, stockCol);
                bool canEditCrys = target.EnhanceLevel >= 5 && target.EnhanceLevel < 10;
                DrawCarvedWoodButton(BtnForgeCrystalMinusRect, "-", false, canEditCrys);
                DrawCarvedWoodButton(BtnForgeCrystalPlusRect, "+", false, canEditCrys);

                float rateF = ForgeAndEconomyService.ComputeSuccessRate(target.EnhanceLevel, usedCrystals, _useLuckyGem && _world.LuckyGems > 0, target.EnhanceFailBlessing);
                int ratePct = (int)MathF.Round(rateF * 100f);
                DrawString(_font, new Vector2(704f, 417f), "强化成功率", HorizontalAlignment.Left, -1, 12, new Color("#5c3317"));
                if (target.EnhanceFailBlessing > 0)
                {
                    DrawString(_font, new Vector2(772f, 417f), $"保底祝福 +{target.EnhanceFailBlessing}%", HorizontalAlignment.Left, -1, 11, new Color("#b45309"));
                }
                DrawString(_font, new Vector2(910f, 417f), $"{ratePct}%", HorizontalAlignment.Right, 62f, 13, ratePct >= 80 ? new Color("#15803d") : new Color("#b45309"));
                Rect2 barBg = new(704f, 424f, 268f, 14f);
                DrawNineSliceTexture(_texUiDarkWoodPlaque, barBg.Grow(1.5f), 30f, 6f);
                Color barFill = ratePct >= 85 ? new Color("#16a34a") : (ratePct >= 55 ? new Color("#d97706") : new Color("#dc2626"));
                DrawGlossyBar(barBg.Grow(-1.5f), rateF, rateF, new Color("#1a0e07"), barFill);

                int goldCost = ForgeAndEconomyService.GetGoldCost(target.EnhanceLevel);
                Color goldCol = _world.SharedGold >= goldCost ? new Color("#14532d") : new Color("#b91c1c");
                DrawString(_font, new Vector2(692f, 466f), $"锻造消耗：{goldCost}G  （共享金币：{_world.SharedGold}G）", HorizontalAlignment.Center, 290f, 12, goldCol);
            }
            bool canEnhanceNow = target != null && target.EnhanceLevel < 10;
            DrawCarvedWoodButton(BtnForgeDoRect, target != null && target.EnhanceLevel >= 10 ? "已满 +10" : "强化 [Enter]", canEnhanceNow, canEnhanceNow);
            bool canTab0Reset = target != null && (target.EnhanceLevel > 0 || target.SocketedGems.Count > 0);
            DrawCarvedWoodButton(BtnForgeTab0ResetRect, "重置", false, canTab0Reset);
        }
        else
        {
            // GEM SOCKETING TAB: Left 4 circular sockets act as the weapon's 1~4 Gem Sockets!
            int maxS = target?.EffectiveMaxSockets ?? 0;
            for (int ci = 0; ci < 4; ci++)
            {
                Vector2 cc = ForgeCrystalCenters[ci];
                if (target != null && ci < target.SocketedGems.Count)
                {
                    DrawSocketGemIcon(target.SocketedGems[ci], cc, 44f);
                }
                else if (ci < maxS)
                {
                    DrawArc(cc, 22f, 0f, MathF.Tau, 24, new Color(0.98f, 0.86f, 0.42f, 0.65f), 1.6f, true);
                    DrawString(_font, new Vector2(cc.X - 18f, cc.Y + 4f), "空孔", HorizontalAlignment.Center, 36f, 11, new Color("#fef08a"));
                }
                else
                {
                    DrawCircle(cc, 22f, new Color(0.08f, 0.05f, 0.03f, 0.55f));
                    DrawString(_font, new Vector2(cc.X - 20f, cc.Y + 4f), "未开孔", HorizontalAlignment.Center, 40f, 9, new Color("#9ca3af"));
                }
            }
            Vector2 gemC = BtnForgeGemRect.GetCenter();
            DrawStringShadow(new Vector2(gemC.X - 82f, gemC.Y + 40f), $"已镶嵌 {target?.SocketedGems.Count ?? 0} / {maxS} 孔", 11, new Color("#fef08a"), HorizontalAlignment.Center, 164f);
            DrawChamferedPlaque(new Rect2(258f, 542f, 370f, 22f), 5f, new Color(0.12f, 0.06f, 0.03f, 0.80f));
            DrawStringShadow(new Vector2(262f, 557f), _forgeMessage, 11, new Color("#fef3c7"), HorizontalAlignment.Center, 362f);

            // Right Parchment: 1阶 / 2阶 / 3阶 Tier Switcher + 4 Distinct Attribute Gems!
            if (target != null)
            {
                DrawString(_font, new Vector2(692f, 232f), $"{target.Name}  ·  孔位 {target.SocketedGems.Count}/{maxS}", HorizontalAlignment.Center, 290f, 14, new Color("#451a03"));
            }
            DrawCompactTabPill(BtnForgeGemT1Rect, "1阶", _forgeGemTierTab == 1);
            DrawCompactTabPill(BtnForgeGemT2Rect, "2阶", _forgeGemTierTab == 2);
            DrawCompactTabPill(BtnForgeGemT3Rect, "3阶", _forgeGemTierTab == 3);

            var tierGems = GemCatalog.ByTier(_forgeGemTierTab);
            for (int gi = 0; gi < tierGems.Length; gi++)
            {
                var gs = tierGems[gi];
                int stock = _world.SocketGemBag.GetValueOrDefault(gs.Id);
                int col = gi % 2;
                int row = gi / 2;
                Rect2 tileR = new(700f + col * 140f, 276f + row * 53f, 134f, 47f);
                bool hov = tileR.HasPoint(_mousePos);
                Color gc = GetGemColor(gs.Kind);

                // Carved dark-mahogany & antique-gold jewel inlay tile (100% cohesive with Forge frame!)
                Color tileBg = stock > 0
                    ? (hov ? new Color("#5c2d14") : new Color("#3c1f10"))
                    : new Color(0.24f, 0.15f, 0.10f, 0.72f);
                Color tileBorder = hov
                    ? new Color("#fde047")
                    : (stock > 0 ? new Color("#c89b4b") : new Color(0.48f, 0.34f, 0.20f, 0.55f));
                DrawChamferedPlaque(tileR, 5f, tileBg);
                DrawChamferedOutline(tileR, 5f, tileBorder, hov ? 1.8f : 1.1f);

                // Recessed circular velvet jewel socket on left
                Vector2 ic = new(tileR.Position.X + 21f, tileR.GetCenter().Y);
                DrawCircle(ic, 16f, new Color(0.12f, 0.06f, 0.03f, 0.85f));
                DrawArc(ic, 16f, 0f, MathF.Tau, 18, new Color(gc.R, gc.G, gc.B, 0.55f), 1.1f, true);
                DrawSocketGemIcon(gs.Id, ic, 26f);

                DrawString(_font, new Vector2(tileR.Position.X + 41f, tileR.Position.Y + 18f), gs.ShortTag, HorizontalAlignment.Left, 60f, 10, stock > 0 ? new Color("#fef3c7") : new Color("#a8947d"));
                DrawString(_font, new Vector2(tileR.Position.X + 41f, tileR.Position.Y + 36f), gs.StatText, HorizontalAlignment.Left, 50f, 10, stock > 0 ? new Color("#86efac") : new Color("#7c6a58"));

                // Top-right gilded stock count badge (cleanly separated above bottom-right [3合1] button!)
                Rect2 badge = new(tileR.End.X - 30f, tileR.Position.Y + 4f, 26f, 16f);
                DrawChamferedPlaque(badge, 3f, stock > 0 ? new Color("#92400e") : new Color(0.22f, 0.16f, 0.12f, 0.85f));
                DrawChamferedOutline(badge, 3f, stock > 0 ? new Color("#fbbf24") : new Color("#574637"), 0.9f);
                DrawString(_font, new Vector2(badge.Position.X, badge.Position.Y + 12f), $"×{stock}", HorizontalAlignment.Center, badge.Size.X, 9, stock > 0 ? new Color("#fef08a") : new Color("#8a7968"));

                if (gs.Tier < 3 && stock >= 3)
                {
                    int synthFee = gs.Tier == 1 ? 150 : 450;
                    Rect2 synthR = new(tileR.End.X - 60f, tileR.Position.Y + 25f, 56f, 18f);
                    bool sHov = synthR.HasPoint(_mousePos);
                    DrawThreeSliceHoriz(_texUiBtnGold, synthR, 28f, 7f, sHov ? new Color(1.12f, 1.06f, 0.96f, 1f) : Colors.White);
                    DrawStringShadow(new Vector2(synthR.Position.X, synthR.Position.Y + 13f), $"合·{synthFee}G", 8, new Color("#fef9c3"), HorizontalAlignment.Center, synthR.Size.X);
                }
            }

            bool canReset = target != null && (target.EnhanceLevel > 0 || target.SocketedGems.Count > 0);
            DrawCarvedWoodButton(BtnForgeOpenResetRect, "重置装备", canReset, canReset);
        }

        // 6. Bottom 7 Sculpted Equipment Selector Sockets (y=598, 62x62) + Pagination Arrows
        if (_world.SharedInventory.Count > 7)
        {
            DrawChamferedPlaque(BtnForgeStripPrevRect, 5f, BtnForgeStripPrevRect.HasPoint(_mousePos) ? new Color("#6b361a") : new Color("#4a2612"));
            DrawChamferedOutline(BtnForgeStripPrevRect, 5f, new Color("#fbbf24"), 1.2f);
            DrawStringShadow(new Vector2(BtnForgeStripPrevRect.Position.X, BtnForgeStripPrevRect.Position.Y + 24f), "◀", 12, new Color("#fef08a"), HorizontalAlignment.Center, BtnForgeStripPrevRect.Size.X);
            DrawChamferedPlaque(BtnForgeStripNextRect, 5f, BtnForgeStripNextRect.HasPoint(_mousePos) ? new Color("#6b361a") : new Color("#4a2612"));
            DrawChamferedOutline(BtnForgeStripNextRect, 5f, new Color("#fbbf24"), 1.2f);
            DrawStringShadow(new Vector2(BtnForgeStripNextRect.Position.X, BtnForgeStripNextRect.Position.Y + 24f), "▶", 12, new Color("#fef08a"), HorizontalAlignment.Center, BtnForgeStripNextRect.Size.X);
        }
        int pageBase = (_bagSelectedIdx / 7) * 7;
        ItemInstance? hoveredForgeStripItem = null;
        Rect2? hoveredForgeStripRect = null;
        for (int si = 0; si < 7; si++)
        {
            int idx = pageBase + si;
            Rect2 sr = new(ForgeSlotXs[si], 598f, 62f, 62f);
            if (idx < _world.SharedInventory.Count)
            {
                var it = _world.SharedInventory[idx];
                bool sel = (idx == _bagSelectedIdx);
                if (sr.HasPoint(_mousePos) && _resetModalItemUuid == null) { hoveredForgeStripItem = it; hoveredForgeStripRect = sr; }
                Color rCol = GetRarityColor(it.Rarity);
                if (_texSoftRadialGlow != null)
                    DrawTextureRect(_texSoftRadialGlow, new Rect2(sr.GetCenter() - new Vector2(28f, 28f), new Vector2(56f, 56f)), false, new Color(rCol.R, rCol.G, rCol.B, sel ? 0.44f : 0.22f));
                DrawItemUiIcon(it, sr.GetCenter(), 52f);
                if (sel)
                    DrawChamferedOutline(sr, 6f, new Color("#fde047"), 2.4f);
                if (it.EnhanceLevel > 0)
                    DrawStringShadow(new Vector2(sr.End.X - 24f, sr.Position.Y + 14f), $"+{it.EnhanceLevel}", 10, new Color("#fde047"));
                for (int pi = 0; pi < _world.Players.Count; pi++)
                {
                    var pl = _world.Players[pi];
                    bool eqByPl = pl.EquippedGear.ContainsValue(it.Uuid)
                        || pl.Loadouts.Any(lo => lo.TwoHandUuid == it.Uuid || lo.RightHandUuid == it.Uuid || lo.LeftHandUuid == it.Uuid);
                    if (eqByPl)
                    {
                        Rect2 pBadge = new(sr.Position.X + 2f, sr.Position.Y + 2f, 20f, 13f);
                        DrawChamferedPlaque(pBadge, 2.5f, pi == 0 ? new Color("#15803d") : new Color("#1d4ed8"));
                        DrawString(_font, new Vector2(pBadge.Position.X, pBadge.Position.Y + 10f), $"{pi + 1}P", HorizontalAlignment.Center, pBadge.Size.X, 8, Colors.White);
                        break;
                    }
                }
                if (it.IsLocked)
                    DrawCircle(new Vector2(sr.Position.X + 8f, sr.End.Y - 8f), 3.5f, new Color("#fbbf24"));
            }
        }
        if (hoveredForgeStripItem != null && _resetModalItemUuid == null)
            DrawEnhancedEquipTooltip(hoveredForgeStripItem, fromShop: false, anchorSlotRect: hoveredForgeStripRect);
        DrawDualModeResetModal();
    }

    private void DrawBagModal()
    {
        DrawRect(new Rect2(0, 0, 1280, 720), new Color(0.04f, 0.03f, 0.02f, 0.72f));

        // Keep REAL bottom-left 1P & bottom-right 2P HUD Skill+Item Docks bright, unobstructed & directly interactive above dimmer!
        if (_world.Players.Count > 0)
        {
            DrawUnifiedPlayerActionAndItemDock(_world.Players[0], 0);
            if (_world.Players.Count > 1)
                DrawUnifiedPlayerActionAndItemDock(_world.Players[1], 1);
        }

        // Enter compact elevated Bag transform (0.830x centered at y=+2, leaving y>=596 100% clear for bottom HUD docks!)
        Vector2 rawScreenMouse = _mousePos;
        _inBagLocalDraw = true;
        _mousePos = ScreenToBag(rawScreenMouse);
        DrawSetTransformMatrix(BagViewTransform);

        int preViewPi = Math.Clamp(_bagViewPlayer, 0, Math.Max(0, _world.Players.Count - 1));
        // 0. Protruding Upper-Left 1P / 2P Hero Portrait Side-Bookmark Tab Cards (tucked seamlessly behind the left book cover!)
        DrawBagHeroSideTabs(preViewPi);

        // 1. Sculpted Non-Rectangular Open-Grimoire Fantasy Bag Frame (1280x720 transparent silhouette!)
        if (_texUiBagPanel != null)
        {
            DrawTextureRect(_texUiBagPanel, new Rect2(new Vector2(6f, 8f), BagPanelSize), false, new Color(0f, 0f, 0f, 0.45f));
            DrawTextureRect(_texUiBagPanel, new Rect2(BagPanelPos, BagPanelSize), false);
        }

        // Top crimson winged ribbon title & hover ring over painted ruby close medallion
        DrawStringShadow(new Vector2(440f, 52f), "角色装备与共享背包", 24, new Color("#fef08a"), HorizontalAlignment.Center, 400f);
        if (BtnBagCloseRect.HasPoint(_mousePos) && _pendingSellMode == 0 && !_dismantleConfirmOpen && _resetModalItemUuid == null)
            DrawArc(BtnBagCloseRect.GetCenter(), 27f, 0f, MathF.Tau, 24, new Color(1f, 0.92f, 0.48f, 0.88f), 2.2f);

        if ((_dragItemUuid != null || _dragItemPressUuid != null) && !_gearAuditMode && !_syntheticInputDragActive && !Input.IsMouseButtonPressed(MouseButton.Left))
        {
            _dragItemUuid = null;
            _dragItemPressUuid = null;
            _dragFromPaperDollPlayer = -1;
        }
        int viewPi = Math.Clamp(_bagViewPlayer, 0, Math.Max(0, _world.Players.Count - 1));
        ItemInstance? dragItem = FindBagItemByUuid(_dragItemUuid);

        // 2. Left Arched Paper-Doll Character Alcove
        if (_world.Players.Count > 0)
            DrawPaperDollPanel(viewPi, dragItem);

        // 3. Right Page: 4 Clean Category Bookmark Tabs (装备 | 药水 | 晶石 | 宝石)
        DrawBookmarkTabLabel(BtnBagTabEquipRect,      "装备", _bagTab == 0);
        DrawBookmarkTabLabel(BtnBagTabPotionRect,     "药水", _bagTab == 2);
        DrawBookmarkTabLabel(BtnBagTabCrystalNewRect, "晶石", _bagTab == 1 && _bagMatSubTab == 0);
        DrawBookmarkTabLabel(BtnBagTabGemNewRect,     "宝石", _bagTab == 1 && _bagMatSubTab == 1);

        var viewPlayer = _world.Players.Count > 0 ? _world.Players[viewPi] : null;

        if (_bagTab == 0)
        {
            // Full 6x6 TRUE 1:1 SQUARE recessed dark-walnut & bronze inventory tray (378x378 framing 36 square 58x58 cells!)
            Rect2 tray = new(700f, 192f, 378f, 378f);
            DrawChamferedPlaque(tray, 7f, new Color(0.24f, 0.14f, 0.08f, 0.92f));
            DrawChamferedPlaque(new Rect2(tray.Position + new Vector2(3f, 3f), tray.Size - new Vector2(6f, 6f)), 5f, new Color(0.18f, 0.10f, 0.06f, 0.95f));
            DrawChamferedOutline(tray, 7f, new Color("#a87b3c"), 1.6f);

            float switchPulse = _bagSwitchPulseTicks > 0 ? (_bagSwitchPulseTicks / 22f) : 0f;
            bool multiSelectMode = _sellSelectMode || _bagDismantleMode;
            var bagItems = _world.GetUnequippedBagItems();
            string? selectedUuid = (_bagSelectedIdx >= 0 && _bagSelectedIdx < _world.SharedInventory.Count)
                ? _world.SharedInventory[_bagSelectedIdx].Uuid
                : null;

            int pageStart = _bagPage * SimulationWorld.BagPageSize;
            for (int i = 0; i < SimulationWorld.BagPageSize; i++)
            {
                int gIdx = pageStart + i;
                Rect2 cell = GetBagCellRect(i);
                bool isLockedSlot = gIdx >= _world.UnlockedBagSlots;
                bool hov = cell.HasPoint(_mousePos) && !_bagUnlockConfirmOpen && !_dismantleConfirmOpen && _pendingSellMode == 0 && _resetModalItemUuid == null;

                if (isLockedSlot)
                {
                    bool isNextUnlock = (gIdx == _world.UnlockedBagSlots);

                    if (_texUiSlotCell != null)
                        DrawTextureRect(_texUiSlotCell, cell, false, isNextUnlock ? new Color(0.84f, 0.75f, 0.63f, 0.98f) : new Color(0.68f, 0.58f, 0.48f, 0.96f));
                    else
                        DrawChamferedPlaque(cell, 6f, new Color(0.22f, 0.14f, 0.09f, 0.96f));

                    // Soft recessed antique umber shade inside the slot frame
                    Rect2 innerSeal = new(cell.Position + new Vector2(4f, 4f), cell.Size - new Vector2(8f, 8f));
                    DrawChamferedPlaque(innerSeal, 4f, new Color(0.11f, 0.07f, 0.04f, isNextUnlock ? 0.24f : 0.36f));

                    if (isNextUnlock && _texSoftRadialGlow != null)
                    {
                        float pulseA = hov ? 0.36f : (0.16f + 0.06f * MathF.Sin(Time.GetTicksMsec() * 0.005f));
                        DrawTextureRect(_texSoftRadialGlow, new Rect2(cell.GetCenter() - new Vector2(22f, 22f), new Vector2(44f, 44f)), false, new Color(1.0f, 0.85f, 0.30f, pulseA));
                    }

                    // Hand-painted filigree brass padlock icon centered cleanly (1:1 square, ZERO gold price text on the cell!)
                    if (_texUiSlotLock != null)
                    {
                        float lkSz = isNextUnlock ? (hov ? 38f : 36f) : 34f;
                        Color lkTint = isNextUnlock
                            ? (hov ? new Color(1.12f, 1.08f, 1.0f, 1f) : Colors.White)
                            : (hov ? new Color(0.92f, 0.86f, 0.78f, 0.96f) : new Color(0.76f, 0.70f, 0.62f, 0.88f));
                        DrawTextureRect(_texUiSlotLock, new Rect2(cell.GetCenter() - new Vector2(lkSz * 0.5f, lkSz * 0.5f), new Vector2(lkSz, lkSz)), false, lkTint);
                    }

                    if (hov && !multiSelectMode)
                        DrawChamferedOutline(new Rect2(cell.Position + new Vector2(1f, 1f), cell.Size - new Vector2(2f, 2f)), 6f, new Color("#fde047"), 2.0f);
                    else if (isNextUnlock && !multiSelectMode)
                        DrawChamferedOutline(new Rect2(cell.Position + new Vector2(1f, 1f), cell.Size - new Vector2(2f, 2f)), 6f, new Color(0.94f, 0.74f, 0.26f, 0.70f), 1.4f);
                    continue;
                }

                bool hasItem = gIdx < bagItems.Count;
                var it = hasItem ? bagItems[gIdx] : null;
                var wear = it != null ? EvaluateItemWearability(it, viewPlayer) : (CanWear: true, ClassOk: true, LevelOk: true, ShortBadge: "", DetailReason: "");

                if (_texUiSlotCell != null)
                    DrawTextureRect(_texUiSlotCell, cell, false, hasItem ? Colors.White : new Color(0.96f, 0.91f, 0.83f, 0.95f));

                if (hasItem && it != null)
                {
                    Color rCol = GetRarityColor(it.Rarity);
                    bool sellChecked = _sellSelectMode && _sellSelectedUuids.Contains(it.Uuid);
                    bool disChecked = _bagDismantleMode && _bagDismantleSelected.Contains(it.Uuid);
                    bool sel = !multiSelectMode && it.Uuid == selectedUuid;

                    float baseGlowA = (sellChecked || disChecked) ? 0.44f : (hov ? 0.38f : (sel ? 0.34f : 0.26f));
                    float glowA = multiSelectMode
                        ? baseGlowA
                        : (wear.CanWear ? Math.Min(0.60f, baseGlowA + switchPulse * 0.22f) : baseGlowA * 0.28f);
                    if (_texSoftRadialGlow != null)
                        DrawTextureRect(_texSoftRadialGlow, new Rect2(cell.GetCenter() - new Vector2(23f, 23f), new Vector2(46f, 46f)), false, new Color(rCol.R, rCol.G, rCol.B, glowA));
                    if (!multiSelectMode && wear.CanWear && switchPulse > 0.02f && _texSoftRadialGlow != null)
                        DrawTextureRect(_texSoftRadialGlow, new Rect2(cell.GetCenter() - new Vector2(25f, 25f), new Vector2(50f, 50f)), false, new Color(1.0f, 0.90f, 0.36f, switchPulse * 0.25f));

                    Color iconTint = (multiSelectMode || wear.CanWear)
                        ? Colors.White
                        : new Color(0.86f, 0.84f, 0.82f, 0.95f);
                    DrawItemUiIcon(it, cell.GetCenter(), 47f, iconTint);

                    // Clean translucent tea-umber film overlay (透明蒙层, 33% alpha) on items current character cannot wear
                    if (!multiSelectMode && !wear.CanWear)
                    {
                        Rect2 veilRect = new(cell.Position + new Vector2(2.5f, 2.5f), cell.Size - new Vector2(5f, 5f));
                        DrawChamferedPlaque(veilRect, 5f, new Color(0.12f, 0.08f, 0.05f, 0.33f));
                        DrawChamferedOutline(veilRect, 5f, new Color(1.0f, 0.93f, 0.82f, 0.11f), 1.0f);
                    }

                    if (multiSelectMode && it.IsLocked)
                        DrawChamferedPlaque(cell, 6f, new Color(0.12f, 0.08f, 0.05f, 0.44f));
                    else if (sellChecked)
                        DrawChamferedPlaque(cell, 6f, new Color(0.85f, 0.22f, 0.14f, 0.22f));
                    else if (disChecked)
                    {
                        DrawChamferedPlaque(cell, 6f, new Color(0.58f, 0.20f, 0.92f, 0.30f));
                        DrawChamferedOutline(cell, 6f, new Color("#c084fc"), 2.4f);
                        DrawChamferedPlaque(new Rect2(cell.Position.X + 3f, cell.Position.Y + 3f, 18f, 16f), 3f, new Color("#7e22ce"));
                        DrawString(_font, new Vector2(cell.Position.X + 3f, cell.Position.Y + 14.5f), "拆", HorizontalAlignment.Center, 18f, 10, Colors.White);
                    }

                    Color idleRim = (!multiSelectMode && !wear.CanWear)
                        ? new Color(0.42f, 0.29f, 0.19f, 0.42f)
                        : (switchPulse > 0.05f && wear.CanWear ? new Color(1.0f, 0.86f, 0.32f, 0.92f) : new Color(rCol.R, rCol.G, rCol.B, 0.88f));
                    Color rimCol = sellChecked ? new Color("#ef4444")
                        : (disChecked ? new Color("#c084fc")
                        : (hov ? (wear.CanWear || multiSelectMode ? new Color("#f59e0b") : new Color("#d97706"))
                        : (sel ? (wear.CanWear ? new Color("#d97706") : new Color(0.54f, 0.37f, 0.22f, 0.58f)) : idleRim)));
                    DrawChamferedOutline(new Rect2(cell.Position + new Vector2(1f, 1f), cell.Size - new Vector2(2f, 2f)),
                        6f, rimCol, sellChecked || disChecked || hov ? 2.2f : 1.5f);

                    if (it.EnhanceLevel > 0)
                    {
                        DrawChamferedPlaque(new Rect2(cell.End.X - 25f, cell.Position.Y + 3f, 22f, 14f), 3f, new Color(0.18f, 0.09f, 0.03f, 0.88f));
                        DrawString(_font, new Vector2(cell.End.X - 24f, cell.Position.Y + 13.5f), $"+{it.EnhanceLevel}", HorizontalAlignment.Center, 20f, 10, new Color("#fde047"));
                    }
                    if (it.IsLocked)
                    {
                        DrawChamferedPlaque(new Rect2(cell.Position.X + 3f, cell.Position.Y + 3f, 16f, 14f), 3f, new Color(0.48f, 0.30f, 0.05f, 0.92f));
                        DrawChamferedOutline(new Rect2(cell.Position.X + 3f, cell.Position.Y + 3f, 16f, 14f), 3f, new Color("#fde047"), 1.0f);
                        DrawString(_font, new Vector2(cell.Position.X + 3f, cell.Position.Y + 13.5f), "锁", HorizontalAlignment.Center, 16f, 9, new Color("#fef08a"));
                    }
                    if (_sellSelectMode && !it.IsLocked)
                    {
                        Rect2 cb = new(cell.Position.X + 3f, cell.Position.Y + 3f, 17f, 17f);
                        DrawChamferedPlaque(cb, 3f, sellChecked ? new Color("#dc2626") : new Color(0.14f, 0.09f, 0.05f, 0.78f));
                        DrawChamferedOutline(cb, 3f, sellChecked ? new Color("#fde047") : new Color("#c89b4b"), 1.2f);
                        if (sellChecked)
                            DrawStringShadow(new Vector2(cb.Position.X, cb.Position.Y + 14f), "✓", 12, Colors.White, HorizontalAlignment.Center, cb.Size.X);
                    }
                }
                else if (hov)
                {
                    DrawChamferedOutline(cell, 6f, new Color(0.68f, 0.48f, 0.22f, 0.48f), 1.4f);
                }
            }

            // Dedicated 10-Page Pagination Bar (y=579..601)
            DrawChamferedPlaque(BtnBagPagePrevRect, 4f, _bagPage > 0 ? new Color("#4a2612") : new Color(0.45f, 0.34f, 0.22f, 0.35f));
            DrawChamferedOutline(BtnBagPagePrevRect, 4f, new Color("#b8893a"), 1.0f);
            DrawString(_font, new Vector2(BtnBagPagePrevRect.Position.X, BtnBagPagePrevRect.Position.Y + 15.5f), "◀", HorizontalAlignment.Center, BtnBagPagePrevRect.Size.X, 10, _bagPage > 0 ? new Color("#fef08a") : new Color("#8c6b4a"));

            for (int pg = 0; pg < SimulationWorld.TotalBagPages; pg++)
            {
                Rect2 pr = GetBagPageBtnRect(pg);
                bool activePg = pg == _bagPage;
                bool hovPg = pr.HasPoint(_mousePos) && !_bagUnlockConfirmOpen && !_dismantleConfirmOpen && _pendingSellMode == 0 && _resetModalItemUuid == null;
                bool pgFullyLocked = pg * SimulationWorld.BagPageSize >= _world.UnlockedBagSlots;
                Color pBg = activePg
                    ? new Color("#7f1d1d")
                    : (hovPg ? new Color("#5c2f16") : (pgFullyLocked ? new Color(0.73f, 0.63f, 0.50f, 0.90f) : new Color(0.89f, 0.81f, 0.66f, 0.94f)));
                Color pRim = activePg ? new Color("#fde047") : new Color(0.58f, 0.38f, 0.18f, 0.60f);
                DrawChamferedPlaque(pr, 4f, pBg);
                DrawChamferedOutline(pr, 4f, pRim, activePg ? 1.5f : 1.0f);
                Color pFg = activePg ? new Color("#fef08a") : (hovPg ? new Color("#fef3c7") : (pgFullyLocked ? new Color("#5c3a1e") : new Color("#451a03")));
                DrawString(_font, new Vector2(pr.Position.X, pr.Position.Y + 15.5f), $"{pg + 1}", HorizontalAlignment.Center, pr.Size.X, 11, pFg);
            }

            DrawChamferedPlaque(BtnBagPageNextRect, 4f, _bagPage < SimulationWorld.TotalBagPages - 1 ? new Color("#4a2612") : new Color(0.45f, 0.34f, 0.22f, 0.35f));
            DrawChamferedOutline(BtnBagPageNextRect, 4f, new Color("#b8893a"), 1.0f);
            DrawString(_font, new Vector2(BtnBagPageNextRect.Position.X, BtnBagPageNextRect.Position.Y + 15.5f), "▶", HorizontalAlignment.Center, BtnBagPageNextRect.Size.X, 10, _bagPage < SimulationWorld.TotalBagPages - 1 ? new Color("#fef08a") : new Color("#8c6b4a"));

            // Unified 5-Button Bottom Action Toolbar (y=600..628, aligned directly under the 6x6 square tray!)
            Rect2 bottomBar = new(704f, 599f, 370f, 30f);
            if (_sellSelectMode)
            {
                int selCnt = 0;
                int selGold = 0;
                foreach (var it in _world.SharedInventory)
                {
                    if (_sellSelectedUuids.Contains(it.Uuid) && string.IsNullOrEmpty(GetEquippedOwnerTag(it.Uuid)))
                    {
                        selCnt++;
                        selGold += it.SellValue;
                    }
                }
                DrawChamferedPlaque(bottomBar, 5f, new Color(0.28f, 0.12f, 0.07f, 0.95f));
                DrawChamferedOutline(bottomBar, 5f, new Color("#e0a94c"), 1.3f);
                DrawStringShadow(new Vector2(714f, 619f), $"已勾选 {selCnt} 件  ·  +{selGold}G", 11, selCnt > 0 ? new Color("#fde047") : new Color("#e7d5b4"), HorizontalAlignment.Left, 182f);
                DrawCarvedWoodButton(BtnBagSellConfirmRect, "确认出售", selCnt > 0, selCnt > 0);
                DrawCarvedWoodButton(BtnBagSellCancelRect, "取消", false);
            }
            else if (!_bagDismantleMode)
            {
                DrawCarvedWoodButton(BtnBagActionSortRect,      "一键整理", false);
                DrawCarvedWoodButton(BtnBagActionSellWhiteRect, "卖白装",   false);
                DrawCarvedWoodButton(BtnBagActionBatchSellRect, "一键出售", true);
                DrawCarvedWoodButton(BtnBagActionMultiSellRect, "多选出售", false);
                DrawCarvedWoodButton(BtnBagDismantleToggleRect, "批量拆解", false);
            }
        }
        else if (_bagTab == 2)
        {
            DrawBagPotionTab();
        }
        else
        {
            // 「晶石 / 宝石」 Tab (switched directly via top bookmark tabs — zero redundant 132px sub-tab planks!)
            if (_bagMatSubTab == 1)
            {
                DrawCompactTabPill(BtnBagGemT1Rect, "1阶", _bagGemTierTab == 1);
                DrawCompactTabPill(BtnBagGemT2Rect, "2阶", _bagGemTierTab == 2);
                DrawCompactTabPill(BtnBagGemT3Rect, "3阶", _bagGemTierTab == 3);
                string tierTitle = _bagGemTierTab switch { 1 => "初阶镶嵌宝石", 2 => "精纯镶嵌宝石", _ => "圣辉镶嵌宝石" };
                DrawString(_font, new Vector2(914f, 214f), tierTitle, HorizontalAlignment.Right, 162f, 11, new Color("#6b3f1d"));

                // Recessed carved wooden jewel tray aligned strictly to 700..1078 (378px width, zero right protrusion!)
                Rect2 jewelTray = new(700f, 226f, 378f, 286f);
                DrawChamferedPlaque(jewelTray, 8f, new Color(0.24f, 0.13f, 0.06f, 0.92f));
                DrawChamferedOutline(jewelTray, 8f, new Color("#c89b4b"), 1.6f);

                var tierGems = GemCatalog.ByTier(_bagGemTierTab);
                for (int gi = 0; gi < tierGems.Length; gi++)
                {
                    Rect2 gr = GetBagGemSlotRect(gi);
                    var gs = tierGems[gi];
                    int cnt = _world.SocketGemBag.GetValueOrDefault(gs.Id);
                    bool sel = gi == Math.Clamp(_bagSelectedMatIdx, 0, tierGems.Length - 1);
                    bool hov = gr.HasPoint(_mousePos);
                    Color gc = GetGemColor(gs.Kind);

                    Color slotBg = sel ? new Color("#4d2510") : (hov ? new Color("#401f0e") : new Color("#2b1509"));
                    Color slotRim = sel ? new Color("#fde047") : (hov ? new Color("#d9a94e") : new Color(0.68f, 0.48f, 0.22f, 0.65f));
                    DrawChamferedPlaque(gr, 6f, slotBg);
                    DrawChamferedOutline(gr, 6f, slotRim, sel ? 2.0f : 1.1f);

                    Vector2 gcPos = new(gr.GetCenter().X, gr.Position.Y + 42f);
                    DrawCircle(gcPos, 24f, new Color(0.10f, 0.05f, 0.02f, 0.78f));
                    DrawArc(gcPos, 24f, 0f, MathF.Tau, 22, new Color(gc.R, gc.G, gc.B, sel ? 0.75f : 0.42f), 1.2f, true);
                    DrawSocketGemIcon(gs.Id, gcPos, 40f);

                    DrawStringShadow(new Vector2(gr.Position.X, gr.Position.Y + 86f), gs.ShortTag, 11, new Color("#fef3c7"), HorizontalAlignment.Center, gr.Size.X);
                    DrawString(_font, new Vector2(gr.Position.X, gr.Position.Y + 104f), gs.StatText, HorizontalAlignment.Center, gr.Size.X, 10, new Color("#86efac"));

                    Rect2 stPill = new(gr.End.X - 28f, gr.Position.Y + 4f, 24f, 15f);
                    DrawChamferedPlaque(stPill, 3f, cnt > 0 ? new Color("#92400e") : new Color(0.18f, 0.12f, 0.08f, 0.85f));
                    DrawString(_font, new Vector2(stPill.Position.X, stPill.Position.Y + 11.5f), $"×{cnt}", HorizontalAlignment.Center, 24f, 9, cnt > 0 ? new Color("#fef08a") : new Color("#8a7968"));
                }

                var sg = tierGems[Math.Clamp(_bagSelectedMatIdx, 0, tierGems.Length - 1)];
                int scnt = _world.SocketGemBag.GetValueOrDefault(sg.Id);
                Rect2 detG = new(700f, 522f, 378f, 62f);
                DrawChamferedPlaque(detG, 6f, new Color(0.95f, 0.89f, 0.76f, 0.98f));
                DrawChamferedOutline(detG, 6f, new Color(0.58f, 0.38f, 0.18f, 0.45f), 1.2f);
                DrawString(_font, new Vector2(708f, 541f), $"【{sg.Name}】  拥有 ×{scnt}  ·  镶嵌效果：{sg.StatText}", HorizontalAlignment.Left, 362f, 12, new Color("#451a03"));
                DrawString(_font, new Vector2(708f, 559f), $"获取：{sg.SourceText}（右键装备选「宝石镶嵌」或前往铁匠铺）", HorizontalAlignment.Left, 362f, 10, new Color("#14532d"));
                DrawString(_font, new Vector2(708f, 576f), "共8类独立造型属性宝石（物攻/魔攻/暴击/暴伤/生命/防御/魔力/移速），可无损卸下", HorizontalAlignment.Left, 362f, 9, new Color("#78350f"));
            }
            else
            {
            // 「晶石」 Tab: 4 Hand-Painted Enhancement Crystal & Lucky Gem Cards aligned inside 700..1078!
            var mats = new (string Name, int Count, Texture2D? Tex, Color Accent, string Usage, string Source)[]
            {
                ("低级强化晶石", _world.LowCrystals,  _texMatCrystalLow,  new Color("#22c55e"), "用于装备 +0 → +3 强化（每次可放1~4颗）", "获取：第1~4关怪物(20%)、关底BOSS必掉2颗"),
                ("中级强化晶石", _world.MidCrystals,  _texMatCrystalMid,  new Color("#38bdf8"), "用于装备 +3 → +7 强化（每次可放1~4颗）", "获取：第5~8关怪物(20%)、关底BOSS必掉2颗"),
                ("高级强化晶石", _world.HighCrystals, _texMatCrystalHigh, new Color("#a855f7"), "用于装备 +7 → +10 神兵强化（每多1颗+12%成功率）", "获取：第9~11关怪物(20%)、关底BOSS必掉2颗"),
                ("幸运宝石",     _world.LuckyGems,    _texMatLuckyGem,    new Color("#f59e0b"), "铁匠铺强化附加槽：额外 +25% 强化成功率", "获取：各关BOSS与通关奖励掉落")
            };

            DrawChamferedPlaque(new Rect2(698f, 196f, 382f, 316f), 8f, new Color(0.95f, 0.90f, 0.78f, 0.94f));
            DrawChamferedOutline(new Rect2(698f, 196f, 382f, 316f), 8f, new Color(0.62f, 0.44f, 0.24f, 0.40f), 1.1f);
            for (int mi = 0; mi < mats.Length; mi++)
            {
                Rect2 mr = GetBagCrystalCardRect(mi);
                bool sel = mi == _bagSelectedMatIdx;
                var m = mats[mi];
                DrawChamferedPlaque(mr, 7f, sel ? new Color(0.99f, 0.95f, 0.84f, 1f) : new Color(0.92f, 0.85f, 0.71f, 0.96f));
                DrawChamferedOutline(mr, 7f, sel ? new Color("#d97706") : new Color(0.58f, 0.40f, 0.20f, 0.55f), sel ? 2.2f : 1.2f);
                DrawCircle(new Vector2(mr.Position.X + 34f, mr.GetCenter().Y), 24f, new Color(m.Accent.R, m.Accent.G, m.Accent.B, 0.22f));
                if (m.Tex != null)
                    DrawTextureRect(m.Tex, new Rect2(mr.Position.X + 12f, mr.GetCenter().Y - 22f, 44f, 44f), false);
                DrawString(_font, new Vector2(mr.Position.X + 62f, mr.Position.Y + 34f), m.Name, HorizontalAlignment.Left, 114f, 13, new Color("#451a03"));
                DrawString(_font, new Vector2(mr.Position.X + 62f, mr.Position.Y + 58f), $"拥有：×{m.Count}", HorizontalAlignment.Left, 114f, 13, m.Count > 0 ? new Color("#15803d") : new Color("#991b1b"));
            }

            // Bottom detail card for selected crystal/material
            var sm = mats[Math.Clamp(_bagSelectedMatIdx, 0, mats.Length - 1)];
            Rect2 det = new(700f, 522f, 378f, 62f);
            DrawChamferedPlaque(det, 6f, new Color(0.95f, 0.89f, 0.76f, 0.98f));
            DrawChamferedOutline(det, 6f, new Color(0.58f, 0.38f, 0.18f, 0.45f), 1.2f);
            DrawString(_font, new Vector2(702f, 543f), $"【{sm.Name}】  当前持有 {sm.Count} 个", HorizontalAlignment.Left, 376f, 12, new Color("#451a03"));
            DrawString(_font, new Vector2(702f, 561f), sm.Usage, HorizontalAlignment.Left, 376f, 10, new Color("#78350f"));
            DrawString(_font, new Vector2(702f, 578f), sm.Source, HorizontalAlignment.Left, 376f, 10, new Color("#14532d"));
            }
        }

        // Clean Top-Right Currency Plaque & Quick Shop Button (clear of the 4 bookmark tabs!)
        Rect2 curPlaque = new(766f, 102f, 204f, 26f);
        DrawChamferedPlaque(curPlaque, 5f, new Color(0.16f, 0.09f, 0.05f, 0.94f));
        DrawChamferedOutline(curPlaque, 5f, new Color("#b8893a"), 1.2f);
        if (_texLootCoin != null)
            DrawTextureRect(_texLootCoin, new Rect2(772f, 107f, 16f, 16f), false);
        string capTag = _bagTab == 2 ? $"药水{_world.SharedPotionBag.Count}/{PotionCatalog.All.Length}种" : $"{_world.UnequippedBagCount}/{_world.UnlockedBagSlots}格";
        DrawStringShadow(new Vector2(791f, 119.5f), $"{_world.SharedGold}G · 灵能 {_world.SpiritEnergy} · {capTag}", 11, new Color("#fef08a"), HorizontalAlignment.Left, 174f);
        DrawCarvedWoodButton(BtnBagQuickShopRect, "神兵商店[O]", true);

        if (_bagDismantleMode && _bagTab == 0)
        {
            var pv = _world.PreviewDismantleSelected(_bagDismantleSelected);
            Rect2 dBar = new(704f, 599f, 370f, 30f);
            DrawChamferedPlaque(dBar, 5f, new Color(0.26f, 0.14f, 0.08f, 0.95f));
            DrawChamferedOutline(dBar, 5f, new Color("#d4a24c"), 1.3f);
            DrawStringShadow(new Vector2(714f, 619f), $"已选 {pv.Count} 件 → +{pv.Energy} 灵能" + (pv.RefundCrystals > 0 ? $" +{pv.RefundCrystals}晶" : ""), 11, new Color("#fef08a"), HorizontalAlignment.Left, 182f);
            DrawCarvedWoodButton(BtnBagSellConfirmRect, "确认拆解", pv.Count > 0);
            DrawCarvedWoodButton(BtnBagSellCancelRect, "取消", false);
        }

        // Exit BagViewTransform back to unscaled 1280x720 Screen Space for razor-sharp Character Stats Ledger, Tooltips & Modals!
        DrawSetTransform(Vector2.Zero);
        _mousePos = rawScreenMouse;
        _inBagLocalDraw = false;

        if (_world.Players.Count > 0)
            DrawBagCharacterStatsLedger(viewPi);

        DrawBagHoverTooltips(viewPi, dragItem);
        DrawDismantleConfirmModal();
        DrawBagUnlockConfirmModal();
        DrawBagPotionOverlays();

        // 5. Dragging Item Preview under Cursor
        if (dragItem != null)
        {
            Rect2 dragRect = new(_mousePos.X - 30f, _mousePos.Y - 30f, 60f, 60f);
            DrawChamferedPlaque(dragRect, 6f, new Color(0.16f, 0.11f, 0.07f, 0.92f));
            DrawItemUiIcon(dragItem, dragRect.GetCenter(), 52f);
            DrawChamferedOutline(dragRect, 6f, GetRarityColor(dragItem.Rarity), 2.2f);
        }

        // 6. Scalable Vertical Multi-Select Rarity Batch Sell & Single-Sell Dialogs (Sculpted ui_modal_frame.png!)
        if (_pendingSellMode != 0)
        {
            DrawRect(new Rect2(0, 0, 1280, 720), new Color(0f, 0f, 0f, 0.64f));
            if (_pendingSellMode == 2)
            {
                Rect2 dlg = new(330f, 116f, 620f, 488f);
                if (_texUiModalFrame != null)
                {
                    DrawTextureRect(_texUiModalFrame, new Rect2(dlg.Position + new Vector2(6f, 8f), dlg.Size), false, new Color(0f, 0f, 0f, 0.50f));
                    DrawTextureRect(_texUiModalFrame, dlg, false);
                }
                else
                {
                    DrawChamferedPlaque(dlg, 14f, new Color("#4a2511"));
                    DrawChamferedPlaque(new Rect2(dlg.Position + new Vector2(6f, 6f), dlg.Size - new Vector2(12f, 12f)), 10f, new Color("#f3e5c8"));
                }
                DrawStringShadow(new Vector2(440f, 165f), "批量出售 · 按装备品质勾选", 18, new Color("#fef08a"), HorizontalAlignment.Center, 400f);
                Rect2 batchCloseR = new(889f, 162f, 44f, 44f);
                if (batchCloseR.HasPoint(_mousePos))
                    DrawArc(batchCloseR.GetCenter(), 20f, 0f, MathF.Tau, 24, new Color(1f, 0.92f, 0.48f, 0.90f), 2.2f);

                // Quick action pills
                DrawCarvedWoodButton(BtnSellQuickLowRect,   "快捷勾选白/绿/蓝装", false);
                DrawCarvedWoodButton(BtnSellQuickClearRect, "清空勾选",       false);
                DrawString(_font, new Vector2(680f, 243f), "（已穿戴/锁定自动保护）", HorizontalAlignment.Left, 186f, 10, new Color("#78350f"));

                // Vertical multi-select rarity list (6 rows: Common..Mythic)
                var (totalCnt, totalGold, perRarity) = _world.PreviewBatchSellBySet(_sellSelectedRarities);
                for (int ri = 0; ri < BatchSellRarityOrder.Length; ri++)
                {
                    Rarity r = BatchSellRarityOrder[ri];
                    Rect2 row = GetBatchSellRowRect(ri);
                    var (rc, rg) = perRarity[r];
                    bool checkedOn = rc > 0 && _sellSelectedRarities.Contains(r);
                    bool hov = rc > 0 && row.HasPoint(_mousePos);
                    Color rCol = GetRarityColor(r);

                    Color rowFill = checkedOn
                        ? new Color(0.98f, 0.94f, 0.82f, 1f)
                        : (hov ? new Color(0.94f, 0.88f, 0.76f, 1f) : new Color(0.89f, 0.82f, 0.69f, 0.92f));
                    DrawChamferedPlaque(row, 6f, rowFill);
                    DrawChamferedOutline(row, 6f, checkedOn ? new Color("#d97706") : new Color(0.58f, 0.40f, 0.22f, 0.45f), checkedOn ? 2.0f : 1.1f);

                    // Custom ornate checkbox on the left
                    Rect2 cb = new(row.Position.X + 14f, row.Position.Y + 6f, 22f, 22f);
                    DrawChamferedPlaque(cb, 4f, checkedOn ? new Color("#15803d") : new Color("#e7d5b4"));
                    DrawChamferedOutline(cb, 4f, checkedOn ? new Color("#fde047") : new Color("#8b5a2b"), 1.6f);
                    if (checkedOn)
                        DrawStringShadow(new Vector2(cb.Position.X, cb.Position.Y + 17f), "✓", 15, Colors.White, HorizontalAlignment.Center, cb.Size.X);

                    // Faceted rarity color gem emblem
                    Vector2 gemP = new(row.Position.X + 54f, row.GetCenter().Y);
                    Vector2[] gDia = { gemP + new Vector2(0, -8), gemP + new Vector2(7, 0), gemP + new Vector2(0, 8), gemP + new Vector2(-7, 0) };
                    DrawColoredPolygon(gDia, rCol);
                    DrawPolyline(new[] { gDia[0], gDia[1], gDia[2], gDia[3], gDia[0] }, new Color("#451a03"), 1.4f, true);

                    // Rarity title + high-tier safety badge
                    DrawString(_font, new Vector2(row.Position.X + 74f, row.Position.Y + 23f), GetRarityLabel(r), HorizontalAlignment.Left, -1, 13, new Color("#451a03"));
                    if (r is Rarity.Legend or Rarity.Mythic)
                    {
                        Rect2 protTag = new(row.Position.X + 150f, row.Position.Y + 8f, 74f, 18f);
                        DrawChamferedPlaque(protTag, 3f, new Color(0.65f, 0.14f, 0.14f, 0.16f));
                        DrawString(_font, new Vector2(protTag.Position.X, protTag.Position.Y + 13f), "高阶珍品", HorizontalAlignment.Center, 74f, 10, new Color("#991b1b"));
                    }

                    // Right-aligned live count & gold subtotal
                    string rightTxt = rc > 0 ? $"{rc} 件  ·  +{rg}G" : "0 件";
                    DrawString(_font, new Vector2(row.End.X - 166f, row.Position.Y + 23f), rightTxt, HorizontalAlignment.Right, 152f, 13, rc > 0 ? new Color("#92400e") : new Color("#8c6b4a"));
                }

                // Summary bar above Confirm/Cancel
                Rect2 sumBar = new(414f, 444f, 452f, 34f);
                DrawChamferedPlaque(sumBar, 6f, new Color(0.32f, 0.18f, 0.08f, 0.14f));
                DrawString(_font, new Vector2(414f, 466f), $"合计选中 {totalCnt} 件装备  ·  预计获得 +{totalGold} 共享金币", HorizontalAlignment.Center, 452f, 13, totalCnt > 0 ? new Color("#991b1b") : new Color("#5c3317"));

                DrawCarvedWoodButton(BtnSellConfirmOkRect, "确认出售", true);
                DrawCarvedWoodButton(BtnSellConfirmCancelRect, "取消", false);
            }
            else
            {
                Rect2 dlg = new(370f, 190f, 540f, 340f);
                if (_texUiModalFrame != null)
                {
                    DrawTextureRect(_texUiModalFrame, new Rect2(dlg.Position + new Vector2(5f, 7f), dlg.Size), false, new Color(0f, 0f, 0f, 0.48f));
                    DrawTextureRect(_texUiModalFrame, dlg, false);
                }
                else
                {
                    DrawChamferedPlaque(dlg, 12f, new Color("#4a2511"));
                    DrawChamferedPlaque(new Rect2(dlg.Position + new Vector2(5f, 5f), dlg.Size - new Vector2(10f, 10f)), 9f, new Color("#f3e5c8"));
                }
                DrawStringShadow(new Vector2(450f, 226f), "出售装备二次确认", 17, new Color("#fef08a"), HorizontalAlignment.Center, 380f);
                Rect2 sellCloseR = new(854f, 222f, 40f, 40f);
                if (sellCloseR.HasPoint(_mousePos))
                    DrawArc(sellCloseR.GetCenter(), 18f, 0f, MathF.Tau, 22, new Color(1f, 0.92f, 0.48f, 0.88f), 2.0f);
                DrawMultilineString(_font, new Vector2(438f, 314f), _pendingSellSummary, HorizontalAlignment.Center, 404f, 14, 2, new Color("#451a03"));
                DrawString(_font, new Vector2(438f, 378f), "（出售后装备将无法找回，请确认后再点击）", HorizontalAlignment.Center, 404f, 12, new Color("#991b1b"));
                DrawCarvedWoodButton(new Rect2(476f, 434f, 148f, 38f), "确认出售", true);
                DrawCarvedWoodButton(new Rect2(656f, 434f, 148f, 38f), "取消", false);
            }
        }

        // 7. Right-Click Equipment Context Dropdown Menu & Dual-Mode Reset Modal
        DrawBagContextMenu();
        DrawDualModeResetModal();
    }

    private void DrawBagUnlockConfirmModal()
    {
        if (!_bagUnlockConfirmOpen || _world.UnlockedBagSlots >= SimulationWorld.MaxSharedBagSlots) return;
        DrawRect(new Rect2(0, 0, 1280f, 720f), new Color(0.03f, 0.01f, 0.01f, 0.62f));

        Rect2 box = new(370f, 190f, 540f, 340f);
        if (_texUiModalFrame != null)
        {
            DrawTextureRect(_texUiModalFrame, new Rect2(box.Position + new Vector2(5f, 7f), box.Size), false, new Color(0f, 0f, 0f, 0.48f));
            DrawTextureRect(_texUiModalFrame, box, false);
        }
        else
        {
            DrawChamferedPlaque(box, 10f, new Color("#f3e5c8"));
            DrawChamferedOutline(box, 10f, new Color("#c89b4b"), 1.6f);
        }

        int nextSlot = _world.UnlockedBagSlots;
        int cost = SimulationWorld.GetBagSlotUnlockCost(nextSlot);
        bool canAfford = _world.SharedGold >= cost;
        int pageNo = (nextSlot / SimulationWorld.BagPageSize) + 1;
        int rowInPage = ((nextSlot % SimulationWorld.BagPageSize) / SimulationWorld.BagGridColumns) + 1;
        int colInRow = (nextSlot % SimulationWorld.BagGridColumns) + 1;

        DrawStringShadow(new Vector2(450f, 226f), "解锁背包格子", 18, new Color("#fef08a"), HorizontalAlignment.Center, 380f);
        Rect2 closeGem = new(854f, 222f, 40f, 40f);
        if (closeGem.HasPoint(_mousePos))
            DrawArc(closeGem.GetCenter(), 18f, 0f, MathF.Tau, 22, new Color(1f, 0.92f, 0.48f, 0.88f), 2.0f);

        if (_bagUnlockClickedSlot > nextSlot)
            DrawString(_font, new Vector2(436f, 286f), $"按顺序逐格开启：本次将解锁第 {pageNo} 页 · 第 {rowInPage} 排第 {colInRow} 格", HorizontalAlignment.Center, 408f, 12, new Color("#9a3412"));
        else
            DrawString(_font, new Vector2(436f, 286f), $"位置：第 {pageNo} 页  ·  第 {rowInPage} 排第 {colInRow} 格", HorizontalAlignment.Center, 408f, 12, new Color("#78350f"));

        DrawString(_font, new Vector2(436f, 320f), $"确认消耗 {cost} 金币解锁该背包格子吗？", HorizontalAlignment.Center, 408f, 16, new Color("#451a03"));
        DrawString(_font, new Vector2(436f, 352f), $"当前金币：{_world.SharedGold}G   ·   背包容量：{nextSlot} → {nextSlot + 1} / {SimulationWorld.MaxSharedBagSlots} 格", HorizontalAlignment.Center, 408f, 13, canAfford ? new Color("#166534") : new Color("#b91c1c"));
        DrawString(_font, new Vector2(436f, 384f), $"（本排每格解锁费用均为 {cost}G，下一排费用将阶梯递增）", HorizontalAlignment.Center, 408f, 11, new Color("#78350f"));

        Rect2 okBtn = new(476f, 434f, 148f, 38f);
        Rect2 noBtn = new(656f, 434f, 148f, 38f);
        DrawCarvedWoodButton(okBtn, canAfford ? "确认解锁" : "金币不足", canAfford, canAfford);
        DrawCarvedWoodButton(noBtn, "取消", false);
    }

    private void HandleBagUnlockConfirmClick(Vector2 mp)
    {
        Rect2 box = new(370f, 190f, 540f, 340f);
        Rect2 okBtn = new(476f, 434f, 148f, 38f);
        Rect2 noBtn = new(656f, 434f, 148f, 38f);
        Rect2 closeGem = new(854f, 222f, 40f, 40f);
        if (okBtn.HasPoint(mp))
        {
            var res = _world.UnlockNextBagSlot();
            ShowToast(res.Message, res.Ok ? new Color("#4ade80") : new Color("#fca5a5"));
            PlaySfx(res.Ok ? "forge_ok" : "forge_fail", 0f, -3f, 0);
            if (res.Ok)
            {
                int justUnlockedIdx = Math.Max(0, _world.UnlockedBagSlots - 1);
                _bagPage = Math.Clamp(justUnlockedIdx / SimulationWorld.BagPageSize, 0, SimulationWorld.TotalBagPages - 1);
                _bagUnlockConfirmOpen = false;
                _bagUnlockClickedSlot = -1;
                MarkAutoSaveDirty();
            }
            QueueRedraw();
            return;
        }
        if (noBtn.HasPoint(mp) || closeGem.HasPoint(mp) || !box.HasPoint(mp))
        {
            _bagUnlockConfirmOpen = false;
            _bagUnlockClickedSlot = -1;
            PlaySfx("ui_click", 0f, -5f, 0);
            QueueRedraw();
        }
    }

    private void DrawBookmarkTabLabel(Rect2 r, string label, bool active)
    {
        bool hov = r.HasPoint(_mousePos);
        if (active)
        {
            if (_texUiBagTabActive != null)
                DrawTextureRect(_texUiBagTabActive, new Rect2(r.Position.X, 135f, 81f, 43f), false);
            else
                DrawChamferedPlaque(new Rect2(r.Position + new Vector2(2f, 2f), r.Size - new Vector2(4f, 2f)), 4f, new Color("#f0dfb8"));
        }
        else if (hov)
        {
            DrawChamferedPlaque(new Rect2(r.Position.X + 4f, 141f, r.Size.X - 8f, 29f), 4f, new Color(1f, 0.93f, 0.76f, 0.18f));
        }
        Color ink = active ? new Color("#7c2d12") : (hov ? new Color("#2b1204") : new Color("#4a2812"));
        float textY = active ? 160.5f : 162.5f;
        DrawString(_font, new Vector2(r.Position.X, textY), label, HorizontalAlignment.Center, r.Size.X, active ? 14 : 13, ink);
    }

    private void DrawBagButton(Rect2 rect, string label, bool active) => DrawCarvedWoodButton(rect, label, active);

    private void DrawBagHeroSideTabs(int activePi)
    {
        bool modalBlocked = _bagUnlockConfirmOpen || _dismantleConfirmOpen || _pendingSellMode != 0 || _resetModalItemUuid != null;
        DrawHeroSideBookmarkTabs(activePi, 114f, 174f, modalBlocked);
    }

    private void DrawHeroSideBookmarkTabs(int activePi, float panelLeftX, float topY, bool modalBlocked)
    {
        if (_world.Players.Count == 0) return;

        for (int pi = 0; pi < _world.Players.Count; pi++)
        {
            var pl = _world.Players[pi];
            bool active = (pi == activePi);
            Rect2 hitRect = GetHeroSideBookmarkHitRect(pi, activePi, panelLeftX, topY);
            bool hov = !modalBlocked && _world.Players.Count > 1 && hitRect.HasPoint(_mousePos);

            // Single source of truth: drawn visible outer rect [cardX..panelLeftX, cardY..cardY+94] matches GetHeroSideBookmarkHitRect 1:1!
            float cardX = hitRect.Position.X;
            float cardY = hitRect.Position.Y;
            float spineJoinX = panelLeftX + 22f; // extends 22px behind the panel's left wooden edge for a zero-seam physical tuck!
            Rect2 card = new(cardX, cardY, spineJoinX - cardX, 94f);
            float visRight = panelLeftX - 1f;
            float visW = visRight - cardX;
            float visCx = cardX + visW * 0.5f;

            // 1) Cast drop shadow & sculpted mahogany bookmark plaque body
            DrawChamferedPlaque(new Rect2(card.Position + new Vector2(2f, 4f), card.Size), 8f, new Color(0.03f, 0.01f, 0.01f, 0.55f));
            DrawChamferedPlaque(card, 8f, new Color("#1d0c05"));

            Rect2 inner = new(card.Position + new Vector2(2f, 2f), card.Size - new Vector2(4f, 4f));
            Color woodFill = active
                ? new Color("#6e3514")
                : (hov ? new Color("#4c2510") : new Color("#2f180b"));
            DrawChamferedPlaque(inner, 6.5f, woodFill);

            // Warm top wood sheen & inner parchment/walnut inlay
            DrawChamferedPlaque(new Rect2(inner.Position.X + 2f, inner.Position.Y + 2f, visW - 4f, 34f), 5f,
                active ? new Color(1f, 0.85f, 0.44f, 0.22f) : new Color(0.95f, 0.78f, 0.50f, hov ? 0.14f : 0.07f));

            Color outerRim = active ? new Color("#fde047") : (hov ? new Color("#eab308") : new Color("#8c6535"));
            DrawChamferedOutline(inner, 6.5f, outerRim, active ? 2.0f : 1.3f);
            if (active)
                DrawChamferedOutline(new Rect2(inner.Position + new Vector2(2.5f, 2.5f), inner.Size - new Vector2(5f, 5f)), 5f, new Color(1f, 0.94f, 0.62f, 0.45f), 1.0f);

            // Left corner antique brass rivets
            DrawCircle(new Vector2(cardX + 7.5f, cardY + 8.5f), 1.8f, outerRim);
            DrawCircle(new Vector2(cardX + 7.5f, cardY + 85.5f), 1.8f, outerRim);

            // 2) Hand-painted portrait frame (_texUiSlotCell, 52x52 square) + class head portrait
            Rect2 pFrame = new(visCx - 26f, cardY + 20f, 52f, 52f);
            if (active && _texSoftRadialGlow != null)
            {
                Color auraCol = pl.Class == PlayerClass.Mage ? new Color(0.45f, 0.72f, 1.0f, 0.34f) : new Color(1.0f, 0.82f, 0.32f, 0.36f);
                DrawTextureRect(_texSoftRadialGlow, new Rect2(pFrame.GetCenter() - new Vector2(34f, 34f), new Vector2(68f, 68f)), false, auraCol);
            }
            if (_texUiSlotCell != null)
                DrawTextureRect(_texUiSlotCell, pFrame, false, active ? Colors.White : new Color(0.76f, 0.68f, 0.58f, 0.95f));
            else
                DrawChamferedPlaque(pFrame, 5f, new Color("#241208"));

            Rect2 pWell = new(pFrame.Position + new Vector2(4f, 4f), pFrame.Size - new Vector2(8f, 8f));
            Color wellBg = pl.Class == PlayerClass.Mage
                ? (active ? new Color("#1a2744") : new Color("#131b2e"))
                : (active ? new Color("#3b1a0e") : new Color("#26120a"));
            DrawChamferedPlaque(pWell, 4f, wellBg);

            // Always use the classic initial character-selection hero artwork (un-recolored _sheetSwordsman / _sheetMage)!
            var pSheet = pl.Class == PlayerClass.Mage ? _sheetMage : _sheetSwordsman;
            if (pSheet != null)
            {
                float fw = pSheet.GetWidth() / 5f;
                float fh = pSheet.GetHeight();
                Rect2 srcHead = pl.Class == PlayerClass.Mage
                    ? new Rect2(fw * 0.195f, fh * 0.062f, fw * 0.610f, fh * 0.610f)
                    : new Rect2(fw * 0.218f, fh * 0.062f, fw * 0.564f, fh * 0.564f);
                Color pTint = active ? Colors.White : (hov ? new Color(0.92f, 0.88f, 0.84f, 0.96f) : new Color(0.76f, 0.72f, 0.68f, 0.92f));
                DrawTextureRectRegion(pSheet, new Rect2(pWell.Position + new Vector2(1f, 1f), pWell.Size - new Vector2(2f, 2f)), srcHead, pTint);
            }
            DrawChamferedOutline(pWell, 4f, active ? new Color("#f59e0b") : new Color(0.55f, 0.38f, 0.20f, 0.75f), 1.2f);

            // 3) Prominent 1P / 2P Corner Crest Badge overlapping top-left of portrait card!
            Rect2 pTag = new(cardX + 6f, cardY + 5f, 32f, 17f);
            Color tagBg = pi == 0
                ? (active ? new Color("#b91c1c") : new Color("#6e1818"))
                : (active ? new Color("#1d4ed8") : new Color("#1e3163"));
            Color tagRim = active ? new Color("#fde047") : new Color("#cfa04a");
            DrawChamferedPlaque(pTag, 3.5f, tagBg);
            DrawChamferedOutline(pTag, 3.5f, tagRim, 1.3f);
            DrawStringShadow(new Vector2(pTag.Position.X, pTag.Position.Y + 13f), $"{pi + 1}P", 11,
                active ? new Color("#fef08a") : new Color("#e7d5b4"), HorizontalAlignment.Center, pTag.Size.X);

            // Compact level tag on top-right of visible card face
            DrawStringShadow(new Vector2(cardX + 40f, cardY + 17.5f), $"Lv.{pl.Level}", 10,
                active ? new Color("#fef3c7") : new Color("#bca78e"), HorizontalAlignment.Right, MathF.Max(28f, visW - 45f));

            // 4) Bottom Class Nameplate ("剑圣" / "法师")
            string clsShort = pl.Class == PlayerClass.Mage ? "星灵法师" : "疾风剑圣";
            Color clsCol = active ? new Color("#fef08a") : (hov ? new Color("#f3e5c8") : new Color("#bda88e"));
            DrawStringShadow(new Vector2(cardX + 3f, cardY + 86.5f), clsShort, 11, clsCol, HorizontalAlignment.Center, visW - 4f);

            // Subtle book-binding contact shadow where the bookmark card tucks under the panel's left wooden spine
            DrawRect(new Rect2(panelLeftX - 7f, cardY + 2f, 9f, 90f), new Color(0.04f, 0.02f, 0.01f, 0.34f));
        }
    }

    private void DrawPaperDollPanel(int playerIndex, ItemInstance? dragItem)
    {
        var p = _world.Players[playerIndex];
        var st = _world.GetPlayerStats(p);
        var lo = p.Loadouts[p.ActiveLoadoutIndex];

        // Archway crest stays uncovered! Compact gilded nameplate sits cleanly inside the dark upper alcove recess
        string curHeroTag = $"{playerIndex + 1}P · {(p.Class == PlayerClass.Mage ? "星灵法师" : "疾风剑圣")}  Lv.{p.Level}";
        DrawStringShadow(new Vector2(312f, 280f), curHeroTag, 12, new Color("#fef3c7"), HorizontalAlignment.Center, 160f);

        // Compact clickable Loadout I / II [C] switcher pill seated neatly above right-hand MainWeapon slot
        bool hovSwapLo = BtnBagLoadoutSwapRect.HasPoint(_mousePos) && !_bagUnlockConfirmOpen && !_dismantleConfirmOpen && _pendingSellMode == 0 && _resetModalItemUuid == null && _ctxMenuItemUuid == null;
        DrawChamferedPlaque(BtnBagLoadoutSwapRect, 4f, hovSwapLo ? new Color("#6b361a") : new Color("#3c1f10"));
        DrawChamferedOutline(BtnBagLoadoutSwapRect, 4f, hovSwapLo ? new Color("#fde047") : new Color("#c89b4b"), 1.2f);
        string swapKeyLbl = _input.GetKeyLabel(playerIndex == 0 ? "p1_swap" : "p2_swap");
        DrawStringShadow(new Vector2(BtnBagLoadoutSwapRect.Position.X, BtnBagLoadoutSwapRect.Position.Y + 16.5f), $"武组 {(p.ActiveLoadoutIndex == 0 ? "I" : "II")} [{swapKeyLbl}]", 10, new Color("#fef08a"), HorizontalAlignment.Center, BtnBagLoadoutSwapRect.Size.X);

        // Full-size Hero Sprite with LIVE equipped visual gear overlay!
        var eqCape   = GetEquippedItemInSlot(playerIndex, EquipSlot.Cape, false);
        var eqArmor  = GetEquippedItemInSlot(playerIndex, EquipSlot.Armor, false);
        var eqHelm   = GetEquippedItemInSlot(playerIndex, EquipSlot.Helmet, false);
        var eqBoots  = GetEquippedItemInSlot(playerIndex, EquipSlot.Boots, false);
        var eqMainWp = GetEquippedItemInSlot(playerIndex, EquipSlot.Weapon, false);
        var eqOffWp  = !lo.IsTwoHanded ? GetEquippedItemInSlot(playerIndex, EquipSlot.Weapon, true) : null;

        // True 1:1 square Paper-Doll (166x166 anchored at feet 392,468) — ZERO aspect-ratio distortion!
        float pdT = Time.GetTicksMsec() * 0.004f;
        float pdSize = 166f;
        Vector2 pdFoot = new(392f, 469f);
        var pdFootXf = new Transform2D(0f, pdFoot);

        // 0) Active 30s Potion Buff Subtle Underlay right beneath Archway Paper-Doll boots!
        float pdAuraSec = Time.GetTicksMsec() * 0.001f;
        float pdBootY = pdFoot.Y - 4f;
        DrawHeroPotionBuffUnderlay(p, pdFoot.X, pdBootY, 1, false, pdAuraSec, vfxScale: 1.85f, forceWindStreamers: true);

        // 1) Pixel-recolored Hero Sprite (or active Royal Pet Fusion Armor + Wings/Tail!) + 神力药水(身上淡淡红光) silhouette underlay!
        var sheet = ResolveHeroRenderSheet(p, 0, out int pdFrameIdx, out int pdTotalFrames);
        if (p.IsFusionArmorVisible)
        {
            DrawSetTransformMatrix(BagViewTransform * pdFootXf);
            DrawFusionBackAttachmentLocal(p, 0, pdSize, pdSize, Colors.White);
            DrawSetTransformMatrix(BagViewTransform);
        }
        if (p.BuffPowerTicks > 0 && sheet != null)
        {
            DrawSetTransformMatrix(BagViewTransform * pdFootXf);
            DrawHeroPotionRedBodyAuraLocal(p, sheet, pdFrameIdx, pdSize, pdSize, pdAuraSec, isOverlayPass: false);
            DrawSetTransformMatrix(BagViewTransform);
        }
        if (sheet != null)
        {
            float fw = sheet.GetWidth() / (float)Math.Max(1, pdTotalFrames);
            DrawTextureRectRegion(sheet, new Rect2(pdFoot.X - pdSize * 0.5f, pdFoot.Y - pdSize, pdSize, pdSize), new Rect2(pdFrameIdx * fw, 0, fw, sheet.GetHeight()));
        }

        // 2) Per-frame 1:1 uniform-scale gear accents (suppressed when fused) + 神力轻红覆光 + 嗜血药水(眼睛泛红光)!
        DrawSetTransformMatrix(BagViewTransform * pdFootXf);
        DrawHeroPotionRedBodyAuraLocal(p, sheet, pdFrameIdx, pdSize, pdSize, pdAuraSec, isOverlayPass: true);
        if (!p.IsFusionArmorVisible)
            DrawHeroGearAccentsLocal(p, 0, pdSize, pdSize, pdT, Colors.White);
        DrawHeroPotionRedEyesLocal(p, 0, pdSize, pdSize, pdAuraSec);
        DrawSetTransformMatrix(BagViewTransform);

        // 3) Hand-held Main-Hand / Two-Hand Weapon & Off-Hand anchored directly to hero's palm (screen-space & BagViewScale compensated!)
        if (eqMainWp != null)
        {
            Vector2 handBagPos = pdFoot + (p.Class == PlayerClass.Swordsman ? new Vector2(31f, -60f) : new Vector2(25f, -54f));
            Vector2 handPos = BagToScreen(handBagPos) - _worldRenderOffset;
            float wScale = (eqMainWp.HandType == HandType.TwoHand ? 2.25f : 1.95f) * BagViewScale;
            DrawItemMiniIcon(eqMainWp, handPos, wScale, 0.48f, gripPivot: true);
            if (eqMainWp.Category == WeaponCategory.DualBlades)
            {
                Vector2 offBladePos = BagToScreen(pdFoot + new Vector2(-28f, -58f)) - _worldRenderOffset;
                DrawItemMiniIcon(eqMainWp, offBladePos, 2.05f * BagViewScale, -0.52f, gripPivot: true, flipH: true);
            }
            DrawSetTransformMatrix(BagViewTransform);
        }
        if (eqOffWp != null)
        {
            bool isBanner = eqOffWp.Category == WeaponCategory.Banner;
            Vector2 offPos = BagToScreen(pdFoot + (isBanner ? new Vector2(-31f, -74f) : new Vector2(-26f, -60f))) - _worldRenderOffset;
            DrawItemMiniIcon(eqOffWp, offPos, (isBanner ? 1.95f : 1.65f) * BagViewScale, isBanner ? -0.08f : -0.14f, gripPivot: false);
            DrawSetTransformMatrix(BagViewTransform);
        }

        // 4) Active 30s Potion Buff Subtle Outer-Flank Wisps around Archway Paper-Doll!
        DrawHeroPotionBuffWisps(p, pdFoot.X, pdBootY, 1, pdAuraSec, vfxScale: 1.85f);

        // Equipment slots (4 left + 3 right + 2 pedestal accessories) aligned pixel-perfect inside sculpted wooden frames
        foreach (var (slot, isLeft, rect) in GetPaperDollSlots(playerIndex))
        {
            bool slotMatchesDrag = dragItem != null && dragItem.Slot == slot && !(dragItem.IsOffHandOnly && !isLeft) && !(isLeft && !dragItem.IsOffHandOnly);
            bool dragWearable = slotMatchesDrag && EvaluateItemWearability(dragItem!, p).CanWear;
            bool validDrop = slotMatchesDrag && dragWearable;
            bool invalidDrop = slotMatchesDrag && !dragWearable;
            var eqItem = GetEquippedItemInSlot(playerIndex, slot, isLeft);
            bool blockedBy2H = slot == EquipSlot.Weapon && isLeft && lo.IsTwoHanded;

            bool isPedestalAcc = slot == EquipSlot.Necklace || slot == EquipSlot.Talisman;
            if (isPedestalAcc)
            {
                if (_texUiSlotCell != null)
                    DrawTextureRect(_texUiSlotCell, rect, false);
                else
                {
                    DrawChamferedPlaque(rect, 6f, new Color(0.16f, 0.09f, 0.05f, 0.88f));
                    DrawChamferedOutline(rect, 6f, new Color("#a87b3c"), 1.3f);
                }
            }
            if (validDrop)
                DrawChamferedPlaque(rect, 6f, new Color(0.20f, 0.72f, 0.34f, 0.25f));
            else if (invalidDrop)
                DrawChamferedPlaque(rect, 6f, new Color(0.72f, 0.14f, 0.14f, 0.28f));
            else if (blockedBy2H)
                DrawChamferedPlaque(rect, 6f, new Color(0.55f, 0.14f, 0.14f, 0.24f));

            if (!blockedBy2H && eqItem != null)
            {
                Color rCol = GetRarityColor(eqItem.Rarity);
                float gHalf = isPedestalAcc ? 20f : 28f;
                if (_texSoftRadialGlow != null)
                    DrawTextureRect(_texSoftRadialGlow, new Rect2(rect.GetCenter() - new Vector2(gHalf, gHalf), new Vector2(gHalf * 2f, gHalf * 2f)), false, new Color(rCol.R, rCol.G, rCol.B, 0.30f));
                DrawItemUiIcon(eqItem, rect.GetCenter(), isPedestalAcc ? 38f : 54f);
                Color slotRim = validDrop ? new Color("#22c55e") : (invalidDrop ? new Color("#ef4444") : new Color(rCol.R, rCol.G, rCol.B, 0.80f));
                DrawChamferedOutline(rect, 6f, slotRim, (validDrop || invalidDrop) ? 2.2f : 1.8f);
                if (eqItem.EnhanceLevel > 0)
                {
                    DrawChamferedPlaque(new Rect2(rect.End.X - 24f, rect.Position.Y + 2f, 22f, 14f), 3f, new Color(0.18f, 0.09f, 0.03f, 0.88f));
                    DrawString(_font, new Vector2(rect.End.X - 23f, rect.Position.Y + 12.5f), $"+{eqItem.EnhanceLevel}", HorizontalAlignment.Center, 20f, 10, new Color("#fde047"));
                }
            }
            else
            {
                string emptyLbl = blockedBy2H ? "双手占" : (slot == EquipSlot.Weapon ? (isLeft ? "副手" : "主手") : SimulationWorld.GetSlotLabel(slot));
                DrawString(_font, new Vector2(rect.Position.X, rect.Position.Y + (isPedestalAcc ? 28f : 37f)), emptyLbl, HorizontalAlignment.Center, rect.Size.X, isPedestalAcc ? 10 : 11, isPedestalAcc ? new Color("#5c3317") : new Color("#d6c2a3"));
                if (validDrop) DrawChamferedOutline(rect, 6f, new Color("#22c55e"), 2.2f);
                else if (invalidDrop) DrawChamferedOutline(rect, 6f, new Color("#ef4444"), 2.2f);
            }
        }

        // Bottom-right slot (540, 489, 64x64): Active Pet Slot (click to open Shared Pet System!)
        var activeSp = p.ActiveSpirit;
        if (activeSp != null)
        {
            var spTex = GetPetFormTexture(activeSp);
            if (spTex != null)
                DrawTextureRect(spTex, new Rect2(BagPetSlotRect.Position.X + 7f, BagPetSlotRect.Position.Y + 2f, 50f, 50f), false);
            DrawChamferedOutline(BagPetSlotRect, 6f, BagPetSlotRect.HasPoint(_mousePos) ? new Color("#c084fc") : new Color("#cfa04a"), 1.6f);
            DrawStringShadow(new Vector2(BagPetSlotRect.Position.X - 4f, BagPetSlotRect.End.Y - 2f), $"{activeSp.Name}", 9, new Color("#fef3c7"), HorizontalAlignment.Center, BagPetSlotRect.Size.X + 8f);
        }
        else
        {
            DrawChamferedOutline(BagPetSlotRect, 6f, BagPetSlotRect.HasPoint(_mousePos) ? new Color("#c084fc") : new Color(0.68f, 0.50f, 0.28f, 0.65f), 1.4f);
            string emptyPetLbl = _world.SharedOwnedSpirits.Count > 0 ? "选宠出战" : "暂无宠物";
            DrawString(_font, new Vector2(BagPetSlotRect.Position.X, BagPetSlotRect.Position.Y + 37f), emptyPetLbl, HorizontalAlignment.Center, BagPetSlotRect.Size.X, 10, new Color("#d6c2a3"));
        }

        // Complete 14-attribute Character Ledger is rendered in unscaled screen space right below via DrawBagCharacterStatsLedger!
    }

    private void OpenPetModal(ScreenMode returnMode, int playerIndex)
    {
        CancelAllHeroCharges();
        for (int i = 0; i < _world.Players.Count; i++)
            _world.SyncActiveSpiritToBag(_world.Players[i]);
        _settingsMenuOpen = false;
        _petReleaseConfirmOpen = false;
        _petReleaseConfirmIds.Clear();
        _petReleaseSelectMode = false;
        _petReleaseSelectedIds.Clear();
        _petCtxSpiritId = null;
        _petReturnMode = returnMode;
        _petViewPlayer = Math.Clamp(playerIndex, 0, Math.Max(0, _world.Players.Count - 1));
        if (_world.SharedOwnedSpirits.Count > 0)
        {
            _petSelectedIdx = Math.Clamp(_petSelectedIdx, 0, _world.SharedOwnedSpirits.Count - 1);
            _petBagPage = Math.Clamp(_petBagPage, 0, (_world.SharedOwnedSpirits.Count - 1) / 16);
        }
        else
        {
            _petSelectedIdx = 0;
            _petBagPage = 0;
        }
        _mode = ScreenMode.PetModal;
        _world.IsPaused = true;
        PlaySfx("ui_click", 0f, -5f, 0);
        QueueRedraw();
    }

    private void OpenPetReleaseConfirm(IEnumerable<string> spiritIds)
    {
        var reqList = spiritIds.Distinct().ToList();
        if (reqList.Count == 0)
        {
            ShowToast("请先勾选至少 1 只未出战的宠物", new Color("#fca5a5"));
            return;
        }
        var validIds = new List<string>();
        bool hitDeployed = false;
        foreach (var id in reqList)
        {
            var sp = _world.SharedOwnedSpirits.FirstOrDefault(x => x.Id == id);
            if (sp == null) continue;
            if (_world.Players.Any(pl => pl.ActiveSpirit?.Id == id))
            {
                hitDeployed = true;
                continue;
            }
            validIds.Add(id);
        }
        if (validIds.Count == 0)
        {
            ShowToast(hitDeployed ? "出战中的宠物无法放生，请先召回休息" : "没有可放生的宠物", new Color("#fca5a5"));
            return;
        }
        _petCtxSpiritId = null;
        _petReleaseConfirmIds.Clear();
        _petReleaseConfirmIds.AddRange(validIds);
        _petReleaseConfirmOpen = true;
    }

    private Texture2D? GetPetFormTexture(string? lineId, bool isHealer, int form)
    {
        int idx = Math.Clamp(form - 1, 0, 3);
        if (lineId == "frost_dragon") return _texSpiritDragonForms[idx] ?? _texSpiritDragonForms[0];
        if (lineId == "flame_tiger")  return _texSpiritTigerForms[idx]  ?? _texSpiritTigerForms[0];
        if (isHealer || lineId == "water_fairy") return _texSpiritWaterForms[idx] ?? _texSpiritWater;
        if (lineId == "stone_golem") return _texSpiritStoneForms[idx] ?? _texSpiritStone;
        return _texSpiritMoonForms[idx] ?? _texSpiritMoon;
    }

    private Texture2D? GetPetFormTexture(SpiritInstance? sp)
        => sp == null ? null : GetPetFormTexture(sp.LineId, sp.IsHealer, sp.EvolutionForm);

    private Texture2D? GetPetTextureByLineId(string lineId)
        => GetPetFormTexture(lineId, lineId == "water_fairy", 1);

    private void DrawPetModal()
    {
        DrawRect(new Rect2(0, 0, 1280, 720), new Color(0.03f, 0.02f, 0.02f, 0.78f));

        int vpi = Math.Clamp(_petViewPlayer, 0, Math.Max(0, _world.Players.Count - 1));
        var curPlayer = _world.Players.Count > vpi ? _world.Players[vpi] : null;
        if (_world.SharedOwnedSpirits.Count > 0)
            _petSelectedIdx = Math.Clamp(_petSelectedIdx, 0, _world.SharedOwnedSpirits.Count - 1);
        _petBagPage = Math.Clamp(_petBagPage, 0, 2);

        // Top-left 1P / 2P sculpted hero bookmark tabs tucked behind painted wooden spine
        DrawHeroSideBookmarkTabs(vpi, 134f, 150f, _petReleaseConfirmOpen || _petCtxSpiritId != null);

        // Hand-painted carved mahogany, crimson-ribbon & ruby-medallion frame (_texUiModalFrame)
        Rect2 panel = PetModalFrameRect;
        if (_texUiModalFrame != null)
        {
            DrawTextureRect(_texUiModalFrame, new Rect2(panel.Position + new Vector2(6f, 8f), panel.Size), false, new Color(0f, 0f, 0f, 0.52f));
            DrawTextureRect(_texUiModalFrame, panel, false);
        }

        DrawStringShadow(new Vector2(panel.Position.X + panel.Size.X * 0.28f, panel.Position.Y + panel.Size.Y * 0.088f + 5f),
            "宠物系统 · 共享宠物背包", 21, new Color("#fef08a"), HorizontalAlignment.Center, panel.Size.X * 0.44f);
        Rect2 petRubyClose = GetModalRubyCloseRect(panel);
        if ((petRubyClose.HasPoint(_mousePos) || BtnPetCloseRect.HasPoint(_mousePos)) && _texSoftRadialGlow != null)
            DrawTextureRect(_texSoftRadialGlow, petRubyClose.Grow(6f), false, new Color(1f, 0.92f, 0.48f, 0.42f));

        // Left Detail Panel (184..500, y=148..586) using 9-sliced hand-painted dark walnut plaque
        Rect2 leftBox = new(184f, 148f, 316f, 438f);
        DrawNineSliceTexture(_texUiDarkWoodPlaque, leftBox, 38f, 18f);

        if (curPlayer != null)
        {
            string heroCls = curPlayer.Class == PlayerClass.Mage ? "星灵法师" : "疾风剑圣";
            string heroHdr = _world.Players.Count > 1
                ? $"{vpi + 1}P · {heroCls}  Lv.{curPlayer.Level}  (限出战 1 只)"
                : $"出战角色：{curPlayer.Name}  (限出战 1 只)";
            DrawStringShadow(new Vector2(leftBox.Position.X + 10f, 170f), heroHdr, 12, new Color("#fef08a"), HorizontalAlignment.Center, leftBox.Size.X - 20f);
        }

        if (_world.SharedOwnedSpirits.Count > 0 && _petSelectedIdx >= 0 && _petSelectedIdx < _world.SharedOwnedSpirits.Count)
        {
            var sp = _world.SharedOwnedSpirits[_petSelectedIdx];
            var spec = PetCatalog.Get(sp.LineId);
            int curEvo = sp.EvolutionForm;
            bool isDeployedHere = curPlayer?.ActiveSpirit?.Id == sp.Id;
            int deployedByOther = -1;
            for (int pi = 0; pi < _world.Players.Count; pi++)
                if (pi != vpi && _world.Players[pi].ActiveSpirit?.Id == sp.Id)
                    deployedByOther = pi;

            // Hand-painted carved portrait alcove (_texUiSlotCell) showing the pet's current evolution form
            Rect2 portBox = new(266f, 178f, 152f, 114f);
            if (_texUiSlotCell != null)
                DrawTextureRect(_texUiSlotCell, portBox, false, isDeployedHere ? new Color(1.12f, 1.08f, 0.96f, 1f) : Colors.White);
            else
                DrawNineSliceTexture(_texUiDarkWoodPlaque, portBox, 32f, 12f);
            if (_texSoftRadialGlow != null)
            {
                Color pGlow = sp.LineId == "frost_dragon" ? new Color(0.42f, 0.86f, 1f, 0.28f)
                    : (sp.LineId == "flame_tiger" ? new Color(1f, 0.48f, 0.20f, 0.28f)
                    : (sp.IsHealer ? new Color(0.32f, 0.82f, 1f, 0.24f)
                    : (sp.LineId == "stone_golem" ? new Color(1f, 0.62f, 0.24f, 0.22f) : new Color(0.76f, 0.52f, 1f, 0.24f))));
                DrawTextureRect(_texSoftRadialGlow, new Rect2(portBox.GetCenter().X - 46f, portBox.GetCenter().Y - 46f, 92f, 92f), false, pGlow);
            }
            int pFormIdx = Math.Clamp(curEvo - 1, 0, 3);
            Texture2D? pSheet = sp.LineId == "frost_dragon" ? _texSpiritDragonSheets[pFormIdx] : null;
            if (pSheet != null)
            {
                int uiFlapStep = (int)(Time.GetTicksMsec() / 115) % 10;
                int uiFlapFrame = uiFlapStep switch { 0 or 1 => 0, 2 => 1, 3 => 2, 4 => 3, 5 or 6 => 4, 7 => 3, 8 => 2, _ => 1 };
                DrawTextureRectRegion(pSheet, new Rect2(portBox.GetCenter().X - 46f, portBox.GetCenter().Y - 46f, 92f, 92f), new Rect2(uiFlapFrame * 160f + 0.5f, 0f, 159f, 160f), Colors.White);
                QueueRedraw();
            }
            else
            {
                var tex = GetPetFormTexture(sp);
                if (tex != null)
                    DrawTextureRect(tex, new Rect2(portBox.GetCenter().X - 46f, portBox.GetCenter().Y - 46f, 92f, 92f), false);
            }

            // Painted ribbon banner beneath portrait for current stage
            Rect2 stagePill = new(246f, 297f, 192f, 22f);
            DrawRibbonBanner(stagePill);
            string stageText = curEvo >= 4 ? "当前形态：第四形态 (满星觉醒)" : $"当前形态：第{("一二三"[Math.Clamp(curEvo - 1, 0, 2)])}形态";
            DrawStringShadow(new Vector2(stagePill.Position.X + 8f, stagePill.Position.Y + 15f), stageText, 10, curEvo >= 4 ? new Color("#f5d0fe") : new Color("#fde68a"), HorizontalAlignment.Center, stagePill.Size.X - 16f);

            // Status pill & Name/Stats
            string stTxt = isDeployedHere ? $"{vpi + 1}P 出战中"
                : (deployedByOther >= 0 ? $"{deployedByOther + 1}P 出战中" : "背包待命");
            Rect2 stPill = new(196f, 326f, 82f, 20f);
            DrawThreeSliceHoriz(isDeployedHere ? _texUiBtnGold : _texUiBtnDark, stPill, 30f, 8f);
            DrawStringShadow(new Vector2(stPill.Position.X, stPill.Position.Y + 14.2f), stTxt, 10, Colors.White, HorizontalAlignment.Center, stPill.Size.X);

            var fMeta = PetCatalog.GetFormMeta(sp.LineId, sp.IsHealer, curEvo);
            string starsStr = new string('★', Math.Clamp(sp.StarLevel, 0, 3)) + new string('☆', 3 - Math.Clamp(sp.StarLevel, 0, 3));
            DrawStringShadow(new Vector2(284f, 342f), $"{sp.Name}  Lv.{sp.Level}", 15, new Color("#fef08a"), HorizontalAlignment.Left, 204f);
            DrawStringShadow(new Vector2(leftBox.Position.X, 366f), $"星级：{starsStr}  (光环/技能 +{(int)(sp.StarLevel * 12)}%)", 11, sp.StarLevel >= 3 ? new Color("#f0abfc") : new Color("#fde047"), HorizontalAlignment.Center, leftBox.Size.X);
            DrawMultilineString(_font, new Vector2(leftBox.Position.X + 14f, 384f), $"技能【{fMeta.SkillName}】：{fMeta.SkillDesc}", HorizontalAlignment.Center, leftBox.Size.X - 28f, 10, 2, new Color("#e9d5ff"));
            float auraStarMult = 1f + Math.Clamp(sp.StarLevel, 0, 3) * 0.12f;
            var auraParts = new List<string>();
            if (sp.AuraCritBonus > 0.001f) auraParts.Add($"暴击 +{sp.AuraCritBonus * auraStarMult * 100f:0.0}%");
            if (sp.AuraPowerPct > 0.001f) auraParts.Add($"攻魔 +{sp.AuraPowerPct * auraStarMult * 100f:0.0}%");
            if (sp.AuraMpRegen > 0.01f) auraParts.Add($"回蓝 +{sp.AuraMpRegen * auraStarMult:0.0}/s");
            string auraStr = auraParts.Count > 0 ? string.Join(" · ", auraParts) : (spec != null ? spec.AuraDesc : "自动拾取掉落 · 协助作战");
            DrawStringShadow(new Vector2(leftBox.Position.X + 14f, 428f), $"光环加成：{auraStr}", 10, new Color("#86efac"), HorizontalAlignment.Center, leftBox.Size.X - 28f);
            string hpState = sp.DownedTicks > 0 ? $"倒地 {(sp.DownedTicks / 60f):0.0}s" : (sp.Hp <= 0f ? "休眠中" : $"HP {(int)sp.Hp}/{(int)sp.MaxHp}");
            string expTxt = sp.Level >= 30 ? "已满级 Lv.30" : $"EXP {sp.Exp}/{sp.ExpNext}";
            DrawStringShadow(new Vector2(leftBox.Position.X + 14f, 447f), $"{hpState}  ·  {expTxt}  (灵能:{_world.SpiritEnergy})", 10, sp.DownedTicks > 0 ? new Color("#fca5a5") : new Color("#e7d5b4"), HorizontalAlignment.Center, leftBox.Size.X - 28f);
            string pickTag = PetCatalog.CanFly(sp.LineId)
                ? (sp.Level >= SimulationWorld.PetAutoPickupUnlockLevel ? "★ 自由飞行上高台 · 480px超大拾取与索敌圈已激活" : $"★ 天生自由飞行(480px索敌) · Lv.{SimulationWorld.PetAutoPickupUnlockLevel}解锁超大拾取圈")
                : (sp.LineId == "flame_tiger"
                    ? (sp.Level >= SimulationWorld.PetAutoPickupUnlockLevel ? "★ 狂战陆行神宠 · 440px扩大拾取与索敌圈(吸高台金币)" : $"★ 狂战陆行神宠(440px索敌) · Lv.{SimulationWorld.PetAutoPickupUnlockLevel}解锁扩大拾取圈")
                    : (sp.Level >= SimulationWorld.PetAutoPickupUnlockLevel ? "★ 陆行灵宠 · 380px自动拾取已解锁(可吸高台金币)" : $"陆行灵宠(380px索敌) · Lv.{SimulationWorld.PetAutoPickupUnlockLevel}解锁自动拾取(含高台金币)"));
            DrawStringShadow(new Vector2(leftBox.Position.X + 14f, 466f), pickTag, 10, sp.Level >= SimulationWorld.PetAutoPickupUnlockLevel ? new Color("#fde047") : new Color("#cbd5e1"), HorizontalAlignment.Center, leftBox.Size.X - 28f);
            int dupCnt = _world.CountFeedableDuplicates(sp.Id);
            string feedHint = sp.StarLevel >= 3
                ? (sp.Stage >= 3 ? "已觉醒满星 3★ 究极变异形态" : "已满 3★ · 升至 Lv.20 自动觉醒第 4 阶变异形态")
                : $"可喂养同名宠物：{dupCnt} 只（3★且Lv.20觉醒终极态）";
            DrawStringShadow(new Vector2(leftBox.Position.X + 14f, 485f), feedHint, 10, sp.StarLevel >= 3 ? new Color("#f0abfc") : new Color("#d6c2a3"), HorizontalAlignment.Center, leftBox.Size.X - 28f);

            bool ownerAlive = curPlayer == null || curPlayer.State != HfState.Dead;
            bool ownerFusing = curPlayer != null && curPlayer.IsPetFusionBusy;
            bool canDeployOrRecall = ownerAlive && !ownerFusing;
            DrawCarvedWoodButton(BtnPetDeployRect, ownerFusing && isDeployedHere ? "化铠中" : (isDeployedHere ? "召回休息" : "设为出战"), !isDeployedHere && canDeployOrRecall, canDeployOrRecall);

            int reqEnergy = sp.Level < 10 ? 45 : (sp.Level < 20 ? 75 : 110);
            bool hasCrysFallback = _world.SpiritEnergy < reqEnergy && (_world.LowCrystals > 0 || _world.MidCrystals > 0 || _world.HighCrystals > 0);
            bool canFeedExp = sp.Level < 30 && (_world.SpiritEnergy >= reqEnergy || hasCrysFallback);
            string feedExpLbl = sp.Level >= 30 ? "等级已满" : (hasCrysFallback ? "晶石喂养(+EXP)" : $"灵能喂养({reqEnergy})");
            DrawCarvedWoodButton(BtnPetFeedExpRect, feedExpLbl, canFeedExp, canFeedExp);

            bool canFeed = sp.StarLevel < 3 && dupCnt > 0;
            DrawCarvedWoodButton(BtnPetFeedStarRect, sp.StarLevel >= 3 ? "已满三星" : $"同名升星(×{dupCnt})", canFeed, canFeed);
            bool canRelease = !isDeployedHere && deployedByOther < 0;
            DrawCarvedWoodButton(BtnPetReleaseRect, canRelease ? "放生宠物" : "出战保护中", false, canRelease, dangerStyle: canRelease);
        }
        else
        {
            DrawStringShadow(new Vector2(leftBox.Position.X, 310f), "宠物背包为空", 18, new Color("#e7d5b4"), HorizontalAlignment.Center, leftBox.Size.X);
            DrawString(_font, new Vector2(leftBox.Position.X + 24f, 346f), "初始未携带宠物", HorizontalAlignment.Center, leftBox.Size.X - 48f, 13, new Color("#fde047"));
            DrawString(_font, new Vector2(leftBox.Position.X + 24f, 376f), "击败特定关卡 BOSS 有概率", HorizontalAlignment.Center, leftBox.Size.X - 48f, 12, new Color("#d6c2a3"));
            DrawString(_font, new Vector2(leftBox.Position.X + 24f, 398f), "直接收服野兽存入背包", HorizontalAlignment.Center, leftBox.Size.X - 48f, 12, new Color("#d6c2a3"));
        }

        // Right Multi-Slot Pet Bag (4x4 = 16 slots per page x 3 pages = 48 slots!) on painted parchment card
        Rect2 rightBox = new(512f, 148f, 606f, 438f);
        DrawNineSliceTexture(_texUiParchmentCard, rightBox, 38f, 18f);

        string bagHdr = $"共享宠物背包 ({_world.SharedOwnedSpirits.Count}/{SimulationWorld.MaxSharedPetSlots}) · 第 {_petBagPage + 1}/3 页 · 右键快捷放生";
        DrawString(_font, new Vector2(548f, 176f), bagHdr, HorizontalAlignment.Left, 452f, 12, new Color("#451a03"));
        DrawCarvedWoodButton(BtnPetBatchModeRect, _petReleaseSelectMode ? "退出多选" : "批量放生", _petReleaseSelectMode);

        int pStart = _petBagPage * 16;
        for (int i = 0; i < 16; i++)
        {
            int idx = pStart + i;
            Rect2 cell = GetPetCellRect(i);
            bool hasPet = idx < _world.SharedOwnedSpirits.Count;
            bool sel = hasPet && idx == _petSelectedIdx;
            bool hov = cell.HasPoint(_mousePos);

            if (hasPet)
            {
                var sp = _world.SharedOwnedSpirits[idx];
                int ownerPi = -1;
                for (int pi = 0; pi < _world.Players.Count; pi++)
                    if (_world.Players[pi].ActiveSpirit?.Id == sp.Id) ownerPi = pi;

                Color cellMod = sel ? new Color(1.22f, 1.12f, 0.94f, 1f) : (hov ? new Color(1.10f, 1.05f, 0.98f, 1f) : Colors.White);
                DrawNineSliceTexture(_texUiDarkWoodPlaque, cell, 32f, 11f, cellMod);
                if ((sel || ownerPi >= 0) && _texSoftRadialGlow != null)
                    DrawTextureRect(_texSoftRadialGlow, new Rect2(cell.Position.X + 4f, cell.Position.Y + 6f, 58f, 58f), false,
                        sel ? new Color(1f, 0.88f, 0.36f, 0.28f) : new Color(0.22f, 0.88f, 0.45f, 0.24f));

                var tex = GetPetFormTexture(sp.LineId, sp.IsHealer, sp.EvolutionForm);
                if (tex != null)
                    DrawTextureRect(tex, new Rect2(cell.Position.X + 8f, cell.Position.Y + 11f, 50f, 50f), false);

                int cellNameFs = sp.Name.Length >= 6 ? 10 : 11;
                DrawStringShadow(new Vector2(cell.Position.X + 60f, cell.Position.Y + 27f), sp.Name, cellNameFs, new Color("#fef3c7"), HorizontalAlignment.Left, 68f);
                string cellStars = sp.StarLevel > 0 ? " " + new string('★', Math.Clamp(sp.StarLevel, 0, 3)) : "";
                DrawString(_font, new Vector2(cell.Position.X + 62f, cell.Position.Y + 44f), $"Lv.{sp.Level}{cellStars}", HorizontalAlignment.Left, 66f, 10, sp.StarLevel > 0 ? new Color("#fde047") : new Color("#d6c2a3"));

                bool relChecked = _petReleaseSelectMode && _petReleaseSelectedIds.Contains(sp.Id);
                if (_petReleaseSelectMode && ownerPi >= 0)
                    DrawChamferedPlaque(cell, 7f, new Color(0.10f, 0.06f, 0.04f, 0.48f));
                else if (relChecked)
                {
                    DrawChamferedPlaque(cell, 7f, new Color(0.85f, 0.20f, 0.14f, 0.22f));
                    DrawChamferedOutline(cell, 7f, new Color("#ef4444"), 2.2f);
                }

                if (ownerPi >= 0)
                {
                    Rect2 badge = new(cell.Position.X + 62f, cell.Position.Y + 51f, 58f, 15f);
                    DrawChamferedPlaque(badge, 3f, new Color("#15803d"));
                    DrawString(_font, new Vector2(badge.Position.X, badge.Position.Y + 11.5f), $"{ownerPi + 1}P出战", HorizontalAlignment.Center, badge.Size.X, 9, new Color("#bbf7d0"));
                }
                if (_petReleaseSelectMode && ownerPi < 0)
                {
                    Rect2 cb = new(cell.Position.X + 5f, cell.Position.Y + 5f, 17f, 17f);
                    DrawChamferedPlaque(cb, 3f, relChecked ? new Color("#dc2626") : new Color(0.14f, 0.09f, 0.05f, 0.80f));
                    DrawChamferedOutline(cb, 3f, relChecked ? new Color("#fde047") : new Color("#c89b4b"), 1.2f);
                    if (relChecked)
                        DrawStringShadow(new Vector2(cb.Position.X, cb.Position.Y + 13.5f), "✓", 12, Colors.White, HorizontalAlignment.Center, cb.Size.X);
                }
            }
            else
            {
                DrawNineSliceTexture(_texUiParchmentCard, cell, 32f, 10f, new Color(0.95f, 0.92f, 0.86f, 0.82f));
                DrawString(_font, new Vector2(cell.Position.X, cell.Position.Y + 41f), "空位", HorizontalAlignment.Center, cell.Size.X, 11, new Color(0.50f, 0.38f, 0.24f, 0.62f));
            }
        }

        // Painted carved-wood 3-page pagination bar inside Right Pet Bag
        DrawCarvedWoodButton(BtnPetPagePrevRect, "◀", false, _petBagPage > 0);
        for (int pg = 0; pg < 3; pg++)
        {
            Rect2 pr = GetPetPageBtnRect(pg);
            DrawCompactTabPill(pr, $"{pg + 1}", pg == _petBagPage);
        }
        DrawCarvedWoodButton(BtnPetPageNextRect, "▶", false, _petBagPage < 2);

        // Batch Release Confirm / Cancel controls on right of pagination bar
        if (_petReleaseSelectMode)
        {
            int cnt = _petReleaseSelectedIds.Count;
            DrawString(_font, new Vector2(746f, 554f), $"已选 {cnt} 只", HorizontalAlignment.Right, 140f, 12, cnt > 0 ? new Color("#991b1b") : new Color("#5c3317"));
            DrawCarvedWoodButton(BtnPetBatchConfirmRect, "确认放生", cnt > 0, cnt > 0);
            DrawCarvedWoodButton(BtnPetBatchCancelRect, "取消", false);
        }
        else
        {
            DrawString(_font, new Vector2(752f, 554f), "右键宠物格可快捷出战 / 放生 / 批量放生", HorizontalAlignment.Left, 348f, 11, new Color("#6b4423"));
        }

        // Bottom Boss drop source guide cleanly inside PetModalFrameRect parchment margin
        DrawString(_font, new Vector2(184f, 608f), "获取途径：第2关掉【紫月兽】 · 第4关掉【沃特宝】 · 第12关掉【石像恶魔】(50%) · 商店[灵宠]兑换【霜鳞幼龙 / 豆豆虎】", HorizontalAlignment.Center, 934f, 11, new Color("#451a03"));

        // Hand-Painted Carved Context Menu for Pet Bag!
        if (_petCtxSpiritId != null)
        {
            var ctxSp = _world.SharedOwnedSpirits.FirstOrDefault(x => x.Id == _petCtxSpiritId);
            if (ctxSp != null)
            {
                bool isDep = curPlayer?.ActiveSpirit?.Id == ctxSp.Id;
                Rect2 mr = GetPetCtxMenuRect();
                if (_texUiContextMenu != null)
                    DrawNineSliceTexture(_texUiContextMenu, mr, 64f, 22f);
                else
                    DrawSculptedTooltipFrame(mr, 0.40f);
                string[] opts = { isDep ? "召回休息" : "设为出战", "放生宠物", "批量放生" };
                for (int oi = 0; oi < 3; oi++)
                {
                    Rect2 or = GetPetCtxOptionRect(oi);
                    bool h = or.HasPoint(_mousePos);
                    if (h)
                    {
                        DrawChamferedPlaque(or, 4f, oi == 1 ? new Color(0.55f, 0.14f, 0.12f, 0.52f) : new Color(0.45f, 0.28f, 0.12f, 0.50f));
                        DrawChamferedOutline(or, 4f, new Color("#e0b256"), 1.0f);
                    }
                    Color tc = oi == 1 ? new Color("#fca5a5") : (oi == 2 ? new Color("#fde047") : new Color("#fef3c7"));
                    DrawStringShadow(new Vector2(or.Position.X + 12f, or.Position.Y + 21f), opts[oi], 13, tc);
                }
            }
        }

        if (_petReleaseConfirmOpen)
            DrawPetReleaseConfirmModal();
    }

    private void DrawPetReleaseConfirmModal()
    {
        if (!_petReleaseConfirmOpen || _petReleaseConfirmIds.Count == 0) return;
        var targets = new List<(SpiritInstance Spirit, int BagIndex)>();
        foreach (var id in _petReleaseConfirmIds)
        {
            int idx = _world.SharedOwnedSpirits.FindIndex(x => x.Id == id);
            if (idx >= 0) targets.Add((_world.SharedOwnedSpirits[idx], idx));
        }
        if (targets.Count == 0) return;

        DrawRect(new Rect2(0, 0, 1280, 720), new Color(0.03f, 0.02f, 0.01f, 0.72f));
        Rect2 dlg = new(330f, 140f, 620f, 440f);
        if (_texUiModalFrame != null)
        {
            DrawTextureRect(_texUiModalFrame, new Rect2(dlg.Position + new Vector2(6f, 8f), dlg.Size), false, new Color(0f, 0f, 0f, 0.50f));
            DrawTextureRect(_texUiModalFrame, dlg, false);
        }
        else
        {
            DrawChamferedPlaque(dlg, 14f, new Color("#4a2511"));
        }

        string hdr = targets.Count == 1 ? "放生宠物确认" : $"批量放生确认 · {targets.Count} 只";
        DrawStringShadow(new Vector2(440f, 184f), hdr, 18, new Color("#fef08a"), HorizontalAlignment.Center, 400f);
        if (BtnResetCloseRect.HasPoint(_mousePos))
            DrawArc(BtnResetCloseRect.GetCenter(), 20f, 0f, MathF.Tau, 24, new Color(1f, 0.92f, 0.48f, 0.90f), 2.2f);

        string promptTxt = targets.Count == 1
            ? $"确定要将【{targets[0].Spirit.Name}】(Lv.{targets[0].Spirit.Level} · #{targets[0].BagIndex + 1:D2}) 永久放生吗？"
            : $"确定要将已勾选的 {targets.Count} 只宠物全部永久放生吗？";
        DrawString(_font, new Vector2(400f, 248f), promptTxt, HorizontalAlignment.Center, 480f, 14, new Color("#451a03"));

        // Recessed preview tray showing the exact pets to be released
        Rect2 tray = new(404f, 266f, 472f, 148f);
        DrawChamferedPlaque(tray, 8f, new Color(0.24f, 0.12f, 0.06f, 0.88f));
        DrawChamferedOutline(tray, 8f, new Color("#b8893a"), 1.4f);

        if (targets.Count == 1)
        {
            var t = targets[0];
            Rect2 card = new(476f, 286f, 328f, 108f);
            DrawChamferedPlaque(card, 8f, new Color("#2c160a"));
            DrawChamferedOutline(card, 8f, new Color("#e0b256"), 1.5f);
            var tex = GetPetFormTexture(t.Spirit.LineId, t.Spirit.IsHealer, t.Spirit.EvolutionForm);
            if (tex != null)
                DrawTextureRect(tex, new Rect2(card.Position.X + 18f, card.Position.Y + 14f, 80f, 80f), false);
            float singleMaxW = card.Size.X - 124f;
            string sStars = t.Spirit.StarLevel > 0 ? $" · {new string('★', Math.Clamp(t.Spirit.StarLevel, 0, 3))}" : "";
            DrawStringShadow(new Vector2(card.Position.X + 114f, card.Position.Y + 40f), $"{t.Spirit.Name}  Lv.{t.Spirit.Level}", 15, new Color("#fef08a"), HorizontalAlignment.Left, singleMaxW);
            DrawString(_font, new Vector2(card.Position.X + 114f, card.Position.Y + 64f), $"个体编号：#{t.BagIndex + 1:D2}{sStars}", HorizontalAlignment.Left, singleMaxW, 11, new Color("#fde047"));
            DrawString(_font, new Vector2(card.Position.X + 114f, card.Position.Y + 86f), $"专属技能：{t.Spirit.SignatureSkill}", HorizontalAlignment.Left, singleMaxW, 11, new Color("#c084fc"));
        }
        else
        {
            int showCnt = Math.Min(6, targets.Count);
            int cols = Math.Min(3, showCnt);
            float cardW = 142f;
            float cardH = 56f;
            float gapX = 10f;
            float gapY = 10f;
            float totalW = cols * cardW + (cols - 1) * gapX;
            float startX = tray.GetCenter().X - totalW * 0.5f;
            int rows = (showCnt + 2) / 3;
            float totalH = rows * cardH + (rows - 1) * gapY;
            float startY = tray.GetCenter().Y - totalH * 0.5f - (targets.Count > 6 ? 8f : 0f);
            for (int i = 0; i < showCnt; i++)
            {
                var t = targets[i];
                int c = i % 3;
                int r = i / 3;
                Rect2 card = new(startX + c * (cardW + gapX), startY + r * (cardH + gapY), cardW, cardH);
                DrawChamferedPlaque(card, 6f, new Color("#2c160a"));
                DrawChamferedOutline(card, 6f, new Color("#dc2626"), 1.3f);
                var tex = GetPetFormTexture(t.Spirit.LineId, t.Spirit.IsHealer, t.Spirit.EvolutionForm);
                if (tex != null)
                    DrawTextureRect(tex, new Rect2(card.Position.X + 6f, card.Position.Y + 6f, 44f, 44f), false);
                float batchMaxW = cardW - 58f;
                int bNameFs = t.Spirit.Name.Length >= 6 ? 10 : 12;
                string bStars = t.Spirit.StarLevel > 0 ? $" {new string('★', Math.Clamp(t.Spirit.StarLevel, 0, 3))}" : "";
                DrawStringShadow(new Vector2(card.Position.X + 54f, card.Position.Y + 24f), t.Spirit.Name, bNameFs, new Color("#fef3c7"), HorizontalAlignment.Left, batchMaxW);
                DrawString(_font, new Vector2(card.Position.X + 54f, card.Position.Y + 42f), $"Lv.{t.Spirit.Level}{bStars} · #{t.BagIndex + 1:D2}", HorizontalAlignment.Left, batchMaxW, 10, new Color("#d6c2a3"));
            }
            if (targets.Count > 6)
            {
                DrawString(_font, new Vector2(tray.Position.X, tray.End.Y - 9f), $"…… 以及其余 {targets.Count - 6} 只已选宠物", HorizontalAlignment.Center, tray.Size.X, 11, new Color("#fde68a"));
            }
        }

        // Permanent-loss warning banner (extra alert for Shop-exclusive Royal Pets or high-star veterans!)
        bool hasRoyalOrHighStar = targets.Any(t => t.Spirit.LineId is "frost_dragon" or "flame_tiger" || t.Spirit.StarLevel >= 2);
        string warnLine = hasRoyalOrHighStar
            ? "⚠ 含商店限定神宠(60000G+2000灵能)或高星灵宠，放生后永久消失无法找回！"
            : "⚠ 放生后宠物将永久消失且无法找回，请谨慎操作！";
        DrawString(_font, new Vector2(392f, 444f), warnLine, HorizontalAlignment.Center, 496f, 11, new Color("#991b1b"));

        DrawCarvedWoodButton(BtnPetRelConfirmOkRect, "确认放生", true);
        DrawCarvedWoodButton(BtnPetRelConfirmNoRect, "取消", false);
    }

    private void DrawPetAcquireBanner()
    {
        float t = _petAcquireBannerTicks / 210f;
        float alpha = Math.Clamp(t < 0.18f ? t / 0.18f : (t > 0.88f ? (1f - t) / 0.12f : 1f), 0f, 1f);
        float baseBannerY = (_world.StageCleared && !_world.IsSafeTown) ? 180f : 144f;
        if (_bossPhase2BannerTicks > 0) baseBannerY = MathF.Max(baseBannerY, ((_world.StageCleared && !_world.IsSafeTown) ? 178f : 132f) + 46f);
        float floatY = baseBannerY + (1f - Math.Min(1f, (1f - t) * 5f)) * 8f;

        Rect2 ribbon = new(244f, floatY, 792f, 108f);
        DrawRibbonBanner(ribbon, new Color(1f, 1f, 1f, alpha));

        Vector2 iconC = new(ribbon.Position.X + 104f, ribbon.GetCenter().Y);
        Rect2 iconFrame = new(iconC.X - 34f, iconC.Y - 34f, 68f, 68f);
        if (_texSoftRadialGlow != null)
            DrawTextureRect(_texSoftRadialGlow, new Rect2(iconC.X - 44f, iconC.Y - 44f, 88f, 88f), false, new Color(1f, 0.84f, 0.28f, 0.36f * alpha));
        if (_texUiSlotCell != null)
            DrawTextureRect(_texUiSlotCell, iconFrame, false, new Color(1f, 1f, 1f, alpha));
        var tex = GetPetTextureByLineId(_petAcquireBannerLineId);
        if (tex != null)
            DrawTextureRect(tex, new Rect2(iconC.X - 28f, iconC.Y - 28f, 56f, 56f), false, new Color(1f, 1f, 1f, alpha));

        DrawStringShadow(new Vector2(ribbon.Position.X + 152f, ribbon.Position.Y + 52f), _petAcquireBannerText, 28, new Color(1f, 0.94f, 0.48f, alpha), HorizontalAlignment.Left, 560f);
        DrawStringShadow(new Vector2(ribbon.Position.X + 154f, ribbon.Position.Y + 82f), "已存入共享宠物背包 · 按 [P] 打开宠物系统即可设为出战", 13, new Color(0.86f, 0.98f, 0.82f, alpha), HorizontalAlignment.Left, 560f);
    }

    private void DrawSaveLoadModal()
    {
        DrawRect(new Rect2(0, 0, 1280, 720), new Color(0.04f, 0.03f, 0.02f, 0.78f));
        Rect2 panel = LargeModalFrameRect;
        if (_texUiModalFrame != null)
        {
            DrawTextureRect(_texUiModalFrame, new Rect2(panel.Position + new Vector2(6f, 8f), panel.Size), false, new Color(0f, 0f, 0f, 0.52f));
            DrawTextureRect(_texUiModalFrame, panel, false);
        }

        int occupiedCnt = 0;
        for (int si = 0; si < SaveManager.MaxSlots; si++)
            if (_slotPeeks[si] != null) occupiedCnt++;

        DrawStringShadow(new Vector2(panel.Position.X + panel.Size.X * 0.25f, panel.Position.Y + panel.Size.Y * 0.088f + 5f),
            $"冒险读档大厅 · 自动存档 ({occupiedCnt}/{SaveManager.MaxSlots})", 20, new Color("#fef08a"), HorizontalAlignment.Center, panel.Size.X * 0.50f);
        Rect2 slRubyClose = GetModalRubyCloseRect(panel);
        if ((slRubyClose.HasPoint(_mousePos) || BtnModalCloseRect.HasPoint(_mousePos)) && _texSoftRadialGlow != null)
            DrawTextureRect(_texSoftRadialGlow, slRubyClose.Grow(6f), false, new Color(1f, 0.92f, 0.48f, 0.42f));

        // Single-screen 5 columns x 2 rows = 10-Slot RPG Chronicle Grid on painted parchment cards
        for (int s = 1; s <= SaveManager.MaxSlots; s++)
        {
            var (card, btnLoad, btnDel) = GetSaveSlotLayout(s);
            float cx = card.Position.X;
            float cy = card.Position.Y;
            bool isActiveSlot = (s == _activeSaveSlot);
            bool cardHov = card.HasPoint(_mousePos) && _saveDeleteConfirmSlot == 0;
            var data = _slotPeeks[s - 1];

            Color cardMod = isActiveSlot
                ? new Color(1.08f, 1.03f, 0.92f, 1f)
                : (cardHov ? new Color(1.04f, 1.01f, 0.96f, 1f) : (data != null ? Colors.White : new Color(0.94f, 0.91f, 0.86f, 0.95f)));
            DrawNineSliceTexture(_texUiParchmentCard, card, 34f, 14f, cardMod);

            // Hand-painted carved header plaque strip
            Rect2 topB = new(cx + 6f, cy + 6f, card.Size.X - 12f, 25f);
            DrawThreeSliceHoriz(isActiveSlot ? _texUiBtnGold : _texUiBtnDark, topB, 34f, 10f);
            string slotTitle = isActiveSlot ? $"★ 存档 {s} (当前)" : $"存档 {s}";
            float titleMaxW = _slotRecovered[s - 1] ? 118f : 166f;
            DrawStringShadow(new Vector2(cx + 14f, cy + 23f), slotTitle, 11, isActiveSlot ? new Color("#fef9c3") : new Color("#fef3c7"), HorizontalAlignment.Left, titleMaxW);

            if (_slotRecovered[s - 1])
            {
                Rect2 recBadge = new(cx + 132f, cy + 9f, 48f, 18f);
                DrawThreeSliceHoriz(_texUiBtnGold, recBadge, 24f, 6f);
                DrawStringShadow(new Vector2(recBadge.Position.X, recBadge.Position.Y + 13f), "恢复", 9, new Color("#fef08a"), HorizontalAlignment.Center, recBadge.Size.X);
            }

            if (data != null && data.Players.Count > 0)
            {
                var p0 = data.Players[0];
                var sheet = p0.Class == PlayerClass.Mage ? _sheetMage : _sheetSwordsman;
                Rect2 portSlot = new(cx + 12f, cy + 38f, 44f, 44f);
                if (_texUiSlotCell != null)
                    DrawTextureRect(_texUiSlotCell, portSlot, false);
                if (sheet != null)
                {
                    float fw = sheet.GetWidth() / 5f;
                    float fh = sheet.GetHeight();
                    DrawTextureRectRegion(sheet, new Rect2(portSlot.Position.X + 4f, portSlot.Position.Y + 4f, 36f, 36f), new Rect2(fw * 0.16f, fh * 0.04f, fw * 0.68f, fh * 0.68f));
                }

                string clsName = p0.Class == PlayerClass.Mage ? "星灵法师" : "疾风剑圣";
                string pMode = data.Players.Count > 1 ? "2P双人" : "1P单人";
                string chName = SimulationWorld.GetChapterName(data.CurrentChapter);
                if (chName.Contains('(')) chName = chName[..chName.IndexOf('(')].Trim();

                DrawString(_font, new Vector2(cx + 60f, cy + 54f), $"{clsName}·{pMode}", HorizontalAlignment.Left, 120f, 11, new Color("#451a03"));
                DrawString(_font, new Vector2(cx + 60f, cy + 74f), $"Lv.{p0.Level} · {data.SharedGold}G", HorizontalAlignment.Left, 120f, 11, new Color("#7c2d12"));

                DrawString(_font, new Vector2(cx + 12f, cy + 106f), $"地图：{chName}", HorizontalAlignment.Left, 166f, 11, new Color("#14532d"));
                string timeTxt = string.IsNullOrEmpty(data.SavedAtUtc) ? "本地已保存" : data.SavedAtUtc.Replace("T", " ").Replace("Z", "");
                if (timeTxt.Length > 16) timeTxt = timeTxt[..16];
                DrawString(_font, new Vector2(cx + 12f, cy + 126f), $"时间：{timeTxt}", HorizontalAlignment.Left, 166f, 10, new Color("#785032"));
            }
            else if (_slotNewerVersion[s - 1])
            {
                Rect2 lockSlot = new(cx + 75f, cy + 44f, 40f, 40f);
                if (_texUiSlotCell != null) DrawTextureRect(_texUiSlotCell, lockSlot, false, new Color(1.05f, 0.95f, 0.72f, 0.90f));
                DrawString(_font, new Vector2(cx + 8f, cy + 106f), "🔒 高版本存档受保护", HorizontalAlignment.Center, 174f, 12, new Color("#b45309"));
                DrawString(_font, new Vector2(cx + 8f, cy + 126f), "请更新客户端版本后读取", HorizontalAlignment.Center, 174f, 10, new Color("#78350f"));
            }
            else if (_slotCorrupt[s - 1])
            {
                Rect2 emptySlot = new(cx + 75f, cy + 44f, 40f, 40f);
                if (_texUiSlotCell != null) DrawTextureRect(_texUiSlotCell, emptySlot, false, new Color(1.2f, 0.72f, 0.72f, 0.85f));
                DrawString(_font, new Vector2(cx + 8f, cy + 106f), "⚠ 存档校验损坏", HorizontalAlignment.Center, 174f, 12, new Color("#b91c1c"));
                DrawString(_font, new Vector2(cx + 8f, cy + 126f), "可清空或直接覆盖保存", HorizontalAlignment.Center, 174f, 10, new Color("#7f1d1d"));
            }
            else
            {
                Rect2 emptySlot = new(cx + 75f, cy + 46f, 40f, 40f);
                if (_texUiSlotCell != null) DrawTextureRect(_texUiSlotCell, emptySlot, false, new Color(0.85f, 0.80f, 0.74f, 0.55f));
                DrawString(_font, new Vector2(cx + 8f, cy + 108f), "— 空存档位 —", HorizontalAlignment.Center, 174f, 12, new Color("#8c6b4a"));
                DrawString(_font, new Vector2(cx + 8f, cy + 128f), "新建冒险时自动启用", HorizontalAlignment.Center, 174f, 10, new Color("#785032"));
            }

            if (data != null)
            {
                DrawCarvedWoodButton(btnLoad, "读取存档", true);
                DrawCarvedWoodButton(btnDel, "清空", false, true, dangerStyle: true);
            }
            else if (_slotNewerVersion[s - 1])
            {
                DrawCarvedWoodButton(GetSaveSlotNewerVersionButtonRect(card), "前往更新版本", true, true);
            }
            else if (_slotCorrupt[s - 1])
            {
                DrawCarvedWoodButton(btnLoad, "存档损坏", false, false);
                DrawCarvedWoodButton(btnDel, "清空", false, true, dangerStyle: true);
            }
            else
            {
                Rect2 emptyBtn = new(cx + 39f, cy + 164f, 112f, 32f);
                DrawCarvedWoodButton(emptyBtn, "空槽位", false, false);
            }
        }

        DrawString(_font, new Vector2(144f, 608f), "提示：游戏全程每 30 秒自动保存一次（通关与装备养成亦会自动保存，按 [F5] 可立即保存当前档）· 点击任一已有存档即可读取。", HorizontalAlignment.Center, 992f, 12, new Color("#451a03"));
        if (_saveDeleteConfirmSlot > 0)
        {
            DrawRect(new Rect2(0, 0, 1280, 720), new Color(0f, 0f, 0f, 0.62f));
            Rect2 dlg = new(370f, 190f, 540f, 340f);
            if (_texUiModalFrame != null)
            {
                DrawTextureRect(_texUiModalFrame, new Rect2(dlg.Position + new Vector2(5f, 7f), dlg.Size), false, new Color(0f, 0f, 0f, 0.48f));
                DrawTextureRect(_texUiModalFrame, dlg, false);
            }
            else
            {
                DrawChamferedPlaque(dlg, 10f, new Color("#f3e5c8"));
                DrawChamferedOutline(dlg, 10f, new Color("#991b1b"), 2.0f);
            }
            DrawStringShadow(new Vector2(450f, 226f), $"清空【存档 {_saveDeleteConfirmSlot}】确认", 18, new Color("#fef08a"), HorizontalAlignment.Center, 380f);
            Rect2 delCloseR = new(854f, 222f, 40f, 40f);
            if (delCloseR.HasPoint(_mousePos))
                DrawArc(delCloseR.GetCenter(), 18f, 0f, MathF.Tau, 22, new Color(1f, 0.92f, 0.48f, 0.88f), 2.0f);
            DrawString(_font, new Vector2(436f, 326f), $"确定要永久清空【存档 {_saveDeleteConfirmSlot}】吗？", HorizontalAlignment.Center, 408f, 16, new Color("#7f1d1d"));
            DrawString(_font, new Vector2(436f, 362f), "清空后该槽位的角色进度、神兵与宠物将无法恢复。", HorizontalAlignment.Center, 408f, 13, new Color("#5c3317"));
            DrawCarvedWoodButton(BtnSaveDelConfirmOkRect, "确认清空", true);
            DrawCarvedWoodButton(BtnSaveDelConfirmCancelRect, "取消", false);
        }
    }

    private void DrawKeybindModal()
    {
        DrawRect(new Rect2(0, 0, 1280, 720), new Color(0.04f, 0.03f, 0.02f, 0.78f));
        Rect2 panel = LargeModalFrameRect;
        if (_texUiModalFrame != null)
        {
            DrawTextureRect(_texUiModalFrame, new Rect2(panel.Position + new Vector2(6f, 8f), panel.Size), false, new Color(0f, 0f, 0f, 0.52f));
            DrawTextureRect(_texUiModalFrame, panel, false);
        }

        DrawStringShadow(new Vector2(panel.Position.X + panel.Size.X * 0.25f, panel.Position.Y + panel.Size.Y * 0.088f + 5f),
            "自定义按键设置 · 点击键位即可绑定", 20, new Color("#fef08a"), HorizontalAlignment.Center, panel.Size.X * 0.50f);
        Rect2 kbRubyClose = GetModalRubyCloseRect(panel);
        if ((kbRubyClose.HasPoint(_mousePos) || BtnModalCloseRect.HasPoint(_mousePos)) && _texSoftRadialGlow != null)
            DrawTextureRect(_texSoftRadialGlow, kbRubyClose.Grow(6f), false, new Color(1f, 0.92f, 0.48f, 0.42f));

        DrawCompactTabPill(BtnKbTabP1Rect, "1P 键位", _keybindTab == 0);
        DrawCompactTabPill(BtnKbTabP2Rect, "2P 键位", _keybindTab == 1);
        DrawCarvedWoodButton(BtnKbResetRect, "恢复默认", false);

        var specs = _keybindTab == 0 ? InputRouter.P1Specs : InputRouter.P2Specs;
        int rowsPerCol = (specs.Length + 1) / 2;
        for (int i = 0; i < specs.Length; i++)
        {
            int row = i % rowsPerCol;
            bool listening = (_rebindingActionId == specs[i].Id);

            Rect2 rowR = GetKeybindRowRect(i, specs.Length);
            float rx = rowR.Position.X;
            float ry = rowR.Position.Y;
            DrawNineSliceTexture(_texUiParchmentCard, rowR, 30f, 10f,
                listening ? new Color(1.08f, 1.02f, 0.88f, 1f) : (row % 2 == 0 ? Colors.White : new Color(0.96f, 0.93f, 0.88f, 0.96f)));
            DrawString(_font, new Vector2(rx + 16f, ry + rowR.Size.Y * 0.5f + 5.5f), specs[i].Label, HorizontalAlignment.Left, 296f, 14, new Color("#451a03"));

            Rect2 keyBtn = GetKeybindRowBtnRectFromRow(rowR);
            string kText = listening ? "请按任意键..." : _input.GetKeyLabel(specs[i].Id);
            DrawCarvedWoodButton(keyBtn, kText, listening);
        }

        DrawString(_font, new Vector2(156f, 606f), "快捷键：[O] 商店   [B] 背包   [P] 宠物   [G] 大地图   [F] 铁匠铺   [F5] 快速存档   [F9] 存读档   [F8] 静音", HorizontalAlignment.Center, 968f, 12, new Color("#451a03"));
    }

    private string GetEquippedOwnerTag(string itemUuid)
    {
        for (int pi = 0; pi < _world.Players.Count; pi++)
        {
            var p = _world.Players[pi];
            if (p.EquippedGear.Values.Contains(itemUuid))
                return $"[{pi + 1}P穿戴]";
            for (int li = 0; li < p.Loadouts.Length; li++)
            {
                var lo = p.Loadouts[li];
                if (lo.RightHandUuid == itemUuid || lo.LeftHandUuid == itemUuid || lo.TwoHandUuid == itemUuid)
                    return li == p.ActiveLoadoutIndex ? $"[{pi + 1}P穿戴]" : $"[{pi + 1}P备用]";
            }
        }
        return "";
    }

    private static Color GetRarityColor(Rarity r) => r switch
    {
        Rarity.Mythic or Rarity.Legend => new Color("#f59e0b"),
        Rarity.Epic => new Color("#c084fc"),
        Rarity.Rare => new Color("#38bdf8"),
        Rarity.Uncommon => new Color("#4ade80"),
        _ => new Color("#e2e8f0")
    };

    private static string GetRarityLabel(Rarity r) => r switch
    {
        Rarity.Mythic or Rarity.Legend => "橙金神兵",
        Rarity.Epic => "史诗紫装",
        Rarity.Rare => "稀有蓝装",
        Rarity.Uncommon => "精良绿装",
        _ => "普通白装"
    };

    // 1:1 Authentic 2011 Original 《冒险王之神兵传奇》 Hand-Inked Parchment World Map (True 16:9 Un-Squashed Scroll: 1164x654.75, ZERO Permanent Bottom Bar!)
    private static readonly Rect2 WorldMapScrollRect = new(104f, 44f, 1164f, 654.75f);

    private static readonly Vector2[] WorldMapTrailCenters =
    {
        new(325.1f, 268.3f), // 0: 原色村
        new(407.6f, 415.6f), // 1: 原色广场
        new(498.0f, 435.9f), // 2: 原色村的树林
        new(664.9f, 492.6f), // 3: 茂密林宇
        new(492.0f, 338.5f), // 4: 吧嗒路
        new(865.9f, 560.6f), // 5: 雾霭森林
        new(976.5f, 526.6f), // 6: 通天藤林
        new(960.4f, 379.3f), // 7: 枯藤沼泽
        new(980.5f, 266.0f), // 8: 藤梯沼泽
        new(779.5f, 368.0f), // 9: 岩石丘陵
        new(805.6f, 232.0f), // 10: 图腾山丘
        new(686.0f, 275.1f), // 11: 元素城堡
        new(381.4f, 524.3f), // 12: 软云坡
    };

    private static readonly Vector2[] WorldMapArtCenters =
    {
        new(325.1f, 186.7f), // 0: 原色村
        new(325.1f, 370.2f), // 1: 原色广场
        new(500.0f, 479.0f), // 2: 原色村的树林
        new(686.0f, 569.6f), // 3: 茂密林宇
        new(500.0f, 288.7f), // 4: 吧嗒路
        new(872.0f, 479.0f), // 5: 雾霭森林
        new(1057.9f, 551.5f), // 6: 通天藤林
        new(1057.9f, 370.2f), // 7: 枯藤沼泽
        new(1057.9f, 186.7f), // 8: 藤梯沼泽
        new(686.0f, 368.0f), // 9: 岩石丘陵
        new(872.0f, 261.5f), // 10: 图腾山丘
        new(686.0f, 182.2f), // 11: 元素城堡
        new(325.1f, 569.6f), // 12: 软云坡
    };

    private static readonly Rect2[] WorldMapLandmarkRects =
    {
        new(222.7f, 107.2f, 204.4f, 159.4f), // 0: 原色村
        new(222.7f, 290.8f, 204.4f, 159.4f), // 1: 原色广场
        new(397.6f, 399.1f, 204.4f, 149.0f), // 2: 原色村的树林
        new(583.8f, 490.0f, 204.4f, 159.4f), // 3: 茂密林宇
        new(397.6f, 209.4f, 194.9f, 149.8f), // 4: 吧嗒路
        new(770.9f, 399.1f, 200.9f, 159.4f), // 5: 雾霭森林
        new(955.3f, 471.8f, 204.4f, 159.4f), // 6: 通天藤林
        new(955.3f, 290.8f, 204.4f, 159.4f), // 7: 枯藤沼泽
        new(955.3f, 107.2f, 204.4f, 159.4f), // 8: 藤梯沼泽
        new(583.8f, 288.2f, 204.4f, 159.4f), // 9: 岩石丘陵
        new(777.8f, 181.7f, 196.6f, 159.4f), // 10: 图腾山丘
        new(583.8f, 102.9f, 204.4f, 159.4f), // 11: 元素城堡
        new(222.7f, 490.0f, 204.4f, 159.4f), // 12: 软云坡
    };

    private static readonly Vector2[] WorldMapLabelOffsets =
    {
        new(-28.1f, 20.4f), // 0: 原色村
        new(-98.5f, 38.5f), // 1: 原色广场
        new(-14.1f, 122.3f), // 2: 原色村的树林
        new(-30.2f, 172.2f), // 3: 茂密林宇
        new(-26.1f, -104.2f), // 4: 吧嗒路
        new(-30.2f, 27.2f), // 5: 雾霭森林
        new(46.2f, 131.4f), // 6: 通天藤林
        new(66.3f, 72.5f), // 7: 枯藤沼泽
        new(44.2f, 18.1f), // 8: 藤梯沼泽
        new(-126.7f, 79.3f), // 9: 岩石丘陵
        new(36.2f, -81.6f), // 10: 图腾山丘
        new(-42.2f, 20.4f), // 11: 元素城堡
        new(-92.5f, 142.7f), // 12: 软云坡
    };

    // Authentic 2011 branching ink-dot trails: 3-way parallel pet split at 原色广场 + counter-clockwise spiral
    private static readonly (int A, int B, float Cx, float Cy, bool IsPetBranch)[] WorldMapEdges =
    {
        (0, 1, -24f, 18f, false),   // 原色村 -> 原色广场
        (1, 4, -8f, -20f, true),    // 原色广场 -> 吧嗒路 (水精灵并联支线)
        (1, 2, 0f, 18f, true),      // 原色广场 -> 原色村的树林 (暗精灵主线)
        (1, 12, -16f, 7f, true),    // 原色广场 -> 软云坡 (石精灵并联支线)
        (2, 3, -18f, 36f, false),   // 原色村的树林 -> 茂密林宇
        (3, 5, 18f, 29f, false),    // 茂密林宇 -> 雾霭森林
        (5, 6, 6f, 25f, false),     // 雾霭森林 -> 通天藤林
        (6, 7, 16f, 0f, false),     // 通天藤林 -> 枯藤沼泽
        (7, 8, 22f, -11f, false),   // 枯藤沼泽 -> 藤梯沼泽
        (8, 9, -12f, 29f, false),   // 藤梯沼泽 -> 岩石丘陵
        (9, 10, 26f, -7f, false),   // 岩石丘陵 -> 图腾山丘
        (10, 11, 0f, -27f, false),  // 图腾山丘 -> 元素城堡
    };

    private static readonly (string Boss, string Drops, string PetInfo, int PetKind)[] WorldMapStageIntel =
    {
        ("安全城镇 · 铁匠与休整", "强化锻造 · 药水补给 · 共享仓库", "初始休整点 · 可自由切换出战宠物", 1),
        ("蘑菇王 (Lv.2 · 三宠分叉枢纽)", "绿林短剑 · 蘑菇皮帽 · 生命药水", "击败蘑菇王后，同时开启三条宠物并联路线！", 1),
        ("壮壮兔 (Lv.3 · 暗精灵路线)", "精钢圆盾 · 林间披风 · 幸运宝石", "【并联宠物线】紫月兽出没（远程冰冻 · 4阶觉醒穿透）", 3),
        ("无BOSS (野怪刷装图 · 3波突破)", "疾风匕首 · 灵木魔典 · 魔法药水", "野怪持续刷新，适合刷级与收集进阶装备", 3),
        ("吧嗒路 (Lv.4 · 水精灵支线)", "斩龙巨剑 · 兔耳护额 · 幸运宝石", "【并联宠物线】沃特宝出没（水系治愈 · 自动拾取）", 1),
        ("树妖王 (Lv.6)", "森罗战甲 · 虚空法球 · 稀世强化石", "伴生推荐：沃特花仙（高额双回续航）", 1),
        ("腹地红眼蛇 (Lv.7)", "神兵·破晓巨剑 · 蛇鳞战靴 · 幸运宝石", "伴生推荐：沃特花仙 / 石像恶魔（抗毒续航）", 2),
        ("猴精壮壮 (Lv.8)", "裂空战斧 · 灵猴护戒 · 高级药水", "伴生推荐：石像恶魔（高防破甲）", 2),
        ("无BOSS (藤梯刷装图 · 3波突破)", "圣盾·泰坦壁垒 · 磐石重甲 · 幸运宝石", "高层多平台持续刷怪，爆率丰厚", 2),
        ("石怪 (Lv.10)", "熔岩巨剑 · 远古法杖 · 传说锻造材", "伴生推荐：紫月神兽（远程冰控）", 3),
        ("黑暗刺客 (Lv.11)", "影袭双刃 · 暗夜披风 · 传说饰品", "伴生推荐：紫月神兽（暴击光环）", 3),
        ("元素领主 (Lv.12 终极BOSS)", "神兵·虚空大法杖 · 苍穹神剑 · 传说全套", "终极殿堂 · 三系神宠全员助力", 3),
        ("精英软云石魔 (Lv.3 · 石精灵支线)", "磐石轻甲 · 软云战锤 · 幸运宝石", "【并联宠物线】石像兽出没（近战高防重击）", 2),
    };

    private static Rect2 GetWorldMapCardRect(int ch)
    {
        int idx = Math.Clamp(ch, 0, WorldMapLandmarkRects.Length - 1);
        return WorldMapLandmarkRects[idx];
    }

    private bool SampleLandmarkAlphaHit(int ch, Rect2 drawRect, Vector2 probePos)
    {
        if (!drawRect.HasPoint(probePos)) return false;
        var img = _imgMapLandmark[ch];
        if (img == null) return true;
        float u = (probePos.X - drawRect.Position.X) / MathF.Max(1f, drawRect.Size.X);
        float v = (probePos.Y - drawRect.Position.Y) / MathF.Max(1f, drawRect.Size.Y);
        int px = Math.Clamp((int)(u * img.GetWidth()), 0, img.GetWidth() - 1);
        int py = Math.Clamp((int)(v * img.GetHeight()), 0, img.GetHeight() - 1);
        return img.GetPixel(px, py).A > 0.08f;
    }

    private bool IsChapterHitByProbe(int ch, Vector2 probePos, float extraPad = 0f)
    {
        if (probePos.DistanceTo(WorldMapTrailCenters[ch]) < 24f + extraPad)
            return true;

        Rect2 baseR = WorldMapLandmarkRects[ch];
        float lift = _mapPuzzleLift[ch];
        if (SampleLandmarkAlphaHit(ch, baseR.Grow(extraPad), probePos))
            return true;
        if (lift > 0.02f)
        {
            Vector2 c = baseR.GetCenter();
            float sc = 1f + lift * 0.065f;
            Rect2 liftedR = new(c.X - baseR.Size.X * 0.5f * sc, c.Y - baseR.Size.Y * 0.5f * sc - lift * 9.0f, baseR.Size.X * sc, baseR.Size.Y * sc);
            if (SampleLandmarkAlphaHit(ch, liftedR.Grow(extraPad), probePos))
                return true;
        }

        string rawTitle = SimulationWorld.GetChapterName(ch);
        string shortName = rawTitle.Contains('(') ? rawTitle[..rawTitle.IndexOf('(')].Trim() : rawTitle;
        float nameW = _font != null ? _font.GetStringSize(shortName, HorizontalAlignment.Left, -1, 14).X : shortName.Length * 14f;
        bool hasPetTag = ch is 2 or 4 or 12;
        Vector2 lpBase = WorldMapTrailCenters[ch] + WorldMapLabelOffsets[ch];
        Rect2 lblBase = new(lpBase.X - 4f - extraPad, lpBase.Y - 16f - extraPad, nameW + (hasPetTag ? 54f : 8f) + extraPad * 2f, 22f + extraPad * 2f);
        if (lblBase.HasPoint(probePos))
            return true;
        if (lift > 0.02f)
        {
            Rect2 lblLifted = new(lblBase.Position.X, lblBase.Position.Y - lift * 6.5f, lblBase.Size.X, lblBase.Size.Y);
            if (lblLifted.HasPoint(probePos))
                return true;
        }
        return false;
    }

    private int PickHoveredWorldMapChapter(Vector2 probePos)
    {
        // 1. Never steal clicks from top sculpted clasps or top-right ruby close medallion
        if (WorldMapDiffClaspRect.HasPoint(probePos) || WorldMapUtilClaspRect.HasPoint(probePos) || BtnMapCloseRect.Grow(4f).HasPoint(probePos))
            return -1;

        int bestCh = -1;
        float bestDist = float.MaxValue;

        // 2. Direct waypoint dot hit (22px core priority)
        for (int ch = 0; ch <= SimulationWorld.TotalChapters; ch++)
        {
            float dotDist = probePos.DistanceTo(WorldMapTrailCenters[ch]);
            if (dotDist < 22f && dotDist < bestDist)
            {
                bestDist = dotDist;
                bestCh = ch;
            }
        }
        if (bestCh >= 0) return bestCh;

        // 3. Sticky Hysteresis: if the previously hovered chapter still contains the cursor (within a 4px cushion), keep it locked so edges never chatter!
        if (_lastHoveredMapChapter >= 0 && _lastHoveredMapChapter <= SimulationWorld.TotalChapters)
        {
            if (IsChapterHitByProbe(_lastHoveredMapChapter, probePos, extraPad: 4f))
                return _lastHoveredMapChapter;
        }

        // 4. Pixel-accurate cleaned building/terrain silhouette & label hit
        for (int ch = 0; ch <= SimulationWorld.TotalChapters; ch++)
        {
            if (IsChapterHitByProbe(ch, probePos, extraPad: 0f))
            {
                float d = probePos.DistanceTo(WorldMapLandmarkRects[ch].GetCenter());
                if (d < bestDist)
                {
                    bestDist = d;
                    bestCh = ch;
                }
            }
        }
        return bestCh;
    }

    private void DrawWorldMapModal()
    {
        // 0. Warm candlelit dark-umber outer desk backdrop
        DrawRect(new Rect2(0, 0, 1280, 720), new Color("#0c0806"));

        // 1. Full-height 16:9 hand-inked sepia antique parchment scroll
        if (_texUiWorldMapScroll != null)
            DrawTextureRect(_texUiWorldMapScroll, WorldMapScrollRect, false);
        else
            DrawRect(WorldMapScrollRect, new Color("#e6d5b8"));

        // Classic vertical orange-gold title on the left margin
        string vertTitle = "请使用鼠标选择地图";
        for (int vi = 0; vi < vertTitle.Length; vi++)
        {
            float vy = 132f + vi * 56f;
            string chStr = vertTitle[vi].ToString();
            DrawString(_font, new Vector2(36f, vy + 2f), chStr, HorizontalAlignment.Left, -1, 34, new Color("#451a03"));
            DrawString(_font, new Vector2(34f, vy), chStr, HorizontalAlignment.Left, -1, 34, new Color("#fde08a"));
            DrawString(_font, new Vector2(35f, vy - 1f), chStr, HorizontalAlignment.Left, -1, 32, new Color("#f97316"));
        }

        // 2. Classic Hand-Inked Dark-Brown Dotted Trails connecting the exact 13 waypoint dots
        for (int ei = 0; ei < WorldMapEdges.Length; ei++)
        {
            var edge = WorldMapEdges[ei];
            Vector2 a = WorldMapTrailCenters[edge.A];
            Vector2 b = WorldMapTrailCenters[edge.B];
            bool segUnlocked = _world.IsChapterUnlocked(edge.B);
            Color petTint = edge.B == 4 ? new Color("#0ea5e9") : (edge.B == 2 ? new Color("#a855f7") : new Color("#f59e0b"));
            Color dotCol = segUnlocked ? (edge.IsPetBranch ? petTint : new Color("#2b1608")) : new Color(0.38f, 0.30f, 0.22f, 0.45f);

            Vector2 mid = (a + b) * 0.5f + new Vector2(edge.Cx, edge.Cy);
            float dist = a.DistanceTo(b);
            int steps = Math.Clamp((int)(dist / 16f), 5, 16);
            for (int s = 1; s < steps; s++)
            {
                float t = s / (float)steps;
                float u = 1f - t;
                Vector2 pt = u * u * a + 2f * u * t * mid + t * t * b;
                DrawCircle(pt, 3.0f, dotCol);
            }
        }

        // Determine hovered landmark using pixel-accurate silhouette + waypoint + label picker with sticky hysteresis
        Vector2 probePos = (_demoRecordMode && _mousePos.LengthSquared() < 4f) ? WorldMapArtCenters[11] : _mousePos;
        int hoveredCh = _codexModalOpen ? -1 : PickHoveredWorldMapChapter(probePos);
        if (_gearAuditMode || _combatAuditMode)
        {
            for (int ch = 0; ch <= SimulationWorld.TotalChapters; ch++)
                _mapPuzzleLift[ch] = (ch == hoveredCh) ? 1f : 0f;
        }
        float timeSec = _mapUiSec;

        // 3a. Subtle small ink-trail waypoint nodes
        for (int ch = 0; ch <= SimulationWorld.TotalChapters; ch++)
        {
            Vector2 dot = WorldMapTrailCenters[ch];
            bool unlocked = _world.IsChapterUnlocked(ch);
            bool current = ch == _world.CurrentChapter;
            bool cleared = ch > 0 && _world.ClearedChapters.Contains(ch);
            float r = (ch == hoveredCh) ? 6.0f : (current ? 5.5f : 4.4f);
            DrawCircle(dot, r + 1.2f, new Color("#3b1e0a"));
            DrawCircle(dot, r, unlocked ? (current ? new Color("#4ade80") : (cleared ? new Color("#facc15") : new Color("#d97706"))) : new Color("#78716c"));
            if (cleared && !current)
                DrawCircle(dot, 1.8f, new Color("#fef9c3"));
            if (ch > 0 && unlocked)
            {
                var curD = _world.CurrentDifficulty;
                bool tierDone = _world.HasClearedChapterAtDifficulty(ch, curD);
                bool canEnterTier = _world.CanEnterChapterAtDifficulty(ch, curD, out _);
                if (tierDone || curD != StageDifficulty.Normal)
                {
                    Color starCol = curD switch
                    {
                        StageDifficulty.Easy => tierDone ? new Color("#4ade80") : new Color("#86efac"),
                        StageDifficulty.Hard => tierDone ? new Color("#fb923c") : (canEnterTier ? new Color("#fdba74") : new Color("#a8a29e")),
                        StageDifficulty.Hell => tierDone ? new Color("#ef4444") : new Color("#fca5a5"),
                        _                    => new Color("#fde047")
                    };
                    string glyph = tierDone ? "★" : (canEnterTier ? "☆" : "·");
                    DrawStringShadow(dot + new Vector2(8f, -7f), glyph, 11, starCol);
                }
            }
        }

        // 3b. Pure Silhouette Golden Contour Glow + Levitation Lift + Floating Crystal Shards on Hovered Stage!
        for (int ch = 0; ch <= SimulationWorld.TotalChapters; ch++)
        {
            float lift = _mapPuzzleLift[ch];
            if (lift <= 0.02f) continue;

            var lmTex = _texMapLandmark[ch];
            var glowTex = _texMapLandmarkGlow[ch];
            if (lmTex == null) continue;

            bool unlocked = _world.IsChapterUnlocked(ch);
            Rect2 baseR = WorldMapLandmarkRects[ch];
            Vector2 c = baseR.GetCenter();
            // Rock-steady levitation: smoothly glides up once (-9px, 1.065x scale) and holds 100% STILL (0.0px vertical bobbing/jitter!)
            float sc = 1f + lift * 0.065f;
            float dy = -lift * 9.0f;
            Rect2 dstR = new(
                c.X - baseR.Size.X * 0.5f * sc,
                c.Y - baseR.Size.Y * 0.5f * sc + dy,
                baseR.Size.X * sc,
                baseR.Size.Y * sc
            );
            float pulse = 0.88f + 0.12f * MathF.Sin(timeSec * 2.4f);

            // 1. Soft golden levitation aura pool on the parchment beneath the lifted landmark
            Vector2 baseCenter = new(c.X, baseR.End.Y - 8f);
            DrawPerspectiveEllipseFilled(baseCenter, baseR.Size.X * 0.42f * lift, 12f * lift, new Color(1f, 0.80f, 0.20f, 0.24f * lift * pulse));

            // 2. Grounded silhouette drop shadow cast onto the parchment below
            Rect2 shR = new(dstR.Position + new Vector2(4f * lift, 11f * lift), dstR.Size);
            DrawTextureRect(lmTex, shR, false, new Color(0.08f, 0.04f, 0.01f, 0.38f * lift));

            // 3. Multi-pass Radiant Golden Silhouette Contour Glow (calm breathing aura, zero particle clutter!)
            if (glowTex != null)
            {
                Rect2 bloomR = new(dstR.Position - new Vector2(7f, 7f), dstR.Size + new Vector2(14f, 14f));
                DrawTextureRect(glowTex, bloomR, false, new Color(1.00f, 0.74f, 0.14f, 0.62f * lift * pulse));
                Rect2 rimR = new(dstR.Position - new Vector2(3.0f, 3.0f), dstR.Size + new Vector2(6f, 6f));
                DrawTextureRect(glowTex, rimR, false, new Color(1.00f, 0.96f, 0.58f, 0.92f * lift));
            }

            // 4. Lifted sunlit landmark artwork (100% stationary once lifted!)
            Color lmMod = unlocked ? new Color(1.10f, 1.06f, 0.96f, 1f) : new Color(0.78f, 0.74f, 0.70f, 1f);
            DrawTextureRect(lmTex, dstR, false, lmMod);
        }

        // 3c. Crisp Hand-Printed Sepia Landmark Names, Pet Branch Badges & Current-Location Hero Pin
        for (int ch = 0; ch <= SimulationWorld.TotalChapters; ch++)
        {
            Vector2 dot = WorldMapTrailCenters[ch];
            bool unlocked = _world.IsChapterUnlocked(ch);
            bool current = ch == _world.CurrentChapter;
            float lift = _mapPuzzleLift[ch];

            string rawTitle = SimulationWorld.GetChapterName(ch);
            string shortName = rawTitle.Contains('(') ? rawTitle[..rawTitle.IndexOf('(')].Trim() : rawTitle;
            Vector2 lp = dot + WorldMapLabelOffsets[ch] + new Vector2(0f, -lift * 6.5f);
            int fSize = lift > 0.15f ? 15 : 14;

            Color haloCol = lift > 0.15f ? new Color(1f, 0.95f, 0.72f, 0.98f) : new Color(0.96f, 0.89f, 0.74f, 0.90f);
            Color inkCol = !unlocked ? new Color("#78716c") : (lift > 0.15f ? new Color("#9a3412") : (current ? new Color("#14532d") : new Color("#2b1506")));
            DrawString(_font, lp + new Vector2(-1.2f, 0f), shortName, HorizontalAlignment.Left, -1, fSize, haloCol);
            DrawString(_font, lp + new Vector2(1.2f, 0f), shortName, HorizontalAlignment.Left, -1, fSize, haloCol);
            DrawString(_font, lp + new Vector2(0f, -1.2f), shortName, HorizontalAlignment.Left, -1, fSize, haloCol);
            DrawString(_font, lp + new Vector2(0f, 1.2f), shortName, HorizontalAlignment.Left, -1, fSize, haloCol);
            DrawString(_font, lp, shortName, HorizontalAlignment.Left, -1, fSize, inkCol);

            if (ch == 4 || ch == 2 || ch == 12)
            {
                string petTag = ch == 4 ? "水精灵" : (ch == 2 ? "暗精灵" : "石精灵");
                Color tagCol = ch == 4 ? new Color("#0369a1") : (ch == 2 ? new Color("#6b21a8") : new Color("#b45309"));
                float measuredW = _font.GetStringSize(shortName, HorizontalAlignment.Left, -1, fSize).X;
                float tagX = lp.X + measuredW + 6f;
                Rect2 tr = new(tagX, lp.Y - 12f, 42f, 15f);
                DrawChamferedPlaque(tr, 3.5f, tagCol);
                DrawChamferedOutline(tr, 3.5f, new Color("#fde047"), 1.0f);
                DrawStringShadow(new Vector2(tr.Position.X, tr.Position.Y + 11.5f), petTag, 9, Colors.White, HorizontalAlignment.Center, tr.Size.X);
            }

            if (current)
            {
                Vector2 pinC = WorldMapArtCenters[ch] + new Vector2(0f, -46f - lift * 7f);
                DrawCircle(pinC + new Vector2(0f, 2f), 14f, new Color(0f, 0f, 0f, 0.40f));
                DrawCircle(pinC, 14f, new Color("#14532d"));
                var heroSh = (_world.Players.Count > 0 && _world.Players[0].Class == PlayerClass.Mage) ? _sheetMage : _sheetSwordsman;
                if (heroSh != null)
                {
                    float fw = heroSh.GetWidth() / 5f;
                    float fh = heroSh.GetHeight();
                    DrawTextureRectRegion(heroSh, new Rect2(pinC.X - 11f, pinC.Y - 12f, 22f, 22f), new Rect2(fw * 0.14f, fh * 0.04f, fw * 0.72f, fh * 0.72f));
                }
                DrawArc(pinC, 14f, 0f, MathF.Tau, 24, new Color("#4ade80"), 2.2f);
            }
        }

        // 3d. Hand-Painted Carved-Mahogany & Brass Scroll Clasps + Faceted Ruby Close Medallion mounted along the top rim of the scroll!
        DrawWorldMapSculptedHeaderClasps();

        // 4. Mouse-Following Compact Stage Hover Tooltip (ONLY shown when hovering a stage landmark!)
        if (hoveredCh >= 0 && !_codexModalOpen)
        {
            DrawWorldMapHoverTooltip(hoveredCh, probePos);
        }

        if (_codexModalOpen) DrawAdventureCodexModal();
    }

    private void DrawWorldMapSculptedHeaderClasps()
    {
        // A. Center Crown: 4-Slot Carved Mahogany & Brass Difficulty Scroll Clasp (简单 | 普通 | 困难 | 地狱)
        if (_texUiMapDiffClasp != null)
        {
            DrawTextureRect(_texUiMapDiffClasp, new Rect2(WorldMapDiffClaspRect.Position + new Vector2(0f, 4f), WorldMapDiffClaspRect.Size), false, new Color(0f, 0f, 0f, 0.48f));
            DrawTextureRect(_texUiMapDiffClasp, WorldMapDiffClaspRect, false);
        }

        Rect2 innerParchSrc = _texUiSlotCell != null
            ? new Rect2(_texUiSlotCell.GetWidth() * 0.14f, _texUiSlotCell.GetHeight() * 0.14f, _texUiSlotCell.GetWidth() * 0.72f, _texUiSlotCell.GetHeight() * 0.72f)
            : default;

        for (int di = 0; di < 4; di++)
        {
            StageDifficulty td = (StageDifficulty)di;
            Rect2 sock = GetWorldMapDifficultyTabRect(di);
            bool active = (_world.CurrentDifficulty == td);
            bool selectable = _world.IsDifficultyGloballySelectable(td);
            bool hov = !_codexModalOpen && sock.HasPoint(_mousePos);

            (Color glazeTint, Color glowCol, Color rimCol, Color titleCol, string subTag) = td switch
            {
                StageDifficulty.Easy => (new Color(0.22f, 0.56f, 0.34f, 0.92f), new Color(0.30f, 0.95f, 0.55f, 0.34f), new Color("#4ade80"), new Color("#ecfdf5"), "金币/掉宝 ×0.8"),
                StageDifficulty.Hard => (new Color(0.68f, 0.28f, 0.10f, 0.94f), new Color(1.00f, 0.56f, 0.16f, 0.38f), new Color("#fb923c"), new Color("#fff7ed"), "掉宝×1.25 金×1.45"),
                StageDifficulty.Hell => (new Color(0.64f, 0.14f, 0.16f, 0.95f), new Color(1.00f, 0.26f, 0.26f, 0.40f), new Color("#f87171"), new Color("#fef2f2"), "掉宝×1.50 金×2.0"),
                _                    => (new Color(0.58f, 0.38f, 0.14f, 0.92f), new Color(1.00f, 0.84f, 0.26f, 0.34f), new Color("#fde047"), new Color("#fefce8"), "标准基准 ×1.0")
            };

            Rect2 fillR = sock.Grow(-1.5f);
            if (_texUiSlotCell != null)
            {
                Color cellMod = active ? glazeTint : (selectable ? (hov ? new Color(0.42f, 0.27f, 0.15f, 0.78f) : new Color(0.26f, 0.16f, 0.09f, 0.65f)) : new Color(0.16f, 0.13f, 0.11f, 0.55f));
                DrawTextureRectRegion(_texUiSlotCell, fillR, innerParchSrc, cellMod);
            }
            if (active && _texSoftRadialGlow != null)
                DrawTextureRect(_texSoftRadialGlow, sock.Grow(4f), false, glowCol);

            if (active)
                DrawChamferedOutline(sock.Grow(-0.5f), 4f, rimCol, 1.8f);
            else if (hov && selectable)
                DrawChamferedOutline(sock.Grow(-0.5f), 4f, new Color(0.95f, 0.78f, 0.32f, 0.75f), 1.2f);

            string mainLbl = SimulationWorld.GetDifficultyLabel(td);
            Color mainCol = active ? titleCol : (selectable ? new Color("#f3e5c8") : new Color("#8c8275"));
            Color subCol = active ? new Color("#fde68a") : (selectable ? new Color("#cbb592") : new Color("#6e655c"));
            DrawStringShadow(new Vector2(sock.Position.X + 2f, sock.Position.Y + 15.5f), mainLbl, 13, mainCol, HorizontalAlignment.Center, sock.Size.X - 4f);
            DrawStringShadow(new Vector2(sock.Position.X + 2f, sock.Position.Y + 29.0f), subTag, 8, subCol, HorizontalAlignment.Center, sock.Size.X - 4f);

            // Hand-painted filigree brass padlock on locked tiers (ZERO ugly "锁·" text!)
            if (!selectable && _texUiSlotLock != null)
                DrawTextureRect(_texUiSlotLock, new Rect2(sock.End.X - 16f, sock.Position.Y + 2f, 13f, 13f), false, new Color(0.92f, 0.84f, 0.70f, 0.92f));
        }

        // B. Top-Left Shoulder: 2-Slot Carved Mahogany & Brass Utility Clasp (怪物图鉴 | 全图解锁)
        if (_texUiMapUtilClasp != null)
        {
            DrawTextureRect(_texUiMapUtilClasp, new Rect2(WorldMapUtilClaspRect.Position + new Vector2(0f, 4f), WorldMapUtilClaspRect.Size), false, new Color(0f, 0f, 0f, 0.45f));
            DrawTextureRect(_texUiMapUtilClasp, WorldMapUtilClaspRect, false);
        }
        {
            bool hovCodex = !_codexModalOpen && BtnMapCodexRect.HasPoint(_mousePos);
            if (_texUiSlotCell != null)
                DrawTextureRectRegion(_texUiSlotCell, BtnMapCodexRect.Grow(-1.5f), innerParchSrc, hovCodex ? new Color(0.52f, 0.34f, 0.16f, 0.86f) : new Color(0.32f, 0.20f, 0.11f, 0.72f));
            if (hovCodex)
                DrawChamferedOutline(BtnMapCodexRect.Grow(-0.5f), 3.5f, new Color("#fde047"), 1.3f);
            if (_iconHudMap != null)
                DrawTextureRect(_iconHudMap, new Rect2(BtnMapCodexRect.Position.X + 5f, BtnMapCodexRect.Position.Y + 6f, 18f, 18f), false);
            DrawStringShadow(new Vector2(BtnMapCodexRect.Position.X + 24f, BtnMapCodexRect.Position.Y + 13.5f), "冒险图鉴", 10, new Color("#fef3c7"), HorizontalAlignment.Center, 54f);
            DrawStringShadow(new Vector2(BtnMapCodexRect.Position.X + 24f, BtnMapCodexRect.Position.Y + 25.0f), $"{_world.DefeatedCodexIds.Count}/{CodexCatalog.All.Length} 激活", 8, new Color("#fde047"), HorizontalAlignment.Center, 54f);

            bool hovUnlock = !_codexModalOpen && BtnMapUnlockAllRect.HasPoint(_mousePos);
            bool allOpen = _world.AllDifficultiesSandboxUnlocked && _world.HighestUnlockedChapter >= SimulationWorld.TotalChapters;
            if (_texUiSlotCell != null)
                DrawTextureRectRegion(_texUiSlotCell, BtnMapUnlockAllRect.Grow(-1.5f), innerParchSrc,
                    allOpen ? new Color(0.24f, 0.48f, 0.28f, 0.85f) : (hovUnlock ? new Color(0.52f, 0.34f, 0.16f, 0.86f) : new Color(0.32f, 0.20f, 0.11f, 0.72f)));
            if (hovUnlock || allOpen)
                DrawChamferedOutline(BtnMapUnlockAllRect.Grow(-0.5f), 3.5f, allOpen ? new Color("#86efac") : new Color("#fde047"), 1.3f);
            DrawFlashStar4(new Vector2(BtnMapUnlockAllRect.Position.X + 14f, BtnMapUnlockAllRect.GetCenter().Y), 6.5f, 2.2f, new Color("#f59e0b"), new Color("#fef9c3"));
            DrawStringShadow(new Vector2(BtnMapUnlockAllRect.Position.X + 23f, BtnMapUnlockAllRect.Position.Y + 13.5f), allOpen ? "全图已开" : "全图解锁", 10, allOpen ? new Color("#dcfce7") : new Color("#fef3c7"), HorizontalAlignment.Center, 55f);
            DrawStringShadow(new Vector2(BtnMapUnlockAllRect.Position.X + 23f, BtnMapUnlockAllRect.Position.Y + 25.0f), "13关+四难度", 8, new Color("#d6c2a3"), HorizontalAlignment.Center, 55f);
        }

        // C. Top-Right Scroll Roller Pin: Hand-Painted Faceted Ruby & Gold Close Medallion (✕)
        {
            bool hovClose = !_codexModalOpen && BtnMapCloseRect.HasPoint(_mousePos);
            if (_texSoftRadialGlow != null && hovClose)
                DrawTextureRect(_texSoftRadialGlow, BtnMapCloseRect.Grow(10f), false, new Color(1f, 0.82f, 0.28f, 0.45f));
            if (_texUiMapCloseRuby != null)
            {
                DrawTextureRect(_texUiMapCloseRuby, new Rect2(BtnMapCloseRect.Position + new Vector2(1.5f, 3f), BtnMapCloseRect.Size), false, new Color(0f, 0f, 0f, 0.48f));
                DrawTextureRect(_texUiMapCloseRuby, hovClose ? BtnMapCloseRect.Grow(1.5f) : BtnMapCloseRect, false,
                    hovClose ? new Color(1.14f, 1.08f, 1.02f, 1f) : Colors.White);
            }
            else
            {
                DrawCarvedWoodButton(BtnMapCloseRect, "✕", true);
            }
        }
    }

    private void DrawWorldMapHoverTooltip(int ch, Vector2 cursorPos)
    {
        var intel = WorldMapStageIntel[Math.Clamp(ch, 0, WorldMapStageIntel.Length - 1)];
        var curD = _world.CurrentDifficulty;
        string diffLbl = SimulationWorld.GetDifficultyLabel(curD);
        bool unlocked = _world.IsChapterUnlocked(ch);
        bool current = ch == _world.CurrentChapter;
        bool tierCleared = ch > 0 && _world.HasClearedChapterAtDifficulty(ch, curD);
        bool canEnterTier = _world.CanEnterChapterAtDifficulty(ch, curD, out string tierDenyMsg);

        string rawTitle = SimulationWorld.GetChapterName(ch);
        string shortTitle = rawTitle.Contains('(') ? rawTitle[..rawTitle.IndexOf('(')].Trim() : rawTitle;
        string displayTitle = ch > 0 ? $"[{diffLbl}] {shortTitle}" : shortTitle;

        Color diffAccent = curD switch
        {
            StageDifficulty.Easy => new Color("#4ade80"),
            StageDifficulty.Hard => new Color("#fb923c"),
            StageDifficulty.Hell => new Color("#ef4444"),
            _                    => new Color("#eab308")
        };

        (string stateText, Color stateCol, Color accentCol) = !unlocked
            ? ("未解锁 · 需先通关前置关卡", new Color("#fca5a5"), new Color("#9ca3af"))
            : (ch == 0
                ? (current ? ("当前所在 · 安全休整主城", new Color("#4ade80"), new Color("#4ade80")) : ("✦ 安全主城 · 点击返回休整", new Color("#86efac"), new Color("#eab308")))
                : (!canEnterTier
                    ? (tierDenyMsg.Replace("！", ""), new Color("#fcd34d"), new Color("#9ca3af"))
                    : (tierCleared
                        ? ($"★ {diffLbl}已通关 · 点击挑战", curD == StageDifficulty.Hell ? new Color("#f87171") : (curD == StageDifficulty.Hard ? new Color("#fdba74") : new Color("#fde047")), diffAccent)
                        : (current
                            ? ($"当前所在({diffLbl}) · 点击重进", new Color("#4ade80"), diffAccent)
                            : ($"✦ {diffLbl}可挑战 · 点击前往", new Color("#86efac"), diffAccent)))));

        const float boxW = 308f;
        const float padX = 12f;
        float inW = boxW - padX * 2f;

        string bossLine = ch == 0 ? $"区域：{intel.Boss}" : $"首领：{intel.Boss}";
        string dropLine = ch == 0 ? $"设施：{intel.Drops}" : $"掉落：{intel.Drops}";
        string petLine  = $"宠物：{intel.PetInfo}";
        string bonusLine = "";
        string clearLine = "";
        if (ch > 0)
        {
            float gm = SimulationWorld.GetDifficultyGoldMult(curD);
            float dm = SimulationWorld.GetDifficultyDropRateMult(curD);
            float em = SimulationWorld.GetDifficultyExpMult(curD);
            bonusLine = $"收益：金币×{gm:0.00} · 掉宝率×{dm:0.00} · 经验×{em:0.00}";
            string sEasy = _world.HasClearedChapterAtDifficulty(ch, StageDifficulty.Easy) ? "易★" : "易☆";
            string sNorm = _world.HasClearedChapterAtDifficulty(ch, StageDifficulty.Normal) ? "中★" : "中☆";
            string sHard = _world.HasClearedChapterAtDifficulty(ch, StageDifficulty.Hard) ? "难★" : (_world.CanEnterChapterAtDifficulty(ch, StageDifficulty.Hard, out _) ? "难☆" : "难-");
            string sHell = _world.HasClearedChapterAtDifficulty(ch, StageDifficulty.Hell) ? "狱★" : (_world.IsDifficultyGloballySelectable(StageDifficulty.Hell) ? "狱☆" : "狱-");
            clearLine = $"进度：{sEasy}   {sNorm}   {sHard}   {sHell}";
        }

        int bLines = CountWrappedLines(bossLine, inW - 10f, 10, 2);
        int dLines = CountWrappedLines(dropLine, inW - 10f, 10, 2);
        int pLines = CountWrappedLines(petLine,  inW - 10f, 10, 2);
        int extraRows = ch > 0 ? 2 : 0;
        const float headerH = 44f;
        float boxH = headerH + 14f + (bLines + dLines + pLines + extraRows) * 15.5f + 18f;

        // Smart landmark-anchored placement: seats tooltip cleanly outside the hovered building & its stage title/pet badge!
        Rect2 lmR = WorldMapLandmarkRects[Math.Clamp(ch, 0, WorldMapLandmarkRects.Length - 1)];
        Vector2 lp = WorldMapTrailCenters[ch] + WorldMapLabelOffsets[ch];
        Rect2 avoidR = lmR.Merge(new Rect2(lp.X - 6f, lp.Y - 18f, 148f, 26f));
        float tx, ty;
        if (ch is 5 or 6 or 7 or 8 or 9 or 10)
        {
            tx = avoidR.Position.X - boxW - 12f;
            if (tx < 110f) tx = avoidR.End.X + 12f;
            ty = avoidR.GetCenter().Y - boxH * 0.5f;
        }
        else if (ch == 11)
        {
            tx = avoidR.End.X + 14f;
            ty = avoidR.Position.Y + 8f;
        }
        else
        {
            tx = avoidR.GetCenter().X - boxW * 0.5f;
            ty = avoidR.Position.Y - boxH - 10f;
            if (ty < 50f)
            {
                tx = avoidR.End.X + 12f;
                ty = avoidR.Position.Y + 4f;
            }
        }
        tx = Math.Clamp(tx, 110f, 1264f - boxW);
        ty = Math.Clamp(ty, 50f, 668f - boxH);

        Rect2 box = new(tx, ty, boxW, boxH);
        DrawCompactPopupTooltipFrame(box, accentCol, headerH: headerH);

        // Header left 32x32 companion pet / stage medallion
        Vector2 medC = new(box.Position.X + padX + 15f, box.Position.Y + 22f);
        DrawCircle(medC, 15f, new Color(0.14f, 0.08f, 0.04f, 0.92f));
        DrawArc(medC, 15f, 0f, MathF.Tau, 22, new Color(accentCol.R, accentCol.G, accentCol.B, 0.75f), 1.2f);
        int evoPreview = ch >= 9 ? 3 : (ch >= 5 ? 2 : 1);
        string petLineId = intel.PetKind == 1 ? "water_fairy" : (intel.PetKind == 2 ? "stone_golem" : "purple_moon");
        Texture2D? petTex = GetPetFormTexture(petLineId, intel.PetKind == 1, evoPreview);
        if (petTex != null)
            DrawTextureRect(petTex, new Rect2(medC.X - 12f, medC.Y - 12f, 24f, 24f), false, unlocked ? Colors.White : new Color(0.65f, 0.65f, 0.65f, 0.85f));

        float hdrTextX = box.Position.X + padX + 36f;
        float hdrTextW = inW - 36f;
        Color titleCol = ch > 0 && curD == StageDifficulty.Hell ? new Color("#fca5a5")
            : (ch > 0 && curD == StageDifficulty.Hard ? new Color("#fed7aa")
            : (ch > 0 && curD == StageDifficulty.Easy ? new Color("#bbf7d0") : new Color("#fef08a")));
        DrawStringShadow(new Vector2(hdrTextX, box.Position.Y + 19f), displayTitle, 13, titleCol, HorizontalAlignment.Left, hdrTextW);
        DrawStringShadow(new Vector2(hdrTextX, box.Position.Y + 35f), stateText, 10, stateCol, HorizontalAlignment.Left, hdrTextW);

        DrawLine(new Vector2(box.Position.X + padX, box.Position.Y + headerH), new Vector2(box.End.X - padX, box.Position.Y + headerH),
            new Color(accentCol.R, accentCol.G, accentCol.B, 0.32f), 1.0f);

        float cy = box.Position.Y + headerH + 16f;
        float inX = box.Position.X + padX;
        DrawMultilineString(_font, new Vector2(inX, cy), bossLine, HorizontalAlignment.Left, inW, 10, 2, new Color("#fef3c7"));
        cy += bLines * 15f + 2f;
        DrawMultilineString(_font, new Vector2(inX, cy), dropLine, HorizontalAlignment.Left, inW, 10, 2, new Color("#fdba74"));
        cy += dLines * 15f + 2f;
        DrawMultilineString(_font, new Vector2(inX, cy), petLine, HorizontalAlignment.Left, inW, 10, 2, new Color("#93c5fd"));
        if (ch > 0)
        {
            cy += pLines * 15f + 3f;
            DrawString(_font, new Vector2(inX, cy), bonusLine, HorizontalAlignment.Left, inW, 10, new Color("#86efac"));
            cy += 15.5f;
            DrawString(_font, new Vector2(inX, cy), clearLine, HorizontalAlignment.Left, inW, 10, new Color("#fde68a"));
        }
    }

    private Texture2D? GetCodexEntrySheet(int chapter) => chapter switch
    {
        1  => _sheetBossMushroom,
        2  => _sheetBossStrongRabbit ?? _sheetRabbit,
        3  => _sheetTreant ?? _sheetMushroom,
        4  => _sheetBossBaDaLu ?? _sheetSlime,
        5  => _sheetBossTreantKing ?? _sheetTreant,
        6  => _sheetBossRedEyeSnake ?? _sheetSnake,
        7  => _sheetBossMonkeyKing ?? _sheetMonkey,
        8  => _sheetMonkey ?? _sheetBossMonkeyKing,
        9  => _sheetBossStoneGolem ?? _sheetGolem,
        10 => _sheetBossDarkAssassin ?? _sheetShadow,
        11 => _sheetBossElementalLord ?? _sheetElemental,
        _  => _sheetBossStoneGolem ?? _sheetGolem
    };

    private void DrawAdventureCodexModal()
    {
        DrawRect(new Rect2(0, 0, 1280f, 720f), new Color(0.03f, 0.02f, 0.01f, 0.74f));
        Rect2 panel = new(148f, 66f, 984f, 588f);
        if (_texUiModalFrame != null)
        {
            DrawTextureRect(_texUiModalFrame, new Rect2(panel.Position + new Vector2(6f, 8f), panel.Size), false, new Color(0f, 0f, 0f, 0.50f));
            DrawTextureRect(_texUiModalFrame, panel, false);
        }
        else
        {
            DrawRoundedWarmPanel(panel, new Color("#f3e5c8"), new Color("#cfa04a"));
        }

        DrawStringShadow(new Vector2(420f, 118f), $"冒险王怪物图鉴  ({_world.DefeatedCodexIds.Count}/{CodexCatalog.All.Length})", 20, new Color("#fef08a"), HorizontalAlignment.Center, 440f);
        Rect2 codexRubyClose = new(1024f, 108f, 48f, 48f);
        if (codexRubyClose.HasPoint(_mousePos) || BtnCodexCloseRect.HasPoint(_mousePos))
            DrawArc(new Vector2(1048f, 132f), 22f, 0f, MathF.Tau, 24, new Color(1f, 0.92f, 0.48f, 0.90f), 2.2f);

        int unlockedCnt = _world.DefeatedCodexIds.Count;
        int bonusAtk = unlockedCnt * (int)CodexCatalog.AtkPerEntry;
        int bonusMag = unlockedCnt * (int)CodexCatalog.MagPerEntry;
        Rect2 subBanner = new(214f, 168f, 852f, 25f);
        DrawRibbonBanner(subBanner);
        DrawStringShadow(new Vector2(subBanner.Position.X + 20f, subBanner.Position.Y + 16.5f),
            $"击败各关首领或清空波次激活图鉴（每项永久提升全队 物攻+2、魔攻+2） · 当前已生效：物攻 +{bonusAtk} / 魔攻 +{bonusMag}",
            11, new Color("#fef08a"), HorizontalAlignment.Center, subBanner.Size.X - 40f);

        for (int i = 0; i < CodexCatalog.All.Length; i++)
        {
            var entry = CodexCatalog.All[i];
            int col = i % 3;
            int row = i / 3;
            Rect2 card = new(214f + col * 288f, 198f + row * 96f, 276f, 88f);
            bool unlocked = _world.DefeatedCodexIds.Contains(entry.Id);
            if (unlocked)
                DrawNineSliceTexture(_texUiDarkWoodPlaque, card, 34f, 14f);
            else
                DrawNineSliceTexture(_texUiParchmentCard, card, 34f, 14f, new Color(0.93f, 0.90f, 0.84f, 0.95f));

            Rect2 iconSlot = new(card.Position.X + 8f, card.Position.Y + 12f, 64f, 64f);
            if (_texUiSlotCell != null)
                DrawTextureRect(_texUiSlotCell, iconSlot, false, unlocked ? Colors.White : new Color(0.75f, 0.70f, 0.64f, 0.85f));
            else
                DrawChamferedPlaque(iconSlot, 6f, new Color(0.18f, 0.10f, 0.05f, 0.90f));
            var mobSheet = GetCodexEntrySheet(entry.Chapter);
            if (mobSheet != null)
            {
                int frames = Math.Max(2, (int)MathF.Round(mobSheet.GetWidth() / (float)Math.Max(1, mobSheet.GetHeight())));
                float fw = mobSheet.GetWidth() / (float)frames;
                float fh = mobSheet.GetHeight();
                Color mobMod = unlocked ? Colors.White : new Color(0.08f, 0.05f, 0.03f, 0.78f);
                DrawTextureRectRegion(mobSheet, new Rect2(iconSlot.Position.X + 6f, iconSlot.Position.Y + 6f, 52f, 52f), new Rect2(fw * 0.08f, fh * 0.05f, fw * 0.84f, fh * 0.86f), mobMod);
            }

            float tx = card.Position.X + 78f;
            float tw = card.Size.X - 86f;
            string title = unlocked ? $"★ {entry.Name}·{entry.Title}" : $"？？？ (第{entry.Chapter}关)";
            if (unlocked)
                DrawStringShadow(new Vector2(tx, card.Position.Y + 23f), title, 12, new Color("#fef08a"), HorizontalAlignment.Left, tw);
            else
                DrawString(_font, new Vector2(tx, card.Position.Y + 23f), title, HorizontalAlignment.Left, tw, 12, new Color("#5c3317"));
            DrawString(_font, new Vector2(tx, card.Position.Y + 43f), $"出没：{entry.Habitat}", HorizontalAlignment.Left, tw, 10, unlocked ? new Color("#e7d5b4") : new Color("#785538"));
            DrawString(_font, new Vector2(tx, card.Position.Y + 61f), unlocked ? entry.DropHint : "击败首领或清空波次激活", HorizontalAlignment.Left, tw, 9, unlocked ? new Color("#f5ebd6") : new Color("#8c6b4a"));
            DrawString(_font, new Vector2(tx, card.Position.Y + 79f), unlocked ? "已激活：物攻+2 · 魔攻+2" : "未激活 (+2物攻 / +2魔攻)", HorizontalAlignment.Left, tw, 9, unlocked ? new Color("#4ade80") : new Color("#785538"));
        }
    }

    public override void _ExitTree()
    {
        try { _updateCts?.Cancel(); } catch { }
        _updater?.Dispose();
        foreach (var tex in _equippedSheetCache.Values) tex?.Dispose();
        _equippedSheetCache.Clear();
        _font?.Dispose();
        _font = null!;
        base._ExitTree();
    }
}
