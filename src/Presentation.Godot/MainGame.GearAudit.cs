using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using ShenbingLegend.Core.Simulation;

namespace ShenbingLegend.Presentation.Godot;

public partial class MainGame
{
    private bool _gearAuditMode = false;
    private bool _pass17PreviewMode = false;
    private bool _pass39VerifyMode = false;
    private bool _pass40MapVerifyMode = false;
    private bool _pass41VerifyMode = false;
    private bool _pass42VfxVerifyMode = false;
    private bool _pass43VerifyMode = false;
    private bool _pass44VerifyMode = false;
    private bool _pass45VerifyMode = false;
    private bool _pass47VerifyMode = false;
    private bool _pass48VerifyMode = false;
    private bool _pass49VerifyMode = false;
    private int _gearAuditTick = 0;
    private float _previewWorldZoom = 1f;
    private Vector2 _previewWorldFocus = new(520f, 540f);

    private void InitGearAuditIfEnabled()
    {
if (System.Environment.GetEnvironmentVariable("SHENBING_PASS49_VERIFY") == "1")
        {
            _gearAuditMode = true;
            _pass49VerifyMode = true;
            _gearAuditTick = 0;
        }
        else if (System.Environment.GetEnvironmentVariable("SHENBING_PASS48_VERIFY") == "1")
        {
            _gearAuditMode = true;
            _pass48VerifyMode = true;
            _gearAuditTick = 0;
        }
        else if (System.Environment.GetEnvironmentVariable("SHENBING_PASS47_VERIFY") == "1")
        {
            _gearAuditMode = true;
            _pass47VerifyMode = true;
            _gearAuditTick = 0;
        }
        else if (System.Environment.GetEnvironmentVariable("SHENBING_PASS45_VERIFY") == "1")
        {
            _gearAuditMode = true;
            _pass45VerifyMode = true;
            _gearAuditTick = 0;
        }
        else if (System.Environment.GetEnvironmentVariable("SHENBING_PASS44_VERIFY") == "1")
        {
            _gearAuditMode = true;
            _pass44VerifyMode = true;
            _gearAuditTick = 0;
        }
        else if (System.Environment.GetEnvironmentVariable("SHENBING_PASS43_VERIFY") == "1")
        {
            _gearAuditMode = true;
            _pass43VerifyMode = true;
            _gearAuditTick = 0;
        }
        else if (System.Environment.GetEnvironmentVariable("SHENBING_PASS42_VFX_VERIFY") == "1")
        {
            _gearAuditMode = true;
            _pass42VfxVerifyMode = true;
            _gearAuditTick = 0;
        }
        else if (System.Environment.GetEnvironmentVariable("SHENBING_PASS41_VERIFY") == "1")
        {
            _gearAuditMode = true;
            _pass41VerifyMode = true;
            _gearAuditTick = 0;
        }
        else if (System.Environment.GetEnvironmentVariable("SHENBING_PASS40_MAP_VERIFY") == "1")
        {
            _gearAuditMode = true;
            _pass40MapVerifyMode = true;
            _gearAuditTick = 0;
        }
        else if (System.Environment.GetEnvironmentVariable("SHENBING_PASS39_VERIFY") == "1")
        {
            _gearAuditMode = true;
            _pass39VerifyMode = true;
            _gearAuditTick = 0;
        }
        else if (System.Environment.GetEnvironmentVariable("SHENBING_FULL_GEAR_AUDIT") == "1")
        {
            _gearAuditMode = true;
            _gearAuditTick = 0;
        }
        else if (System.Environment.GetEnvironmentVariable("SHENBING_PASS17_PREVIEW") == "1")
        {
            _gearAuditMode = true;
            _pass17PreviewMode = true;
            _gearAuditTick = 0;
        }
    }

    private void RunPass17PreviewTick(string tempDir)
    {
        System.IO.Directory.CreateDirectory(tempDir);
        if (_gearAuditTick == 2)
        {
            // Redirect save manager to an isolated preview directory so we don't touch user saves
            string previewSaveDir = System.IO.Path.Combine(tempDir, "preview_saves");
            if (System.IO.Directory.Exists(previewSaveDir))
                System.IO.Directory.Delete(previewSaveDir, true);
            _saveManager = new SaveManager(previewSaveDir);

            // Populate several slots across 1..10 (including slot 10!) to demonstrate 10-slot Save Hall
            _selectedClass = PlayerClass.Swordsman;
            _selectedP2Class = PlayerClass.Mage;
            _coopMode = true;
            StartNewGame();
            _world.Players[0].Level = 12;
            _world.Players[1].Level = 12;
            _world.SharedGold = 15800;
            _world.CurrentChapter = 5;
            _saveManager.SaveAtomic(_world.ExportSaveData("standard"), 1);

            _world.Players[0].Level = 18;
            _world.SharedGold = 42600;
            _world.CurrentChapter = 9;
            _saveManager.SaveAtomic(_world.ExportSaveData("standard"), 2);

            _selectedClass = PlayerClass.Mage;
            _coopMode = false;
            StartNewGame();
            _world.Players[0].Level = 25;
            _world.SharedGold = 89400;
            _world.CurrentChapter = 11;
            _saveManager.SaveAtomic(_world.ExportSaveData("standard"), 6);

            _selectedClass = PlayerClass.Swordsman;
            _selectedP2Class = PlayerClass.Mage;
            _coopMode = true;
            StartNewGame();
            _world.Players[0].Level = 12;
            _world.Players[1].Level = 12;
            _world.SharedGold = 26500;
            _world.CurrentChapter = 7;
            _saveManager.SaveAtomic(_world.ExportSaveData("standard"), 10);

            _activeSaveSlot = 1;
            OpenSaveLoadModal(ScreenMode.Playing);
            _mousePos = new Vector2(20f, 20f);
            QueueRedraw();
        }
        else if (_gearAuditTick == 6)
        {
            GetViewport().GetTexture().GetImage().SavePng(tempDir + "/pass17_01_ten_save_slots.png");

            // Setup 2P Co-op Shared Bag (1P Swordsman Lv.12 + 2P Mage Lv.12) with rich mixed gear
            _selectedClass = PlayerClass.Swordsman;
            _selectedP2Class = PlayerClass.Mage;
            _coopMode = true;
            StartNewGame();
            _world.LoadChapter(1);
            var p1 = _world.Players[0];
            var p2 = _world.Players[1];
            p1.Level = 12;
            p2.Level = 12;
            _world.SharedGold = 26500;
            _world.SpiritEnergy = 480;
            _world.SharedInventory.Clear();

            var sw1 = EquipmentCatalog.CreateWeapon(WeaponCategory.Sword, Rarity.Legend, 6, _world.Rng); sw1.LevelReq = 8; sw1.EnhanceLevel = 5;
            var sh1 = EquipmentCatalog.CreateWeapon(WeaponCategory.Shield, Rarity.Epic, 5, _world.Rng); sh1.LevelReq = 8; sh1.EnhanceLevel = 3;
            var hvH = EquipmentCatalog.CreateArmor(EquipSlot.Helmet, ArmorClass.Heavy, Rarity.Epic, 5, _world.Rng, "sky_knight"); hvH.LevelReq = 8;
            var hvA = EquipmentCatalog.CreateArmor(EquipSlot.Armor, ArmorClass.Heavy, Rarity.Epic, 5, _world.Rng, "sky_knight"); hvA.LevelReq = 8;

            var mgStaff = EquipmentCatalog.CreateWeapon(WeaponCategory.Staff, Rarity.Legend, 6, _world.Rng); mgStaff.LevelReq = 8; mgStaff.EnhanceLevel = 6;
            var clH = EquipmentCatalog.CreateArmor(EquipSlot.Helmet, ArmorClass.Cloth, Rarity.Epic, 5, _world.Rng, "blazing_mage"); clH.LevelReq = 8;
            var clA = EquipmentCatalog.CreateArmor(EquipSlot.Armor, ArmorClass.Cloth, Rarity.Epic, 5, _world.Rng, "blazing_mage"); clA.LevelReq = 8;

            // 5 unequipped items inside the 6 unlocked slots (leaving Slot 6 empty + Slots 7..10 locked!)
            var db1 = EquipmentCatalog.CreateWeapon(WeaponCategory.DualBlades, Rarity.Epic, 5, _world.Rng); db1.LevelReq = 10; db1.EnhanceLevel = 4; db1.IsLocked = true;
            var banner = EquipmentCatalog.CreateWeapon(WeaponCategory.Banner, Rarity.Legend, 6, _world.Rng); banner.LevelReq = 8;
            var mgTome = EquipmentCatalog.CreateWeapon(WeaponCategory.Tome, Rarity.Epic, 5, _world.Rng); mgTome.LevelReq = 8;
            var mgScythe = EquipmentCatalog.CreateWeapon(WeaponCategory.Scythe, Rarity.Legend, 8, _world.Rng); mgScythe.LevelReq = 10;
            var ring = EquipmentCatalog.CreateAccessory(EquipSlot.Ring, Rarity.Epic, 5, _world.Rng); ring.LevelReq = 6;

            _world.SharedInventory.AddRange(new[] {
                sw1, sh1, hvH, hvA, mgStaff, clH, clA,
                db1, banner, mgTome, mgScythe, ring
            });

            // Equipped items move onto 1P & 2P paper-dolls and take ZERO bag slots!
            _world.EquipFromSharedBag(0, sw1.Uuid, EquipSlot.Weapon, false);
            _world.EquipFromSharedBag(0, sh1.Uuid, EquipSlot.Weapon, true);
            _world.EquipFromSharedBag(0, hvH.Uuid, EquipSlot.Helmet, false);
            _world.EquipFromSharedBag(0, hvA.Uuid, EquipSlot.Armor, false);

            _world.EquipFromSharedBag(1, mgStaff.Uuid, EquipSlot.Weapon, false);
            _world.EquipFromSharedBag(1, clH.Uuid, EquipSlot.Helmet, false);
            _world.EquipFromSharedBag(1, clA.Uuid, EquipSlot.Armor, false);

            _world.UnlockedBagSlots = SimulationWorld.InitialSharedBagSlots; // 144 unlocked (Pages 1..6), Pages 7..10 all 24 cells filled with locks!
            _mode = ScreenMode.BagModal;
            _bagTab = 0;
            _bagPage = 0; // Page 1: unlocked 6x4 full grid + 1..10 pagination bar
            _bagViewPlayer = 0;
            _bagSwitchPulseTicks = 0;
            _bagSelectedIdx = 0;
            _hoverItem = null;
            _mousePos = new Vector2(20f, 20f);
            _petAcquireBannerTicks = 0;
            QueueRedraw();
        }
        else if (_gearAuditTick == 10)
        {
            GetViewport().GetTexture().GetImage().SavePng(tempDir + "/pass17_02_bag_1p_swordsman.png");

            // Switch to 2P Mage via SwitchBagViewPlayer(1) to verify upper-left 2P Portrait Tab active state + dynamic veil refresh!
            SwitchBagViewPlayer(1);
            _bagSwitchPulseTicks = 0;
            QueueRedraw();
        }
        else if (_gearAuditTick == 14)
        {
            GetViewport().GetTexture().GetImage().SavePng(tempDir + "/pass26_02b_bag_2p_mage_tab.png");

            // Switch to Page 7 (index 6) to inspect all 36 locked cells!
            _bagPage = 6;
            QueueRedraw();
        }
        else if (_gearAuditTick == 18)
        {
            GetViewport().GetTexture().GetImage().SavePng(tempDir + "/pass17_03_bag_2p_mage.png");

            // Click Locked Cell on Page 7 -> show Gold Unlock Confirmation Modal with "确认解锁" button!
            _bagUnlockClickedSlot = SimulationWorld.InitialSharedBagSlots;
            _bagUnlockConfirmOpen = true;
            QueueRedraw();
        }
        else if (_gearAuditTick == 22)
        {
            GetViewport().GetTexture().GetImage().SavePng(tempDir + "/pass20_04_bag_unlock_modal.png");
            // Also add 2 white Common items & open "一键出售" Rarity Batch-Sell modal for verification!
            var wCommon1 = EquipmentCatalog.CreateWeapon(WeaponCategory.Sword, Rarity.Common, 1, _world.Rng);
            var wCommon2 = EquipmentCatalog.CreateArmor(EquipSlot.Boots, ArmorClass.Light, Rarity.Common, 1, _world.Rng);
            _world.SharedInventory.Add(wCommon1);
            _world.SharedInventory.Add(wCommon2);
            _bagUnlockConfirmOpen = false;
            _bagPage = 0;
            _sellSelectedRarities.Clear();
            _sellSelectedRarities.Add(Rarity.Common);
            _sellSelectedRarities.Add(Rarity.Uncommon);
            _pendingSellMode = 2;
            QueueRedraw();
        }
        else if (_gearAuditTick == 26)
        {
            GetViewport().GetTexture().GetImage().SavePng(tempDir + "/pass24_05_one_click_sell_modal.png");

            // Pass 28 Scene 1: Clean Bag 1P View showing classic 1P/2P portrait side-tabs + clickable [C] Loadout I/II pill
            _pendingSellMode = 0;
            _bagViewPlayer = 0;
            _bagPage = 0;
            QueueRedraw();
        }
        else if (_gearAuditTick == 30)
        {
            GetViewport().GetTexture().GetImage().SavePng(tempDir + "/pass28_02_bag_1p_loadout_pill.png");

            // Pass 28 Scene 2: Forge Modal showing 7-slot 1P/2P owner & lock badges + quick Reset button + +12%/crystal rate
            _world.LowCrystals = 28;
            _world.MidCrystals = 18;
            _world.HighCrystals = 12;
            _world.LuckyGems = 4;
            _mode = ScreenMode.ForgeModal;
            _forgeTab = 0;
            _forgeCrystalCount = 2;
            QueueRedraw();
        }
        else if (_gearAuditTick == 34)
        {
            GetViewport().GetTexture().GetImage().SavePng(tempDir + "/pass28_03_forge_modal.png");

            // Pass 28 Scene 3: Shop Altar (God Weapon Tab 2) showing owned/infuse badge + fitted infoPlaque
            _world.HighestUnlockedChapter = 11;
            _world.SharedGold = 98500;
            _world.SpiritEnergy = 2400;
            _mode = ScreenMode.ShopModal;
            _shopTab = 2;
            QueueRedraw();
        }
        else if (_gearAuditTick == 38)
        {
            GetViewport().GetTexture().GetImage().SavePng(tempDir + "/pass28_04_shop_altar.png");

            // Pass 28 Scene 4: World Map Modal showing elevated y=16 top bar clearing Ch.8 & Ch.11 + Nightmare ★/☆ badges
            for (int c = 1; c <= 12; c++) { _world.ClearedChapters.Add(c); _world.TryUnlockCodexForChapter(c); }
            _world.NightmareClearedChapters.Add(1);
            _world.NightmareClearedChapters.Add(2);
            _world.NightmareClearedChapters.Add(4);
            _world.NightmareMode = true;
            _mode = ScreenMode.WorldMapModal;
            QueueRedraw();
        }
        else if (_gearAuditTick == 42)
        {
            GetViewport().GetTexture().GetImage().SavePng(tempDir + "/pass28_05_world_map_nightmare.png");

            // Pass 28 Scene 5: 2P Co-op Combat in Ch.6 Boss Wave (腹地红眼蛇) showing aligned 2P & Boss HUD troughs + PoisonCloud grace telegraph
            _world.NightmareMode = false;
            _world.TryUnlockSharedSpirit("purple_moon", emitBanner: false);
            _world.TryUnlockSharedSpirit("stone_golem", emitBanner: false);
            _world.DeploySharedSpirit(0, _world.SharedOwnedSpirits[0].Id);
            _world.DeploySharedSpirit(1, _world.SharedOwnedSpirits[1].Id);
            _world.LoadChapter(6);
            var p1 = _world.Players[0];
            var p2 = _world.Players[1];
            while (_world.CurrentWave < _world.TotalWaves)
            {
                _world.Enemies.Clear();
                float trigX = _world.GetWaveAdvanceTriggerX(_world.CurrentWave) + 40f;
                p1.Pos = new Vec2(trigX, SimulationWorld.GroundY - p1.Height);
                _world.StepTick(default, default);
            }
            var boss = _world.Enemies.FirstOrDefault(e => e.IsBoss);
            if (boss != null)
            {
                p1.Pos = new Vec2(boss.Pos.X - 150f, SimulationWorld.GroundY - p1.Height);
                p2.Pos = new Vec2(boss.Pos.X - 230f, SimulationWorld.GroundY - p2.Height);
                p1.Facing = 1;
                p2.Facing = 1;
                boss.Hp = boss.MaxHp * 0.74f;
                _camX = Math.Clamp(boss.Pos.X - 720f, 0f, Math.Max(0f, _world.WorldWidth - 1280f));
                _world.SyncCameraX(_camX);
                _world.PoisonClouds.Clear();
                _world.PoisonClouds.Add(new PoisonCloudHazard
                {
                    X = boss.Pos.X - 75f, Y = SimulationWorld.GroundY - 26f,
                    Radius = 76f, TicksLeft = 210, ActivationGraceTicks = 12, Damage = 35f
                });
            }
            _mode = ScreenMode.Playing;
            _settingsMenuOpen = false;
            QueueRedraw();
        }
        else if (_gearAuditTick == 46)
        {
            GetViewport().GetTexture().GetImage().SavePng(tempDir + "/pass28_01_combat_boss_hud.png");

            // Pass 28 Scene 6: Cleaned SettingsPanel (0 magenta fringe!) with centered parchment buttons
            _settingsMenuOpen = true;
            _world.IsPaused = true;
            QueueRedraw();
        }
        else if (_gearAuditTick == 50)
        {
            GetViewport().GetTexture().GetImage().SavePng(tempDir + "/pass28_06_settings_panel.png");

            // Verify: capturing a Boss pet keeps ActiveSpirit == null (stored in Pet Bag), and opening Pet Bag in combat shows manual "出战" button!
            _settingsMenuOpen = false;
            _world.RecallActiveSpirit(0);
            _world.RecallActiveSpirit(1);
            _world.SharedOwnedSpirits.Clear();
            _world.TryUnlockSharedSpirit("purple_moon", emitBanner: true);
            OpenPetModal(ScreenMode.Playing, 0);
            _petSelectedIdx = 0;
            QueueRedraw();
        }
        else if (_gearAuditTick == 54)
        {
            GetViewport().GetTexture().GetImage().SavePng(tempDir + "/pass28_07_combat_pet_bag_manual_deploy.png");

            // Scene A: 2P Co-op Combat showing Separated 3-Bar Bottom HUD with default hotkeys
            _mode = ScreenMode.Playing;
            _world.IsPaused = false;
            _input.ResetDefaults();
            if (_world.Players.Count >= 2)
            {
                _world.Players[0].Pos = new Vec2(_camX + 460f, SimulationWorld.GroundY - _world.Players[0].Height);
                _world.Players[1].Pos = new Vec2(_camX + 340f, SimulationWorld.GroundY - _world.Players[1].Height);
            }
            QueueRedraw();
        }
        else if (_gearAuditTick == 58)
        {
            GetViewport().GetTexture().GetImage().SavePng(tempDir + "/pass29_01_three_bar_hud_2p_default.png");

            // Scene B: Rebind 1P & 2P skill/item keys dynamically -> verify bottom-right keycaps update in real time!
            _input.SetKey("p1_sk1", Key.U);
            _input.SetKey("p1_sk2", Key.I);
            _input.SetKey("p1_sk3", Key.H);
            _input.SetKey("p1_sk4", Key.Space);
            _input.SetKey("p1_pot_hp", Key.Z);
            _input.SetKey("p1_pot_mp", Key.X);
            _input.SetKey("p2_sk1", Key.Key7);
            _input.SetKey("p2_sk2", Key.Key8);
            _input.SetKey("p2_sk3", Key.Key9);
            _input.SetKey("p2_sk4", Key.Key0);
            QueueRedraw();
        }
        else if (_gearAuditTick == 62)
        {
            GetViewport().GetTexture().GetImage().SavePng(tempDir + "/pass29_02_three_bar_hud_custom_keys.png");

            // Scene C: 1P Single-Player Combat showing Left 1P Skill Bar + Center 2-Slot Item Bar
            _input.ResetDefaults();
            _selectedClass = PlayerClass.Swordsman;
            _coopMode = false;
            StartNewGame();
            _world.LoadChapter(2);
            _mode = ScreenMode.Playing;
            QueueRedraw();
        }
        else if (_gearAuditTick == 66)
        {
            GetViewport().GetTexture().GetImage().SavePng(tempDir + "/pass29_03_three_bar_hud_1p_mode.png");

            // Pass 30 Scene 1: 2P Co-op Combat showing Compact Unified Stacked 4x2 HUD (Skills Top, 4-Slot Item Belt Bottom, 1P Left / 2P Right)
            _selectedClass = PlayerClass.Swordsman;
            _selectedP2Class = PlayerClass.Mage;
            _coopMode = true;
            StartNewGame();
            _world.LoadChapter(6);
            var p1 = _world.Players[0];
            var p2 = _world.Players[1];
            p1.Level = 15; p2.Level = 15;
            while (_world.CurrentWave < _world.TotalWaves)
            {
                _world.Enemies.Clear();
                float trigX = _world.GetWaveAdvanceTriggerX(_world.CurrentWave) + 40f;
                p1.Pos = new Vec2(trigX, SimulationWorld.GroundY - p1.Height);
                _world.StepTick(default, default);
            }
            var boss = _world.Enemies.FirstOrDefault(e => e.IsBoss);
            if (boss != null)
            {
                p1.Pos = new Vec2(boss.Pos.X - 160f, SimulationWorld.GroundY - p1.Height);
                p2.Pos = new Vec2(boss.Pos.X - 280f, SimulationWorld.GroundY - p2.Height);
                _camX = Math.Clamp(boss.Pos.X - 720f, 0f, Math.Max(0f, _world.WorldWidth - 1280f));
                _world.SyncCameraX(_camX);
            }
            _world.SharedPotionBag.Clear();
            _world.AddSharedPotion("hp_1", 10);
            _world.AddSharedPotion("mp_1", 10);
            _world.AddSharedPotion("hp_2", 8);
            _world.AddSharedPotion("mp_2", 8);
            _world.AddSharedPotion("hp_3", 6);
            _world.AddSharedPotion("mp_3", 5);
            _world.AddSharedPotion("hp_4", 4);
            _world.AddSharedPotion("mp_4", 3);
            _world.AssignPotionToPlayerBelt(0, "hp_1", 5);
            _world.AssignPotionToPlayerBelt(0, "mp_1", 4);
            _world.AssignPotionToPlayerBelt(0, "hp_2", 3);
            _world.AssignPotionToPlayerBelt(0, "mp_2", 3); // 1P belt is now 4/4 FULL!
            _world.AssignPotionToPlayerBelt(1, "hp_2", 3);
            _world.AssignPotionToPlayerBelt(1, "mp_3", 3);
            _mode = ScreenMode.Playing;
            QueueRedraw();
        }
        else if (_gearAuditTick == 70)
        {
            GetViewport().GetTexture().GetImage().SavePng(tempDir + "/pass30_01_compact_stacked_hud_2p.png");

            // Pass 30 Scene 2: Bag Modal -> Dedicated "药水" Tab + Right-Click Context Menu ("设为 1P 物品栏 / 设为 2P 物品栏 / 出售药水")
            _mode = ScreenMode.BagModal;
            _bagTab = 2;
            _bagSelectedPotionId = "hp_3"; // 高级生命药水
            _potionCtxId = "hp_3";
            _potionCtxPos = new Vector2(886f, 232f);
            QueueRedraw();
        }
        else if (_gearAuditTick == 74)
        {
            GetViewport().GetTexture().GetImage().SavePng(tempDir + "/pass30_02_bag_potion_tab_and_ctx_menu.png");

            // Pass 30 Scene 3: Step 1 Popup -> Quantity Selection Modal (选择放入 1P 物品栏数量)
            OpenPotionQuantityModal("hp_3", targetPlayer: 0, targetSlot: -1, sellMode: false);
            QueueRedraw();
        }
        else if (_gearAuditTick == 78)
        {
            GetViewport().GetTexture().GetImage().SavePng(tempDir + "/pass30_03_potion_quantity_modal.png");

            // Pass 30 Scene 4: Step 2 Popup -> 1P Belt Full (4/4) -> Last-Slot Replacement Confirmation Prompt!
            CommitPotionQuantityModal();
            QueueRedraw();
        }
        else if (_gearAuditTick == 82)
        {
            GetViewport().GetTexture().GetImage().SavePng(tempDir + "/pass30_04_potion_full_replace_last_modal.png");

            // Pass 30 Scene 5: Keybind Modal showing customizable 物品栏 1 ~ 物品栏 4 hotkeys
            ResetPotionTransientState();
            OpenKeybindModal(ScreenMode.Playing);
            _keybindTab = 0;
            QueueRedraw();
        }
        else if (_gearAuditTick == 86)
        {
            GetViewport().GetTexture().GetImage().SavePng(tempDir + "/pass30_05_keybind_modal_4_item_slots.png");

            // Pass 31 Scene 1: Editable Quantity Modal defaulting to 1 bottle (no half/all buttons)
            _mode = ScreenMode.BagModal;
            _bagTab = 2;
            OpenPotionQuantityModal("hp_3", targetPlayer: 0, targetSlot: -1, sellMode: false);
            QueueRedraw();
        }
        else if (_gearAuditTick == 90)
        {
            GetViewport().GetTexture().GetImage().SavePng(tempDir + "/pass31_01_qty_editable_default_1.png");

            // Pass 31 Scene 2: Dragging a potion over a NON-item-belt area (e.g. Paper-Doll gear area) -> invalid red guard!
            ResetPotionTransientState();
            _dragPotionId = "hp_3";
            _dragPotionFromBeltPlayer = -1;
            _mousePos = new Vector2(400f, 320f); // Over paper-doll character / non-item-belt!
            QueueRedraw();
        }
        else if (_gearAuditTick == 94)
        {
            GetViewport().GetTexture().GetImage().SavePng(tempDir + "/pass31_02_drag_invalid_non_belt_guard.png");

            // Pass 31 Scene 3: Bag Equipment Tab hovering a 2H Dual-Blades weapon while 1P wears 1H Sword + Shield -> full per-stat parenthetical deltas!
            ResetPotionTransientState();
            _bagTab = 0;
            _bagViewPlayer = 0;
            var swEq = EquipmentCatalog.CreateWeapon(WeaponCategory.Sword, Rarity.Rare, 5, _world.Rng); swEq.LevelReq = 8; swEq.EnhanceLevel = 3;
            var shEq = EquipmentCatalog.CreateWeapon(WeaponCategory.Shield, Rarity.Epic, 5, _world.Rng); shEq.LevelReq = 8; shEq.EnhanceLevel = 2;
            var dbHov = EquipmentCatalog.CreateWeapon(WeaponCategory.DualBlades, Rarity.Legend, 7, _world.Rng); dbHov.LevelReq = 12; dbHov.EnhanceLevel = 4; dbHov.LifeSteal = 0.05f; dbHov.MoveSpeedBonus = 0.06f;
            _world.SharedInventory.Clear();
            _world.SharedInventory.AddRange(new[] { swEq, shEq, dbHov });
            _world.EquipFromSharedBag(0, swEq.Uuid, EquipSlot.Weapon, false);
            _world.EquipFromSharedBag(0, shEq.Uuid, EquipSlot.Weapon, true);
            _mousePos = BagToScreen(GetBagCellRect(0).GetCenter());
            UpdateHoverItem();
            QueueRedraw();
        }
        else if (_gearAuditTick == 98)
        {
            GetViewport().GetTexture().GetImage().SavePng(tempDir + "/pass31_03_equip_tooltip_paren_compare.png");

            // ─── Pass 32 Scene 1: 2P Co-op Bag on 药水 Tab (6x6 Uniform Grid Table + Full 14-Stat Character Panel + Real Unobstructed Bottom HUD Docks + Lightweight Potion Tooltip) ───
            string outDir = "/working_dir/c_5237a371ff0dc7b4/artifacts/file_generation/ttl=63d/output";
            System.IO.Directory.CreateDirectory(outDir);

            ResetPotionTransientState();
            var p0 = _world.Players[0];
            var helm = EquipmentCatalog.CreateArmor(EquipSlot.Helmet, ArmorClass.Heavy, Rarity.Rare, 5, _world.Rng, "sky_knight"); helm.LevelReq = 5;
            var arm  = EquipmentCatalog.CreateArmor(EquipSlot.Armor,  ArmorClass.Heavy, Rarity.Rare, 5, _world.Rng, "sky_knight"); arm.LevelReq = 5;
            var boot = EquipmentCatalog.CreateArmor(EquipSlot.Boots,  ArmorClass.Heavy, Rarity.Rare, 5, _world.Rng, "sky_knight"); boot.LevelReq = 5;
            var neck = EquipmentCatalog.CreateAccessory(EquipSlot.Necklace, Rarity.Epic, 6, _world.Rng); neck.LevelReq = 5;
            var tali = EquipmentCatalog.CreateAccessory(EquipSlot.Talisman, Rarity.Epic, 6, _world.Rng); tali.LevelReq = 5;
            _world.SharedInventory.AddRange(new[] { helm, arm, boot, neck, tali });
            _world.EquipFromSharedBag(0, helm.Uuid, EquipSlot.Helmet, false);
            _world.EquipFromSharedBag(0, arm.Uuid,  EquipSlot.Armor,  false);
            _world.EquipFromSharedBag(0, boot.Uuid, EquipSlot.Boots,  false);
            _world.EquipFromSharedBag(0, neck.Uuid, EquipSlot.Necklace, false);
            _world.EquipFromSharedBag(0, tali.Uuid, EquipSlot.Talisman, false);
            _world.RecalcAllPlayerVitals();
            p0.Hp = p0.MaxHp * 0.86f;
            p0.Mp = p0.MaxMp * 0.78f;

            // Populate 6 owned potion types in SharedPotionBag (cells 0..5 occupied, cells 6..35 clean empty 6x6 squares!)
            _world.SharedPotionBag.Clear();
            _world.AddSharedPotion("hp_1", 5);
            _world.AddSharedPotion("hp_2", 3);
            _world.AddSharedPotion("hp_3", 6);
            _world.AddSharedPotion("hp_4", 2);
            _world.AddSharedPotion("mp_2", 4);
            _world.AddSharedPotion("mp_3", 5);

            // Leave 1P slot 3 empty so Scene 2 shows dragging directly into real bottom HUD 1P slot 3!
            p0.ItemBelt[0] = new PotionBeltSlot { PotionId = "hp_1", Count = 4 };
            p0.ItemBelt[1] = new PotionBeltSlot { PotionId = "mp_2", Count = 3 };
            p0.ItemBelt[2] = new PotionBeltSlot();
            p0.ItemBelt[3] = new PotionBeltSlot();
            if (_world.Players.Count > 1)
            {
                _world.Players[1].ItemBelt[0] = new PotionBeltSlot { PotionId = "mp_3", Count = 4 };
                _world.Players[1].ItemBelt[1] = new PotionBeltSlot { PotionId = "hp_2", Count = 2 };
            }

            _mode = ScreenMode.BagModal;
            _bagViewPlayer = 0;
            _bagTab = 2;
            _bagPotionPage = 0;
            _bagSelectedPotionId = "hp_3";
            _mousePos = BagToScreen(GetBagCellRect(2).GetCenter()); // Hovering hp_3 in 6x6 grid cell 2
            UpdateHoverItem();
            QueueRedraw();
        }
        else if (_gearAuditTick == 102)
        {
            string outDir = "/working_dir/c_5237a371ff0dc7b4/artifacts/file_generation/ttl=63d/output";
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass32_01_bag_char_stats_and_6x6_potion_grid.png");

            // ─── Pass 32 Scene 2: Direct Drag from Bag 6x6 Grid Down onto REAL Bottom-Left 1P HUD Item Belt Slot 3 ───
            _dragPotionId = "hp_3";
            _dragPotionFromBeltPlayer = -1;
            _mousePos = GetHudDualItemSlotRect(0, 2).GetCenter(); // Directly over real 1P bottom HUD Item Belt Slot 3!
            UpdateHoverItem();
            QueueRedraw();
        }
        else if (_gearAuditTick == 106)
        {
            string outDir = "/working_dir/c_5237a371ff0dc7b4/artifacts/file_generation/ttl=63d/output";
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass32_02_direct_drag_to_real_hud_belt.png");

            // ─── Pass 32 Scene 3: Sleek Compact Lightweight Equipment Hover Popup (276px, thin hairline border, per-stat parenthetical comparison) ───
            ResetPotionTransientState();
            _bagTab = 0;
            _bagViewPlayer = 0;
            _mousePos = BagToScreen(GetBagCellRect(0).GetCenter()); // Hovering 2H DualBlades in cell 0
            UpdateHoverItem();
            QueueRedraw();
        }
        else if (_gearAuditTick == 110)
        {
            string outDir = "/working_dir/c_5237a371ff0dc7b4/artifacts/file_generation/ttl=63d/output";
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass32_03_sleek_compact_equip_tooltip.png");

            // ─── Pass 32 Scene 4: 2P Mage Full 14-Attribute Character Panel + Stat Breakdown Hover Popup ───
            if (_world.Players.Count > 1)
            {
                var p1 = _world.Players[1];
                var sc = EquipmentCatalog.CreateWeapon(WeaponCategory.Scythe, Rarity.Legend, 7, _world.Rng); sc.LevelReq = 8; sc.EnhanceLevel = 5; sc.LifeSteal = 0.06f;
                var mh = EquipmentCatalog.CreateArmor(EquipSlot.Helmet, ArmorClass.Cloth, Rarity.Epic, 5, _world.Rng, "blazing_mage"); mh.LevelReq = 5;
                var ma = EquipmentCatalog.CreateArmor(EquipSlot.Armor,  ArmorClass.Cloth, Rarity.Epic, 5, _world.Rng, "blazing_mage"); ma.LevelReq = 5;
                var mc = EquipmentCatalog.CreateArmor(EquipSlot.Cape,   ArmorClass.Cloth, Rarity.Epic, 5, _world.Rng, "blazing_mage"); mc.LevelReq = 5;
                var mb = EquipmentCatalog.CreateArmor(EquipSlot.Boots,  ArmorClass.Cloth, Rarity.Epic, 5, _world.Rng, "blazing_mage"); mb.LevelReq = 5;
                _world.SharedInventory.AddRange(new[] { sc, mh, ma, mc, mb });
                _world.EquipFromSharedBag(1, sc.Uuid, EquipSlot.Weapon, false);
                _world.EquipFromSharedBag(1, mh.Uuid, EquipSlot.Helmet, false);
                _world.EquipFromSharedBag(1, ma.Uuid, EquipSlot.Armor,  false);
                _world.EquipFromSharedBag(1, mc.Uuid, EquipSlot.Cape,   false);
                _world.EquipFromSharedBag(1, mb.Uuid, EquipSlot.Boots,  false);
                _world.RecalcAllPlayerVitals();
                p1.Hp = p1.MaxHp;
                p1.Mp = p1.MaxMp * 0.90f;
                _bagViewPlayer = 1;
            }
            _bagTab = 2;
            _mousePos = GetBagStatScreenCellRect(6).GetCenter(); // Hovering 穿透 (Penetration) cell in Left-Page Character Attribute Panel!
            UpdateHoverItem();
            QueueRedraw();
        }
        else if (_gearAuditTick == 114)
        {
            string outDir = "/working_dir/c_5237a371ff0dc7b4/artifacts/file_generation/ttl=63d/output";
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass32_04_mage_stats_and_stat_breakdown.png");

            // ─── Pass 33 Scene 1: All 6 Categories (19 Hand-Painted Potions) in Bag 6x6 Grid + Live Buffed Character Stats Panel + Revive Tooltip ───
            ResetPotionTransientState();
            _world.SharedPotionBag.Clear();
            for (int i = 0; i < PotionCatalog.All.Length; i++)
                _world.AddSharedPotion(PotionCatalog.All[i].Id, 3 + (i % 5));

            var p0 = _world.Players[0];
            p0.BuffPowerPct = 0.25f; p0.BuffPowerTier = 2; p0.BuffPowerTicks = 1560; // 26s
            p0.BuffVampPct  = 0.13f; p0.BuffVampTier  = 2; p0.BuffVampTicks  = 1440; // 24s
            p0.BuffSpeedPct = 0.25f; p0.BuffSpeedTier = 2; p0.BuffSpeedTicks = 1680; // 28s
            p0.CachedStatsTick = -1;
            _world.RecalcAllPlayerVitals();
            p0.ItemBelt[0] = new PotionBeltSlot { PotionId = "hp_3",  Count = 5 };
            p0.ItemBelt[1] = new PotionBeltSlot { PotionId = "rev_2", Count = 2 };
            p0.ItemBelt[2] = new PotionBeltSlot { PotionId = "atk_2", Count = 3 };
            p0.ItemBelt[3] = new PotionBeltSlot { PotionId = "vamp_2",Count = 3 };
            if (_world.Players.Count > 1)
            {
                var p1 = _world.Players[1];
                p1.ItemBelt[0] = new PotionBeltSlot { PotionId = "mp_3",  Count = 5 };
                p1.ItemBelt[1] = new PotionBeltSlot { PotionId = "rev_1", Count = 2 };
                p1.ItemBelt[2] = new PotionBeltSlot { PotionId = "spd_2", Count = 3 };
                p1.ItemBelt[3] = new PotionBeltSlot { PotionId = "atk_2", Count = 2 };
            }

            _mode = ScreenMode.BagModal;
            _bagViewPlayer = 0;
            _bagTab = 2;
            _bagPotionPage = 0;
            _bagSelectedPotionId = "rev_2";
            _mousePos = BagToScreen(GetBagCellRect(9).GetCenter()); // Cell 9 = rev_2 (高级复活药水)
            UpdateHoverItem();
            QueueRedraw();
        }
        else if (_gearAuditTick == 118)
        {
            string outDir = "/working_dir/c_5237a371ff0dc7b4/artifacts/file_generation/ttl=63d/output";
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass33_01_all_6_potion_categories_6x6_grid.png");

            // ─── Pass 33 Scene 2: Shop Modal Dedicated「药水秘药」Tab Showing Pure-Gold & Character LevelReq Gating (Lv.15 Buyer) ───
            _world.SharedGold = 3200;
            _world.Players[0].Level = 15;
            OpenShopModal(ScreenMode.Playing);
            _shopBuyerPlayer = 0;
            _shopTab = 3; // 药水秘药
            _shopClassFilter = 0;
            _shopPage = 1; // Page 2/4: mp_3(Lv.15 unlocked), mp_4(Lv.22 locked), rev_1(Lv.8 unlocked), rev_2(Lv.18 locked), atk_1(Lv.5 unlocked), atk_2(Lv.14 unlocked)!
            _mousePos = GetShopCardRect(3).GetCenter(); // Hovering rev_2 (Lv.18 locked)
            QueueRedraw();
        }
        else if (_gearAuditTick == 122)
        {
            string outDir = "/working_dir/c_5237a371ff0dc7b4/artifacts/file_generation/ttl=63d/output";
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass33_02_shop_level_gated_pure_gold_potions.png");
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass38_03_audit_verified_shop_potion_tooltip.png");

            // ─── Pass 33 Scene 3: Live In-World Subtle 30s Body Auras (1P Running w/ 神力+疾风 Wind Streamers, 2P Casting w/ 嗜血 Soft Crimson Mist, Clean HUD w/o 命x3) ───
            _mode = ScreenMode.Playing;
            _world.IsPaused = false;
            _settingsMenuOpen = false;
            _onboardingHintDismissed = true;
            _toastTicks = 0;
            _world.SetInfiniteHeroRevive(false); // Authentic 2011 rule: NO 命x3 pill!

            var p0 = _world.Players[0];
            p0.Pos = new Vec2(430f, SimulationWorld.GroundY - p0.Height);
            p0.Facing = 1;
            p0.Vel = new Vec2(3.8f, 0f);
            p0.State = HfState.Run;
            p0.OnGround = true;
            p0.ClearTemporaryPotionBuffs();
            p0.BuffPowerPct = 0.25f; p0.BuffPowerTier = 2; p0.BuffPowerTicks = 1620;
            p0.BuffSpeedPct = 0.25f; p0.BuffSpeedTier = 2; p0.BuffSpeedTicks = 1500;
            p0.PotionDrinkAuraTicks = 0;

            if (_world.Players.Count > 1)
            {
                var p1 = _world.Players[1];
                p1.Pos = new Vec2(610f, SimulationWorld.GroundY - p1.Height);
                p1.Facing = -1;
                p1.Vel = new Vec2(0f, 0f);
                p1.OnGround = true;
                p1.ClearTemporaryPotionBuffs();
                p1.BuffVampPct = 0.18f; p1.BuffVampTier = 3; p1.BuffVampTicks = 1710;
                p1.BuffVampPulseTicks = 11; // Subtle chest heal glint active!
            }
            _camX = 0f;
            _world.SyncCameraX(0f);
            _mousePos = new Vector2(640f, 360f);
            QueueRedraw();
        }
        else if (_gearAuditTick == 126)
        {
            string outDir = "/working_dir/c_5237a371ff0dc7b4/artifacts/file_generation/ttl=63d/output";
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass33_03_subtle_body_auras_live_hud.png");

            // ─── Pass 33 Scene 4: 1P with ALL THREE 30s Potion Buffs Active Simultaneously (神力 + 嗜血 + 疾风) — Clean Spatial Separation! ───
            var p0 = _world.Players[0];
            p0.Pos = new Vec2(470f, SimulationWorld.GroundY - p0.Height);
            p0.Facing = 1;
            p0.Vel = new Vec2(4.1f, 0f);
            p0.OnGround = true;
            p0.BuffPowerPct = 0.35f; p0.BuffPowerTier = 3; p0.BuffPowerTicks = 1740;
            p0.BuffVampPct  = 0.18f; p0.BuffVampTier  = 3; p0.BuffVampTicks  = 1680;
            p0.BuffVampPulseTicks = 10;
            p0.BuffSpeedPct = 0.35f; p0.BuffSpeedTier = 3; p0.BuffSpeedTicks = 1620;
            QueueRedraw();
        }
        else if (_gearAuditTick == 130)
        {
            string outDir = "/working_dir/c_5237a371ff0dc7b4/artifacts/file_generation/ttl=63d/output";
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass33_04_triple_buff_coexistence_clean_vfx.png");

            // Prepare clean 2.50x close-up stage on 元素城堡 with 2P Mage (left) & 1P Swordsman (right)
            _world.LoadChapter(11);
            _world.SetInfiniteHeroRevive(false);
            _mode = ScreenMode.Playing;
            _world.IsPaused = false;
            _settingsMenuOpen = false;
            _onboardingHintDismissed = true;
            _toastTicks = 0;
            _floats.Clear();
            _world.VisualEvents.Clear();
            _world.Enemies.Clear(); // Keep close-up stage super clean for inspecting hero effects!

            var p0 = _world.Players[0];
            p0.Level = 22;
            p0.Pos = new Vec2(548f, SimulationWorld.GroundY - p0.Height);
            p0.Facing = 1;
            p0.Vel = new Vec2(0f, 0f);
            p0.State = HfState.Idle;
            p0.OnGround = true;
            p0.ClearTemporaryPotionBuffs();
            p0.BuffPowerPct = 0.35f; p0.BuffPowerTier = 3; p0.BuffPowerTicks = 1800; // State A: ONLY 神力药水 (身上淡淡红光)

            if (_world.Players.Count > 1)
            {
                var p1 = _world.Players[1];
                p1.Level = 22;
                p1.Pos = new Vec2(432f, SimulationWorld.GroundY - p1.Height);
                p1.Facing = 1;
                p1.Vel = new Vec2(0f, 0f);
                p1.State = HfState.Idle;
                p1.OnGround = true;
                p1.ClearTemporaryPotionBuffs();
                p1.BuffPowerPct = 0.35f; p1.BuffPowerTier = 3; p1.BuffPowerTicks = 1800;
            }
            _previewWorldZoom = 2.55f;
            _previewWorldFocus = new Vector2(494f, SimulationWorld.GroundY - 30f);
            _mousePos = new Vector2(640f, 16f);
            QueueRedraw();
        }
        else if (_gearAuditTick == 134)
        {
            GetViewport().GetTexture().GetImage().SavePng(tempDir + "/state_a_only_power_red_body.png");

            // State B: ONLY 嗜血药水 (眼睛泛红光)
            foreach (var pl in _world.Players)
            {
                pl.ClearTemporaryPotionBuffs();
                pl.BuffVampPct = 0.18f; pl.BuffVampTier = 3; pl.BuffVampTicks = 1800;
                pl.BuffVampPulseTicks = 10;
            }
            QueueRedraw();
        }
        else if (_gearAuditTick == 138)
        {
            GetViewport().GetTexture().GetImage().SavePng(tempDir + "/state_b_only_vamp_red_eyes.png");

            // State C: ONLY 疾风药水 (脚底有个风团)
            foreach (var pl in _world.Players)
            {
                pl.ClearTemporaryPotionBuffs();
                pl.BuffSpeedPct = 0.35f; pl.BuffSpeedTier = 3; pl.BuffSpeedTicks = 1800;
            }
            QueueRedraw();
        }
        else if (_gearAuditTick == 142)
        {
            GetViewport().GetTexture().GetImage().SavePng(tempDir + "/state_c_only_speed_foot_wind.png");

            // State D: ALL THREE Active Simultaneously (神力身上淡红光 + 嗜血眼睛泛红光 + 疾风脚底风团)
            var p0 = _world.Players[0];
            p0.ClearTemporaryPotionBuffs();
            p0.State = HfState.Run;
            p0.Vel = new Vec2(3.8f, 0f);
            p0.BuffPowerPct = 0.35f; p0.BuffPowerTier = 3; p0.BuffPowerTicks = 1760;
            p0.BuffVampPct  = 0.18f; p0.BuffVampTier  = 3; p0.BuffVampTicks  = 1740;
            p0.BuffVampPulseTicks = 12;
            p0.BuffSpeedPct = 0.35f; p0.BuffSpeedTier = 3; p0.BuffSpeedTicks = 1720;
            p0.ItemBelt[0] = new PotionBeltSlot { PotionId = "hp_4",   Count = 5 };
            p0.ItemBelt[1] = new PotionBeltSlot { PotionId = "atk_3",  Count = 3 };
            p0.ItemBelt[2] = new PotionBeltSlot { PotionId = "vamp_3", Count = 3 };
            p0.ItemBelt[3] = new PotionBeltSlot { PotionId = "spd_3",  Count = 3 };
            p0.PotionPowerCdTicks = 840; p0.PotionVampCdTicks = 810; p0.PotionSpeedCdTicks = 780;

            if (_world.Players.Count > 1)
            {
                var p1 = _world.Players[1];
                p1.ClearTemporaryPotionBuffs();
                p1.BuffPowerPct = 0.35f; p1.BuffPowerTier = 3; p1.BuffPowerTicks = 1760;
                p1.BuffVampPct  = 0.18f; p1.BuffVampTier  = 3; p1.BuffVampTicks  = 1740;
                p1.BuffVampPulseTicks = 12;
                p1.BuffSpeedPct = 0.35f; p1.BuffSpeedTier = 3; p1.BuffSpeedTicks = 1720;
                p1.ItemBelt[0] = new PotionBeltSlot { PotionId = "mp_4",   Count = 5 };
                p1.ItemBelt[1] = new PotionBeltSlot { PotionId = "rev_2",  Count = 2 };
                p1.ItemBelt[2] = new PotionBeltSlot { PotionId = "vamp_3", Count = 2 };
                p1.ItemBelt[3] = new PotionBeltSlot { PotionId = "spd_3",  Count = 2 };
            }
            QueueRedraw();
        }
        else if (_gearAuditTick == 146)
        {
            string outDir = "/working_dir/c_5237a371ff0dc7b4/artifacts/file_generation/ttl=63d/output";
            GetViewport().GetTexture().GetImage().SavePng(tempDir + "/state_d_all_three_combined.png");
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass36_02_battlefield_closeup_all_three_effects.png");

            // Scene 3: Open Bag Archway Large Paper-Doll with All 3 Effects (身上淡淡红光 + 眼睛泛红光 + 脚底风团)
            _previewWorldZoom = 1f;
            var p0 = _world.Players[0];
            p0.Vel = new Vec2(0f, 0f);
            p0.State = HfState.Idle;
            p0.CachedStatsTick = -1;
            _world.RecalcAllPlayerVitals();
            _world.SharedPotionBag.Clear();
            for (int i = 0; i < PotionCatalog.All.Length; i++)
                _world.AddSharedPotion(PotionCatalog.All[i].Id, 3 + (i % 5));

            _mode = ScreenMode.BagModal;
            _bagViewPlayer = 0;
            _bagTab = 2;
            _bagPotionPage = 0;
            _mousePos = new Vector2(640f, 16f);
            UpdateHoverItem();
            QueueRedraw();
        }
        else if (_gearAuditTick == 150)
        {
            string outDir = "/working_dir/c_5237a371ff0dc7b4/artifacts/file_generation/ttl=63d/output";
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass36_03_bag_archway_three_effects_showcase.png");

            // Scene 4: Dynamic Action Poses 2.45x Close-Up (1P Mid-Attack Slash Lunge Frame 4 + 2P Airborne Jump Frame 2 Facing Left!)
            _mode = ScreenMode.Playing;
            _world.IsPaused = false;
            var p0 = _world.Players[0];
            p0.Pos = new Vec2(430f, SimulationWorld.GroundY - p0.Height);
            p0.Facing = 1;
            p0.State = HfState.Attack;
            p0.Vel = new Vec2(2.6f, 0f);
            p0.OnGround = true;
            _attackAnimMaxTicks[0] = 16;
            _attackAnimTicks[0] = 7; // Peak forward slash lunge (Frame 4)!
            p0.BuffPowerPct = 0.35f; p0.BuffPowerTier = 3; p0.BuffPowerTicks = 1720;
            p0.BuffVampPct  = 0.18f; p0.BuffVampTier  = 3; p0.BuffVampTicks  = 1700;
            p0.BuffVampPulseTicks = 14;
            p0.BuffSpeedPct = 0.35f; p0.BuffSpeedTier = 3; p0.BuffSpeedTicks = 1680;

            if (_world.Players.Count > 1)
            {
                var p1 = _world.Players[1];
                p1.Pos = new Vec2(565f, SimulationWorld.GroundY - p1.Height - 28f); // Airborne jump!
                p1.Facing = -1; // Facing LEFT to verify horizontal flip alignment!
                p1.State = HfState.Jump;
                p1.Vel = new Vec2(-2.4f, -3.2f);
                p1.OnGround = false;
                _attackAnimTicks[1] = 0;
                p1.BuffPowerPct = 0.35f; p1.BuffPowerTier = 3; p1.BuffPowerTicks = 1720;
                p1.BuffVampPct  = 0.18f; p1.BuffVampTier  = 3; p1.BuffVampTicks  = 1700;
                p1.BuffVampPulseTicks = 12;
                p1.BuffSpeedPct = 0.35f; p1.BuffSpeedTier = 3; p1.BuffSpeedTicks = 1680;
            }
            _previewWorldZoom = 2.45f;
            _previewWorldFocus = new Vector2(500f, SimulationWorld.GroundY - 38f);
            _mousePos = new Vector2(640f, 16f);
            QueueRedraw();
        }
        else if (_gearAuditTick == 154)
        {
            string outDir = "/working_dir/c_5237a371ff0dc7b4/artifacts/file_generation/ttl=63d/output";
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass37_01_dynamic_action_poses_closeup.png");

            // Scene 5: Normal 1.0x Full-Screen Live Combat Action with Active Monsters & HUD Belt Hover Popup!
            _previewWorldZoom = 1f;
            _world.LoadChapter(11);
            _world.SetInfiniteHeroRevive(false);
            var p0 = _world.Players[0];
            p0.Level = 22;
            p0.Pos = new Vec2(410f, SimulationWorld.GroundY - p0.Height);
            p0.Facing = 1;
            p0.State = HfState.Attack;
            p0.Vel = new Vec2(3.2f, 0f);
            _attackAnimMaxTicks[0] = 16;
            _attackAnimTicks[0] = 7;
            p0.ItemBelt[0] = new PotionBeltSlot { PotionId = "hp_4",   Count = 5 };
            p0.ItemBelt[1] = new PotionBeltSlot { PotionId = "atk_3",  Count = 4 };
            p0.ItemBelt[2] = new PotionBeltSlot { PotionId = "vamp_3", Count = 4 };
            p0.ItemBelt[3] = new PotionBeltSlot { PotionId = "spd_3",  Count = 4 };
            _world.UsePlayerItemBeltSlot(p0, 1);
            _world.UsePlayerItemBeltSlot(p0, 2);
            _world.UsePlayerItemBeltSlot(p0, 3);
            if (_world.Enemies.Count > 0)
            {
                var mob = _world.Enemies[0];
                mob.Pos = new Vec2(486f, SimulationWorld.GroundY - mob.Height);
                mob.Facing = -1;
                p0.Hp = MathF.Max(120f, p0.MaxHp - 160f);
                _world.ApplyDamageToEnemy(p0, _world.GetPlayerStats(p0), mob, isMagical: false, mult: 1.2f);
            }
            if (_world.Players.Count > 1)
            {
                var p1 = _world.Players[1];
                p1.Level = 22;
                p1.Pos = new Vec2(620f, SimulationWorld.GroundY - p1.Height - 22f);
                p1.Facing = 1;
                p1.State = HfState.Jump;
                p1.Vel = new Vec2(2.4f, -2.5f);
                p1.OnGround = false;
                p1.ItemBelt[0] = new PotionBeltSlot { PotionId = "mp_4",   Count = 5 };
                p1.ItemBelt[1] = new PotionBeltSlot { PotionId = "rev_2",  Count = 2 };
                p1.ItemBelt[2] = new PotionBeltSlot { PotionId = "vamp_3", Count = 3 };
                p1.ItemBelt[3] = new PotionBeltSlot { PotionId = "spd_3",  Count = 3 };
                _world.UsePlayerItemBeltSlot(p1, 2);
                _world.UsePlayerItemBeltSlot(p1, 3);
            }
            _floats.Clear();
            int p0C = 0, p1C = 0, mC = 0;
            foreach (var ev in _world.VisualEvents)
            {
                if (ev.Kind is "crit" or "heal" or "dmg")
                {
                    Color fCol = ev.Kind == "heal" ? new Color("#4ade80") : (ev.Kind == "crit" ? new Color("#fde047") : Colors.White);
                    float yOff;
                    if (MathF.Abs(ev.X - (p0.Pos.X + p0.Width * 0.5f)) < 36f) { yOff = 46f + p0C * 19f; p0C++; }
                    else if (_world.Players.Count > 1 && MathF.Abs(ev.X - (_world.Players[1].Pos.X + _world.Players[1].Width * 0.5f)) < 36f) { yOff = 46f + p1C * 19f; p1C++; }
                    else { yOff = 26f + mC * 18f; mC++; }
                    _floats.Add(new FloatingText { Pos = new Vector2(ev.X - 24f, ev.Y - yOff), Text = ev.Text, Color = fCol, Scale = ev.Kind == "crit" ? 1.12f : 1.04f, TicksLeft = 44, MaxTicks = 48 });
                }
            }
            _world.VisualEvents.Clear();
            _camX = 0f;
            _world.SyncCameraX(0f);
            _mousePos = GetHudDualItemSlotRect(0, 1).GetCenter(); // Hover 1P 特级神力药水 [E]
            QueueRedraw();
        }
        else if (_gearAuditTick == 158)
        {
            string outDir = "/working_dir/c_5237a371ff0dc7b4/artifacts/file_generation/ttl=63d/output";
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass37_02_live_1x_combat_full_integration.png");

            // Pass 38 Audit Verification Scene 1: T2 Rare Green Ranger Hood Red-Eye Clearance + Unclipped Halo + 2P Status Chip Second-Row Wrap!
            var p0 = _world.Players[0];
            var t2Helm = new ItemInstance
            {
                Uuid = "audit_t2_helm", Name = "翠羽游侠头冠", Slot = EquipSlot.Helmet,
                Rarity = Rarity.Rare, ArmorClass = ArmorClass.Light, Def = 38f, BonusHp = 120f
            };
            _world.SharedInventory.Add(t2Helm);
            p0.Inventory.Add(t2Helm);
            p0.EquippedGear[EquipSlot.Helmet] = t2Helm.Uuid;
            p0.CachedStatsTick = -1;
            _world.RecalcAllPlayerVitals();
            p0.Pos = new Vec2(455f, SimulationWorld.GroundY - p0.Height);
            p0.Facing = 1;
            p0.State = HfState.Attack;
            p0.Vel = new Vec2(2.8f, 0f);
            _attackAnimMaxTicks[0] = 16;
            _attackAnimTicks[0] = 7; // Frame 4 (previously occluded on T2!)
            p0.BuffPowerPct = 0.35f; p0.BuffPowerTier = 3; p0.BuffPowerTicks = 1740;
            p0.BuffVampPct  = 0.18f; p0.BuffVampTier  = 3; p0.BuffVampTicks  = 1720;
            p0.BuffVampPulseTicks = 14;
            p0.BuffSpeedPct = 0.35f; p0.BuffSpeedTier = 3; p0.BuffSpeedTicks = 1700;
            p0.Statuses.Clear();
            p0.Statuses.Add(new StatusEffectInstance { Type = StatusType.Berserk, RemainingTicks = 480 });
            p0.Statuses.Add(new StatusEffectInstance { Type = StatusType.SuperArmor, RemainingTicks = 360 });
            p0.Statuses.Add(new StatusEffectInstance { Type = StatusType.Burn, RemainingTicks = 240 });

            if (_world.Players.Count > 1)
            {
                var p1 = _world.Players[1];
                p1.Pos = new Vec2(575f, SimulationWorld.GroundY - p1.Height);
                p1.Facing = -1;
                p1.State = HfState.Idle;
                p1.Vel = new Vec2(0f, 0f);
                p1.OnGround = true;
                p1.BuffPowerPct = 0.25f; p1.BuffPowerTier = 2; p1.BuffPowerTicks = 1680;
                p1.BuffVampPct  = 0.18f; p1.BuffVampTier  = 3; p1.BuffVampTicks  = 1660;
                p1.BuffSpeedPct = 0.25f; p1.BuffSpeedTier = 2; p1.BuffSpeedTicks = 1640;
            }
            _world.Enemies.Clear();
            _floats.Clear();
            _previewWorldZoom = 2.45f;
            _previewWorldFocus = new Vector2(515f, SimulationWorld.GroundY - 32f);
            _mousePos = new Vector2(640f, 16f);
            QueueRedraw();
        }
        else if (_gearAuditTick == 162)
        {
            string outDir = "/working_dir/c_5237a371ff0dc7b4/artifacts/file_generation/ttl=63d/output";
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass38_01_audit_verified_t2_helmet_and_2p_chips.png");

            // Pass 38 Audit Verification Scene 2: Gem + God-Infuse + 0.68x Off-Hand + Innate Penetration Parenthetical Tooltip Comparison!
            _previewWorldZoom = 1f;
            var p0 = _world.Players[0];
            p0.Statuses.Clear();
            p0.Vel = new Vec2(0f, 0f);
            p0.State = HfState.Idle;
            var godGs = new ItemInstance
            {
                Uuid = "audit_god_gs", Name = "破界苍穹神巨剑", Slot = EquipSlot.Weapon,
                Category = WeaponCategory.Greatsword, HandType = HandType.TwoHand,
                Rarity = Rarity.Legend, InfuseLevel = 3, EnhanceLevel = 5,
                LevelReq = 18, Atk = 210f, Crit = 0.08f, BonusHp = 180f, AttackSpeed = 0.92f,
                GodPassiveId = "holy_wave", GodPassiveDesc = "挥砍释放圣光剑气波，附带破甲伤害",
                MaxSockets = 3, SocketedGems = new List<string> { "atk_3", "critdmg_3" }
            };
            _world.SharedInventory.Insert(0, godGs);
            _mode = ScreenMode.BagModal;
            _bagViewPlayer = 0;
            _bagTab = 0;
            _bagPage = 0;
            _mousePos = BagToScreen(GetBagCellRect(0).GetCenter());
            UpdateHoverItem();
            QueueRedraw();
        }
        else if (_gearAuditTick == 166)
        {
            string outDir = "/working_dir/c_5237a371ff0dc7b4/artifacts/file_generation/ttl=63d/output";
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass38_02_audit_verified_gem_infuse_tooltip.png");
            GetTree().Quit(0);
        }
    }

