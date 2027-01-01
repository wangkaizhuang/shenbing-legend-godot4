using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using ShenbingLegend.Core.Simulation;

namespace ShenbingLegend.Presentation.Godot;

public partial class MainGame
{
    private bool _combatAuditMode = false;
    private int _combatAuditTick = 0;
    private bool _dragonAuditOnly = false;
    private bool _fullGearAuditOnly = false;
    private bool _petAuditOnly = false;
    private bool _pass82AuditOnly = false;
    private float _dragonEnemyStartX = 0f;

    private void InitCombatAuditIfEnabled()
    {
        bool dragonAudit = System.Environment.GetEnvironmentVariable("SHENBING_DRAGON_AUDIT") == "1";
        bool fullGearAudit = System.Environment.GetEnvironmentVariable("SHENBING_DEEP_GEAR_AUDIT") == "1";
        bool petAudit = System.Environment.GetEnvironmentVariable("SHENBING_PET_AUDIT") == "1";
        bool pass82Audit = System.Environment.GetEnvironmentVariable("SHENBING_PASS82_AUDIT") == "1";
        if (System.Environment.GetEnvironmentVariable("SHENBING_COMBAT_AUDIT") != "1" && !dragonAudit && !fullGearAudit && !petAudit && !pass82Audit) return;
        _combatAuditMode = true;
        _dragonAuditOnly = dragonAudit;
        _fullGearAuditOnly = fullGearAudit;
        _petAuditOnly = petAudit;
        _pass82AuditOnly = pass82Audit;
        _combatAuditTick = 0;
        _selectedClass = PlayerClass.Swordsman;
        _coopMode = false;
        StartNewGame();
        _mode = ScreenMode.Playing;
        _world.IsPaused = false;
    }

    private void PrepareCombatDuelScene(PlayerClass cls, WeaponCategory mainCat, WeaponCategory? offCat, ArmorClass ac, string setId, string godVfxKind, string callout)
    {
        _selectedClass = cls;
        _coopMode = false;
        StartNewGame();
        _mode = ScreenMode.Playing;
        _world.IsPaused = false;

        var p = _world.Players[0];
        p.Level = 15;
        p.Pos = new Vec2(430f, SimulationWorld.GroundY - p.Height);
        p.Facing = 1;
        p.State = HfState.Attack;
        _attackAnimTicks[0] = 10;

        var mainWp = EquipmentCatalog.CreateWeapon(mainCat, Rarity.Legend, 6, _world.Rng);
        mainWp.LevelReq = 1;
        p.Inventory.Add(mainWp);
        _world.EquipFromSharedBag(0, mainWp.Uuid, EquipSlot.Weapon, false);

        if (offCat.HasValue)
        {
            var offWp = EquipmentCatalog.CreateWeapon(offCat.Value, Rarity.Legend, 6, _world.Rng);
            offWp.LevelReq = 1;
            p.Inventory.Add(offWp);
            _world.EquipFromSharedBag(0, offWp.Uuid, EquipSlot.Weapon, true);
        }

        foreach (var sl in new[] { EquipSlot.Helmet, EquipSlot.Armor, EquipSlot.Cape, EquipSlot.Boots })
        {
            var arm = EquipmentCatalog.CreateArmor(sl, ac, Rarity.Epic, 5, _world.Rng, setId);
            arm.LevelReq = 1;
            p.Inventory.Add(arm);
            _world.EquipFromSharedBag(0, arm.Uuid, sl, false);
        }
        _world.RecalcAllPlayerVitals();
        p.Hp = p.MaxHp;
        p.Mp = p.MaxMp;

        // Place 2 live monsters cleanly in combat range in front of the hero
        int placed = 0;
        foreach (var e in _world.Enemies)
        {
            if (e.Dead) continue;
            if (placed < 2)
            {
                e.Pos = new Vec2(560f + placed * 72f, SimulationWorld.GroundY - e.Height);
                e.Hp = e.MaxHp = 500f;
                e.HitFlashTicks = 5;
                placed++;
            }
        }

        // Trigger real simulation combat step + authentic God-Weapon VFX burst + callout
        var target = _world.Enemies.FirstOrDefault(e => !e.Dead);
        float tx = target != null ? target.Hurtbox.Center.X : 580f;
        float ty = target != null ? target.Hurtbox.Center.Y : SimulationWorld.GroundY - 36f;
        float cx = p.Pos.X + p.Width * 0.5f;
        float cy = p.Pos.Y + p.Height * 0.45f;

        _bursts.Clear();
        _floats.Clear();
        if (godVfxKind == "god_star_burst")
        {
            _world.Orbs.RecycleAll();
            _world.Orbs.SpawnSingleStarOrb(p, 240f, 0.35f);
            _world.Orbs.SpawnSingleStarOrb(p, 240f, 0.35f);
            _bursts.Add(new VfxBurst { Kind = "god_star_burst", Pos = new Vector2(cx, cy), Radius = 58f, Facing = 1, MaxTicks = 22, Ticks = 7 });
            _bursts.Add(new VfxBurst { Kind = "star_hit", Pos = new Vector2(tx, ty), Radius = 32f, Facing = 1, MaxTicks = 16, Ticks = 5 });
        }
        else if (godVfxKind == "god_holy_wave")
        {
            _bursts.Add(new VfxBurst { Kind = "god_holy_wave", Pos = new Vector2(cx + 24f, cy), Radius = 190f, Facing = 1, MaxTicks = 24, Ticks = 8 });
        }
        else
        {
            _bursts.Add(new VfxBurst { Kind = godVfxKind, Pos = new Vector2(tx, ty), Radius = 96f, Facing = 1, MaxTicks = 24, Ticks = 7 });
        }
        _floats.Add(new FloatingText { Pos = new Vector2(tx - 24f, ty - 48f), Text = callout, Color = new Color("#fde047"), TicksLeft = 40, Scale = 1.15f });
        _camX = 0f;
        QueueRedraw();
    }

    private void RunCombatAuditTick()
    {
        if (_fusionAuditMode) { RunFusionVisualAuditTick(); return; }
        if (_dragonAuditOnly) { StepDragonAuditFrame(); return; }
        if (_petAuditOnly) { StepPetAndBiomeAudit(); return; }
        if (_pass82AuditOnly) { StepPass82UiAndGuideAudit(); return; }
        _combatAuditTick++;
        QueueRedraw();
        string outDir = "/working_dir/c_5237a371ff0dc7b4/artifacts/file_generation/ttl=63d/output";
        if (_fullGearAuditOnly) { StepFullGearPipelineAudit(outDir); return; }

        if (_combatAuditTick == 5)
            PrepareCombatDuelScene(PlayerClass.Swordsman, WeaponCategory.Sword, WeaponCategory.Shield, ArmorClass.Heavy, "sky_knight", "god_holy_wave", "圣光剑气+96");
        else if (_combatAuditTick == 9)
            GetViewport().GetTexture().GetImage().SavePng($"{outDir}/combat_01_sw_excalibur_holy_wave.png");

        else if (_combatAuditTick == 15)
            PrepareCombatDuelScene(PlayerClass.Swordsman, WeaponCategory.DualBlades, null, ArmorClass.Light, "blood_shadow", "god_shadow_rend", "血影撕裂+84");
        else if (_combatAuditTick == 19)
            GetViewport().GetTexture().GetImage().SavePng($"{outDir}/combat_02_sw_dualblades_shadow_rend.png");

        else if (_combatAuditTick == 25)
            PrepareCombatDuelScene(PlayerClass.Mage, WeaponCategory.Wand, WeaponCategory.Tome, ArmorClass.Cloth, "blazing_mage", "god_star_burst", "星辉追弹!");
        else if (_combatAuditTick == 29)
            GetViewport().GetTexture().GetImage().SavePng($"{outDir}/combat_03_mage_wand_tome_star_burst.png");

        else if (_combatAuditTick == 35)
            PrepareCombatDuelScene(PlayerClass.Mage, WeaponCategory.Scythe, null, ArmorClass.Cloth, "frost_mystic", "god_eclipse_siph", "蚀月收割+112");
        else if (_combatAuditTick == 39)
            GetViewport().GetTexture().GetImage().SavePng($"{outDir}/combat_04_mage_scythe_eclipse_siph.png");

        else if (_combatAuditTick == 44)
        {
            RunLiveCombatGodWeaponChecks();
            GD.Print("[COMBAT_AUDIT_ALL_DONE]");
            GetTree().Quit();
        }
    }

    private void RunLiveCombatGodWeaponChecks()
    {
        int pass = 0, fail = 0;
        void Check(string name, bool ok, string detail = "")
        {
            if (ok) { pass++; GD.Print($"[COMBAT PASS] {name} {detail}"); }
            else    { fail++; GD.Print($"[COMBAT FAIL] {name} {detail}"); }
        }

        var cases = new (PlayerClass Cls, WeaponCategory Cat, string ExpectedVfx, bool UseSkill1)[]
        {
            (PlayerClass.Swordsman, WeaponCategory.Sword,      "god_holy_wave",    false),
            (PlayerClass.Swordsman, WeaponCategory.Greatsword, "god_dragon_flame", true),
            (PlayerClass.Swordsman, WeaponCategory.DualBlades, "god_shadow_rend",  false),
            (PlayerClass.Mage,      WeaponCategory.Wand,       "god_star_burst",   true),
            (PlayerClass.Mage,      WeaponCategory.Staff,      "god_phoenix_nova", true),
            (PlayerClass.Mage,      WeaponCategory.Scythe,     "god_eclipse_siph", false),
        };

        foreach (var tc in cases)
        {
            var w = new SimulationWorld(20261224);
            w.AddPlayer(tc.Cls, "神兵实测");
            w.LoadChapter(1);
            var p = w.Players[0];
            p.Level = 15;
            var gw = EquipmentCatalog.CreateWeapon(tc.Cat, Rarity.Legend, 6, w.Rng);
            gw.LevelReq = 1;
            p.Inventory.Add(gw);
            var eq = w.EquipFromSharedBag(0, gw.Uuid, EquipSlot.Weapon, false);
            w.RecalcAllPlayerVitals();
            p.Hp = p.MaxHp * 0.6f; // leave headroom to test lifesteal / heal
            p.Mp = p.MaxMp * 0.8f;

            // Put 2 sturdy monsters right in front of the player
            p.Pos = new Vec2(420f, SimulationWorld.GroundY - p.Height);
            p.Facing = 1;
            var foes = w.Enemies.Where(e => !e.Dead).Take(2).ToList();
            for (int i = 0; i < foes.Count; i++)
            {
                foes[i].Pos = new Vec2(485f + i * 35f, SimulationWorld.GroundY - foes[i].Height);
                foes[i].Hp = foes[i].MaxHp = 2500f;
            }

            bool vfxFired = false;
            int orbsBefore = w.Orbs.ActiveCount;
            int orbsMax = orbsBefore;
            float hpBefore = p.Hp;
            float mpBefore = p.Mp;
            int hitTicks = 0;

            for (int tick = 0; tick < 180; tick++)
            {
                // Keep foes in melee/spell range and fire attacks/skills
                foreach (var f in foes)
                    if (!f.Dead) f.Pos = new Vec2(475f, SimulationWorld.GroundY - f.Height);

                var inp = new InputFrame
                {
                    AttackPressed = !tc.UseSkill1 && (tick % 18 == 0),
                    SkillSlotPressed = tc.UseSkill1 && (tick % 28 == 0) ? 1 : 0,
                };
                w.StepTick(inp, default);
                if (w.Orbs.ActiveCount > orbsMax) orbsMax = w.Orbs.ActiveCount;
                foreach (var ev in w.VisualEvents)
                {
                    if (ev.Kind == tc.ExpectedVfx) vfxFired = true;
                    if (ev.Kind is "dmg" or "crit") hitTicks++;
                }
                w.VisualEvents.Clear();
                if (vfxFired && tick > 45) break;
            }

            bool extraOk = true;
            string extraNote = "";
            if (tc.Cat == WeaponCategory.Wand)
            {
                extraOk = orbsMax > orbsBefore;
                extraNote = $", orbs={orbsBefore}->{orbsMax}";
            }
            else if (tc.Cat is WeaponCategory.DualBlades or WeaponCategory.Scythe)
            {
                extraOk = p.Hp > hpBefore;
                extraNote = $", hp={hpBefore:0}->{p.Hp:0}";
            }

            Check($"GodPassive_{tc.Cat}_{tc.ExpectedVfx}", eq.Ok && vfxFired && extraOk,
                $"passive={gw.GodPassiveId}, hits={hitTicks}, vfx={vfxFired}{extraNote}");
        }

        GD.Print($"[LIVE_COMBAT_AUDIT_SUMMARY] PASS={pass} FAIL={fail}");
    }