    private void SendSyntheticMouseBtn(Vector2 pos, MouseButton btn, bool pressed)
    {
        var ev = new InputEventMouseButton
        {
            Position = pos,
            GlobalPosition = pos,
            ButtonIndex = btn,
            Pressed = pressed
        };
        _Input(ev);
    }

    private void SendSyntheticMouseMove(Vector2 pos)
    {
        var ev = new InputEventMouseMotion
        {
            Position = pos,
            GlobalPosition = pos
        };
        _Input(ev);
    }

    private void SendSyntheticKey(Key key, bool pressed = true)
    {
        var ev = new InputEventKey
        {
            Keycode = key,
            PhysicalKeycode = key,
            Pressed = pressed
        };
        _Input(ev);
    }

    private void RunPass39VerifyTick(string outDir)
    {
        System.IO.Directory.CreateDirectory(outDir);
        void AssertDrag(string name, bool cond, string detail)
        {
            GD.Print($"[PASS39_DRAG_AUDIT] {(cond ? "PASS" : "FAIL")} :: {name} | {detail}");
            if (!cond) throw new InvalidOperationException($"Pass39 Drag Audit Failed: {name} ({detail})");
        }

        if (_gearAuditTick == 2)
        {
            // Scene 1: Wave 1 Cleared in Chapter 2 (1.0x normal combat view) -> verify floating sculpted golden GO ➔ emblem (zero yellow box, zero "前往第 2/3 回合" text!)
            _previewWorldZoom = 1f;
            _selectedClass = PlayerClass.Swordsman;
            _selectedP2Class = PlayerClass.Mage;
            _coopMode = true;
            StartNewGame();
            _world.LoadChapter(2);
            _world.Enemies.Clear(); // Clears Wave 1 of 3 so !_world.IsWaveLocked && !_world.StageCleared && CurrentWave < TotalWaves!
            var p1 = _world.Players[0];
            var p2 = _world.Players[1];
            p1.Level = 12; p2.Level = 12;
            p1.Pos = new Vec2(560f, SimulationWorld.GroundY - p1.Height);
            p2.Pos = new Vec2(430f, SimulationWorld.GroundY - p2.Height);
            p1.Facing = 1; p2.Facing = 1;
            _camX = 0f;
            _world.SyncCameraX(0f);
            _mode = ScreenMode.Playing;
            _settingsMenuOpen = false;
            _onboardingHintDismissed = true;
            _mousePos = new Vector2(20f, 20f);
            AssertDrag("WaveGoTextureLoaded", _texUiWaveGoArrow != null && !_world.IsWaveLocked && !_world.StageCleared,
                $"tex={_texUiWaveGoArrow != null}, wave={_world.CurrentWave}/{_world.TotalWaves}");
            QueueRedraw();
        }
        else if (_gearAuditTick == 5)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass39_01_wave_go_arrow.png");

            // Scene 2: End-to-End Real _Input Mouse Drag-and-Drop Verification on Potion Bag -> HUD 物品栏!
            _syntheticInputDragActive = true;
            _world.SharedPotionBag.Clear();
            for (int pi = 0; pi < _world.Players.Count; pi++)
                for (int si = 0; si < PlayerEntity.MaxItemBeltSlots; si++)
                    _world.Players[pi].ItemBelt[si].Clear();

            _world.AddSharedPotion("hp_3", 8);
            _world.AddSharedPotion("mp_3", 6);
            _world.AddSharedPotion("rev_2", 2);
            _world.AddSharedPotion("atk_2", 6);
            _world.AddSharedPotion("vamp_2", 4);
            _world.AddSharedPotion("spd_2", 5);
            _world.AssignPotionToPlayerBelt(0, "hp_3", 3, explicitTargetSlot: 0);
            _world.AssignPotionToPlayerBelt(1, "mp_3", 2, explicitTargetSlot: 0);

            _mode = ScreenMode.BagModal;
            _world.IsPaused = true;
            _bagViewPlayer = 0;
            _bagTab = 0;

            // Step A: Click [药水] bookmark tab via real _Input mouse click!
            Vector2 potTabPos = BagToScreen(BtnBagTabPotionRect.GetCenter());
            SendSyntheticMouseBtn(potTabPos, MouseButton.Left, true);
            SendSyntheticMouseBtn(potTabPos, MouseButton.Left, false);
            AssertDrag("ClickPotionBookmarkTab", _bagTab == 2, $"bagTab={_bagTab}");

            // Owned order in PotionCatalog: hp_3 (cell 0), mp_3 (cell 1), rev_2 (cell 2), atk_2 (cell 3), vamp_2 (cell 4), spd_2 (cell 5)
            Vector2 cell3Pos = BagToScreen(GetBagCellRect(3).GetCenter()); // atk_2 (中级神力药水 x6)
            Vector2 cell5Pos = BagToScreen(GetBagCellRect(5).GetCenter()); // spd_2 (中级疾风药水 x5)

            // Step B: Micro-click (< 6px movement) MUST select cell without promoting to drag or popping Qty modal!
            SendSyntheticMouseBtn(cell3Pos, MouseButton.Left, true);
            SendSyntheticMouseMove(cell3Pos + new Vector2(3f, 2f));
            AssertDrag("MicroMoveUnder6pxNoDrag", _dragPotionId == null && _dragPotionPressId == "atk_2", $"dragId={_dragPotionId}, pressId={_dragPotionPressId}");
            SendSyntheticMouseBtn(cell3Pos + new Vector2(3f, 2f), MouseButton.Left, false);
            AssertDrag("MicroClickSelectsOnly", _bagSelectedPotionId == "atk_2" && !_potQtyModalOpen && _dragPotionPressId == null, $"sel={_bagSelectedPotionId}");

            // Step C: Real Drag (>= 6px) + Right-Click Mid-Drag Cancel -> must cancel cleanly with zero context menu leak!
            SendSyntheticMouseBtn(cell3Pos, MouseButton.Left, true);
            SendSyntheticMouseMove(cell3Pos + new Vector2(-24f, 30f));
            AssertDrag("MotionPromotesPotionDrag", _dragPotionId == "atk_2", $"dragId={_dragPotionId}");
            SendSyntheticMouseBtn(cell3Pos + new Vector2(-24f, 30f), MouseButton.Right, true);
            SendSyntheticMouseBtn(cell3Pos + new Vector2(-24f, 30f), MouseButton.Right, false);
            AssertDrag("RightClickCancelsDragCleanly", _dragPotionId == null && _dragPotionPressId == null && _potionCtxId == null && _ctxMenuItemUuid == null,
                $"dragId={_dragPotionId}, ctx={_potionCtxId}");

            // Step D: Real Drag + Drop onto Forbidden Top Skill Row -> rejected cleanly!
            Vector2 p1Skill0 = GetHudDualSkillSlotRect(0, 0).GetCenter();
            SendSyntheticMouseBtn(cell3Pos, MouseButton.Left, true);
            SendSyntheticMouseMove(p1Skill0);
            AssertDrag("DraggingOverSkillRowActive", _dragPotionId == "atk_2", $"dragId={_dragPotionId}");
            SendSyntheticMouseBtn(p1Skill0, MouseButton.Left, false);
            AssertDrag("DropOnSkillRowRejected", !_potQtyModalOpen && _world.Players[0].ItemBelt[1].IsEmpty, $"qtyModal={_potQtyModalOpen}");

            // Step E: Start live drag of atk_2 (cell 3) down onto 1P HUD 物品栏 Slot 2 (index 1) and HOLD mid-drag for screenshot!
            Vector2 p1ItemSlot1 = GetHudDualItemSlotRect(0, 1).GetCenter();
            SendSyntheticMouseBtn(cell3Pos, MouseButton.Left, true);
            SendSyntheticMouseMove((cell3Pos + p1ItemSlot1) * 0.5f);
            SendSyntheticMouseMove(p1ItemSlot1);
            AssertDrag("MidDragOver1PBeltSlot2", _dragPotionId == "atk_2" && _mousePos.DistanceTo(p1ItemSlot1) < 1f, $"dragId={_dragPotionId}, pos={_mousePos}");
            QueueRedraw();
        }
        else if (_gearAuditTick == 9)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass39_02_potion_drag_to_hud_belt.png");