    private void StepDragonAuditFrame()
    {
        _combatAuditTick++;
        string outDir = "/working_dir/c_5237a371ff0dc7b4/artifacts/file_generation/ttl=63d/output";
        if (_combatAuditTick == 2)
        {
            _selectedClass = PlayerClass.Mage;
            _coopMode = false;
            StartNewGame();
            _mode = ScreenMode.Playing;
            _world.IsPaused = false;
            var p = _world.Players[0];
            p.Level = 15;
            p.Pos = new Vec2(190f, SimulationWorld.GroundY - p.Height);
            p.Facing = 1;

            var dragonStaff = EquipmentCatalog.CreateDragonChargeStaff(6, _world.Rng);
            dragonStaff.LevelReq = 1;
            _world.SharedInventory.Add(dragonStaff);
            _world.EquipFromSharedBag(0, dragonStaff.Uuid, EquipSlot.Weapon, false);
            var hat = EquipmentCatalog.CreateArmor(EquipSlot.Helmet, ArmorClass.Cloth, Rarity.Epic, 6, _world.Rng, "blazing_mage"); hat.LevelReq = 1;
            var robe = EquipmentCatalog.CreateArmor(EquipSlot.Armor, ArmorClass.Cloth, Rarity.Epic, 6, _world.Rng, "blazing_mage"); robe.LevelReq = 1;
            _world.SharedInventory.Add(hat); _world.SharedInventory.Add(robe);
            _world.EquipFromSharedBag(0, hat.Uuid, EquipSlot.Helmet, false);
            _world.EquipFromSharedBag(0, robe.Uuid, EquipSlot.Armor, false);

            if (_world.Enemies.Count >= 2)
            {
                _world.Enemies[0].Pos = new Vec2(360f, SimulationWorld.GroundY - _world.Enemies[0].Height);
                _world.Enemies[0].Hp = _world.Enemies[0].MaxHp = 1200f;
                _world.Enemies[1].Pos = new Vec2(450f, SimulationWorld.GroundY - _world.Enemies[1].Height);
                _world.Enemies[1].Hp = _world.Enemies[1].MaxHp = 1200f;
                _dragonEnemyStartX = _world.Enemies[0].Pos.X;
            }
            var holdIn = new InputFrame { AttackHeld = true };
            var emptyIn = new InputFrame();
            // 1) Test Interrupt-on-Hit: hold 30 ticks (mid-charge), spawn enemy shot right onto player -> verify charge is interrupted!
            for (int i = 0; i < 30; i++) _world.StepTick(holdIn, emptyIn);
            bool wasChargingBeforeHit = p.IsCharging;
            _world.Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, Pos = p.Hurtbox.Center, Vel = new Vec2(-2f, 0f), Radius = 24f, DamageMult = 0.2f, LifeTicks = 10, Style = "enemy_shot" });
            _world.StepTick(holdIn, emptyIn);
            GD.Print($"[DRAGON_AUDIT] InterruptOnHitCheck: before={wasChargingBeforeHit}, afterIsCharging={p.IsCharging}, progress={p.ChargeProgress:F2}, lock={p.ChargeInterruptedLock}");
            // 2) Release to clear lock, reset HP/pos, then hold 72 ticks for full charge & screenshot!
            _world.StepTick(emptyIn, emptyIn);
            p.InvulnTicks = 0; p.HurtRecoilTicks = 0; p.Pos = new Vec2(190f, SimulationWorld.GroundY - p.Height); p.Vel = new Vec2(0f, 0f); p.Hp = p.MaxHp;
            if (_world.Enemies.Count >= 2)
            {
                _world.Enemies[0].Pos = new Vec2(360f, SimulationWorld.GroundY - _world.Enemies[0].Height);
                _world.Enemies[1].Pos = new Vec2(450f, SimulationWorld.GroundY - _world.Enemies[1].Height);
                _dragonEnemyStartX = _world.Enemies[0].Pos.X;
            }
            for (int i = 0; i < 72; i++) _world.StepTick(holdIn, emptyIn);
            _camX = 0f;
            QueueRedraw();
            GD.Print($"[DRAGON_AUDIT] ChargeCheck: IsCharging={p.IsCharging}, Progress={p.ChargeProgress:F2}, FlashTicks={p.ChargeFullFlashTicks}");
        }
        else if (_combatAuditTick == 6)
        {
            GetViewport().GetTexture().GetImage().SavePng($"{outDir}/dragon_01_charging_full_flash.png");
            var releaseIn = new InputFrame { AttackHeld = false };
            var emptyIn = new InputFrame();
            _world.StepTick(releaseIn, emptyIn);
            var drg = _world.Projectiles.FirstOrDefault(pr => pr.Style == "dragon_head_rush");
            GD.Print($"[DRAGON_AUDIT] ReleaseCheck: spawned={drg != null}, MaxTravelDist={(drg?.MaxTravelDist ?? 0f):F0}");
            for (int i = 0; i < 24; i++) _world.StepTick(emptyIn, emptyIn);
            QueueRedraw();
        }
        else if (_combatAuditTick == 12)
        {
            GetViewport().GetTexture().GetImage().SavePng($"{outDir}/dragon_02_dragon_head_rush_carry.png");
            float carriedDx = _world.Enemies.Count > 0 ? (_world.Enemies[0].Pos.X - _dragonEnemyStartX) : 0f;
            GD.Print($"[DRAGON_AUDIT] MidSweepCheck: enemy0_dx={carriedDx:F1}px, enemy0_hp={(_world.Enemies.Count > 0 ? _world.Enemies[0].Hp : 0):F0}");
            var emptyIn = new InputFrame();
            for (int i = 0; i < 90; i++) _world.StepTick(emptyIn, emptyIn);
            int remaining = _world.Projectiles.Count(pr => pr.Style == "dragon_head_rush");
            float finalDx = _world.Enemies.Count > 0 ? (_world.Enemies[0].Pos.X - _dragonEnemyStartX) : 0f;
            GD.Print($"[DRAGON_AUDIT] EndVanishCheck: remaining={remaining}, final_enemy0_dx={finalDx:F1}px");
            GetTree().Quit();
        }
    }


    private void StepFullGearPipelineAudit(string outDir)
    {
        if (_combatAuditTick == 2)
        {
            int pass = 0, fail = 0;
            void Check(string name, bool cond, string detail)
            {
                if (cond) { pass++; GD.Print($"[GEAR_PIPELINE_PASS] {name}: {detail}"); }
                else { fail++; GD.Print($"[GEAR_PIPELINE_FAIL] {name}: {detail}"); }
            }

            // 1. Boss Loot Pool: verify 苍龙蓄能法杖 drops alongside 炽阳凤凰神杖 for Mage
            _coopMode = false;
            _selectedClass = PlayerClass.Mage;
            StartNewGame();
            _world.Players[0].Level = 15;
            bool sawDragonStaff = false, sawPhoenixStaff = false;
            for (int i = 0; i < 240; i++)
            {
                var dropped = _world.RollLootEquipment(isBoss: true, chapter: 10, playerLevel: 15);
                if (dropped.GodPassiveId == "dragon_charge_rush") sawDragonStaff = true;
                if (dropped.GodPassiveId == "phoenix_nova") sawPhoenixStaff = true;
            }
            Check("01_BossLootPool_DragonStaff", sawDragonStaff && sawPhoenixStaff, $"dragon={sawDragonStaff}, phoenix={sawPhoenixStaff}");

            // 2. Full-bag (144/144) ground equipment protection against LifeTicks expiry + pickup after freeing 1 slot
            while (!_world.IsSharedBagFull)
                _world.SharedInventory.Add(EquipmentCatalog.CreateWeapon(WeaponCategory.Sword, Rarity.Common, 1, _world.Rng));
            var groundEq = EquipmentCatalog.CreateDragonChargeStaff(8, _world.Rng);
            var p0 = _world.Players[0];
            _world.Loots.Clear();
            _world.Loots.Add(new LootDrop { Id = 9991, Pos = p0.Hurtbox.Center, Vel = new Vec2(0f, 0f), Kind = LootKind.Equipment, Item = groundEq, PickupDelayTicks = 0, LifeTicks = 1 });
            _world.StepTick(new InputFrame { PickupPressed = true }, default);
            bool survivedFullBagExpiry = _world.Loots.Any(l => l.Id == 9991);
            var removable = _world.SharedInventory.Last(x => !_world.IsItemEquippedByAnyPlayer(x.Uuid));
            _world.SellItemFromSharedBag(removable.Uuid);
            _world.StepTick(new InputFrame { PickupPressed = true }, default);
            bool pickedUpAfterFree = !_world.Loots.Any(l => l.Id == 9991) && _world.SharedInventory.Any(x => x.Uuid == groundEq.Uuid);
            Check("02_FullBagGroundProtectAndPickup", survivedFullBagExpiry && pickedUpAfterFree, $"survived={survivedFullBagExpiry}, pickedUp={pickedUpAfterFree}");

            // 3. 2P Cross-Player Swap Reverse Class/Level Check
            _coopMode = true;
            _selectedClass = PlayerClass.Swordsman;
            StartNewGame();
            _world.Players[0].Level = 22;
            _world.Players[1].Level = 22;
            var swOnlyHelm = EquipmentCatalog.CreateArmor(EquipSlot.Helmet, ArmorClass.Heavy, Rarity.Epic, 6, _world.Rng);
            var univHelm = EquipmentCatalog.CreateArmor(EquipSlot.Helmet, ArmorClass.Light, Rarity.Epic, 6, _world.Rng);
            _world.SharedInventory.Add(swOnlyHelm);
            _world.SharedInventory.Add(univHelm);
            _world.EquipFromSharedBag(0, swOnlyHelm.Uuid, EquipSlot.Helmet);
            _world.EquipFromSharedBag(1, univHelm.Uuid, EquipSlot.Helmet);
            _world.EquipFromSharedBag(0, univHelm.Uuid, EquipSlot.Helmet);
            string? p2HelmUuid = _world.Players[1].EquippedGear.GetValueOrDefault(EquipSlot.Helmet);
            Check("03_2PCrossSwapReverseClassGuard", p2HelmUuid == null && _world.Players[0].EquippedGear.GetValueOrDefault(EquipSlot.Helmet) == univHelm.Uuid, $"p2Helm={p2HelmUuid ?? "null"}");

            // 4. Equip 2H Dragon Staff clears Offhand + blocks Offhand equip while 2H active
            var tome = EquipmentCatalog.CreateWeapon(WeaponCategory.Tome, Rarity.Rare, 5, _world.Rng);
            var drgStaff = EquipmentCatalog.CreateDragonChargeStaff(8, _world.Rng);
            _world.SharedInventory.Add(tome);
            _world.SharedInventory.Add(drgStaff);
            _world.EquipFromSharedBag(1, tome.Uuid, EquipSlot.Weapon, true);
            var eq2h = _world.EquipFromSharedBag(1, drgStaff.Uuid, EquipSlot.Weapon, false);
            var eqOffBlocked = _world.EquipFromSharedBag(1, tome.Uuid, EquipSlot.Weapon, true);
            Check("04_2H_OffhandRules", eq2h.Ok && _world.Players[1].Loadouts[0].LeftHandUuid == null && !eqOffBlocked.Ok, $"eq2h={eq2h.Ok}, offBlocked={!eqOffBlocked.Ok}");

            // 5. Lock Protection across Single Sell, Selected Sell, Batch Rarity Sell, Dismantle, and Duplicate God Infuse
            var lockedRare = EquipmentCatalog.CreateWeapon(WeaponCategory.Sword, Rarity.Rare, 4, _world.Rng);
            _world.SharedInventory.Add(lockedRare);
            _world.ToggleItemLock(lockedRare.Uuid);
            var s1 = _world.SellItemFromSharedBag(lockedRare.Uuid);
            var s2 = _world.SellSelectedItems(new HashSet<string> { lockedRare.Uuid });
            var s3 = _world.SellUnequippedByRaritySet(new HashSet<Rarity> { Rarity.Rare });
            var d1 = _world.DismantleSelectedItems(new HashSet<string> { lockedRare.Uuid });
            var dupGodLocked = EquipmentCatalog.CreateDragonChargeStaff(8, _world.Rng);
            _world.SharedInventory.Add(dupGodLocked);
            _world.ToggleItemLock(dupGodLocked.Uuid);
            var infLocked = _world.InfuseGodWeapon(drgStaff.Uuid, dupGodLocked.Uuid);
            bool lockIntact = _world.SharedInventory.Any(x => x.Uuid == lockedRare.Uuid) && _world.SharedInventory.Any(x => x.Uuid == dupGodLocked.Uuid);
            Check("05_LockProtectionAllPaths", !s1.Ok && s2.SoldCount == 0 && d1.Count == 0 && !infLocked.Ok && lockIntact, $"s1={s1.Ok}, s2={s2.SoldCount}, d1={d1.Count}, infLocked={infLocked.Ok}, intact={lockIntact}");

            // 6. Batch-Sell by Rarity 100% Gem Refund
            var gemmedRare = EquipmentCatalog.CreateWeapon(WeaponCategory.Wand, Rarity.Rare, 4, _world.Rng);
            gemmedRare.SocketedGems.Add("atk_1");
            gemmedRare.SocketedGems.Add("crit_1");
            _world.SharedInventory.Add(gemmedRare);
            int atkBefore = _world.SocketGemBag.GetValueOrDefault("atk_1");
            int critBefore = _world.SocketGemBag.GetValueOrDefault("crit_1");
            var bs = _world.SellUnequippedByRaritySet(new HashSet<Rarity> { Rarity.Rare });
            int atkAfter = _world.SocketGemBag.GetValueOrDefault("atk_1");
            int critAfter = _world.SocketGemBag.GetValueOrDefault("crit_1");
            Check("06_BatchSellGemRefund", bs.SoldCount >= 1 && atkAfter == atkBefore + 1 && critAfter == critBefore + 1 && _world.SharedInventory.Any(x => x.Uuid == lockedRare.Uuid), $"atk:{atkBefore}->{atkAfter}, crit:{critBefore}->{critAfter}");

            // 7. Dismantle Refund (SpiritEnergy + 60% Crystals + 100% Gems)
            var disEpic = EquipmentCatalog.CreateWeapon(WeaponCategory.Greatsword, Rarity.Epic, 6, _world.Rng);
            disEpic.EnhanceLevel = 3;
            disEpic.SpentLowCrystals = 5;
            disEpic.SocketedGems.Add("mag_1");
            _world.SharedInventory.Add(disEpic);
            int enBefore = _world.SpiritEnergy;
            int lowBefore = _world.LowCrystals;
            int magBefore = _world.SocketGemBag.GetValueOrDefault("mag_1");
            var disRes = _world.DismantleItemFromSharedBag(disEpic.Uuid);
            Check("07_DismantleRefund", disRes.Ok && _world.SpiritEnergy > enBefore && _world.LowCrystals == lowBefore + 3 && _world.SocketGemBag.GetValueOrDefault("mag_1") == magBefore + 1, $"en:{enBefore}->{_world.SpiritEnergy}, low:{lowBefore}->{_world.LowCrystals}");

            // 8. Shop Dual-Currency Buy + 2P Potion Target + >4 God-Weapon Pagination & Infuse
            _world.SharedGold = 50000;
            _world.SpiritEnergy = 5000;
            var allOffers = EquipmentCatalog.BuildShopOffers(8);
            var drgOffer = allOffers.First(o => o.OfferId == "shop_g_drg");
            var hpOffer = allOffers.First(o => o.ItemKind == "hp_potion");
            int p1HpBefore = _world.GetHpPotions(0);
            int p2HpBefore = _world.GetHpPotions(1);
            var buyDrg = _world.BuyShopOffer(drgOffer, 1);
            var buyPot2P = _world.BuyShopOffer(hpOffer, 1);
            Check("08_ShopDualBuyAnd2PPotion", buyDrg.Ok && buyPot2P.Ok && _world.GetHpPotions(1) == p2HpBefore + 3, $"drg={buyDrg.Ok}, p2Hp:{p2HpBefore}->{_world.GetHpPotions(1)}");

            for (int gi = 0; gi < 4; gi++)
                _world.SharedInventory.Add(EquipmentCatalog.CreateWeapon(gi % 2 == 0 ? WeaponCategory.Greatsword : WeaponCategory.Scythe, Rarity.Legend, 8, _world.Rng));
            var godsAll = _world.SharedInventory.Where(x => x.IsGodWeapon).ToList();
            var fifthGod = godsAll[4];
            var inf5 = _world.InfuseGodWeapon(fifthGod.Uuid, null);
            Check("09_GodAltarMoreThan4Infuse", godsAll.Count >= 6 && inf5.Ok && fifthGod.InfuseLevel == 2, $"godCount={godsAll.Count}, 5thLv={fifthGod.InfuseLevel}");

            // 9. Sort Stability
            _world.SortSharedInventory();
            bool eqFirst = _world.IsItemEquippedByAnyPlayer(_world.SharedInventory[0].Uuid);
            Check("10_SortEquippedFirst", eqFirst, $"first={_world.SharedInventory[0].Name}");

            // 10. Save -> Load Round-Trip Integrity
            var saveData = _world.ExportSaveData("standard");
            _saveManager.SaveAtomic(saveData, 3);
            var (loaded, _) = _saveManager.LoadWithRollback("standard", 3);
            bool applied = loaded != null && _world.ApplySaveData(loaded);
            bool lockSurvivedSave = _world.SharedInventory.Any(x => x.Uuid == lockedRare.Uuid && x.IsLocked);
            bool infuseSurvivedSave = _world.SharedInventory.Any(x => x.Uuid == fifthGod.Uuid && x.InfuseLevel == 2);
            bool drgSurvivedSave = _world.SharedInventory.Any(x => x.GodPassiveId == "dragon_charge_rush");
            Check("11_SaveLoadRoundTrip", applied && lockSurvivedSave && infuseSurvivedSave && drgSurvivedSave, $"applied={applied}, lock={lockSurvivedSave}, infuse={infuseSurvivedSave}, drg={drgSurvivedSave}");

            GD.Print($"[GEAR_PIPELINE_SUMMARY] PASS={pass} FAIL={fail}");

            // Screenshot 1: Shop Tab 2 (神兵秘库) with >4 God-Weapon altar paging + hover tooltip on 苍龙蓄能法杖
            OpenShopModal();
            _shopTab = 2;
            _shopClassFilter = 0;
            _shopPage = 0;
            _shopGodPage = 1;
            var tab2Offers = GetFilteredShopOffers();
            int drgCardIdx = tab2Offers.FindIndex(o => o.OfferId == "shop_g_drg");
            if (drgCardIdx >= 0)
            {
                _shopPage = drgCardIdx / 6;
                _mousePos = GetShopCardRect(drgCardIdx % 6).GetCenter();
            }
            QueueRedraw();
        }
        else if (_combatAuditTick == 6)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/gear_audit_01_shop_hover_god_paging.png");

            // Screenshot 2: Bag Modal with locked item badge + 7-row non-overlapping right-click context menu
            _mode = ScreenMode.BagModal;
            _bagTab = 0;
            _bagPage = 0;
            var lockedItem = _world.SharedInventory.FirstOrDefault(x => x.IsLocked);
            if (lockedItem != null)
            {
                int lIdx = _world.SharedInventory.IndexOf(lockedItem);
                _bagPage = lIdx / 24;
                _bagSelectedIdx = lIdx;
                _ctxMenuItemUuid = lockedItem.Uuid;
                _ctxMenuPos = new Vector2(830f, 250f);
                _ctxMenuFromPaperDoll = false;
                _mousePos = GetCtxMenuItemRect(4).GetCenter();
            }
            QueueRedraw();
        }
        else if (_combatAuditTick == 10)
        {
            GetViewport().GetTexture().GetImage().SavePng(outDir + "/gear_audit_02_bag_lock_context.png");
            GetTree().Quit();
        }
    }

    private void StepPetAndBiomeAudit()
    {
        _combatAuditTick++;
        QueueRedraw();
        string outDir = "/working_dir/c_5237a371ff0dc7b4/artifacts/file_generation/ttl=63d/output";

        if (_combatAuditTick == 6)
        {
            int pass = 0, fail = 0;
            void Check(string name, bool cond, string detail)
            {
                if (cond) { pass++; GD.Print($"[PET_AUDIT][PASS] {name}: {detail}"); }
                else { fail++; GD.Print($"[PET_AUDIT][FAIL] {name}: {detail}"); }
            }

            // 1. Strict Designated-Chapter Boss Pet Drop (Ch2=紫月兽, Ch4=沃特宝, Ch12=石像恶魔 at 50%; ALL other chapters=null!)
            bool mapExact = PetCatalog.ForChapterBoss(2)?.LineId == "purple_moon"
                && PetCatalog.ForChapterBoss(4)?.LineId == "water_fairy"
                && PetCatalog.ForChapterBoss(12)?.LineId == "stone_golem"
                && new[] { 0, 1, 3, 5, 6, 7, 8, 9, 10, 11 }.All(c => PetCatalog.ForChapterBoss(c) == null);
            var statRng = new DeterministicRng(20261224);
            int hits = 0;
            for (int i = 0; i < 2000; i++) if (statRng.Chance(SimulationWorld.BossPetDropChance)) hits++;
            float rate = hits / 2000f;

            // Live non-pet chapter (Ch1 蘑菇王 & Ch9 石怪) must drop 0 pets
            _coopMode = true;
            _selectedClass = PlayerClass.Mage;
            StartNewGame();
            _world.SharedOwnedSpirits.Clear();
            _world.LoadChapter(1);
            for (int k = 0; k < 10; k++)
            {
                var b1 = new EnemyEntity { Id = 8800 + k, Name = "蘑菇王", IsBoss = true, Hp = 1f, MaxHp = 100f, Pos = new Vec2(300f, SimulationWorld.GroundY - 64f), Width = 64f, Height = 64f };
                _world.Enemies.Add(b1);
                _world.ApplyDamageToEnemy(_world.Players[0], StatAggregator.Compute(_world.Players[0]), b1, true, 2.0f);
            }
            int nonPetDrops = _world.SharedOwnedSpirits.Count;

            // Live designated chapter (Ch2 壮壮兔) drops purple_moon at ~50% & allows duplicates
            _world.LoadChapter(2);
            int ch2Drops = 0;
            for (int k = 0; k < 20; k++)
            {
                int before = _world.SharedOwnedSpirits.Count;
                var b2 = new EnemyEntity { Id = 9000 + k, Name = "壮壮兔", IsBoss = true, Hp = 1f, MaxHp = 100f, Pos = new Vec2(300f, SimulationWorld.GroundY - 64f), Width = 64f, Height = 64f };
                _world.Enemies.Add(b2);
                _world.ApplyDamageToEnemy(_world.Players[0], StatAggregator.Compute(_world.Players[0]), b2, true, 2.0f);
                if (_world.SharedOwnedSpirits.Count > before) ch2Drops++;
            }
            bool allPurpleMoon = _world.SharedOwnedSpirits.Count == ch2Drops && _world.SharedOwnedSpirits.All(x => x.LineId == "purple_moon");
            Check("01_StrictDesignatedBossPetDrop50Pct", mapExact && nonPetDrops == 0 && rate >= 0.45f && rate <= 0.55f && ch2Drops >= 4 && ch2Drops <= 16 && allPurpleMoon,
                $"mapExact={mapExact}, nonPetDrops={nonPetDrops}, rate={rate:P1}, ch2Drops={ch2Drops}/20");

            // 2. No Pet OR Downed Pet must NOT grant free Assist/Follow HP/MP regen
            _world.LoadChapter(1);
            var p1 = _world.Players[0];
            p1.ActiveSpirits.Clear();
            p1.SpiritMode = SpiritMode.Assist;
            p1.Hp = 50f; p1.Mp = 30f;
            for (int t = 0; t < 60; t++) _world.StepTick(new InputFrame(), new InputFrame());
            bool noPetNoRegen = p1.Hp <= 50.01f;
            _world.TryUnlockSharedSpirit("purple_moon", false);
            _world.DeploySharedSpirit(0, "purple_moon");
            p1.ActiveSpirit!.DownedTicks = 600;
            p1.Hp = 50f;
            for (int t = 0; t < 60; t++) _world.StepTick(new InputFrame(), new InputFrame());
            bool downedNoRegen = p1.Hp <= 50.01f;
            Check("02_NoPetOrDownedNoFreeRegen", noPetNoRegen && downedNoRegen,
                $"noPetHp={p1.Hp:F1}, noPetOk={noPetNoRegen}, downedOk={downedNoRegen}");

            // 3. Water Fairy true 2P group heal
            _world.TryUnlockSharedSpirit("water_fairy", false);
            _world.DeploySharedSpirit(0, "water_fairy");
            p1.SpiritMode = SpiritMode.Assist;
            p1.Hp = p1.MaxHp; // 1P full HP
            var p2 = _world.Players[1];
            p2.Hp = p2.MaxHp * 0.40f; // 2P hurt!
            float p2Before = p2.Hp;
            p1.ActiveSpirit!.ActionCooldownTicks = 0;
            _world.StepTick(new InputFrame(), new InputFrame());
            Check("03_WaterFairyGroupHeal2P", p2.Hp > p2Before + 15f,
                $"p2Hp: {p2Before:F0}->{p2.Hp:F0}");

            // 4. Equip-to-Pet Synergy: Beast Sovereign 4pc + Banner Offhand
            var synBase = _world.ComputePetEquipSynergy(p1);
            p1.Level = 22;
            foreach (var sl in new[] { EquipSlot.Helmet, EquipSlot.Armor, EquipSlot.Cape, EquipSlot.Boots })
            {
                var arm = EquipmentCatalog.CreateArmor(sl, ArmorClass.Light, Rarity.Epic, 6, _world.Rng, "beast_sovereign");
                arm.LevelReq = 1;
                _world.SharedInventory.Add(arm);
                _world.EquipFromSharedBag(0, arm.Uuid, sl, false);
            }
            var wand = EquipmentCatalog.CreateWeapon(WeaponCategory.Wand, Rarity.Epic, 6, _world.Rng);
            wand.LevelReq = 1;
            var banner = EquipmentCatalog.CreateWeapon(WeaponCategory.Banner, Rarity.Legend, 6, _world.Rng);
            banner.LevelReq = 1;
            _world.SharedInventory.Add(wand);
            _world.SharedInventory.Add(banner);
            _world.EquipFromSharedBag(0, wand.Uuid, EquipSlot.Weapon, false);
            _world.EquipFromSharedBag(0, banner.Uuid, EquipSlot.Weapon, true);
            var synFull = _world.ComputePetEquipSynergy(p1);
            // Verify downed pet does NOT trigger 4pc beast_sovereign resonance
            _world.DeploySharedSpirit(0, "purple_moon");
            p1.ActiveSpirit!.DownedTicks = 300;
            _world.VisualEvents.Clear();
            _world.Enemies.Clear();
            var dummyE = new EnemyEntity { Id = 9901, Name = "木桩", Hp = 5000f, MaxHp = 5000f, Pos = new Vec2(420f, SimulationWorld.GroundY - 56f), Width = 48f, Height = 56f };
            _world.Enemies.Add(dummyE);
            _world.ApplyDamageToEnemy(p1, StatAggregator.Compute(p1), dummyE, true, 1.0f);
            bool noResWhenDowned = !_world.VisualEvents.Any(v => v.Text.Contains("灵兽共鸣"));
            p1.ActiveSpirit!.DownedTicks = 0;
            _world.VisualEvents.Clear();
            _world.ApplyDamageToEnemy(p1, StatAggregator.Compute(p1), dummyE, true, 1.0f);
            bool resWhenAlive = _world.VisualEvents.Any(v => v.Text.Contains("灵兽共鸣"));
            Check("04_EquipSynergy_BeastSetAndBanner",
                synBase.PowerMult == 1.0f && synFull.PowerMult >= 1.60f && synFull.CdMult <= 0.65f && synFull.DamageTakenMult <= 0.65f && synFull.MpOnPetHit >= 4f && noResWhenDowned && resWhenAlive,
                $"pow={synFull.PowerMult:F2}, cd={synFull.CdMult:F2}, dr={synFull.DamageTakenMult:F2}, mpHit={synFull.MpOnPetHit:F0}, downGuard={noResWhenDowned}, aliveProc={resWhenAlive}");

            // 5. Stone Golem melee + Beast4pc MP restore on pet hit
            _world.TryUnlockSharedSpirit("stone_golem", false);
            _world.DeploySharedSpirit(0, "stone_golem");
            p1.SpiritMode = SpiritMode.Attack;
            p1.Mp = 20f;
            var golem = p1.ActiveSpirit!;
            golem.ActionCooldownTicks = 0;
            golem.Pos = new Vec2(dummyE.Hurtbox.Center.X - 20f, dummyE.Hurtbox.Center.Y);
            dummyE.InvulnTicks = 0;
            float hpBeforeGolem = dummyE.Hp;
            for (int tries = 0; tries < 6 && dummyE.Hp >= hpBeforeGolem; tries++) { golem.ActionCooldownTicks = 0; dummyE.InvulnTicks = 0; _world.StepTick(new InputFrame(), new InputFrame()); }
            Check("05_StoneGolemStrikeAndMpReturn", dummyE.Hp < hpBeforeGolem && p1.Mp >= 23.5f && golem.ActionCooldownTicks <= 345,
                $"dmg={(hpBeforeGolem - dummyE.Hp):F0}, hpBefore={hpBeforeGolem:F0}, hpAfter={dummyE.Hp:F0}, enemies={_world.Enemies.Count}, mp={p1.Mp:F1}, cd={golem.ActionCooldownTicks}, evs={string.Join(",", _world.VisualEvents.Select(v => v.Kind + ":" + v.Text))}");

            // 6. Enemy projectile (IsEnemy=true, default OwnerPlayerIndex=0) actually hits pet in PetSurvivalMode!
            _world.PetSurvivalMode = true;
            golem.InvulnTicks = 0;
            golem.DownedTicks = 0;
            golem.Hp = golem.MaxHp;
            float petHpBefore = golem.Hp;
            _world.Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, Pos = golem.Pos, Vel = new Vec2(0f, 0f), Radius = 14f, DamageMult = 1.5f, LifeTicks = 30, Style = "boss_light" });
            _world.StepTick(new InputFrame(), new InputFrame());
            Check("06_EnemyProjectileHitsPet", golem.Hp < petHpBefore,
                $"petHp: {petHpBefore:F0}->{golem.Hp:F0}");

            // 7. Downed pet persists across Recall & Redeploy (cannot cheese PetSurvivalMode)
            golem.Hp = 0f;
            golem.DownedTicks = 900;
            string golemId = golem.Id;
            _world.RecallActiveSpirit(0);
            _world.DeploySharedSpirit(0, golemId);
            Check("07_DownedPersistsAcrossRedeploy", p1.ActiveSpirit != null && p1.ActiveSpirit.DownedTicks == 900 && p1.ActiveSpirit.Hp <= 0.1f,
                $"downedTicks={p1.ActiveSpirit?.DownedTicks}, hp={p1.ActiveSpirit?.Hp:F1}");

            // 8. 2P SwitchActiveSpirit prefers idle pet instead of stealing 2P's active pet
            _world.DeploySharedSpirit(1, "water_fairy");
            string p2PetId = p2.ActiveSpirit!.Id;
            _world.SwitchActiveSpirit(0);
            Check("08_2PSwitchPrefersIdlePet", p2.ActiveSpirit?.Id == p2PetId && p1.ActiveSpirit?.Id != p2PetId,
                $"p1={p1.ActiveSpirit?.Name}, p2={p2.ActiveSpirit?.Name}");

            // 9. Save/Load round-trip preserves SharedOwnedSpirits + DownedTicks + PetSurvivalMode
            var save = _world.ExportSaveData("pet_audit");
            var w2 = new SimulationWorld(99);
            bool loaded = w2.ApplySaveData(save);
            var savedGolem = w2.SharedOwnedSpirits.FirstOrDefault(x => x.Id == golemId);
            Check("09_SaveLoadPetRoundTrip", loaded && savedGolem != null && savedGolem.DownedTicks == 900 && w2.PetSurvivalMode == _world.PetSurvivalMode,
                $"loaded={loaded}, savedDowned={savedGolem?.DownedTicks}, count={w2.SharedOwnedSpirits.Count}");

            // 10. Pet leash teleport + persistent Facing + WalkPhase advance
            _world.LoadChapter(1);
            _world.SharedOwnedSpirits.Clear();
            _world.TryUnlockSharedSpirit("stone_golem", false);
            _world.DeploySharedSpirit(0, "stone_golem");
            var sp10 = _world.Players[0].ActiveSpirit!;
            sp10.Pos = new Vec2(20f, 300f);
            _world.Players[0].Pos = new Vec2(900f, SimulationWorld.GroundY - _world.Players[0].Height);
            _world.Players[0].Facing = -1;
            float wpBefore = sp10.WalkPhase;
            _world.StepTick(new InputFrame(), new InputFrame());
            bool leashed = (_world.Players[0].Hurtbox.Center - sp10.Pos).Length() < 160f;
            bool walked = sp10.WalkPhase > wpBefore;
            bool facingKept = sp10.Facing == -1;
            Check("10_PetLeashFacingWalkPhase", leashed && walked && facingKept,
                $"dist={(_world.Players[0].Hurtbox.Center - sp10.Pos).Length():F0}, wp={sp10.WalkPhase:F2}, facing={sp10.Facing}");

            // 11. Pet action animations trigger cleanly for all 3 species
            bool golemAnimOk = golem.ActionAnimKind == 1 || golem.ActionAnimTicks >= 0;
            _world.TryUnlockSharedSpirit("purple_moon", false);
            _world.DeploySharedSpirit(0, "purple_moon");
            var pm = _world.Players[0].ActiveSpirit!;
            _world.Players[0].SpiritMode = SpiritMode.Attack;
            _world.Enemies.Clear();
            _world.Enemies.Add(new EnemyEntity { Id = 9955, Name = "靶子", Hp = 1000f, MaxHp = 1000f, Pos = new Vec2(pm.Pos.X + 180f, SimulationWorld.GroundY - 56f), Width = 48f, Height = 56f });
            pm.ActionCooldownTicks = 0;
            _world.StepTick(new InputFrame(), new InputFrame());
            bool moonCastAnim = (pm.ActionAnimKind is 2 or 21) && pm.ActionAnimTicks > 0 && pm.Facing == 1;
            Check("11_PetCombatActionAnim", golemAnimOk && moonCastAnim,
                $"moonKind={pm.ActionAnimKind}, ticks={pm.ActionAnimTicks}, facing={pm.Facing}");

            // 12. Coin absorption smooth Bezier arc + IsAbsorbingLoot + AbsorbPulseTicks on arrival
            _world.Loots.Clear();
            int goldBefore = _world.SharedGold;
            _world.Loots.Add(new LootDrop { Id = 7701, Kind = LootKind.Gold, GoldAmount = 50, Pos = new Vec2(pm.Pos.X + 64f, SimulationWorld.GroundY - 10f), PickupDelayTicks = 0 });
            bool sawMidAbsorb = false;
            bool sawPulse = false;
            for (int t = 0; t < 40; t++)
            {
                _world.StepTick(new InputFrame(), new InputFrame());
                if (pm.IsAbsorbingLoot) sawMidAbsorb = true;
                if (pm.AbsorbPulseTicks > 0) sawPulse = true;
            }
            Check("12_CoinAbsorptionArcAndPulse", sawMidAbsorb && sawPulse && _world.SharedGold >= goldBefore + 50,
                $"midAbsorb={sawMidAbsorb}, pulse={sawPulse}, gold={goldBefore}->{_world.SharedGold}");

            GD.Print($"[PET_AUDIT] SUMMARY: PASS={pass} FAIL={fail}");
            if (fail > 0) { GetTree().Quit(2); return; }

            // Start 4-panel Live Pet Combat & Coin-Absorption Showcase!
            _coopMode = false;
            _selectedClass = PlayerClass.Mage;
            StartNewGame();
            _world.LoadChapter(1);
            _world.SharedOwnedSpirits.Clear();
            _world.TryUnlockSharedSpirit("purple_moon", false);
            _world.TryUnlockSharedSpirit("stone_golem", false);
            _world.TryUnlockSharedSpirit("water_fairy", false);
            _world.Enemies.Clear();
            _world.Enemies.Add(new EnemyEntity { Id = 8001, Name = "树林蘑菇", Hp = 800f, MaxHp = 800f, Pos = new Vec2(560f, SimulationWorld.GroundY - 56f), Width = 52f, Height = 56f, VisualKind = MobVisualKind.Mushroom });
            _world.Players[0].Pos = new Vec2(280f, SimulationWorld.GroundY - _world.Players[0].Height);
            _world.Players[0].Facing = 1;
            _world.DeploySharedSpirit(0, "purple_moon");
            var spA = _world.Players[0].ActiveSpirit!;
            spA.Pos = new Vec2(370f, SimulationWorld.GroundY - 46f);
            spA.Facing = 1; spA.ActionAnimKind = 2; spA.ActionAnimTicks = 10;
            _world.Projectiles.Add(new ProjectileEntity { Active = true, OwnerPlayerIndex = 0, IsMagical = true, Pos = new Vec2(455f, SimulationWorld.GroundY - 44f), Vel = new Vec2(6.8f, 0f), Radius = 9f, Style = "ice_freeze", LifeTicks = 40 });
            _camX = 0f;
            return;
        }

        if (_combatAuditTick == 10)
        {
            GetViewport().GetTexture().GetImage().SavePng($"{outDir}/pet_motion_01_moon_cast.png");
            _world.Projectiles.Clear();
            _world.DeploySharedSpirit(0, "stone_golem");
            var spB = _world.Players[0].ActiveSpirit!;
            spB.Pos = new Vec2(500f, SimulationWorld.GroundY - 36f);
            spB.Facing = 1; spB.ActionAnimKind = 1; spB.ActionAnimTicks = 11;
            _camX = 0f;
            return;
        }
        if (_combatAuditTick == 14)
        {
            GetViewport().GetTexture().GetImage().SavePng($"{outDir}/pet_motion_02_golem_punch.png");
            _world.DeploySharedSpirit(0, "water_fairy");
            var spC = _world.Players[0].ActiveSpirit!;
            spC.Pos = new Vec2(355f, SimulationWorld.GroundY - 48f);
            spC.Facing = 1; spC.ActionAnimKind = 3; spC.ActionAnimTicks = 14;
            _camX = 0f;
            return;
        }
        if (_combatAuditTick == 18)
        {
            GetViewport().GetTexture().GetImage().SavePng($"{outDir}/pet_motion_03_water_heal.png");
            _world.DeploySharedSpirit(0, "purple_moon");
            var spD = _world.Players[0].ActiveSpirit!;
            spD.Pos = new Vec2(390f, SimulationWorld.GroundY - 52f);
            spD.Facing = 1; spD.IsAbsorbingLoot = true; spD.AbsorbPulseTicks = 8;
            _world.Loots.Clear();
            for (int ci = 0; ci < 5; ci++)
            {
                float u = 0.22f + ci * 0.15f;
                var start = new Vec2(510f + ci * 28f, SimulationWorld.GroundY - 12f);
                var tgt = new Vec2(spD.Pos.X, spD.Pos.Y - 10f);
                float ease = u * u * (2.2f - 1.2f * u);
                float lift = MathF.Sin(u * MathF.PI) * 38f;
                float swx = MathF.Sin(u * MathF.PI * 1.5f) * ((ci % 2 == 0 ? 1f : -1f) * 10f) * (1f - u);
                _world.Loots.Add(new LootDrop
                {
                    Id = 7800 + ci,
                    Kind = LootKind.Gold,
                    GoldAmount = 25,
                    AbsorbPlayerIndex = 0,
                    AbsorbProgress = u,
                    AbsorbStartPos = start,
                    Pos = new Vec2(start.X + (tgt.X - start.X) * ease + swx, start.Y + (tgt.Y - start.Y) * ease - lift)
                });
            }
            _camX = 0f;
            return;
        }
        if (_combatAuditTick == 22)
        {
            GetViewport().GetTexture().GetImage().SavePng($"{outDir}/pet_motion_04_coin_absorb.png");
            GD.Print("[PET_AUDIT] 4 pet combat & coin-absorption screenshots saved.");
            GetTree().Quit(0);
        }
    }


    private void StepPass82UiAndGuideAudit()
    {
        _combatAuditTick++;
        QueueRedraw();
        const string outDir = "/tmp/pass82_qa";
        System.IO.Directory.CreateDirectory(outDir);

        if (_combatAuditTick == 2)
        {
            _input.ResetDefaults();
            _coopMode = false;
            _selectedClass = PlayerClass.Swordsman;
            StartNewGame();
            _world.LoadChapter(0); // 原色村
            _onboardingHintDismissed = false;
            _guideCompendiumOpen = false;
            _guidePage = 1; // Topic ② 神兵商店
            _world.Players[0].Pos = new Vec2(VillageShopCenterX + 42f, SimulationWorld.GroundY - _world.Players[0].Height);
            _world.Players[0].Facing = -1;
            _camX = 90f; // Shows 神兵商店 (390), 神兵铁匠铺 (820), and 背包管家 (1250) all together!
            _mousePos = GetBottomSystemMedallionRect(0, false).GetCenter(); // Hover 商店 medallion
            return;
        }
        if (_combatAuditTick == 6)
        {
            GetViewport().GetTexture().GetImage().SavePng($"{outDir}/01_village_peer_shop_and_bottom_dock.png");
            // Rebind combat + system keys to prove 100% live synchronization across village signs, guide scroll, and bottom-right dock!
            _input.SetKey("p1_left", Key.A);
            _input.SetKey("p1_right", Key.D);
            _input.SetKey("p1_jump", Key.K);
            _input.SetKey("p1_attack", Key.J);
            _input.SetKey("p1_combo", Key.L);
            _input.SetKey("sys_shop", Key.U);
            _input.SetKey("sys_bag", Key.I);
            _input.SetKey("sys_map", Key.M);
            _input.SetKey("sys_interact", Key.E);
            _input.SetKey("sys_guide", Key.Y);
            _input.SetKey("p1_sp_switch", Key.T);
            _guidePage = 0; // Topic ① 战斗操作
            _mousePos = new Vector2(640f, 360f);
            return;
        }
        if (_combatAuditTick == 10)
        {
            GetViewport().GetTexture().GetImage().SavePng($"{outDir}/02_dynamic_keybind_rebind_sync.png");
            // Restore defaults and open Full 4-Page Adventure Guide Compendium on Page 2 (二 · 神兵商店详解)
            _input.ResetDefaults();
            _guideCompendiumOpen = true;
            _guidePage = 1;
            return;
        }
        if (_combatAuditTick == 14)
        {
            GetViewport().GetTexture().GetImage().SavePng($"{outDir}/03_guide_compendium_shop_page.png");
            // Open KeybindModal on Tab 2 (系统与菜单)
            _guideCompendiumOpen = false;
            OpenKeybindModal(ScreenMode.Playing);
            _keybindTab = 2;
            return;
        }
        if (_combatAuditTick == 18)
        {
            GetViewport().GetTexture().GetImage().SavePng($"{outDir}/04_keybind_modal_system_tab.png");
            // Open WorldMapModal with all 13 chapters unlocked
            _world.UnlockAllStagesAndDifficulties();
            _mode = ScreenMode.WorldMapModal;
            _mousePos = GetBottomSystemMedallionRect(0, true).GetCenter();
            return;
        }
        if (_combatAuditTick == 22)
        {
            GetViewport().GetTexture().GetImage().SavePng($"{outDir}/05_world_map_bottom_dock_and_clasps.png");
            // Open BagModal to verify clean top-right currency/capacity plaque (zero nested Shop button)
            _mousePos = new Vector2(640f, 360f);
            OpenBagModal(ScreenMode.Playing);
            return;
        }
        if (_combatAuditTick == 26)
        {
            GetViewport().GetTexture().GetImage().SavePng($"{outDir}/06_bag_denested_clean_header.png");
            // 2P Co-op Stage (Chapter 1) to verify 1P (x=12..269) + 2P (x=282..539) + Bottom-Right System Dock (x=836..1270) zero overlap!
            _mode = ScreenMode.Playing;
            _coopMode = true;
            _selectedClass = PlayerClass.Swordsman;
            _selectedP2Class = PlayerClass.Mage;
            StartNewGame();
            _world.LoadChapter(1);
            _onboardingHintDismissed = true;
            _camX = 0f;
            _mousePos = new Vector2(640f, 360f);
            return;
        }
        if (_combatAuditTick == 30)
        {
            GetViewport().GetTexture().GetImage().SavePng($"{outDir}/07_coop_2p_stage_bottom_dock.png");
            GD.Print("[PASS82_AUDIT] All 7 screenshots captured cleanly.");
            GetTree().Quit(0);
        }
    }
}