            // Step F: Complete the held drop onto 1P Belt Slot 1 -> Qty "+" -> Confirm!
            Vector2 p1ItemSlot1 = GetHudDualItemSlotRect(0, 1).GetCenter();
            Vector2 cell5Pos = BagToScreen(GetBagCellRect(5).GetCenter()); // spd_2 x5
            SendSyntheticMouseBtn(p1ItemSlot1, MouseButton.Left, false);
            AssertDrag("ReleaseOnBeltOpensQtyModal", _potQtyModalOpen && _potQtyPotionId == "atk_2" && _potQtyTargetPlayer == 0 && _potQtyTargetSlot == 1,
                $"open={_potQtyModalOpen}, slot={_potQtyTargetSlot}");
            SendSyntheticMouseBtn(BtnPotQtyPlusRect.GetCenter(), MouseButton.Left, true);
            SendSyntheticMouseBtn(BtnPotQtyPlusRect.GetCenter(), MouseButton.Left, false);
            AssertDrag("QtyModalIncrementTo2", _potQtyValue == 2, $"val={_potQtyValue}");
            SendSyntheticMouseBtn(BtnPotQtyOkRect.GetCenter(), MouseButton.Left, true);
            SendSyntheticMouseBtn(BtnPotQtyOkRect.GetCenter(), MouseButton.Left, false);
            AssertDrag("CommitTo1PBeltSlot2", !_potQtyModalOpen && _world.Players[0].ItemBelt[1].PotionId == "atk_2" && _world.Players[0].ItemBelt[1].Count == 2 && _world.GetSharedPotionCount("atk_2") == 4,
                $"belt1={_world.Players[0].ItemBelt[1].PotionId}x{_world.Players[0].ItemBelt[1].Count}, bag={_world.GetSharedPotionCount("atk_2")}");

            // Step G: Drag spd_2 (cell 5) onto OCCUPIED 1P Belt Slot 1 (atk_2 x2) -> Qty OK -> Replace Confirm OK!
            SendSyntheticMouseBtn(cell5Pos, MouseButton.Left, true);
            SendSyntheticMouseMove(p1ItemSlot1);
            SendSyntheticMouseBtn(p1ItemSlot1, MouseButton.Left, false);
            AssertDrag("DropOccupiedOpensQtyFirst", _potQtyModalOpen && _potQtyPotionId == "spd_2", $"open={_potQtyModalOpen}");
            SendSyntheticMouseBtn(BtnPotQtyOkRect.GetCenter(), MouseButton.Left, true);
            SendSyntheticMouseBtn(BtnPotQtyOkRect.GetCenter(), MouseButton.Left, false);
            AssertDrag("QtyCommitOpensReplaceConfirm", _potReplaceConfirmOpen && _potRepOldPotionId == "atk_2" && _potRepOldCount == 2,
                $"repOpen={_potReplaceConfirmOpen}, old={_potRepOldPotionId}x{_potRepOldCount}");
            SendSyntheticMouseBtn(BtnPotRepOkRect.GetCenter(), MouseButton.Left, true);
            SendSyntheticMouseBtn(BtnPotRepOkRect.GetCenter(), MouseButton.Left, false);
            AssertDrag("ReplaceReturnsOldToBag", !_potReplaceConfirmOpen && _world.Players[0].ItemBelt[1].PotionId == "spd_2" && _world.GetSharedPotionCount("atk_2") == 6,
                $"newBelt1={_world.Players[0].ItemBelt[1].PotionId}, atk2Bag={_world.GetSharedPotionCount("atk_2")}");

            // Step H: Belt-to-Belt Drag Swap (1P Slot 0 [hp_3 x5] <-> 1P Slot 1 [spd_2 x1]) via real _Input!
            Vector2 p1ItemSlot0 = GetHudDualItemSlotRect(0, 0).GetCenter();
            SendSyntheticMouseBtn(p1ItemSlot0, MouseButton.Left, true);
            SendSyntheticMouseMove(p1ItemSlot1);
            SendSyntheticMouseBtn(p1ItemSlot1, MouseButton.Left, false);
            AssertDrag("BeltToBeltDragSwap", _world.Players[0].ItemBelt[0].PotionId == "spd_2" && _world.Players[0].ItemBelt[1].PotionId == "hp_3",
                $"s0={_world.Players[0].ItemBelt[0].PotionId}, s1={_world.Players[0].ItemBelt[1].PotionId}");

            // Step I: Belt-to-Bag Reverse Drag Unload (drag 1P Slot 0 [spd_2 x1] up onto Bag Right Page) via real _Input!
            Vector2 bagTrayCenter = BagToScreen(BagRightSixBySixTrayRect.GetCenter());
            SendSyntheticMouseBtn(p1ItemSlot0, MouseButton.Left, true);
            SendSyntheticMouseMove(bagTrayCenter);
            SendSyntheticMouseBtn(bagTrayCenter, MouseButton.Left, false);
            AssertDrag("BeltToBagDragUnload", _world.Players[0].ItemBelt[0].IsEmpty && _world.GetSharedPotionCount("spd_2") == 5,
                $"s0Empty={_world.Players[0].ItemBelt[0].IsEmpty}, spd2Bag={_world.GetSharedPotionCount("spd_2")}");
            _syntheticInputDragActive = false;
            _toastTicks = 0;

            // Scene 3: Bag [宝石] Tab showing compact 64x25 1阶/2阶/3阶 tabs (no redundant 132px sub-tabs, zero right protrusion!)
            foreach (var g in GemCatalog.All)
                _world.SocketGemBag[g.Id] = 3;
            Vector2 gemTabPos = BagToScreen(BtnBagTabGemNewRect.GetCenter());
            SendSyntheticMouseBtn(gemTabPos, MouseButton.Left, true);
            SendSyntheticMouseBtn(gemTabPos, MouseButton.Left, false);
            _mousePos = new Vector2(20f, 20f);
            QueueRedraw();
        }
        else if (_gearAuditTick == 13)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass39_05_compact_bag_gems.png");

            // Scene 4: Forge Modal (宝石镶嵌 tab) showing compact 80x28 [强化][镶嵌] tabs, compact 58x24 [1阶][2阶][3阶] tabs, and compact centered [重置装备] button!
            var gw1 = EquipmentCatalog.CreateWeapon(WeaponCategory.Greatsword, Rarity.Legend, 6, _world.Rng);
            gw1.EnhanceLevel = 5;
            gw1.MaxSockets = 3;
            gw1.SocketedGems.Add("atk_2");
            var gw2 = EquipmentCatalog.CreateWeapon(WeaponCategory.Staff, Rarity.Legend, 8, _world.Rng);
            _world.SharedInventory.Insert(0, gw2);
            _world.SharedInventory.Insert(0, gw1);
            _bagSelectedIdx = 0;
            _mode = ScreenMode.ForgeModal;
            _forgeTab = 1;
            _forgeGemTierTab = 2;
            _mousePos = new Vector2(20f, 20f);
            QueueRedraw();
        }
        else if (_gearAuditTick == 17)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass39_03_compact_tabs_forge.png");

            // Scene 5: World Map Modal showing compact top-right control pills (x=882..1254 instead of 804px stretched planks!)
            for (int c = 1; c <= 12; c++) _world.ClearedChapters.Add(c);
            _world.NightmareMode = true;
            _mode = ScreenMode.WorldMapModal;
            _mousePos = new Vector2(20f, 20f);
            QueueRedraw();
        }
        else if (_gearAuditTick == 21)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass39_04_compact_tabs_worldmap.png");

            // Scene 6: Shop Modal showing compact [军备][套装][神兵][秘药] tabs + compact centered right-altar God-Weapon tabs & infusion buttons!
            _world.HighestUnlockedChapter = 11;
            _world.SharedGold = 68000;
            _world.SpiritEnergy = 1200;
            OpenShopModal(ScreenMode.Playing);
            _shopTab = 3;
            _mousePos = new Vector2(20f, 20f);
            QueueRedraw();
        }
        else if (_gearAuditTick == 25)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass39_06_compact_tabs_shop.png");
            GD.Print("[PASS39_VERIFY_COMPLETE] ALL_DRAG_AND_UI_CHECKS_PASSED");
            GetTree().Quit(0);
        }
    }

    private void RunPass40MapVerifyTick(string outDir)
    {
        System.IO.Directory.CreateDirectory(outDir);
        void AssertMap(string name, bool cond, string detail)
        {
            GD.Print($"[PASS40_MAP_AUDIT] {(cond ? "PASS" : "FAIL")} :: {name} | {detail}");
            if (!cond) throw new InvalidOperationException($"Pass40 Map Audit Failed: {name} ({detail})");
        }

        if (_gearAuditTick == 2)
        {
            _selectedClass = PlayerClass.Swordsman;
            _selectedP2Class = PlayerClass.Mage;
            _coopMode = true;
            StartNewGame();
            _world.LoadChapter(2);
            _world.HighestUnlockedChapter = 8;
            _world.ClearedChapters.Add(1);
            _world.ClearedChapters.Add(2);
            _world.ClearedChapters.Add(4);
            _world.ClearedChapters.Add(12);
            _mode = ScreenMode.WorldMapModal;
            _world.IsPaused = true;
            _toastTicks = 0;

            // 1. Audit ALL 13 stages (0..12) via real _Input(InputEventMouseMotion): every stage must resolve 1:1!
            for (int ch = 0; ch <= SimulationWorld.TotalChapters; ch++)
            {
                // Probe both art center and trail waypoint dot
                Vector2 artPt = WorldMapArtCenters[ch];
                SendSyntheticMouseMove(artPt);
                int pickedArt = PickHoveredWorldMapChapter(_mousePos);
                Vector2 dotPt = WorldMapTrailCenters[ch];
                SendSyntheticMouseMove(dotPt);
                int pickedDot = PickHoveredWorldMapChapter(_mousePos);
                AssertMap($"StageHover_{ch}_{SimulationWorld.GetChapterName(ch)}",
                    pickedArt == ch && pickedDot == ch && _texMapLandmark[ch] != null && _texMapLandmarkGlow[ch] != null,
                    $"pickedArt={pickedArt}, pickedDot={pickedDot}");
            }

            // 2. Move mouse to blank outer margin -> must resolve to -1 (zero floating tooltip, zero bottom bar!)
            for (int ch = 0; ch <= SimulationWorld.TotalChapters; ch++) _mapPuzzleLift[ch] = 0f;
            SendSyntheticMouseMove(new Vector2(56f, 660f));
            AssertMap("BlankMarginNoStageHovered", PickHoveredWorldMapChapter(_mousePos) == -1, $"picked={PickHoveredWorldMapChapter(_mousePos)}");
            QueueRedraw();
        }
        else if (_gearAuditTick == 5)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass40_01_worldmap_idle_clean.png");

            // Scene 2: Hover Stage 0 (原色村) -> verify cleaned top-left mushroom silhouette levitates with zero scroll-corner leak + floating cursor tooltip!
            for (int ch = 0; ch <= SimulationWorld.TotalChapters; ch++) _mapPuzzleLift[ch] = 0f;
            _mapPuzzleLift[0] = 1f;
            SendSyntheticMouseMove(WorldMapArtCenters[0] + new Vector2(18f, 12f));
            QueueRedraw();
        }
        else if (_gearAuditTick == 9)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass40_02_worldmap_hover_stage0_village.png");

            // Scene 3: Hover Stage 2 (原色村的树林 · 当前所在) -> verify golden contour glow + rising shards + cursor tooltip!
            for (int ch = 0; ch <= SimulationWorld.TotalChapters; ch++) _mapPuzzleLift[ch] = 0f;
            _mapPuzzleLift[2] = 1f;
            SendSyntheticMouseMove(WorldMapArtCenters[2] + new Vector2(20f, 6f));
            QueueRedraw();
        }
        else if (_gearAuditTick == 13)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass40_03_worldmap_hover_stage2_forest.png");

            // Scene 4: Hover Stage 6 (通天藤林 · Far Right Edge) -> verify cleaned right-edge vine silhouette + left-flipped cursor tooltip + locked status on Stage 11!
            for (int ch = 0; ch <= SimulationWorld.TotalChapters; ch++) _mapPuzzleLift[ch] = 0f;
            _mapPuzzleLift[6] = 1f;
            SendSyntheticMouseMove(WorldMapArtCenters[6] + new Vector2(12f, -4f));
            QueueRedraw();
        }
        else if (_gearAuditTick == 17)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass40_04_worldmap_hover_stage6_right_edge.png");
            GD.Print("[PASS40_MAP_VERIFY_COMPLETE] ALL_13_STAGES_VERIFIED");
            GetTree().Quit(0);
        }
    }

    private void RunPass41VerifyTick(string outDir)
    {
        System.IO.Directory.CreateDirectory(outDir);
        if (_gearAuditTick == 2)
        {
            RunFullCircuitAutomatedChecks();

            // Redirect save manager to isolated temp folder so user saves stay untouched
            string tmpSaves = System.IO.Path.Combine(outDir, "_pass41_tmp_saves");
            if (System.IO.Directory.Exists(tmpSaves)) System.IO.Directory.Delete(tmpSaves, true);
            _saveManager = new SaveManager(tmpSaves);

            _selectedClass = PlayerClass.Swordsman;
            _selectedP2Class = PlayerClass.Mage;
            _coopMode = true;
            StartNewGame();
            _world.HighestUnlockedChapter = 11; // Unlocked Ch.11 after beating Ch.10, NOT yet cleared Ch.11!
            for (int c = 1; c <= 10; c++) _world.ClearedChapters.Add(c);
            for (int ci = 0; ci < 8; ci++) _world.DefeatedCodexIds.Add(CodexCatalog.All[ci].Id);
            _world.Players[0].Level = 18;
            _world.Players[1].Level = 17;
            _world.SharedGold = 46800;
            _world.SpiritEnergy = 920;

            // Verify 1: Nightmare button MUST reject unlock before Ch.11 is cleared!
            _mode = ScreenMode.WorldMapModal;
            _world.IsPaused = true;
            SendSyntheticMouseBtn(BtnMapNightmareRect.GetCenter(), MouseButton.Left, true);
            SendSyntheticMouseBtn(BtnMapNightmareRect.GetCenter(), MouseButton.Left, false);
            GD.Print($"[PASS41_CHECK] NightmareBlockedBeforeCh11Clear={!_world.NightmareMode}");

            // Hover Stage 6 (通天藤林) to verify Lv.7 fix & non-occluding left-placed tooltip!
            for (int ch = 0; ch <= SimulationWorld.TotalChapters; ch++) _mapPuzzleLift[ch] = 0f;
            _mapPuzzleLift[6] = 1f;
            SendSyntheticMouseMove(WorldMapArtCenters[6]);
            _toastTicks = 0;
            QueueRedraw();
        }
        else if (_gearAuditTick == 6)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass41_01_worldmap_smart_tooltip_ch6_lv7.png");

            // Scene 2: Redesigned Monster Codex with ui_modal_frame.png & 12 Boss/Elite portraits!
            _codexModalOpen = true;
            SendSyntheticMouseMove(new Vector2(640f, 360f));
            QueueRedraw();
        }
        else if (_gearAuditTick == 10)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass41_02_monster_codex_portraits.png");
            _codexModalOpen = false;

            // Scene 3: Shop Modal Tab 3 (秘药) + God-Weapon Right Altar Header Plaque & clean scrollwork margins
            var godAx = EquipmentCatalog.CreateWeapon(WeaponCategory.Axe, Rarity.Legend, 10, _world.Rng);
            var godDg = EquipmentCatalog.CreateWeapon(WeaponCategory.Dagger, Rarity.Legend, 10, _world.Rng);
            var godDgDup = EquipmentCatalog.CreateWeapon(WeaponCategory.Dagger, Rarity.Legend, 10, _world.Rng);
            _world.SharedInventory.AddRange(new[] { godAx, godDg, godDgDup });
            OpenShopModal(ScreenMode.Playing);
            _shopTab = 3;
            _shopSelectedGodUuid = godDg.Uuid;
            SendSyntheticMouseMove(GetShopCardRect(2).GetCenter());
            QueueRedraw();
        }
        else if (_gearAuditTick == 14)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass41_03_shop_potions_and_altar.png");

            // Scene 4: Forge Modal on +2 Legend Dagger showing fixed 1-crystal display + message backing pill!
            var targetDg = _world.SharedInventory.First(x => x.Category == WeaponCategory.Dagger);
            targetDg.EnhanceLevel = 2;
            targetDg.SocketedGems.Add("atk_2");
            targetDg.SocketedGems.Add("crit_2");
            _bagSelectedIdx = _world.SharedInventory.IndexOf(targetDg);
            _forgeCrystalCount = 4; // Even if set to 4, +2->+3 MUST display 1 fixed crystal!
            _forgeTab = 0;
            _mode = ScreenMode.ForgeModal;
            _world.IsPaused = true;
            _forgeMessage = "按 [Enter] 强化当前武器 · +1~+5 必成阶段固定仅消耗 1 颗晶石";
            SendSyntheticMouseMove(new Vector2(440f, 260f));
            QueueRedraw();
        }
        else if (_gearAuditTick == 18)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass41_04_forge_single_crystal_and_backing.png");

            // Verify 2: Double-click quick-equip in BagModal & Settings -> Return Town unpause!
            _mode = ScreenMode.BagModal;
            _bagTab = 0;
            _bagPage = 0;
            _bagViewPlayer = 0;
            var unequippedBefore = _world.GetUnequippedBagItems();
            int idxDg = unequippedBefore.FindIndex(x => x.Category == WeaponCategory.Dagger);
            if (idxDg >= 0)
            {
                Vector2 cellScreenPos = BagToScreen(GetBagCellRect(idxDg).GetCenter());
                var dblDown = new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, DoubleClick = true, Position = cellScreenPos };
                var dblUp   = new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = cellScreenPos };
                _Input(dblDown);
                _Input(dblUp);
                bool equippedByDbl = _world.IsItemEquippedByAnyPlayer(unequippedBefore[idxDg].Uuid);
                GD.Print($"[PASS41_CHECK] DoubleClickQuickEquip={equippedByDbl}");
            }

            // Verify Settings -> Return Town unpauses cleanly!
            _mode = ScreenMode.Playing;
            _settingsMenuOpen = true;
            _world.IsPaused = true;
            SendSyntheticMouseBtn(BtnHudReturnTownRect.GetCenter(), MouseButton.Left, true);
            SendSyntheticMouseBtn(BtnHudReturnTownRect.GetCenter(), MouseButton.Left, false);
            GD.Print($"[PASS41_CHECK] SettingsReturnTownUnpaused={!_world.IsPaused && _world.CurrentChapter == 0}");
            _toastTicks = 0;

            // Scene 5: 10-Slot Save Hall with head-zoomed portraits & compact side-by-side buttons
            _saveManager.SaveAtomic(_world.ExportSaveData("standard"), 1);
            _world.Players[0].Level = 24;
            _world.CurrentChapter = 11;
            _saveManager.SaveAtomic(_world.ExportSaveData("standard"), 2);
            OpenSaveLoadModal(ScreenMode.Playing);
            SendSyntheticMouseMove(new Vector2(30f, 30f));
            QueueRedraw();
        }
        else if (_gearAuditTick == 22)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass41_05_save_hall_compact_buttons.png");

            // Scene 6: Live 2P Boss Combat (Ch.7 MonkeyKing airborne jump -> grounded floor shadow + Boss HUD nameplate + Whirlwind weapon + 30s Potion Buffs)
            _mode = ScreenMode.Playing;
            _world.IsPaused = false;
            _world.LoadChapter(7);
            for (int guard = 0; guard < 12 && _world.CurrentWave < _world.TotalWaves; guard++)
            {
                _world.Enemies.Clear();
                float advX = _world.GetWaveAdvanceTriggerX(_world.CurrentWave) + 40f;
                _world.Players[0].Pos = new Vec2(advX, SimulationWorld.GroundY - 42f);
                if (_world.Players.Count > 1)
                    _world.Players[1].Pos = new Vec2(advX - 60f, SimulationWorld.GroundY - 42f);
                _world.StepTick(default, default);
            }
            var p1 = _world.Players[0];
            var p2 = _world.Players[1];
            p1.Pos = new Vec2(2360f, SimulationWorld.GroundY - p1.Height);
            p2.Pos = new Vec2(2240f, SimulationWorld.GroundY - p2.Height);
            _camX = _prevCamX = _world.MaxCameraX;
            _world.SyncCameraX(_camX);
            p1.BuffPowerTicks = 1500; p1.BuffPowerPct = 0.25f; p1.BuffPowerTier = 2;
            p1.BuffVampTicks = 1500; p1.BuffVampPct = 0.13f; p1.BuffVampTier = 2;
            p2.BuffSpeedTicks = 1500; p2.BuffSpeedPct = 0.25f; p2.BuffSpeedTier = 2;
            _world.StepTick(new InputFrame { SkillSlotPressed = 2 }, new InputFrame { AttackPressed = true, AttackHeld = true });
            var boss = _world.Enemies.FirstOrDefault(e => e.IsBoss);
            if (boss != null)
            {
                boss.Pos = new Vec2(2490f, SimulationWorld.GroundY - boss.Height - 78f); // Airborne jump to verify grounded shadow!
                boss.BossSlamWarnTicks = 16;
                boss.BossSlamWarnMaxTicks = 34;
            }
            _toastTicks = 0;
            QueueRedraw();
        }
        else if (_gearAuditTick == 26)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass41_06_boss_combat_hud_and_smooth_action.png");
            GD.Print("[PASS41_VERIFY_COMPLETE] ALL_6_SCENES_CAPTURED");
            GetTree().Quit(0);
        }
    }

    private void RunPass42VfxVerifyTick(string outDir)
    {
        System.IO.Directory.CreateDirectory(outDir);
        void AdvanceToBossWave()
        {
            for (int guard = 0; guard < 12 && _world.CurrentWave < _world.TotalWaves; guard++)
            {
                _world.Enemies.Clear();
                float advX = _world.GetWaveAdvanceTriggerX(_world.CurrentWave) + 40f;
                _world.Players[0].Pos = new Vec2(advX, SimulationWorld.GroundY - 42f);
                if (_world.Players.Count > 1)
                    _world.Players[1].Pos = new Vec2(advX - 60f, SimulationWorld.GroundY - 42f);
                _world.StepTick(default, default);
            }
            _camX = _prevCamX = _world.MaxCameraX;
            _world.SyncCameraX(_camX);
        }

        if (_gearAuditTick == 2)
        {
            // Scene 1: Ch.7 猴精壮壮 Pre-Hit Jump-Slam Telegraph (glowing earth fractures + dust clouds, ZERO red/yellow circles or ^ ^ ^ chevrons!) + Boulder Throw + Mob Hit Spark
            _selectedClass = PlayerClass.Swordsman;
            _selectedP2Class = PlayerClass.Mage;
            _coopMode = true;
            StartNewGame();
            _onboardingHintDismissed = true;
            _world.Players[0].Level = 22;
            _world.Players[1].Level = 22;
            _world.LoadChapter(7);
            AdvanceToBossWave();
            _mode = ScreenMode.Playing;
            _world.IsPaused = false;

            var p1 = _world.Players[0];
            var p2 = _world.Players[1];
            p1.Pos = new Vec2(2310f, SimulationWorld.GroundY - p1.Height); p1.Facing = 1;
            p2.Pos = new Vec2(2180f, SimulationWorld.GroundY - p2.Height); p2.Facing = 1;
            _prevHeroPos[0] = new Vector2(p1.Pos.X, p1.Pos.Y); _prevHeroPosValid[0] = true;
            _prevHeroPos[1] = new Vector2(p2.Pos.X, p2.Pos.Y); _prevHeroPosValid[1] = true;

            var boss = _world.Enemies.FirstOrDefault(e => e.IsBoss);
            if (boss != null)
            {
                boss.Pos = new Vec2(2510f, SimulationWorld.GroundY - boss.Height - 76f);
                boss.Facing = -1;
                boss.BossSlamWarnTicks = 12;
                boss.BossSlamWarnMaxTicks = 34;
            }
            var mob = _world.Enemies.FirstOrDefault(e => !e.IsBoss);
            if (mob != null)
            {
                mob.Pos = new Vec2(2368f, SimulationWorld.GroundY - mob.Height);
                mob.HitFlashTicks = 8;
            }
            _world.Projectiles.Add(new ProjectileEntity
            {
                Active = true, IsEnemy = true, Style = "boss_boulder",
                Pos = new Vec2(2435f, SimulationWorld.GroundY - 88f),
                Vel = new Vec2(-7.5f, 1.8f), Radius = 13f, LifeTicks = 90
            });
            _bursts.Clear();
            _bursts.Add(new VfxBurst { Kind = "hit_spark", Pos = new Vector2(2376f, SimulationWorld.GroundY - 30f), Radius = 28f, Facing = 1, Ticks = 3, MaxTicks = 11 });
            _toastTicks = 0;
            QueueRedraw();
        }
        else if (_gearAuditTick == 10)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass42_01_monkey_king_slam_warn_and_boulder.png");

            // Scene 2: Ch.7 猴精壮壮 Post-Hit Slam Impact (earth_shatter: billowing crater dust, flying rocks, heaving slabs & fiery crests — ZERO circles!) + Phase 2 Rage + Swordsman Painted Whirlwind
            var p1 = _world.Players[0];
            var p2 = _world.Players[1];
            p1.Pos = new Vec2(2260f, SimulationWorld.GroundY - p1.Height); p1.Facing = 1;
            p2.Pos = new Vec2(2110f, SimulationWorld.GroundY - p2.Height); p2.Facing = 1;
            _world.StepTick(new InputFrame { SkillSlotPressed = 2 }, default);
            _prevHeroPos[0] = new Vector2(p1.Pos.X, p1.Pos.Y);
            _prevHeroPos[1] = new Vector2(p2.Pos.X, p2.Pos.Y);

            var boss = _world.Enemies.FirstOrDefault(e => e.IsBoss);
            if (boss != null)
            {
                boss.Pos = new Vec2(2520f, SimulationWorld.GroundY - boss.Height);
                boss.BossSlamWarnTicks = 0;
                boss.BossPhase = 2;
                boss.Hp = boss.MaxHp * 0.45f;
            }
            _world.Projectiles.Clear();
            _bursts.Clear();
            _bursts.Add(new VfxBurst { Kind = "earth_shatter", Pos = new Vector2(2550f, SimulationWorld.GroundY), Radius = 175f, Facing = -1, Ticks = 9, MaxTicks = 32 });
            _toastTicks = 0;
            QueueRedraw();
        }
        else if (_gearAuditTick == 18)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass42_02_monkey_king_post_slam_impact_and_whirlwind.png");

            // Scene 3: Ch.6 腹地红眼蛇 Billowing Toxic Miasma (active + amber grace, ZERO ellipse rings!) + 吧嗒路 Lotus Heal Channel (ZERO red/amber torso arcs!) + Spore & Carrot Projectiles
            _world.LoadChapter(6);
            AdvanceToBossWave();
            var p1 = _world.Players[0];
            var p2 = _world.Players[1];
            p1.Pos = new Vec2(2150f, SimulationWorld.GroundY - p1.Height); p1.Facing = 1;
            p2.Pos = new Vec2(2040f, SimulationWorld.GroundY - p2.Height); p2.Facing = 1;
            _prevHeroPos[0] = new Vector2(p1.Pos.X, p1.Pos.Y);
            _prevHeroPos[1] = new Vector2(p2.Pos.X, p2.Pos.Y);

            var snake = _world.Enemies.FirstOrDefault(e => e.IsBoss);
            if (snake != null)
            {
                snake.Pos = new Vec2(2560f, SimulationWorld.GroundY - snake.Height);
                snake.Facing = -1;
                snake.ArmorBreakTicks = 120;
            }
            // Add BaDaLu channeling heal right beside it to verify BossChannelTicks visual
            _world.Enemies.Add(new EnemyEntity
            {
                Id = 9901, Name = "吧嗒路", IsBoss = true, BossKind = BossKind.BaDaLu, VisualKind = MobVisualKind.Slime,
                Pos = new Vec2(2390f, SimulationWorld.GroundY - 96f), Width = 84f, Height = 96f,
                Hp = 3200f, MaxHp = 4200f, Facing = -1, BossChannelTicks = 42
            });
            _world.PoisonClouds.Clear();
            _world.PoisonClouds.Add(new PoisonCloudHazard { X = 2270f, Y = SimulationWorld.GroundY - 26f, Radius = 78f, TicksLeft = 180, ActivationGraceTicks = 0 });
            _world.PoisonClouds.Add(new PoisonCloudHazard { X = 2680f, Y = SimulationWorld.GroundY - 26f, Radius = 74f, TicksLeft = 210, ActivationGraceTicks = 22 });
            _world.Projectiles.Clear();
            _world.Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, Style = "mob_spore", Pos = new Vec2(2235f, SimulationWorld.GroundY - 52f), Vel = new Vec2(-4.8f, 0f), Radius = 10f, LifeTicks = 80 });
            _world.Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, Style = "boss_carrot", Pos = new Vec2(2330f, SimulationWorld.GroundY - 68f), Vel = new Vec2(-8.2f, 0f), Radius = 11f, LifeTicks = 80 });
            _world.Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, Style = "boss_light", Pos = new Vec2(2350f, SimulationWorld.GroundY - 40f), Vel = new Vec2(-7.2f, 0f), Radius = 12f, LifeTicks = 80 });
            _bursts.Clear();
            _toastTicks = 0;
            QueueRedraw();
        }
        else if (_gearAuditTick == 26)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass42_03_snake_poison_miasma_and_badalu_channel.png");

            // Scene 4: Ch.11 元素领主 + 暗影刺客 — Falling Meteor + Meteor Fireball Explosion + Faceted Ice Crystal (ZERO red DrawArc!) + Void Orb + Shadow Shuriken + Blink Shadow Rift + Wild Elemental Fireball
            _world.LoadChapter(11);
            AdvanceToBossWave();
            var p1 = _world.Players[0];
            var p2 = _world.Players[1];
            p1.Pos = new Vec2(2110f, SimulationWorld.GroundY - p1.Height); p1.Facing = 1;
            p2.Pos = new Vec2(1990f, SimulationWorld.GroundY - p2.Height); p2.Facing = 1; p2.ManaShieldPool = 80f;
            _prevHeroPos[0] = new Vector2(p1.Pos.X, p1.Pos.Y);
            _prevHeroPos[1] = new Vector2(p2.Pos.X, p2.Pos.Y);

            var lord = _world.Enemies.FirstOrDefault(e => e.IsBoss);
            if (lord != null)
            {
                lord.Pos = new Vec2(2610f, SimulationWorld.GroundY - lord.Height);
                lord.Facing = -1;
            }
            _world.Enemies.Add(new EnemyEntity
            {
                Id = 9902, Name = "暗影刺客", IsBoss = true, BossKind = BossKind.DarkAssassin, VisualKind = MobVisualKind.Shadow,
                Pos = new Vec2(2460f, SimulationWorld.GroundY - 92f), Width = 78f, Height = 92f,
                Hp = 4100f, MaxHp = 5000f, Facing = -1, BossBlinkWarnTicks = 11, BossBlinkTargetX = 2165f
            });
            _world.Meteors.Clear();
            _world.Meteors.Add(new MeteorWarning { X = 2310f, Y = SimulationWorld.GroundY, DelayTicks = 16, MaxDelayTicks = 50, OwnerPlayerIndex = -1 });
            _world.Projectiles.Clear();
            _world.Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, Style = "boss_ice_orb", Pos = new Vec2(2245f, SimulationWorld.GroundY - 64f), Vel = new Vec2(-4.5f, 0f), Radius = 14f, LifeTicks = 90 });
            _world.Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, Style = "boss_dark_orb", Pos = new Vec2(2525f, SimulationWorld.GroundY - 74f), Vel = new Vec2(-5.2f, 0f), Radius = 14f, LifeTicks = 90 });
            _world.Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, Style = "boss_shadow_star", Pos = new Vec2(2390f, SimulationWorld.GroundY - 52f), Vel = new Vec2(-7.8f, 0f), Radius = 11f, LifeTicks = 90 });
            _world.Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, Style = "mob_elem", Pos = new Vec2(2415f, SimulationWorld.GroundY - 98f), Vel = new Vec2(-5.4f, 0f), Radius = 10f, LifeTicks = 90 });
            _bursts.Clear();
            _bursts.Add(new VfxBurst { Kind = "meteor", Pos = new Vector2(2490f, SimulationWorld.GroundY), Radius = 82f, Facing = -1, Ticks = 8, MaxTicks = 24 });
            _bursts.Add(new VfxBurst { Kind = "enemy_proj_hit", Pos = new Vector2(2135f, SimulationWorld.GroundY - 34f), Radius = 24f, Facing = -1, Ticks = 4, MaxTicks = 16 });
            _toastTicks = 0;
            QueueRedraw();
        }
        else if (_gearAuditTick == 34)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass42_04_assassin_blink_and_elemental_meteors.png");

            // Scene 5: Pet #1 紫月兽 Form 4 (星蚀月神: star_nova + ice_star prisms + pickup sparkles) & Pet #2 沃特花仙 Form 4 (圣泉花灵神: ak==34 dual lotus bloom + 3★ water shield, ZERO concentric code rings!)
            _world.LoadChapter(2);
            _world.Enemies.Clear();
            _world.Meteors.Clear();
            _world.PoisonClouds.Clear();
            _world.Projectiles.Clear();
            _camX = _prevCamX = 0f;
            _world.SyncCameraX(0f);

            var p1 = _world.Players[0];
            var p2 = _world.Players[1];
            p1.Pos = new Vec2(390f, SimulationWorld.GroundY - p1.Height); p1.Facing = 1;
            p1.PetShieldTicks = 180; p1.PetMistTicks = 100;
            p2.Pos = new Vec2(650f, SimulationWorld.GroundY - p2.Height); p2.Facing = 1; p2.ManaShieldPool = 0f;
            _prevHeroPos[0] = new Vector2(p1.Pos.X, p1.Pos.Y);
            _prevHeroPos[1] = new Vector2(p2.Pos.X, p2.Pos.Y);

            var waterPet = new SpiritInstance
            {
                Id = "pet_w4", LineId = "water_fairy", Name = "圣泉花灵神", Stage = 3, StarLevel = 3, Level = 20, IsHealer = true,
                Pos = new Vec2(475f, SimulationWorld.GroundY - 38f), Facing = 1, ActionAnimKind = 34, ActionAnimTicks = 16
            };
            var moonPet = new SpiritInstance
            {
                Id = "pet_m4", LineId = "purple_moon", Name = "星蚀月神", Stage = 3, StarLevel = 3, Level = 20, IsHealer = false,
                Pos = new Vec2(735f, SimulationWorld.GroundY - 40f), Facing = 1, ActionAnimKind = 24, ActionAnimTicks = 14, AbsorbPulseTicks = 8
            };
            p1.ActiveSpirits.Clear(); p1.ActiveSpirits.Add(waterPet);
            p2.ActiveSpirits.Clear(); p2.ActiveSpirits.Add(moonPet);

            _world.Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = false, Style = "ice_star", Pos = new Vec2(845f, SimulationWorld.GroundY - 56f), Vel = new Vec2(8.5f, -0.8f), Radius = 10f, LifeTicks = 60 });
            _world.Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = false, Style = "ice_freeze", Pos = new Vec2(820f, SimulationWorld.GroundY - 34f), Vel = new Vec2(8.5f, 0.4f), Radius = 10f, LifeTicks = 60 });
            _bursts.Clear();
            _bursts.Add(new VfxBurst { Kind = "star_nova", Pos = new Vector2(960f, SimulationWorld.GroundY - 4f), Radius = 110f, Facing = 1, Ticks = 8, MaxTicks = 24 });
            _toastTicks = 0;
            QueueRedraw();
        }
        else if (_gearAuditTick == 42)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass42_05_pets_water_lotus_shield_and_moon_nova.png");

            // Scene 6: Pet #3 石像恶魔 Form 4 (熔晶霸主: pet_quake molten amethyst eruption + golem_shard) & Form 3 (紫晶重拳 fan) + Pet & Hero Resurrection Golden Wings (ZERO ascending code rings!)
            var p1 = _world.Players[0];
            var p2 = _world.Players[1];
            p1.PetShieldTicks = 0; p1.PetMistTicks = 0;
            p1.Pos = new Vec2(330f, SimulationWorld.GroundY - p1.Height); p1.Facing = 1;
            p2.Pos = new Vec2(740f, SimulationWorld.GroundY - p2.Height); p2.Facing = 1;
            _prevHeroPos[0] = new Vector2(p1.Pos.X, p1.Pos.Y);
            _prevHeroPos[1] = new Vector2(p2.Pos.X, p2.Pos.Y);

            var stone3 = new SpiritInstance
            {
                Id = "pet_s3", LineId = "stone_golem", Name = "石像恶魔", Stage = 3, StarLevel = 1, Level = 18,
                Pos = new Vec2(430f, SimulationWorld.GroundY - 30f), Facing = 1, ActionAnimKind = 13, ActionAnimTicks = 12
            };
            var stone4 = new SpiritInstance
            {
                Id = "pet_s4", LineId = "stone_golem", Name = "熔晶霸主", Stage = 3, StarLevel = 3, Level = 20,
                Pos = new Vec2(845f, SimulationWorld.GroundY - 36f), Facing = 1, ActionAnimKind = 14, ActionAnimTicks = 10
            };
            p1.ActiveSpirits.Clear(); p1.ActiveSpirits.Add(stone3);
            p2.ActiveSpirits.Clear(); p2.ActiveSpirits.Add(stone4);

            _world.Projectiles.Clear();
            _world.Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = false, Style = "golem_shard", Pos = new Vec2(960f, SimulationWorld.GroundY - 48f), Vel = new Vec2(7.5f, -0.6f), Radius = 9f, LifeTicks = 50 });
            _bursts.Clear();
            _bursts.Add(new VfxBurst { Kind = "pet_quake", Pos = new Vector2(885f, SimulationWorld.GroundY - 4f), Radius = 120f, Facing = 1, Ticks = 8, MaxTicks = 26 });
            _bursts.Add(new VfxBurst { Kind = "pet_revive", Pos = new Vector2(605f, SimulationWorld.GroundY - 22f), Radius = 40f, Facing = 1, Ticks = 14, MaxTicks = 34 });
            _toastTicks = 0;
            QueueRedraw();
        }
        else if (_gearAuditTick == 50)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass42_06_pet_stone_quake_and_resurrection_wings.png");
            GD.Print("[PASS42_VFX_VERIFY_COMPLETE] ALL_6_COMBAT_VFX_SCENES_CAPTURED");
            GetTree().Quit(0);
        }
    }

    private void RunPass43VerifyTick(string outDir)
    {
        System.IO.Directory.CreateDirectory(outDir);
        void AdvanceToBossWave()
        {
            var empty = new InputFrame();
            while (_world.CurrentWave < _world.TotalWaves)
            {
                _world.Enemies.Clear();
                float tx = _world.GetWaveAdvanceTriggerX(_world.CurrentWave) + 40f;
                for (int pi = 0; pi < _world.Players.Count; pi++)
                    _world.Players[pi].Pos = new Vec2(tx, SimulationWorld.GroundY - _world.Players[pi].Height);
                _world.StepTick(in empty, in empty);
            }
            _camX = _prevCamX = _world.MaxCameraX;
            _world.SyncCameraX(_camX);
        }

        if (_gearAuditTick == 2)
        {
            // Scene 1: Ch.7 2P Combat — 1P Axe (wp_axe.png + god_dragon_cleave), 2P Wand + OrbFocus (wp_orb_focus.png + violet ManaShield),
            // centered nameplates, 4-way outlined HP numbers over yellow trail bar, dock header pill, ZERO white DrawRect above platforms!
            _selectedClass = PlayerClass.Swordsman;
            _selectedP2Class = PlayerClass.Mage;
            _coopMode = true;
            StartNewGame();
            _onboardingHintDismissed = true;
            _world.LoadChapter(7);
            AdvanceToBossWave();
            _mode = ScreenMode.Playing;
            _world.IsPaused = false;

            var p1 = _world.Players[0];
            var p2 = _world.Players[1];
            p1.Level = 23; p1.SkillPoints = 2;
            p2.Level = 23; p2.SkillPoints = 1;

            var axe = EquipmentCatalog.CreateWeapon(WeaponCategory.Axe, Rarity.Legend, 10, addAffixes: false);
            axe.EnhanceLevel = 8; axe.InfuseLevel = 3;
            var wand = EquipmentCatalog.CreateWeapon(WeaponCategory.Wand, Rarity.Legend, 10, addAffixes: false);
            wand.EnhanceLevel = 7;
            var orb = EquipmentCatalog.CreateWeapon(WeaponCategory.OrbFocus, Rarity.Legend, 10, addAffixes: false);
            orb.InfuseLevel = 2;
            _world.SharedInventory.AddRange(new[] { axe, wand, orb });
            _world.EquipFromSharedBag(0, axe.Uuid, EquipSlot.Weapon, false);
            _world.EquipFromSharedBag(1, wand.Uuid, EquipSlot.Weapon, false);
            _world.EquipFromSharedBag(1, orb.Uuid, EquipSlot.Weapon, true);
            _world.RecalcAllPlayerVitals();

            p1.Hp = p1.MaxHp * 0.62f; _hudPlayerHpTrail = 0.92f;
            p2.Hp = p2.MaxHp * 0.54f; _hudPlayer2HpTrail = 0.88f;
            p2.ManaShieldPool = 220f;

            p1.Pos = new Vec2(2330f, SimulationWorld.GroundY - p1.Height); p1.Facing = 1;
            p2.Pos = new Vec2(2140f, SimulationWorld.GroundY - p2.Height); p2.Facing = 1;
            _prevHeroPos[0] = new Vector2(p1.Pos.X, p1.Pos.Y); _prevHeroPosValid[0] = true;
            _prevHeroPos[1] = new Vector2(p2.Pos.X, p2.Pos.Y); _prevHeroPosValid[1] = true;

            var boss = _world.Enemies.FirstOrDefault(e => e.IsBoss);
            if (boss != null)
            {
                boss.Pos = new Vec2(2460f, SimulationWorld.GroundY - boss.Height);
                boss.Facing = -1;
                boss.Hp = boss.MaxHp * 0.58f;
                boss.BossEnragedOnce = true;
                boss.BossEnrageTicks = 300;
            }
            _bursts.Clear();
            _bursts.Add(new VfxBurst { Kind = "god_dragon_cleave", Pos = new Vector2(2470f, SimulationWorld.GroundY), Radius = 145f, Facing = 1, Ticks = 6, MaxTicks = 22 });
            _bursts.Add(new VfxBurst { Kind = "god_star_burst", Pos = new Vector2(2154f, SimulationWorld.GroundY - 22f), Radius = 62f, Facing = 1, Ticks = 5, MaxTicks = 18 });
            _floats.Clear();
            _floats.Add(new FloatingText { Text = "裂空震击+418", Pos = new Vector2(2435f, SimulationWorld.GroundY - 96f), Color = new Color("#fde047"), Scale = 1.22f, TicksLeft = 36, MaxTicks = 40 });
            _floats.Add(new FloatingText { Text = "天穹星核!", Pos = new Vector2(2116f, SimulationWorld.GroundY - 88f), Color = new Color("#38bdf8"), Scale = 1.15f, TicksLeft = 36, MaxTicks = 40 });
            _toastTicks = 0;
            QueueRedraw();
        }
        else if (_gearAuditTick == 12)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass43_01_axe_dragon_cleave_and_clean_platforms.png");

            // Scene 2: Ch.12 (软云坡 y=362 lowered platform) — 1P Dagger+Shield (wp_dagger.png + god_nightfall_fang),
            // 2P Mage angled normal bolt hitting elevated platform mob, plus Form 4 Stone Golem cleanly grounded on elevated platform!
            _world.LoadChapter(12);
            _world.Enemies.Clear();
            for (int pi = 0; pi < _world.Players.Count; pi++)
                _world.Players[pi].Pos = new Vec2(1050f, SimulationWorld.GroundY - _world.Players[pi].Height);
            _world.StepTick(default, default);
            _camX = _prevCamX = 690f;
            _world.SyncCameraX(_camX);

            var p1 = _world.Players[0];
            var p2 = _world.Players[1];
            var dagger = EquipmentCatalog.CreateWeapon(WeaponCategory.Dagger, Rarity.Legend, 10, addAffixes: false);
            dagger.EnhanceLevel = 8;
            var shield = EquipmentCatalog.CreateWeapon(WeaponCategory.Shield, Rarity.Legend, 10, addAffixes: false);
            _world.SharedInventory.AddRange(new[] { dagger, shield });
            _world.EquipFromSharedBag(0, dagger.Uuid, EquipSlot.Weapon, false);
            _world.EquipFromSharedBag(0, shield.Uuid, EquipSlot.Weapon, true);
            _world.RecalcAllPlayerVitals();
            p2.ManaShieldPool = 0f;

            p1.Pos = new Vec2(1010f, SimulationWorld.GroundY - p1.Height); p1.Facing = 1;
            p2.Pos = new Vec2(880f, SimulationWorld.GroundY - p2.Height); p2.Facing = 1;
            _prevHeroPos[0] = new Vector2(p1.Pos.X, p1.Pos.Y);
            _prevHeroPos[1] = new Vector2(p2.Pos.X, p2.Pos.Y);

            _world.Enemies.Clear();
            var groundMob = _world.SpawnEnemy("云坡石子怪", 1072f, 2400f, isBoss: false, BossKind.None, MobVisualKind.Golem);
            groundMob.Pos = new Vec2(1072f, SimulationWorld.GroundY - groundMob.Height);
            groundMob.Facing = -1;
            groundMob.HitFlashTicks = 6;

            var highMob = _world.SpawnEnemy("高台云兔", 1270f, 2200f, isBoss: false, BossKind.None, MobVisualKind.Rabbit);
            highMob.Pos = new Vec2(1270f, 362f - highMob.Height);
            highMob.Facing = -1;

            var platPet = new SpiritInstance
            {
                Id = "pet_plat_s4", LineId = "stone_golem", Name = "熔晶霸主", Stage = 3, StarLevel = 3, Level = 20,
                Pos = new Vec2(820f, 396f - 28f), Facing = 1
            };
            p2.ActiveSpirits.Clear();
            p2.ActiveSpirits.Add(platPet);

            _world.Projectiles.Clear();
            _world.Projectiles.Add(new ProjectileEntity
            {
                Active = true, OwnerPlayerIndex = 1, IsMagical = true, Style = "arcane",
                Pos = new Vec2(1065f, SimulationWorld.GroundY - 18f), Vel = new Vec2(16f, 0f), Radius = 13f, LifeTicks = 40
            });
            _world.Projectiles.Add(new ProjectileEntity
            {
                Active = true, OwnerPlayerIndex = 1, IsMagical = true, Style = "arcane",
                Pos = new Vec2(1210f, SimulationWorld.GroundY - 18f), Vel = new Vec2(16f, 0f), Radius = 13f, LifeTicks = 40
            });
            _bursts.Clear();
            _bursts.Add(new VfxBurst { Kind = "god_nightfall_fang", Pos = new Vector2(1084f, SimulationWorld.GroundY - 22f), Radius = 58f, Facing = 1, Ticks = 5, MaxTicks = 18 });
            _floats.Clear();
            _floats.Add(new FloatingText { Text = "星陨影袭+356", Pos = new Vector2(1055f, SimulationWorld.GroundY - 82f), Color = new Color("#e879f9"), Scale = 1.18f, TicksLeft = 36, MaxTicks = 40 });
            _toastTicks = 0;
            QueueRedraw();
        }
        else if (_gearAuditTick == 22)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass43_02_dagger_nightfall_fang_and_elevated_aim.png");

            // Scene 3: Shop Modal (Tab 2 神兵秘库, Page 1 showing Sword, Greatsword, Dagger, Axe, DualBlades, Wand / Page 2 OrbFocus)
            // + Deduplicated Right Sacred Altar: add a 2nd unequipped fodder 暗夜星陨神匕 to SharedInventory and verify ONLY ONE tab pill appears while dupCount == 1!
            _world.HighestUnlockedChapter = 11;
            _world.SharedGold = 128000;
            _world.SpiritEnergy = 3600;
            var p1 = _world.Players[0];
            var equippedDagger = _world.SharedInventory.First(x => x.Category == WeaponCategory.Dagger && x.IsGodWeapon);
            var dupFodderDagger = EquipmentCatalog.CreateWeapon(WeaponCategory.Dagger, Rarity.Legend, 10, addAffixes: true);
            _world.SharedInventory.Add(dupFodderDagger);

            OpenShopModal(ScreenMode.Playing);
            _shopTab = 2;
            _shopClassFilter = 0;
            _shopPage = 0;
            _shopSelectedGodUuid = equippedDagger.Uuid;
            _shopGodPage = 0;
            _mousePos = new Vector2(20f, 20f);
            _toastTicks = 0;
            QueueRedraw();
        }
        else if (_gearAuditTick == 32)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass43_03_shop_dedup_altar_and_new_weapons.png");

            // Scene 4: World Map in Nightmare Mode hovering Ch.7 (Normal cleared, Nightmare uncleared -> ☆ 噩梦未通关 · 点击挑战)
            _world.LoadChapter(0);
            for (int c = 1; c <= 12; c++) _world.ClearedChapters.Add(c);
            _world.NightmareClearedChapters.Clear();
            _world.NightmareClearedChapters.Add(1);
            _world.NightmareClearedChapters.Add(2);
            _world.NightmareClearedChapters.Add(4);
            _world.NightmareClearedChapters.Add(11);
            _world.TrySetNightmareMode(true);
            _mode = ScreenMode.WorldMapModal;
            _codexModalOpen = false;
            _mousePos = WorldMapArtCenters[7];
            _toastTicks = 0;
            QueueRedraw();
        }
        else if (_gearAuditTick == 42)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass43_04_worldmap_nightmare_tooltip_and_stars.png");
            GD.Print("[PASS43_VERIFY_COMPLETE] ALL_4_SCENES_CAPTURED");
            GetTree().Quit(0);
        }
    }

    private void RunPass44VerifyTick(string outDir)
    {
        System.IO.Directory.CreateDirectory(outDir);
        void AdvanceToBossWave()
        {
            var empty = new InputFrame();
            while (_world.CurrentWave < _world.TotalWaves)
            {
                _world.Enemies.Clear();
                float tx = _world.GetWaveAdvanceTriggerX(_world.CurrentWave) + 40f;
                for (int pi = 0; pi < _world.Players.Count; pi++)
                    _world.Players[pi].Pos = new Vec2(tx, SimulationWorld.GroundY - _world.Players[pi].Height);
                _world.StepTick(in empty, in empty);
            }
            _camX = _prevCamX = _world.MaxCameraX;
            _world.SyncCameraX(_camX);
        }

        _simRenderSec += 1f / 60f;
        if (_gearAuditTick == 2)
        {
            // Scene 1: Ch.6 — 1P Swordsman mid-Whirlwind (旋风斩) jumping in a smooth buoyant aerial arc over a ground PoisonCloud while fanning multi-hit damage numbers!
            _selectedClass = PlayerClass.Swordsman;
            _selectedP2Class = PlayerClass.Mage;
            _coopMode = true;
            StartNewGame();
            _world.LoadChapter(6);
            AdvanceToBossWave();
            var p1 = _world.Players[0];
            var p2 = _world.Players[1];
            p1.Level = 22; p1.SkillLevels = new[] { 5, 5, 5, 5 };
            p2.Level = 22; p2.SkillLevels = new[] { 5, 5, 5, 5 };

            var dual = EquipmentCatalog.CreateWeapon(WeaponCategory.DualBlades, Rarity.Legend, 10, addAffixes: false); dual.EnhanceLevel = 8;
            var staff = EquipmentCatalog.CreateDragonChargeStaff(10); staff.EnhanceLevel = 8;
            var h1 = EquipmentCatalog.CreateArmor(EquipSlot.Helmet, ArmorClass.Light, Rarity.Epic, 8, _world.Rng, "blood_shadow");
            var a1 = EquipmentCatalog.CreateArmor(EquipSlot.Armor, ArmorClass.Light, Rarity.Epic, 8, _world.Rng, "blood_shadow");
            var h2 = EquipmentCatalog.CreateArmor(EquipSlot.Helmet, ArmorClass.Cloth, Rarity.Epic, 8, _world.Rng, "frost_mystic");
            var a2 = EquipmentCatalog.CreateArmor(EquipSlot.Armor, ArmorClass.Cloth, Rarity.Epic, 8, _world.Rng, "frost_mystic");
            _world.SharedInventory.AddRange(new[] { dual, staff, h1, a1, h2, a2 });
            _world.EquipFromSharedBag(0, dual.Uuid, EquipSlot.Weapon, false);
            _world.EquipFromSharedBag(0, h1.Uuid, EquipSlot.Helmet, false);
            _world.EquipFromSharedBag(0, a1.Uuid, EquipSlot.Armor, false);
            _world.EquipFromSharedBag(1, staff.Uuid, EquipSlot.Weapon, false);
            _world.EquipFromSharedBag(1, h2.Uuid, EquipSlot.Helmet, false);
            _world.EquipFromSharedBag(1, a2.Uuid, EquipSlot.Armor, false);
            _world.RecalcAllPlayerVitals();
            p1.Hp = p1.MaxHp * 0.86f; p1.Mp = p1.MaxMp;
            p2.Hp = p2.MaxHp * 0.90f; p2.Mp = p2.MaxMp;

            _camX = _prevCamX = 1720f;
            _world.SyncCameraX(_camX);
            p1.Pos = new Vec2(2260f, SimulationWorld.GroundY - p1.Height); p1.Facing = 1; p1.OnGround = true; p1.CoyoteTicks = 6; p1.JumpsLeft = 2;
            p2.Pos = new Vec2(2040f, SimulationWorld.GroundY - p2.Height); p2.Facing = 1; p2.OnGround = true;

            var snakeBoss = _world.Enemies.FirstOrDefault(e => e.IsBoss);
            if (snakeBoss != null)
            {
                snakeBoss.Pos = new Vec2(2365f, SimulationWorld.GroundY - snakeBoss.Height);
                snakeBoss.Facing = -1;
                snakeBoss.Hp = snakeBoss.MaxHp * 0.72f;
            }
            var subSnake = _world.SpawnEnemy("红眼小蛇", 2315f, 3500f, isBoss: false, BossKind.None, MobVisualKind.Snake);
            subSnake.Pos = new Vec2(2315f, SimulationWorld.GroundY - subSnake.Height);
            subSnake.Facing = -1;

            _world.PoisonClouds.Clear();
            _world.PoisonClouds.Add(new PoisonCloudHazard { X = 2305f, Y = SimulationWorld.GroundY - 26f, Radius = 78f, TicksLeft = 180, ActivationGraceTicks = 0, Damage = 18f });

            // Run live simulation ticks: cast Whirlwind, jump over poison cloud, while 2P charges DragonChargeStaff!
            _world.StepTick(new InputFrame { SkillSlotPressed = 2 }, new InputFrame { AttackPressed = true, AttackHeld = true });
            for (int t = 0; t < 13; t++)
            {
                var p1In = new InputFrame { JumpPressed = (t == 0), JumpHeld = true, MoveX = 1 };
                var p2In = new InputFrame { AttackHeld = true };
                _world.StepTick(p1In, p2In);
                foreach (var ev in _world.VisualEvents)
                {
                    if (ev.Kind is "dmg" or "crit")
                    {
                        float fSc = ev.Kind == "crit" ? 1.42f : 1.0f;
                        SpawnFloatingCombatText(ev.X, ev.Y, ev.Text, ev.Kind == "crit" ? new Color("#fde047") : Colors.White, fSc, 44);
                    }
                    else if (ev.Kind is "whirl_spark" or "hit_spark")
                    {
                        _bursts.Add(new VfxBurst { Kind = ev.Kind, Pos = new Vector2(ev.X, ev.Y), Radius = ev.Radius, Facing = ev.Facing, Ticks = 3, MaxTicks = 14 });
                    }
                }
                _world.VisualEvents.Clear();
                for (int fi = 0; fi < _floats.Count; fi++) { _floats[fi].PrevPos = _floats[fi].Pos; _floats[fi].Pos += _floats[fi].Vel; }
            }
            for (int pi = 0; pi < _world.Players.Count; pi++) { _prevHeroPos[pi] = new Vector2(_world.Players[pi].Pos.X, _world.Players[pi].Pos.Y); _prevHeroPosValid[pi] = true; }
            _toastTicks = 0;
            _onboardingHintDismissed = true;
            QueueRedraw();
        }
        else if (_gearAuditTick == 14)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass44_01_whirl_aerial_arc_and_fan_dmg.png");

            // Scene 2: Ch.10 — Symmetric 2-tick Hitstop on Greatsword Heavy Slash against DarkAssassin & Shadow mob + 2P HomingOrbs!
            _world.LoadChapter(10);
            AdvanceToBossWave();
            var p1 = _world.Players[0];
            var p2 = _world.Players[1];
            var gs = EquipmentCatalog.CreateWeapon(WeaponCategory.Greatsword, Rarity.Legend, 10, addAffixes: false); gs.EnhanceLevel = 9;
            var scythe = EquipmentCatalog.CreateWeapon(WeaponCategory.Scythe, Rarity.Legend, 10, addAffixes: false); scythe.EnhanceLevel = 8;
            _world.SharedInventory.AddRange(new[] { gs, scythe });
            _world.EquipFromSharedBag(0, gs.Uuid, EquipSlot.Weapon, false);
            _world.EquipFromSharedBag(1, scythe.Uuid, EquipSlot.Weapon, false);
            _world.RecalcAllPlayerVitals();
            p1.IsCharging = false; p2.IsCharging = false; p2.ChargeHoldTicks = 0; p2.ChargeProgress = 0f;
            p1.SkillCooldowns[0] = 0; p2.SkillCooldowns[3] = 0;
            p1.Mp = p1.MaxMp; p2.Mp = p2.MaxMp;

            _camX = _prevCamX = 1720f;
            _world.SyncCameraX(_camX);
            p1.Pos = new Vec2(2320f, SimulationWorld.GroundY - p1.Height); p1.Facing = 1; p1.OnGround = true;
            p2.Pos = new Vec2(2110f, SimulationWorld.GroundY - p2.Height); p2.Facing = 1; p2.OnGround = true;

            var assassin = _world.Enemies.FirstOrDefault(e => e.IsBoss);
            if (assassin != null)
            {
                assassin.Pos = new Vec2(2396f, SimulationWorld.GroundY - assassin.Height);
                assassin.Facing = -1;
                assassin.Hp = assassin.MaxHp * 0.64f;
            }
            var shadowMob = _world.SpawnEnemy("影刃杀手", 2372f, 4000f, isBoss: false, BossKind.None, MobVisualKind.Shadow);
            shadowMob.Pos = new Vec2(2372f, SimulationWorld.GroundY - shadowMob.Height);
            shadowMob.Facing = -1;

            _floats.Clear();
            _bursts.Clear();
            _world.StepTick(new InputFrame { SkillSlotPressed = 1 }, new InputFrame { SkillSlotPressed = 4 });
            _attackAnimMaxTicks[0] = 18;
            _attackAnimTicks[0] = 11; // Held cleanly during symmetric HitstopTicks!
            foreach (var ev in _world.VisualEvents)
            {
                if (ev.Kind is "dmg" or "crit")
                {
                    SpawnFloatingCombatText(ev.X, ev.Y - 8f, ev.Text, ev.Kind == "crit" ? new Color("#fde047") : Colors.White, ev.Kind == "crit" ? 1.42f : 1.05f, 44);
                }
                else if (ev.Kind is "heavy_slash" or "hit_spark" or "star_summon")
                {
                    _bursts.Add(new VfxBurst { Kind = ev.Kind, Pos = new Vector2(ev.X, ev.Y), Radius = ev.Radius, Facing = ev.Facing, Ticks = 4, MaxTicks = 18 });
                }
            }
            _world.VisualEvents.Clear();
            QueueRedraw();
        }
        else if (_gearAuditTick == 26)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass44_02_symmetric_hitstop_and_hurt_curve.png");

            // Scene 3: Ch.11 — Form-4 StoneGolem (熔晶霸主 ak==14) exact tick-13 ground slam contact + Form-2 StoneGolem (石像怪 ak==12) tick-13 2nd fist swing vs Phase-2 ElementalLord!
            _world.LoadChapter(11);
            AdvanceToBossWave();
            var p1 = _world.Players[0];
            var p2 = _world.Players[1];
            _camX = _prevCamX = 1720f;
            _world.SyncCameraX(_camX);
            p1.Pos = new Vec2(2235f, SimulationWorld.GroundY - p1.Height); p1.Facing = 1; p1.OnGround = true;
            p2.Pos = new Vec2(2075f, SimulationWorld.GroundY - p2.Height); p2.Facing = 1; p2.OnGround = true;
            _attackAnimTicks[0] = 0;

            var elemBoss = _world.Enemies.FirstOrDefault(e => e.IsBoss);
            if (elemBoss != null)
            {
                elemBoss.Pos = new Vec2(2435f, SimulationWorld.GroundY - elemBoss.Height);
                elemBoss.Facing = -1;
                elemBoss.BossPhase = 2;
                elemBoss.Hp = elemBoss.MaxHp * 0.44f;
                elemBoss.HitFlashTicks = 8;
            }

            var petForm4 = new SpiritInstance
            {
                Id = "pet_p1_form4", LineId = "stone_golem", Name = "熔晶霸主", Stage = 3, StarLevel = 3, Level = 24,
                Hp = 680f, MaxHp = 680f, Pos = new Vec2(2365f, SimulationWorld.GroundY - 26f), Facing = 1,
                ActionAnimKind = 14, ActionAnimTicks = 15 // pNorm = 1 - 15/28 = 0.464 -> exact ground slam contact frame!
            };
            var petForm2 = new SpiritInstance
            {
                Id = "pet_p2_form2", LineId = "stone_golem", Name = "石像怪", Stage = 2, StarLevel = 1, Level = 14,
                Hp = 420f, MaxHp = 420f, Pos = new Vec2(2305f, SimulationWorld.GroundY - 22f), Facing = 1,
                ActionAnimKind = 12, ActionAnimTicks = 9 // pNorm = 1 - 9/22 = 0.591 -> exact 2nd punch negative-wave extension!
            };
            p1.ActiveSpirits.Clear(); p1.ActiveSpirits.Add(petForm4);
            p2.ActiveSpirits.Clear(); p2.ActiveSpirits.Add(petForm2);

            _world.Projectiles.Clear();
            _world.Projectiles.Add(new ProjectileEntity { Active = true, OwnerPlayerIndex = 0, IsMagical = true, Pos = new Vec2(2395f, SimulationWorld.GroundY - 40f), Vel = new Vec2(9.5f, -1.6f), Homing = true, Radius = 9f, LifeTicks = 45, Style = "golem_shard" });
            _world.Projectiles.Add(new ProjectileEntity { Active = true, OwnerPlayerIndex = 0, IsMagical = true, Pos = new Vec2(2395f, SimulationWorld.GroundY - 24f), Vel = new Vec2(9.5f, 1.6f), Homing = true, Radius = 9f, LifeTicks = 45, Style = "golem_shard" });
            _world.Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, IsMagical = true, Pos = new Vec2(2290f, SimulationWorld.GroundY - 58f), Vel = new Vec2(-7.2f, 0f), Radius = 14f, LifeTicks = 90, Style = "boss_ice_orb" });

            _bursts.Clear();
            _bursts.Add(new VfxBurst { Kind = "pet_quake", Pos = new Vector2(2403f, SimulationWorld.GroundY), Radius = 120f, Facing = 1, Ticks = 4, MaxTicks = 26 });
            _bursts.Add(new VfxBurst { Kind = "heavy_slash", Pos = new Vector2(2340f, SimulationWorld.GroundY - 24f), Radius = 36f, Facing = 1, Ticks = 3, MaxTicks = 18 });
            _floats.Clear();
            _floats.Add(new FloatingText { Pos = new Vector2(2415f, SimulationWorld.GroundY - 102f), PrevPos = new Vector2(2415f, SimulationWorld.GroundY - 102f), Text = "612", Color = new Color("#fde047"), Scale = 1.42f, TicksLeft = 44, MaxTicks = 48 });
            _floats.Add(new FloatingText { Pos = new Vector2(2385f, SimulationWorld.GroundY - 82f), PrevPos = new Vector2(2385f, SimulationWorld.GroundY - 82f), Text = "248", Color = Colors.White, Scale = 1.0f, TicksLeft = 42, MaxTicks = 48 });
            _bossPhase2BannerTicks = 0;
            QueueRedraw();
        }
        else if (_gearAuditTick == 38)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass44_03_pet_slam_contact_sync_and_coop.png");
            GD.Print("[PASS44_VERIFY_COMPLETE] ALL_3_SCENES_CAPTURED");
            GetTree().Quit(0);
        }
    }


    private void RunPass45VerifyTick(string outDir)
    {
        System.IO.Directory.CreateDirectory(outDir);
        if (_gearAuditTick == 2)
        {
            // Scene 1: Dedicated 5th Shop Tab [灵宠] (_shopTab == 4), static repeatable 霜鳞幼龙 slot (60000G + 2000灵能) + 4-stage showcase & hover tooltip!
            _previewWorldZoom = 1f;
            _selectedClass = PlayerClass.Swordsman;
            _selectedP2Class = PlayerClass.Mage;
            _coopMode = true;
            StartNewGame();
            _world.LoadChapter(2);
            _world.Enemies.Clear();
            _world.Players[0].Level = 22;
            _world.Players[1].Level = 22;
            _world.SharedGold = 188000;
            _world.SpiritEnergy = 6500;
            // Buy 1 copy first via real Shop click to prove the slot remains 100% static & repeatable!
            var petOff = EquipmentCatalog.BuildShopOffers(2).First(x => x.TabIndex == 4);
            _world.BuyShopOffer(petOff, 0); // Now SharedGold = 128000, SpiritEnergy = 4500, SharedOwnedSpirits has 1 Ice Dragon!
            var gw = EquipmentCatalog.CreateWeapon(WeaponCategory.Greatsword, Rarity.Legend, 8, _world.Rng);
            _world.Players[0].Inventory.Add(gw);
            _shopSelectedGodUuid = gw.Uuid;

            _mode = ScreenMode.ShopModal;
            _world.IsPaused = true;
            _shopTab = 4;
            _shopPage = 0;
            _shopMessage = "已成功购入皇家飞行神宠【霜鳞幼龙】并存入共享宠物背包（可继续重复购买升星）！";
            _mousePos = new Vector2(20f, 20f);
            _petAcquireBannerTicks = 0;
            _toastTicks = 0;
            QueueRedraw();
        }
        else if (_gearAuditTick == 8)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass45_01_shop_pet_tab_ice_dragon.png");

            // Scene 2: Shared Pet System Modal showcasing all 4 Ice Dragon forms in the 48-slot bag & selected 3-Star Lv.20 天穹冰霜龙皇!
            _world.SharedOwnedSpirits.Clear();
            for (int f = 4; f >= 1; f--)
            {
                _world.TryUnlockSharedSpirit("frost_dragon", emitBanner: false);
                var sp = _world.SharedOwnedSpirits[^1];
                sp.Level = f == 1 ? 5 : (f == 2 ? 14 : 20);
                sp.Stage = f == 1 ? 1 : (f == 2 ? 2 : 3);
                sp.StarLevel = f == 4 ? 3 : (f == 3 ? 2 : (f - 1));
                PetCatalog.SyncEvolutionIdentity(sp);
            }
            _world.TryUnlockSharedSpirit("stone_golem", emitBanner: false);
            _world.SharedOwnedSpirits[^1].Level = 16; _world.SharedOwnedSpirits[^1].Stage = 2; PetCatalog.SyncEvolutionIdentity(_world.SharedOwnedSpirits[^1]);
            _world.TryUnlockSharedSpirit("water_fairy", emitBanner: false);
            _world.SharedOwnedSpirits[^1].Level = 20; _world.SharedOwnedSpirits[^1].Stage = 3; _world.SharedOwnedSpirits[^1].StarLevel = 3; PetCatalog.SyncEvolutionIdentity(_world.SharedOwnedSpirits[^1]);

            _world.DeploySharedSpirit(0, _world.SharedOwnedSpirits[0].Id); // 1P deploys 天穹冰霜龙皇
            _world.DeploySharedSpirit(1, _world.SharedOwnedSpirits[4].Id); // 2P deploys 石像怪
            OpenPetModal(ScreenMode.Playing, 0);
            _petSelectedIdx = 0;
            _mousePos = new Vector2(20f, 20f);
            QueueRedraw();
        }
        else if (_gearAuditTick == 16)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass45_02_pet_bag_4form_dragon.png");

            // Scene 3: Live Platform Combat — Flying Form-2 寒冰飞龙 soaring up at elevated platform unleashing 冰旋龙卷 + 冰晶龙牙,
            // while grounded 石像怪 walks underneath another platform magnetically absorbing overhead gold coins!
            _mode = ScreenMode.Playing;
            _world.IsPaused = false;
            _world.LoadChapter(2);
            _world.Enemies.Clear();
            _world.Loots.Clear();
            _world.Projectiles.Clear();
            _world.OneWayPlatforms.Clear();
            var leftPlat  = new Rect2D(210f, SimulationWorld.GroundY - 138f, 250f, 20f);
            var rightPlat = new Rect2D(670f, SimulationWorld.GroundY - 142f, 290f, 20f);
            _world.OneWayPlatforms.Add(leftPlat);
            _world.OneWayPlatforms.Add(rightPlat);
            _camX = 0f;
            _world.SyncCameraX(0f);

            var p1 = _world.Players[0];
            var p2 = _world.Players[1];
            p1.Pos = new Vec2(590f, SimulationWorld.GroundY - p1.Height); p1.Facing = 1; p1.SpiritMode = SpiritMode.Attack;
            p2.Pos = new Vec2(310f, SimulationWorld.GroundY - p2.Height); p2.Facing = 1; p2.SpiritMode = SpiritMode.Attack;

            // 1P active pet: Form-1 霜鳞幼龙 flying high at rightPlat elevation unleashing LIVE mouth-pinned 《寒霜龙息》 via StepTick!
            _world.DeploySharedSpirit(0, _world.SharedOwnedSpirits[3].Id); // Form 1 霜鳞幼龙
            var flyHatchling = p1.ActiveSpirit!;
            flyHatchling.Pos = new Vec2(692f, rightPlat.Y - 38f);
            flyHatchling.Facing = 1;
            flyHatchling.ActionCooldownTicks = 0;
            flyHatchling.BasicAttackCooldownTicks = 90;
            _prevPetPos[flyHatchling.Id] = new Vector2(flyHatchling.Pos.X, flyHatchling.Pos.Y);

            var platMob1 = new EnemyEntity { Id = 9101, Name = "高台毒菇", VisualKind = MobVisualKind.Mushroom, Pos = new Vec2(772f, rightPlat.Y - 42f), Width = 38f, Height = 42f, Hp = 820f, MaxHp = 900f, Facing = -1, AttackCooldownTicks = 99 };
            var platMob2 = new EnemyEntity { Id = 9102, Name = "高台狂兔", VisualKind = MobVisualKind.Rabbit,   Pos = new Vec2(875f, rightPlat.Y - 42f), Width = 38f, Height = 42f, Hp = 750f, MaxHp = 900f, Facing = -1, AttackCooldownTicks = 99 };
            _world.Enemies.Add(platMob1);
            _world.Enemies.Add(platMob2);

            // 2P active pet: Non-flying 石像怪 firmly on GroundY below leftPlat, magnetically pulling coins down from leftPlat!
            _world.DeploySharedSpirit(1, _world.SharedOwnedSpirits[4].Id);
            var groundGolem = p2.ActiveSpirit!;
            groundGolem.Pos = new Vec2(335f, SimulationWorld.GroundY - 18f);
            groundGolem.Facing = 1;
            groundGolem.ActionCooldownTicks = 999;
            groundGolem.BasicAttackCooldownTicks = 999;
            groundGolem.IsAbsorbingLoot = true;
            groundGolem.AbsorbPulseTicks = 10;
            _prevPetPos[groundGolem.Id] = new Vector2(groundGolem.Pos.X, groundGolem.Pos.Y);

            _world.Loots.Add(new LootDrop { Id = 801, Kind = LootKind.Gold, GoldAmount = 85, AbsorbPlayerIndex = 1, AbsorbStartPos = new Vec2(285f, leftPlat.Y - 10f), AbsorbProgress = 0.25f, Pos = new Vec2(302f, leftPlat.Y + 26f) });
            _world.Loots.Add(new LootDrop { Id = 802, Kind = LootKind.Gold, GoldAmount = 95, AbsorbPlayerIndex = 1, AbsorbStartPos = new Vec2(345f, leftPlat.Y - 10f), AbsorbProgress = 0.58f, Pos = new Vec2(342f, leftPlat.Y + 78f) });
            _world.Loots.Add(new LootDrop { Id = 803, Kind = LootKind.Gold, GoldAmount = 110, Pos = new Vec2(395f, leftPlat.Y - 10f) });

            _bursts.Clear();
            _floats.Clear();
            // Trigger REAL simulation StepTick so dragon_breath spawns from exact mouth offset + pitch angle!
            _world.StepTick(default, default);
            foreach (var ev in _world.VisualEvents)
            {
                if (ev.Kind == "dragon_breath")
                {
                    float.TryParse(ev.Text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float ang);
                    _bursts.Add(new VfxBurst { Kind = ev.Kind, Pos = new Vector2(ev.X, ev.Y), Radius = ev.Radius, AngleRad = ang, Facing = ev.Facing, Ticks = 6, MaxTicks = 22 });
                }
            }
            _world.VisualEvents.Clear();
            _world.Projectiles.Add(new ProjectileEntity { Id = 701, Active = true, OwnerPlayerIndex = 0, IsMagical = true, Pos = new Vec2(828f, rightPlat.Y - 30f), Vel = new Vec2(7.5f, 1.4f), Radius = 24f, LifeTicks = 55, Style = "dragon_tornado" });
            SpawnFloatingCombatText(786f, rightPlat.Y - 54f, "468", Colors.White, 1.0f, 48, false);
            _onboardingHintDismissed = true;
            QueueRedraw();
        }
        else if (_gearAuditTick == 24)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass46_01_mouth_aligned_breath_and_high_platform.png");

            // Scene 4: Form-4 天穹冰霜龙皇 LIVE mouth-pinned & downward-pitched 《凛冬龙皇破》 + 2P Pet overlapping 1P Hero (verifying 1P renders IN FRONT OF 2P's pet!)
            _world.Enemies.Clear();
            _world.Loots.Clear();
            _world.Projectiles.Clear();
            _world.OneWayPlatforms.Clear();
            _bursts.Clear();
            _floats.Clear();

            var p1 = _world.Players[0];
            var p2 = _world.Players[1];
            p1.Pos = new Vec2(430f, SimulationWorld.GroundY - p1.Height); p1.Facing = 1; p1.DragonScaleShieldTicks = 400;
            p2.Pos = new Vec2(305f, SimulationWorld.GroundY - p2.Height); p2.Facing = 1; p2.DragonScaleShieldTicks = 400;

            // Place 2P's Ground Pet (石像怪) directly overlapping 1P Hero's X position (436f) to prove 1P Hero renders on top of 2P's pet!
            _world.DeploySharedSpirit(1, _world.SharedOwnedSpirits[4].Id);
            var p2GolemOverlap = p2.ActiveSpirit!;
            p2GolemOverlap.Pos = new Vec2(436f, SimulationWorld.GroundY - 18f);
            p2GolemOverlap.Facing = 1;
            p2GolemOverlap.ActionCooldownTicks = 999;
            p2GolemOverlap.BasicAttackCooldownTicks = 999;
            _prevPetPos[p2GolemOverlap.Id] = new Vector2(p2GolemOverlap.Pos.X, p2GolemOverlap.Pos.Y);

            _world.DeploySharedSpirit(0, _world.SharedOwnedSpirits[0].Id); // Form 4 天穹冰霜龙皇 (Lv.20 + 3★)
            var emp = p1.ActiveSpirit!;
            emp.Pos = new Vec2(525f, SimulationWorld.GroundY - 102f);
            emp.Facing = 1;
            emp.ActionCooldownTicks = 0;
            emp.BasicAttackCooldownTicks = 90;
            _prevPetPos[emp.Id] = new Vector2(emp.Pos.X, emp.Pos.Y);

            var boss = new EnemyEntity
            {
                Id = 9201, IsBoss = true, BossKind = BossKind.StoneGolem, Name = "远古巨岩领主",
                Pos = new Vec2(725f, SimulationWorld.GroundY - 68f), Width = 66f, Height = 68f,
                Hp = 14200f, MaxHp = 22000f, Facing = -1, AttackCooldownTicks = 99
            };
            var mobA = new EnemyEntity
            {
                Id = 9202, Name = "冰封岩卫", VisualKind = MobVisualKind.Golem,
                Pos = new Vec2(648f, SimulationWorld.GroundY - 42f), Width = 38f, Height = 42f,
                Hp = 520f, MaxHp = 1200f, Facing = -1, AttackCooldownTicks = 99
            };
            _world.Enemies.Add(boss);
            _world.Enemies.Add(mobA);

            // Trigger REAL StepTick so Form-4 Emperor emits mouth-anchored & downward-pitched dragon_emperor_breath + homing dragon_fangs!
            _world.StepTick(default, default);
            foreach (var ev in _world.VisualEvents)
            {
                if (ev.Kind == "dragon_emperor_breath")
                {
                    float.TryParse(ev.Text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float ang);
                    _bursts.Add(new VfxBurst { Kind = ev.Kind, Pos = new Vector2(ev.X, ev.Y), Radius = ev.Radius, AngleRad = ang, Facing = ev.Facing, Ticks = 8, MaxTicks = 32 });
                }
            }
            _world.VisualEvents.Clear();
            // Advance homing fangs slightly forward so both piercing spears are clearly visible mid-flight!
            for (int pi = 0; pi < _world.Projectiles.Count; pi++)
            {
                var pr = _world.Projectiles[pi];
                pr.Pos = new Vec2(pr.Pos.X + pr.Vel.X * 6f, pr.Pos.Y + pr.Vel.Y * 6f);
                _prevProjPos[pr.Id] = new Vector2(pr.Pos.X, pr.Pos.Y);
            }
            _prevPetPos[emp.Id] = new Vector2(emp.Pos.X, emp.Pos.Y);
            _prevPetPos[p2GolemOverlap.Id] = new Vector2(p2GolemOverlap.Pos.X, p2GolemOverlap.Pos.Y);

            SpawnFloatingCombatText(742f, SimulationWorld.GroundY - 92f, "1846", new Color("#fde047"), 1.35f, 48, false);
            SpawnFloatingCombatText(656f, SimulationWorld.GroundY - 66f, "612", Colors.White, 1.0f, 48, false);
            QueueRedraw();
        }
        else if (_gearAuditTick == 32)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass46_02_mouth_aligned_emperor_and_2p_zorder.png");
            GD.Print("[PASS46_VERIFY_COMPLETE] ALL_SCENES_CAPTURED");
            GetTree().Quit(0);
        }
    }


    private void RunPass47VerifyTick(string outDir)
    {
        System.IO.Directory.CreateDirectory(outDir);
        if (_gearAuditTick == 2)
        {
            // Scene 1: Shop Tab 4 [灵宠] with BOTH Royal Pets [霜鳞幼龙] & [豆豆虎] side-by-side (60000G + 2000灵能) + 赤焰华虎 4-stage showcase!
            _previewWorldZoom = 1f;
            _selectedClass = PlayerClass.Swordsman;
            _selectedP2Class = PlayerClass.Mage;
            _coopMode = true;
            StartNewGame();
            _world.LoadChapter(2);
            _world.Enemies.Clear();
            _world.Players[0].Level = 24;
            _world.Players[1].Level = 24;
            _world.SharedGold = 248000;
            _world.SpiritEnergy = 8500;

            var tigerOffer = EquipmentCatalog.BuildShopOffers(2).First(x => x.OfferId == "shop_pet_flame_tiger");
            _world.BuyShopOffer(tigerOffer, 0); // Buy 1st 豆豆虎 -> proves card stays 100% static & repeatable!
            var gw = EquipmentCatalog.CreateWeapon(WeaponCategory.Greatsword, Rarity.Legend, 8, _world.Rng);
            _world.Players[0].Inventory.Add(gw);
            _shopSelectedGodUuid = gw.Uuid;

            _mode = ScreenMode.ShopModal;
            _world.IsPaused = true;
            _shopTab = 4;
            _shopPage = 0;
            _shopPetShowcaseLineId = "flame_tiger";
            _shopMessage = "已购入皇家灵宠【豆豆虎】存入宠物包（槽位恒定，可重复购入升星）！";
            _mousePos = new Vector2(20f, 20f);
            _petAcquireBannerTicks = 0;
            _toastTicks = 0;
            QueueRedraw();
        }
        else if (_gearAuditTick == 8)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass47_01_shop_dual_royal_pets_doudou_tiger.png");

            // Scene 2: Shared Pet Modal showcasing all 4 赤焰华虎 forms (焚天炎皇虎, 赤炎猛虎王, 烈焰战虎, 豆豆虎) + 天穹冰霜龙皇!
            _world.SharedOwnedSpirits.Clear();
            for (int f = 4; f >= 1; f--)
            {
                _world.TryUnlockSharedSpirit("flame_tiger", emitBanner: false);
                var sp = _world.SharedOwnedSpirits[^1];
                sp.Level = f == 1 ? 4 : (f == 2 ? 13 : 20);
                sp.Stage = f == 1 ? 1 : (f == 2 ? 2 : 3);
                sp.StarLevel = f == 4 ? 3 : (f == 3 ? 2 : (f - 1));
                sp.AuraPowerPct = 0.12f + (sp.Level - 1) * 0.005f;
                sp.AuraCritBonus = 0.06f + (sp.Level - 1) * 0.002f;
                PetCatalog.SyncEvolutionIdentity(sp);
            }
            _world.TryUnlockSharedSpirit("frost_dragon", emitBanner: false);
            var drg = _world.SharedOwnedSpirits[^1];
            drg.Level = 20; drg.Stage = 3; drg.StarLevel = 3;
            PetCatalog.SyncEvolutionIdentity(drg);

            _world.DeploySharedSpirit(0, _world.SharedOwnedSpirits[0].Id); // 1P deploys 4阶 焚天炎皇虎
            _world.DeploySharedSpirit(1, _world.SharedOwnedSpirits[2].Id); // 2P deploys 2阶 烈焰战虎
            OpenPetModal(ScreenMode.Playing, 0);
            _petSelectedIdx = 0;
            _mousePos = new Vector2(20f, 20f);
            QueueRedraw();
        }
        else if (_gearAuditTick == 16)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass47_02_pet_bag_4form_flame_tiger.png");

            // Scene 3: Live 2P Combat — 1P Form-4 焚天炎皇虎 unleashing 15s 《焚天虎皇破》 + 8s 虎魄嗜血 (+特级嗜血药水 = 吸24% HUD chip & red eyes!)
            // + 2P Form-2 烈焰战虎 firing spinning 《炎轮冲锋》 + Boss & mobs burning with 3-stack 10s TigerBurn embers & pure numeric burn damage!
            _mode = ScreenMode.Playing;
            _world.IsPaused = false;
            _world.LoadChapter(7);
            _world.Enemies.Clear();
            _world.Loots.Clear();
            _world.Projectiles.Clear();
            _world.OneWayPlatforms.Clear();
            _bursts.Clear();
            _floats.Clear();
            _camX = 0f;
            _world.SyncCameraX(0f);

            var p1 = _world.Players[0];
            var p2 = _world.Players[1];
            p1.Pos = new Vec2(435f, SimulationWorld.GroundY - p1.Height); p1.Facing = 1; p1.SpiritMode = SpiritMode.Attack;
            p1.Hp = 820f; p1.MaxHp = 1014f;
            // 1P has BOTH的特级嗜血药水 (18%) AND 8s 虎魄嗜血 -> HUD shows 吸24% (+3% when hitting burning boss = 27%)!
            p1.BuffVampTicks = 1560; p1.BuffVampPct = 0.18f; p1.BuffVampTier = 3;
            p1.ItemBelt[0] = new PotionBeltSlot { PotionId = "vamp_3", Count = 3 };

            p2.Pos = new Vec2(285f, SimulationWorld.GroundY - p2.Height); p2.Facing = 1; p2.SpiritMode = SpiritMode.Attack;
            p2.TigerVampTicks = 450; // 2P shows pure 8s 虎魄嗜血 -> HUD shows 吸12%!

            _world.DeploySharedSpirit(0, _world.SharedOwnedSpirits[0].Id); // 4阶 焚天炎皇虎
            var empTiger = p1.ActiveSpirit!;
            empTiger.Pos = new Vec2(522f, SimulationWorld.GroundY - 18f);
            empTiger.Facing = 1;
            empTiger.ActionCooldownTicks = 0;
            empTiger.BasicAttackCooldownTicks = 90;
            _prevPetPos[empTiger.Id] = new Vector2(empTiger.Pos.X, empTiger.Pos.Y);

            _world.DeploySharedSpirit(1, _world.SharedOwnedSpirits[2].Id); // 2阶 烈焰战虎
            var warTiger = p2.ActiveSpirit!;
            warTiger.Pos = new Vec2(358f, SimulationWorld.GroundY - 18f);
            warTiger.Facing = 1;
            warTiger.ActionCooldownTicks = 0;
            warTiger.BasicAttackCooldownTicks = 90;
            _prevPetPos[warTiger.Id] = new Vector2(warTiger.Pos.X, warTiger.Pos.Y);

            var boss = new EnemyEntity
            {
                Id = 9401, IsBoss = true, BossKind = BossKind.StoneGolem, Name = "远古巨岩领主",
                Pos = new Vec2(720f, SimulationWorld.GroundY - 68f), Width = 66f, Height = 68f,
                Hp = 15400f, MaxHp = 22000f, Facing = -1, AttackCooldownTicks = 99
            };
            var mobA = new EnemyEntity
            {
                Id = 9402, Name = "熔岩守卫", VisualKind = MobVisualKind.Golem,
                Pos = new Vec2(640f, SimulationWorld.GroundY - 42f), Width = 38f, Height = 42f,
                Hp = 3200f, MaxHp = 3800f, Facing = -1, AttackCooldownTicks = 99
            };
            _world.Enemies.Add(boss);
            _world.Enemies.Add(mobA);

            // Step REAL simulation tick so Form-4 焚天炎皇虎 casts 《焚天虎皇破》(setting p1.TigerVampTicks=480 & 3-stack 10s TigerBurn) and Form-2 casts 《炎轮冲锋》!
            _world.StepTick(default, default);
            foreach (var ev in _world.VisualEvents)
            {
                if (ev.Kind is "tiger_emperor_roar" or "tiger_roar" or "tiger_claw_burst")
                    _bursts.Add(new VfxBurst { Kind = ev.Kind, Pos = new Vector2(ev.X, ev.Y), Radius = ev.Radius, Facing = ev.Facing, Ticks = 7, MaxTicks = 32 });
            }
            _world.VisualEvents.Clear();
            for (int pi = 0; pi < _world.Projectiles.Count; pi++)
            {
                var pr = _world.Projectiles[pi];
                float adv = pr.Style == "tiger_wheel" ? 14f : 5f;
                pr.Pos = new Vec2(pr.Pos.X + pr.Vel.X * adv, pr.Pos.Y + pr.Vel.Y * adv);
                _prevProjPos[pr.Id] = new Vector2(pr.Pos.X, pr.Pos.Y);
            }
            _prevPetPos[empTiger.Id] = new Vector2(empTiger.Pos.X, empTiger.Pos.Y);
            _prevPetPos[warTiger.Id] = new Vector2(warTiger.Pos.X, warTiger.Pos.Y);
            boss.HitFlashTicks = 0; mobA.HitFlashTicks = 0;

            SpawnFloatingCombatText(740f, SimulationWorld.GroundY - 96f, "2168", new Color("#fde047"), 1.38f, 48, false);
            SpawnFloatingCombatText(652f, SimulationWorld.GroundY - 68f, "196", new Color("#f97316"), 1.05f, 48, false); // Pure numeric burn tick!
            SpawnFloatingCombatText(p1.Pos.X + 14f, p1.Pos.Y - 26f, "嗜血+128", new Color("#4ade80"), 1.05f, 48, false);
            _onboardingHintDismissed = true;
            QueueRedraw();
        }
        else if (_gearAuditTick == 24)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass47_03_live_combat_tiger_emperor_burn_and_8s_vamp_synergy.png");
            GD.Print("[PASS47_VERIFY_COMPLETE] ALL_3_SCENES_CAPTURED");
            GetTree().Quit(0);
        }
    }


    private void RunPass48VerifyTick(string outDir)
    {
        System.IO.Directory.CreateDirectory(outDir);
        if (_gearAuditTick == 2)
        {
            // Scene 1: Shop Tab 4 [灵宠] clickable upper-card preview + bottom buy strip + clickable 1..4 form preview!
            _previewWorldZoom = 1f;
            _selectedClass = PlayerClass.Swordsman;
            _selectedP2Class = PlayerClass.Mage;
            _coopMode = true;
            StartNewGame();
            _world.LoadChapter(4);
            _world.Enemies.Clear();
            _world.Players[0].Level = 25;
            _world.Players[1].Level = 25;
            _world.SharedGold = 240000;
            _world.SpiritEnergy = 8000;

            var dragonOff = EquipmentCatalog.BuildShopOffers(4).First(x => x.OfferId == "shop_pet_frost_dragon");
            var tigerOff  = EquipmentCatalog.BuildShopOffers(4).First(x => x.OfferId == "shop_pet_flame_tiger");
            _world.BuyShopOffer(dragonOff, 0);
            _world.BuyShopOffer(tigerOff, 0);

            _mode = ScreenMode.ShopModal;
            _world.IsPaused = true;
            _shopTab = 4;
            _shopPage = 0;
            _shopPetShowcaseLineId = "flame_tiger";
            // Simulate clicking upper card body -> previews without spending 60,000G!
            Rect2 tigerCard = GetShopCardRect(1);
            HandleShopModalClick(new Vector2(tigerCard.Position.X + 90f, tigerCard.Position.Y + 28f));
            _mousePos = new Vector2(20f, 20f);
            _petAcquireBannerTicks = 0;
            _toastTicks = 0;
            QueueRedraw();
        }
        else if (_gearAuditTick == 8)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass48_01_shop_royal_pets_safe_preview.png");

            // Scene 2: Pet Bag [P] Batch Release non-clipping 6-char Royal Emperor names + Secondary Royal Pet Warning Modal!
            _world.SharedOwnedSpirits.Clear();
            // Build Form-4 天穹冰霜龙皇 & Form-4 焚天炎皇虎 via veteran star-feed path to verify live UI aura & non-clipping batch cells!
            _world.TryUnlockSharedSpirit("frost_dragon", emitBanner: false);
            var dKeep = _world.SharedOwnedSpirits[0];
            _world.TryUnlockSharedSpirit("frost_dragon", emitBanner: false);
            var dVet = _world.SharedOwnedSpirits[1];
            dVet.Level = 20; dVet.Stage = 3; dVet.StarLevel = 2;
            dVet.AuraPowerPct = 0.195f; dVet.AuraMpRegen = 3.02f;
            PetCatalog.SyncEvolutionIdentity(dVet);
            _world.FeedDuplicateSpirit(dKeep.Id, dVet.Id); // Lv.1 0★ + Lv.20 2★ -> Lv.20 3★ 天穹冰霜龙皇!

            _world.TryUnlockSharedSpirit("flame_tiger", emitBanner: false);
            var tKeep = _world.SharedOwnedSpirits[1];
            _world.TryUnlockSharedSpirit("flame_tiger", emitBanner: false);
            var tVet = _world.SharedOwnedSpirits[2];
            tVet.Level = 20; tVet.Stage = 3; tVet.StarLevel = 2;
            tVet.AuraPowerPct = 0.215f; tVet.AuraCritBonus = 0.098f;
            PetCatalog.SyncEvolutionIdentity(tVet);
            _world.FeedDuplicateSpirit(tKeep.Id, tVet.Id); // Lv.1 0★ + Lv.20 2★ -> Lv.20 3★ 焚天炎皇虎!

            // Add undeployed Form-4 copies to inspect Batch Release non-clipping top-left checkbox & Royal warning modal!
            _world.TryUnlockSharedSpirit("frost_dragon", emitBanner: false);
            var dBench = _world.SharedOwnedSpirits[^1];
            dBench.Level = 20; dBench.Stage = 3; dBench.StarLevel = 3;
            dBench.AuraPowerPct = 0.195f; dBench.AuraMpRegen = 3.02f;
            PetCatalog.SyncEvolutionIdentity(dBench);

            _world.TryUnlockSharedSpirit("flame_tiger", emitBanner: false);
            var tBench = _world.SharedOwnedSpirits[^1];
            tBench.Level = 20; tBench.Stage = 3; tBench.StarLevel = 3;
            tBench.AuraPowerPct = 0.215f; tBench.AuraCritBonus = 0.098f;
            PetCatalog.SyncEvolutionIdentity(tBench);

            _world.DeploySharedSpirit(0, tKeep.Id); // 1P deploys 4阶 焚天炎皇虎
            _world.DeploySharedSpirit(1, dKeep.Id); // 2P deploys 4阶 天穹冰霜龙皇

            OpenPetModal(ScreenMode.Playing, 1); // View 2P 天穹冰霜龙皇 3-part scaled aura on left + Batch Release cells on right!
            _petSelectedIdx = 0;
            _petReleaseSelectMode = true;
            _petReleaseSelectedIds.Clear();
            _petReleaseSelectedIds.Add(dBench.Id);
            _petReleaseSelectedIds.Add(tBench.Id);
            _mousePos = new Vector2(20f, 20f);
            QueueRedraw();
        }
        else if (_gearAuditTick == 15)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass48_02_pet_bag_batch_and_scaled_aura.png");

            // Scene 3: Live 1P + 2P Dual Royal Emperors Combat —
            // 1P Form-4 焚天炎皇虎 firmly grounded on paws unleashing clean un-premultiplied 焚天虎皇破 + directional 炎轮冲锋 + 吸24% 8s
            // 2P Form-4 天穹冰霜龙皇 hovering in flight unleashing mouth-pinned 凛冬龙皇破 + 7s 龙鳞霜环 + 3-stack TigerBurn embers & 霸体击破!
            _petReleaseSelectMode = false;
            _petReleaseConfirmOpen = false;
            _mode = ScreenMode.Playing;
            _world.IsPaused = false;
            _world.LoadChapter(9);
            _world.Enemies.Clear();
            _world.Loots.Clear();
            _world.Projectiles.Clear();
            _world.OneWayPlatforms.Clear();
            _bursts.Clear();
            _floats.Clear();
            _camX = 0f;
            _world.SyncCameraX(0f);

            var p1 = _world.Players[0];
            var p2 = _world.Players[1];
            p1.Pos = new Vec2(395f, SimulationWorld.GroundY - p1.Height); p1.Facing = 1; p1.SpiritMode = SpiritMode.Attack;
            p1.Hp = 840f; p1.MaxHp = 1040f;
            p1.BuffVampTicks = 1560; p1.BuffVampPct = 0.18f; p1.BuffVampTier = 3;
            p1.ItemBelt[0] = new PotionBeltSlot { PotionId = "vamp_3", Count = 3 };

            p2.Pos = new Vec2(265f, SimulationWorld.GroundY - p2.Height); p2.Facing = 1; p2.SpiritMode = SpiritMode.Attack;

            var empTiger = p1.ActiveSpirit!;
            empTiger.Pos = new Vec2(486f, SimulationWorld.GroundY - 18f);
            empTiger.Facing = 1;
            empTiger.ActionCooldownTicks = 0;
            empTiger.BasicAttackCooldownTicks = 90;
            _prevPetPos[empTiger.Id] = new Vector2(empTiger.Pos.X, empTiger.Pos.Y);

            var empDragon = p2.ActiveSpirit!;
            empDragon.Pos = new Vec2(362f, SimulationWorld.GroundY - 108f);
            empDragon.Facing = 1;
            empDragon.ActionCooldownTicks = 0;
            empDragon.BasicAttackCooldownTicks = 90;
            _prevPetPos[empDragon.Id] = new Vector2(empDragon.Pos.X, empDragon.Pos.Y);

            var boss = new EnemyEntity
            {
                Id = 9851, IsBoss = true, BossKind = BossKind.StoneGolem, Name = "巨岩神殿领主",
                Pos = new Vec2(710f, SimulationWorld.GroundY - 68f), Width = 66f, Height = 68f,
                Hp = 16800f, MaxHp = 24000f, Facing = -1, AttackCooldownTicks = 99,
                SuperArmor = true, BossPoise = 68f, BossChannelTicks = 45
            };
            var mobA = new EnemyEntity
            {
                Id = 9852, Name = "黑曜石卫", VisualKind = MobVisualKind.Golem,
                Pos = new Vec2(624f, SimulationWorld.GroundY - 42f), Width = 38f, Height = 42f,
                Hp = 2900f, MaxHp = 3800f, Facing = -1, AttackCooldownTicks = 99
            };
            _world.Enemies.Add(boss);
            _world.Enemies.Add(mobA);

            // Step REAL simulation tick: BOTH Form-4 Royal Emperors cast their 15s Ultimates, breaking Boss Poise together!
            _world.StepTick(default, default);
            foreach (var ev in _world.VisualEvents)
            {
                if (ev.Kind is "dragon_emperor_breath" or "tiger_emperor_roar")
                {
                    float.TryParse(ev.Text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float ang);
                    _bursts.Add(new VfxBurst { Kind = ev.Kind, Pos = new Vector2(ev.X, ev.Y), Radius = ev.Radius, AngleRad = ang, Facing = ev.Facing, Ticks = 7, MaxTicks = 32 });
                }
            }
            _world.VisualEvents.Clear();

            // Also spawn one Form-2 tiger_wheel mid-flight to visually verify directional non-tumbling comet tail + repaired glow core!
            _world.Projectiles.Add(new ProjectileEntity
            {
                Active = true, OwnerPlayerIndex = 0, IsMagical = false,
                Pos = new Vec2(582f, SimulationWorld.GroundY - 26f),
                Vel = new Vec2(9.2f, -0.4f),
                IsPiercing = true, PierceLeft = 4, Radius = 24f,
                DamageMult = 1.65f, LifeTicks = 50, Style = "tiger_wheel",
                SourcePetEvoForm = 2, SourcePetStarLevel = 3
            });

            for (int pi = 0; pi < _world.Projectiles.Count; pi++)
            {
                var pr = _world.Projectiles[pi];
                if (pr.Style != "tiger_wheel")
                    pr.Pos = new Vec2(pr.Pos.X + pr.Vel.X * 5f, pr.Pos.Y + pr.Vel.Y * 5f);
                _prevProjPos[pr.Id] = new Vector2(pr.Pos.X, pr.Pos.Y);
            }
            _prevPetPos[empTiger.Id] = new Vector2(empTiger.Pos.X, empTiger.Pos.Y);
            _prevPetPos[empDragon.Id] = new Vector2(empDragon.Pos.X, empDragon.Pos.Y);
            boss.HitFlashTicks = 0; mobA.HitFlashTicks = 0;

            SpawnFloatingCombatText(726f, SimulationWorld.GroundY - 106f, "霸体击破!", new Color("#fde047"), 1.32f, 48, false);
            SpawnFloatingCombatText(634f, SimulationWorld.GroundY - 68f, "214", new Color("#f97316"), 1.05f, 48, false);
            SpawnFloatingCombatText(p1.Pos.X + 14f, p1.Pos.Y - 26f, "嗜血+142", new Color("#4ade80"), 1.05f, 48, false);
            _onboardingHintDismissed = true;
            QueueRedraw();
        }
        else if (_gearAuditTick == 23)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass48_03_dual_royal_emperors_live_combat.png");
            GD.Print("[PASS48_VERIFY_COMPLETE] ALL_3_SCENES_CAPTURED");
            GetTree().Quit(0);
        }
    }


    private void RunPass49VerifyTick(string outDir)
    {
        System.IO.Directory.CreateDirectory(outDir);
        _simRenderSec += 1f / 60f;

        if (_gearAuditTick == 2)
        {
            // Scene 1: Ice Dragon Multi-Frame Wingbeat & Open-Jaw Breath Showcase (Ch.11 Elemental Castle)
            // Shows 1P Form-3 极冰巨龙 in mid-flight wings-downstroke (Frame 2) & 2P Form-4 天穹冰霜龙皇 in wings-flared open-jaw roaring breath (Frame 3) + 1P/2P heroes!
            _selectedClass = PlayerClass.Swordsman;
            _selectedP2Class = PlayerClass.Mage;
            _coopMode = true;
            StartNewGame();
            _world.LoadChapter(11);
            _world.Enemies.Clear();
            _world.Loots.Clear();
            _world.Projectiles.Clear();
            _world.OneWayPlatforms.Clear();
            _bursts.Clear();
            _floats.Clear();
            _camX = _prevCamX = 0f;
            _world.SyncCameraX(0f);
            _onboardingHintDismissed = true;
            _petAcquireBannerTicks = 0;
            _toastTicks = 0;

            var p1 = _world.Players[0];
            var p2 = _world.Players[1];
            p1.Level = 25; p1.SkillLevels = new[] { 5, 5, 5, 5 };
            p2.Level = 25; p2.SkillLevels = new[] { 5, 5, 5, 5 };

            var gs = EquipmentCatalog.CreateWeapon(WeaponCategory.Greatsword, Rarity.Legend, 10, addAffixes: false); gs.EnhanceLevel = 9;
            var staff = EquipmentCatalog.CreateDragonChargeStaff(10); staff.EnhanceLevel = 9;
            var h1 = EquipmentCatalog.CreateArmor(EquipSlot.Helmet, ArmorClass.Heavy, Rarity.Epic, 9, _world.Rng, "sky_knight");
            var a1 = EquipmentCatalog.CreateArmor(EquipSlot.Armor, ArmorClass.Heavy, Rarity.Epic, 9, _world.Rng, "sky_knight");
            var h2 = EquipmentCatalog.CreateArmor(EquipSlot.Helmet, ArmorClass.Cloth, Rarity.Epic, 9, _world.Rng, "frost_mystic");
            var a2 = EquipmentCatalog.CreateArmor(EquipSlot.Armor, ArmorClass.Cloth, Rarity.Epic, 9, _world.Rng, "frost_mystic");
            _world.SharedInventory.AddRange(new[] { gs, staff, h1, a1, h2, a2 });
            _world.EquipFromSharedBag(0, gs.Uuid, EquipSlot.Weapon, false);
            _world.EquipFromSharedBag(0, h1.Uuid, EquipSlot.Helmet, false);
            _world.EquipFromSharedBag(0, a1.Uuid, EquipSlot.Armor, false);
            _world.EquipFromSharedBag(1, staff.Uuid, EquipSlot.Weapon, false);
            _world.EquipFromSharedBag(1, h2.Uuid, EquipSlot.Helmet, false);
            _world.EquipFromSharedBag(1, a2.Uuid, EquipSlot.Armor, false);
            _world.RecalcAllPlayerVitals();
            p1.Hp = p1.MaxHp; p1.Mp = p1.MaxMp;
            p2.Hp = p2.MaxHp; p2.Mp = p2.MaxMp;

            _world.SharedGold = 400000;
            _world.SpiritEnergy = 18000;
            var offers = EquipmentCatalog.BuildShopOffers(11);
            var drgOffer = offers.First(o => o.OfferId == "shop_pet_frost_dragon");
            _world.BuyShopOffer(drgOffer, 0);
            _world.BuyShopOffer(drgOffer, 1);
            var d3Bag = _world.SharedOwnedSpirits[^2];
            var d4Bag = _world.SharedOwnedSpirits[^1];
            d3Bag.Level = 22; d3Bag.Stage = 3; d3Bag.StarLevel = 2; PetCatalog.SyncEvolutionIdentity(d3Bag);
            d4Bag.Level = 25; d4Bag.Stage = 3; d4Bag.StarLevel = 3; PetCatalog.SyncEvolutionIdentity(d4Bag);
            var d3 = _world.DeploySharedSpirit(0, d3Bag.Id).Spirit!; d3.ReviveFlashTicks = 0;
            var d4 = _world.DeploySharedSpirit(1, d4Bag.Id).Spirit!; d4.ReviveFlashTicks = 0;

            p1.Pos = new Vec2(310f, SimulationWorld.GroundY - p1.Height); p1.Facing = 1;
            p2.Pos = new Vec2(500f, SimulationWorld.GroundY - p2.Height); p2.Facing = 1;

            // 1P Form-3 Dragon flying forward with powerful downstroke (step4 == 2 -> Frame 2), 2P Form-4 Dragon casting Ultimate Breath (Frame 3)!
            d3.Pos = new Vec2(256f, SimulationWorld.GroundY - 102f);
            d3.Vel = new Vec2(4.2f, -0.5f);
            d3.Facing = 1;
            d3.WalkPhase = 1.95f; // step4 = Floor(1.95 * 1.15) = 2 -> Frame 2 (Wings Swept Downstroke)
            d3.ActionAnimTicks = 0;
            _prevPetPos[d3.Id] = new Vector2(d3.Pos.X, d3.Pos.Y);

            d4.Pos = new Vec2(578f, SimulationWorld.GroundY - 110f);
            d4.Facing = 1;
            d4.ActionCooldownTicks = 0;
            _prevPetPos[d4.Id] = new Vector2(d4.Pos.X, d4.Pos.Y);

            var boss = new EnemyEntity
            {
                Id = 9911, IsBoss = true, BossKind = BossKind.ElementalLord, Name = "元素领主",
                Pos = new Vec2(785f, SimulationWorld.GroundY - 68f), Width = 66f, Height = 68f,
                Hp = 21500f, MaxHp = 28000f, Facing = -1, AttackCooldownTicks = 99,
                FreezeTicks = 45
            };
            _world.Enemies.Add(boss);
            p2.DragonScaleShieldTicks = 400;

            // Trigger 2P Form-4 Dragon's Ultimate Breath (Frame 3 open-jaw flared-wing roar + mouth-anchored breath torrent)!
            d4.ActionAnimKind = 44;
            d4.ActionAnimTicks = 24;
            _bursts.Add(new VfxBurst { Kind = "dragon_emperor_breath", Pos = new Vector2(d4.Pos.X + 18f, d4.Pos.Y - 5f), Radius = 155f, AngleRad = 0.08f, Facing = 1, Ticks = 8, MaxTicks = 32 });
            _previewWorldZoom = 1.48f;
            _previewWorldFocus = new Vector2(545f, 515f);
            QueueRedraw();
        }
        else if (_gearAuditTick == 9)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass49_01_ice_dragon_wingbeat_and_breath_poses.png");

            // Also quickly shift 1P Form-3 Dragon to Upstroke (Frame 0) and 2P Form-4 Dragon to Upstroke (Frame 0) in Scene 1b?
            // Let's make Scene 2 show BOTH:
            //   - Left half: Peaceful Stroll & Pause ("走一走、停一停") of Flame Tigers (Form-1 豆豆虎 sitting/pausing Frame 0 & Form-2 烈焰战虎 casual walk Frame 1)
            //   - Overhead: Form-4 天穹冰霜龙皇 soaring in Wings-High Upstroke (Frame 0) so we visually verify Upstroke vs Downstroke vs Breath!
            _world.LoadChapter(1);
            _world.Enemies.Clear();
            _world.Loots.Clear();
            _world.Projectiles.Clear();
            _world.OneWayPlatforms.Clear();
            _bursts.Clear();
            _floats.Clear();
            _camX = _prevCamX = 0f;
            _world.SyncCameraX(0f);

            var offers = EquipmentCatalog.BuildShopOffers(11);
            var tigOffer = offers.First(o => o.OfferId == "shop_pet_flame_tiger");
            _world.BuyShopOffer(tigOffer, 0);
            _world.BuyShopOffer(tigOffer, 1);
            var t1Bag = _world.SharedOwnedSpirits[^2]; // Form 1 豆豆虎
            var t2Bag = _world.SharedOwnedSpirits[^1]; // Form 2 烈焰战虎
            t1Bag.Level = 6;  t1Bag.Stage = 1; t1Bag.StarLevel = 1; PetCatalog.SyncEvolutionIdentity(t1Bag);
            t2Bag.Level = 15; t2Bag.Stage = 2; t2Bag.StarLevel = 2; PetCatalog.SyncEvolutionIdentity(t2Bag);

            var p1 = _world.Players[0];
            var p2 = _world.Players[1];
            p1.DragonScaleShieldTicks = 0; p2.DragonScaleShieldTicks = 0;
            var t1 = _world.DeploySharedSpirit(0, t1Bag.Id).Spirit!; t1.ReviveFlashTicks = 0;
            var t2 = _world.DeploySharedSpirit(1, t2Bag.Id).Spirit!; t2.ReviveFlashTicks = 0;

            p1.Pos = new Vec2(390f, SimulationWorld.GroundY - p1.Height); p1.Facing = 1; p1.Vel = new Vec2(0f, 0f);
            p2.Pos = new Vec2(620f, SimulationWorld.GroundY - p2.Height); p2.Facing = 1; p2.Vel = new Vec2(0f, 0f);

            // 1P Form-1 豆豆虎 in "停一停" stationary alert/sitting pause (TigerGaitMode = 0, Vel.X = 0 -> Frame 0)!
            t1.Pos = new Vec2(342f, SimulationWorld.GroundY - 18f);
            t1.Vel = new Vec2(0f, 0f);
            t1.Facing = 1;
            t1.TigerGaitMode = 0;
            t1.WalkPhase = 0.2f;
            _prevPetPos[t1.Id] = new Vector2(t1.Pos.X, t1.Pos.Y);

            // 2P Form-2 烈焰战虎 in "走一走" relaxed casual step (TigerGaitMode = 1, Vel.X = 2.1f -> Frame 1)!
            t2.Pos = new Vec2(562f, SimulationWorld.GroundY - 18f);
            t2.Vel = new Vec2(2.15f, 0f);
            t2.Facing = 1;
            t2.TigerGaitMode = 1;
            t2.WalkPhase = 1.35f; // Floor(1.35 * 0.95) % 2 == 1 -> Frame 1 (Casual Walk Step)
            _prevPetPos[t2.Id] = new Vector2(t2.Pos.X, t2.Pos.Y);

            _previewWorldZoom = 1.62f;
            _previewWorldFocus = new Vector2(495f, 540f);
            QueueRedraw();
        }
        else if (_gearAuditTick == 16)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass49_02_flame_tiger_stroll_pause_peaceful.png");

            // Scene 3: Predator Sprint & Close-Quarters Leaping Claw Pounce (Ch.9 Rock Hills)
            // 2P Form-3 赤炎猛虎王 stretched out in full 4-legged gallop sprint (Frame 2, TigerGaitMode = 2, Vel.X = 7.4) charging toward enemy!
            // 1P Form-4 焚天炎皇虎 closed right up to ~48px from Stone Golem Boss & leaping in open-jaw claw pounce (Frame 3, ActionAnimKind = 51/54)!
            _world.LoadChapter(9);
            _world.Enemies.Clear();
            _world.Loots.Clear();
            _world.Projectiles.Clear();
            _world.OneWayPlatforms.Clear();
            _bursts.Clear();
            _floats.Clear();
            _camX = _prevCamX = 0f;
            _world.SyncCameraX(0f);

            var offers = EquipmentCatalog.BuildShopOffers(11);
            var tigOffer = offers.First(o => o.OfferId == "shop_pet_flame_tiger");
            _world.BuyShopOffer(tigOffer, 0);
            _world.BuyShopOffer(tigOffer, 1);
            var t4Bag = _world.SharedOwnedSpirits[^2]; // Form 4 焚天炎皇虎
            var t3Bag = _world.SharedOwnedSpirits[^1]; // Form 3 赤炎猛虎王
            t4Bag.Level = 25; t4Bag.Stage = 3; t4Bag.StarLevel = 3; PetCatalog.SyncEvolutionIdentity(t4Bag);
            t3Bag.Level = 22; t3Bag.Stage = 3; t3Bag.StarLevel = 2; PetCatalog.SyncEvolutionIdentity(t3Bag);

            var p1 = _world.Players[0];
            var p2 = _world.Players[1];
            var t4 = _world.DeploySharedSpirit(0, t4Bag.Id).Spirit!; t4.ReviveFlashTicks = 0;
            var t3 = _world.DeploySharedSpirit(1, t3Bag.Id).Spirit!; t3.ReviveFlashTicks = 0;

            p1.Pos = new Vec2(335f, SimulationWorld.GroundY - p1.Height); p1.Facing = 1;
            p1.TigerVampTicks = 460; p1.BuffVampTicks = 1200; p1.BuffVampPct = 0.18f; p1.BuffVampTier = 3;
            p2.Pos = new Vec2(235f, SimulationWorld.GroundY - p2.Height); p2.Facing = 1;

            // 2P Form-3 Tiger in full stretched 4-legged gallop sprint (Frame 2)!
            t3.Pos = new Vec2(452f, SimulationWorld.GroundY - 18f);
            t3.Vel = new Vec2(7.35f, 0f);
            t3.Facing = 1;
            t3.TigerGaitMode = 2;
            t3.WalkPhase = 0.25f; // step4 = Floor(0.25 * 1.35) = 0 -> Frame 2 (Full Stretched Gallop!)
            t3.ActionAnimTicks = 0;
            _prevPetPos[t3.Id] = new Vector2(t3.Pos.X, t3.Pos.Y);

            // 1P Form-4 Emperor Tiger right in close melee range (~50px from Boss) executing open-jaw leaping pounce (Frame 3)!
            t4.Pos = new Vec2(648f, SimulationWorld.GroundY - 18f);
            t4.Vel = new Vec2(5.2f, 0f);
            t4.Facing = 1;
            t4.TigerGaitMode = 2;
            t4.ActionAnimKind = 51;
            t4.ActionAnimTicks = 10; // mid-leap peak -> Frame 3 + -10px pounce arc!
            _prevPetPos[t4.Id] = new Vector2(t4.Pos.X, t4.Pos.Y);

            var rockBoss = new EnemyEntity
            {
                Id = 9921, IsBoss = true, BossKind = BossKind.StoneGolem, Name = "巨岩神殿领主",
                Pos = new Vec2(692f, SimulationWorld.GroundY - 68f), Width = 66f, Height = 68f,
                Hp = 17400f, MaxHp = 24000f, Facing = -1, AttackCooldownTicks = 99
            };
            _world.Enemies.Add(rockBoss);
            var p1St = StatAggregator.Compute(p1);
            _world.ApplyTigerBurnToEnemy(p1, p1St, t4, rockBoss, addStacks: 3);

            _bursts.Add(new VfxBurst { Kind = "tiger_claw_burst", Pos = new Vector2(686f, SimulationWorld.GroundY - 30f), Radius = 62f, Facing = 1, Ticks = 6, MaxTicks = 18 });
            SpawnFloatingCombatText(718f, SimulationWorld.GroundY - 92f, "228", new Color("#f97316"), 1.08f, 48, false);
            SpawnFloatingCombatText(p1.Pos.X + 14f, p1.Pos.Y - 24f, "嗜血+156", new Color("#4ade80"), 1.05f, 48, false);

            _previewWorldZoom = 1.48f;
            _previewWorldFocus = new Vector2(515f, 525f);
            QueueRedraw();
        }
        else if (_gearAuditTick == 23)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass49_03_flame_tiger_predator_sprint_and_pounce.png");

            // Scene 4: Pet Bag [P] Live Wing-Flap Showcase (showing 天穹冰霜龙皇 flapping wings inside the portrait alcove!)
            _previewWorldZoom = 1f;
            int dIdx = _world.SharedOwnedSpirits.FindIndex(s => s.LineId == "frost_dragon" && s.EvolutionForm == 4);
            if (dIdx >= 0) _world.DeploySharedSpirit(0, _world.SharedOwnedSpirits[dIdx].Id);
            OpenPetModal(ScreenMode.Playing, 0);
            if (dIdx >= 0) _petSelectedIdx = dIdx;
            _mousePos = new Vector2(20f, 20f);
            QueueRedraw();
        }
        else if (_gearAuditTick == 30)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/pass49_04_pet_bag_live_wingflap_showcase.png");
            GD.Print("[PASS49_VERIFY_COMPLETE] ALL_4_SCENES_CAPTURED");
            GetTree().Quit(0);
        }
    }


    private int _royalLiveFrameIdx = 0;

    private InputFrame BuildRoyalPetsLiveInput(int idx)
    {
        InputFrame f = default;
        if (System.Environment.GetEnvironmentVariable("SHENBING_PASS78_LIVE") == "1")
        {
            if (_mode == ScreenMode.Playing)
            {
                if (_demoTick >= 3 && _demoTick <= 28) f.MoveX = 1;
                else if (_demoTick >= 32 && _demoTick <= 56) f.MoveX = -1;
            }
            return f;
        }
        if (System.Environment.GetEnvironmentVariable("SHENBING_FOUR_DIFF_DEMO") == "1")
        {
            if (idx == 0 && _mode == ScreenMode.Playing)
            {
                if (_demoTick == 124) f.SkillSlotPressed = 1;
                if (_demoTick == 146) f.SkillSlotPressed = 2;
                if (_demoTick >= 148 && _demoTick <= 172) f.MoveX = 1;
            }
            return f;
        }
        if (System.Environment.GetEnvironmentVariable("SHENBING_ENEMY_HURT_HUD_DEMO") == "1")
        {
            if (idx == 0)
            {
                // Clear spotlight on Swordsman's extended-reach 4 skills:
                // 1) 重斩 from 190px standoff -> 2) 旋风斩 -> 3) 突刺 long piercing lunge -> 4) 崩山裂地斩 forward leap & 335px ground shockwave!
                if (_demoTick == 18) f.SkillSlotPressed = 1;  // 重斩 (extended 220px forward reach)
                if (_demoTick == 48) f.SkillSlotPressed = 2;  // 旋风斩 (extended 136px vortex radius)
                if (_demoTick >= 50 && _demoTick <= 76) f.MoveX = 1;
                if (_demoTick == 98) f.SkillSlotPressed = 3;  // 突刺 (extended dash speed & 148px lance tip)
                if (_demoTick == 132) f.SkillSlotPressed = 4; // 崩山裂地斩 (forward leap + 335px wide shockwave)
            }
            return f;
        }
        // Keep heroes gently strolling for a short moment when enemies appear, otherwise calm so pet AI locomotion is front-and-center!
        if (_demoTick >= 112 && _demoTick <= 134)
            f.MoveX = 1;
        return f;
    }

    private void RunBossSlamAndPetHurtCaptureTick(string frameDir)
    {
        if (_demoTick == 1)
        {
            System.IO.Directory.CreateDirectory(frameDir);
            foreach (var oldF in System.IO.Directory.GetFiles(frameDir, "*.png"))
                System.IO.File.Delete(oldF);

            _selectedClass = PlayerClass.Swordsman;
            _selectedP2Class = PlayerClass.Mage;
            _coopMode = true;
            StartNewGame();
            _world.SetPetSurvivalMode(true);
            _world.LoadChapter(1);
            _world.Enemies.Clear();
            _world.Loots.Clear();
            _world.Projectiles.Clear();
            _world.OneWayPlatforms.Clear();
            _bursts.Clear();
            _floats.Clear();
            _particles.Clear();
            _onboardingHintDismissed = true;
            _petAcquireBannerTicks = 0;
            _toastTicks = 0;

            _world.Enemies.Add(new EnemyEntity
            {
                Id = 9980, Name = "远方哨兵",
                Pos = new Vec2(2450f, SimulationWorld.GroundY - 36f), Width = 34f, Height = 36f,
                Hp = 99999f, MaxHp = 99999f, AttackCooldownTicks = 99999
            });

            var p1 = _world.Players[0];
            var p2 = _world.Players[1];
            p1.Level = 22; p2.Level = 22;
            _world.RecalcAllPlayerVitals();
            p1.Hp = p1.MaxHp; p2.Hp = p2.MaxMp; p2.Hp = p2.MaxHp;

            _world.SharedGold = 300000;
            _world.SpiritEnergy = 12000;
            var offers = EquipmentCatalog.BuildShopOffers(11);
            _world.BuyShopOffer(offers.First(o => o.OfferId == "shop_pet_flame_tiger"), 0);
            _world.BuyShopOffer(offers.First(o => o.OfferId == "shop_pet_frost_dragon"), 1);

            var tigBag = _world.SharedOwnedSpirits[^2];
            var drgBag = _world.SharedOwnedSpirits[^1];
            // Form 2 expressive chibi evolutions (40px stature with super clear faces!) + Form 3/1 mix
            tigBag.Level = 15; tigBag.Stage = 2; tigBag.StarLevel = 1; PetCatalog.SyncEvolutionIdentity(tigBag);
            drgBag.Level = 15; drgBag.Stage = 2; drgBag.StarLevel = 1; PetCatalog.SyncEvolutionIdentity(drgBag);

            var tig = _world.DeploySharedSpirit(0, tigBag.Id).Spirit!; tig.ReviveFlashTicks = 0; tig.InvulnTicks = 0;
            var drg = _world.DeploySharedSpirit(1, drgBag.Id).Spirit!; drg.ReviveFlashTicks = 0; drg.InvulnTicks = 0;
            tig.MaxHp = 1200f; tig.Hp = 1200f;
            drg.MaxHp = 1200f; drg.Hp = 1200f;
            _world.VisualEvents.Clear();
            _petAcquireBannerTicks = 0;
            _toastTicks = 0;

            p1.Pos = new Vec2(338f, SimulationWorld.GroundY - p1.Height); p1.Facing = 1; p1.SpiritMode = SpiritMode.Attack; p1.InvulnTicks = 999;
            p2.Pos = new Vec2(282f, SimulationWorld.GroundY - p2.Height); p2.Facing = 1; p2.SpiritMode = SpiritMode.Attack; p2.InvulnTicks = 999;

            tig.Pos = new Vec2(422f, SimulationWorld.GroundY - 18f); tig.Facing = 1;
            drg.Pos = new Vec2(396f, SimulationWorld.GroundY - 106f); drg.Facing = 1;
            tig.ActionCooldownTicks = 135; tig.BasicAttackCooldownTicks = 135;
            drg.ActionCooldownTicks = 145; drg.BasicAttackCooldownTicks = 145;

            var bossGolem = new EnemyEntity
            {
                Id = 9982, IsBoss = true, BossKind = BossKind.StoneGolem, VisualKind = MobVisualKind.Golem, Name = "巨岩领主",
                Pos = new Vec2(522f, SimulationWorld.GroundY - 68f), Width = 66f, Height = 68f,
                Hp = 26000f, MaxHp = 26000f, Atk = 135f, Def = 55f, Facing = -1,
                BossSkillCdTicks = 24, AttackCooldownTicks = 999,
                SuperArmor = true, BossPoise = 0f
            };
            _world.Enemies.Add(bossGolem);

            _camX = _prevCamX = 0f;
            _world.SyncCameraX(0f);
            _previewWorldZoom = 1.92f;
            _previewWorldFocus = new Vector2(462f, 526f);
            return;
        }

        // Keep pets positioned clearly in the arena before hits land so nothing overlaps the heroes
        if (_world.Players.Count >= 2 && _world.Players[1].ActiveSpirit != null)
        {
            var drg = _world.Players[1].ActiveSpirit!;
            if (_demoTick < 92 && drg.HurtRecoilTicks <= 0)
            {
                drg.Pos = new Vec2(MathF.Min(drg.Pos.X, 434f), SimulationWorld.GroundY - 106f);
                drg.Facing = 1;
            }
        }
        if (_world.Players.Count >= 1 && _world.Players[0].ActiveSpirit != null)
        {
            var tig = _world.Players[0].ActiveSpirit!;
            if (_demoTick < 54 && tig.HurtRecoilTicks <= 0)
            {
                // Let Tiger jog up close to X=468 right beside Stone Golem as Stone Golem raises BOTH fists high overhead!
                if (tig.Pos.X > 470f) { tig.Pos = new Vec2(470f, tig.Pos.Y); tig.Vel.X = 0f; }
                tig.InvulnTicks = 0;
            }
        }

        // At Tick 90 (right after Stone Golem finishes its 24-tick slammed-fists recovery hold!), fire an enemy frost bolt into Ice Dragon to showcase aerial pet hurt wince + sweat + dizzy stars!
        if (_demoTick == 90 && _world.Players.Count >= 2 && _world.Players[1].ActiveSpirit != null)
        {
            var drg = _world.Players[1].ActiveSpirit!;
            drg.InvulnTicks = 0;
            _world.Projectiles.Add(new ProjectileEntity
            {
                Active = true, IsEnemy = true, IsMagical = true,
                Pos = new Vec2(drg.Pos.X + 46f, drg.Pos.Y + 2f),
                Vel = new Vec2(-7.5f, 0f), Radius = 13f,
                BaseDamage = 120f, DamageMult = 1.0f, LifeTicks = 30, Style = "boss_dark_orb"
            });
        }

        if (_demoTick >= 4 && _demoTick <= 172 && _demoTick % 2 == 0)
        {
            string fPath = System.IO.Path.Combine(frameDir, $"frame_{_royalLiveFrameIdx:D3}.png");
            GetViewport().GetTexture().GetImage().SavePng(fPath);
            if (_demoTick is 16 or 40 or 58 or 66 or 98 or 148)
            {
                var tig = _world.Players[0].ActiveSpirit!;
                var drg = _world.Players[1].ActiveSpirit!;
                var boss = _world.Enemies.First(e => e.IsBoss);
                GD.Print($"[BOSS_PET_HURT_LOG] tick={_demoTick} frame={_royalLiveFrameIdx} bossY={boss.Pos.Y:F1} slamWarn={boss.BossSlamWarnTicks} hold={boss.BossPostCastHoldTicks} | tigHurt={tig.HurtRecoilTicks} tigX={tig.Pos.X:F1} | drgHurt={drg.HurtRecoilTicks} drgX={drg.Pos.X:F1}");
            }
            _royalLiveFrameIdx++;
        }

        if (_demoTick >= 174)
        {
            GD.Print($"[BOSS_PET_HURT_DONE] TOTAL_FRAMES={_royalLiveFrameIdx}");
            GetTree().Quit(0);
        }
    }



    private void RunFourDifficultiesShowcaseTick(string frameDir)
    {
        if (_demoTick == 1)
        {
            System.IO.Directory.CreateDirectory(frameDir);
            foreach (var oldF in System.IO.Directory.GetFiles(frameDir, "*.png"))
                System.IO.File.Delete(oldF);

            _selectedClass = PlayerClass.Swordsman;
            _selectedP2Class = PlayerClass.Mage;
            _coopMode = true;
            StartNewGame();
            _world.LoadChapter(0); // Start in safe town so all difficulty transitions are valid!
            _onboardingHintDismissed = true;
            _petAcquireBannerTicks = 0;
            _toastTicks = 0;

            var p1 = _world.Players[0];
            var p2 = _world.Players[1];
            p1.Level = 26; p2.Level = 26;
            _world.RecalcAllPlayerVitals();
            p1.Hp = p1.MaxHp; p1.Mp = p1.MaxMp;
            p2.Hp = p2.MaxHp; p2.Mp = p2.MaxMp;
            _world.SharedGold = 128000;
            _world.SpiritEnergy = 9000;
            var offers = EquipmentCatalog.BuildShopOffers(11);
            _world.BuyShopOffer(offers.First(o => o.OfferId == "shop_pet_flame_tiger"), 0);
            _world.BuyShopOffer(offers.First(o => o.OfferId == "shop_pet_frost_dragon"), 1);
            _world.DeploySharedSpirit(0, _world.SharedOwnedSpirits[^2].Id);
            _world.DeploySharedSpirit(1, _world.SharedOwnedSpirits[^1].Id);
            _world.VisualEvents.Clear();

            // Set realistic mid-endgame progress: Chapters 1..11 unlocked & Normal cleared on 1..11, Hard cleared on 1,2,4,5, Hell cleared on 1,2
            _world.HighestUnlockedChapter = 12;
            for (int c = 1; c <= 11; c++)
            {
                _world.EasyClearedChapters.Add(c);
                _world.ClearedChapters.Add(c);
            }
            _world.EasyClearedChapters.Add(12); // Ch.12 cleared ONLY on Easy (so Hard on Ch.12 shows "需先通关本关【普通】"!)
            foreach (int hc in new[] { 1, 2, 4, 5 }) _world.HardClearedChapters.Add(hc);
            foreach (int nc in new[] { 1, 2 }) _world.NightmareClearedChapters.Add(nc);

            _mode = ScreenMode.WorldMapModal;
            _world.IsPaused = true;
            _world.TrySetDifficulty(StageDifficulty.Easy);
            _mousePos = WorldMapArtCenters[2]; // Hover Ch.2 原色村的树林
            QueueRedraw();
            return;
        }

        // Act 1 (Ticks 4..26): Easy mode on World Map hovering Ch.2 (金币×0.80 · 掉宝×0.80)
        if (_demoTick == 28)
        {
            SendSyntheticMouseBtn(GetWorldMapDifficultyTabRect(1).GetCenter(), MouseButton.Left, true);
            SendSyntheticMouseBtn(GetWorldMapDifficultyTabRect(1).GetCenter(), MouseButton.Left, false);
            _mousePos = WorldMapArtCenters[5]; // Hover Ch.5 雾霭森林 on Normal (金币×1.00 · 掉宝×1.00)
            QueueRedraw();
        }
        // Act 2 (Ticks 28..52): Normal mode on World Map
        else if (_demoTick == 54)
        {
            SendSyntheticMouseBtn(GetWorldMapDifficultyTabRect(2).GetCenter(), MouseButton.Left, true);
            SendSyntheticMouseBtn(GetWorldMapDifficultyTabRect(2).GetCenter(), MouseButton.Left, false);
            _mousePos = WorldMapArtCenters[5]; // Hover Ch.5 雾霭森林 on Hard (金币×1.45 · 掉宝×1.25, ★ 困难已通关)
            QueueRedraw();
        }
        else if (_demoTick == 72)
        {
            _mousePos = WorldMapArtCenters[12]; // Hover Ch.12 软云坡 on Hard (only Easy cleared -> shows progressive guard!)
            QueueRedraw();
        }
        // Act 3 (Ticks 86..112): Switch to Hell mode on World Map hovering Ch.9 岩石丘陵 (金币×2.00 · 掉宝×1.50)
        else if (_demoTick == 88)
        {
            SendSyntheticMouseBtn(GetWorldMapDifficultyTabRect(3).GetCenter(), MouseButton.Left, true);
            SendSyntheticMouseBtn(GetWorldMapDifficultyTabRect(3).GetCenter(), MouseButton.Left, false);
            _mousePos = WorldMapArtCenters[9];
            QueueRedraw();
        }
        // Act 4 (Tick 116..184): Click Ch.2 in Hell Mode -> enter real combat showing top-right [地狱] badge, 狱炎精英· vanguard mob, and shower of gold & equipment drops!
        else if (_demoTick == 116)
        {
            Vector2 ch2Pt = WorldMapTrailCenters[2];
            SendSyntheticMouseBtn(ch2Pt, MouseButton.Left, true);
            SendSyntheticMouseBtn(ch2Pt, MouseButton.Left, false);
            var p1 = _world.Players[0];
            var p2 = _world.Players[1];
            p1.Pos = new Vec2(330f, SimulationWorld.GroundY - p1.Height); p1.Facing = 1;
            p2.Pos = new Vec2(265f, SimulationWorld.GroundY - p2.Height); p2.Facing = 1;
            // Bring Wave 1 monsters (including 狱炎精英· guard!) into clean striking range and lower 2 mobs' HP so killing them showers 2.0x Gold + 1.5x Loot on camera!
            int k = 0;
            foreach (var e in _world.Enemies)
            {
                e.Pos = new Vec2(455f + k * 56f, SimulationWorld.GroundY - e.Height);
                e.Facing = -1;
                if (k < 2) e.Hp = 40f;
                k++;
            }
            QueueRedraw();
        }

        if (_mode == ScreenMode.Playing && _demoTick is 124 or 142 or 160)
        {
            // Trigger 1P Heavy Slash / Whirlwind in live combat
            var p1 = _world.Players[0];
            p1.Mp = p1.MaxMp;
        }

        if (_demoTick >= 4 && _demoTick <= 184 && _demoTick % 2 == 0)
        {
            string fPath = System.IO.Path.Combine(frameDir, $"frame_{_royalLiveFrameIdx:D3}.png");
            GetViewport().GetTexture().GetImage().SavePng(fPath);
            _royalLiveFrameIdx++;
        }

        if (_demoTick >= 186)
        {
            GD.Print($"[PASS59_DIFF_DEMO_DONE] TOTAL_FRAMES={_royalLiveFrameIdx} DIFF={_world.CurrentDifficulty}");
            GetTree().Quit(0);
        }
    }

    private void RunEnemyHurtAndPetHudCaptureTick(string frameDir)
    {
        if (_demoTick == 1)
        {
            System.IO.Directory.CreateDirectory(frameDir);
            foreach (var oldF in System.IO.Directory.GetFiles(frameDir, "*.png"))
                System.IO.File.Delete(oldF);

            _selectedClass = PlayerClass.Swordsman;
            _selectedP2Class = PlayerClass.Mage;
            _coopMode = true;
            StartNewGame();
            _world.SetPetSurvivalMode(true);
            _world.LoadChapter(2);
            _world.Enemies.Clear();
            _world.Loots.Clear();
            _world.Projectiles.Clear();
            _world.OneWayPlatforms.Clear();
            _bursts.Clear();
            _floats.Clear();
            _particles.Clear();
            _onboardingHintDismissed = true;
            _petAcquireBannerTicks = 0;
            _toastTicks = 0;

            var p1 = _world.Players[0];
            var p2 = _world.Players[1];
            p1.Level = 22; p2.Level = 22;
            _world.RecalcAllPlayerVitals();
            p1.Hp = p1.MaxHp; p1.Mp = p1.MaxMp;
            p2.Hp = p2.MaxHp; p2.Mp = p2.MaxMp;
            _hudPlayerHpTrail = 1f;
            _hudPlayer2HpTrail = 1f;

            _world.SharedGold = 168500;
            _world.SpiritEnergy = 12000;
            var offers = EquipmentCatalog.BuildShopOffers(11);
            _world.BuyShopOffer(offers.First(o => o.OfferId == "shop_pet_flame_tiger"), 0);
            _world.BuyShopOffer(offers.First(o => o.OfferId == "shop_pet_frost_dragon"), 1);

            var tigBag = _world.SharedOwnedSpirits[^2];
            var drgBag = _world.SharedOwnedSpirits[^1];
            tigBag.Level = 16; tigBag.Stage = 2; tigBag.StarLevel = 2; PetCatalog.SyncEvolutionIdentity(tigBag);
            drgBag.Level = 16; drgBag.Stage = 2; drgBag.StarLevel = 2; PetCatalog.SyncEvolutionIdentity(drgBag);

            var tig = _world.DeploySharedSpirit(0, tigBag.Id).Spirit!; tig.ReviveFlashTicks = 0; tig.InvulnTicks = 0;
            var drg = _world.DeploySharedSpirit(1, drgBag.Id).Spirit!; drg.ReviveFlashTicks = 0; drg.InvulnTicks = 0;
            tig.MaxHp = 1280f; tig.Hp = 1280f;
            drg.MaxHp = 1240f; drg.Hp = 1240f;
            _hudPet1HpTrail = 1f;
            _hudPet2HpTrail = 1f;
            _world.VisualEvents.Clear();
            _petAcquireBannerTicks = 0;
            _toastTicks = 0;

            p1.Pos = new Vec2(358f, SimulationWorld.GroundY - p1.Height); p1.Facing = 1; p1.SpiritMode = SpiritMode.Attack; p1.InvulnTicks = 999;
            p2.Pos = new Vec2(288f, SimulationWorld.GroundY - p2.Height); p2.Facing = 1; p2.SpiritMode = SpiritMode.Attack; p2.InvulnTicks = 999;

            tig.Pos = new Vec2(408f, SimulationWorld.GroundY - 18f); tig.Facing = 1;
            drg.Pos = new Vec2(376f, SimulationWorld.GroundY - 102f); drg.Facing = 1;

            // Spawn 3 distinct wild mobs + 1 Stone Golem Boss in front of heroes & pets so all hit-reactions are showcased!
            _world.Enemies.Add(new EnemyEntity
            {
                Id = 9801, IsBoss = false, VisualKind = MobVisualKind.Mushroom, Name = "剧毒蘑菇",
                Pos = new Vec2(442f, SimulationWorld.GroundY - 38f), Width = 36f, Height = 38f,
                Hp = 18000f, MaxHp = 18000f, Atk = 45f, Def = 15f, Facing = -1, AttackCooldownTicks = 999
            });
            _world.Enemies.Add(new EnemyEntity
            {
                Id = 9802, IsBoss = false, VisualKind = MobVisualKind.Rabbit, Name = "狂暴野兔",
                Pos = new Vec2(502f, SimulationWorld.GroundY - 40f), Width = 36f, Height = 40f,
                Hp = 18000f, MaxHp = 18000f, Atk = 48f, Def = 15f, Facing = -1, AttackCooldownTicks = 999
            });
            _world.Enemies.Add(new EnemyEntity
            {
                Id = 9803, IsBoss = false, VisualKind = MobVisualKind.Monkey, Name = "灵猴战士",
                Pos = new Vec2(562f, SimulationWorld.GroundY - 42f), Width = 38f, Height = 42f,
                Hp = 18000f, MaxHp = 18000f, Atk = 52f, Def = 16f, Facing = -1, AttackCooldownTicks = 999
            });
            _world.Enemies.Add(new EnemyEntity
            {
                Id = 9804, IsBoss = true, BossKind = BossKind.StoneGolem, VisualKind = MobVisualKind.Golem, Name = "巨岩领主",
                Pos = new Vec2(646f, SimulationWorld.GroundY - 68f), Width = 66f, Height = 68f,
                Hp = 45000f, MaxHp = 45000f, Atk = 115f, Def = 35f, Facing = -1,
                BossSkillCdTicks = 999, AttackCooldownTicks = 999, SuperArmor = true
            });

            _camX = _prevCamX = 0f;
            _world.SyncCameraX(0f);
            _previewWorldZoom = 1.0f;
            _previewWorldFocus = Vector2.Zero;
            return;
        }

        foreach (var pl in _world.Players)
        {
            pl.Mp = pl.MaxMp;
            if (pl.ActiveSpirit != null && _demoTick < 40)
            {
                pl.ActiveSpirit.ActionCooldownTicks = 60;
                pl.ActiveSpirit.BasicAttackCooldownTicks = 60;
            }
            if (pl.PlayerIndex == 0)
            {
                if (_demoTick == 16) { pl.Pos = new Vec2(318f, pl.Pos.Y); pl.Facing = 1; }
                else if (_demoTick == 96) { pl.Pos = new Vec2(312f, pl.Pos.Y); pl.Facing = 1; }
                else if (_demoTick == 130) { pl.Pos = new Vec2(336f, pl.Pos.Y); pl.Facing = 1; }
            }
        }
        // Keep each wild mob & boss cleanly separated in its own lane so every hurt animation is 100% unobstructed!
        foreach (var e in _world.Enemies)
        {
            if (e.Dead) continue;
            e.AttackCooldownTicks = 999;
            e.Facing = -1;
            if (e.Id == 9801) e.Pos = new Vec2(Math.Clamp(e.Pos.X, 430f, 472f), e.Pos.Y);
            else if (e.Id == 9802) e.Pos = new Vec2(Math.Clamp(e.Pos.X, 492f, 534f), e.Pos.Y);
            else if (e.Id == 9803) e.Pos = new Vec2(Math.Clamp(e.Pos.X, 554f, 598f), e.Pos.Y);
            else if (e.IsBoss)
            {
                e.Pos = new Vec2(Math.Clamp(e.Pos.X, 636f, 672f), e.Pos.Y);
                e.BossSkillCdTicks = 999;
                if (_demoTick == 90)
                {
                    e.ArmorBreakTicks = 150;
                    e.ArmorBreakMaxTicks = 150;
                }
            }
        }
        // At tick 92 & 112, deliver direct heavy blows to the Boss too so its Frame-4 hurt stagger & poise-break stars shine!
        if ((_demoTick == 92 || _demoTick == 114) && _world.Players.Count >= 1)
        {
            var p1 = _world.Players[0];
            var boss = _world.Enemies.FirstOrDefault(x => x.IsBoss);
            if (boss != null)
                _world.ApplyDamageToEnemy(p1, _world.GetPlayerStats(p1), boss, isMagical: false, mult: 1.65f, isSkill: true);
        }

        // At tick 64, fire an enemy dark bolt into 1P's Flame Tiger so the top-left Pet HP bar shows live damage trail + hurt portrait wince!
        if (_demoTick == 64 && _world.Players.Count >= 1 && _world.Players[0].ActiveSpirit != null)
        {
            var tig = _world.Players[0].ActiveSpirit!;
            tig.InvulnTicks = 0;
            _world.Projectiles.Add(new ProjectileEntity
            {
                Active = true, IsEnemy = true, IsMagical = true,
                Pos = new Vec2(tig.Pos.X + 34f, tig.Pos.Y - 2f),
                Vel = new Vec2(-8.0f, 0f), Radius = 13f,
                BaseDamage = 185f, DamageMult = 1.0f, LifeTicks = 24, Style = "boss_dark_orb"
            });
        }

        if (_demoTick >= 4 && _demoTick <= 208 && _demoTick % 2 == 0)
        {
            string fPath = System.IO.Path.Combine(frameDir, $"frame_{_royalLiveFrameIdx:D3}.png");
            GetViewport().GetTexture().GetImage().SavePng(fPath);
            if (_demoTick is 22 or 34 or 60 or 72 or 96 or 110)
            {
                string enemySummary = string.Join(" | ", _world.Enemies.Select(e => $"{e.Name}:hurt={e.HurtRecoilTicks},flash={e.HitFlashTicks},dir={e.HurtDir},ab={e.ArmorBreakTicks}"));
                GD.Print($"[PASS56_DEMO_LOG] tick={_demoTick} frame={_royalLiveFrameIdx} :: {enemySummary}");
            }
            _royalLiveFrameIdx++;
        }

        if (_demoTick >= 210)
        {
            GD.Print($"[PASS56_DEMO_DONE] TOTAL_FRAMES={_royalLiveFrameIdx}");
            GetTree().Quit(0);
        }
    }

    private void RunRoyalPetsLiveCaptureTick()
    {
        string frameDir = "/working_dir/c_5237a371ff0dc7b4/artifacts/file_generation/ttl=63d/intermediate/royal_live_frames";
        if (System.Environment.GetEnvironmentVariable("SHENBING_PASS78_LIVE") == "1")
        {
            RunPass78LiveShowcaseTick("/working_dir/c_5237a371ff0dc7b4/artifacts/file_generation/ttl=63d/output");
            return;
        }
        if (System.Environment.GetEnvironmentVariable("SHENBING_FOUR_DIFF_DEMO") == "1")
        {
            RunFourDifficultiesShowcaseTick(frameDir);
            return;
        }
        if (System.Environment.GetEnvironmentVariable("SHENBING_ENEMY_HURT_HUD_DEMO") == "1")
        {
            RunEnemyHurtAndPetHudCaptureTick(frameDir);
            return;
        }
        if (System.Environment.GetEnvironmentVariable("SHENBING_BOSS_PET_HURT_DEMO") == "1")
        {
            RunBossSlamAndPetHurtCaptureTick(frameDir);
            return;
        }
        if (_demoTick == 1)
        {
            System.IO.Directory.CreateDirectory(frameDir);
            foreach (var oldF in System.IO.Directory.GetFiles(frameDir, "*.png"))
                System.IO.File.Delete(oldF);

            _selectedClass = PlayerClass.Swordsman;
            _selectedP2Class = PlayerClass.Mage;
            _coopMode = true;
            StartNewGame();
            _world.LoadChapter(1);
            _world.Enemies.Clear();
            _world.Loots.Clear();
            _world.Projectiles.Clear();
            _world.OneWayPlatforms.Clear();
            _bursts.Clear();
            _floats.Clear();
            _particles.Clear();
            _onboardingHintDismissed = true;
            _petAcquireBannerTicks = 0;
            _toastTicks = 0;

            // Keep wave active (no GO prompt / clear banner) by placing a sentinel far outside the 480px pet zone
            var farSentinel = new EnemyEntity
            {
                Id = 9980, Name = "远方哨兵",
                Pos = new Vec2(2450f, SimulationWorld.GroundY - 36f), Width = 34f, Height = 36f,
                Hp = 99999f, MaxHp = 99999f, AttackCooldownTicks = 99999
            };
            _world.Enemies.Add(farSentinel);

            var p1 = _world.Players[0];
            var p2 = _world.Players[1];
            p1.Level = 25; p1.SkillLevels = new[] { 5, 5, 5, 5 };
            p2.Level = 25; p2.SkillLevels = new[] { 5, 5, 5, 5 };

            var gs = EquipmentCatalog.CreateWeapon(WeaponCategory.Greatsword, Rarity.Legend, 10, addAffixes: false); gs.EnhanceLevel = 9;
            var staff = EquipmentCatalog.CreateDragonChargeStaff(10); staff.EnhanceLevel = 9;
            var h1 = EquipmentCatalog.CreateArmor(EquipSlot.Helmet, ArmorClass.Heavy, Rarity.Epic, 9, _world.Rng, "sky_knight");
            var a1 = EquipmentCatalog.CreateArmor(EquipSlot.Armor, ArmorClass.Heavy, Rarity.Epic, 9, _world.Rng, "sky_knight");
            var h2 = EquipmentCatalog.CreateArmor(EquipSlot.Helmet, ArmorClass.Cloth, Rarity.Epic, 9, _world.Rng, "frost_mystic");
            var a2 = EquipmentCatalog.CreateArmor(EquipSlot.Armor, ArmorClass.Cloth, Rarity.Epic, 9, _world.Rng, "frost_mystic");
            _world.SharedInventory.AddRange(new[] { gs, staff, h1, a1, h2, a2 });
            _world.EquipFromSharedBag(0, gs.Uuid, EquipSlot.Weapon, false);
            _world.EquipFromSharedBag(0, h1.Uuid, EquipSlot.Helmet, false);
            _world.EquipFromSharedBag(0, a1.Uuid, EquipSlot.Armor, false);
            _world.EquipFromSharedBag(1, staff.Uuid, EquipSlot.Weapon, false);
            _world.EquipFromSharedBag(1, h2.Uuid, EquipSlot.Helmet, false);
            _world.EquipFromSharedBag(1, a2.Uuid, EquipSlot.Armor, false);
            _world.RecalcAllPlayerVitals();
            p1.Hp = p1.MaxHp; p1.Mp = p1.MaxMp;
            p2.Hp = p2.MaxHp; p2.Mp = p2.MaxMp;

            _world.SharedGold = 300000;
            _world.SpiritEnergy = 12000;
            var offers = EquipmentCatalog.BuildShopOffers(11);
            var tigOffer = offers.First(o => o.OfferId == "shop_pet_flame_tiger");
            var drgOffer = offers.First(o => o.OfferId == "shop_pet_frost_dragon");
            _world.BuyShopOffer(tigOffer, 0);
            _world.BuyShopOffer(drgOffer, 1);

            var tigBag = _world.SharedOwnedSpirits[^2];
            var drgBag = _world.SharedOwnedSpirits[^1];
            // Form 3 赤炎猛虎王 (bold orange tiger stripes, super recognizable running silhouette!) + Form 4 天穹冰霜龙皇 (grand soaring frost wings!)
            tigBag.Level = 22; tigBag.Stage = 3; tigBag.StarLevel = 2; PetCatalog.SyncEvolutionIdentity(tigBag);
            drgBag.Level = 25; drgBag.Stage = 3; drgBag.StarLevel = 3; PetCatalog.SyncEvolutionIdentity(drgBag);

            var tig = _world.DeploySharedSpirit(0, tigBag.Id).Spirit!; tig.ReviveFlashTicks = 0;
            var drg = _world.DeploySharedSpirit(1, drgBag.Id).Spirit!; drg.ReviveFlashTicks = 0;
            _world.VisualEvents.Clear();
            _petAcquireBannerTicks = 0;
            _toastTicks = 0;

            p1.Pos = new Vec2(284f, SimulationWorld.GroundY - p1.Height); p1.Facing = 1; p1.SpiritMode = SpiritMode.Attack;
            p2.Pos = new Vec2(252f, SimulationWorld.GroundY - p2.Height); p2.Facing = 1; p2.SpiritMode = SpiritMode.Attack;

            // Tiger starts at X=332 -> walks calmly at ~1.5 px/tick to tx=390 (58px relaxed stroll), then rests in Mode 0 ("停一停")
            tig.Pos = new Vec2(332f, SimulationWorld.GroundY - 18f);
            tig.Facing = 1;
            tig.TigerGaitMode = 1;
            tig.TigerStrollOffsetX = 140f; // baseFollowX = 250 -> target tx = 390
            tig.TigerStrollPhaseTicks = 56;

            // Start Ice Dragon hovering calmly right near 2P's follow spot (X=196 -> 186) so it hovers naturally without backtracking!
            drg.Pos = new Vec2(196f, SimulationWorld.GroundY - 122f);
            drg.Facing = 1;
            _camX = _prevCamX = 0f;
            _world.SyncCameraX(0f);
            _previewWorldZoom = 1.62f;
            _previewWorldFocus = new Vector2(430f, 520f);
            return;
        }

        if (_demoTick < 104 && _world.Players.Count >= 2 && _world.Players[1].ActiveSpirit != null)
        {
            var drg = _world.Players[1].ActiveSpirit!;
            drg.Vel.Y *= 0.25f;
            drg.Pos = new Vec2(drg.Pos.X, SimulationWorld.GroundY - 120f + MathF.Sin(_demoTick * 0.025f) * 1.4f);
            drg.Facing = 1;
        }

        if (_demoTick == 104)
        {
            var tig = _world.Players[0].ActiveSpirit!;
            var drg = _world.Players[1].ActiveSpirit!;
            tig.ActionCooldownTicks = 0;
            tig.BasicAttackCooldownTicks = 30;
            drg.ActionCooldownTicks = 0;
            drg.BasicAttackCooldownTicks = 180;

            var vanguard = new EnemyEntity
            {
                Id = 9981, Name = "黑曜石卫", VisualKind = MobVisualKind.Golem,
                Pos = new Vec2(tig.Pos.X + 246f, SimulationWorld.GroundY - 44f), Width = 40f, Height = 44f,
                Hp = 16000f, MaxHp = 16000f, Def = 45f, Facing = -1, AttackCooldownTicks = 999
            };
            var bossTarget = new EnemyEntity
            {
                Id = 9982, IsBoss = true, BossKind = BossKind.StoneGolem, Name = "巨岩领主",
                Pos = new Vec2(tig.Pos.X + 316f, SimulationWorld.GroundY - 68f), Width = 66f, Height = 68f,
                Hp = 24000f, MaxHp = 24000f, Def = 60f, Facing = -1, AttackCooldownTicks = 999,
                SuperArmor = true, BossPoise = 80f
            };
            _world.Enemies.Add(vanguard);
            _world.Enemies.Add(bossTarget);
        }

        // Smoothly pan to combat arena by Tick 156 and hold camera steady throughout stationary cast & post-cast flight!
        if (_world.Players.Count >= 2 && _world.Players[0].ActiveSpirit != null && _world.Players[1].ActiveSpirit != null)
        {
            float targetFocusX = _demoTick < 104 ? 415f : 525f;
            float camAlpha = _demoTick < 156 ? 0.12f : 0.0f;
            _previewWorldFocus = new Vector2(camAlpha > 0f ? Mathf.Lerp(_previewWorldFocus.X, targetFocusX, camAlpha) : _previewWorldFocus.X, 520f);
        }

        if (_demoTick >= 4 && _demoTick <= 276 && _demoTick % 2 == 0)
        {
            string fPath = System.IO.Path.Combine(frameDir, $"frame_{_royalLiveFrameIdx:D3}.png");
            GetViewport().GetTexture().GetImage().SavePng(fPath);
            if (_demoTick is 16 or 72 or 132 or 162 or 184 or 212 or 256)
            {
                var tig = _world.Players[0].ActiveSpirit!;
                var drg = _world.Players[1].ActiveSpirit!;
                GD.Print($"[ROYAL_LIVE_LOG] tick={_demoTick} frame={_royalLiveFrameIdx} tigMode={tig.TigerGaitMode} tigX={tig.Pos.X:F1} tigVx={tig.Vel.X:F2} tigAnim={tig.ActionAnimKind}:{tig.ActionAnimTicks} drgX={drg.Pos.X:F1} drgVx={drg.Vel.X:F2} drgPhase={drg.WalkPhase:F2} drgAnim={drg.ActionAnimKind}:{drg.ActionAnimTicks}");
            }
            _royalLiveFrameIdx++;
        }

        if (_demoTick >= 278)
        {
            GD.Print($"[ROYAL_PETS_LIVE_DONE] TOTAL_FRAMES={_royalLiveFrameIdx}");
            GetTree().Quit(0);
        }
    }

    private void RunGearAuditTick()
    {
        _gearAuditTick++;
        if (_pass49VerifyMode)
        {
            RunPass49VerifyTick("/working_dir/c_5237a371ff0dc7b4/artifacts/file_generation/ttl=63d/output");
            return;
        }
        if (_pass48VerifyMode)
        {
            RunPass48VerifyTick("/working_dir/c_5237a371ff0dc7b4/artifacts/file_generation/ttl=63d/output");
            return;
        }
        if (_pass47VerifyMode)
        {
            RunPass47VerifyTick("/working_dir/c_5237a371ff0dc7b4/artifacts/file_generation/ttl=63d/output");
            return;
        }
        if (_pass45VerifyMode)
        {
            RunPass45VerifyTick("/working_dir/c_5237a371ff0dc7b4/artifacts/file_generation/ttl=63d/output");
            return;
        }
        if (_pass44VerifyMode)
        {
            RunPass44VerifyTick("/working_dir/c_5237a371ff0dc7b4/artifacts/file_generation/ttl=63d/output");
            return;
        }
        if (_pass43VerifyMode)
        {
            RunPass43VerifyTick("/working_dir/c_5237a371ff0dc7b4/artifacts/file_generation/ttl=63d/output");
            return;
        }
        if (_pass42VfxVerifyMode)
        {
            RunPass42VfxVerifyTick("/working_dir/c_5237a371ff0dc7b4/artifacts/file_generation/ttl=63d/output");
            return;
        }
        if (_pass41VerifyMode)
        {
            RunPass41VerifyTick("/working_dir/c_5237a371ff0dc7b4/artifacts/file_generation/ttl=63d/output");
            return;
        }
        if (_pass40MapVerifyMode)
        {
            RunPass40MapVerifyTick("/working_dir/c_5237a371ff0dc7b4/artifacts/file_generation/ttl=63d/output");
            return;
        }
        if (_pass39VerifyMode)
        {
            RunPass39VerifyTick("/working_dir/c_5237a371ff0dc7b4/artifacts/file_generation/ttl=63d/output");
            return;
        }
        if (_pass17PreviewMode)
        {
            RunPass17PreviewTick("/working_dir/c_5237a371ff0dc7b4/artifacts/file_generation/ttl=63d/intermediate/pass17_previews");
            return;
        }
        string outDir = "/working_dir/c_5237a371ff0dc7b4/artifacts/file_generation/ttl=63d/output";
        System.IO.Directory.CreateDirectory(outDir);

        if (_gearAuditTick == 2)
        {
            RunFullCircuitAutomatedChecks();
            // Prepare Scene 1: 1P Swordsman with 1H Sword + Shield + Full Heavy Sky Knight Set
            _selectedClass = PlayerClass.Swordsman;
            _coopMode = false;
            StartNewGame();
            _world.LoadChapter(1);
            var p0 = _world.Players[0];
            var sw = EquipmentCatalog.CreateWeapon(WeaponCategory.Sword, Rarity.Legend, 6, _world.Rng); sw.LevelReq = 1;
            var sh = EquipmentCatalog.CreateWeapon(WeaponCategory.Shield, Rarity.Legend, 6, _world.Rng); sh.LevelReq = 1;
            var h  = EquipmentCatalog.CreateArmor(EquipSlot.Helmet, ArmorClass.Heavy, Rarity.Epic, 4, _world.Rng, "sky_knight"); h.LevelReq = 1;
            var a  = EquipmentCatalog.CreateArmor(EquipSlot.Armor,  ArmorClass.Heavy, Rarity.Epic, 4, _world.Rng, "sky_knight"); a.LevelReq = 1;
            var c  = EquipmentCatalog.CreateArmor(EquipSlot.Cape,   ArmorClass.Heavy, Rarity.Epic, 4, _world.Rng, "sky_knight"); c.LevelReq = 1;
            var b  = EquipmentCatalog.CreateArmor(EquipSlot.Boots,  ArmorClass.Heavy, Rarity.Epic, 4, _world.Rng, "sky_knight"); b.LevelReq = 1;
            p0.Inventory.AddRange(new[] { sw, sh, h, a, c, b });
            _world.EquipFromSharedBag(0, sw.Uuid, EquipSlot.Weapon, false);
            _world.EquipFromSharedBag(0, sh.Uuid, EquipSlot.Weapon, true);
            _world.EquipFromSharedBag(0, h.Uuid, EquipSlot.Helmet, false);
            _world.EquipFromSharedBag(0, a.Uuid, EquipSlot.Armor, false);
            _world.EquipFromSharedBag(0, c.Uuid, EquipSlot.Cape, false);
            _world.EquipFromSharedBag(0, b.Uuid, EquipSlot.Boots, false);
            _mode = ScreenMode.BagModal;
            _bagViewPlayer = 0;
            _bagTab = 0;
            _bagPage = 0;
            _hoverItem = null;
            _petAcquireBannerTicks = 0;
            QueueRedraw();
        }
        else if (_gearAuditTick == 6)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/audit_01_sw_sword_shield.png");
            // Scene 2: Swordsman with 2H DualBlades + 4pc Blood Shadow Light Set
            var p0 = _world.Players[0];
            var db = EquipmentCatalog.CreateWeapon(WeaponCategory.DualBlades, Rarity.Legend, 6, _world.Rng); db.LevelReq = 1;
            var h  = EquipmentCatalog.CreateArmor(EquipSlot.Helmet, ArmorClass.Light, Rarity.Epic, 4, _world.Rng, "blood_shadow"); h.LevelReq = 1;
            var a  = EquipmentCatalog.CreateArmor(EquipSlot.Armor,  ArmorClass.Light, Rarity.Epic, 4, _world.Rng, "blood_shadow"); a.LevelReq = 1;
            var c  = EquipmentCatalog.CreateArmor(EquipSlot.Cape,   ArmorClass.Light, Rarity.Epic, 4, _world.Rng, "blood_shadow"); c.LevelReq = 1;
            var b  = EquipmentCatalog.CreateArmor(EquipSlot.Boots,  ArmorClass.Light, Rarity.Epic, 4, _world.Rng, "blood_shadow"); b.LevelReq = 1;
            p0.Inventory.AddRange(new[] { db, h, a, c, b });
            _world.EquipFromSharedBag(0, db.Uuid, EquipSlot.Weapon, false);
            _world.EquipFromSharedBag(0, h.Uuid, EquipSlot.Helmet, false);
            _world.EquipFromSharedBag(0, a.Uuid, EquipSlot.Armor, false);
            _world.EquipFromSharedBag(0, c.Uuid, EquipSlot.Cape, false);
            _world.EquipFromSharedBag(0, b.Uuid, EquipSlot.Boots, false);
            QueueRedraw();
        }
        else if (_gearAuditTick == 10)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/audit_02_sw_dualblades_light.png");
            // Scene 3: Swordsman with 1H Sword + Banner (Off-Hand) + Sky Knight
            var p0 = _world.Players[0];
            var sw = EquipmentCatalog.CreateWeapon(WeaponCategory.Sword, Rarity.Rare, 4, _world.Rng); sw.LevelReq = 1;
            var bn = EquipmentCatalog.CreateWeapon(WeaponCategory.Banner, Rarity.Legend, 6, _world.Rng); bn.LevelReq = 1;
            p0.Inventory.AddRange(new[] { sw, bn });
            _world.EquipFromSharedBag(0, sw.Uuid, EquipSlot.Weapon, false);
            _world.EquipFromSharedBag(0, bn.Uuid, EquipSlot.Weapon, true);
            QueueRedraw();
        }
        else if (_gearAuditTick == 14)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/audit_03_sw_banner.png");
            // Scene 4: 1P Mage with 1H Wand + Eternal Tome + 4pc Blazing Mage Cloth Set
            _selectedClass = PlayerClass.Mage;
            _coopMode = false;
            StartNewGame();
            _world.LoadChapter(1);
            var p0 = _world.Players[0];
            var wd = EquipmentCatalog.CreateWeapon(WeaponCategory.Wand, Rarity.Legend, 6, _world.Rng); wd.LevelReq = 1;
            var tm = EquipmentCatalog.CreateWeapon(WeaponCategory.Tome, Rarity.Legend, 6, _world.Rng); tm.LevelReq = 1;
            var h  = EquipmentCatalog.CreateArmor(EquipSlot.Helmet, ArmorClass.Cloth, Rarity.Epic, 4, _world.Rng, "blazing_mage"); h.LevelReq = 1;
            var a  = EquipmentCatalog.CreateArmor(EquipSlot.Armor,  ArmorClass.Cloth, Rarity.Epic, 4, _world.Rng, "blazing_mage"); a.LevelReq = 1;
            var c  = EquipmentCatalog.CreateArmor(EquipSlot.Cape,   ArmorClass.Cloth, Rarity.Epic, 4, _world.Rng, "blazing_mage"); c.LevelReq = 1;
            var b  = EquipmentCatalog.CreateArmor(EquipSlot.Boots,  ArmorClass.Cloth, Rarity.Epic, 4, _world.Rng, "blazing_mage"); b.LevelReq = 1;
            p0.Inventory.AddRange(new[] { wd, tm, h, a, c, b });
            _world.EquipFromSharedBag(0, wd.Uuid, EquipSlot.Weapon, false);
            _world.EquipFromSharedBag(0, tm.Uuid, EquipSlot.Weapon, true);
            _world.EquipFromSharedBag(0, h.Uuid, EquipSlot.Helmet, false);
            _world.EquipFromSharedBag(0, a.Uuid, EquipSlot.Armor, false);
            _world.EquipFromSharedBag(0, c.Uuid, EquipSlot.Cape, false);
            _world.EquipFromSharedBag(0, b.Uuid, EquipSlot.Boots, false);
            _mode = ScreenMode.BagModal;
            _bagViewPlayer = 0;
            _bagTab = 0;
            _bagPage = 0;
            _hoverItem = null;
            QueueRedraw();
        }
        else if (_gearAuditTick == 18)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/audit_04_mage_wand_tome_blazing.png");
            // Scene 5: Mage with 2H Eclipse Scythe + 4pc Frost Mystic Cloth Set
            var p0 = _world.Players[0];
            var sc = EquipmentCatalog.CreateWeapon(WeaponCategory.Scythe, Rarity.Legend, 6, _world.Rng); sc.LevelReq = 1;
            var h  = EquipmentCatalog.CreateArmor(EquipSlot.Helmet, ArmorClass.Cloth, Rarity.Epic, 4, _world.Rng, "frost_mystic"); h.LevelReq = 1;
            var a  = EquipmentCatalog.CreateArmor(EquipSlot.Armor,  ArmorClass.Cloth, Rarity.Epic, 4, _world.Rng, "frost_mystic"); a.LevelReq = 1;
            var c  = EquipmentCatalog.CreateArmor(EquipSlot.Cape,   ArmorClass.Cloth, Rarity.Epic, 4, _world.Rng, "frost_mystic"); c.LevelReq = 1;
            var b  = EquipmentCatalog.CreateArmor(EquipSlot.Boots,  ArmorClass.Cloth, Rarity.Epic, 4, _world.Rng, "frost_mystic"); b.LevelReq = 1;
            p0.Inventory.AddRange(new[] { sc, h, a, c, b });
            _world.EquipFromSharedBag(0, sc.Uuid, EquipSlot.Weapon, false);
            _world.EquipFromSharedBag(0, h.Uuid, EquipSlot.Helmet, false);
            _world.EquipFromSharedBag(0, a.Uuid, EquipSlot.Armor, false);
            _world.EquipFromSharedBag(0, c.Uuid, EquipSlot.Cape, false);
            _world.EquipFromSharedBag(0, b.Uuid, EquipSlot.Boots, false);
            QueueRedraw();
        }
        else if (_gearAuditTick == 22)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/audit_05_mage_scythe_frost.png");
            // Scene 6: Live In-World 2P Co-op Showcase (Swordsman w/ Sword+Shield+SkyKnight & Mage w/ Scythe+BlazingMage)
            _selectedClass = PlayerClass.Swordsman;
            _coopMode = true;
            StartNewGame();
            _world.LoadChapter(1);
            var p0 = _world.Players[0];
            var p1 = _world.Players[1];
            var sw = EquipmentCatalog.CreateWeapon(WeaponCategory.Sword, Rarity.Legend, 6, _world.Rng); sw.LevelReq = 1;
            var sh = EquipmentCatalog.CreateWeapon(WeaponCategory.Shield, Rarity.Legend, 6, _world.Rng); sh.LevelReq = 1;
            var skH = EquipmentCatalog.CreateArmor(EquipSlot.Helmet, ArmorClass.Heavy, Rarity.Epic, 4, _world.Rng, "sky_knight"); skH.LevelReq = 1;
            var sc = EquipmentCatalog.CreateWeapon(WeaponCategory.Scythe, Rarity.Legend, 6, _world.Rng); sc.LevelReq = 1;
            var bmH = EquipmentCatalog.CreateArmor(EquipSlot.Helmet, ArmorClass.Cloth, Rarity.Epic, 4, _world.Rng, "blazing_mage"); bmH.LevelReq = 1;
            p0.Inventory.AddRange(new[] { sw, sh, skH, sc, bmH });
            _world.EquipFromSharedBag(0, sw.Uuid, EquipSlot.Weapon, false);
            _world.EquipFromSharedBag(0, sh.Uuid, EquipSlot.Weapon, true);
            _world.EquipFromSharedBag(0, skH.Uuid, EquipSlot.Helmet, false);
            _world.EquipFromSharedBag(1, sc.Uuid, EquipSlot.Weapon, false);
            _world.EquipFromSharedBag(1, bmH.Uuid, EquipSlot.Helmet, false);
            p0.Pos = new Vec2(460f, SimulationWorld.GroundY - p0.Height);
            p1.Pos = new Vec2(620f, SimulationWorld.GroundY - p1.Height);
            p0.Facing = 1;
            p1.Facing = -1;
            _mode = ScreenMode.Playing;
            _world.IsPaused = false;
            _petAcquireBannerTicks = 0;
            QueueRedraw();
        }
        else if (_gearAuditTick == 26)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/audit_06_world_coop_live.png");
            GD.Print("[GEAR_AUDIT_ALL_DONE]");
            GetTree().Quit();
        }
    }

    private void RunFullCircuitAutomatedChecks()
    {
        int pass = 0, fail = 0;
        void Check(string name, bool cond, string detail = "")
        {
            if (cond) { pass++; GD.Print($"[AUDIT PASS] {name} {detail}"); }
            else      { fail++; GD.Print($"[AUDIT FAIL] {name} {detail}"); }
        }

        // Fresh 1P Swordsman world
        var w = new SimulationWorld(20261224);
        w.AddPlayer(PlayerClass.Swordsman, "测试剑士"); w.LoadChapter(1);
        w.SharedGold = 50000;
        w.SpiritEnergy = 5000;
        w.LowCrystals = 20;
        w.MidCrystals = 20;
        w.HighCrystals = 20;
        var p0 = w.Players[0];
        p0.Level = 25;

        // 1. Shop Buy -> Bag -> Same as drop & dismantleable
        var offers = EquipmentCatalog.BuildShopOffers(5);
        Check("ShopOfferCount", offers.Count >= 36, $"total={offers.Count} (Tab0={offers.Count(x=>x.TabIndex==0)}, Tab1={offers.Count(x=>x.TabIndex==1)}, Tab2={offers.Count(x=>x.TabIndex==2)})");

        var swOffer = offers.First(x => x.OfferId == "shop_w_sw_g");
        var shOffer = offers.First(x => x.OfferId == "shop_o_sh_g");
        int gBefore = w.SharedGold;
        var buySw = w.BuyShopOffer(swOffer, 0);
        var buySh = w.BuyShopOffer(shOffer, 0);
        Check("ShopBuySwordAndShield", buySw.Ok && buySh.Ok && w.SharedGold == gBefore - 720, $"goldDiff={gBefore - w.SharedGold}");

        var boughtSw = w.SharedInventory.Last(x => x.Category == WeaponCategory.Sword);
        var boughtSh = w.SharedInventory.Last(x => x.Category == WeaponCategory.Shield);
        Check("OffHandZeroSockets", boughtSh.EffectiveMaxSockets == 0, $"sockets={boughtSh.EffectiveMaxSockets}");

        // 2. Equip 1H + Off-Hand, reject main weapon in Off-Hand, reject Mage gear on Swordsman
        var eqSw = w.EquipFromSharedBag(0, boughtSw.Uuid, EquipSlot.Weapon, false);
        var eqSh = w.EquipFromSharedBag(0, boughtSh.Uuid, EquipSlot.Weapon, true);
        Check("Equip1HPlusShield", eqSw.Ok && eqSh.Ok, $"{eqSw.Message} | {eqSh.Message}");

        var extraSw = EquipmentCatalog.CreateWeapon(WeaponCategory.Sword, Rarity.Rare, 3, w.Rng);
        p0.Inventory.Add(extraSw);
        var badOff = w.EquipFromSharedBag(0, extraSw.Uuid, EquipSlot.Weapon, true);
        Check("RejectMainWeaponInOffHand", !badOff.Ok, badOff.Message);

        var mageWand = EquipmentCatalog.CreateWeapon(WeaponCategory.Wand, Rarity.Rare, 3, w.Rng);
        var mageCloth = EquipmentCatalog.CreateArmor(EquipSlot.Armor, ArmorClass.Cloth, Rarity.Epic, 3, w.Rng, "blazing_mage");
        p0.Inventory.AddRange(new[] { mageWand, mageCloth });
        Check("RejectMageWandOnSwordsman", !w.EquipFromSharedBag(0, mageWand.Uuid, EquipSlot.Weapon, false).Ok);
        Check("RejectClothArmorOnSwordsman", !w.EquipFromSharedBag(0, mageCloth.Uuid, EquipSlot.Armor, false).Ok);

        // 3. Equip 2H auto-unequips Off-Hand, and blocks Off-Hand while holding 2H
        var gs = EquipmentCatalog.CreateWeapon(WeaponCategory.Greatsword, Rarity.Rare, 3, w.Rng);
        p0.Inventory.Add(gs);
        var eqGs = w.EquipFromSharedBag(0, gs.Uuid, EquipSlot.Weapon, false);
        Check("Equip2HAutoUnequipsOffHand", eqGs.Ok && !w.IsItemEquippedByAnyPlayer(boughtSh.Uuid), eqGs.Message);
        var blockedSh = w.EquipFromSharedBag(0, boughtSh.Uuid, EquipSlot.Weapon, true);
        Check("BlockOffHandWhileHolding2H", !blockedSh.Ok, blockedSh.Message);

        // 4. Enhance (+1~+5 100%) + Socket Gems + Dismantle (100% Gem Return + 60% Crystal Refund + Exact Energy)
        var testGear = EquipmentCatalog.CreateWeapon(WeaponCategory.Sword, Rarity.Rare, 3, w.Rng);
        p0.Inventory.Add(testGear);
        bool allEnhOk = true;
        int eGold = w.SharedGold, eLow = w.LowCrystals, eMid = w.MidCrystals, eLucky = w.LuckyGems;
        for (int i = 0; i < 5; i++)
        {
            int tier = ForgeAndEconomyService.GetRequiredCrystalTier(testGear.EnhanceLevel);
            var er = tier == 1
                ? w.Forge.EnhanceWithCrystals(testGear, ref eGold, ref eLow, 1, ref eLucky, false)
                : w.Forge.EnhanceWithCrystals(testGear, ref eGold, ref eMid, 1, ref eLucky, false);
            if (!er.Success) allEnhOk = false;
        }
        w.SharedGold = eGold; w.LowCrystals = eLow; w.MidCrystals = eMid; w.LuckyGems = eLucky;
        Check("Enhance1To5Guaranteed", allEnhOk && testGear.EnhanceLevel == 5, $"lv={testGear.EnhanceLevel}");
        w.SocketGemBag["atk_1"] = (w.SocketGemBag.TryGetValue("atk_1", out int rc0) ? rc0 : 0) + 2;
        var sk1 = w.SocketGemIntoItem(testGear.Uuid, "atk_1");
        var sk2 = w.SocketGemIntoItem(testGear.Uuid, "atk_1");
        int gemsBeforeDis = w.SocketGemBag["atk_1"];
        int energyBeforeDis = w.SpiritEnergy;
        int lowBeforeDis = w.LowCrystals;
        int midBeforeDis = w.MidCrystals;
        var disRes = w.DismantleSelectedItems(new System.Collections.Generic.HashSet<string> { testGear.Uuid });
        int gemsReturned = w.SocketGemBag["atk_1"] - gemsBeforeDis;
        int energyGain = w.SpiritEnergy - energyBeforeDis;
        int crysReturned = (w.LowCrystals - lowBeforeDis) + (w.MidCrystals - midBeforeDis);
        Check("Dismantle100PctGemAnd60PctCrystal", disRes.Count == 1 && gemsReturned == 2 && energyGain == 30 && crysReturned >= 1,
            $"gemsRet={gemsReturned}, energyGain={energyGain}, crysRet={crysReturned}");

        // 5. God-Weapon Duplicate Non-Auto-Deduct & Manual Infusion (Lv.1->Lv.2 normal, Lv.2->Lv.3 manual dup)
        var gw1 = EquipmentCatalog.CreateWeapon(WeaponCategory.Greatsword, Rarity.Legend, 6, w.Rng);
        var gw2 = EquipmentCatalog.CreateWeapon(WeaponCategory.Greatsword, Rarity.Legend, 6, w.Rng);
        p0.Inventory.Add(gw1);
        p0.Inventory.Add(gw2);
        int dupCount = w.SharedInventory.Count(x => x.IsGodWeapon && x.Name == gw1.Name);
        Check("DuplicateGodWeaponNeverAutoDeducted", dupCount >= 2, $"sameNameCount={dupCount}");
        w.EquipFromSharedBag(0, gw1.Uuid, EquipSlot.Weapon, false);
        float atkLv1 = StatAggregator.Compute(p0).Atk;
        var inf1 = w.InfuseGodWeapon(gw1.Uuid, null);
        float atkLv2 = StatAggregator.Compute(p0).Atk;
        Check("GodInfuseNormalLv1To2", inf1.Ok && gw1.InfuseLevel == 2 && atkLv2 > atkLv1, $"lv={gw1.InfuseLevel}, totalAtk={atkLv1:0}->{atkLv2:0}");
        var inf2 = w.InfuseGodWeapon(gw1.Uuid, gw2.Uuid);
        bool gw2Gone = !w.SharedInventory.Any(x => x.Uuid == gw2.Uuid);
        Check("GodInfuseManualDupLv2To3", inf2.Ok && gw1.InfuseLevel == 3 && gw2Gone, $"lv={gw1.InfuseLevel}, dupConsumed={gw2Gone}");

        // 6. 5 Core Set 4-Piece Stat Activation + Save/Load Round-Trip Persistence
        var skH = EquipmentCatalog.CreateArmor(EquipSlot.Helmet, ArmorClass.Heavy, Rarity.Epic, 5, w.Rng, "sky_knight");
        var skA = EquipmentCatalog.CreateArmor(EquipSlot.Armor,  ArmorClass.Heavy, Rarity.Epic, 5, w.Rng, "sky_knight");
        var skC = EquipmentCatalog.CreateArmor(EquipSlot.Cape,   ArmorClass.Heavy, Rarity.Epic, 5, w.Rng, "sky_knight");
        var skB = EquipmentCatalog.CreateArmor(EquipSlot.Boots,  ArmorClass.Heavy, Rarity.Epic, 5, w.Rng, "sky_knight");
        p0.Inventory.AddRange(new[] { skH, skA, skC, skB });
        w.EquipFromSharedBag(0, skH.Uuid, EquipSlot.Helmet, false);
        w.EquipFromSharedBag(0, skA.Uuid, EquipSlot.Armor, false);
        w.EquipFromSharedBag(0, skC.Uuid, EquipSlot.Cape, false);
        w.EquipFromSharedBag(0, skB.Uuid, EquipSlot.Boots, false);
        var stSet = StatAggregator.Compute(p0);
        Check("SkyKnight4pcStatBoost", stSet.BlockChance >= 0.10f && stSet.MaxHp > 350f, $"block={stSet.BlockChance:P0}, hp={stSet.MaxHp:0}");

        int savedEnergy = w.SpiritEnergy;
        var save = w.ExportSaveData("1p");
        var w2 = new SimulationWorld(999);
        w2.ApplySaveData(save);
        var reloadedGw = w2.SharedInventory.FirstOrDefault(x => x.Uuid == gw1.Uuid);
        Check("SaveLoadPersistenceFull", w2.SpiritEnergy == savedEnergy && reloadedGw != null && reloadedGw.InfuseLevel == 3 && reloadedGw.Affixes.Count >= 3,
            $"energy={w2.SpiritEnergy}, gwLv={reloadedGw?.InfuseLevel}, affixes={reloadedGw?.Affixes.Count}");

        GD.Print($"[FULL_CIRCUIT_SUMMARY] PASS={pass} FAIL={fail}");
    }


    private void RunPass78LiveShowcaseTick(string outDir)
    {
        System.IO.Directory.CreateDirectory(outDir);

        // Scene 1 (Ticks 1..27): 2P Co-op running RIGHT with Stone Golem Form-3 + Water Fairy Form-3 striding forward + picking up loot (ZERO right-side loot feed!)
        if (_demoTick == 1)
        {
            _selectedClass = PlayerClass.Swordsman;
            _selectedP2Class = PlayerClass.Archer;
            _coopMode = true;
            StartNewGame();
            _world.LoadChapter(2);
            _world.Enemies.Clear();
            _world.Loots.Clear();
            _world.Projectiles.Clear();
            _onboardingHintDismissed = true;
            _petAcquireBannerTicks = 0;
            _toastTicks = 0;

            _world.Enemies.Add(new EnemyEntity
            {
                Id = 9980, Name = "远方哨兵",
                Pos = new Vec2(2450f, SimulationWorld.GroundY - 36f), Width = 34f, Height = 36f,
                Hp = 99999f, MaxHp = 99999f, AttackCooldownTicks = 99999
            });

            var p1 = _world.Players[0];
            var p2 = _world.Players[1];
            p1.Level = 22; p2.Level = 22;
            _world.RecalcAllPlayerVitals();
            p1.Hp = p1.MaxHp; p1.Mp = p1.MaxMp;
            p2.Hp = p2.MaxHp; p2.Mp = p2.MaxMp;
            p1.Pos = new Vec2(280f, SimulationWorld.GroundY - p1.Height); p1.Facing = 1;
            p2.Pos = new Vec2(500f, SimulationWorld.GroundY - p2.Height); p2.Facing = 1;

            var stBag = PetCatalog.CreateInstance(PetCatalog.All.First(s => s.LineId == "stone_golem"));
            stBag.Level = 22; stBag.Stage = 3; stBag.StarLevel = 2; PetCatalog.SyncEvolutionIdentity(stBag);
            _world.SharedOwnedSpirits.Add(stBag);
            var st = _world.DeploySharedSpirit(0, stBag.Id).Spirit!;
            st.ReviveFlashTicks = 0;
            st.Pos = new Vec2(220f, SimulationWorld.GroundY - 18f);
            st.Facing = 1;
            p1.SpiritMode = SpiritMode.Attack;

            var wtBag = PetCatalog.CreateInstance(PetCatalog.All.First(s => s.LineId == "water_fairy"));
            wtBag.Level = 22; wtBag.Stage = 3; wtBag.StarLevel = 2; PetCatalog.SyncEvolutionIdentity(wtBag);
            _world.SharedOwnedSpirits.Add(wtBag);
            var wt = _world.DeploySharedSpirit(1, wtBag.Id).Spirit!;
            wt.ReviveFlashTicks = 0;
            wt.Pos = new Vec2(440f, SimulationWorld.GroundY - 18f);
            wt.Facing = 1;
            p2.SpiritMode = SpiritMode.Attack;

            _world.Loots.Add(new LootDrop { Id = 9201, Pos = new Vec2(335f, SimulationWorld.GroundY - 14f), Kind = LootKind.Gold, GoldAmount = 180 });
            _world.Loots.Add(new LootDrop { Id = 9202, Pos = new Vec2(555f, SimulationWorld.GroundY - 14f), Kind = LootKind.HighCrystal });
            _camX = _prevCamX = 0f;
            _previewWorldZoom = 1f;
        }
        else if (_demoTick == 26)
        {
            _floats.Clear();
            var p1 = _world.Players[0];
            var p2 = _world.Players[1];
            GD.Print($"[PASS78_SHOT1] P1.Facing={p1.Facing} Pet1.Facing={p1.ActiveSpirit?.Facing} Pet1.Vx={p1.ActiveSpirit?.Vel.X:F2} | P2.Facing={p2.Facing} Pet2.Facing={p2.ActiveSpirit?.Facing} Pet2.Vx={p2.ActiveSpirit?.Vel.X:F2}");
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/shot_01_pets_forward_walk_clean_hud.png");
        }

        // Scene 2 (Ticks 31..55): Heroes turn & run LEFT — Purple Moon Form-3 + Hatchling Pebble Form-1 face LEFT (-1) and stride forward behind them!
        else if (_demoTick == 31)
        {
            _world.LoadChapter(1);
            _world.Enemies.Clear();
            _world.Loots.Clear();
            _world.Enemies.Add(new EnemyEntity
            {
                Id = 9981, Name = "远方哨兵",
                Pos = new Vec2(2450f, SimulationWorld.GroundY - 36f), Width = 34f, Height = 36f,
                Hp = 99999f, MaxHp = 99999f, AttackCooldownTicks = 99999
            });
            _floats.Clear();
            var p1 = _world.Players[0];
            var p2 = _world.Players[1];
            p1.Hp = p1.MaxHp; p2.Hp = p2.MaxHp;
            p1.SpiritMode = SpiritMode.Follow;
            p2.SpiritMode = SpiritMode.Follow;
            p1.Pos = new Vec2(560f, SimulationWorld.GroundY - p1.Height); p1.Facing = -1;
            p2.Pos = new Vec2(380f, SimulationWorld.GroundY - p2.Height); p2.Facing = -1;

            var mnBag = PetCatalog.CreateInstance(PetCatalog.All.First(s => s.LineId == "purple_moon"));
            mnBag.Level = 22; mnBag.Stage = 3; mnBag.StarLevel = 2; PetCatalog.SyncEvolutionIdentity(mnBag);
            _world.SharedOwnedSpirits.Add(mnBag);
            var mn = _world.DeploySharedSpirit(0, mnBag.Id).Spirit!;
            mn.ReviveFlashTicks = 0;
            mn.Pos = new Vec2(620f, SimulationWorld.GroundY - 18f);
            mn.Facing = -1;

            var pebBag = PetCatalog.CreateInstance(PetCatalog.All.First(s => s.LineId == "stone_golem"));
            pebBag.Level = 2; pebBag.Stage = 1; pebBag.StarLevel = 0; PetCatalog.SyncEvolutionIdentity(pebBag);
            _world.SharedOwnedSpirits.Add(pebBag);
            var peb = _world.DeploySharedSpirit(1, pebBag.Id).Spirit!;
            peb.ReviveFlashTicks = 0;
            peb.Pos = new Vec2(458f, SimulationWorld.GroundY - 18f);
            peb.Facing = -1;
            _toastTicks = 0;
            _camX = _prevCamX = 0f;
        }
        else if (_demoTick == 54)
        {
            _floats.Clear();
            var p1 = _world.Players[0];
            var p2 = _world.Players[1];
            GD.Print($"[PASS78_SHOT2] P1.Facing={p1.Facing} Moon.Facing={p1.ActiveSpirit?.Facing} Moon.Vx={p1.ActiveSpirit?.Vel.X:F2} | P2.Facing={p2.Facing} Pebble.Facing={p2.ActiveSpirit?.Facing} Pebble.Form={p2.ActiveSpirit?.EvolutionForm}");
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/shot_02_pets_left_stride_moon_and_pebble.png");
        }

        // Scene 3 (Ticks 58..63): World Map with realistic campaign progress (Ch.1..8, 12 cleared, Ch.9..11 open) + Hero walking along the painted valley road 8 -> 9 -> 10!
        else if (_demoTick == 58)
        {
            _world.UnlockAllStagesAndDifficulties();
            foreach (int doneCh in new[] { 1, 2, 3, 4, 5, 6, 7, 8, 12 })
            {
                _world.ClearedChapters.Add(doneCh);
            }
            _world.ClearedChapters.Remove(9);
            _world.ClearedChapters.Remove(10);
            _world.ClearedChapters.Remove(11);
            _world.CurrentChapter = 8;
            _mode = ScreenMode.WorldMapModal;
            _world.IsPaused = true;
            _toastTicks = 0;
            _mousePos = new Vector2(56f, 660f);
            TryStartWorldMapRoadWalk(8, 10);
            _mapWalkElapsed = _mapWalkDuration * 0.44f; // Right in the open southern valley road between 藤梯沼泽(8) and 岩石丘陵(9)!
            _mapUiSec = 2.5f;
            QueueRedraw();
        }
        else if (_demoTick >= 59 && _demoTick <= 61)
        {
            _mapWalkElapsed = _mapWalkDuration * 0.44f;
            QueueRedraw();
        }
        else if (_demoTick == 62)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/shot_03_worldmap_road_network_and_walking.png");
        }

        // Scene 4 (Ticks 65..76): MonkeyKing (Ch.7) on elevated stone platform actively executing 10-frame Golden-Cudgel Hurricane (case 64)!
        else if (_demoTick == 65)
        {
            _mapWalkActive = false;
            _coopMode = false;
            _selectedClass = PlayerClass.Swordsman;
            StartNewGame();
            _world.LoadChapter(7);
            _world.Enemies.Clear();
            _world.Loots.Clear();
            _world.OneWayPlatforms.Clear();
            _world.OneWayPlatforms.Add(new Rect2D(340f, 420f, 380f, 16f));
            _onboardingHintDismissed = true;
            _toastTicks = 0;

            var p1 = _world.Players[0];
            p1.Level = 22; _world.RecalcAllPlayerVitals();
            p1.Hp = p1.MaxHp; p1.Mp = p1.MaxMp;
            p1.Pos = new Vec2(375f, 420f - p1.Height); p1.Facing = 1;

            var mk = _world.SpawnEnemy("猴精壮壮", 585f, 4400f, isBoss: true, BossKind.MonkeyKing, MobVisualKind.Monkey);
            mk.BossPhase = 2;
            mk.BossEnragedOnce = true;
            mk.BossEnrageTicks = 240;
            mk.Pos = new Vec2(585f, 420f - mk.Height);
            mk.Facing = -1;
            mk.BossCastWindupTicks = 2;
            mk.BossPendingSkillCode = 64; // Directly fire Golden-Cudgel Hurricane on the elevated platform!
            _mode = ScreenMode.Playing;
            _world.IsPaused = false;
            _bossPhase2BannerTicks = 0;
            _camX = _prevCamX = 0f;
        }
        else if (_demoTick == 73)
        {
            _bossPhase2BannerTicks = 0;
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/shot_04_boss_monkey_platform_hurricane.png");
        }

        // Scene 5 (Ticks 75..94): BaDaLu (Ch.4) Tribal Golden Sky-Totem Pillars (MeteorStyle == 3) + Sun-Totem Volley!
        else if (_demoTick == 75)
        {
            ResetPresentationFx();
            _world.LoadChapter(4);
            _world.Enemies.Clear();
            _world.Loots.Clear();
            var p1 = _world.Players[0];
            p1.Level = 22; _world.RecalcAllPlayerVitals();
            p1.Hp = p1.MaxHp; p1.Mp = p1.MaxMp;
            p1.Pos = new Vec2(350f, SimulationWorld.GroundY - p1.Height); p1.Facing = 1;

            var bd = _world.SpawnEnemy("吧嗒路", 640f, 3400f, isBoss: true, BossKind.BaDaLu, MobVisualKind.Treant);
            bd.BossPhase = 2;
            bd.Pos = new Vec2(640f, SimulationWorld.GroundY - bd.Height);
            bd.Facing = -1;
            bd.BossSkillCount = 3;
            bd.BossHealChannelCdTicks = 999;
            bd.BossCastWindupTicks = 2;
            bd.BossPendingSkillCode = 32;
            _bossPhase2BannerTicks = 0;
            _toastTicks = 0;
            _camX = _prevCamX = 0f;
        }
        else if (_demoTick == 88)
        {
            var bd = _world.Enemies.FirstOrDefault(x => x.IsBoss);
            if (bd != null) { bd.BossCastWindupTicks = 2; bd.BossPendingSkillCode = 31; }
        }
        else if (_demoTick == 95)
        {
            _bossPhase2BannerTicks = 0;
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/shot_05_boss_badalu_sky_totem_pillars.png");
        }

        // Scene 6 (Ticks 97..114): ElementalLord (Ch.11) Tri-Elemental Convergence Cataclysm (case 93)!
        else if (_demoTick == 97)
        {
            ResetPresentationFx();
            _world.LoadChapter(11);
            _world.Enemies.Clear();
            _world.Loots.Clear();
            var p1 = _world.Players[0];
            p1.Level = 25; _world.RecalcAllPlayerVitals();
            p1.Hp = p1.MaxHp; p1.Mp = p1.MaxMp;
            p1.Pos = new Vec2(330f, SimulationWorld.GroundY - p1.Height); p1.Facing = 1;

            var el = _world.SpawnEnemy("元素领主", 730f, 5200f, isBoss: true, BossKind.ElementalLord, MobVisualKind.Elemental);
            el.BossPhase = 2;
            el.Pos = new Vec2(730f, SimulationWorld.GroundY - el.Height);
            el.Facing = -1;
            el.BossCastWindupTicks = 2;
            el.BossPendingSkillCode = 93;
            _bossPhase2BannerTicks = 0;
            _toastTicks = 0;
            _camX = _prevCamX = 0f;
        }
        else if (_demoTick == 113)
        {
            _bossPhase2BannerTicks = 0;
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/shot_06_boss_elemental_tri_cataclysm.png");
            GD.Print("[PASS78_LIVE_ALL_6_SCREENSHOTS_CAPTURED]");
            GetTree().Quit(0);
        }
    }
}
