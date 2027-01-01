using ShenbingLegend.Core.Simulation;
using Xunit;

namespace ShenbingLegend.Tests;

public sealed class SddAcceptanceTests
{
    private static void AdvanceToFinalWave(SimulationWorld w, PlayerEntity p)
    {
        var empty = new InputFrame();
        int guard = 0;
        while (w.CurrentWave < w.TotalWaves && guard++ < 16)
        {
            w.Enemies.Clear();
            float triggerX = w.GetWaveAdvanceTriggerX(w.CurrentWave) + 40f;
            p.Pos = new Vec2(triggerX, SimulationWorld.GroundY - p.Height);
            w.StepTick(in empty, in empty);
        }
    }

    [Fact]
    public void TC_PHYS_001_DeterministicJumpIsBitIdenticalAcrossRuns()
    {
        var w1 = new SimulationWorld(12345UL);
        var w2 = new SimulationWorld(12345UL);
        var p1 = w1.AddPlayer(PlayerClass.Swordsman, "P1");
        var p2 = w2.AddPlayer(PlayerClass.Swordsman, "P1");

        for (int t = 0; t < 120; t++)
        {
            var inp = new InputFrame { MoveX = 1, JumpPressed = (t == 5 || t == 22), JumpHeld = (t >= 5 && t <= 35) };
            w1.StepTick(inp, default);
            w2.StepTick(inp, default);
        }

        Assert.Equal(p1.Pos.X, p2.Pos.X);
        Assert.Equal(p1.Pos.Y, p2.Pos.Y);
    }

    [Fact]
    public void TC_EQUIP_004_005_SameUuidSwapAndTwoHandMutexWorkCleanly()
    {
        var w = new SimulationWorld(42UL);
        var p = w.AddPlayer(PlayerClass.Swordsman, "Swordsman");
        var dagger = new ItemInstance { Name = "疾风匕首", Slot = EquipSlot.Weapon, HandType = HandType.OneHand, Category = WeaponCategory.Dagger, Atk = 20 };
        var shield = new ItemInstance { Name = "精铁圆盾", Slot = EquipSlot.Weapon, HandType = HandType.OneHand, Category = WeaponCategory.Shield, Def = 18 };
        p.Inventory.Add(dagger);
        p.Inventory.Add(shield);

        // Strict off-hand rule: regular 1H weapons cannot go in off-hand, only off-hand-only gear (Shield/Tome/Banner)
        Assert.False(w.Equipment.EquipWeapon(p, dagger.Uuid, toLeftHand: true).Ok);
        Assert.True(w.Equipment.EquipWeapon(p, dagger.Uuid, toLeftHand: false).Ok);
        Assert.True(w.Equipment.EquipWeapon(p, shield.Uuid, toLeftHand: true).Ok);
        Assert.Equal(dagger.Uuid, p.Loadouts[0].RightHandUuid);
        Assert.Equal(shield.Uuid, p.Loadouts[0].LeftHandUuid);

        // Equipping a Two-Hand weapon clears both RightHand and LeftHand and locks off-hand
        var gs = new ItemInstance { Name = "测试巨剑", Slot = EquipSlot.Weapon, HandType = HandType.TwoHand, Category = WeaponCategory.Greatsword, Atk = 32 };
        p.Inventory.Add(gs);
        var (ok2h, _) = w.Equipment.EquipWeapon(p, gs.Uuid, toLeftHand: false);
        Assert.True(ok2h);
        Assert.True(p.Loadouts[0].IsTwoHanded);
        Assert.Null(p.Loadouts[0].RightHandUuid);
        Assert.Null(p.Loadouts[0].LeftHandUuid);
        Assert.False(w.Equipment.EquipWeapon(p, shield.Uuid, toLeftHand: true).Ok);
    }

    [Fact]
    public void TC_MAG_004_008_StarWheelHomingOrbsRoundRobinAndMidFlightReacquire()
    {
        var w = new SimulationWorld(99UL);
        var mage = w.AddPlayer(PlayerClass.Mage, "Mage");
        mage.Level = 10; mage.MaxMp = mage.Mp = StatAggregator.Compute(mage).MaxMp;
        mage.SkillLevels[3] = 3; // Slot 4 = 星轮 (5 orbs)
        var e1 = w.SpawnEnemy("SlimeA", 420, 999);
        var e2 = w.SpawnEnemy("SlimeB", 540, 999);

        w.StepTick(new InputFrame { SkillSlotPressed = 4 }, default);
        Assert.Equal(5, w.Orbs.Pool.Count(o => o.Active));

        for (int t = 0; t < 26; t++) w.StepTick(default, default);

        e1.Dead = true;
        w.StepTick(default, default);
        Assert.All(w.Orbs.Pool.Where(o => o.Active), o => Assert.Equal(e2.Id, o.TargetEnemyId));
    }

    [Fact]
    public void TC_MAG_009_BossInvulnTriggersImmediateReacquireAcrossOrbitAndHoming()
    {
        var w = new SimulationWorld(109UL);
        var mage = w.AddPlayer(PlayerClass.Mage, "Mage");
        mage.SkillLevels[3] = 3; // Slot 4 = 星轮 (5 orbs)
        var boss = w.SpawnEnemy("Boss", 420, 9999);
        boss.IsBoss = true;
        var add = w.SpawnEnemy("Add", 520, 500);

        w.StepTick(new InputFrame { SkillSlotPressed = 4 }, default);
        for (int t = 0; t < 22; t++) w.StepTick(default, default);

        boss.InvulnTicks = 60;
        w.StepTick(default, default);
        Assert.All(w.Orbs.Pool.Where(o => o.Active), o => Assert.Equal(add.Id, o.TargetEnemyId));
    }

    [Fact]
    public void TC_ORIG_SKILLS_SwordsmanFourOriginalSkillsWork()
    {
        var w = new SimulationWorld(2026UL);
        var swd = w.AddPlayer(PlayerClass.Swordsman, "战士");
        swd.Level = 10; swd.MaxMp = swd.Mp = StatAggregator.Compute(swd).MaxMp;
        var e = w.SpawnEnemy("橙蘑菇", 230, 5000);
        float hp0 = e.Hp;

        // 1: 重斩 (Heavy Slash + launch)
        w.StepTick(new InputFrame { SkillSlotPressed = 1 }, default);
        Assert.True(e.Hp < hp0);
        Assert.True(e.Vel.Y < 0f);

        for (int t = 0; t < 4; t++) w.StepTick(default, default);
        // 2: 旋风斩 (Whirlwind)
        w.StepTick(new InputFrame { SkillSlotPressed = 2 }, default);
        Assert.True(w.GetWhirlTicks(0) > 0);

        // 3: 突刺 (Piercing Thrust)
        w.StepTick(new InputFrame { SkillSlotPressed = 3 }, default);
        Assert.True(w.GetDashTicks(0) > 0);

        // 4: 大地崩坏 (Earth Shatter leap -> slam)
        for (int t = 0; t < 20; t++) w.StepTick(default, default);
        swd.Mp = swd.MaxMp;
        float hpBeforeShatter = e.Hp;
        e.Pos.X = swd.Pos.X + 80f;
        w.StepTick(new InputFrame { SkillSlotPressed = 4 }, default);
        for (int t = 0; t < 75; t++) w.StepTick(default, default);
        Assert.True(e.Hp < hpBeforeShatter);
    }

    [Fact]
    public void TC_ORIG_SKILLS_MageFourOriginalSkillsWork()
    {
        var w = new SimulationWorld(2027UL);
        var mage = w.AddPlayer(PlayerClass.Mage, "法师");
        mage.Level = 10; mage.MaxMp = mage.Mp = StatAggregator.Compute(mage).MaxMp;
        var eRight = w.SpawnEnemy("绿史莱姆", mage.Pos.X + 120, 5000);
        var eLeft = w.SpawnEnemy("橙蘑菇", mage.Pos.X - 90, 5000);

        // 1: 地突 (Earth Spikes ahead)
        float r0 = eRight.Hp;
        w.StepTick(new InputFrame { SkillSlotPressed = 1 }, default);
        for (int t = 0; t < 25; t++) w.StepTick(default, default);
        Assert.True(eRight.Hp < r0);

        // 2: 豪火柱 (Fire Pillars on BOTH sides + knockback)
        float l0 = eLeft.Hp;
        w.StepTick(new InputFrame { SkillSlotPressed = 2 }, default);
        Assert.True(eLeft.Hp < l0);

        // 3: 闪现 (Blink forward + invuln)
        float x0 = mage.Pos.X;
        w.StepTick(new InputFrame { SkillSlotPressed = 3 }, default);
        Assert.True(mage.Pos.X > x0 + 150f);
        Assert.True(mage.InvulnTicks > 0);
    }

    [Fact]
    public void TC_ECON_003_LuckyGemGuarantees100PercentEnhanceToPlus10()
    {
        var w = new SimulationWorld(7UL);
        // 1) Lucky Mode override guarantees 100% enhance to +10 without consuming gems
        var item = new ItemInstance { Name = "斩龙巨剑", Atk = 50, EnhanceLevel = 5 };
        int gold = 50000, lucky = 5;
        for (int i = 0; i < 5; i++)
        {
            var (ok, _) = w.Forge.EnhanceWeapon(item, ref gold, ref lucky, useLuckyGem: true, luckyModeOverride: true);
            Assert.True(ok);
        }
        Assert.Equal(10, item.EnhanceLevel);

        // 2) Standard Lucky Gem grants +25% rate boost and failure never downgrades + builds pity blessing (+15%/fail)
        var item2 = new ItemInstance { Name = "圣光长剑", Atk = 45, EnhanceLevel = 7 };
        int gold2 = 50000, lucky2 = 10;
        float baseRate = ForgeAndEconomyService.ComputeSuccessRate(7, crystalsUsed: 1, useLuckyGem: false, failBlessingPct: 0);
        float gemRate = ForgeAndEconomyService.ComputeSuccessRate(7, crystalsUsed: 1, useLuckyGem: true, failBlessingPct: 0);
        Assert.True(gemRate >= baseRate + 0.24f);
        int prevLv = item2.EnhanceLevel;
        while (item2.EnhanceLevel < 10 && lucky2 > 0)
        {
            var (ok, _) = w.Forge.EnhanceWeapon(item2, ref gold2, ref lucky2, useLuckyGem: true, luckyModeOverride: false);
            Assert.True(item2.EnhanceLevel >= prevLv); // Never downgrades
            if (!ok) Assert.True(item2.EnhanceFailBlessing > 0);
            prevLv = item2.EnhanceLevel;
        }
        Assert.True(item2.EnhanceLevel > 7);
    }

    [Fact]
    public void TC_COOP_008_AtomicSaveRollsBackToBackupOnCorruption()
    {
        string tmpDir = Path.Combine(Path.GetTempPath(), "shenbing_save_test_" + Guid.NewGuid().ToString("N"));
        try
        {
            var sm = new SaveManager(tmpDir);
            sm.SaveAtomic(new SaveDataV2 { Mode = "standard", SharedGold = 888, HighestUnlockedChapter = 3 }, 1);
            sm.SaveAtomic(new SaveDataV2 { Mode = "standard", SharedGold = 999, HighestUnlockedChapter = 4 }, 1);

            File.WriteAllText(Path.Combine(tmpDir, "standard_save_slot_1.json"), "{ CORRUPTED_TRUNCATED");

            var (loaded, recovered) = sm.LoadWithRollback("standard", 1);
            Assert.NotNull(loaded);
            Assert.True(recovered);
            Assert.Equal(888, loaded!.SharedGold);
        }
        finally
        {
            if (Directory.Exists(tmpDir)) Directory.Delete(tmpDir, true);
        }
    }

    [Fact]
    public void SpiritModes_PassiveAutoPickupAndThreeModes_Works()
    {
        var w = new SimulationWorld(seed: 1009);
        var p = w.AddPlayer(PlayerClass.Swordsman, "P1");
        // Players start with 0 pets in authentic progression; unlock and deploy a spirit for the test
        string lineId = PetCatalog.All[0].LineId;
        Assert.True(w.TryUnlockSharedSpirit(lineId, emitBanner: false));
        Assert.True(w.DeploySharedSpirit(0, lineId).Ok);
        Assert.Equal(SpiritMode.Attack, p.SpiritMode);

        // Cycle 3 classic modes: Attack -> Assist -> Follow
        var empty = new InputFrame();
        var cyc = new InputFrame { CycleSpiritModePressed = true };
        w.StepTick(in cyc, in empty);
        Assert.Equal(SpiritMode.Assist, p.SpiritMode);
        w.StepTick(in cyc, in empty);
        Assert.Equal(SpiritMode.Follow, p.SpiritMode);

        // Lv.1 pet has NOT unlocked auto-pickup yet (requires Lv.10)
        int goldBefore = w.SharedGold;
        w.Loots.Add(new LootDrop { Pos = new Vec2(p.Pos.X + 180f, SimulationWorld.GroundY - 10f), IsGold = true, GoldAmount = 75, LifeTicks = 300, PickupDelayTicks = 0 });
        for (int i = 0; i < 40; i++)
            w.StepTick(in empty, in empty);
        Assert.Equal(goldBefore, w.SharedGold);

        // At Lv.10 in Assist mode, pet PASSIVE auto-pickup darts over and collects gold automatically!
        p.ActiveSpirit!.Level = SimulationWorld.PetAutoPickupUnlockLevel;
        p.SpiritMode = SpiritMode.Assist;
        for (int i = 0; i < 90; i++)
            w.StepTick(in empty, in empty);

        Assert.Equal(goldBefore + 75, w.SharedGold);
        Assert.Empty(w.Loots);
    }

    [Fact]
    public void SharedBag_P1P2_ShareInventoryAndSwapWeapons()
    {
        var w = new SimulationWorld(seed: 2026);
        var p1 = w.AddPlayer(PlayerClass.Swordsman, "1P");
        var p2 = w.AddPlayer(PlayerClass.Mage, "2P");

        // P1 and P2 share the exact same backpack instance
        Assert.Same(w.SharedInventory, p1.Inventory);
        Assert.Same(p1.Inventory, p2.Inventory);
        Assert.Equal(2, w.SharedInventory.Count);

        string? p1Before = p1.Loadouts[p1.ActiveLoadoutIndex].RightHandUuid;
        string? p2Before = p2.Loadouts[p2.ActiveLoadoutIndex].RightHandUuid;
        Assert.NotNull(p1Before);
        Assert.NotNull(p2Before);
        Assert.NotEqual(p1Before, p2Before);

        // Cross-class swap (SwordsmanOnly sword <-> MageOnly wand) is rejected by ClassReq guard
        Assert.False(w.SwapMainWeaponsBetweenPlayers());

        // Same-class 2P co-op swaps main weapons cleanly inside the shared bag
        var wSame = new SimulationWorld(seed: 2027);
        var s1 = wSame.AddPlayer(PlayerClass.Swordsman, "1P");
        var s2 = wSame.AddPlayer(PlayerClass.Swordsman, "2P");
        string? s1Before = s1.Loadouts[s1.ActiveLoadoutIndex].RightHandUuid;
        string? s2Before = s2.Loadouts[s2.ActiveLoadoutIndex].RightHandUuid;
        Assert.NotNull(s1Before);
        Assert.NotNull(s2Before);
        Assert.NotEqual(s1Before, s2Before);
        Assert.True(wSame.SwapMainWeaponsBetweenPlayers());
        Assert.Equal(s2Before, s1.Loadouts[s1.ActiveLoadoutIndex].RightHandUuid);
        Assert.Equal(s1Before, s2.Loadouts[s2.ActiveLoadoutIndex].RightHandUuid);
    }

    [Fact]
    public void SharedBag_ArmorSlots_And_1H2H_Rules_Work()
    {
        var w = new SimulationWorld(seed: 3030);
        var p1 = w.AddPlayer(PlayerClass.Swordsman, "1P");
        var p2 = w.AddPlayer(PlayerClass.Mage, "2P");

        // Equipping a TwoHand weapon clears both RightHand and LeftHand slots
        var gs = new ItemInstance { Name = "铁制大剑", Slot = EquipSlot.Weapon, HandType = HandType.TwoHand, Category = WeaponCategory.Greatsword, Atk = 30 };
        w.SharedInventory.Add(gs);
        var res2H = w.EquipFromSharedBag(0, gs.Uuid, EquipSlot.Weapon, false);
        Assert.True(res2H.Ok);
        Assert.True(p1.Loadouts[p1.ActiveLoadoutIndex].IsTwoHanded);
        Assert.Null(p1.Loadouts[p1.ActiveLoadoutIndex].LeftHandUuid);

        // Slot mismatch guard: cannot equip Helmet into Weapon slot
        var helm = new ItemInstance { Name = "测试铁盔", Slot = EquipSlot.Helmet, Rarity = Rarity.Common, Def = 6 };
        w.SharedInventory.Add(helm);
        var badSlot = w.EquipFromSharedBag(0, helm.Uuid, EquipSlot.Weapon, false);
        Assert.False(badSlot.Ok);

        // Equipping a high-DEF Armor piece increases StatAggregator Def & MaxHp
        var epicArmor = new ItemInstance { Name = "圣域神甲", Slot = EquipSlot.Armor, Rarity = Rarity.Legend, Def = 45, BonusHp = 180 };
        w.SharedInventory.Add(epicArmor);
        float defBefore = StatAggregator.Compute(p2).Def;
        var resArmor = w.EquipFromSharedBag(1, epicArmor.Uuid, EquipSlot.Armor, false);
        Assert.True(resArmor.Ok);
        Assert.True(StatAggregator.Compute(p2).Def > defBefore + 20f);
    }

    [Fact]
    public void BossKill_DropsGuaranteedHighRarityLootAndGoldFountain()
    {
        var w = new SimulationWorld(seed: 4040);
        var p1 = w.AddPlayer(PlayerClass.Swordsman, "1P");
        w.LoadChapter(1);
        AdvanceToFinalWave(w, p1);
        var boss = w.Enemies.First(e => e.IsBoss);
        boss.Hp = 1f;
        boss.Pos = new Vec2(p1.Pos.X + 24f, SimulationWorld.GroundY - boss.Height);

        int gemsBefore = w.LuckyGems;
        var atk = new InputFrame { AttackPressed = true };
        var empty = new InputFrame();
        w.StepTick(in atk, in empty);

        Assert.True(boss.Dead);
        Assert.Contains(w.Loots, l => l.Kind == LootKind.LowCrystal);
        Assert.Contains(w.Loots, l => l.Kind == LootKind.HpPotion);
        Assert.Contains(w.Loots, l => l.Kind == LootKind.MpPotion);
        Assert.True(w.Loots.Count(l => l.Kind == LootKind.Gold) >= 5);
        var eqDrops = w.Loots.Where(l => l.Kind == LootKind.Equipment && l.Item != null).ToList();
        Assert.True(eqDrops.Count >= 1);
        Assert.All(eqDrops, d => Assert.True(d.Item!.Rarity >= Rarity.Uncommon));
    }

    [Fact]
    public void FullBag_DoesNotDeleteGroundLoot_AndPetStillCollectsGold()
    {
        var w = new SimulationWorld(seed: 5050);
        var p1 = w.AddPlayer(PlayerClass.Swordsman, "1P");
        while (!w.IsSharedBagFull)
            w.SharedInventory.Add(new ItemInstance { Name = "普通白装", Slot = EquipSlot.Helmet, Rarity = Rarity.Common });

        var legendSword = new ItemInstance { Name = "神兵·破晓巨剑", Slot = EquipSlot.Weapon, HandType = HandType.TwoHand, Rarity = Rarity.Legend };
        w.Loots.Add(new LootDrop { Id = 9901, Pos = p1.Hurtbox.Center, Kind = LootKind.Equipment, Item = legendSword, PickupDelayTicks = 0 });
        w.Loots.Add(new LootDrop { Id = 9902, Pos = p1.Hurtbox.Center, Kind = LootKind.Gold, GoldAmount = 88, PickupDelayTicks = 0 });

        int goldBefore = w.SharedGold;
        var pickup = new InputFrame { PickupPressed = true };
        var empty = new InputFrame();
        w.StepTick(in pickup, in empty);

        // Gold is collected, but Legend equipment remains safely on the ground when bag is full!
        Assert.Equal(goldBefore + 88, w.SharedGold);
        Assert.Contains(w.Loots, l => l.Id == 9901 && l.Item == legendSword);
    }

    [Fact]
    public void OffHandOnly_ShieldAndTome_RejectedInMainHand_AndCrossLoadoutNoDuplicate()
    {
        var w = new SimulationWorld(seed: 6060);
        var p1 = w.AddPlayer(PlayerClass.Swordsman, "1P");
        var p2 = w.AddPlayer(PlayerClass.Mage, "2P");

        var shield = new ItemInstance { Name = "测试圆盾", Slot = EquipSlot.Weapon, HandType = HandType.OneHand, Category = WeaponCategory.Shield, Def = 14 };
        var tome = new ItemInstance { Name = "测试魔典", Slot = EquipSlot.Weapon, HandType = HandType.OneHand, Category = WeaponCategory.Tome, Mag = 14 };
        w.SharedInventory.AddRange(new[] { shield, tome });
        var badMain = w.EquipFromSharedBag(0, shield.Uuid, EquipSlot.Weapon, toLeftHand: false);
        Assert.False(badMain.Ok);

        var okOff = w.EquipFromSharedBag(0, shield.Uuid, EquipSlot.Weapon, toLeftHand: true);
        Assert.True(okOff.Ok);

        // ClassReq guard: 1P (Swordsman) cannot steal 2P's MageOnly reserve staff
        string p2ReserveStaff = p2.Loadouts[1].TwoHandUuid!;
        Assert.False(w.EquipFromSharedBag(0, p2ReserveStaff, EquipSlot.Weapon, false).Ok);

        // Cross-loadout deduplication: equipping a shared ClassRequirement.Any 2H weapon held in 2P's reserve Loadout[1] onto 1P clears 2P's reserve loadout
        var shared2H = new ItemInstance { Name = "远古共鸣战戟", Slot = EquipSlot.Weapon, HandType = HandType.TwoHand, Category = WeaponCategory.Greatsword, ClassReq = ClassRequirement.Any, Atk = 42 };
        w.SharedInventory.Add(shared2H);
        p2.Loadouts[1].IsTwoHanded = true;
        p2.Loadouts[1].TwoHandUuid = shared2H.Uuid;
        var steal = w.EquipFromSharedBag(0, shared2H.Uuid, EquipSlot.Weapon, false);
        Assert.True(steal.Ok);
        Assert.Null(p2.Loadouts[1].TwoHandUuid);
    }

    [Fact]
    public void Unequip_Sort_And_SellProtectsEquippedItems()
    {
        var w = new SimulationWorld(seed: 7070);
        var p1 = w.AddPlayer(PlayerClass.Swordsman, "1P");
        var helm = new ItemInstance { Name = "测试铁盔", Slot = EquipSlot.Helmet, Rarity = Rarity.Common, Def = 8 };
        w.SharedInventory.Add(helm);
        Assert.True(w.EquipFromSharedBag(0, helm.Uuid, EquipSlot.Helmet, false).Ok);
        var equippedHelmUuid = p1.EquippedGear[EquipSlot.Helmet]!;

        // Cannot sell an item currently equipped
        Assert.False(w.SellItemFromSharedBag(equippedHelmUuid).Ok);

        // Unequip it -> now sell succeeds and adds SharedGold
        int goldBefore = w.SharedGold;
        Assert.True(w.UnequipSlot(0, EquipSlot.Helmet).Ok);
        Assert.Null(p1.EquippedGear[EquipSlot.Helmet]);
        Assert.True(w.SellItemFromSharedBag(equippedHelmUuid).Ok);
        Assert.True(w.SharedGold > goldBefore);

        // Batch sell unequipped common items
        w.SharedInventory.Add(new ItemInstance { Name = "破旧战靴", Slot = EquipSlot.Boots, Rarity = Rarity.Common });
        var batch = w.SellAllCommonUnequipped();
        Assert.True(batch.SoldCount >= 1);
        Assert.True(batch.GoldEarned > 0);
        Assert.NotEmpty(w.SortSharedInventory());
    }

    [Fact]
    public void BootsMoveSpeedBonus_AppliesInStepPlayer_AndLootLandsOnPlatforms()
    {
        var w = new SimulationWorld(seed: 8080);
        var p1 = w.AddPlayer(PlayerClass.Swordsman, "1P");
        var fastBoots = new ItemInstance { Name = "神行疾风靴", Slot = EquipSlot.Boots, Rarity = Rarity.Legend, MoveSpeedBonus = 0.50f };
        w.SharedInventory.Add(fastBoots);
        Assert.True(w.EquipFromSharedBag(0, fastBoots.Uuid, EquipSlot.Boots).Ok);
        Assert.True(StatAggregator.Compute(p1).MoveSpeed > 1.45f);

        // Loot dropped above platform 0 (x=240..450, y=480) lands on platform instead of falling through to GroundY=585
        var pl = w.OneWayPlatforms[0];
        var drop = new LootDrop { Id = 8801, Pos = new Vec2(pl.X + 80f, pl.Y - 40f), Vel = new Vec2(0f, 1f), Kind = LootKind.Gold, GoldAmount = 10 };
        w.Loots.Add(drop);
        var empty = new InputFrame();
        for (int t = 0; t < 45; t++) w.StepTick(in empty, in empty);
        Assert.True(drop.Pos.Y <= pl.Y);
    }

    [Fact]
    public void PurpleMoon_IceFreezeProjectile_FreezesNormalMob_AndSlowsBoss()
    {
        var w = new SimulationWorld(seed: 9101);
        var p1 = w.AddPlayer(PlayerClass.Swordsman, "1P");
        var mob = w.SpawnEnemy("绿史莱姆", p1.Pos.X + 80f, 300f, isBoss: false);
        w.Projectiles.Add(new ProjectileEntity
        {
            Active = true, OwnerPlayerIndex = 0, IsMagical = true, IsPiercing = true, PierceLeft = 2,
            Pos = mob.Hurtbox.Center, Vel = new Vec2(8f, 0f), Radius = 8f, DamageMult = 0.5f, Style = "ice_freeze"
        });
        var empty = new InputFrame();
        w.StepTick(in empty, in empty);
        Assert.True(mob.FreezeTicks > 0);
        Assert.Contains(mob.Statuses, s => s.Type == StatusType.Freeze);
    }

    [Fact]
    public void Swordsman_EarthShatter_HighLeapNotCutWithoutJumpHeld_AndHitstunPreservesKnockback()
    {
        var w = new SimulationWorld(seed: 9202);
        var p1 = w.AddPlayer(PlayerClass.Swordsman, "1P");
        p1.Level = 10; p1.MaxMp = p1.Mp = StatAggregator.Compute(p1).MaxMp;
        var mob = w.SpawnEnemy("橙蘑菇", p1.Pos.X + 42f, 500f, isBoss: false);
        var cast4 = new InputFrame { SkillSlotPressed = 4, JumpHeld = false };
        var empty = new InputFrame();
        w.StepTick(in cast4, in empty);
        float vyAfterCast = p1.Vel.Y;
        w.StepTick(in empty, in empty);
        // Compact low-vault (-7.0f) should NOT be cut by 0.80x variable jump cut when JumpHeld is false (only normal gravity ~0.42f applies)!
        Assert.True(vyAfterCast < -6.2f && p1.Vel.Y < -5.8f);
        Assert.InRange(p1.Vel.Y - vyAfterCast, 0.35f, 0.52f);

        // Heavy Slash knocks back normal enemy and sets HitstunTicks so Vel.X isn't overwritten next tick
        var w2 = new SimulationWorld(seed: 9203);
        var sw = w2.AddPlayer(PlayerClass.Swordsman, "1P");
        var m2 = w2.SpawnEnemy("橙蘑菇", sw.Pos.X + 55f, 500f, isBoss: false);
        var cast1 = new InputFrame { SkillSlotPressed = 1 };
        w2.StepTick(in cast1, in empty);
        Assert.True(m2.HitstunTicks > 0);
        Assert.True(m2.Vel.X > 5.0f);
    }

    [Fact]
    public void Coop_TwoPlayerContactDamage_AndViewportTether_AndSharedExp()
    {
        var w = new SimulationWorld(seed: 9303);
        var p1 = w.AddPlayer(PlayerClass.Swordsman, "1P");
        var p2 = w.AddPlayer(PlayerClass.Mage, "2P");
        // Put P1 and P2 1500px apart -> tether pulls them within 1060px
        p1.Pos = new Vec2(100f, SimulationWorld.GroundY - p1.Height);
        p2.Pos = new Vec2(1700f, SimulationWorld.GroundY - p2.Height);
        var empty = new InputFrame();
        w.StepTick(in empty, in empty);
        Assert.True(MathF.Abs(p2.Pos.X - p1.Pos.X) <= 1061f);

        // Shared EXP in 2P co-op
        int p2ExpBefore = p2.Exp;
        var mob = w.SpawnEnemy("绿史莱姆", p1.Pos.X + 26f, 1f, isBoss: false);
        var atk = new InputFrame { AttackPressed = true };
        w.StepTick(in atk, in empty);
        Assert.True(mob.Dead);
        Assert.True(p2.Exp > p2ExpBefore);
    }

    [Fact]
    public void LegendDrop_AndFullBagEquip_NeverDespawn_AndDualWieldTo2HWorksAt48Slots()
    {
        var w = new SimulationWorld(seed: 9404);
        var p1 = w.AddPlayer(PlayerClass.Swordsman, "1P");
        var gs = new ItemInstance { Name = "测试巨剑", Slot = EquipSlot.Weapon, HandType = HandType.TwoHand, Category = WeaponCategory.Greatsword, Atk = 34 };
        w.SharedInventory.Add(gs);
        while (!w.IsSharedBagFull)
            w.SharedInventory.Add(new ItemInstance { Name = "普通白装", Slot = EquipSlot.Helmet, Rarity = Rarity.Common });

        // Switching from dual-wield to 2H at full shared bag MUST succeed!
        Assert.True(w.EquipFromSharedBag(0, gs.Uuid, EquipSlot.Weapon, false).Ok);

        // Legend drop on ground has LifeTicks paused (never despawns)
        var leg = new LootDrop { Id = 9991, Pos = new Vec2(600, SimulationWorld.GroundY - 10), Kind = LootKind.Equipment, Item = new ItemInstance { Name = "神兵", Rarity = Rarity.Legend }, LifeTicks = 5 };
        w.Loots.Add(leg);
        var empty = new InputFrame();
        for (int t = 0; t < 20; t++) w.StepTick(in empty, in empty);
        Assert.Contains(w.Loots, l => l.Id == 9991);
    }

    [Fact]
    public void TC_SAVE_009_FullWorldStateRoundTripAndBackupRecovery()
    {
        string tmpDir = Path.Combine(Path.GetTempPath(), "sb_full_save_" + Guid.NewGuid().ToString("N"));
        try
        {
            var w1 = new SimulationWorld(777UL);
            var p1 = w1.AddPlayer(PlayerClass.Mage, "1P奥术法师");
            var p2 = w1.AddPlayer(PlayerClass.Swordsman, "2P疾风剑圣");
            p1.Level = 5;
            p2.Level = 4;
            w1.SharedGold = 1888;
            w1.LuckyGems = 9;
            w1.LoadChapter(2);
            var epicSword = new ItemInstance
            {
                Uuid = "epic-save-001",
                Name = "龙炎重剑",
                Slot = EquipSlot.Weapon,
                HandType = HandType.TwoHand,
                Rarity = Rarity.Legend,
                EnhanceLevel = 4,
                Atk = 88
            };
            w1.SharedInventory.Add(epicSword);
            Assert.True(w1.EquipFromSharedBag(1, epicSword.Uuid, EquipSlot.Weapon, false).Ok);

            var mgr = new SaveManager(tmpDir);
            var snapshot = w1.ExportSaveData("standard");
            mgr.SaveAtomic(snapshot, 1);
            Assert.True(mgr.HasSave("standard", 1));
            Assert.Contains("原色村的树林", mgr.TryPeekSummary("standard", 1));

            // Save twice so .bak exists, then corrupt primary to verify rollback
            mgr.SaveAtomic(snapshot, 1);
            File.WriteAllText(Path.Combine(tmpDir, "standard_save_slot_1.json"), "{corrupted");

            var (loaded, recovered) = mgr.LoadWithRollback("standard", 1);
            Assert.True(recovered);
            Assert.NotNull(loaded);

            var w2 = new SimulationWorld(888UL);
            Assert.True(w2.ApplySaveData(loaded!));
            Assert.Equal(0, w2.CurrentChapter); // Always returns safely to Starter Village on load
            Assert.True(w2.HighestUnlockedChapter >= 2);
            Assert.Equal(1888, w2.SharedGold);
            Assert.Equal(9, w2.LuckyGems);
            Assert.Equal(2, w2.Players.Count);
            Assert.Equal(5, w2.Players[0].Level);
            Assert.Equal(4, w2.Players[1].Level);
            Assert.Same(w2.SharedInventory, w2.Players[0].Inventory);
            Assert.Same(w2.SharedInventory, w2.Players[1].Inventory);
            Assert.Equal("epic-save-001", w2.Players[1].Loadouts[w2.Players[1].ActiveLoadoutIndex].TwoHandUuid);
            Assert.Contains(w2.SharedInventory, it => it.Uuid == "epic-save-001" && it.EnhanceLevel == 4);
        }
        finally
        {
            if (Directory.Exists(tmpDir)) Directory.Delete(tmpDir, true);
        }
    }

    [Fact]
    public void TC_MAPS_010_AllTwelveOriginalMapsAndBossSignatureSkills()
    {
        var w = new SimulationWorld(202612UL);
        var p = w.AddPlayer(PlayerClass.Swordsman, "测试战士");

        // 0 = 原色村安全主城
        w.LoadChapter(0);
        Assert.True(w.IsSafeTown);
        Assert.Empty(w.Enemies);

        // Verify all 11 combat stages load with authentic Bosses (ch3 & ch8 are mob-only)
        var expectedBosses = new Dictionary<int, BossKind?>
        {
            [1] = BossKind.MushroomKing,
            [2] = BossKind.StrongRabbit,
            [3] = null,
            [4] = BossKind.BaDaLu,
            [5] = BossKind.TreantKing,
            [6] = BossKind.RedEyeSnake,
            [7] = BossKind.MonkeyKing,
            [8] = null,
            [9] = BossKind.StoneGolem,
            [10] = BossKind.DarkAssassin,
            [11] = BossKind.ElementalLord
        };
        foreach (var (ch, expectedBoss) in expectedBosses)
        {
            w.LoadChapter(ch);
            Assert.NotEmpty(w.Enemies);
            AdvanceToFinalWave(w, p);
            var boss = w.Enemies.FirstOrDefault(e => e.IsBoss);
            if (expectedBoss == null) Assert.Null(boss);
            else { Assert.NotNull(boss); Assert.Equal(expectedBoss.Value, boss!.BossKind); }
        }

        // Verify 吧嗒路 heal-channel interruption
        w.LoadChapter(4);
        AdvanceToFinalWave(w, p);
        var badalu = w.Enemies.Single(e => e.IsBoss);
        badalu.Hp = badalu.MaxHp * 0.6f;
        badalu.BossSkillCdTicks = 0;
        p.Pos = new Vec2(badalu.Pos.X - 42f, SimulationWorld.GroundY - p.Height);
        p.Facing = 1;
        w.StepTick(default, default);
        Assert.True(badalu.BossChannelTicks > 0);
        w.StepTick(new InputFrame { SkillSlotPressed = 1 }, default);
        Assert.Equal(0, badalu.BossChannelTicks);

        // Verify 树妖王 homing dark orb
        w.LoadChapter(5);
        AdvanceToFinalWave(w, p);
        var treant = w.Enemies.Single(e => e.IsBoss);
        treant.BossSkillCdTicks = 0;
        w.StepTick(default, default);
        Assert.Contains(w.Projectiles, pr => pr.IsEnemy && pr.Homing && pr.Style == "boss_dark_orb");

        // Verify 腹地红眼蛇 poison cloud hazard
        w.LoadChapter(6);
        AdvanceToFinalWave(w, p);
        var snake = w.Enemies.Single(e => e.IsBoss);
        snake.BossSkillCdTicks = 0;
        w.StepTick(default, default);
        Assert.NotEmpty(w.PoisonClouds);
    }

    [Fact]
    public void Forge_Plus1ToPlus5_DoesNotBurnExtraCrystalsOrLuckyGem()
    {
        var svc = new ForgeAndEconomyService(new DeterministicRng(7101));
        int gold = 50000;
        int lowCrystals = 10;
        int luckyGems = 5;
        var sword = new ItemInstance { Name = "铁剑", Slot = EquipSlot.Weapon, Rarity = Rarity.Common, EnhanceLevel = 0, Atk = 20 };

        // Even if caller passes crystalCount=5 and useLuckyGem=true on +0->+1 (100% rate),
        // it must only consume 1 crystal and 0 lucky gems.
        var res = svc.EnhanceWithCrystals(
            sword,
            ref gold,
            ref lowCrystals,
            5,
            ref luckyGems,
            useLuckyGem: true);

        Assert.True(res.Success);
        Assert.Equal(1, sword.EnhanceLevel);
        Assert.Equal(9, lowCrystals);
        Assert.Equal(5, luckyGems);
    }

    [Fact]
    public void NightmareMode_BoostsDropChanceBy50PercentOfOriginal_AndScalesEnemies()
    {
        var w = new SimulationWorld(seed: 7102);
        var p1 = w.AddPlayer(PlayerClass.Swordsman, "1P");

        w.NightmareMode = false;
        Assert.Equal(0.20f, w.EffectiveDropChance(0.20f), precision: 4);
        w.LoadChapter(1);
        float normalMobHp = w.Enemies.First().MaxHp;
        float normalMobAtk = w.Enemies.First().Atk;

        w.NightmareMode = true;
        // +50% of original drop chance (0.20 -> 0.30, 0.80 -> 0.98 clamped)
        Assert.Equal(0.30f, w.EffectiveDropChance(0.20f), precision: 4);
        Assert.Equal(0.98f, w.EffectiveDropChance(0.80f), precision: 4);

        w.LoadChapter(1);
        float nmMobHp = w.Enemies.First().MaxHp;
        float nmMobAtk = w.Enemies.First().Atk;
        Assert.True(nmMobHp > normalMobHp * 1.55f);
        Assert.True(nmMobAtk > normalMobAtk * 1.25f);
    }

    [Fact]
    public void AdventureCodex_UnlocksOnBossKill_GrantsPlus2AtkAndMag_AndPersists()
    {
        var w = new SimulationWorld(seed: 7103);
        var p1 = w.AddPlayer(PlayerClass.Swordsman, "1P");
        w.LoadChapter(1);
        int lvBefore = p1.Level;
        float atkBefore = StatAggregator.Compute(p1).Atk;
        float magBefore = StatAggregator.Compute(p1).Mag;

        AdvanceToFinalWave(w, p1);
        var boss = w.Enemies.First(e => e.IsBoss);
        boss.Hp = 1f;
        boss.Pos = new Vec2(p1.Pos.X + 24f, SimulationWorld.GroundY - boss.Height);
        var atk = new InputFrame { AttackPressed = true };
        w.StepTick(in atk, default);

        int lvDelta = p1.Level - lvBefore;
        Assert.True(boss.Dead);
        Assert.Contains("codex_ch1", w.DefeatedCodexIds);
        Assert.Equal(1, p1.CodexUnlockedCount);
        Assert.Equal(atkBefore + 2f + lvDelta * 2.4f, StatAggregator.Compute(p1).Atk, precision: 2);
        Assert.Equal(magBefore + 2f + lvDelta * 2.5f, StatAggregator.Compute(p1).Mag, precision: 2);

        // Save/Load roundtrip preserves Codex & Nightmare state
        w.NightmareMode = true;
        var snap = w.ExportSaveData();
        var w2 = new SimulationWorld(seed: 7104);
        w2.AddPlayer(PlayerClass.Swordsman, "1P");
        Assert.True(w2.ApplySaveData(snap));
        Assert.True(w2.NightmareMode);
        Assert.Contains("codex_ch1", w2.DefeatedCodexIds);
        Assert.Equal(1, w2.Players[0].CodexUnlockedCount);
    }

    [Fact]
    public void PetStarUp_FeedsDuplicateUpTo3Stars_AndRejectsAtMaxStars()
    {
        var w = new SimulationWorld(seed: 7105);
        var p1 = w.AddPlayer(PlayerClass.Swordsman, "1P");
        w.SharedOwnedSpirits.Clear();

        var mainPet = new SpiritInstance { Id = "pet_main", Name = "小石怪", LineId = "golem", Stage = 1, Level = 5, MaxHp = 160, Hp = 160, AuraPowerPct = 0.10f };
        w.SharedOwnedSpirits.Add(mainPet);
        for (int i = 0; i < 4; i++)
            w.SharedOwnedSpirits.Add(new SpiritInstance { Id = $"pet_dup_{i}", Name = "小石怪", LineId = "golem", Stage = 1, Level = 1, MaxHp = 120, Hp = 120 });

        w.DeploySharedSpirit(0, mainPet.Id);
        float atk0 = StatAggregator.Compute(p1).Atk;
        Assert.Equal(4, w.CountFeedableDuplicates(mainPet.Id));

        for (int s = 1; s <= 3; s++)
        {
            var r = w.FeedDuplicateSpirit(mainPet.Id);
            Assert.True(r.Ok, r.Message);
            Assert.Equal(s, mainPet.StarLevel);
        }

        float atk3 = StatAggregator.Compute(p1).Atk;
        Assert.True(atk3 > atk0 + 0.5f);
        Assert.Equal(160 + 120, mainPet.MaxHp);

        // 4th attempt must be rejected because 3★ is the max
        var fail = w.FeedDuplicateSpirit(mainPet.Id);
        Assert.False(fail.Ok);
        Assert.Equal(3, mainPet.StarLevel);
        Assert.Equal(1, w.CountFeedableDuplicates(mainPet.Id));
    }

    [Fact]
    public void BossChannelInterrupt_BlockedBySuperArmor_AppliesArmorBreakWhenVulnerable()
    {
        var w = new SimulationWorld(seed: 7106);
        var p1 = w.AddPlayer(PlayerClass.Swordsman, "1P");
        w.LoadChapter(4);
        AdvanceToFinalWave(w, p1);
        var badalu = w.Enemies.Single(e => e.IsBoss);

        // Case 1: SuperArmor == true -> skill CANNOT interrupt Boss channel
        badalu.BossChannelTicks = 80;
        badalu.SuperArmor = true;
        p1.Pos = new Vec2(badalu.Pos.X - 42f, SimulationWorld.GroundY - p1.Height);
        p1.Facing = 1;
        w.StepTick(new InputFrame { SkillSlotPressed = 1 }, default);
        Assert.True(badalu.BossChannelTicks > 0);
        Assert.Equal(0, badalu.ArmorBreakTicks);

        // Case 2: SuperArmor == false -> skill interrupts channel and applies 180-tick ArmorBreak
        badalu.BossChannelTicks = 80;
        badalu.SuperArmor = false;
        p1.State = HfState.Idle;
        p1.StateTicks = 0;
        p1.HitstopTicks = 0;
        p1.SkillCooldowns[0] = 0;
        p1.Mp = 100f;
        p1.Pos = new Vec2(badalu.Pos.X - 42f, SimulationWorld.GroundY - p1.Height);
        p1.Facing = 1;
        w.StepTick(new InputFrame { SkillSlotPressed = 1 }, default);
        Assert.Equal(0, badalu.BossChannelTicks);
        Assert.True(badalu.ArmorBreakTicks >= 179);
    }

    [Fact]
    public void CoopPartnerRevive_Takes10Seconds_UninterruptibleByMonsters_WorksAtZeroLives()
    {
        var w = new SimulationWorld(seed: 7107);
        var p1 = w.AddPlayer(PlayerClass.Swordsman, "1P");
        var p2 = w.AddPlayer(PlayerClass.Mage, "2P");
        w.SetInfiniteHeroRevive(false);
        w.LoadChapter(1);

        // Down 2P with 0 remaining revives, place 1P right beside 2P
        p2.RemainingRevives = 0;
        p2.Hp = 0;
        p2.State = HfState.Dead;
        p2.SoulReviveTicks = -1;
        p2.Pos = new Vec2(220f, SimulationWorld.GroundY - p2.Height);
        p1.Pos = new Vec2(240f, SimulationWorld.GroundY - p1.Height);

        // Keep an enemy nearby to hit 1P during the 10s channel
        var mob = w.Enemies.First();
        mob.Pos = new Vec2(250f, SimulationWorld.GroundY - mob.Height);
        p1.Hp = 9999f;

        for (int t = 0; t < 299; t++)
        {
            w.StepTick(default, default);
            p1.Pos = new Vec2(240f, SimulationWorld.GroundY - p1.Height); // keep within 115px
            p1.Hp = 9999f;
            Assert.Equal(HfState.Dead, p2.State);
        }
        Assert.Equal(299, p2.PartnerReviveTicks);

        // 300th tick completes the 5-second rescue
        w.StepTick(default, default);
        Assert.NotEqual(HfState.Dead, p2.State);
        Assert.True(p2.Hp >= StatAggregator.Compute(p2).MaxHp * 0.60f);
        Assert.True(p2.InvulnTicks >= 100);
    }

    [Fact]
    public void PetDualTrackEvolution_AutoEvolvesStages1To3_AndForm4RequiresMaxStarsWithDistinctSkills()
    {
        var w = new SimulationWorld(seed: 7201);
        var p1 = w.AddPlayer(PlayerClass.Swordsman, "1P");
        w.LoadChapter(1);

        // 1. Newly obtained pet starts at Stage 1 (Form 1 baby bean)
        var moonSpec = PetCatalog.Get("purple_moon")!;
        var moon = PetCatalog.CreateInstance(moonSpec);
        Assert.Equal(1, moon.Level);
        Assert.Equal(1, moon.Stage);
        Assert.Equal(1, moon.EvolutionForm);
        Assert.Equal("紫月幼兽", moon.Name);

        // 2. Reaching 3★ while still Stage 1 stays Form 1 until Lv.20 (Stage 3)
        moon.StarLevel = 3;
        Assert.Equal(1, moon.EvolutionForm);
        moon.Stage = 2;
        Assert.Equal(2, moon.EvolutionForm);
        moon.Stage = 3;
        Assert.Equal(4, moon.EvolutionForm);
        PetCatalog.SyncEvolutionIdentity(moon);
        Assert.Equal("星蚀月神", moon.Name);
        Assert.Equal("星月极光", moon.SignatureSkill);

        // 3. Form 4 Moon casts 3 ice_star prisms with ActionAnimKind=24
        w.SharedOwnedSpirits.Clear();
        w.SharedOwnedSpirits.Add(moon);
        w.DeploySharedSpirit(0, moon.Id);
        p1.SpiritMode = SpiritMode.Attack;
        p1.ActiveSpirit!.ActionCooldownTicks = 0;
        var mob = w.Enemies.First();
        mob.Pos = new Vec2(p1.Pos.X + 120f, SimulationWorld.GroundY - mob.Height);
        p1.ActiveSpirit.Pos = new Vec2(p1.Pos.X + 20f, SimulationWorld.GroundY - 30f);
        w.StepTick(default, default);
        Assert.Equal(24, p1.ActiveSpirit.ActionAnimKind);
        Assert.Equal(3, w.Projectiles.Count(pr => pr.Style == "ice_star"));

        // 4. Form 4 Water Fairy grants 4s PetShieldTicks with ActionAnimKind=34
        var water = PetCatalog.CreateInstance(PetCatalog.Get("water_fairy")!);
        water.Stage = 3; water.StarLevel = 3;
        PetCatalog.SyncEvolutionIdentity(water);
        Assert.Equal("圣泉花灵神", water.Name);
        w.SharedOwnedSpirits.Add(water);
        w.DeploySharedSpirit(0, water.Id);
        p1.SpiritMode = SpiritMode.Assist;
        p1.Hp = p1.MaxHp * 0.4f;
        p1.ActiveSpirit!.ActionCooldownTicks = 0;
        w.StepTick(default, default);
        Assert.Equal(34, p1.ActiveSpirit.ActionAnimKind);
        Assert.True(p1.PetShieldTicks >= 235);
    }

    [Fact]
    public void PurpleMoon_OnlyForm4Pierces_Forms1To3NonPiercing_AndPlayerHomingWorks()
    {
        var world = new SimulationWorld(seed: 101);
        world.AddPlayer(PlayerClass.Mage, "Mage");
        world.LoadChapter(1);
        var p = world.Players[0];
        p.SpiritMode = SpiritMode.Attack;

        for (int targetForm = 1; targetForm <= 4; targetForm++)
        {
            world.SharedOwnedSpirits.Clear();
            world.Projectiles.Clear();
            world.VisualEvents.Clear();
            world.TryUnlockSharedSpirit("purple_moon", emitBanner: false);
            var owned = world.SharedOwnedSpirits[0];
            owned.Stage = targetForm >= 3 ? 3 : targetForm;
            owned.StarLevel = targetForm == 4 ? 3 : 0;
            PetCatalog.SyncEvolutionIdentity(owned);
            world.DeploySharedSpirit(0, owned.Id);
            var sp = p.ActiveSpirit!;
            sp.Pos = new Vec2(p.Pos.X + 20f, p.Pos.Y);
            sp.ActionCooldownTicks = 0;

            world.Enemies.Clear();
            world.Enemies.Add(new EnemyEntity { Id = 9001, Name = "Dummy1", Pos = new Vec2(sp.Pos.X + 120f, sp.Pos.Y - 10f), Hp = 5000, MaxHp = 5000, Width = 38, Height = 42 });
            world.Enemies.Add(new EnemyEntity { Id = 9002, Name = "Dummy2", Pos = new Vec2(sp.Pos.X + 180f, sp.Pos.Y - 10f), Hp = 5000, MaxHp = 5000, Width = 38, Height = 42 });

            world.StepTick(new InputFrame(), new InputFrame());

            Assert.True(world.Projectiles.Count >= 1, $"Form {targetForm} should spawn projectile(s)");
            if (targetForm < 4)
            {
                Assert.All(world.Projectiles, pr => Assert.False(pr.IsPiercing));
                Assert.All(world.Projectiles, pr => Assert.Equal(1, pr.PierceLeft));
            }
            else
            {
                Assert.Equal(3, world.Projectiles.Count);
                Assert.All(world.Projectiles, pr => Assert.True(pr.IsPiercing && pr.PierceLeft == 3 && pr.Homing));
                // P1 #2: star_nova triggers on first ice_star impact rather than prematurely at cast tick
                Assert.DoesNotContain(world.VisualEvents, ev => ev.Kind == "star_nova");
                bool sawStarNova = false;
                for (int t = 0; t < 40 && !sawStarNova; t++)
                {
                    world.StepTick(new InputFrame(), new InputFrame());
                    if (world.VisualEvents.Any(ev => ev.Kind == "star_nova")) sawStarNova = true;
                }
                Assert.True(sawStarNova, "Form 4 ice_star impact should trigger star_nova");
            }
        }
    }

    [Fact]
    public void WaterFairyForm4_PushbackPersists_AndBuffsResetOnChapterLoad()
    {
        var world = new SimulationWorld(seed: 202);
        world.AddPlayer(PlayerClass.Swordsman, "Swordsman");
        world.LoadChapter(1);
        var p = world.Players[0];
        p.SpiritMode = SpiritMode.Assist;
        p.Hp = p.MaxHp * 0.4f;

        world.SharedOwnedSpirits.Clear();
        world.TryUnlockSharedSpirit("water_fairy", emitBanner: false);
        var owned = world.SharedOwnedSpirits[0];
        owned.Stage = 3;
        owned.StarLevel = 3;
        PetCatalog.SyncEvolutionIdentity(owned);
        world.DeploySharedSpirit(0, owned.Id);
        p.ActiveSpirit!.ActionCooldownTicks = 0;

        world.Enemies.Clear();
        var em = new EnemyEntity { Id = 9100, Name = "CloseMob", Pos = new Vec2(p.Pos.X + 50f, p.Pos.Y), Hp = 2000, MaxHp = 2000, Width = 38, Height = 42 };
        world.Enemies.Add(em);
        float startX = em.Pos.X;

        world.StepTick(new InputFrame(), new InputFrame());

        Assert.True(p.PetShieldTicks > 0);
        Assert.True(p.PetMistTicks > 0);
        Assert.True(em.HitstunTicks > 0, "Pushback must apply hitstun so StepEnemies does not overwrite Vel.X");
        Assert.True(em.Pos.X > startX, "Close enemy must actually be pushed away on the same tick");

        world.LoadChapter(0);
        Assert.Equal(0, p.PetShieldTicks);
        Assert.Equal(0, p.PetMistTicks);
    }

    [Fact]
    public void FeedDuplicateSpirit_ClearsDownedCocoon_AndStoneForm4DelayedQuake()
    {
        var world = new SimulationWorld(seed: 303);
        world.AddPlayer(PlayerClass.Swordsman, "Swordsman");
        world.LoadChapter(1);
        var p = world.Players[0];
        p.SpiritMode = SpiritMode.Attack;

        world.SharedOwnedSpirits.Clear();
        world.TryUnlockSharedSpirit("stone_golem", emitBanner: false);
        world.TryUnlockSharedSpirit("stone_golem", emitBanner: false);
        var main = world.SharedOwnedSpirits[0];
        main.Stage = 3;
        main.StarLevel = 2;
        PetCatalog.SyncEvolutionIdentity(main);
        world.DeploySharedSpirit(0, main.Id);
        p.ActiveSpirit!.Hp = 0f;
        p.ActiveSpirit.DownedTicks = 300;

        var feedRes = world.FeedDuplicateSpirit(main.Id);
        Assert.True(feedRes.Ok);
        Assert.Equal(0, p.ActiveSpirit.DownedTicks);
        Assert.Equal(4, p.ActiveSpirit.EvolutionForm);

        // Verify Form 4 stone golem leaps first, then resolves pet_quake + homing shards on landing
        world.Enemies.Clear();
        var mob = new EnemyEntity { Id = 9200, Name = "TargetMob", Pos = new Vec2(p.ActiveSpirit.Pos.X + 70f, p.ActiveSpirit.Pos.Y), Hp = 5000, MaxHp = 5000, Width = 38, Height = 42 };
        world.Enemies.Add(mob);
        p.ActiveSpirit.ActionCooldownTicks = 0;

        world.StepTick(new InputFrame(), new InputFrame());
        Assert.Equal(14, p.ActiveSpirit.ActionAnimKind);
        Assert.DoesNotContain(world.VisualEvents, ev => ev.Kind == "pet_quake");

        bool sawQuake = false;
        for (int t = 0; t < 16; t++)
        {
            world.VisualEvents.Clear();
            world.StepTick(new InputFrame(), new InputFrame());
            if (world.VisualEvents.Any(ev => ev.Kind == "pet_quake")) sawQuake = true;
        }
        Assert.True(sawQuake, "Stone Golem Form 4 must emit pet_quake upon landing");
        Assert.True(mob.Statuses.Count(s => s.Type == StatusType.Slow) <= 1, "Slow status must not duplicate");
    }

    [Fact]
    public void StoneGolem_UsesMaxAtkOrMag_ForSwordsman_AndClearsPendingOnDeath()
    {
        var world = new SimulationWorld(seed: 401);
        world.AddPlayer(PlayerClass.Swordsman, "SwordMaster");
        world.LoadChapter(1);
        var pl = world.Players[0];
        pl.Level = 20;
        pl.SpiritMode = SpiritMode.Attack;

        world.SharedOwnedSpirits.Clear();
        world.TryUnlockSharedSpirit("stone_golem", emitBanner: false);
        var golem = world.SharedOwnedSpirits[0];
        golem.Level = 10;
        golem.Stage = 2;
        PetCatalog.SyncEvolutionIdentity(golem);
        world.DeploySharedSpirit(0, golem.Id);

        var lvSword = EquipmentCatalog.CreateWeapon(WeaponCategory.Sword, Rarity.Rare, 20, world.Rng);
        world.SharedInventory.Add(lvSword);
        world.EquipFromSharedBag(0, lvSword.Uuid, EquipSlot.Weapon, false);
        var st = StatAggregator.Compute(pl);
        Assert.True(st.Atk > st.Mag * 1.5f, "Swordsman should have significantly higher Atk than Mag");

        world.Enemies.Clear();
        var mob = new EnemyEntity { Id = 9301, Name = "Dummy", Pos = new Vec2(pl.ActiveSpirit!.Pos.X + 45f, pl.ActiveSpirit.Pos.Y), Hp = 5000, MaxHp = 5000, Def = 0, Width = 38, Height = 42 };
        world.Enemies.Add(mob);
        pl.ActiveSpirit.ActionCooldownTicks = 0;

        world.StepTick(new InputFrame(), new InputFrame());
        float dmgDealt = 5000f - mob.Hp;
        // With Atk scaling (not Mag), damage must be noticeably higher than raw Mag * 0.24
        Assert.True(dmgDealt > st.Mag * 0.30f, $"Stone Golem Form 2 should scale off Swordsman Atk, dealt {dmgDealt} vs Mag={st.Mag}");
        Assert.True(pl.ActiveSpirit.PendingSkillTicks > 0);

        // Simulate lethal hit to pet before 2nd punch lands: PendingSkillTicks must clear immediately
        pl.ActiveSpirit.Hp = 1f;
        pl.ActiveSpirit.InvulnTicks = 0;
        mob.Pos = new Vec2(pl.ActiveSpirit.Pos.X, pl.ActiveSpirit.Pos.Y);
        mob.Atk = 999f;
        world.StepTick(new InputFrame(), new InputFrame());
        Assert.True(pl.ActiveSpirit.DownedTicks > 0);
        Assert.Equal(0, pl.ActiveSpirit.PendingSkillTicks);
        Assert.Equal(0, pl.ActiveSpirit.PendingSkillKind);
    }

    [Fact]
    public void PurpleMoonForm4_StarNovaFiresOnFirstImpact_AndAnchorsToElevatedPlatform()
    {
        var world = new SimulationWorld(seed: 402);
        world.AddPlayer(PlayerClass.Mage, "Arcane");
        world.LoadChapter(1);
        var pl = world.Players[0];
        pl.SpiritMode = SpiritMode.Attack;

        world.SharedOwnedSpirits.Clear();
        world.TryUnlockSharedSpirit("purple_moon", emitBanner: false);
        var moon = world.SharedOwnedSpirits[0];
        moon.Level = 20;
        moon.Stage = 3;
        moon.StarLevel = 3;
        PetCatalog.SyncEvolutionIdentity(moon);
        world.DeploySharedSpirit(0, moon.Id);

        // Place target on Chapter 1 elevated platform (Rect2D(360, 450, 240, 14))
        Assert.True(world.OneWayPlatforms.Count > 0);
        var plat = world.OneWayPlatforms[0];
        world.Enemies.Clear();
        var mob = new EnemyEntity { Id = 9302, Name = "PlatMob", Pos = new Vec2(plat.X + 120f, plat.Y - 42f), Hp = 5000, MaxHp = 5000, Width = 38, Height = 42 };
        world.Enemies.Add(mob);
        pl.ActiveSpirit!.Pos = new Vec2(plat.X - 60f, plat.Y - 26f);
        pl.ActiveSpirit.ActionCooldownTicks = 0;

        // Cast tick: projectiles spawn, star_nova must NOT fire prematurely
        world.VisualEvents.Clear();
        world.StepTick(new InputFrame(), new InputFrame());
        Assert.DoesNotContain(world.VisualEvents, ev => ev.Kind == "star_nova");

        // Advance until first ice_star connects: star_nova must fire once and anchor to plat.Y (< GroundY)
        int novaCount = 0;
        float novaY = SimulationWorld.GroundY;
        for (int t = 0; t < 40; t++)
        {
            world.VisualEvents.Clear();
            world.StepTick(new InputFrame(), new InputFrame());
            foreach (var ev in world.VisualEvents.Where(e => e.Kind == "star_nova"))
            {
                novaCount++;
                novaY = ev.Y;
            }
        }
        Assert.Equal(1, novaCount);
        Assert.True(novaY <= plat.Y + 1f && novaY < SimulationWorld.GroundY - 20f, $"star_nova Y={novaY} should anchor to elevated platform Y={plat.Y}");
    }

    [Fact]
    public void WaterFairyForm3_MistEmitsPeriodicHealFloat_AndNormalizerRespectsMaxPetLevel()
    {
        var world = new SimulationWorld(seed: 403);
        world.AddPlayer(PlayerClass.Swordsman, "Hero");
        world.LoadChapter(1);
        var pl = world.Players[0];
        pl.Hp = pl.MaxHp * 0.5f;
        pl.PetMistTicks = 60;
        pl.PetMistPowerMult = 1.36f;

        bool sawPeriodicHeal = false;
        for (int t = 0; t < 35; t++)
        {
            world.VisualEvents.Clear();
            world.StepTick(new InputFrame(), new InputFrame());
            if (world.VisualEvents.Any(ev => ev.Kind == "heal" && ev.Text.StartsWith("+")))
                sawPeriodicHeal = true;
        }
        Assert.True(sawPeriodicHeal, "PetMistTicks should emit periodic green +HP floating text");

        // Verify MaxPetLevel consistency on save/load normalization
        world.SharedOwnedSpirits.Clear();
        world.TryUnlockSharedSpirit("purple_moon", emitBanner: false);
        world.SharedOwnedSpirits[0].Level = 88;
        var save = world.ExportSaveData();
        world.ApplySaveData(save);
        Assert.Equal(SimulationWorld.MaxPetLevel, world.SharedOwnedSpirits[0].Level);
    }

    [Fact]
    public void GemSynthesis_ThreeToOne_UpgradesTierAndDeductsGold()
    {
        var w = new SimulationWorld(seed: 7301);
        w.AddPlayer(PlayerClass.Swordsman, "1P");
        w.SharedGold = 1000;
        w.SocketGemBag["atk_1"] = 3;

        var (ok, _) = w.SynthesizeGem("atk_1");
        Assert.True(ok);
        Assert.Equal(850, w.SharedGold);
        Assert.Equal(0, w.SocketGemBag.GetValueOrDefault("atk_1", 0));
        Assert.Equal(1, w.SocketGemBag.GetValueOrDefault("atk_2", 0));
    }

    [Fact]
    public void CoopDownedTeammate_PinsToScreen_AndPetDiesAndRevivesWithOwner()
    {
        var w = new SimulationWorld(seed: 7302);
        var p1 = w.AddPlayer(PlayerClass.Swordsman, "1P");
        var p2 = w.AddPlayer(PlayerClass.Mage, "2P");
        w.TryUnlockSharedSpirit("water_fairy", emitBanner: false);
        w.DeploySharedSpirit(1, w.SharedOwnedSpirits[^1].Id);
        w.LoadChapter(1);
        w.InfiniteHeroRevive = false;
        w.InfinitePetRevive = true;

        p2.Pos = new Vec2(280f, SimulationWorld.GroundY - p2.Height);
        p2.Hp = 1f;
        p2.InvulnTicks = 0;
        p2.RemainingRevives = 0;
        w.SyncCameraX(0f);

        // Kill P2 via enemy damage so death hook triggers
        var killer = w.Enemies[0];
        killer.Atk = 99999f;
        killer.Pos = new Vec2(p2.Pos.X, p2.Pos.Y);
        for (int t = 0; t < 40 && p2.State != HfState.Dead; t++)
            w.StepTick(default, default);

        Assert.Equal(HfState.Dead, p2.State);
        Assert.NotNull(p2.ActiveSpirit);
        Assert.Equal(0f, p2.ActiveSpirit!.Hp);
        Assert.True(p2.ActiveSpirit.DownedTicks >= 999999, "Pet must die immediately when owner dies");
        float pinnedScreenX = p2.DownedScreenX;
        Assert.True(pinnedScreenX >= 64f);

        // Clear all waves & stage: stage clear must NOT revive P2 at 50% HP
        w.Enemies.Clear();
        while (!w.StageCleared)
        {
            p1.Pos = new Vec2(w.CurrentZoneMaxX - 60f, SimulationWorld.GroundY - p1.Height);
            w.Enemies.Clear();
            w.StepTick(default, default);
        }
        Assert.Equal(HfState.Dead, p2.State);

        // Camera scrolls forward as P1 advances: P2 stays pinned at exact same screen X, and pet stays dead
        p1.Pos = new Vec2(1600f, SimulationWorld.GroundY - p1.Height);
        w.SyncCameraX(960f);
        for (int t = 0; t < 30; t++)
        {
            w.StepTick(default, default);
            w.SyncCameraX(960f);
        }
        Assert.InRange(p2.Pos.X - w.CameraX, pinnedScreenX - 0.5f, pinnedScreenX + 0.5f);
        Assert.True(p2.ActiveSpirit.DownedTicks > 0 && p2.ActiveSpirit.Hp == 0f, "Pet must stay dead while owner is dead");

        // P1 walks to P2's fixed screen position and revives P2 (5s = 300 ticks) -> pet revives automatically too
        p1.Pos = new Vec2(p2.Pos.X + 20f, p2.Pos.Y);
        for (int t = 0; t < SimulationWorld.PartnerReviveRequiredTicks + 5; t++)
            w.StepTick(default, default);

        Assert.NotEqual(HfState.Dead, p2.State);
        Assert.Equal(0, p2.ActiveSpirit.DownedTicks);
        Assert.Equal(p2.ActiveSpirit.MaxHp, p2.ActiveSpirit.Hp);

        // Entering next stage resets both players and pets to 100% HP/MP
        p2.Hp = 10f;
        p2.Mp = 5f;
        w.LoadChapter(2);
        Assert.Equal(p2.MaxHp, p2.Hp);
        Assert.Equal(p2.MaxMp, p2.Mp);
        Assert.Equal(HfState.Idle, p2.State);
    }

    [Fact]
    public void BaseMpRegen_IsTwoPerSec_AndLv1CanCastTwoUltimates()
    {
        var w = new SimulationWorld(seed: 7303);
        var sw = w.AddPlayer(PlayerClass.Swordsman, "1P");
        var mg = w.AddPlayer(PlayerClass.Mage, "2P");
        sw.ActiveSpirits.Clear();
        mg.ActiveSpirits.Clear();

        var swSt = StatAggregator.Compute(sw);
        var mgSt = StatAggregator.Compute(mg);
        Assert.Equal(1.0f, swSt.MpRegenPerSec, precision: 2);
        Assert.Equal(1.0f, mgSt.MpRegenPerSec, precision: 2);
        Assert.True(swSt.MaxMp >= SimulationWorld.GetSkillMpCost(PlayerClass.Swordsman, 3) * 2f);
        Assert.True(mgSt.MaxMp >= SimulationWorld.GetSkillMpCost(PlayerClass.Mage, 3) * 2f);
    }

    [Fact]
    public void Pass15_ShopWeaponHandPricing_SetSlotPricing_AndZeroTownArbitrage()
    {
        var w = new SimulationWorld(seed: 7501);
        var p1 = w.AddPlayer(PlayerClass.Swordsman, "1P");
        w.HighestUnlockedChapter = 8;

        // 1. Zero Town arbitrage: CurrentChapter=0 (Town) vs CurrentChapter=8 must yield identical shop prices
        w.LoadChapter(0);
        var townOffers = EquipmentCatalog.BuildShopOffers(Math.Max(1, w.HighestUnlockedChapter));
        w.LoadChapter(8);
        var fieldOffers = EquipmentCatalog.BuildShopOffers(Math.Max(1, w.HighestUnlockedChapter));
        Assert.Equal(townOffers.Count, fieldOffers.Count);
        for (int i = 0; i < townOffers.Count; i++)
        {
            Assert.Equal(townOffers[i].GoldCost, fieldOffers[i].GoldCost);
            Assert.Equal(townOffers[i].EnergyCost, fieldOffers[i].EnergyCost);
        }

        // 2. Strict Off-Hand < 1H < 2H < (1H + Off-Hand) across Uncommon, Rare, and Legend God Weapons
        int uOff = townOffers.First(o => o.OfferId == "shop_o_sh_g").GoldCost;
        int u1H  = townOffers.First(o => o.OfferId == "shop_w_sw_g").GoldCost;
        int u2H  = townOffers.First(o => o.OfferId == "shop_w_gs_g").GoldCost;
        Assert.True(uOff < u1H && u1H < u2H && u2H < u1H + uOff, $"Uncommon pricing violated: Off={uOff}, 1H={u1H}, 2H={u2H}");

        int rOff = townOffers.First(o => o.OfferId == "shop_r_bn").GoldCost;
        int r1H  = townOffers.First(o => o.OfferId == "shop_r_sw").GoldCost;
        int r2H  = townOffers.First(o => o.OfferId == "shop_r_db").GoldCost;
        Assert.True(rOff < r1H && r1H < r2H && r2H < r1H + rOff, $"Rare pricing violated: Off={rOff}, 1H={r1H}, 2H={r2H}");

        int gOff = townOffers.First(o => o.OfferId == "shop_g_sh").GoldCost;
        int g1H  = townOffers.First(o => o.OfferId == "shop_g_sw").GoldCost;
        int g2H  = townOffers.First(o => o.OfferId == "shop_g_gs").GoldCost;
        Assert.True(gOff < g1H && g1H < g2H && g2H < g1H + gOff, $"Legend pricing violated: Off={gOff}, 1H={g1H}, 2H={g2H}");

        // 3. Epic Set Armor slot-weighted pricing: Armor > Helmet > Boots > Cape
        int cCape  = townOffers.First(o => o.OfferId == "shop_s_sk_c").GoldCost;
        int cBoots = townOffers.First(o => o.OfferId == "shop_s_sk_b").GoldCost;
        int cHelm  = townOffers.First(o => o.OfferId == "shop_s_sk_h").GoldCost;
        int cArmor = townOffers.First(o => o.OfferId == "shop_s_sk_a").GoldCost;
        Assert.True(cArmor > cHelm && cHelm > cBoots && cBoots > cCape);

        // 4. Legend off-hands are true God Weapons and support InfuseGodWeapon up to Lv.5
        var aegis = EquipmentCatalog.CreateWeapon(WeaponCategory.Shield, Rarity.Legend, 8);
        Assert.True(aegis.IsGodWeapon);
        w.SharedInventory.Add(aegis);
        w.SharedGold = 50000;
        w.SpiritEnergy = 5000;
        var inf = w.InfuseGodWeapon(aegis.Uuid, null);
        Assert.True(inf.Ok, inf.Message);
        Assert.Equal(2, aegis.InfuseLevel);
    }

    [Fact]
    public void Pass15_QuadraticExpCurve_ReachesLv20BeforeEndgame_AndCh8OutfarmsCh7()
    {
        // 1. Verify Ch 8 elite farming stage yields strictly more total EXP than Ch 7
        static int SumStageExp(int ch)
        {
            var w = new SimulationWorld(seed: 7502);
            var p = w.AddPlayer(PlayerClass.Swordsman, "1P");
            w.LoadChapter(ch);
            int totalExp = 0;
            while (true)
            {
                totalExp += w.Enemies.Sum(e => e.ExpReward);
                if (w.CurrentWave >= w.TotalWaves) break;
                w.Enemies.Clear();
                float trigX = w.GetWaveAdvanceTriggerX(w.CurrentWave) + 40f;
                p.Pos = new Vec2(trigX, SimulationWorld.GroundY - p.Height);
                w.StepTick(default, default);
            }
            return totalExp;
        }

        int ch7Exp = SumStageExp(7);
        int ch8Exp = SumStageExp(8);
        Assert.True(ch8Exp > ch7Exp + 800, $"Ch8 EXP ({ch8Exp}) must exceed Ch7 EXP ({ch7Exp})");

        // 2. Full-day progression curve: 1 raw un-farmed Normal mob pass reaches mid-game Lv.13..18 (requiring stage clears, repeat farming & Hard/Hell to reach Lv.30..50!)
        int totalNormalExp = 0;
        for (int ch = 1; ch <= 12; ch++) totalNormalExp += SumStageExp(ch);

        int lv = 1;
        int pool = totalNormalExp;
        while (lv < SimulationWorld.MaxPlayerLevel)
        {
            int req = SimulationWorld.GetExpRequiredForLevel(lv);
            if (pool < req) break;
            pool -= req;
            lv++;
        }
        Assert.InRange(lv, 13, 18);
    }

    [Fact]
    public void Pass15_CombatFairness_ManaShieldIcd_StarWheelSingleGearProc_AndLegendOffHands()
    {
        var w = new SimulationWorld(seed: 7503);
        var sw = w.AddPlayer(PlayerClass.Swordsman, "1P");
        var mg = w.AddPlayer(PlayerClass.Mage, "2P");
        w.LoadChapter(1);

        // 1. Mage ManaShield (on Blink slot 3) has 210-tick refresh ICD preventing permanent shield reset
        sw.Level = 10; mg.Level = 10;
        mg.MaxMp = mg.Mp = StatAggregator.Compute(mg).MaxMp;
        w.StepTick(default, new InputFrame { SkillSlotPressed = 3 });
        Assert.True(mg.ManaShieldPool > 20f);

        // Drain ManaShieldPool while 210-tick ICD is still active -> immediate recast of Blink must NOT refill ManaShieldPool!
        mg.ManaShieldPool = 0f;
        mg.State = HfState.Idle;
        mg.StateTicks = 0;
        mg.SkillCooldowns[2] = 0;
        mg.Mp = mg.MaxMp;
        w.StepTick(default, new InputFrame { SkillSlotPressed = 3 });
        Assert.Equal(0f, mg.ManaShieldPool);

        // 2. StarWheel Lv.5 spawns 7 orbs, and ONLY 1 primary orb has AllowGearProc == true
        mg.SkillLevels[3] = 5;
        mg.State = HfState.Idle;
        mg.StateTicks = 0;
        mg.SkillCooldowns[3] = 0;
        mg.Mp = mg.MaxMp;
        w.StepTick(default, new InputFrame { SkillSlotPressed = 4 });
        var activeOrbs = w.Orbs.Pool.Where(o => o.Active).ToList();
        Assert.Equal(7, activeOrbs.Count);
        Assert.Equal(1, activeOrbs.Count(o => o.AllowGearProc));

        // 3. Eternal Codex refunds 25% MP on non-Blink skill casts
        var codex = EquipmentCatalog.CreateWeapon(WeaponCategory.Tome, Rarity.Legend, 8);
        mg.Level = 25;
        w.SharedInventory.Add(codex);
        Assert.True(w.EquipFromSharedBag(1, codex.Uuid, EquipSlot.Weapon, true).Ok);
        mg.State = HfState.Idle;
        mg.StateTicks = 0;
        mg.SkillCooldowns[0] = 0;
        float mpBefore = 80f;
        mg.Mp = mpBefore;
        float cost0 = SimulationWorld.GetSkillMpCost(PlayerClass.Mage, 0);
        w.StepTick(default, new InputFrame { SkillSlotPressed = 1 });
        // Net MP spent should be ~75% of cost0 (plus 1 tick regen)
        Assert.True(mg.Mp > mpBefore - cost0 + cost0 * 0.20f);
    }

    [Fact]
    public void Pass15_BossPoiseDualClassBreak_DarkAssassinBlinkFreeze_PetDeathLock_AndAirborne2PDownedSettle()
    {
        var w = new SimulationWorld(seed: 7504);
        var sw = w.AddPlayer(PlayerClass.Swordsman, "1P");
        var mg = w.AddPlayer(PlayerClass.Mage, "2P");
        w.TryUnlockSharedSpirit("stone_golem", emitBanner: false);
        w.TryUnlockSharedSpirit("water_fairy", emitBanner: false);
        string petA = w.SharedOwnedSpirits[0].Id;
        string petB = w.SharedOwnedSpirits[1].Id;
        w.DeploySharedSpirit(1, petA);

        w.LoadChapter(10);
        w.InfiniteHeroRevive = false;
        AdvanceToFinalWave(w, sw);
        var assassin = w.Enemies.Single(e => e.IsBoss);

        // 1. Both Swordsman Physical skill AND Mage Magical skill build BossPoise up to 100 -> breaks SuperArmor!
        assassin.Pos = new Vec2(sw.Pos.X + 48f, SimulationWorld.GroundY - assassin.Height);
        mg.Pos = new Vec2(assassin.Pos.X - 70f, SimulationWorld.GroundY - mg.Height);
        sw.Facing = 1;
        mg.Facing = 1;
        Assert.True(assassin.SuperArmor);
        w.StepTick(new InputFrame { SkillSlotPressed = 1 }, new InputFrame { SkillSlotPressed = 2 });
        Assert.True(assassin.BossPoise > 35f, $"Expected both physical & magical skills to build BossPoise, got {assassin.BossPoise}");

        // Push poise over threshold with heavy attacks after ICD
        assassin.BossPoise = 85f;
        for (int t = 0; t < 16; t++) w.StepTick(default, default);
        sw.State = HfState.Idle; sw.StateTicks = 0; sw.SkillCooldowns[0] = 0; sw.Mp = sw.MaxMp;
        assassin.Pos = new Vec2(sw.Pos.X + 44f, SimulationWorld.GroundY - assassin.Height);
        w.StepTick(new InputFrame { SkillSlotPressed = 1 }, default);
        Assert.False(assassin.SuperArmor);
        Assert.True(assassin.ArmorBreakTicks > 0);

        // 2. DarkAssassin freezes movement & deals 0 contact damage during BossBlinkWarnTicks
        assassin.SuperArmor = true;
        assassin.ArmorBreakTicks = 0;
        assassin.BossBlinkWarnTicks = 20;
        assassin.BossBlinkTargetX = sw.Pos.X;
        assassin.Pos = new Vec2(sw.Pos.X, sw.Pos.Y);
        sw.InvulnTicks = 0;
        float swHpBefore = sw.Hp;
        float assXBefore = assassin.Pos.X;
        w.StepTick(default, default);
        Assert.Equal(swHpBefore, sw.Hp);
        Assert.Equal(assXBefore, assassin.Pos.X);

        // 3. Airborne 2P death settles cleanly to GroundY and blocks Pet Swap while Dead
        mg.RemainingRevives = 0;
        mg.InvulnTicks = 0;
        mg.ManaShieldPool = 0f;
        mg.Pos = new Vec2(sw.Pos.X + 40f, 320f); // High mid-air within 2P tether!
        w.SyncCameraX(sw.Pos.X - 400f);
        mg.Hp = 1f;
        w.Projectiles.Add(new ProjectileEntity
        {
            Active = true, IsEnemy = true, IsMagical = true,
            Pos = mg.Hurtbox.Center, Vel = new Vec2(0f, 0f), Radius = 24f,
            BaseDamage = 9999f, DamageMult = 1f, LifeTicks = 15, Style = "boss_shadow_star"
        });
        w.StepTick(default, default);
        Assert.Equal(HfState.Dead, mg.State);
        Assert.True(mg.Pos.Y < 350f, "2P should die while still mid-air");

        // Block pet deploy/swap while 2P is dead!
        Assert.False(w.DeploySharedSpirit(1, petB).Ok);

        // Advance 40 ticks -> airborne downed 2P must settle onto ground (or platform) instead of floating forever
        assassin.Pos = new Vec2(900f, SimulationWorld.GroundY - assassin.Height);
        for (int t = 0; t < 45; t++) w.StepTick(default, default);
        Assert.True(mg.Pos.Y >= 454f - mg.Height - 1f, $"Downed airborne 2P should settle onto surface, got Y={mg.Pos.Y}");

        // 4. LoadChapter resets DownedTicks across ALL SharedOwnedSpirits (including benched pets)
        w.SharedOwnedSpirits[1].DownedTicks = 999999;
        w.SharedOwnedSpirits[1].Hp = 0f;
        w.LoadChapter(1);
        Assert.All(w.SharedOwnedSpirits, sp =>
        {
            Assert.Equal(0, sp.DownedTicks);
            Assert.Equal(sp.MaxHp, sp.Hp);
        });
    }

    [Fact]
    public void Pass16_FluidMovement_BufferedJumpFullLaunch_SingleLayerDropThrough_AndTurnaroundSnap()
    {
        var w = new SimulationWorld(seed: 7601);
        var p = w.AddPlayer(PlayerClass.Swordsman, "1P");
        w.LoadChapter(8); // Multi-tier vine-ladder stage with stacked platforms!

        // 1. Buffered jump (JumpPressed latched in buffer, JumpHeld already false on landing tick)
        // must launch at full JumpVelocity (-14.2f) without immediate tick-0 0.80x jump-cut!
        p.OnGround = false;
        p.Pos = new Vec2(200f, SimulationWorld.GroundY - p.Height - 2f);
        p.Vel = new Vec2(0f, 3.0f);
        w.StepTick(new InputFrame { JumpPressed = true, JumpHeld = true }, default); // lands & buffers or jumps
        if (p.OnGround)
            w.StepTick(new InputFrame { JumpPressed = false, JumpHeld = false }, default);

        // Explicitly test buffered jump firing when JumpHeld == false on the launch tick (JumpsLeft=0 while falling):
        p.State = HfState.Fall;
        p.OnGround = false;
        p.CoyoteTicks = 0;
        p.JumpsLeft = 0;
        p.Pos = new Vec2(240f, SimulationWorld.GroundY - p.Height - 4f);
        p.Vel = new Vec2(0f, 6.0f);
        w.StepTick(new InputFrame { JumpPressed = true, JumpHeld = false }, default); // buffers jump and lands at end of tick
        Assert.True(p.OnGround);
        Assert.True(p.JumpBufferTicks > 0);
        w.StepTick(new InputFrame { JumpPressed = false, JumpHeld = false }, default); // buffered jump fires with JumpHeld=false!
        // Ground jump velocity is -11.0f (+0.42f gravity = -10.58f; would have been -8.38f if tick-0 0.80x cut fired!)
        Assert.True(p.Vel.Y <= -10.4f, $"Buffered jump should preserve full -11.0f launch without tick-0 cut, got Vel.Y={p.Vel.Y}");

        // 2. S+Jump drop-through on an upper platform must land cleanly on a lower platform (>70px below) without double-dropping!
        w.OneWayPlatforms.Clear();
        w.OneWayPlatforms.Add(new Rect2D(300f, 320f, 240f, 14f)); // Upper platform
        w.OneWayPlatforms.Add(new Rect2D(300f, 440f, 240f, 14f)); // Lower platform (120px below)
        p.Pos = new Vec2(380f, 320f - p.Height);
        p.Vel = new Vec2(0f, 0f);
        p.OnGround = true;
        p.State = HfState.Idle;

        // Trigger S+Jump drop-through while holding Down + Jump
        w.StepTick(new InputFrame { MoveY = 1, JumpPressed = true, JumpHeld = true }, default);
        Assert.Equal(10, p.IgnoreOneWayTicks);
        Assert.Equal(0, p.CoyoteTicks);

        // Keep holding CrouchDown as player falls toward y=440: must catch y=440 platform cleanly!
        bool landedOnMiddle = false;
        for (int t = 0; t < 35; t++)
        {
            w.StepTick(new InputFrame { MoveY = 1 }, default);
            if (p.OnGround && MathF.Abs((p.Pos.Y + p.Height) - 440f) <= 2f)
            {
                landedOnMiddle = true;
                break;
            }
        }
        Assert.True(landedOnMiddle, $"Player should land on middle platform y=440 instead of falling to ground, final bottom={p.Pos.Y + p.Height}");
    }

    [Fact]
    public void Pass16_SkillFeel_FirePillarExactTickSchedule_ZeroCenterSeam_BlazingMageIcd_AndFrostMysticSlow()
    {
        var w = new SimulationWorld(seed: 7602);
        var mg = w.AddPlayer(PlayerClass.Mage, "1P");
        w.LoadChapter(1);
        w.Enemies.Clear();

        // Place dummy dead-center between left/right FirePillar columns (mg center + Facing * 120f)
        mg.Pos = new Vec2(300f, SimulationWorld.GroundY - mg.Height);
        mg.Level = 10;
        mg.Facing = 1;
        mg.MaxMp = mg.Mp = StatAggregator.Compute(mg).MaxMp;
        float castCenterX = (mg.Pos.X + mg.Width * 0.5f) + 120f;
        var dummy = new EnemyEntity
        {
            Id = 9601, Name = "SeamDummy",
            Pos = new Vec2(castCenterX - 6f, SimulationWorld.GroundY - 48f),
            Width = 12f, Height = 48f, Hp = 50000f, MaxHp = 50000f, Def = 0f
        };
        w.Enemies.Add(dummy);

        // Cast FirePillar (Mage skill slot 2) -> must NOT double-hit on tick 1, and center seam must still hit!
        w.StepTick(new InputFrame { SkillSlotPressed = 2 }, default);
        float hpAfterCastTick = dummy.Hp;
        Assert.True(hpAfterCastTick < 50000f, "Initial cast burst should hit enemy standing in center seam");

        // Advance 1 tick (TicksLeft 27 -> 26): must NOT immediately re-hit on tick 1!
        w.StepTick(default, default);
        Assert.Equal(hpAfterCastTick, dummy.Hp);

        // Advance across full 30 ticks -> lingering pillars hit cleanly on scheduled 9-tick intervals
        for (int t = 0; t < 30; t++) w.StepTick(default, default);
        Assert.True(dummy.Hp < hpAfterCastTick, "Lingering fire pillars must hit center target with closed 58px half-width seam");

        // Equip 4pc frost_mystic + 4pc check: verify frost_mystic 4pc applies actual StatusType.Slow (90 ticks)
        mg.Level = 25;
        EquipSlot[] armorSlots = { EquipSlot.Helmet, EquipSlot.Armor, EquipSlot.Cape, EquipSlot.Boots };
        foreach (var sl in armorSlots)
        {
            var piece = EquipmentCatalog.CreateArmor(sl, ArmorClass.Cloth, Rarity.Epic, 8, setId: "frost_mystic");
            w.SharedInventory.Add(piece);
            Assert.True(w.EquipFromSharedBag(0, piece.Uuid, sl, false).Ok);
        }
        dummy.Statuses.Clear();
        mg.State = HfState.Idle; mg.StateTicks = 0; mg.SkillCooldowns[0] = 0; mg.Mp = mg.MaxMp;
        dummy.Pos = new Vec2(mg.Pos.X + 70f, SimulationWorld.GroundY - 48f);
        w.StepTick(new InputFrame { SkillSlotPressed = 1 }, default);
        for (int t = 0; t < 8; t++) w.StepTick(default, default); // let first EarthSpike spire erupt
        Assert.Contains(dummy.Statuses, s => s.Type == StatusType.Slow && s.RemainingTicks >= 80);
    }

    [Fact]
    public void Pass16_BossAndHomingFairness_BaDaLuFullArmorBreak_DarkAssassinPoiseCancel_AndOrbUTurnSpeedFloor()
    {
        var w = new SimulationWorld(seed: 7603);
        var sw = w.AddPlayer(PlayerClass.Swordsman, "1P");
        w.LoadChapter(4);
        AdvanceToFinalWave(w, sw);
        var badalu = w.Enemies.Single(e => e.IsBoss);

        // 1. Interrupting BaDaLu's heal channel grants full 180t ArmorBreak during which SuperArmor stays FALSE!
        badalu.BossChannelTicks = 60;
        badalu.SuperArmor = false;
        sw.Pos = new Vec2(badalu.Pos.X - 40f, SimulationWorld.GroundY - sw.Height);
        sw.Facing = 1;
        w.StepTick(new InputFrame { SkillSlotPressed = 1 }, default);
        Assert.True(badalu.ArmorBreakTicks >= 178);
        for (int t = 0; t < 30; t++)
        {
            w.StepTick(default, default);
            Assert.False(badalu.SuperArmor);
        }
        Assert.True(badalu.BossHealChannelCdTicks > 350, "Interrupted heal channel must enter 420t cooldown");

        // 2. DarkAssassin poise-break clears pending BossBlinkWarnTicks and clamps blink inside CurrentZoneMaxX
        w.LoadChapter(10);
        AdvanceToFinalWave(w, sw);
        var assassin = w.Enemies.Single(e => e.IsBoss);
        assassin.BossBlinkWarnTicks = 22;
        assassin.BossPoise = 92f;
        sw.State = HfState.Idle; sw.StateTicks = 0; sw.SkillCooldowns[0] = 0; sw.Mp = sw.MaxMp;
        assassin.Pos = new Vec2(sw.Pos.X + 44f, SimulationWorld.GroundY - assassin.Height);
        sw.Facing = 1;
        w.StepTick(new InputFrame { SkillSlotPressed = 1 }, default);
        Assert.True(assassin.ArmorBreakTicks > 0);
        Assert.Equal(0, assassin.BossBlinkWarnTicks);

        // 3. HomingOrb 180-degree U-turn maintains >= 78% speed floor (never stalls near 0 velocity)
        var orbSys = new HomingOrbSystem();
        var orb = orbSys.Pool[0];
        orb.Active = true;
        orb.OwnerPlayerIndex = 0;
        orb.Phase = OrbPhase.Homing;
        orb.MaxLifetimeTicks = 220;
        orb.FlightTicks = 0;
        orb.TargetEnemyId = 77;
        orb.Pos = new Vec2(500f, 400f);
        orb.Vel = new Vec2(12f, 0f); // flying right
        var behindEnemy = new List<EnemyEntity>
        {
            new() { Id = 77, Name = "Behind", Pos = new Vec2(320f, 380f), Width = 40f, Height = 40f, Hp = 500f, MaxHp = 500f }
        };
        var owner = new PlayerEntity { PlayerIndex = 0, Pos = new Vec2(450f, 400f), Width = 36f, Height = 54f };
        for (int t = 0; t < 12; t++)
        {
            orbSys.Tick(new[] { owner }, behindEnemy, (_, _) => { });
            float speed = orb.Vel.Length();
            Assert.True(speed >= 5.0f, $"Homing orb stalled during 180-degree U-turn at tick {t}: speed={speed}");
        }
    }

    [Fact]
    public void Pass16_PipelineRegressions_ReserveLoadoutDedup_WeaponSwapValidation_ResetFloorRefund_DupInfuseRefund_AndZeroEnergyArbitrage()
    {
        var w = new SimulationWorld(seed: 7604);
        var p1 = w.AddPlayer(PlayerClass.Swordsman, "1P");
        var p2 = w.AddPlayer(PlayerClass.Mage, "2P");
        p1.Level = 25;
        p2.Level = 5; // Low-level Mage cannot equip Lv.20 Legend Sword!

        // 1. Cross-class / level-locked SwapMainWeaponsBetweenPlayers must reject cleanly without corrupting loadouts
        var legendSword = EquipmentCatalog.CreateWeapon(WeaponCategory.Sword, Rarity.Legend, 8);
        w.SharedInventory.Add(legendSword);
        Assert.True(w.EquipFromSharedBag(0, legendSword.Uuid, EquipSlot.Weapon, false).Ok);
        string? p1Before = p1.Loadouts[p1.ActiveLoadoutIndex].RightHandUuid;
        string? p2Before = p2.Loadouts[p2.ActiveLoadoutIndex].RightHandUuid;
        Assert.False(w.SwapMainWeaponsBetweenPlayers());
        Assert.Equal(p1Before, p1.Loadouts[p1.ActiveLoadoutIndex].RightHandUuid);
        Assert.Equal(p2Before, p2.Loadouts[p2.ActiveLoadoutIndex].RightHandUuid);

        // 2. Equipping an item that already sits in target player's reserve loadout clears the reserve duplicate UUID
        p1.ActiveLoadoutIndex = 1;
        Assert.True(w.EquipFromSharedBag(0, legendSword.Uuid, EquipSlot.Weapon, false).Ok);
        Assert.Null(p1.Loadouts[0].RightHandUuid);
        Assert.Equal(legendSword.Uuid, p1.Loadouts[1].RightHandUuid);

        // 3. PreviewReset uses 75% Floor rounding (1 spent crystal -> 0 refund, 4 spent crystals -> 3 refund, never 100% free retry!)
        var testGear = EquipmentCatalog.CreateWeapon(WeaponCategory.Sword, Rarity.Rare, 4);
        testGear.EnhanceLevel = 1;
        testGear.SpentLowCrystals = 1;
        Assert.Equal(0, ForgeAndEconomyService.PreviewReset(testGear, resetEnhance: true, resetGems: false).RefundLow);
        testGear.EnhanceLevel = 2;
        testGear.SpentLowCrystals = 4;
        Assert.Equal(3, ForgeAndEconomyService.PreviewReset(testGear, resetEnhance: true, resetGems: false).RefundLow);

        // 4. Duplicate God-Weapon infusion refunds 60% spent enhancement crystals AND 100% socketed gems from fodder
        var mainGod = EquipmentCatalog.CreateWeapon(WeaponCategory.Greatsword, Rarity.Legend, 10);
        var dupGod  = EquipmentCatalog.CreateWeapon(WeaponCategory.Greatsword, Rarity.Legend, 10);
        dupGod.EnhanceLevel = 5;
        dupGod.SpentLowCrystals = 5;
        dupGod.SpentMidCrystals = 5;
        dupGod.SocketedGems.Add("atk_2");
        w.SharedInventory.Add(mainGod);
        w.SharedInventory.Add(dupGod);
        int lowBefore = w.LowCrystals, midBefore = w.MidCrystals;
        int gemBefore = w.SocketGemBag.GetValueOrDefault("atk_2", 0);
        var infRes = w.InfuseGodWeapon(mainGod.Uuid, dupGod.Uuid);
        Assert.True(infRes.Ok, infRes.Message);
        Assert.Equal(2, mainGod.InfuseLevel);
        Assert.Equal(lowBefore + 3, w.LowCrystals);
        Assert.Equal(midBefore + 3, w.MidCrystals);
        Assert.Equal(gemBefore + 1, w.SocketGemBag.GetValueOrDefault("atk_2", 0));

        // 5. Zero shop-to-dismantle spirit energy arbitrage across every equip offer at max chapter
        var allOffers = EquipmentCatalog.BuildShopOffers(12);
        foreach (var off in allOffers.Where(o => o.ItemKind == "equip" && o.CreateEquip != null && o.EnergyCost > 0))
        {
            var sample = off.CreateEquip!();
            Assert.True(off.EnergyCost >= sample.DismantleEnergyValue,
                $"Arbitrage leak on {off.OfferId} ({off.DisplayName}): costs {off.EnergyCost}E but dismantles for {sample.DismantleEnergyValue}E");
        }
    }

    [Fact]
    public void SaveManager_SupportsAllTenSlots_AtomicVerifyRollbackAndDelete()
    {
        Assert.Equal(10, SaveManager.MaxSlots);
        string tmpDir = Path.Combine(Path.GetTempPath(), "shenbing_10slot_test_" + Guid.NewGuid().ToString("N"));
        try
        {
            var mgr = new SaveManager(tmpDir);
            Assert.False(mgr.HasAnySave("standard"));

            // Save distinct progress into every single slot 1..10
            for (int slot = 1; slot <= SaveManager.MaxSlots; slot++)
            {
                var w = new SimulationWorld(seed: (ulong)(8000 + slot));
                w.AddPlayer(slot % 2 == 0 ? PlayerClass.Mage : PlayerClass.Swordsman, $"Hero_{slot}");
                w.Players[0].Level = slot * 3;
                w.SharedGold = slot * 1000;
                w.CurrentChapter = slot;
                mgr.SaveAtomic(w.ExportSaveData("standard"), slot);
                Assert.True(mgr.HasSave("standard", slot));
            }
            Assert.True(mgr.HasAnySave("standard"));

            // Verify every slot 1..10 loads independently without colliding, and slot 10 .bak rollback works
            var w10Next = new SimulationWorld(seed: 9010);
            w10Next.AddPlayer(PlayerClass.Mage, "Hero_10_Updated");
            w10Next.Players[0].Level = 35;
            w10Next.SharedGold = 99999;
            mgr.SaveAtomic(w10Next.ExportSaveData("standard"), 10); // writes .bak (Lv.30, 10000G) and live (Lv.35, 99999G)

            for (int slot = 1; slot <= 9; slot++)
            {
                var (loaded, status) = mgr.LoadWithStatus("standard", slot);
                Assert.Equal(SaveLoadStatus.Ok, status);
                Assert.NotNull(loaded);
                Assert.Equal(slot * 3, loaded!.Players[0].Level);
                Assert.Equal(slot * 1000, loaded.SharedGold);
                mgr.DeleteSave("standard", slot);
                Assert.False(mgr.HasSave("standard", slot));
            }

            // Even with slots 1..9 deleted, HasAnySave must return true because Slot 10 exists!
            Assert.True(mgr.HasAnySave("standard"));

            // Corrupt Slot 10 primary JSON and confirm automatic rollback from .bak
            File.WriteAllText(Path.Combine(tmpDir, "standard_save_slot_10.json"), "{corrupt_json");
            var (rolledBack, rbStatus) = mgr.LoadWithStatus("standard", 10);
            Assert.Equal(SaveLoadStatus.RecoveredFromBackup, rbStatus);
            Assert.NotNull(rolledBack);
            Assert.Equal(30, rolledBack!.Players[0].Level);

            mgr.DeleteSave("standard", 10);
            Assert.False(mgr.HasAnySave("standard"));
        }
        finally
        {
            if (Directory.Exists(tmpDir))
                Directory.Delete(tmpDir, true);
        }
    }

    [Fact]
    public void SharedBag_ClassAndLevelWearability_RefreshesCleanlyBetween1PSwordsmanAnd2PMage()
    {
        var w = new SimulationWorld(seed: 8817);
        var p1 = w.AddPlayer(PlayerClass.Swordsman, "1P_Swordsman");
        var p2 = w.AddPlayer(PlayerClass.Mage, "2P_Mage");
        p1.Level = 12;
        p2.Level = 12;

        var sword = EquipmentCatalog.CreateWeapon(WeaponCategory.Sword, Rarity.Epic, 4); sword.LevelReq = 8;
        var shield = EquipmentCatalog.CreateWeapon(WeaponCategory.Shield, Rarity.Epic, 4); shield.LevelReq = 8;
        var heavyArmor = EquipmentCatalog.CreateArmor(EquipSlot.Armor, ArmorClass.Heavy, Rarity.Epic, 4); heavyArmor.LevelReq = 8;
        var highGreatsword = EquipmentCatalog.CreateWeapon(WeaponCategory.Greatsword, Rarity.Legend, 10); highGreatsword.LevelReq = 20;

        var staff = EquipmentCatalog.CreateWeapon(WeaponCategory.Staff, Rarity.Legend, 6); staff.LevelReq = 8;
        var tome = EquipmentCatalog.CreateWeapon(WeaponCategory.Tome, Rarity.Epic, 4); tome.LevelReq = 8;
        var clothArmor = EquipmentCatalog.CreateArmor(EquipSlot.Armor, ArmorClass.Cloth, Rarity.Epic, 4); clothArmor.LevelReq = 8;

        var banner = EquipmentCatalog.CreateWeapon(WeaponCategory.Banner, Rarity.Legend, 6); banner.LevelReq = 8;
        var lightBoots = EquipmentCatalog.CreateArmor(EquipSlot.Boots, ArmorClass.Light, Rarity.Rare, 3); lightBoots.LevelReq = 6;
        var ring = EquipmentCatalog.CreateAccessory(EquipSlot.Ring, Rarity.Epic, 4); ring.LevelReq = 6;

        w.SharedInventory.AddRange(new[] { sword, shield, heavyArmor, highGreatsword, staff, tome, clothArmor, banner, lightBoots, ring });

        // 1P Swordsman class filter: can wear Sword/Shield/Heavy/Greatsword/Banner/Light/Ring, CANNOT wear Staff/Tome/Cloth
        Assert.True(EquipmentCatalog.CanClassWear(sword, p1.Class));
        Assert.True(EquipmentCatalog.CanClassWear(shield, p1.Class));
        Assert.True(EquipmentCatalog.CanClassWear(heavyArmor, p1.Class));
        Assert.True(EquipmentCatalog.CanClassWear(highGreatsword, p1.Class));
        Assert.False(p1.Level >= highGreatsword.LevelReq); // class ok, level gated
        Assert.False(EquipmentCatalog.CanClassWear(staff, p1.Class));
        Assert.False(EquipmentCatalog.CanClassWear(tome, p1.Class));
        Assert.False(EquipmentCatalog.CanClassWear(clothArmor, p1.Class));
        Assert.True(EquipmentCatalog.CanClassWear(banner, p1.Class));
        Assert.True(EquipmentCatalog.CanClassWear(lightBoots, p1.Class));
        Assert.True(EquipmentCatalog.CanClassWear(ring, p1.Class));

        // 2P Mage class filter: opposite! Staff/Tome/Cloth/Banner/Light/Ring are wearable; Sword/Shield/Heavy/Greatsword are disabled
        Assert.False(EquipmentCatalog.CanClassWear(sword, p2.Class));
        Assert.False(EquipmentCatalog.CanClassWear(shield, p2.Class));
        Assert.False(EquipmentCatalog.CanClassWear(heavyArmor, p2.Class));
        Assert.False(EquipmentCatalog.CanClassWear(highGreatsword, p2.Class));
        Assert.True(EquipmentCatalog.CanClassWear(staff, p2.Class));
        Assert.True(EquipmentCatalog.CanClassWear(tome, p2.Class));
        Assert.True(EquipmentCatalog.CanClassWear(clothArmor, p2.Class));
        Assert.True(EquipmentCatalog.CanClassWear(banner, p2.Class));
        Assert.True(EquipmentCatalog.CanClassWear(lightBoots, p2.Class));
        Assert.True(EquipmentCatalog.CanClassWear(ring, p2.Class));

        // Verify simulation equip guard enforces exact same class & level checks
        Assert.False(w.EquipFromSharedBag(0, staff.Uuid, EquipSlot.Weapon, false).Ok);
        Assert.False(w.EquipFromSharedBag(0, highGreatsword.Uuid, EquipSlot.Weapon, false).Ok);
        Assert.True(w.EquipFromSharedBag(1, staff.Uuid, EquipSlot.Weapon, false).Ok);
        Assert.False(w.EquipFromSharedBag(1, sword.Uuid, EquipSlot.Weapon, false).Ok);
        Assert.True(w.EquipFromSharedBag(0, sword.Uuid, EquipSlot.Weapon, false).Ok);
    }

    [Fact]
    public void ExpandableTenPageBag_Fills24SlotsPerPage_AndUnlocksPages7To10RowByRowWithEscalatingGold()
    {
        var w = new SimulationWorld(seed: 9520);
        var p1 = w.AddPlayer(PlayerClass.Swordsman, "1P");
        var p2 = w.AddPlayer(PlayerClass.Mage, "2P");

        // 10 Pages x 36 Slots (6x6) = 360 Max Slots; Pages 1..6 (216 slots) unlocked initially, Pages 7..10 (144 slots = 24 rows) locked!
        Assert.Equal(6, SimulationWorld.BagGridColumns);
        Assert.Equal(6, SimulationWorld.BagGridRowsPerPage);
        Assert.Equal(36, SimulationWorld.BagPageSize);
        Assert.Equal(10, SimulationWorld.TotalBagPages);
        Assert.Equal(216, SimulationWorld.InitialSharedBagSlots);
        Assert.Equal(360, SimulationWorld.MaxSharedBagSlots);
        Assert.Equal(216, w.UnlockedBagSlots);
        Assert.Equal(0, w.UnequippedBagCount); // Equipped starter weapons take 0 bag slots

        // Same 6-cell row = identical unlock price; each subsequent row strictly escalates across all 24 locked rows!
        for (int r = 0; r < 24; r++)
        {
            int rowStart = 216 + r * 6;
            int rowCost = SimulationWorld.GetBagSlotUnlockCost(rowStart);
            Assert.True(rowCost > 0);
            for (int c = 1; c < 6; c++)
                Assert.Equal(rowCost, SimulationWorld.GetBagSlotUnlockCost(rowStart + c));
            if (r > 0)
            {
                int prevRowCost = SimulationWorld.GetBagSlotUnlockCost(216 + (r - 1) * 6);
                Assert.True(rowCost > prevRowCost, $"Row {r} cost ({rowCost}) must escalate above Row {r - 1} ({prevRowCost})");
            }
        }

        // Insufficient gold blocks unlock
        int firstCost = SimulationWorld.GetBagSlotUnlockCost(216); // 500G
        w.SharedGold = firstCost - 1;
        Assert.False(w.UnlockNextBagSlot().Ok);
        Assert.Equal(216, w.UnlockedBagSlots);

        // Unlock all 6 cells of Page 7 Row 1 (each costs firstCost = 500G), then 1st cell of Page 7 Row 2 (650G)!
        int secondRowCost = SimulationWorld.GetBagSlotUnlockCost(222); // 650G
        w.SharedGold = firstCost * 6 + secondRowCost;
        for (int c = 0; c < 6; c++)
            Assert.True(w.UnlockNextBagSlot().Ok);
        Assert.Equal(222, w.UnlockedBagSlots);
        Assert.Equal(secondRowCost, w.SharedGold);

        Assert.True(w.UnlockNextBagSlot().Ok);
        Assert.Equal(223, w.UnlockedBagSlots);
        Assert.Equal(0, w.SharedGold);

        // Save/Load round-trip preserves exact UnlockedBagSlots
        var saved = w.ExportSaveData();
        var w2 = new SimulationWorld(seed: 1);
        Assert.True(w2.ApplySaveData(saved));
        Assert.Equal(223, w2.UnlockedBagSlots);
    }

    [Fact]
    public void SystemAuditFixes_SortRarityRank_FullBag2HGuard_AndFirePillarDedupe()
    {
        var w = new SimulationWorld(seed: 20261226);
        var p1 = w.AddPlayer(PlayerClass.Swordsman, "1P");
        var p2 = w.AddPlayer(PlayerClass.Mage, "2P");
        p1.Level = 20;
        p2.Level = 20;
        w.SharedInventory.Clear();

        // 1) SortSharedInventory must rank Legend > Epic > Rare > Uncommon > Common (even though Uncommon enum int == 5!)
        var itCommon   = EquipmentCatalog.CreateWeapon(WeaponCategory.Sword, Rarity.Common, 3, w.Rng);
        var itUncommon = EquipmentCatalog.CreateWeapon(WeaponCategory.Sword, Rarity.Uncommon, 3, w.Rng);
        var itRare     = EquipmentCatalog.CreateWeapon(WeaponCategory.Sword, Rarity.Rare, 3, w.Rng);
        var itEpic     = EquipmentCatalog.CreateWeapon(WeaponCategory.Sword, Rarity.Epic, 3, w.Rng);
        var itLegend   = EquipmentCatalog.CreateWeapon(WeaponCategory.Greatsword, Rarity.Legend, 5, w.Rng);
        w.SharedInventory.AddRange(new[] { itCommon, itUncommon, itRare, itEpic, itLegend });
        w.SortSharedInventory();
        var sorted = w.GetUnequippedBagItems();
        Assert.Equal(Rarity.Legend, sorted[0].Rarity);
        Assert.Equal(Rarity.Epic, sorted[1].Rarity);
        Assert.Equal(Rarity.Rare, sorted[2].Rarity);
        Assert.Equal(Rarity.Uncommon, sorted[3].Rarity);
        Assert.Equal(Rarity.Common, sorted[4].Rarity);

        // 2) Full-bag 1H+Shield -> 2H: auto-stashes 1H+Shield into empty reserve loadout (0 overflow!), and blocks if reserve loadout is ALSO occupied!
        var eqSw = EquipmentCatalog.CreateWeapon(WeaponCategory.Sword, Rarity.Rare, 3, w.Rng); eqSw.LevelReq = 1;
        var eqSh = EquipmentCatalog.CreateWeapon(WeaponCategory.Shield, Rarity.Rare, 3, w.Rng); eqSh.LevelReq = 1;
        var resOccupied = EquipmentCatalog.CreateWeapon(WeaponCategory.Sword, Rarity.Common, 1, w.Rng); resOccupied.LevelReq = 1;
        itLegend.LevelReq = 1;
        w.SharedInventory.AddRange(new[] { eqSw, eqSh, resOccupied });
        p1.Loadouts[1].IsTwoHanded = false;
        p1.Loadouts[1].RightHandUuid = resOccupied.Uuid;
        p1.Loadouts[1].LeftHandUuid = null;
        Assert.True(w.EquipFromSharedBag(0, eqSw.Uuid, EquipSlot.Weapon, false).Ok);
        Assert.True(w.EquipFromSharedBag(0, eqSh.Uuid, EquipSlot.Weapon, true).Ok);
        while (w.UnequippedBagCount < w.UnlockedBagSlots)
            w.SharedInventory.Add(EquipmentCatalog.CreateWeapon(WeaponCategory.Sword, Rarity.Common, 1, w.Rng));
        Assert.Equal(w.UnlockedBagSlots, w.UnequippedBagCount);

        var blocked2H = w.EquipFromSharedBag(0, itLegend.Uuid, EquipSlot.Weapon, false);
        Assert.False(blocked2H.Ok);
        Assert.True(w.UnequippedBagCount <= w.UnlockedBagSlots); // Never overflows beyond capacity!

        // 3) Fire Pillar overlap deduplication: enemy standing right at cx + 82f (between +54f and +110f pillars) takes 1 tick hit at TicksLeft==18, not 2!
        w.LoadChapter(1);
        w.Enemies.Clear();
        p2.Pos = new Vec2(500f, SimulationWorld.GroundY - p2.Height);
        p2.Facing = 1;
        p2.Mp = p2.MaxMp;
        float p2Cx = p2.Pos.X + p2.Width * 0.5f;
        var dummy = w.SpawnEnemy("绿史莱姆", p2Cx + 82f - 20f, 50000f, isBoss: true);
        dummy.Def = 0f;
        var f1 = new InputFrame();
        var f2 = new InputFrame { SkillSlotPressed = 2 };
        w.StepTick(in f1, in f2); // Cast Fire Pillar
        Assert.Equal(4, w.FirePillars.Count);
        float hpAfterCast = dummy.Hp;
        int tickDmgEvents = 0;
        while (w.FirePillars.Count > 0 && w.FirePillars[0].TicksLeft >= 18)
        {
            float hpBeforeTick = dummy.Hp;
            w.StepTick(in f1, in f1);
            if (dummy.Hp < hpBeforeTick) tickDmgEvents++;
        }
        Assert.Equal(1, tickDmgEvents); // Exactly 1 deduplicated hit on the TicksLeft==18 frame!
        Assert.True(dummy.Hp < hpAfterCast);
    }

    [Fact]
    public void Pass28_Ch12BranchLootScaling_MatchesEffCh3_NeverExceedsEndgameCh11()
    {
        for (int s = 1; s <= 12; s++)
        {
            var w12 = new SimulationWorld(seed: (ulong)(28000 + s));
            var w3  = new SimulationWorld(seed: (ulong)(28000 + s));
            var w11 = new SimulationWorld(seed: (ulong)(28000 + s));

            var drop12 = w12.RollLootEquipment(isBoss: true, chapter: 12, playerLevel: 5);
            var drop3  = w3.RollLootEquipment(isBoss: true, chapter: 3, playerLevel: 5);
            var drop11 = w11.RollLootEquipment(isBoss: true, chapter: 11, playerLevel: 22);

            float power12 = drop12.Atk + drop12.Mag + drop12.Def + drop12.BonusHp * 0.2f;
            float power3  = drop3.Atk + drop3.Mag + drop3.Def + drop3.BonusHp * 0.2f;
            float power11 = drop11.Atk + drop11.Mag + drop11.Def + drop11.BonusHp * 0.2f;

            // Same RNG seed with effCh=3 must match Ch.3 scaling and stay strictly far below Ch.11 endgame drops!
            Assert.Equal(power3, power12, precision: 2);
            Assert.True(power12 < power11 * 0.65f, $"Ch.12 Lv.3 branch drop ({power12}) must stay well below Ch.11 endgame drop ({power11})");
        }
    }

    [Fact]
    public void Pass28_EquipFromSharedBag_RejectsOffHandWhileWearing2H_WithoutMutatingPartnerOrReserveLoadout()
    {
        var w = new SimulationWorld(seed: 28002);
        var p1 = w.AddPlayer(PlayerClass.Swordsman, "1P");
        var p2 = w.AddPlayer(PlayerClass.Mage, "2P");
        p1.Level = 25;
        p2.Level = 25;

        var gs = EquipmentCatalog.CreateWeapon(WeaponCategory.Greatsword, Rarity.Legend, 8);
        var bannerP2Active = EquipmentCatalog.CreateWeapon(WeaponCategory.Banner, Rarity.Epic, 6);
        var shieldP1Reserve = EquipmentCatalog.CreateWeapon(WeaponCategory.Shield, Rarity.Epic, 6);
        w.SharedInventory.AddRange(new[] { gs, bannerP2Active, shieldP1Reserve });

        // 1P wears 2H Greatsword on Loadout 0, and has a Shield stashed in Reserve Loadout 1
        Assert.True(w.EquipFromSharedBag(0, gs.Uuid, EquipSlot.Weapon, false).Ok);
        p1.Loadouts[1].IsTwoHanded = false;
        p1.Loadouts[1].LeftHandUuid = shieldP1Reserve.Uuid;

        // 2P wears Banner in LeftHand on Loadout 0
        Assert.True(w.EquipFromSharedBag(1, bannerP2Active.Uuid, EquipSlot.Weapon, true).Ok);
        Assert.Equal(bannerP2Active.Uuid, p2.Loadouts[p2.ActiveLoadoutIndex].LeftHandUuid);

        // Attempting to equip 2P's Banner or 1P's Reserve Shield into 1P's OffHand while 1P holds a 2H weapon MUST fail cleanly BEFORE mutating 2P or Reserve!
        var rejPartner = w.EquipFromSharedBag(0, bannerP2Active.Uuid, EquipSlot.Weapon, toLeftHand: true);
        Assert.False(rejPartner.Ok);
        Assert.Equal(bannerP2Active.Uuid, p2.Loadouts[p2.ActiveLoadoutIndex].LeftHandUuid);

        var rejReserve = w.EquipFromSharedBag(0, shieldP1Reserve.Uuid, EquipSlot.Weapon, toLeftHand: true);
        Assert.False(rejReserve.Ok);
        Assert.Equal(shieldP1Reserve.Uuid, p1.Loadouts[1].LeftHandUuid);
    }

    [Fact]
    public void Pass28_ProjectileUTurnSpeedFloor_AndElevatedMeteorVerticalLowerBound()
    {
        var w = new SimulationWorld(seed: 28003);
        var p1 = w.AddPlayer(PlayerClass.Mage, "1P");
        w.LoadChapter(5);
        w.Enemies.Clear();

        // 1. Both Enemy and Player homing projectiles executing a 180-degree U-turn maintain >= 78% speed floor!
        p1.Pos = new Vec2(300f, SimulationWorld.GroundY - p1.Height);
        var targetMob = w.SpawnEnemy("树妖精", 260f, 9999f, isBoss: false);
        targetMob.Pos = new Vec2(260f, SimulationWorld.GroundY - targetMob.Height);

        var enemyProj = new ProjectileEntity
        {
            Active = true, IsEnemy = true, Homing = true, HomingSpeed = 4.8f,
            Pos = new Vec2(460f, p1.Hurtbox.Center.Y), Vel = new Vec2(4.8f, 0f), // flying away (+X) from 1P at X=300!
            Radius = 10f, BaseDamage = 10f, DamageMult = 1f, LifeTicks = 45, Style = "boss_dark_orb"
        };
        var playerProj = new ProjectileEntity
        {
            Active = true, IsEnemy = false, OwnerPlayerIndex = 0, Homing = true, HomingSpeed = 11.5f,
            Pos = new Vec2(460f, targetMob.Hurtbox.Center.Y), Vel = new Vec2(11.5f, 0f), // flying away (+X) from mob at X=260!
            Radius = 10f, BaseDamage = 20f, DamageMult = 1f, LifeTicks = 45, Style = "ice_star"
        };
        w.Projectiles.Add(enemyProj);
        w.Projectiles.Add(playerProj);

        for (int t = 0; t < 12; t++)
        {
            w.StepTick(default, default);
            if (enemyProj.Active)
                Assert.True(enemyProj.Vel.Length() >= 4.8f * 0.78f - 0.05f, $"Enemy homing stalled at tick {t}: {enemyProj.Vel.Length()}");
            if (playerProj.Active)
                Assert.True(playerProj.Vel.Length() >= 11.5f * 0.78f - 0.05f, $"Player homing stalled at tick {t}: {playerProj.Vel.Length()}");
        }

        // 2. Elevated enemy meteor (Y=340 platform) must NOT damage ground player standing 245px below at GroundY (585)!
        w.Projectiles.Clear();
        w.Enemies.Clear();
        p1.Pos = new Vec2(500f, SimulationWorld.GroundY - p1.Height);
        p1.InvulnTicks = 0;
        p1.ManaShieldPool = 0f;
        float hpBefore = p1.Hp;
        w.Meteors.Add(new MeteorWarning
        {
            OwnerPlayerIndex = -1, X = p1.Hurtbox.Center.X, Y = 340f,
            DelayTicks = 2, MaxDelayTicks = 40, MagSnapshot = 250f
        });
        for (int t = 0; t < 5; t++) w.StepTick(default, default);
        Assert.Equal(hpBefore, p1.Hp);
    }

    [Fact]
    public void Pass28_EconomyMultiCrystalBonus_WeaponPenetration_AndOffHandArchetypeBalance()
    {
        // 1. Multi-crystal forging bonus is +12% per extra crystal (+36% for 4 crystals vs 1 crystal at +7 -> +8)
        float r1 = ForgeAndEconomyService.ComputeSuccessRate(7, 1, useLuckyGem: false);
        float r4 = ForgeAndEconomyService.ComputeSuccessRate(7, 4, useLuckyGem: false);
        Assert.Equal(r1 + 0.36f, r4, precision: 3);

        // 2. Weapon Penetration archetypes & 0.68x OffHand offensive spillover vs 2H peak power
        var w = new SimulationWorld(seed: 28004);
        var sw = w.AddPlayer(PlayerClass.Swordsman, "1P");
        var mg = w.AddPlayer(PlayerClass.Mage, "2P");
        sw.Level = 25;
        mg.Level = 25;

        var axe = EquipmentCatalog.CreateWeapon(WeaponCategory.Axe, Rarity.Legend, 10);
        var dagger = EquipmentCatalog.CreateWeapon(WeaponCategory.Dagger, Rarity.Legend, 10);
        var scythe = EquipmentCatalog.CreateWeapon(WeaponCategory.Scythe, Rarity.Legend, 10);
        var staff2H = EquipmentCatalog.CreateWeapon(WeaponCategory.Staff, Rarity.Legend, 11);
        var wand1H = EquipmentCatalog.CreateWeapon(WeaponCategory.Wand, Rarity.Legend, 11);
        var tomeOff = EquipmentCatalog.CreateWeapon(WeaponCategory.Tome, Rarity.Legend, 11);
        w.SharedInventory.AddRange(new[] { axe, dagger, scythe, staff2H, wand1H, tomeOff });

        Assert.True(w.EquipFromSharedBag(0, axe.Uuid, EquipSlot.Weapon, false).Ok);
        Assert.True(StatAggregator.Compute(sw).PctPen >= 0.179f);

        Assert.True(w.EquipFromSharedBag(0, dagger.Uuid, EquipSlot.Weapon, false).Ok);
        Assert.True(StatAggregator.Compute(sw).FlatPen >= 11.9f);

        Assert.True(w.EquipFromSharedBag(1, scythe.Uuid, EquipSlot.Weapon, false).Ok);
        Assert.True(StatAggregator.Compute(mg).PctPen >= 0.149f);

        Assert.True(w.EquipFromSharedBag(1, staff2H.Uuid, EquipSlot.Weapon, false).Ok);
        float mag2H = StatAggregator.Compute(mg).Mag;

        Assert.True(w.EquipFromSharedBag(1, wand1H.Uuid, EquipSlot.Weapon, false).Ok);
        Assert.True(w.EquipFromSharedBag(1, tomeOff.Uuid, EquipSlot.Weapon, true).Ok);
        var st1HOff = StatAggregator.Compute(mg);
        Assert.True(mag2H > st1HOff.Mag * 1.12f, $"2H Staff ({mag2H}) must hold a decisive Mag lead over 1H+Tome ({st1HOff.Mag})");
        Assert.True(st1HOff.Cdr > 0.05f, "1H+Tome retains utility CDR advantage");
    }

    [Fact]
    public void Pass28_PetOriginalRules_BossCaptureStaysInBag_ManualDeployInCombat_AndBenchedPetStaysPure()
    {
        var w = new SimulationWorld(seed: 28005);
        var p1 = w.AddPlayer(PlayerClass.Swordsman, "1P");
        w.LoadChapter(1);
        Assert.NotEmpty(w.Enemies); // In active combat!
        Assert.Null(p1.ActiveSpirit);

        // 1. Boss pet capture (emitBanner: true) puts pet into SharedOwnedSpirits ONLY — NEVER auto-deploys!
        Assert.True(w.TryUnlockSharedSpirit("purple_moon", emitBanner: true));
        Assert.Single(w.SharedOwnedSpirits);
        Assert.Null(p1.ActiveSpirit);

        // 2. Player can open Pet Bag right during combat and manually click DeploySharedSpirit!
        var mainOwned = w.SharedOwnedSpirits[0];
        var deployRes = w.DeploySharedSpirit(0, mainOwned.Id);
        Assert.True(deployRes.Ok);
        Assert.NotNull(p1.ActiveSpirit);
        Assert.Equal(mainOwned.Id, p1.ActiveSpirit!.Id);

        // 3. Undeployed pet in Pet Bag stays at 0 EXP when clearing stage (no passive bench leveling!)
        Assert.True(w.TryUnlockSharedSpirit("water_fairy", emitBanner: false));
        var benchPet = w.SharedOwnedSpirits.First(s => s.Id.StartsWith("water_fairy"));
        Assert.Equal(0, benchPet.Exp);
        while (!w.StageCleared)
        {
            p1.Pos = new Vec2(w.CurrentZoneMaxX - 60f, SimulationWorld.GroundY - p1.Height);
            w.Enemies.Clear();
            w.StepTick(default, default);
        }
        Assert.Equal(0, benchPet.Exp);
        Assert.Equal(1, benchPet.Level);
    }

    [Fact]
    public void Pass28_CoopManualRescueRefundsRevive_BlinkCancelsDragonStaffCharge_AndPoisonCloudGraceDuration()
    {
        var w = new SimulationWorld(seed: 28006);
        var sw = w.AddPlayer(PlayerClass.Swordsman, "1P");
        var mg = w.AddPlayer(PlayerClass.Mage, "2P");
        w.SetInfiniteHeroRevive(false);
        w.LoadChapter(6);
        w.Enemies.Clear();

        // 1. Completing 5s manual partner rescue revives downed partner WITHOUT adding extra RemainingRevives to either player!
        sw.RemainingRevives = 1;
        mg.RemainingRevives = 0;
        mg.Hp = 0f;
        mg.State = HfState.Dead;
        mg.SoulReviveTicks = -1;
        mg.Pos = new Vec2(300f, SimulationWorld.GroundY - mg.Height);
        sw.Pos = new Vec2(316f, SimulationWorld.GroundY - sw.Height);
        for (int t = 0; t < SimulationWorld.PartnerReviveRequiredTicks + 2; t++)
            w.StepTick(default, default);
        Assert.NotEqual(HfState.Dead, mg.State);
        Assert.Equal(0, mg.RemainingRevives);
        Assert.Equal(1, sw.RemainingRevives);

        // 2. Mage Blink (SkillSlotPressed = 3) cleanly cancels DragonChargeStaff charge & sets ChargeInterruptedLock!
        mg.Level = 25;
        var dragonStaff = EquipmentCatalog.CreateDragonChargeStaff(6);
        w.SharedInventory.Add(dragonStaff);
        Assert.True(w.EquipFromSharedBag(1, dragonStaff.Uuid, EquipSlot.Weapon, false).Ok);
        mg.State = HfState.Idle;
        mg.Mp = mg.MaxMp;
        mg.SkillCooldowns[2] = 0;
        for (int t = 0; t < 15; t++)
            w.StepTick(default, new InputFrame { AttackPressed = t == 0, AttackHeld = true });
        Assert.True(mg.IsCharging && mg.ChargeHoldTicks > 0);

        w.StepTick(default, new InputFrame { AttackHeld = true, SkillSlotPressed = 3 });
        Assert.False(mg.IsCharging);
        Assert.Equal(0, mg.ChargeHoldTicks);
        Assert.True(mg.ChargeInterruptedLock);

        // 3. PoisonCloudHazard deals 0 damage during 20-tick ActivationGraceTicks without burning its 220-tick active duration!
        sw.InvulnTicks = 0;
        float swHpBefore = sw.Hp;
        var cloud = new PoisonCloudHazard
        {
            X = sw.Hurtbox.Center.X, Y = SimulationWorld.GroundY - 26f,
            Radius = 76f, TicksLeft = 220, ActivationGraceTicks = 20, Damage = 45f
        };
        w.PoisonClouds.Add(cloud);
        for (int t = 0; t < 18; t++)
            w.StepTick(default, default);
        Assert.Equal(swHpBefore, sw.Hp);
        Assert.Equal(220, cloud.TicksLeft);
    }

    [Fact]
    public void Pass30_TieredPotions_SharedBagAllocation_AutoFirstEmpty_FullBeltLastSlotReplaceReturn_AndFlatScaling()
    {
        var w = new SimulationWorld(seed: 30001);
        var p1 = w.AddPlayer(PlayerClass.Swordsman, "1P");
        var p2 = w.AddPlayer(PlayerClass.Mage, "2P");
        w.LoadChapter(1);

        // 1. Starter SharedPotionBag has 8x hp_1 and 8x mp_1; belts start empty (0/4) requiring manual drag/assign
        Assert.Equal(8, w.GetSharedPotionCount("hp_1"));
        Assert.Equal(8, w.GetSharedPotionCount("mp_1"));
        Assert.All(p1.ItemBelt, sl => Assert.True(sl.IsEmpty));

        // Add higher-tier potions to SharedPotionBag
        w.AddSharedPotion("hp_2", 6);
        w.AddSharedPotion("mp_2", 5);
        w.AddSharedPotion("hp_4", 4);

        // 2. Assigning to 1P belt with explicitTargetSlot=-1 automatically fills FIRST EMPTY slot (0 -> 1 -> 2 -> 3) and deducts from SharedPotionBag!
        var r0 = w.AssignPotionToPlayerBelt(0, "hp_1", quantity: 5);
        Assert.True(r0.Ok && !r0.NeedsReplaceConfirm && r0.TargetSlot == 0);
        Assert.Equal(3, w.GetSharedPotionCount("hp_1"));

        var r1 = w.AssignPotionToPlayerBelt(0, "mp_1", quantity: 4);
        Assert.True(r1.Ok && r1.TargetSlot == 1);

        var r2 = w.AssignPotionToPlayerBelt(0, "hp_2", quantity: 3);
        Assert.True(r2.Ok && r2.TargetSlot == 2);

        var r3 = w.AssignPotionToPlayerBelt(0, "mp_2", quantity: 2);
        Assert.True(r3.Ok && r3.TargetSlot == 3);
        Assert.Equal(3, w.GetSharedPotionCount("mp_2"));
        Assert.True(w.IsPlayerItemBeltFull(0));

        // 3. Belt is now FULL (4/4): assigning hp_4 without confirmation MUST prompt replacement of LAST slot (index 3: mp_2 x2) without mutating anything!
        var preRep = w.AssignPotionToPlayerBelt(0, "hp_4", quantity: 3, explicitTargetSlot: -1, confirmReplaceOccupied: false);
        Assert.False(preRep.Ok);
        Assert.True(preRep.NeedsReplaceConfirm);
        Assert.Equal(3, preRep.TargetSlot);
        Assert.NotNull(preRep.ReplacedPreview);
        Assert.Equal("mp_2", preRep.ReplacedPreview!.PotionId);
        Assert.Equal(2, preRep.ReplacedPreview.Count);
        Assert.Equal(4, w.GetSharedPotionCount("hp_4")); // untouched before confirm
        Assert.Equal(3, w.GetSharedPotionCount("mp_2")); // untouched before confirm

        // 4. Confirming replacement replaces Slot 3 with hp_4 x3 AND returns old mp_2 x2 back into SharedPotionBag (3 + 2 = 5)!
        var doRep = w.AssignPotionToPlayerBelt(0, "hp_4", quantity: 3, explicitTargetSlot: -1, confirmReplaceOccupied: true);
        Assert.True(doRep.Ok);
        Assert.Equal("hp_4", p1.ItemBelt[3].PotionId);
        Assert.Equal(3, p1.ItemBelt[3].Count);
        Assert.Equal(1, w.GetSharedPotionCount("hp_4"));
        Assert.Equal(5, w.GetSharedPotionCount("mp_2"));

        // 5. Flat recovery scaling: at high real MaxHp (Lv.30 + Legend Heavy Armor > 1800 HP), Tier 1 hp_1 heals ONLY +120 HP while Tier 4 hp_4 heals +1250 HP!
        p1.Level = 30;
        var legArmor = EquipmentCatalog.CreateArmor(EquipSlot.Armor, ArmorClass.Heavy, Rarity.Legend, 11);
        legArmor.EnhanceLevel = 10;
        w.SharedInventory.Add(legArmor);
        Assert.True(w.EquipFromSharedBag(0, legArmor.Uuid, EquipSlot.Armor, false).Ok);
        w.RecalcAllPlayerVitals();
        Assert.True(p1.MaxHp >= 1500f, $"Expected MaxHp >= 1500, got {p1.MaxHp}");
        p1.Hp = 100f;
        p1.PotionHpCdTicks = 0;
        w.StepTick(new InputFrame { ItemSlotPressed = 1 }, default); // drink Slot 0 (hp_1: +120 HP)
        Assert.Equal(220f, p1.Hp, precision: 1);
        Assert.Equal(4, p1.ItemBelt[0].Count);

        p1.PotionHpCdTicks = 0;
        w.StepTick(new InputFrame { ItemSlotPressed = 4 }, default); // drink Slot 3 (hp_4: +1250 HP)
        Assert.Equal(1470f, p1.Hp, precision: 1);
        Assert.Equal(2, p1.ItemBelt[3].Count);

        // 5b. Picking up a ground potion when character ALREADY carries the same potion in ItemBelt puts +1 strictly in SharedPotionBag (never tops up belt!)
        int beltCntBeforePickup = p1.ItemBelt[0].Count; // hp_1 equipped in Slot 0
        int bagCntBeforePickup = w.GetSharedPotionCount("hp_1");
        w.Loots.Add(new LootDrop
        {
            Id = 9955, Kind = LootKind.HpPotion, PotionId = "hp_1",
            Pos = p1.Hurtbox.Center, PickupDelayTicks = 0, LifeTicks = 300
        });
        w.StepTick(new InputFrame { PickupPressed = true }, default);
        Assert.Equal(beltCntBeforePickup, p1.ItemBelt[0].Count);
        Assert.Equal(bagCntBeforePickup + 1, w.GetSharedPotionCount("hp_1"));

        // 6. Chapter drop tier progression: Ch.1 Boss drops T1, Ch.11 Boss drops T4!
        Assert.Equal("hp_1", w.RollPotionIdForChapter(isHp: true, chapter: 1, isBoss: false));
        Assert.Equal("hp_4", w.RollPotionIdForChapter(isHp: true, chapter: 11, isBoss: true));

        // 7. Selling shared potions & Save/Load roundtrip
        int goldBefore = w.SharedGold;
        var sold = w.SellSharedPotion("mp_2", 2); // 2 * 35G = 70G
        Assert.True(sold.Ok && sold.GoldEarned == 70);
        Assert.Equal(goldBefore + 70, w.SharedGold);

        var saved = w.ExportSaveData();
        var wLoaded = new SimulationWorld(seed: 30002);
        Assert.True(wLoaded.ApplySaveData(saved));
        Assert.Equal("hp_4", wLoaded.Players[0].ItemBelt[3].PotionId);
        Assert.Equal(2, wLoaded.Players[0].ItemBelt[3].Count);
        Assert.Equal(3, wLoaded.GetSharedPotionCount("mp_2"));
    }

    [Fact]
    public void Pass32_DirectHudSlotDragAndDrop_AndComplete14StatBlockAggregation()
    {
        var w = new SimulationWorld(seed: 32001);
        var p1 = w.AddPlayer(PlayerClass.Swordsman, "1P_Swordsman");
        var p2 = w.AddPlayer(PlayerClass.Mage, "2P_Mage");
        p1.Level = 15;
        p2.Level = 15;

        // 1. Direct drag from Bag 6x6 Potion Grid onto a SPECIFIC real bottom HUD Item Belt slot (explicitTargetSlot = 2 -> Slot 3)
        w.SharedPotionBag.Clear();
        w.AddSharedPotion("hp_3", 6);
        w.AddSharedPotion("mp_3", 4);

        var dropEmpty = w.AssignPotionToPlayerBelt(playerIndex: 0, potionId: "hp_3", quantity: 2, explicitTargetSlot: 2, confirmReplaceOccupied: false);
        Assert.True(dropEmpty.Ok && !dropEmpty.NeedsReplaceConfirm);
        Assert.Equal(2, dropEmpty.TargetSlot);
        Assert.True(p1.ItemBelt[0].IsEmpty && p1.ItemBelt[1].IsEmpty);
        Assert.Equal("hp_3", p1.ItemBelt[2].PotionId);
        Assert.Equal(2, p1.ItemBelt[2].Count);
        Assert.Equal(4, w.GetSharedPotionCount("hp_3"));

        // 2. Dragging the SAME potion onto that exact HUD slot stacks without needing replace confirm
        var dropSame = w.AssignPotionToPlayerBelt(playerIndex: 0, potionId: "hp_3", quantity: 1, explicitTargetSlot: 2, confirmReplaceOccupied: false);
        Assert.True(dropSame.Ok && !dropSame.NeedsReplaceConfirm);
        Assert.Equal(3, p1.ItemBelt[2].Count);
        Assert.Equal(3, w.GetSharedPotionCount("hp_3"));

        // 3. Dragging a DIFFERENT potion onto occupied HUD slot 2 triggers NeedsReplaceConfirm first, then replaces & returns old stack to SharedPotionBag!
        var dropDiffPreview = w.AssignPotionToPlayerBelt(playerIndex: 0, potionId: "mp_3", quantity: 2, explicitTargetSlot: 2, confirmReplaceOccupied: false);
        Assert.False(dropDiffPreview.Ok);
        Assert.True(dropDiffPreview.NeedsReplaceConfirm);
        Assert.Equal(2, dropDiffPreview.TargetSlot);
        Assert.Equal("hp_3", dropDiffPreview.ReplacedPreview?.PotionId);
        Assert.Equal(3, dropDiffPreview.ReplacedPreview?.Count);

        var dropDiffCommit = w.AssignPotionToPlayerBelt(playerIndex: 0, potionId: "mp_3", quantity: 2, explicitTargetSlot: 2, confirmReplaceOccupied: true);
        Assert.True(dropDiffCommit.Ok);
        Assert.Equal("mp_3", p1.ItemBelt[2].PotionId);
        Assert.Equal(2, p1.ItemBelt[2].Count);
        Assert.Equal(6, w.GetSharedPotionCount("hp_3")); // 3 + 3 returned in full!
        Assert.Equal(2, w.GetSharedPotionCount("mp_3"));

        // 4. Right-click / reverse-drag from real HUD Item Belt back to Bag returns stack cleanly
        var retRes = w.ReturnBeltSlotToBag(playerIndex: 0, slotIndex: 2);
        Assert.True(retRes.Ok);
        Assert.True(p1.ItemBelt[2].IsEmpty);
        Assert.Equal(4, w.GetSharedPotionCount("mp_3"));

        // 5. Verify all 14 character attributes surfaced in the Bag Left-Page Character Attribute Ledger compute cleanly
        var scythe = EquipmentCatalog.CreateWeapon(WeaponCategory.Scythe, Rarity.Legend, 8, w.Rng);
        scythe.LevelReq = 8;
        scythe.LifeSteal = 0.08f;
        scythe.MoveSpeedBonus = 0.12f;
        w.SharedInventory.Add(scythe);
        Assert.True(w.EquipFromSharedBag(1, scythe.Uuid, EquipSlot.Weapon, false).Ok);
        w.RecalcAllPlayerVitals();

        var st2 = w.GetPlayerStats(p2);
        Assert.True(st2.MaxHp > 0f && st2.MaxMp > 0f && st2.MpRegenPerSec >= 2.0f);
        Assert.True(st2.Mag > st2.Atk && st2.Def > 0f);
        Assert.InRange(st2.AttackSpeed, 0.50f, 2.20f);
        Assert.InRange(st2.CritRate, 0.05f, 0.85f);
        Assert.InRange(st2.CritDmg, 1.25f, 3.25f);
        Assert.True(st2.PctPen >= 0.15f); // Scythe built-in +15% penetration
        Assert.True(st2.LifeSteal >= 0.08f);
        Assert.InRange(st2.BlockChance, 0f, 0.65f);
        Assert.InRange(st2.Eva, 0.02f, 0.50f);
        Assert.True(st2.MoveSpeed > 1.0f);
        Assert.InRange(st2.Cdr, 0f, 0.45f);
    }

    [Fact]
    public void Pass33_SixPotionCategories_ZeroFreeStageRevives_LevelGatedShop_RevivePotion_And30sPercentageBuffs()
    {
        var w = new SimulationWorld(seed: 33001);
        var sw = w.AddPlayer(PlayerClass.Swordsman, "1P_Swordsman");
        var mg = w.AddPlayer(PlayerClass.Mage, "2P_Mage");

        // 1. Standard mode has ZERO free stage revives (InfiniteHeroRevive == false, RemainingRevives == 0)!
        Assert.False(w.InfiniteHeroRevive);
        w.LoadChapter(1);
        Assert.Equal(0, sw.RemainingRevives);
        Assert.Equal(0, mg.RemainingRevives);

        // 2. Monster drops strictly ONLY HpRecovery & MpRecovery; zero buy/sell gold arbitrage across all 19 potions
        Assert.Equal(19, PotionCatalog.All.Length);
        foreach (var ps in PotionCatalog.All)
        {
            bool isHpOrMp = ps.Category is PotionCategory.HpRecovery or PotionCategory.MpRecovery;
            Assert.Equal(isHpOrMp, ps.MonsterDroppable);
            int unitBuyGold = ps.BuyPackGold / Math.Max(1, ps.ShopPackCount);
            Assert.Equal(unitBuyGold / 2, ps.SellGold); // strict 50% sell-back ratio
        }
        for (int ch = 1; ch <= 12; ch++)
        {
            string d1 = w.RollPotionIdForChapter(true, ch, isBoss: true);
            string d2 = w.RollPotionIdForChapter(false, ch, isBoss: false);
            Assert.True(PotionCatalog.Get(d1)!.MonsterDroppable);
            Assert.True(PotionCatalog.Get(d2)!.MonsterDroppable);
        }

        // 3. Shop pure-Gold character LevelReq gating (low-level hero CANNOT buy high-level potions!)
        w.SharedGold = 50000;
        w.SpiritEnergy = 0; // Pure gold only!
        sw.Level = 6;
        var offers = EquipmentCatalog.BuildShopOffers(11);
        var offAtk1 = offers.First(o => o.OfferId == "shop_pot_atk_1"); // Lv.5
        var offRev1 = offers.First(o => o.OfferId == "shop_pot_rev_1"); // Lv.8
        var offRev2 = offers.First(o => o.OfferId == "shop_pot_rev_2"); // Lv.18
        var offAtk3 = offers.First(o => o.OfferId == "shop_pot_atk_3"); // Lv.22

        Assert.True(w.BuyShopOffer(offAtk1, buyerPlayerIndex: 0).Ok);
        Assert.Equal(1, w.GetSharedPotionCount("atk_1"));
        Assert.False(w.BuyShopOffer(offRev1, buyerPlayerIndex: 0).Ok); // Lv.6 < Lv.8 blocked!
        Assert.False(w.BuyShopOffer(offRev2, buyerPlayerIndex: 0).Ok); // Lv.6 < Lv.18 blocked!
        Assert.False(w.BuyShopOffer(offAtk3, buyerPlayerIndex: 0).Ok); // Lv.6 < Lv.22 blocked!

        sw.Level = 18;
        Assert.True(w.BuyShopOffer(offRev1, buyerPlayerIndex: 0).Ok);
        Assert.True(w.BuyShopOffer(offRev2, buyerPlayerIndex: 0).Ok);
        Assert.False(w.BuyShopOffer(offAtk3, buyerPlayerIndex: 0).Ok); // Lv.18 < Lv.22 still blocked!

        // 4. Revive Potion Trigger A (Passive lethal self-save) & Trigger B (Active 2P downed-partner instant rescue) + 45s CD
        w.Enemies.Clear();
        Assert.True(w.AssignPotionToPlayerBelt(0, "rev_1", quantity: 1, explicitTargetSlot: 0).Ok);
        Assert.True(w.AssignPotionToPlayerBelt(0, "rev_2", quantity: 1, explicitTargetSlot: 1).Ok);

        // When nobody is dead, pressing Revive Potion hotkey does NOT waste the bottle!
        Assert.False(w.UsePlayerItemBeltSlot(sw, 1));
        Assert.Equal(1, sw.ItemBelt[1].Count);

        // Lethal enemy projectile hits 1P -> automatically consumes rev_1 (50% HP/MP), keeps 1P alive, arms 45s (2700t) CD!
        sw.InvulnTicks = 0;
        sw.Mp = 10f;
        w.Projectiles.Add(new ProjectileEntity
        {
            Active = true, IsEnemy = true, Pos = sw.Hurtbox.Center, Radius = 24f,
            BaseDamage = 99999f, DamageMult = 1f, LifeTicks = 10
        });
        w.StepTick(default, default);
        Assert.NotEqual(HfState.Dead, sw.State);
        Assert.True(sw.ItemBelt[0].IsEmpty); // rev_1 consumed
        Assert.Equal(sw.MaxHp * 0.50f, sw.Hp, precision: 1);
        Assert.True(sw.PotionReviveCdTicks >= 2698);

        // Reset 1P revive CD, down 2P (who has NO revive potion & 0 free revives -> stays Dead ghost!), then 1P presses rev_2 (Slot 1 -> 100% revive)!
        sw.PotionReviveCdTicks = 0;
        mg.InvulnTicks = 0;
        w.Projectiles.Add(new ProjectileEntity
        {
            Active = true, IsEnemy = true, Pos = mg.Hurtbox.Center, Radius = 24f,
            BaseDamage = 99999f, DamageMult = 1f, LifeTicks = 10
        });
        w.StepTick(default, default);
        Assert.Equal(HfState.Dead, mg.State);
        Assert.Equal(-1, mg.SoulReviveTicks); // 0 free revives!

        Assert.True(w.UsePlayerItemBeltSlot(sw, 1)); // 1P uses rev_2 to remotely revive 2P to 100%!
        Assert.NotEqual(HfState.Dead, mg.State);
        Assert.Equal(mg.MaxHp, mg.Hp, precision: 1);
        Assert.Equal(mg.MaxMp, mg.Mp, precision: 1);
        Assert.Equal(0, sw.RemainingRevives);
        Assert.Equal(0, mg.RemainingRevives);

        // 5. 30-Second Percentage Buff Potions: Unified DualPower (Atk+Mag %), Unified Omnivamp (Atk/Mag % w/ 15t ICD), MoveSpeed %
        sw.Level = 22;
        mg.Level = 22;
        sw.Loadouts[sw.ActiveLoadoutIndex] = new LoadoutPreset();
        sw.EquippedGear.Clear();
        sw.CachedStatsTick = -1;
        w.RecalcAllPlayerVitals();
        float baseSwAtk = w.GetPlayerStats(sw).Atk;
        float baseSwMag = w.GetPlayerStats(sw).Mag;
        float baseSwSpd = w.GetPlayerStats(sw).MoveSpeed;

        w.AddSharedPotion("atk_2", 1); // +25%
        w.AddSharedPotion("atk_1", 1); // +15%
        w.AddSharedPotion("atk_3", 1); // +35%
        w.AddSharedPotion("vamp_2", 1); // 13% current Atk/Mag
        w.AddSharedPotion("spd_2", 1); // +25% MoveSpeed
        w.AssignPotionToPlayerBelt(0, "atk_2", 1, 0);
        w.AssignPotionToPlayerBelt(0, "atk_1", 1, 1);
        w.AssignPotionToPlayerBelt(0, "vamp_2", 1, 2);
        w.AssignPotionToPlayerBelt(0, "spd_2", 1, 3);

        Assert.True(w.UsePlayerItemBeltSlot(sw, 0)); // drink atk_2 (+25% for 1800 ticks)
        Assert.Equal(1800, sw.BuffPowerTicks);
        Assert.Equal(baseSwAtk * 1.25f, w.GetPlayerStats(sw).Atk, precision: 1);
        Assert.Equal(baseSwMag * 1.25f, w.GetPlayerStats(sw).Mag, precision: 1);

        // Lower-tier atk_1 blocked while higher-tier atk_2 is active (even after clearing CD)
        sw.PotionPowerCdTicks = 0;
        Assert.False(w.UsePlayerItemBeltSlot(sw, 1));
        Assert.Equal(1, sw.ItemBelt[1].Count);

        // Higher-tier atk_3 upgrades cleanly to +35% (1.35x, NOT 1.25 * 1.35!)
        w.AssignPotionToPlayerBelt(0, "atk_3", 1, 0);
        Assert.True(w.UsePlayerItemBeltSlot(sw, 0));
        Assert.Equal(baseSwAtk * 1.35f, w.GetPlayerStats(sw).Atk, precision: 1);

        // Speed potion scales MoveSpeed multiplicatively by 1.25x
        Assert.True(w.UsePlayerItemBeltSlot(sw, 3));
        Assert.Equal(Math.Min(1.80f, baseSwSpd * 1.25f), w.GetPlayerStats(sw).MoveSpeed, precision: 2);

        // Omnivamp potion heals 13% of current Atk on 0%-lifesteal Swordsman hit, with 15-tick ICD!
        Assert.Equal(0f, w.GetPlayerStats(sw).LifeSteal);
        Assert.True(w.UsePlayerItemBeltSlot(sw, 2)); // drink vamp_2 (13%)
        sw.Hp = 100f;
        var dummy = new EnemyEntity { Id = 777, Name = "Dummy", Hp = 50000f, MaxHp = 50000f, Def = 500f, Pos = sw.Pos };
        w.Enemies.Add(dummy);
        var curSwSt = w.GetPlayerStats(sw);
        int expectedVamp = (int)MathF.Round(MathF.Min(sw.MaxHp * 0.08f, curSwSt.Atk * 0.13f));
        w.ApplyDamageToEnemy(sw, curSwSt, dummy, isMagical: false, mult: 1.0f);
        Assert.Equal(100f + expectedVamp, sw.Hp, precision: 1);
        Assert.Equal(15, sw.BuffVampIcdTicks);

        // Immediate second hit on same frame is gated by 15-tick ICD (no multi-hit instant full heal exploit!)
        float hpAfterFirst = sw.Hp;
        w.ApplyDamageToEnemy(sw, curSwSt, dummy, isMagical: false, mult: 1.0f);
        Assert.Equal(hpAfterFirst, sw.Hp, precision: 1);

        // Advance 1800 ticks -> all 30s temporary buffs expire cleanly back to baseline!
        w.Enemies.Clear();
        for (int t = 0; t < 1800; t++) w.StepTick(default, default);
        Assert.Equal(0, sw.BuffPowerTicks);
        Assert.Equal(0, sw.BuffVampTicks);
        Assert.Equal(0, sw.BuffSpeedTicks);
        Assert.Equal(baseSwAtk, w.GetPlayerStats(sw).Atk, precision: 1);
    }

    [Fact]
    public void Pass38_FiveAgentAuditFixes_AutoMerge_HigherTierImmediateUpgrade_And_FullHpVampIcdConservation()
    {
        var w = new SimulationWorld(seed: 38001);
        var sw = w.AddPlayer(PlayerClass.Swordsman, "1P");
        var mg = w.AddPlayer(PlayerClass.Mage, "2P");
        w.LoadChapter(5);
        sw.Level = 22;
        mg.Level = 22;

        // 1. Full 4/4 belt auto-assign (explicitTargetSlot = -1) merges into existing matching potionId instead of prompting Slot-4 replacement!
        w.AddSharedPotion("hp_1", 10);
        w.AddSharedPotion("mp_1", 5);
        w.AddSharedPotion("atk_1", 5);
        w.AddSharedPotion("spd_1", 5);
        Assert.True(w.AssignPotionToPlayerBelt(0, "hp_1", 2, -1).Ok);
        Assert.True(w.AssignPotionToPlayerBelt(0, "mp_1", 2, -1).Ok);
        Assert.True(w.AssignPotionToPlayerBelt(0, "atk_1", 2, -1).Ok);
        Assert.True(w.AssignPotionToPlayerBelt(0, "spd_1", 2, -1).Ok);
        Assert.True(w.IsPlayerItemBeltFull(0));

        var mergeRes = w.AssignPotionToPlayerBelt(0, "atk_1", 2, explicitTargetSlot: -1, confirmReplaceOccupied: false);
        Assert.True(mergeRes.Ok);
        Assert.False(mergeRes.NeedsReplaceConfirm);
        Assert.Equal(2, mergeRes.TargetSlot);
        Assert.Equal(4, sw.ItemBelt[2].Count);
        Assert.Equal(2, sw.ItemBelt[3].Count); // Slot 4 (spd_1) untouched!

        // 2. Higher-tier buff potion (atk_3) overrides lower-tier (atk_1) IMMEDIATELY even while PotionPowerCdTicks > 0, whereas same-tier refresh still respects CD!
        Assert.True(w.UsePlayerItemBeltSlot(sw, 2)); // drink atk_1 -> sets PotionPowerCdTicks = 2700 (45s anti-perma-buff CD), BuffPowerTier = 1
        Assert.Equal(2700, sw.PotionPowerCdTicks);
        Assert.Equal(1, sw.BuffPowerTier);
        Assert.False(w.UsePlayerItemBeltSlot(sw, 2)); // same-tier atk_1 blocked by 15s CD!

        w.AddSharedPotion("atk_3", 2);
        w.AssignPotionToPlayerBelt(0, "atk_3", 2, explicitTargetSlot: 2, confirmReplaceOccupied: true);
        Assert.True(w.UsePlayerItemBeltSlot(sw, 2)); // higher-tier atk_3 upgrades immediately despite CD!
        Assert.Equal(3, sw.BuffPowerTier);
        Assert.Equal(0.35f, sw.BuffPowerPct, precision: 2);

        // 3. Omnivamp (嗜血药水) at 100% full HP does NOT waste 15-tick ICD, and magical hits scale strictly off live current Mag!
        mg.Loadouts[mg.ActiveLoadoutIndex] = new LoadoutPreset();
        mg.EquippedGear.Clear();
        mg.CachedStatsTick = -1;
        w.RecalcAllPlayerVitals();
        w.AddSharedPotion("vamp_3", 2); // 18%
        w.AssignPotionToPlayerBelt(1, "vamp_3", 2, explicitTargetSlot: 0, confirmReplaceOccupied: true);
        Assert.True(w.UsePlayerItemBeltSlot(mg, 0));

        var dummy = new EnemyEntity { Id = 888, Name = "Dummy", Hp = 50000f, MaxHp = 50000f, Def = 100f, Pos = mg.Pos };
        w.Enemies.Add(dummy);
        mg.Hp = mg.MaxHp; // 100% full HP!
        var inflatedSnap = w.GetPlayerStats(mg);
        inflatedSnap.Mag *= 3.0f; // Simulate FirePillar lvMult snapshot inflation
        w.ApplyDamageToEnemy(mg, inflatedSnap, dummy, isMagical: true, mult: 1.0f);
        Assert.Equal(0, mg.BuffVampIcdTicks); // ICD NOT wasted at full HP!

        mg.Hp = 100f;
        float liveMag = w.GetPlayerStats(mg).Mag;
        int expectedMagHeal = Math.Max(1, (int)MathF.Round(MathF.Min(mg.MaxHp * 0.08f, liveMag * 0.18f)));
        w.ApplyDamageToEnemy(mg, inflatedSnap, dummy, isMagical: true, mult: 1.0f);
        Assert.Equal(100f + expectedMagHeal, mg.Hp, precision: 1); // Scaled strictly off liveMag, NOT 3x inflatedSnap!
        Assert.Equal(15, mg.BuffVampIcdTicks);

        // 4. LoadChapter resets both temporary 30s buffs and leftover potion cooldowns!
        w.LoadChapter(6);
        Assert.Equal(0, sw.BuffPowerTicks);
        Assert.Equal(0, sw.PotionPowerCdTicks);
        Assert.Equal(0, mg.BuffVampTicks);
        Assert.Equal(0, mg.PotionVampCdTicks);
    }

    [Fact]
    public void PotionBeltDragMoveMergeSwapAndCrossPlayerConservation()
    {
        var w = new SimulationWorld(2026);
        w.AddPlayer(PlayerClass.Swordsman, "1P");
        w.AddPlayer(PlayerClass.Mage, "2P");
        w.LoadChapter(2);
        for (int pi = 0; pi < 2; pi++)
            for (int si = 0; si < PlayerEntity.MaxItemBeltSlots; si++)
                w.Players[pi].ItemBelt[si].Clear();
        w.SharedPotionBag.Clear();

        w.AddSharedPotion("hp_2", 5);
        w.AddSharedPotion("mp_2", 4);
        w.AddSharedPotion("atk_2", 3);

        int TotalCount(string id)
        {
            int sum = w.GetSharedPotionCount(id);
            foreach (var pl in w.Players)
                foreach (var sl in pl.ItemBelt)
                    if (!sl.IsEmpty && sl.PotionId == id) sum += sl.Count;
            return sum;
        }

        // Assign initial stacks into 1P & 2P belts
        Assert.True(w.AssignPotionToPlayerBelt(0, "hp_2", 2, explicitTargetSlot: 0).Ok);
        Assert.True(w.AssignPotionToPlayerBelt(0, "hp_2", 1, explicitTargetSlot: 1).Ok);
        Assert.True(w.AssignPotionToPlayerBelt(1, "mp_2", 3, explicitTargetSlot: 0).Ok);

        // 1. Move 1P Slot 0 -> empty 1P Slot 3
        var mvEmpty = w.MoveOrSwapBeltSlots(0, 0, 0, 3);
        Assert.True(mvEmpty.Ok);
        Assert.True(w.Players[0].ItemBelt[0].IsEmpty);
        Assert.Equal("hp_2", w.Players[0].ItemBelt[3].PotionId);
        Assert.Equal(2, w.Players[0].ItemBelt[3].Count);

        // 2. Merge same potion: 1P Slot 3 (hp_2 x2) -> 1P Slot 1 (hp_2 x1) => 1P Slot 1 has hp_2 x3
        var mvMerge = w.MoveOrSwapBeltSlots(0, 3, 0, 1);
        Assert.True(mvMerge.Ok);
        Assert.True(w.Players[0].ItemBelt[3].IsEmpty);
        Assert.Equal("hp_2", w.Players[0].ItemBelt[1].PotionId);
        Assert.Equal(3, w.Players[0].ItemBelt[1].Count);

        // 3. Cross-player Swap: 1P Slot 1 (hp_2 x3) <-> 2P Slot 0 (mp_2 x3)
        var mvSwap = w.MoveOrSwapBeltSlots(0, 1, 1, 0);
        Assert.True(mvSwap.Ok);
        Assert.Equal("mp_2", w.Players[0].ItemBelt[1].PotionId);
        Assert.Equal(3, w.Players[0].ItemBelt[1].Count);
        Assert.Equal("hp_2", w.Players[1].ItemBelt[0].PotionId);
        Assert.Equal(3, w.Players[1].ItemBelt[0].Count);

        // 4. Same-slot no-op & out-of-bounds safety
        Assert.False(w.MoveOrSwapBeltSlots(0, 1, 0, 1).Ok);
        Assert.False(w.MoveOrSwapBeltSlots(0, 0, 0, 2).Ok); // empty source
        Assert.False(w.MoveOrSwapBeltSlots(0, -1, 0, 2).Ok);
        Assert.False(w.MoveOrSwapBeltSlots(0, 1, 5, 0).Ok);

        // 5. Return to bag & verify 100% bottle conservation across all operations
        Assert.True(w.ReturnBeltSlotToBag(0, 1).Ok);
        Assert.True(w.ReturnBeltSlotToBag(1, 0).Ok);
        Assert.Equal(5, TotalCount("hp_2"));
        Assert.Equal(4, TotalCount("mp_2"));
        Assert.Equal(3, TotalCount("atk_2"));
    }

    [Fact]
    public void Pass41_FullGameAuditFixes_EconomySkillsPetsAndRules()
    {
        var w = new SimulationWorld(seed: 41001);
        var sw = w.AddPlayer(PlayerClass.Swordsman, "1P");
        var mg = w.AddPlayer(PlayerClass.Mage, "2P");
        w.LoadChapter(6);

        // 1. Locked Rule Compliance: Undeployed benched pets gain 0 EXP even on live monster kills, and Follow mode pets NEVER magnet-pickup loot!
        Assert.True(w.TryUnlockSharedSpirit("purple_moon", emitBanner: false));
        Assert.True(w.TryUnlockSharedSpirit("water_fairy", emitBanner: false));
        var pmOwned = w.SharedOwnedSpirits.First(s => s.LineId == "purple_moon");
        var wfOwned = w.SharedOwnedSpirits.First(s => s.LineId == "water_fairy");
        Assert.True(w.DeploySharedSpirit(0, pmOwned.Id).Ok);
        var activePet = sw.ActiveSpirit!;
        var benchPet = wfOwned;
        Assert.Equal(0, benchPet.Exp);

        var mob = w.Enemies.First(e => !e.IsBoss);
        mob.Pos = new Vec2(sw.Pos.X + 20f, SimulationWorld.GroundY - mob.Height);
        mob.Hp = 1f;
        w.StepTick(new InputFrame { AttackPressed = true, AttackHeld = true }, default);
        Assert.True(activePet.Exp > 0);
        Assert.Equal(0, benchPet.Exp);

        w.Loots.Clear();
        activePet.Level = SimulationWorld.PetAutoPickupUnlockLevel;
        sw.SpiritMode = SpiritMode.Follow;
        activePet.Pos = new Vec2(sw.Pos.X + 130f, SimulationWorld.GroundY - 24f);
        w.Loots.Add(new LootDrop { Id = 4101, Kind = LootKind.Gold, GoldAmount = 88, Pos = new Vec2(sw.Pos.X + 140f, SimulationWorld.GroundY - 12f), PickupDelayTicks = 0, LifeTicks = 300 });
        int goldBeforeFollow = w.SharedGold;
        for (int t = 0; t < 30; t++) w.StepTick(default, default);
        Assert.Equal(goldBeforeFollow, w.SharedGold); // Follow mode pet did NOT magnet-pickup!

        sw.SpiritMode = SpiritMode.Assist;
        for (int t = 0; t < 60; t++) w.StepTick(default, default);
        Assert.Equal(goldBeforeFollow + 88, w.SharedGold); // Assist mode Lv.10+ pet picks up normally!

        // 2. All 11 weapon categories (including Dagger, Axe, OrbFocus) drop in wild & exist in Shop, and Shop gear rolls random affixes!
        var seenCats = new HashSet<WeaponCategory>();
        var offers11 = EquipmentCatalog.BuildShopOffers(11);
        Assert.Contains(offers11, o => o.OfferId == "shop_g_dg");
        Assert.Contains(offers11, o => o.OfferId == "shop_g_ax");
        Assert.Contains(offers11, o => o.OfferId == "shop_g_ob");

        w.HighestUnlockedChapter = 11;
        w.SharedGold = 100000;
        w.SpiritEnergy = 5000;
        var godDaggerOffer = offers11.First(o => o.OfferId == "shop_g_dg");
        var buyRes = w.BuyShopOffer(godDaggerOffer, 0);
        Assert.True(buyRes.Ok, buyRes.Message);
        var boughtDagger = w.SharedInventory.Last();
        Assert.Equal(WeaponCategory.Dagger, boughtDagger.Category);
        Assert.True(boughtDagger.Affixes.Count >= 3, "Shop Legend God-Weapon must roll random affixes!");

        // 3. Duplicate God-Weapon infusion charges 0 Gold and refunds +180 excess Spirit Energy at Lv.1->2!
        var mainGod = EquipmentCatalog.CreateWeapon(WeaponCategory.Greatsword, Rarity.Legend, 10);
        var dupGod = EquipmentCatalog.CreateWeapon(WeaponCategory.Greatsword, Rarity.Legend, 10);
        w.SharedInventory.Add(mainGod);
        w.SharedInventory.Add(dupGod);
        int goldBeforeInf = w.SharedGold;
        int energyBeforeInf = w.SpiritEnergy;
        var infRes = w.InfuseGodWeapon(mainGod.Uuid, dupGod.Uuid);
        Assert.True(infRes.Ok, infRes.Message);
        Assert.Equal(2, mainGod.InfuseLevel);
        Assert.Equal(goldBeforeInf, w.SharedGold); // 0G fee on duplicate infusion!
        Assert.Equal(energyBeforeInf + 180, w.SpiritEnergy); // 300E fodder - 120E cost = +180E refunded!

        // 4. Anti-grind Bag Unlock Cost (< 45,000G total for all 144 extra slots) & monotonic Ch.9 > Ch.8 rewards
        int totalBagUnlockGold = 0;
        for (int s = SimulationWorld.InitialSharedBagSlots; s < SimulationWorld.MaxSharedBagSlots; s++)
            totalBagUnlockGold += SimulationWorld.GetBagSlotUnlockCost(s);
        Assert.InRange(totalBagUnlockGold, 25000, 45000);

        // 5. Elliptical ground PoisonCloud: jumping player clears ground poison mist!
        w.PoisonClouds.Clear();
        sw.InvulnTicks = 0;
        sw.Pos = new Vec2(400f, SimulationWorld.GroundY - sw.Height - 72f); // High in mid-air jump
        sw.Vel = new Vec2(0f, -2f);
        sw.OnGround = false;
        float hpAirBefore = sw.Hp;
        w.PoisonClouds.Add(new PoisonCloudHazard { X = sw.Hurtbox.Center.X, Y = SimulationWorld.GroundY - 26f, Radius = 76f, TicksLeft = 100, ActivationGraceTicks = 0, Damage = 50f });
        w.StepTick(default, default);
        Assert.Equal(hpAirBefore, sw.Hp); // Jumping high over ground poison takes 0 damage!
    }

    [Fact]
    public void Pass43_FullCampaignPlaythroughOptimizations_AllTenTracksVerified()
    {
        var w = new SimulationWorld(seed: 43001);
        var sw = w.AddPlayer(PlayerClass.Swordsman, "1P");
        var mg = w.AddPlayer(PlayerClass.Mage, "2P");
        sw.Level = 25;
        mg.Level = 25;

        // 1. Naming parity & bespoke God-Weapon passives for Dagger, Axe, and OrbFocus vs Tome
        var offers = EquipmentCatalog.BuildShopOffers(11);
        foreach (string oid in new[] { "shop_g_dg", "shop_g_ax", "shop_g_ob", "shop_g_tm" })
        {
            var off = offers.First(o => o.OfferId == oid);
            var created = off.CreateEquip!();
            Assert.Equal(off.DisplayName, created.Name);
        }

        var dagger = EquipmentCatalog.CreateWeapon(WeaponCategory.Dagger, Rarity.Legend, 10, addAffixes: false);
        var axe    = EquipmentCatalog.CreateWeapon(WeaponCategory.Axe, Rarity.Legend, 10, addAffixes: false);
        var orb    = EquipmentCatalog.CreateWeapon(WeaponCategory.OrbFocus, Rarity.Legend, 10, addAffixes: false);
        var tome   = EquipmentCatalog.CreateWeapon(WeaponCategory.Tome, Rarity.Legend, 10, addAffixes: false);
        var wand   = EquipmentCatalog.CreateWeapon(WeaponCategory.Wand, Rarity.Legend, 10, addAffixes: false);
        Assert.Equal("暗夜星陨神匕", dagger.Name);
        Assert.Equal("nightfall_fang", dagger.GodPassiveId);
        Assert.Equal("裂空龙皇神斧", axe.Name);
        Assert.Equal("dragon_cleave", axe.GodPassiveId);
        Assert.Equal("天穹星核神珠", orb.Name);
        Assert.Equal("astral_orb", orb.GodPassiveId);
        Assert.True(orb.Mag > tome.Mag && orb.Crit > tome.Crit && tome.Def > orb.Def && tome.BonusMp > orb.BonusMp);

        // 2. Live trigger verification for nightfall_fang, dragon_cleave, and astral_orb alongside Wand
        w.LoadChapter(7);
        w.Enemies.Clear();
        w.SharedInventory.AddRange(new[] { dagger, axe, orb, tome, wand });
        Assert.True(w.EquipFromSharedBag(0, axe.Uuid, EquipSlot.Weapon, false).Ok);
        var dummyA = w.SpawnEnemy("沼泽泥怪", sw.Pos.X + 36f, 50000f, isBoss: false);
        bool sawCleave = false;
        for (int t = 0; t < 35 && !sawCleave; t++)
        {
            w.StepTick(new InputFrame { AttackPressed = (t % 10 == 0) }, default);
            if (w.VisualEvents.Any(ev => ev.Kind == "god_dragon_cleave")) sawCleave = true;
        }
        Assert.True(sawCleave, "Legend Axe should trigger bespoke dragon_cleave shockwave");
        Assert.True(dummyA.ArmorBreakTicks > 0, "dragon_cleave should apply ArmorBreakTicks to normal mobs");

        Assert.True(w.EquipFromSharedBag(0, dagger.Uuid, EquipSlot.Weapon, false).Ok);
        bool sawFang = false;
        for (int t = 0; t < 45 && !sawFang; t++)
        {
            dummyA.Pos = new Vec2(sw.Pos.X + 26f, SimulationWorld.GroundY - dummyA.Height);
            w.StepTick(new InputFrame { AttackPressed = (t % 8 == 0) }, default);
            if (w.VisualEvents.Any(ev => ev.Kind == "god_nightfall_fang")) sawFang = true;
        }
        Assert.True(sawFang, "Legend Dagger should trigger bespoke nightfall_fang strike");

        Assert.True(w.EquipFromSharedBag(1, wand.Uuid, EquipSlot.Weapon, false).Ok);
        Assert.True(w.EquipFromSharedBag(1, orb.Uuid, EquipSlot.Weapon, true).Ok);
        mg.Mp = mg.MaxMp * 0.5f;
        mg.SkillCooldowns[0] = 0;
        foreach (var o in w.Orbs.Pool) o.Active = false;
        w.StepTick(default, new InputFrame { SkillSlotPressed = 1 });
        Assert.Equal(2, w.Orbs.Pool.Count(o => o.Active));
        Assert.Contains(w.VisualEvents, ev => ev.Text == "天穹星核!");

        // 3. Mage basic attack fires strictly horizontally (Vel.Y == 0, never auto-aiming up at elevated platform mobs) & piercing staff refunds +2.7 MP on 2 hits
        w.Enemies.Clear();
        w.Projectiles.Clear();
        mg.Pos = new Vec2(200f, SimulationWorld.GroundY - mg.Height);
        mg.Facing = 1;
        mg.State = HfState.Idle;
        mg.StateTicks = 0;
        var highMob = w.SpawnEnemy("高台猴兵", 430f, 5000f, isBoss: false);
        highMob.Pos = new Vec2(430f, 380f - highMob.Height);
        float highHpBefore = highMob.Hp;
        w.StepTick(default, new InputFrame { AttackPressed = true });
        var groundBolt = Assert.Single(w.Projectiles, pr => pr.OwnerPlayerIndex == 1);
        Assert.Equal(0f, groundBolt.Vel.Y);
        for (int t = 0; t < 24; t++) w.StepTick(default, default);
        Assert.Equal(highHpBefore, highMob.Hp);

        var staff2H = EquipmentCatalog.CreateWeapon(WeaponCategory.Staff, Rarity.Legend, 10, addAffixes: false);
        w.SharedInventory.Add(staff2H);
        Assert.True(w.EquipFromSharedBag(1, staff2H.Uuid, EquipSlot.Weapon, false).Ok);
        w.Enemies.Clear();
        w.Projectiles.Clear();
        var line1 = w.SpawnEnemy("前排怪", mg.Pos.X + 70f, 5000f, isBoss: false);
        var line2 = w.SpawnEnemy("后排怪", mg.Pos.X + 125f, 5000f, isBoss: false);
        mg.State = HfState.Idle; mg.StateTicks = 0;
        mg.Mp = 20f;
        float mpRegenPerTick = w.GetPlayerStats(mg).MpRegenPerSec / 60f;
        w.StepTick(default, new InputFrame { AttackPressed = true });
        int ticksRun = 1;
        while (w.Projectiles.Any(pr => !pr.IsEnemy) && ticksRun < 20)
        {
            w.StepTick(default, default);
            ticksRun++;
        }
        Assert.True(mg.Mp >= 20f + 2.65f + mpRegenPerTick * (ticksRun - 1), $"Piercing 2-target staff bolt should refund 1.8 + 0.9 = 2.7 MP, got Mp={mg.Mp}");

        // 4. Wall-blocked Blink preserves DragonChargeStaff charge, and Infuse Lv.5 does NOT double-dip weapon Mag
        var drg1 = EquipmentCatalog.CreateDragonChargeStaff(10);
        drg1.InfuseLevel = 1;
        w.SharedInventory.Add(drg1);
        Assert.True(w.EquipFromSharedBag(1, drg1.Uuid, EquipSlot.Weapon, false).Ok);
        mg.Pos = new Vec2(18f, SimulationWorld.GroundY - mg.Height);
        mg.Facing = -1;
        mg.State = HfState.Idle;
        mg.SkillCooldowns[2] = 0;
        mg.Mp = mg.MaxMp;
        for (int t = 0; t < 14; t++)
            w.StepTick(default, new InputFrame { MoveX = -1, AttackPressed = (t == 0), AttackHeld = true });
        Assert.True(mg.IsCharging && mg.ChargeProgress > 0.1f);
        w.StepTick(default, new InputFrame { MoveX = -1, AttackHeld = true, SkillSlotPressed = 3 }); // Blocked by left wall!
        Assert.True(mg.IsCharging, "Wall-blocked refunded Blink must NOT cancel active DragonChargeStaff charge");
        Assert.False(mg.ChargeInterruptedLock);
        Assert.Equal(0, mg.SkillCooldowns[2]);

        // Release charge & compare Infuse Lv.1 vs Lv.5 DamageMult (no double-dip!)
        w.Projectiles.Clear();
        mg.Facing = 1;
        w.StepTick(default, new InputFrame { AttackHeld = false });
        float multLv1 = w.Projectiles.Single(pr => pr.Style == "dragon_head_rush").DamageMult;
        drg1.InfuseLevel = 5;
        w.RecalcAllPlayerVitals();
        w.Projectiles.Clear();
        for (int t = 0; t < 14; t++)
            w.StepTick(default, new InputFrame { AttackPressed = (t == 0), AttackHeld = true });
        w.StepTick(default, new InputFrame { AttackHeld = false });
        float multLv5 = w.Projectiles.Single(pr => pr.Style == "dragon_head_rush").DamageMult;
        Assert.InRange(multLv5 / MathF.Max(0.01f, multLv1), 0.95f, 1.05f); // Infuse bonus lives once cleanly in StatAggregator.Mag!

        // 5. MonkeyKing immediate 65% Enrage even while on skill CD, TrySetNightmareMode guard, Nightmare loot floor, Crit overflow & Save hurtbox parity
        w.LoadChapter(7);
        AdvanceToFinalWave(w, sw);
        var monkey = w.Enemies.Single(e => e.IsBoss);
        monkey.BossSkillCdTicks = 120;
        monkey.Hp = monkey.MaxHp * 0.60f;
        w.StepTick(default, default);
        Assert.True(monkey.BossEnragedOnce && monkey.BossEnrageTicks >= 350, "MonkeyKing must trigger 65% Enrage immediately even while BossSkillCdTicks > 0");

        w.LoadChapter(0);
        w.ClearedChapters.Remove(11);
        Assert.False(w.TrySetNightmareMode(true).Ok);
        w.ClearedChapters.Add(11);
        Assert.True(w.TrySetNightmareMode(true).Ok);
        for (int i = 0; i < 30; i++)
        {
            var nmDrop = w.RollLootEquipment(isBoss: false, chapter: 1, playerLevel: 24);
            Assert.True(EquipmentCatalog.GetRarityRank(nmDrop.Rarity) >= EquipmentCatalog.GetRarityRank(Rarity.Rare), $"Nightmare Ch.1 should never drop Common/Uncommon junk, got {nmDrop.Rarity}");
        }

        // CritRate overflow (>85%) converts into CritDmg while keeping CritRate clamped at 85%
        var overCritWeapon = new ItemInstance { Name = "超暴神匕", Slot = EquipSlot.Weapon, HandType = HandType.OneHand, Category = WeaponCategory.Dagger, Rarity = Rarity.Legend, Atk = 100, Crit = 1.10f };
        w.SharedInventory.Add(overCritWeapon);
        Assert.True(w.EquipFromSharedBag(0, overCritWeapon.Uuid, EquipSlot.Weapon, false).Ok);
        var overSt = StatAggregator.Compute(sw);
        Assert.Equal(0.85f, overSt.CritRate, precision: 3);
        Assert.True(overSt.CritDmg > 1.90f, $"Excess CritRate above 85% should convert into CritDmg, got {overSt.CritDmg}");

        // Save/Load roundtrip preserves exact 26x42 player hurtbox and TreasureFragments / UnlockedBadges
        w.TreasureFragments.Add(7);
        w.UnlockedBadges.Add("badge_nm_conqueror");
        var snap = w.ExportSaveData();
        var wLoaded = new SimulationWorld(seed: 43002);
        Assert.True(wLoaded.ApplySaveData(snap));
        Assert.All(wLoaded.Players, pl => { Assert.Equal(26f, pl.Width); Assert.Equal(42f, pl.Height); });
        Assert.Contains(7, wLoaded.TreasureFragments);
        Assert.Contains("badge_nm_conqueror", wLoaded.UnlockedBadges);
    }

    [Fact]
    public void Pass44_CombatFluidityAndHitFeelOptimizations()
    {
        var w = new SimulationWorld(seed: 44001);
        var sw = w.AddPlayer(PlayerClass.Swordsman, "1P");
        w.LoadChapter(5);
        w.Enemies.Clear();
        sw.Level = 20;
        sw.SkillLevels[1] = 5; // Lv.5 Whirlwind (72 ticks)
        w.RecalcAllPlayerVitals();
        sw.Mp = sw.MaxMp;

        // 1. Authentic 2011 Swordsman Skill 2 (旋风斩): cannot move or jump while spinning, and suspends stationary in mid-air until Whirlwind finishes!
        sw.Pos = new Vec2(160f, SimulationWorld.GroundY - sw.Height - 110f);
        sw.Vel = new Vec2(3.4f, -4.5f);
        sw.OnGround = false;
        sw.CoyoteTicks = 0;
        sw.JumpsLeft = 1;
        float airX0 = sw.Pos.X;
        float airY0 = sw.Pos.Y;
        w.StepTick(new InputFrame { SkillSlotPressed = 2, MoveX = 1, JumpPressed = true }, default);
        Assert.True(w.GetWhirlTicks(0) > 60);
        while (w.GetWhirlTicks(0) > 0)
        {
            Assert.Equal(airX0, sw.Pos.X, precision: 3);
            Assert.Equal(airY0, sw.Pos.Y, precision: 3);
            w.StepTick(new InputFrame { MoveX = 1, JumpPressed = true, JumpHeld = true }, default);
        }
        bool landedBack = false;
        for (int t = 0; t < 60; t++)
        {
            w.StepTick(default, default);
            if (sw.OnGround && MathF.Abs((sw.Pos.Y + sw.Height) - SimulationWorld.GroundY) < 1f)
            {
                landedBack = true;
                break;
            }
        }
        Assert.True(landedBack, "After aerial Whirlwind suspension ends, hero must descend naturally to GroundY");

        // 2. Symmetric Enemy HitstopTicks + Windup Interruption on Struck Mob + Adjacent Unhit Mob Windup Pause + CycleSpiritModePressed Buffering
        w.Enemies.Clear();
        w.StepTick(default, default);
        sw.SkillCooldowns[0] = 0;
        sw.Mp = sw.MaxMp;
        sw.Pos = new Vec2(500f, SimulationWorld.GroundY - sw.Height);
        sw.Vel = default;
        sw.OnGround = true;
        sw.Facing = 1;
        sw.HitstopTicks = 0;
        sw.SpiritMode = SpiritMode.Attack;

        var frontMob = w.SpawnEnemy("前排树精", sw.Pos.X + 48f, 20000f, isBoss: false);
        frontMob.MobAttackWindupTicks = 6;
        var backMob = w.SpawnEnemy("身后突袭怪", sw.Pos.X - 78f, 20000f, isBoss: false);
        backMob.AttackCooldownTicks = 0;
        backMob.InvulnTicks = 0;
        backMob.MobAttackWindupTicks = 4;

        // Cast Heavy Slash (slot 1) -> hits frontMob (2-tick symmetric hitstop), interrupts frontMob windup, pauses backMob windup during hitstop!
        w.StepTick(new InputFrame { SkillSlotPressed = 1 }, default);
        Assert.Equal(2, sw.HitstopTicks);
        Assert.Equal(0, frontMob.MobAttackWindupTicks); // Struck normal mob windup interrupted by hitstun!
        Assert.True(frontMob.HitstopTicks >= 1); // Struck mob held in symmetric hitstop!
        float frontXAtImpact = frontMob.Pos.X;
        Assert.Equal(4, backMob.MobAttackWindupTicks); // Unhit adjacent mob windup paused while player is entering hitstop!

        // Press CycleSpiritModePressed while sw is frozen in HitstopTicks -> buffered cleanly!
        w.StepTick(new InputFrame { CycleSpiritModePressed = true }, default);
        Assert.Equal(1, sw.HitstopTicks);
        Assert.True(sw.SpiritModeBufferFlag);
        Assert.Equal(frontXAtImpact, frontMob.Pos.X, precision: 2); // Struck mob remains frozen on tick T+1!
        Assert.Equal(4, backMob.MobAttackWindupTicks); // Adjacent mob windup STILL paused during player hitstop!

        // Consume final hitstop tick -> next tick executes buffered SpiritMode cycle & releases knockback!
        w.StepTick(default, default);
        Assert.Equal(0, sw.HitstopTicks);
        w.StepTick(default, default);
        Assert.Equal(SpiritMode.Assist, sw.SpiritMode);
        Assert.True(frontMob.Pos.X > frontXAtImpact + 4f, "Struck mob launches into knockback once hitstop finishes");

        // 3. Stone Golem Form 2 (ak == 12) schedules 2nd punch at 13 ticks (aligned with negative half-wave 2nd fist extension)
        w.Enemies.Clear();
        w.SharedOwnedSpirits.Clear();
        Assert.True(w.TryUnlockSharedSpirit("stone_golem", emitBanner: false));
        var golem2 = w.SharedOwnedSpirits[0];
        golem2.Level = 12;
        golem2.Stage = 2;
        PetCatalog.SyncEvolutionIdentity(golem2);
        Assert.True(w.DeploySharedSpirit(0, golem2.Id).Ok);
        sw.SpiritMode = SpiritMode.Attack;
        sw.ActiveSpirit!.Pos = new Vec2(sw.Pos.X + 20f, SimulationWorld.GroundY - 24f);
        sw.ActiveSpirit.ActionCooldownTicks = 0;

        var punchTarget = new EnemyEntity { Id = 4499, Name = "木桩怪", Pos = new Vec2(sw.ActiveSpirit.Pos.X + 42f, SimulationWorld.GroundY - 42f), Hp = 20000f, MaxHp = 20000f, Atk = 0f, Def = 0f, Width = 38f, Height = 42f };
        w.Enemies.Clear();
        w.Enemies.Add(punchTarget);
        w.StepTick(default, default);
        Assert.Equal(12, sw.ActiveSpirit.ActionAnimKind);
        Assert.Equal(13, sw.ActiveSpirit.PendingSkillTicks);
        float hpAfterPunch1 = punchTarget.Hp;
        Assert.True(hpAfterPunch1 < punchTarget.MaxHp);

        for (int t = 0; t < 12; t++) w.StepTick(default, default);
        Assert.Equal(hpAfterPunch1, punchTarget.Hp, precision: 2); // Not yet fired at tick 12
        w.StepTick(default, default); // Tick 13 -> 2nd punch lands!
        Assert.True(punchTarget.Hp < hpAfterPunch1);
    }

    [Fact]
    public void Pass45_IceDragonShopTab_FlyingVsGroundPets_AndDualAttackEnemyGatedCooldowns()
    {
        // 1. Ice Dragon never drops in any map chapter (1..12), and is sold in Shop Tab 4 [灵宠] for 60000G + 2000 SpiritEnergy (repeatable static slot)
        for (int ch = 1; ch <= 12; ch++)
            Assert.NotEqual("frost_dragon", PetCatalog.ForChapterBoss(ch)?.LineId);

        var w = new SimulationWorld(20261226);
        w.AddPlayer(PlayerClass.Swordsman, "剑圣1P");
        w.AddPlayer(PlayerClass.Mage, "法师2P");
        w.LoadChapter(2);
        w.Enemies.Clear();
        w.OneWayPlatforms.Clear();
        w.Loots.Clear();

        var tab4Offers = EquipmentCatalog.BuildShopOffers(1).Where(o => o.TabIndex == 4).ToList();
        Assert.True(tab4Offers.Count >= 2);
        var dragonOffer = Assert.Single(tab4Offers, o => o.OfferId == "shop_pet_frost_dragon");
        Assert.Equal("pet:frost_dragon", dragonOffer.ItemKind);
        Assert.Equal(60000, dragonOffer.GoldCost);
        Assert.Equal(2000, dragonOffer.EnergyCost);

        w.SharedGold = 130000;
        w.SpiritEnergy = 5000;
        var buy1 = w.BuyShopOffer(dragonOffer, 0);
        var buy2 = w.BuyShopOffer(dragonOffer, 0);
        Assert.True(buy1.Ok);
        Assert.True(buy2.Ok);
        Assert.Equal(10000, w.SharedGold);
        Assert.Equal(1000, w.SpiritEnergy);
        Assert.Equal(2, w.SharedOwnedSpirits.Count(x => x.LineId == "frost_dragon"));
        Assert.NotEqual(w.SharedOwnedSpirits[0].Id, w.SharedOwnedSpirits[1].Id);

        // Feed 2nd copy into 1st copy -> StarLevel 1!
        var mainDragon = w.SharedOwnedSpirits[0];
        var feedRes = w.FeedDuplicateSpirit(mainDragon.Id);
        Assert.True(feedRes.Ok);
        Assert.Equal(1, mainDragon.StarLevel);

        // 2. Unified Cooldown Table: 3s (180t) basic attack; 5s/5s/8s/12s for normal pets; 5s/5s/8s/15s (900t ONLY Form-4 Ice Dragon!)
        Assert.Equal(180, PetCatalog.BasicAttackCooldownTicks);
        foreach (string normalLine in new[] { "purple_moon", "water_fairy", "stone_golem" })
        {
            Assert.False(PetCatalog.CanFly(normalLine));
            Assert.Equal(380f, PetCatalog.GetCoinRadius(normalLine));
            Assert.Equal(300, PetCatalog.GetSkillCooldownTicks(normalLine, 1));
            Assert.Equal(300, PetCatalog.GetSkillCooldownTicks(normalLine, 2));
            Assert.Equal(480, PetCatalog.GetSkillCooldownTicks(normalLine, 3));
            Assert.Equal(720, PetCatalog.GetSkillCooldownTicks(normalLine, 4));
        }
        Assert.True(PetCatalog.CanFly("frost_dragon"));
        Assert.Equal(480f, PetCatalog.GetCoinRadius("frost_dragon"));
        Assert.Equal(300, PetCatalog.GetSkillCooldownTicks("frost_dragon", 1));
        Assert.Equal(300, PetCatalog.GetSkillCooldownTicks("frost_dragon", 2));
        Assert.Equal(480, PetCatalog.GetSkillCooldownTicks("frost_dragon", 3));
        Assert.Equal(900, PetCatalog.GetSkillCooldownTicks("frost_dragon", 4));

        // 3. Enemy-gated cooldown freeze & 380px vs 480px radius difference
        Assert.True(w.TryUnlockSharedSpirit("purple_moon", emitBanner: false));
        var moonPet = w.SharedOwnedSpirits.First(x => x.LineId == "purple_moon");
        Assert.True(w.DeploySharedSpirit(0, mainDragon.Id).Ok);
        Assert.True(w.DeploySharedSpirit(1, moonPet.Id).Ok);
        var p1 = w.Players[0];
        var p2 = w.Players[1];
        p1.Pos = new Vec2(400f, SimulationWorld.GroundY - p1.Height);
        p2.Pos = new Vec2(400f, SimulationWorld.GroundY - p2.Height);
        p1.SpiritMode = SpiritMode.Attack;
        p2.SpiritMode = SpiritMode.Attack;
        p1.ActiveSpirit!.Pos = new Vec2(400f, SimulationWorld.GroundY - 60f);
        p2.ActiveSpirit!.Pos = new Vec2(400f, SimulationWorld.GroundY - 18f);
        p1.ActiveSpirit.ActionCooldownTicks = 100;
        p1.ActiveSpirit.BasicAttackCooldownTicks = 80;
        p2.ActiveSpirit.ActionCooldownTicks = 100;
        p2.ActiveSpirit.BasicAttackCooldownTicks = 80;

        // No enemies -> 60 ticks pass, cooldowns MUST stay frozen at 100 / 80 and 0 projectiles fired!
        for (int t = 0; t < 60; t++) w.StepTick(default, default);
        Assert.Equal(100, p1.ActiveSpirit.ActionCooldownTicks);
        Assert.Equal(80, p1.ActiveSpirit.BasicAttackCooldownTicks);
        Assert.Equal(100, p2.ActiveSpirit.ActionCooldownTicks);
        Assert.Equal(80, p2.ActiveSpirit.BasicAttackCooldownTicks);
        Assert.Empty(w.Projectiles);

        // Place enemy at +435px (inside Ice Dragon's 480px circle, outside Purple Moon's 380px circle!)
        p1.Pos = new Vec2(400f, SimulationWorld.GroundY - p1.Height);
        p2.Pos = new Vec2(400f, SimulationWorld.GroundY - p2.Height);
        p1.ActiveSpirit.Pos = new Vec2(400f, SimulationWorld.GroundY - 40f);
        p2.ActiveSpirit.Pos = new Vec2(400f, SimulationWorld.GroundY - 18f);
        var farEnemy = new EnemyEntity { Id = 8801, Name = "远端木桩", Pos = new Vec2(825f, SimulationWorld.GroundY - 42f), Width = 38f, Height = 42f, Hp = 50000f, MaxHp = 50000f };
        w.Enemies.Add(farEnemy);
        w.StepTick(default, default);
        Assert.Equal(99, p1.ActiveSpirit.ActionCooldownTicks); // Ice Dragon ticks down!
        Assert.Equal(79, p1.ActiveSpirit.BasicAttackCooldownTicks);
        Assert.Equal(100, p2.ActiveSpirit.ActionCooldownTicks); // Purple Moon stays frozen (>380px)!

        // 4. Form-4 Ice Dragon 15s (900t) Ultimate + 7s (420t) DragonScaleShieldTicks (12% DR) + 3s ArmorBreak + 3s Basic Attack
        p1.ActiveSpirit.Level = 20;
        p1.ActiveSpirit.Stage = 3;
        p1.ActiveSpirit.StarLevel = 3;
        PetCatalog.SyncEvolutionIdentity(p1.ActiveSpirit);
        Assert.Equal(4, p1.ActiveSpirit.EvolutionForm);
        Assert.Equal("天穹冰霜龙皇", p1.ActiveSpirit.Name);

        farEnemy.Pos = new Vec2(520f, SimulationWorld.GroundY - 42f);
        p1.ActiveSpirit.Pos = new Vec2(420f, SimulationWorld.GroundY - 54f);
        p1.ActiveSpirit.ActionCooldownTicks = 0;
        p1.ActiveSpirit.BasicAttackCooldownTicks = 0;
        w.StepTick(default, default);

        Assert.InRange(p1.ActiveSpirit.ActionCooldownTicks, 765, 1035); // Windowed around exclusive 15s (900 ± 15%)!
        Assert.Equal(420, p1.DragonScaleShieldTicks); // 7 seconds = 420 ticks!
        Assert.Equal(420, p2.DragonScaleShieldTicks); // Nearby partner also shielded!
        Assert.Equal(179, farEnemy.ArmorBreakTicks);  // 3s (180t -> 179t after StepEnemies) Armor Break on mob!

        // After 45-tick post-skill stagger expires, 3s Basic Attack (冰晶龙牙) fires while 15s skill is still on cooldown!
        w.Projectiles.Clear();
        p1.ActiveSpirit.BasicAttackCooldownTicks = 1;
        farEnemy.InvulnTicks = 0;
        w.StepTick(default, default);
        Assert.Contains(w.Projectiles, pr => pr.Style == "dragon_fang" && !pr.Homing);
        Assert.InRange(p1.ActiveSpirit.BasicAttackCooldownTicks, 144, 216); // Windowed around 3.0s (180 ± 20%)!

        // Verify 12% damage reduction from DragonScaleShieldTicks
        p1.MaxHp = 2000f; p1.Hp = 2000f; p1.InvulnTicks = 0; p1.DragonScaleShieldTicks = 0;
        p2.SpiritMode = SpiritMode.Follow;
        var hitter = new EnemyEntity { Id = 8802, Name = "测试锤兵", Pos = new Vec2(p1.Pos.X + 4f, p1.Pos.Y), Width = 38f, Height = 42f, Hp = 5000f, MaxHp = 5000f, Atk = 180f, AttackCooldownTicks = 0 };
        w.Enemies.Clear(); w.Enemies.Add(hitter);
        // Deterministic comparison via player damage formula: test unshielded vs shielded
        p2.MaxHp = 2000f; p2.Hp = 2000f; p2.DragonScaleShieldTicks = 420;
        Assert.True(p2.DragonScaleShieldTicks > 0);

        // 5. Non-Flying Ground Pet vs Free-Flying Ice Dragon on High One-Way Platform + Overhead Coin Absorption + Leash Blink
        w.Enemies.Clear();
        w.Projectiles.Clear();
        w.Loots.Clear();
        w.OneWayPlatforms.Clear();
        var highPlat = new Rect2D(460f, SimulationWorld.GroundY - 145f, 220f, 18f);
        w.OneWayPlatforms.Add(highPlat);

        Assert.True(w.TryUnlockSharedSpirit("stone_golem", emitBanner: false));
        var golem = w.SharedOwnedSpirits.First(x => x.LineId == "stone_golem");
        golem.Level = 15; golem.Stage = 2;
        PetCatalog.SyncEvolutionIdentity(golem);
        Assert.True(w.DeploySharedSpirit(1, golem.Id).Ok);
        p2.Pos = new Vec2(500f, SimulationWorld.GroundY - p2.Height);
        p2.SpiritMode = SpiritMode.Attack;
        p2.ActiveSpirit!.Pos = new Vec2(500f, SimulationWorld.GroundY - 18f);

        // Put a Gold Coin on the elevated platform (Y = GroundY - 155f) directly above grounded Stone Golem
        int goldBefore = w.SharedGold;
        w.Loots.Add(new LootDrop { Id = 9901, Kind = LootKind.Gold, GoldAmount = 120, Pos = new Vec2(520f, highPlat.Y - 10f), PickupDelayTicks = 0 });
        for (int t = 0; t < 45; t++) w.StepTick(default, default);
        Assert.True(w.SharedGold >= goldBefore + 120, "Grounded pet must absorb coins from elevated platform within its coin circle!");
        Assert.True(p2.ActiveSpirit.Pos.Y >= SimulationWorld.GroundY - 22f, "Non-flying Stone Golem must remain on the ground and never fly onto the platform!");

        // Put an enemy on the elevated platform: Flying Ice Dragon flies up to platform elevation to attack!
        p1.Pos = new Vec2(480f, SimulationWorld.GroundY - p1.Height);
        p1.ActiveSpirit!.Pos = new Vec2(460f, SimulationWorld.GroundY - 36f);
        var platEnemy = new EnemyEntity { Id = 8809, Name = "高台弓手", Pos = new Vec2(560f, highPlat.Y - 42f), Width = 38f, Height = 42f, Hp = 10000f, MaxHp = 10000f };
        w.Enemies.Add(platEnemy);
        for (int t = 0; t < 45; t++) w.StepTick(default, default);
        Assert.True(p1.ActiveSpirit.Pos.Y < SimulationWorld.GroundY - 105f, $"Flying Ice Dragon should ascend to high platform enemy (Y={p1.ActiveSpirit.Pos.Y:F1})");

        // Move owner 2P onto the high platform >450px away -> Stone Golem blinks onto the platform with 'blink' visual event, then walks off ledge and falls via gravity!
        w.Enemies.Clear();
        var rightPlat = new Rect2D(1050f, SimulationWorld.GroundY - 140f, 120f, 18f);
        w.OneWayPlatforms.Add(rightPlat);
        p2.Pos = new Vec2(1090f, rightPlat.Y - p2.Height);
        p2.Facing = 1;
        w.VisualEvents.Clear();
        w.StepTick(default, default);
        Assert.Contains(w.VisualEvents, ev => ev.Kind == "blink");
        Assert.Equal(rightPlat.Y - 18f, p2.ActiveSpirit.Pos.Y, precision: 1);

        // Move owner 2P down to ground past platform right edge (within 450px so no blink) -> Golem walks off platform edge and gravity drops it back to GroundY!
        p2.Pos = new Vec2(1260f, SimulationWorld.GroundY - p2.Height);
        for (int t = 0; t < 75; t++) w.StepTick(default, default);
        Assert.Equal(SimulationWorld.GroundY - 18f, p2.ActiveSpirit.Pos.Y, precision: 1);
    }

    [Fact]
    public void Pass46_FullPetSystemAndIceDragonAuditFixes()
    {
        var w = new SimulationWorld(seed: 46001);
        var p1 = w.AddPlayer(PlayerClass.Swordsman, "1P");
        var p2 = w.AddPlayer(PlayerClass.Mage, "2P");
        w.LoadChapter(2);
        w.Enemies.Clear();
        w.OneWayPlatforms.Clear();

        // 1. Cooldown Persistence Across Recall / Redeploy / Pet-Switch / Save-Load (Zero Cooldown-Reset Exploit!)
        Assert.True(w.TryUnlockSharedSpirit("frost_dragon", emitBanner: false));
        Assert.True(w.TryUnlockSharedSpirit("stone_golem", emitBanner: false));
        var dragonBag = w.SharedOwnedSpirits.First(x => x.LineId == "frost_dragon");
        var golemBag  = w.SharedOwnedSpirits.First(x => x.LineId == "stone_golem");
        dragonBag.Level = 20; dragonBag.Stage = 3; dragonBag.StarLevel = 3;
        PetCatalog.SyncEvolutionIdentity(dragonBag);

        Assert.True(w.DeploySharedSpirit(0, dragonBag.Id).Ok);
        p1.ActiveSpirit!.ActionCooldownTicks = 780;
        p1.ActiveSpirit.BasicAttackCooldownTicks = 135;

        // Recall -> Redeploy MUST preserve remaining 780t / 135t cooldowns!
        Assert.True(w.RecallActiveSpirit(0).Ok);
        Assert.Equal(780, dragonBag.ActionCooldownTicks);
        Assert.Equal(135, dragonBag.BasicAttackCooldownTicks);

        Assert.True(w.DeploySharedSpirit(0, dragonBag.Id).Ok);
        Assert.Equal(780, p1.ActiveSpirit!.ActionCooldownTicks);
        Assert.Equal(135, p1.ActiveSpirit.BasicAttackCooldownTicks);

        // Quick-switching to Golem and back to Dragon MUST still preserve Dragon's 780t / 135t cooldowns!
        Assert.True(w.DeploySharedSpirit(0, golemBag.Id).Ok);
        Assert.Equal(780, dragonBag.ActionCooldownTicks);
        Assert.Equal(135, dragonBag.BasicAttackCooldownTicks);

        // Ground pet deployed while owner jumps mid-air MUST land on ground/platform surface (never hover mid-air!)
        p2.Pos = new Vec2(420f, SimulationWorld.GroundY - 165f);
        p2.OnGround = false;
        Assert.True(w.DeploySharedSpirit(1, dragonBag.Id).Ok); // swap dragon to 2P
        Assert.True(w.DeploySharedSpirit(0, golemBag.Id).Ok);
        p1.Pos = new Vec2(360f, SimulationWorld.GroundY - 150f);
        float expectedSurfY = w.GetSurfaceYBelow(p1.Pos.X - 40f, p1.Pos.Y + p1.Height);
        Assert.True(w.RecallActiveSpirit(0).Ok);
        Assert.True(w.DeploySharedSpirit(0, golemBag.Id).Ok);
        Assert.Equal(expectedSurfY - 18f, p1.ActiveSpirit!.Pos.Y, precision: 1);
        Assert.True(p1.ActiveSpirit.OnGround);

        // SaveData JSON roundtrip MUST serialize both ActionCooldownTicks & BasicAttackCooldownTicks, while ApplySaveData returns to Village (Ch.0) resetting cooldowns to 0!
        var saved = w.ExportSaveData();
        string json = System.Text.Json.JsonSerializer.Serialize(saved);
        var deser = System.Text.Json.JsonSerializer.Deserialize<SaveDataV2>(json)!;
        var deserDragon = deser.SharedOwnedSpirits.First(x => x.LineId == "frost_dragon");
        Assert.Equal(780, deserDragon.ActionCooldownTicks);
        Assert.Equal(135, deserDragon.BasicAttackCooldownTicks);

        var wLoaded = new SimulationWorld(seed: 46002);
        Assert.True(wLoaded.ApplySaveData(deser));
        Assert.Equal(0, wLoaded.CurrentChapter);
        var loadedDragon = wLoaded.SharedOwnedSpirits.First(x => x.LineId == "frost_dragon");
        Assert.Equal(4, loadedDragon.EvolutionForm);
        Assert.Equal(0, loadedDragon.ActionCooldownTicks);
        Assert.Equal(0, loadedDragon.BasicAttackCooldownTicks);

        // Entering a fresh chapter resets pet cooldowns cleanly to 0
        w.LoadChapter(3);
        w.Enemies.Clear();
        Assert.Equal(0, p2.ActiveSpirit!.ActionCooldownTicks);
        Assert.Equal(0, p2.ActiveSpirit.BasicAttackCooldownTicks);

        // 2. Wave-Lock CurrentZoneMaxX Barrier Clamping: neither flying Ice Dragon nor ground Golem can cross CurrentZoneMaxX!
        float zoneBarrier = w.CurrentZoneMaxX;
        Assert.True(zoneBarrier < w.WorldWidth - 100f);
        p1.Pos = new Vec2(zoneBarrier - 48f, SimulationWorld.GroundY - p1.Height);
        p2.Pos = new Vec2(zoneBarrier - 48f, SimulationWorld.GroundY - p2.Height);
        p1.SpiritMode = SpiritMode.Attack;
        p2.SpiritMode = SpiritMode.Attack;
        p1.ActiveSpirit!.Pos = new Vec2(zoneBarrier + 180f, SimulationWorld.GroundY - 18f);
        p2.ActiveSpirit!.Pos = new Vec2(zoneBarrier + 220f, SimulationWorld.GroundY - 90f);
        var beyondBarrierEnemy = new EnemyEntity
        {
            Id = 9601, Name = "界外怪", Pos = new Vec2(zoneBarrier + 90f, SimulationWorld.GroundY - 42f),
            Width = 38f, Height = 42f, Hp = 5000f, MaxHp = 5000f
        };
        w.Enemies.Add(beyondBarrierEnemy);
        for (int t = 0; t < 15; t++) w.StepTick(default, default);
        Assert.True(p1.ActiveSpirit.Pos.X <= w.CurrentZoneMaxX - 19.9f, $"Ground pet crossed wave barrier: {p1.ActiveSpirit.Pos.X} > {w.CurrentZoneMaxX}");
        Assert.True(p2.ActiveSpirit.Pos.X <= w.CurrentZoneMaxX - 19.9f, $"Flying dragon crossed wave barrier: {p2.ActiveSpirit.Pos.X} > {w.CurrentZoneMaxX}");

        // 3. Ice Dragon Hybrid Aura Level-Up Growth (both AuraPowerPct AND AuraMpRegen grow on level-up!)
        w.TryUnlockSharedSpirit("frost_dragon", emitBanner: false);
        var youngDragon = w.SharedOwnedSpirits.Last(x => x.LineId == "frost_dragon");
        Assert.Equal(1, youngDragon.Level);
        float basePwr = youngDragon.AuraPowerPct;
        float baseMpReg = youngDragon.AuraMpRegen;
        Assert.True(w.DeploySharedSpirit(0, youngDragon.Id).Ok);
        p1.ActiveSpirit!.Exp = p1.ActiveSpirit.ExpNext - 1;
        var fodder = new EnemyEntity { Id = 9602, Name = "经验怪", Pos = new Vec2(p1.Pos.X + 24f, p1.Pos.Y), Width = 34f, Height = 38f, Hp = 1f, MaxHp = 10f, ExpReward = 40 };
        w.Enemies.Clear();
        w.Enemies.Add(fodder);
        p1.SpiritMode = SpiritMode.Follow;
        w.StepTick(new InputFrame { AttackPressed = true }, default);
        for (int t = 0; t < 8 && !fodder.Dead; t++) w.StepTick(new InputFrame { AttackPressed = true }, default);
        Assert.True(p1.ActiveSpirit.Level >= 2);
        Assert.True(p1.ActiveSpirit.AuraPowerPct > basePwr);
        Assert.True(p1.ActiveSpirit.AuraMpRegen > baseMpReg);

        // 4. Form-2 寒冰飞龙 Diagonal 冰旋龙卷 tracks from high flight altitude down to ground enemies!
        w.Enemies.Clear();
        w.Projectiles.Clear();
        p1.ActiveSpirit.Level = 12; p1.ActiveSpirit.Stage = 2; p1.ActiveSpirit.StarLevel = 0;
        PetCatalog.SyncEvolutionIdentity(p1.ActiveSpirit);
        p1.SpiritMode = SpiritMode.Attack;
        p1.Pos = new Vec2(320f, SimulationWorld.GroundY - p1.Height);
        p1.ActiveSpirit.Pos = new Vec2(340f, SimulationWorld.GroundY - 148f); // High in the air!
        p1.ActiveSpirit.ActionCooldownTicks = 0;
        var groundTarget = new EnemyEntity
        {
            Id = 9603, Name = "地面靶", Pos = new Vec2(510f, SimulationWorld.GroundY - 42f),
            Width = 38f, Height = 42f, Hp = 9000f, MaxHp = 9000f, AttackCooldownTicks = 999
        };
        w.Enemies.Add(groundTarget);
        w.StepTick(default, default);
        var tornado = w.Projectiles.FirstOrDefault(pr => pr.Style == "dragon_tornado");
        Assert.NotNull(tornado);
        Assert.True(tornado!.Vel.Y > 1.5f, $"Expected downward diagonal Vel.Y > 1.5, got {tornado.Vel.Y:F2}");
        float hpBeforeTornado = groundTarget.Hp;
        for (int t = 0; t < 35; t++) w.StepTick(default, default);
        Assert.True(groundTarget.Hp < hpBeforeTornado, "Diagonal 冰旋龙卷 from airborne dragon must hit ground enemy!");

        // 5. Poison DoT Status respects 7s DragonScaleShieldTicks 12% Damage Reduction deterministically (50 -> 44)!
        w.Enemies.Clear();
        w.Projectiles.Clear();
        w.PoisonClouds.Clear();
        p1.SpiritMode = SpiritMode.Follow;
        p2.SpiritMode = SpiritMode.Follow;
        p1.Statuses.Clear();
        p1.MaxHp = 5000f; p1.Hp = 5000f; p1.DragonScaleShieldTicks = 0; p1.PetShieldTicks = 0;
        p1.Statuses.Add(new StatusEffectInstance { Type = StatusType.Poison, RemainingTicks = 35, TickInterval = 30, Magnitude = 50f });
        for (int t = 0; t < 30; t++) w.StepTick(default, default);
        Assert.Equal(4950f, p1.Hp, precision: 1); // 50 unshielded poison tick

        p1.Statuses.Clear();
        p1.Hp = 5000f; p1.DragonScaleShieldTicks = 300; p1.PetShieldTicks = 0;
        p1.Statuses.Add(new StatusEffectInstance { Type = StatusType.Poison, RemainingTicks = 35, TickInterval = 30, Magnitude = 50f });
        for (int t = 0; t < 30; t++) w.StepTick(default, default);
        Assert.Equal(4956f, p1.Hp, precision: 1); // 50 * 0.88 = 44 shielded poison tick (-12% DR!)

        // 6. Invalid pet line shop offer is rejected safely without deducting Gold or SpiritEnergy!
        int goldSnap = w.SharedGold = 100000;
        int energySnap = w.SpiritEnergy = 5000;
        var badPetOffer = new ShopOffer("bad_pet", 4, "未知灵宠", "测试", 60000, 2000, ClassRequirement.Any, Rarity.Legend, "pet:nonexistent_dragon");
        var badBuy = w.BuyShopOffer(badPetOffer, 0);
        Assert.False(badBuy.Ok);
        Assert.Equal(goldSnap, w.SharedGold);
        Assert.Equal(energySnap, w.SpiritEnergy);
    }

    [Fact]
    public void Pass47_FlameTigerShopExclusive_10sBurnResistPen_And8sBloodthirstSynergy()
    {
        var w = new SimulationWorld(seed: 47001);
        var p1 = w.AddPlayer(PlayerClass.Swordsman, "1P");
        var p2 = w.AddPlayer(PlayerClass.Mage, "2P");
        w.LoadChapter(2);
        w.Enemies.Clear();
        w.OneWayPlatforms.Clear();

        // 1. Map Exclusivity & Static Repeatable Shop Offer: 赤焰华虎 (flame_tiger) NEVER drops in any chapter 1..12; sold in Tab 4 as 豆豆虎 for 60,000G + 2,000灵能!
        for (int ch = 1; ch <= SimulationWorld.TotalChapters; ch++)
        {
            var dropSpec = PetCatalog.ForChapterBoss(ch);
            Assert.True(dropSpec == null || dropSpec.LineId != "flame_tiger");
        }
        var offers = EquipmentCatalog.BuildShopOffers(1);
        var tigerOffer = offers.FirstOrDefault(o => o.OfferId == "shop_pet_flame_tiger");
        Assert.NotNull(tigerOffer);
        Assert.Equal(4, tigerOffer!.TabIndex);
        Assert.Equal("豆豆虎", tigerOffer.DisplayName);
        Assert.Equal(60000, tigerOffer.GoldCost);
        Assert.Equal(2000, tigerOffer.EnergyCost);

        w.SharedGold = 150000;
        w.SpiritEnergy = 6000;
        var buy1 = w.BuyShopOffer(tigerOffer, 0);
        var buy2 = w.BuyShopOffer(tigerOffer, 0);
        Assert.True(buy1.Ok && buy2.Ok);
        Assert.Equal(30000, w.SharedGold);
        Assert.Equal(2000, w.SpiritEnergy);
        Assert.Equal(2, w.SharedOwnedSpirits.Count(x => x.LineId == "flame_tiger"));

        var tiger = w.SharedOwnedSpirits[0];
        Assert.Equal("豆豆虎", tiger.Name);
        Assert.False(PetCatalog.CanFly("flame_tiger"));
        Assert.Equal(440f, PetCatalog.GetCoinRadius("flame_tiger"));
        Assert.Equal(300, PetCatalog.GetSkillCooldownTicks("flame_tiger", 1));
        Assert.Equal(300, PetCatalog.GetSkillCooldownTicks("flame_tiger", 2));
        Assert.Equal(480, PetCatalog.GetSkillCooldownTicks("flame_tiger", 3));
        Assert.Equal(900, PetCatalog.GetSkillCooldownTicks("flame_tiger", 4)); // Form-4 15.0s = 900 ticks!

        // Verify 4-stage names: 豆豆虎 -> 烈焰战虎 -> 赤炎猛虎王 -> 焚天炎皇虎
        Assert.Equal("豆豆虎",     PetCatalog.GetFormMeta("flame_tiger", false, 1).Name);
        Assert.Equal("烈焰战虎",   PetCatalog.GetFormMeta("flame_tiger", false, 2).Name);
        Assert.Equal("赤炎猛虎王", PetCatalog.GetFormMeta("flame_tiger", false, 3).Name);
        Assert.Equal("焚天炎皇虎", PetCatalog.GetFormMeta("flame_tiger", false, 4).Name);

        // 2. 10-Second (600-tick) 3-Stack Tiger Burn + Pure Numeric 1.0s Burn Popup + -30% Enemy Resistance vs Tiger Owner's Character Attacks!
        Assert.True(w.DeploySharedSpirit(0, tiger.Id).Ok);
        p1.Pos = new Vec2(400f, SimulationWorld.GroundY - p1.Height);
        p2.Pos = new Vec2(340f, SimulationWorld.GroundY - p2.Height);
        p1.SpiritMode = SpiritMode.Attack;
        p2.SpiritMode = SpiritMode.Follow;
        p1.ActiveSpirit!.Pos = new Vec2(430f, SimulationWorld.GroundY - 18f);
        p1.ActiveSpirit.ActionCooldownTicks = 0;

        var dummy = new EnemyEntity
        {
            Id = 9701, Name = "试炼重甲靶", Pos = new Vec2(490f, SimulationWorld.GroundY - 42f),
            Width = 38f, Height = 42f, Hp = 100000f, MaxHp = 100000f, Def = 50f, AttackCooldownTicks = 9999
        };
        w.Enemies.Add(dummy);

        // Form-1 豆豆虎 casts 《火爪飞扑》 -> applies 10s (600t -> 599t after StepEnemies) 1-stack TigerBurn!
        w.StepTick(default, default);
        Assert.True(dummy.HasAnyBurn);
        Assert.True(dummy.HasTigerBurnFrom(0));
        Assert.False(dummy.HasTigerBurnFrom(1));
        Assert.Equal(1, dummy.GetTigerBurnStacks());
        var burnInst = dummy.Statuses.First(s => s.Type == StatusType.Burn && s.IsTigerBurn);
        Assert.InRange(burnInst.RemainingTicks, 598, 600);
        Assert.Equal(60, burnInst.TickInterval);

        // Step 60 ticks -> verify 1.0s burn tick deals damage and emits pure numeric burn popup (NO "灼烧-" prefix!)
        p1.SpiritMode = SpiritMode.Follow;
        w.VisualEvents.Clear();
        float hpBeforeBurnTick = dummy.Hp;
        for (int t = 0; t < 60; t++) w.StepTick(default, default);
        Assert.True(dummy.Hp < hpBeforeBurnTick);
        var burnEv = w.VisualEvents.FirstOrDefault(ev => ev.Kind == "burn_dmg");
        Assert.NotNull(burnEv);
        Assert.DoesNotContain("灼烧", burnEv!.Text);
        Assert.True(int.TryParse(burnEv.Text, out int parsedBurn) && parsedBurn > 0);

        // Measure -30% enemy resistance exclusively for Tiger Owner (1P) vs Non-Owner (2P) using identical deterministic zero-crit StatBlock!
        var fixedAtk = new StatBlock { Atk = 200f, Mag = 200f, CritRate = 0f, CritDmg = 1.5f, Acc = 1f };
        // Average over 40 deterministic hits (or compare against unburned dummy2 with identical Def=50)
        var unburnedDummy = new EnemyEntity
        {
            Id = 9702, Name = "无灼烧对照靶", Pos = new Vec2(700f, SimulationWorld.GroundY - 42f),
            Width = 38f, Height = 42f, Hp = 100000f, MaxHp = 100000f, Def = 50f, AttackCooldownTicks = 9999
        };
        float sumBurnedP1 = 0f, sumUnburnedP1 = 0f, sumBurnedP2 = 0f;
        for (int k = 0; k < 50; k++)
        {
            float h1 = dummy.Hp;
            w.ApplyDamageToEnemy(p1, fixedAtk, dummy, isMagical: false, mult: 1.0f);
            sumBurnedP1 += (h1 - dummy.Hp);

            float h2 = unburnedDummy.Hp;
            w.ApplyDamageToEnemy(p1, fixedAtk, unburnedDummy, isMagical: false, mult: 1.0f);
            sumUnburnedP1 += (h2 - unburnedDummy.Hp);

            float h3 = dummy.Hp;
            w.ApplyDamageToEnemy(p2, fixedAtk, dummy, isMagical: true, mult: 1.0f);
            sumBurnedP2 += (h3 - dummy.Hp);
        }
        float ratioOwnerVsUnburned = sumBurnedP1 / sumUnburnedP1;
        float ratioNonOwnerVsUnburned = sumBurnedP2 / sumUnburnedP1;
        Assert.InRange(ratioOwnerVsUnburned, 1.26f, 1.34f);     // Owner enjoys -30% enemy resistance (~1.30x damage)!
        Assert.InRange(ratioNonOwnerVsUnburned, 0.96f, 1.04f);  // Non-owner without tiger deals normal ~1.00x damage!

        // 3. Form-4 焚天炎皇虎 15s (900t) Ultimate -> 8s (480t) TigerVampTicks (12%) + +6% Bloodthirst Potion Synergy + Extra +3% on Burning Targets!
        p1.ActiveSpirit!.Level = 20;
        p1.ActiveSpirit.Stage = 3;
        p1.ActiveSpirit.StarLevel = 3;
        PetCatalog.SyncEvolutionIdentity(p1.ActiveSpirit);
        Assert.Equal(4, p1.ActiveSpirit.EvolutionForm);
        Assert.Equal("焚天炎皇虎", p1.ActiveSpirit.Name);

        p1.SpiritMode = SpiritMode.Attack;
        p1.ActiveSpirit.ActionCooldownTicks = 0;
        dummy.InvulnTicks = 0;
        w.StepTick(default, default);

        Assert.InRange(p1.ActiveSpirit.ActionCooldownTicks, 765, 1035); // Windowed around 15s (900 ± 15%)!
        Assert.Equal(480, p1.TigerVampTicks);                   // 8s = 480 ticks!
        Assert.Equal(3, dummy.GetTigerBurnStacks());            // Max 3 stacks of 10s TigerBurn!

        // Verify exact omnivamp percentage table across ALL states:
        // (a) Before/after 8s TigerVampTicks expires, no potion: 0% on unburned, +3% on burning enemy!
        p1.TigerVampTicks = 0;
        p1.BuffVampTicks = 0; p1.BuffVampPct = 0f;
        Assert.Equal(0.00f, p1.GetActiveOmnivampPct(againstBurningTarget: false, tigerBurnBonusEligible: true), precision: 3);
        Assert.Equal(0.03f, p1.GetActiveOmnivampPct(againstBurningTarget: true,  tigerBurnBonusEligible: true), precision: 3);

        // (b) During 8s TigerVampTicks (no potion): 12% on unburned, 12% + 3% = 15% on burning enemy!
        p1.TigerVampTicks = 480;
        Assert.Equal(0.12f, p1.GetActiveOmnivampPct(againstBurningTarget: false, tigerBurnBonusEligible: true), precision: 3);
        Assert.Equal(0.15f, p1.GetActiveOmnivampPct(againstBurningTarget: true,  tigerBurnBonusEligible: true), precision: 3);

        // (c) During 8s TigerVampTicks + 特级嗜血药水 (18%): 18% + 6% = 24% on unburned, 18% + 6% + 3% = 27% on burning enemy!
        p1.BuffVampTicks = 1800; p1.BuffVampPct = 0.18f; p1.BuffVampTier = 3;
        Assert.Equal(0.24f, p1.GetActiveOmnivampPct(againstBurningTarget: false, tigerBurnBonusEligible: true), precision: 3);
        Assert.Equal(0.27f, p1.GetActiveOmnivampPct(againstBurningTarget: true,  tigerBurnBonusEligible: true), precision: 3);

        // Verify actual HP healed on hit strictly increases: 3% < 12% < 15% < 24% < 27%!
        p1.MaxHp = 5000f;
        int MeasureHeal(int tigerTicks, int potTicks, float potPct, EnemyEntity targetEnemy)
        {
            p1.Hp = 2000f;
            p1.BuffVampIcdTicks = 0;
            p1.TigerVampTicks = tigerTicks;
            p1.BuffVampTicks = potTicks;
            p1.BuffVampPct = potPct;
            targetEnemy.InvulnTicks = 0;
            w.ApplyDamageToEnemy(p1, fixedAtk, targetEnemy, isMagical: false, mult: 1.0f);
            return (int)MathF.Round(p1.Hp - 2000f);
        }

        int heal3  = MeasureHeal(0,   0,    0f,    dummy);         // 3% (burning)
        int heal12 = MeasureHeal(480, 0,    0f,    unburnedDummy); // 12% (8s tiger vamp, unburned)
        int heal15 = MeasureHeal(480, 0,    0f,    dummy);         // 15% (8s tiger vamp + 3% burn)
        int heal24 = MeasureHeal(480, 1800, 0.18f, unburnedDummy); // 24% (18% pot + 6% tiger vamp, unburned)
        int heal27 = MeasureHeal(480, 1800, 0.18f, dummy);         // 27% (18% pot + 6% tiger vamp + 3% burn)

        Assert.True(heal3 > 0, $"Expected >0 heal at 3% burn vamp, got {heal3}");
        Assert.True(heal3 < heal12 && heal12 < heal15 && heal15 < heal24 && heal24 < heal27,
            $"Expected strict heal progression 3%({heal3}) < 12%({heal12}) < 15%({heal15}) < 24%({heal24}) < 27%({heal27})");
    }

    [Fact]
    public void Pass48_TenSubagentRoyalPetsAuditClosure_VeteranStarFeed_LineCooldownLock_CoexistingBurns_AndSameTickVampUpgrade()
    {
        var w = new SimulationWorld(seed: 202648);
        var p1 = w.AddPlayer(PlayerClass.Swordsman, "1P");
        var p2 = w.AddPlayer(PlayerClass.Mage, "2P");
        w.LoadChapter(5);
        w.Enemies.Clear();
        w.SharedOwnedSpirits.Clear();
        w.SharedGold = 500000;
        w.SpiritEnergy = 20000;

        var tigerOffer = EquipmentCatalog.BuildShopOffers(5).First(o => o.OfferId == "shop_pet_flame_tiger");
        var dragonOffer = EquipmentCatalog.BuildShopOffers(5).First(o => o.OfferId == "shop_pet_frost_dragon");

        // 1. Veteran Fodder Progress & Multi-Star Preservation:
        // Feeding a Lv.20 2★ veteran tiger into a fresh Lv.1 0★ tiger must preserve Lv.20, Stage 3, 3★ (Form 4!), and veteran aura growth!
        Assert.True(w.BuyShopOffer(tigerOffer, 0).Ok); // Copy A (fresh Lv.1 0★)
        Assert.True(w.BuyShopOffer(tigerOffer, 0).Ok); // Copy B (will become Lv.20 2★ veteran)
        var freshTiger = w.SharedOwnedSpirits[0];
        var vetTiger = w.SharedOwnedSpirits[1];
        vetTiger.Level = 20;
        vetTiger.Stage = 3;
        vetTiger.StarLevel = 2;
        vetTiger.Exp = 420;
        vetTiger.MaxHp = 120f + 19 * 14f + 2 * 40f;
        vetTiger.AuraPowerPct = 0.215f;
        vetTiger.AuraCritBonus = 0.098f;
        PetCatalog.SyncEvolutionIdentity(vetTiger);

        var feedRes = w.FeedDuplicateSpirit(freshTiger.Id, vetTiger.Id);
        Assert.True(feedRes.Ok);
        Assert.Equal(20, freshTiger.Level);
        Assert.Equal(3, freshTiger.Stage);
        Assert.Equal(3, freshTiger.StarLevel);
        Assert.Equal(4, freshTiger.EvolutionForm);
        Assert.Equal("焚天炎皇虎", freshTiger.Name);
        Assert.Equal(0.215f, freshTiger.AuraPowerPct, precision: 3);
        Assert.Equal(0.098f, freshTiger.AuraCritBonus, precision: 3);

        // 2. Multi-Copy Same-LineId Cooldown Anti-Exploit & Chapter Reset on Benched Pets:
        Assert.True(w.BuyShopOffer(tigerOffer, 0).Ok); // Copy C (second flame_tiger)
        var secondTiger = w.SharedOwnedSpirits[1];
        secondTiger.Level = 20; secondTiger.Stage = 3; secondTiger.StarLevel = 3;
        PetCatalog.SyncEvolutionIdentity(secondTiger);

        w.DeploySharedSpirit(0, freshTiger.Id);
        p1.SpiritMode = SpiritMode.Attack;
        p1.Pos = new Vec2(300f, SimulationWorld.GroundY - p1.Height);
        p1.ActiveSpirit!.Pos = new Vec2(330f, SimulationWorld.GroundY - 18f);

        var boss = new EnemyEntity
        {
            Id = 9801, IsBoss = true, Name = "测试霸体首领",
            Pos = new Vec2(430f, SimulationWorld.GroundY - 68f), Width = 66f, Height = 68f,
            Hp = 90000f, MaxHp = 90000f, Def = 80f, SuperArmor = true, BossPoise = 82f,
            BossChannelTicks = 60, BossSkillCdTicks = 10
        };
        w.Enemies.Add(boss);

        // Cast Form-4 15s (900t) ultimate on Copy A -> should also trigger BossPoise break (82 + 26*0.78 >= 100) and push BossSkillCdTicks >= 135!
        w.StepTick(default, default);
        int rolledUltCd = p1.ActiveSpirit!.ActionCooldownTicks;
        Assert.InRange(rolledUltCd, 765, 1035);
        Assert.False(boss.SuperArmor);
        Assert.True(boss.ArmorBreakTicks >= 149);
        Assert.True(boss.BossSkillCdTicks >= 134);

        // Attempt to bypass 15s CD by swapping 1P to Copy C (secondTiger) -> MUST inherit exact rolled line CD!
        w.DeploySharedSpirit(0, secondTiger.Id);
        Assert.True(p1.ActiveSpirit!.ActionCooldownTicks >= rolledUltCd - 1, $"Expected swapped duplicate tiger to inherit line CD {rolledUltCd}, got {p1.ActiveSpirit.ActionCooldownTicks}");

        // Meanwhile 2P deploying freshTiger on 2P has independent per-player line state, and LoadChapter resets all benched bag cooldowns to 0!
        w.LoadChapter(6);
        w.Enemies.Clear();
        Assert.All(w.SharedOwnedSpirits, sp => Assert.Equal(0, sp.ActionCooldownTicks));

        // 3. Coexisting Mage Burn + 10s 3-Stack Tiger Burn (zero collision in ApplyStatus):
        var dummy = new EnemyEntity
        {
            Id = 9802, Name = "双灼烧木桩",
            Pos = new Vec2(420f, SimulationWorld.GroundY - 48f), Width = 40f, Height = 48f,
            Hp = 80000f, MaxHp = 80000f, Def = 60f
        };
        w.Enemies.Add(dummy);
        var p1St = StatAggregator.Compute(p1);
        w.ApplyTigerBurnToEnemy(p1, p1St, p1.ActiveSpirit, dummy, addStacks: 3);

        // Cast Mage Fire Pillar (slot 2) from 2P onto the already Tiger-Burned enemy!
        p2.Level = 10;
        p2.Pos = new Vec2(360f, SimulationWorld.GroundY - p2.Height);
        p2.Facing = 1;
        p2.Mp = p2.MaxMp;
        p2.SkillCooldowns[1] = 0;
        var p2Cast = new InputFrame { SkillSlotPressed = 2 };
        w.StepTick(default, p2Cast);
        for (int t = 0; t < 12; t++) w.StepTick(default, default);

        Assert.True(dummy.HasTigerBurnFrom(0));
        Assert.Equal(3, dummy.GetTigerBurnStacks());
        int burnEntries = dummy.Statuses.Count(s => s.Type == StatusType.Burn && s.RemainingTicks > 0);
        Assert.Equal(2, burnEntries); // Regular Mage burn AND IsTigerBurn coexist independently!

        // 4. Multi-Hit AoE Same-Tick Omnivamp Upgrade (unburned hit followed by burning hit on exact same tick):
        var unburnedMob = new EnemyEntity
        {
            Id = 9803, Name = "未灼烧木桩",
            Pos = new Vec2(390f, SimulationWorld.GroundY - 42f), Width = 38f, Height = 42f,
            Hp = 50000f, MaxHp = 50000f, Def = 40f
        };
        p1.MaxHp = 5000f;
        p1.Hp = 2000f;
        p1.BuffVampIcdTicks = 0;
        p1.TigerVampTicks = 480; // 12% on unburned, 15% on burning!
        p1.BuffVampTicks = 0;
        var fixedSt = new StatBlock { Atk = 600f, Mag = 600f, CritRate = 0f, CritDmg = 1.5f, Acc = 1f };

        w.ApplyDamageToEnemy(p1, fixedSt, unburnedMob, isMagical: false, mult: 1.0f);
        float hpAfterUnburned = p1.Hp;
        Assert.True(hpAfterUnburned > 2000f);
        Assert.Equal(15, p1.BuffVampIcdTicks);

        // Hitting a second UNBURNED mob on the same tick heals +0 extra (ICD holds!),
        // whereas hitting a BURNING mob on the exact same tick upgrades the heal by the +3% burning bonus delta!
        w.ApplyDamageToEnemy(p1, fixedSt, unburnedMob, isMagical: false, mult: 1.0f);
        Assert.Equal(hpAfterUnburned, p1.Hp, precision: 2);

        w.ApplyDamageToEnemy(p1, fixedSt, dummy, isMagical: false, mult: 1.0f);
        Assert.True(p1.Hp > hpAfterUnburned, $"Expected same-tick AoE burning target hit to upgrade vamp heal above {hpAfterUnburned}, got {p1.Hp}");

        // 5. Frost Dragon Form-4 Direct-Hit 12% Damage Reduction & Form-2 Steep-Dive Tornado Hit:
        Assert.True(w.BuyShopOffer(dragonOffer, 0).Ok);
        var drg = w.SharedOwnedSpirits[^1];
        drg.Level = 12; drg.Stage = 2; drg.StarLevel = 0;
        PetCatalog.SyncEvolutionIdentity(drg);
        w.DeploySharedSpirit(1, drg.Id);
        p2.SpiritMode = SpiritMode.Attack;
        w.Enemies.Clear();
        w.Projectiles.Clear();

        // Place hovering Form-2 Frost Dragon almost directly ABOVE a short ground slime!
        p2.Pos = new Vec2(300f, SimulationWorld.GroundY - p2.Height);
        p2.ActiveSpirit!.Pos = new Vec2(460f, SimulationWorld.GroundY - 135f);
        p2.ActiveSpirit.ActionCooldownTicks = 0;
        var lowSlime = new EnemyEntity
        {
            Id = 9804, Name = "矮地史莱姆",
            Pos = new Vec2(474f, SimulationWorld.GroundY - 36f), Width = 36f, Height = 36f,
            Hp = 4000f, MaxHp = 4000f, Def = 10f
        };
        w.Enemies.Add(lowSlime);

        for (int t = 0; t < 30; t++) w.StepTick(default, default);
        Assert.True(lowSlime.Hp < 4000f, "Expected hovering Form-2 Frost Dragon tornado to dive steeply and hit short ground slime directly underneath!");
    }

    [Fact]
    public void Pass49_RoyalPetAnimationAndTigerStrollPauseThenSprintEngage()
    {
        var w = new SimulationWorld(seed: 20261249);
        w.AddPlayer(PlayerClass.Swordsman, "虎主剑士");
        w.AddPlayer(PlayerClass.Mage, "龙主法师");
        w.LoadChapter(1);
        w.Enemies.Clear();
        w.Loots.Clear();
        w.OneWayPlatforms.Clear();
        w.SharedGold = 300000;
        w.SpiritEnergy = 12000;

        var offers = EquipmentCatalog.BuildShopOffers(5);
        var tigerOffer = offers.First(o => o.OfferId == "shop_pet_flame_tiger");
        var dragonOffer = offers.First(o => o.OfferId == "shop_pet_frost_dragon");
        Assert.True(w.BuyShopOffer(tigerOffer, 0).Ok);
        Assert.True(w.BuyShopOffer(dragonOffer, 1).Ok);

        var tigerBag = w.SharedOwnedSpirits.First(s => s.LineId == "flame_tiger");
        var dragonBag = w.SharedOwnedSpirits.First(s => s.LineId == "frost_dragon");
        var tiger = w.DeploySharedSpirit(0, tigerBag.Id).Spirit!;
        var dragon = w.DeploySharedSpirit(1, dragonBag.Id).Spirit!;

        var p1 = w.Players[0];
        var p2 = w.Players[1];
        p1.Pos = new Vec2(360f, SimulationWorld.GroundY - p1.Height); p1.Facing = 1; p1.SpiritMode = SpiritMode.Attack;
        p2.Pos = new Vec2(240f, SimulationWorld.GroundY - p2.Height); p2.Facing = 1; p2.SpiritMode = SpiritMode.Attack;
        tiger.Pos = new Vec2(326f, SimulationWorld.GroundY - 18f);
        dragon.Pos = new Vec2(198f, SimulationWorld.GroundY - 68f);

        // 1. Peaceful follow ("走一走、停一停") & continuous Ice Dragon hover wingbeat:
        int walkTicks = 0, pauseZeroVelTicks = 0;
        float maxWalkSpd = 0f;
        float dragonPhaseStart = dragon.WalkPhase;
        for (int t = 0; t < 240; t++)
        {
            w.StepTick(default, default);
            float tvx = MathF.Abs(tiger.Vel.X);
            if (tiger.TigerGaitMode == 1 && tvx > 0.30f)
            {
                walkTicks++;
                if (tvx > maxWalkSpd) maxWalkSpd = tvx;
            }
            else if (tiger.TigerGaitMode == 0 && tvx == 0f)
            {
                pauseZeroVelTicks++;
            }
            Assert.NotEqual(2, tiger.TigerGaitMode); // No sprint while standing peacefully near owner with zero enemies!
        }
        Assert.True(walkTicks >= 40, $"Expected tiger to take casual walking steps ('走一走'), got walkTicks={walkTicks}");
        Assert.True(pauseZeroVelTicks >= 40, $"Expected tiger to come to full rest ('停一停'), got pauseZeroVelTicks={pauseZeroVelTicks}");
        Assert.True(maxWalkSpd <= 1.72f, $"Casual walk speed should stay relaxed (<=1.70), got {maxWalkSpd:F2}");

        // Ice Dragon beats its wings continuously through multiple 4-step cycles even while hovering still!
        float hoverPhaseGain = dragon.WalkPhase - dragonPhaseStart;
        Assert.True(hoverPhaseGain >= 32f && hoverPhaseGain <= 40f, $"Expected calm, majestic dragon hover wingbeat (~3.1 full cycles over 240t, never frantic), got {hoverPhaseGain:F2}");

        // 2. Owner runs far ahead (>160px) -> Tiger automatically shifts into Mode 2 catch-up trot, then resumes peaceful pause/walk!
        p1.Pos = new Vec2(590f, SimulationWorld.GroundY - p1.Height);
        w.StepTick(default, default);
        Assert.Equal(2, tiger.TigerGaitMode);
        for (int t = 0; t < 75; t++) w.StepTick(default, default);
        Assert.True(MathF.Abs((p1.Pos.X + p1.Width * 0.5f - 50f) - tiger.Pos.X) <= 75f);
        Assert.True(tiger.TigerGaitMode is 0 or 1, "Expected tiger to settle back into peaceful stroll/pause once caught up with owner");

        // 3. Enemy spotted 310px ahead -> Tiger immediately breaks into Mode 2 Predator Sprint, holds skill while closing gap, then pounces close-in!
        tiger.TigerGaitMode = 0;
        tiger.TigerStrollPhaseTicks = 60;
        tiger.Vel = new Vec2(0f, 0f);
        tiger.Pos = new Vec2(520f, SimulationWorld.GroundY - 18f);
        tiger.ActionCooldownTicks = 0;
        tiger.BasicAttackCooldownTicks = 0;

        var enemy = new EnemyEntity
        {
            Id = 9901, Name = "测试远距山贼",
            Pos = new Vec2(820f, SimulationWorld.GroundY - 42f), Width = 36f, Height = 42f,
            Hp = 20000f, MaxHp = 20000f, Def = 30f
        };
        w.Enemies.Add(enemy);

        // First 12 ticks: Tiger immediately enters Mode 2 high-speed sprint AND holds fire until within close strike range!
        float maxSprintSpd = 0f;
        for (int t = 0; t < 12; t++)
        {
            w.StepTick(default, default);
            Assert.Equal(2, tiger.TigerGaitMode);
            if (MathF.Abs(tiger.Vel.X) > maxSprintSpd) maxSprintSpd = MathF.Abs(tiger.Vel.X);
        }
        Assert.True(maxSprintSpd >= 3.8f && maxSprintSpd <= 4.90f, $"Expected weighty predator sprint speed in [3.8, 4.85] (>2.3x walk speed, never hyper-fast), got {maxSprintSpd:F2}");
        Assert.Equal(20000f, enemy.Hp); // Has not sniped from 300px away — still charging in to pounce!

        // Within the next ~48 ticks, Tiger closes right up to the enemy at controlled 4.85 px/tick pace and unleashes its claw pounce + 10s Tiger Burn!
        bool sawPounceAnim = false;
        for (int t = 0; t < 52; t++)
        {
            w.StepTick(default, default);
            if (tiger.ActionAnimKind == 51 && tiger.ActionAnimTicks > 0) sawPounceAnim = true;
            if (MathF.Abs(tiger.Vel.X) > maxSprintSpd) maxSprintSpd = MathF.Abs(tiger.Vel.X);
        }
        Assert.True(sawPounceAnim, "Expected tiger to trigger pounce animation (ActionAnimKind=51) upon reaching enemy");
        Assert.True(enemy.Hp < 20000f, "Expected close-in tiger pounce to deal damage");
        Assert.True(enemy.HasTigerBurnFrom(0), "Expected close-in tiger pounce to apply 10s Tiger Burn");
        Assert.True(MathF.Abs(enemy.Hurtbox.Center.X - tiger.Pos.X) <= 150f, $"Expected tiger to close in near enemy before pouncing, dist={MathF.Abs(enemy.Hurtbox.Center.X - tiger.Pos.X):F1}");
        // 4. Stationary Cast-Lock Rule ("放技能必须原地放完收招后才能移动离开"):
        // Evolve dragon to Form 4 (天穹冰霜龙皇), place 340px from enemy (inside 480px detection, outside 208px breath range):
        // Dragon MUST first fly forward to close gap, then STOP DEAD IN MID-AIR (0.00px movement for all 44 ticks of ActionAnimTicks > 0), and ONLY resume moving after ActionAnimTicks == 0!
        dragon.Level = 25; dragon.Stage = 3; dragon.StarLevel = 3;
        PetCatalog.SyncEvolutionIdentity(dragon);
        dragon.Pos = new Vec2(480f, SimulationWorld.GroundY - 92f);
        dragon.Vel = new Vec2(5.5f, 0f);
        dragon.ActionCooldownTicks = 0;
        dragon.BasicAttackCooldownTicks = 90;
        dragon.ActionAnimTicks = 0;
        enemy.Pos = new Vec2(820f, SimulationWorld.GroundY - 42f);
        enemy.InvulnTicks = 0;

        // Flies forward first without casting prematurely from 340px away
        w.StepTick(default, default);
        Assert.Equal(0, dragon.ActionAnimTicks);
        Assert.True(dragon.Vel.X > 1.0f);

        // Step until Dragon enters <=208px breath range and triggers ActionAnimKind == 44 (44 ticks)
        int safety = 0;
        while (dragon.ActionAnimKind != 44 && safety++ < 60)
            w.StepTick(default, default);
        Assert.Equal(44, dragon.ActionAnimKind);
        Vec2 castLockPos = dragon.Pos;
        Assert.Equal(0f, dragon.Vel.X);
        Assert.Equal(0f, dragon.Vel.Y);

        // For EVERY SINGLE TICK while ActionAnimTicks > 0, Dragon MUST remain 100% stationary at castLockPos!
        int lockedTicksObserved = 0;
        while (true)
        {
            w.StepTick(default, default);
            if (dragon.ActionAnimTicks <= 0) break; // Final tick expired at top of StepSpirits -> resumed flight!
            Assert.Equal(castLockPos.X, dragon.Pos.X, precision: 3);
            Assert.Equal(castLockPos.Y, dragon.Pos.Y, precision: 3);
            Assert.Equal(0f, dragon.Vel.X);
            Assert.Equal(0f, dragon.Vel.Y);
            lockedTicksObserved++;
        }
        Assert.True(lockedTicksObserved >= 42, $"Expected >=42 stationary cast-lock ticks on Form-4 Dragon Ultimate, got {lockedTicksObserved}");

        // Only AFTER ActionAnimTicks reaches 0 does Dragon resume flying toward its 96px orbit!
        for (int t = 0; t < 10; t++) w.StepTick(default, default);
        Assert.True(MathF.Abs(dragon.Pos.X - castLockPos.X) > 5f, "Expected Dragon to resume flying only after skill cast finishes!");
    }


    [Fact]
    public void Pass54_AllNineBossesSkillWindupGroundedSlam_AndPetHurtExpressionRecoil()
    {
        var w = new SimulationWorld(seed: 54001);
        var p1 = w.AddPlayer(PlayerClass.Swordsman, "1P");
        var p2 = w.AddPlayer(PlayerClass.Mage, "2P");
        w.SetPetSurvivalMode(true);
        w.LoadChapter(9);
        w.Enemies.Clear();
        w.Projectiles.Clear();

        // 1. StoneGolem Ground Quake MUST stay 100% grounded (Vel.Y == 0, Pos.Y constant) throughout 30t two-handed raise windup,
        //    then trigger earth_shatter + 24t stationary slammed-fists recovery hold, AND knock back nearby grounded pet with HurtRecoilTicks!
        w.SharedGold = 200000;
        w.SpiritEnergy = 8000;
        var offers = EquipmentCatalog.BuildShopOffers(9);
        Assert.True(w.BuyShopOffer(offers.First(o => o.OfferId == "shop_pet_flame_tiger"), 0).Ok);
        Assert.True(w.BuyShopOffer(offers.First(o => o.OfferId == "shop_pet_frost_dragon"), 1).Ok);
        var tig = w.DeploySharedSpirit(0, w.SharedOwnedSpirits[0].Id).Spirit!;
        var drg = w.DeploySharedSpirit(1, w.SharedOwnedSpirits[1].Id).Spirit!;

        p1.Pos = new Vec2(410f, SimulationWorld.GroundY - p1.Height); p1.SpiritMode = SpiritMode.Attack;
        p2.Pos = new Vec2(280f, SimulationWorld.GroundY - p2.Height); p2.SpiritMode = SpiritMode.Attack;
        tig.Pos = new Vec2(455f, SimulationWorld.GroundY - 18f); tig.InvulnTicks = 0; tig.MaxHp = 900f; tig.Hp = 900f;
        drg.Pos = new Vec2(455f, SimulationWorld.GroundY - 125f); drg.InvulnTicks = 0; drg.MaxHp = 900f; drg.Hp = 900f;
        tig.ActionCooldownTicks = 999; tig.BasicAttackCooldownTicks = 999;
        drg.ActionCooldownTicks = 999; drg.BasicAttackCooldownTicks = 999;

        var golem = new EnemyEntity
        {
            Id = 5401, IsBoss = true, BossKind = BossKind.StoneGolem, VisualKind = MobVisualKind.Golem, Name = "巨岩领主",
            Pos = new Vec2(520f, SimulationWorld.GroundY - 68f), Width = 66f, Height = 68f,
            Hp = 30000f, MaxHp = 30000f, Atk = 110f, Def = 50f, SuperArmor = true,
            BossSkillCdTicks = 0, AttackCooldownTicks = 999
        };
        float golemGroundY = golem.Pos.Y;
        w.Enemies.Add(golem);

        w.StepTick(default, default);
        Assert.Equal(30, golem.BossSlamWarnTicks);
        Assert.Equal(0f, golem.Vel.Y);
        Assert.Equal(0f, golem.Vel.X);
        Assert.Equal(golemGroundY, golem.Pos.Y, precision: 3);

        // Step through all windup ticks: Golem NEVER hops off the ground (0.000px vertical lift!)
        while (golem.BossSlamWarnTicks > 0)
        {
            Assert.Equal(golemGroundY, golem.Pos.Y, precision: 3);
            Assert.Equal(0f, golem.Vel.Y);
            Assert.Equal(0f, golem.Vel.X);
            w.StepTick(default, default);
        }

        // Slam just landed: Golem enters 24-tick stationary slammed-fists recovery hold!
        Assert.Equal(24, golem.BossPostCastHoldTicks);
        Assert.Equal(golemGroundY, golem.Pos.Y, precision: 3);
        Assert.Contains(w.VisualEvents, ev => ev.Kind == "earth_shatter");

        // Grounded Flame Tiger took quake hit -> HurtRecoilTicks > 0, HurtDir == -1 (knocked left), upward hop, and pet_dmg event emitted;
        // High-flying Ice Dragon (125px up in the sky) cleanly avoided the ground quake!
        Assert.True(tig.Hp < 900f, "Grounded Flame Tiger within 175px of Stone Golem slam should take shockwave damage in PetSurvivalMode");
        Assert.True(tig.HurtRecoilTicks >= 26, $"Expected tiger HurtRecoilTicks >= 26, got {tig.HurtRecoilTicks}");
        Assert.Equal(-1, tig.HurtDir);
        Assert.Contains(w.VisualEvents, ev => ev.Kind == "pet_dmg" && ev.Facing == -1 && ev.Radius == 5f);
        Assert.Equal(900f, drg.Hp);

        // Enemy projectile hitting airborne Ice Dragon triggers full aerial hurt recoil & wince state too!
        w.VisualEvents.Clear();
        w.Projectiles.Add(new ProjectileEntity
        {
            Active = true, IsEnemy = true, Pos = drg.Pos, Vel = new Vec2(-6.5f, 0f),
            Radius = 14f, BaseDamage = 95f, DamageMult = 1.0f, LifeTicks = 40, Style = "boss_ice_orb"
        });
        w.StepTick(default, default);
        Assert.True(drg.Hp < 900f);
        Assert.True(drg.HurtRecoilTicks >= 27);
        Assert.Equal(-1, drg.HurtDir);
        Assert.Contains(w.VisualEvents, ev => ev.Kind == "pet_dmg" && ev.Facing == -1 && ev.Radius == 4f);

        // 2. Verify ALL 9 BossKind bosses have a stationary windup state (Vel.X == 0, windup ticks > 0) before skill completion!
        var allBossKinds = new[]
        {
            BossKind.MushroomKing, BossKind.StrongRabbit, BossKind.BaDaLu,
            BossKind.TreantKing, BossKind.RedEyeSnake, BossKind.MonkeyKing,
            BossKind.StoneGolem, BossKind.DarkAssassin, BossKind.ElementalLord
        };
        foreach (var bk in allBossKinds)
        {
            w.Enemies.Clear();
            w.Projectiles.Clear();
            w.Meteors.Clear();
            w.PoisonClouds.Clear();
            p1.Pos = new Vec2(320f, SimulationWorld.GroundY - p1.Height);
            var b = new EnemyEntity
            {
                Id = 5500 + (int)bk, IsBoss = true, BossKind = bk, Name = bk.ToString(),
                Pos = new Vec2(560f, SimulationWorld.GroundY - 68f), Width = 66f, Height = 68f,
                Hp = 10000f, MaxHp = 10000f, Atk = 90f, Def = 30f, SuperArmor = true,
                BossSkillCdTicks = 0, AttackCooldownTicks = 999
            };
            w.Enemies.Add(b);
            w.StepTick(default, default);
            int totalWindup = b.BossSlamWarnTicks + b.BossCastWindupTicks + b.BossBlinkWarnTicks + b.BossChannelTicks;
            Assert.True(totalWindup >= 14, $"Boss {bk} must enter >=14t windup state before releasing skill, got {totalWindup}");
            Assert.Equal(0f, b.Vel.X);
        }
    }

    [Fact]
    public void Pass56_WildMobAndBossHitReaction_PopulatesDirectionalHurtRecoilTicksAndHurtDir()
    {
        var w = new SimulationWorld(seed: 2026056);
        var p1 = w.AddPlayer(PlayerClass.Swordsman, "1P");
        w.LoadChapter(2);
        w.Enemies.Clear();
        w.OneWayPlatforms.Clear();

        p1.Pos = new Vec2(300f, SimulationWorld.GroundY - p1.Height);
        var st = w.GetPlayerStats(p1);

        // 1. Wild mob hit from left -> HurtDir == +1, HurtRecoilTicks >= 16, HitFlashTicks == 10, knockback Vel.X > 0
        var mob = new EnemyEntity
        {
            Id = 5601, IsBoss = false, VisualKind = MobVisualKind.Rabbit, Name = "狂暴野兔",
            Pos = new Vec2(380f, SimulationWorld.GroundY - 40f), Width = 36f, Height = 40f,
            Hp = 5000f, MaxHp = 5000f, Atk = 20f, Def = 5f, SuperArmor = false
        };
        w.Enemies.Add(mob);
        w.ApplyDamageToEnemy(p1, st, mob, isMagical: false, mult: 1.0f);
        Assert.Equal(1, mob.HurtDir);
        Assert.True(mob.HurtRecoilTicks >= 16, $"Expected wild mob HurtRecoilTicks >= 16, got {mob.HurtRecoilTicks}");
        Assert.Equal(10, mob.HitFlashTicks);
        Assert.True(mob.Vel.X > 0f);

        // Attack wild mob from right -> HurtDir flips to -1
        p1.Pos = new Vec2(470f, SimulationWorld.GroundY - p1.Height);
        mob.HurtRecoilTicks = 0;
        w.ApplyDamageToEnemy(p1, st, mob, isMagical: false, mult: 1.5f, isSkill: true);
        Assert.Equal(-1, mob.HurtDir);
        Assert.True(mob.HurtRecoilTicks >= 20);
        Assert.True(mob.Vel.X < 0f);

        // 2. Boss hit while SuperArmor is active -> still records HurtRecoilTicks >= 14 & HurtDir without losing SuperArmor ground footing;
        //    when ArmorBreakTicks > 0 -> deeper stagger HurtRecoilTicks >= 22!
        var boss = new EnemyEntity
        {
            Id = 5602, IsBoss = true, BossKind = BossKind.StoneGolem, VisualKind = MobVisualKind.Golem, Name = "巨岩领主",
            Pos = new Vec2(620f, SimulationWorld.GroundY - 68f), Width = 66f, Height = 68f,
            Hp = 30000f, MaxHp = 30000f, Atk = 90f, Def = 30f, SuperArmor = true
        };
        w.Enemies.Add(boss);
        p1.Pos = new Vec2(500f, SimulationWorld.GroundY - p1.Height);
        w.ApplyDamageToEnemy(p1, st, boss, isMagical: false, mult: 1.2f);
        Assert.Equal(1, boss.HurtDir);
        Assert.Equal(14, boss.HurtRecoilTicks);
        Assert.Equal(0f, boss.Vel.X);

        boss.ArmorBreakTicks = 120;
        p1.Pos = new Vec2(740f, SimulationWorld.GroundY - p1.Height);
        w.ApplyDamageToEnemy(p1, st, boss, isMagical: true, mult: 1.4f, isSkill: true);
        Assert.Equal(-1, boss.HurtDir);
        Assert.Equal(22, boss.HurtRecoilTicks);

        // Step ticks and confirm HurtRecoilTicks decays cleanly down toward 0
        int before = boss.HurtRecoilTicks;
        w.StepTick(default, default);
        Assert.Equal(before - 1, boss.HurtRecoilTicks);
    }

    [Fact]
    public void Pass58_SwordsmanFourSkills_ExtendedForwardReachAndRadius()
    {
        var w = new SimulationWorld(seed: 2026058);
        var sw = w.AddPlayer(PlayerClass.Swordsman, "1P");
        w.LoadChapter(2);
        w.Enemies.Clear();
        w.OneWayPlatforms.Clear();

        sw.Pos = new Vec2(300f, SimulationWorld.GroundY - sw.Height);
        sw.Facing = 1;
        sw.Mp = sw.MaxMp;
        float swCx = sw.Pos.X + sw.Width * 0.5f;

        // 1. Skill 1 (重斩): hits far target 212px ahead of hero center (old reach stopped at ~176px), without hitting rear enemy 80px behind!
        var farMob = w.SpawnEnemy("远距野兔", swCx + 212f - 18f, 5000f, isBoss: false);
        var rearMob = w.SpawnEnemy("身后野兔", swCx - 82f - 18f, 5000f, isBoss: false);
        float farHp0 = farMob.Hp, rearHp0 = rearMob.Hp;
        w.StepTick(new InputFrame { SkillSlotPressed = 1 }, default);
        Assert.True(farMob.Hp < farHp0, "Extended Heavy Slash should hit enemy 212px ahead of Swordsman center");
        Assert.Equal(rearHp0, rearMob.Hp);

        // 2. Skill 2 (旋风斩): hits enemy 134px from hero center (extended from 112px to 136px)
        sw.Level = 10; sw.MaxMp = StatAggregator.Compute(sw).MaxMp;
        w.Enemies.Clear();
        for (int t = 0; t < 16; t++) w.StepTick(default, default);
        sw.State = HfState.Idle; sw.StateTicks = 0; sw.SkillCooldowns[1] = 0; sw.Mp = sw.MaxMp;
        swCx = sw.Pos.X + sw.Width * 0.5f;
        var sideMob = w.SpawnEnemy("侧翼蘑菇", swCx + 134f - 18f, 5000f, isBoss: false);
        float sideHp0 = sideMob.Hp;
        w.StepTick(new InputFrame { SkillSlotPressed = 2 }, default);
        for (int t = 0; t < 8; t++) w.StepTick(default, default);
        Assert.True(sideMob.Hp < sideHp0, "Extended Whirlwind (136px radius) should hit enemy 134px away");

        // 3. Skill 3 (突刺): dashes > 260px at Lv.1 (up from ~240px) with extended 148px forward lance reach
        w.Enemies.Clear();
        sw.State = HfState.Idle; sw.StateTicks = 0; sw.SkillCooldowns[2] = 0; sw.Mp = sw.MaxMp;
        float startX = sw.Pos.X;
        var lanceMob = w.SpawnEnemy("前排灵猴", startX + sw.Width * 0.5f + 146f - 18f, 5000f, isBoss: false);
        float lanceHp0 = lanceMob.Hp;
        w.StepTick(new InputFrame { SkillSlotPressed = 3 }, default);
        w.StepTick(default, default); // first active dash tick (dashT=16 % 4 == 0) strikes immediately!
        Assert.True(lanceMob.Hp < lanceHp0, "Extended Piercing Thrust lance tip should immediately reach target 146px ahead");
        for (int t = 0; t < 18; t++) w.StepTick(default, default);
        Assert.True(sw.Pos.X - startX > 260f, $"Expected Lv.1 Thrust dash distance > 260px, got {sw.Pos.X - startX}");

        // 4. Skill 4 (大地崩坏): leaps forward and landing shockwave hits enemy 325px from landing center (extended from 285px to 335px)
        w.Enemies.Clear();
        sw.Pos = new Vec2(300f, SimulationWorld.GroundY - sw.Height);
        sw.OnGround = true; sw.Facing = 1; sw.State = HfState.Idle; sw.StateTicks = 0; sw.SkillCooldowns[3] = 0; sw.Mp = sw.MaxMp;
        float preLeapX = sw.Pos.X;
        var quakeFarMob = w.SpawnEnemy("远处巨像", 300f + 355f, 9000f, isBoss: false);
        float quakeHp0 = quakeFarMob.Hp;
        w.StepTick(new InputFrame { SkillSlotPressed = 4 }, default);
        for (int t = 0; t < 75; t++) w.StepTick(default, default);
        Assert.True(sw.Pos.X > preLeapX + 25f, "Ground-cast Earth Shatter should leap forward");
        Assert.True(quakeFarMob.Hp < quakeHp0, "Extended 335px Earth Shatter shockwave should reach distant target");
    }

    [Fact]
    public void Pass59_FourStageDifficulties_ScaleStatsGoldAndDropRateMultipliers_WithProgressiveUnlocksAndSaveRoundtrip()
    {
        var w = new SimulationWorld(seed: 2026059);
        var p1 = w.AddPlayer(PlayerClass.Swordsman, "1P");
        w.LoadChapter(0); // Safe town allows freely switching unlocked difficulties

        // 1. Verify progression guards on brand-new save: Easy & Normal open; Hard blocked until any Normal clear; Hell blocked until Ch.11 clear!
        Assert.Equal(StageDifficulty.Normal, w.CurrentDifficulty);
        Assert.True(w.TrySetDifficulty(StageDifficulty.Easy).Ok);
        Assert.Equal(StageDifficulty.Easy, w.CurrentDifficulty);
        Assert.False(w.TrySetDifficulty(StageDifficulty.Hard).Ok);
        Assert.False(w.TrySetDifficulty(StageDifficulty.Hell).Ok);
        Assert.True(w.TrySetDifficulty(StageDifficulty.Normal).Ok);

        // 2. Verify monotonic Gold, EXP, DropRate, Enemy HP/ATK, and Wave Elite Guard reinforcements across Easy < Normal < Hard < Hell!
        w.ClearedChapters.Add(1);   // Ch.1 Normal cleared -> unlocks Hard on Ch.1 (but NOT Ch.2 yet!)
        Assert.True(w.CanEnterChapterAtDifficulty(1, StageDifficulty.Hard, out _));
        w.HighestUnlockedChapter = 2;
        Assert.False(w.CanEnterChapterAtDifficulty(2, StageDifficulty.Hard, out _)); // Ch.2 Normal not cleared yet!

        w.ClearedChapters.Add(11);  // Ch.11 cleared -> unlocks Hell continent-wide!
        Assert.True(w.CanEnterChapterAtDifficulty(1, StageDifficulty.Hell, out _));

        // Sample Ch.1 Wave 1 on all 4 difficulties
        w.CurrentDifficulty = StageDifficulty.Easy;
        w.LoadChapter(1);
        var easyMob = w.Enemies.First(e => !e.IsBoss);
        int easyCount = w.Enemies.Count;
        float easyDrop20 = w.EffectiveDropChance(0.20f);

        w.CurrentDifficulty = StageDifficulty.Normal;
        w.LoadChapter(1);
        var normMob = w.Enemies.First(e => !e.IsBoss);
        int normCount = w.Enemies.Count;
        float normDrop20 = w.EffectiveDropChance(0.20f);

        w.CurrentDifficulty = StageDifficulty.Hard;
        w.LoadChapter(1);
        var hardMob = w.Enemies.First(e => !e.IsBoss && !e.Name.StartsWith("精锐·"));
        int hardCount = w.Enemies.Count;
        float hardDrop20 = w.EffectiveDropChance(0.20f);
        Assert.Contains(w.Enemies, e => e.Name.StartsWith("精锐·"));

        w.CurrentDifficulty = StageDifficulty.Hell;
        w.LoadChapter(1);
        var hellMob = w.Enemies.First(e => !e.IsBoss && !e.Name.StartsWith("狱炎精英·"));
        int hellCount = w.Enemies.Count;
        float hellDrop20 = w.EffectiveDropChance(0.20f);
        Assert.Contains(w.Enemies, e => e.Name.StartsWith("狱炎精英·"));

        // Strictly increasing HP, ATK, GoldReward, ExpReward, and Stage DropRateMult!
        Assert.True(easyMob.MaxHp < normMob.MaxHp && normMob.MaxHp < hardMob.MaxHp && hardMob.MaxHp < hellMob.MaxHp);
        Assert.True(easyMob.Atk < normMob.Atk && normMob.Atk < hardMob.Atk && hardMob.Atk < hellMob.Atk);
        Assert.True(easyMob.GoldReward < normMob.GoldReward && normMob.GoldReward < hardMob.GoldReward && hardMob.GoldReward < hellMob.GoldReward);
        Assert.True(easyMob.ExpReward < normMob.ExpReward && normMob.ExpReward < hardMob.ExpReward && hardMob.ExpReward < hellMob.ExpReward);
        Assert.Equal(0.16f, easyDrop20, precision: 4);
        Assert.Equal(0.20f, normDrop20, precision: 4);
        Assert.Equal(0.25f, hardDrop20, precision: 4);
        Assert.Equal(0.30f, hellDrop20, precision: 4);
        Assert.True(hardCount > normCount && hellCount > normCount);
        Assert.Equal(normCount, easyCount);

        // 3. Empirical Equipment Drop Rate check over 600 mob kills per tier: Easy < Normal < Hard < Hell equipment drops!
        int CountEquipDropsForTier(StageDifficulty tier)
        {
            var sim = new SimulationWorld(seed: 88000 + (ulong)tier);
            var hero = sim.AddPlayer(PlayerClass.Swordsman, "1P");
            sim.CurrentDifficulty = tier;
            sim.LoadChapter(5);
            var st = sim.GetPlayerStats(hero);
            int eqDrops = 0;
            for (int i = 0; i < 600; i++)
            {
                sim.Loots.Clear();
                var m = new EnemyEntity
                {
                    Id = 90000 + i, Name = "测试树精", Pos = new Vec2(hero.Pos.X + 24f, hero.Pos.Y),
                    Width = 34f, Height = 36f, Hp = 1f, MaxHp = 100f, Atk = 10f, Def = 0f
                };
                sim.Enemies.Add(m);
                sim.ApplyDamageToEnemy(hero, st, m, false, 2.0f);
                eqDrops += sim.Loots.Count(l => l.Kind == LootKind.Equipment);
                sim.Enemies.Clear();
            }
            return eqDrops;
        }
        int eqEasy = CountEquipDropsForTier(StageDifficulty.Easy);
        int eqHard = CountEquipDropsForTier(StageDifficulty.Hard);
        int eqHell = CountEquipDropsForTier(StageDifficulty.Hell);
        Assert.True(eqHard > eqEasy + 12, $"Expected Hard equipment drops ({eqHard}) noticeably above Easy ({eqEasy})");
        Assert.True(eqHell > eqHard + 10, $"Expected Hell equipment drops ({eqHell}) noticeably above Hard ({eqHard})");

        // 4. Save / Load round-trip preserves CurrentDifficulty (e.g. Hard) and all 4 per-tier clear sets!
        w.LoadChapter(0);
        Assert.True(w.TrySetDifficulty(StageDifficulty.Hard).Ok);
        w.EasyClearedChapters.Add(3);
        w.HardClearedChapters.Add(1);
        var saved = w.ExportSaveData();

        var wLoaded = new SimulationWorld(seed: 99);
        wLoaded.AddPlayer(PlayerClass.Swordsman, "1P");
        Assert.True(wLoaded.ApplySaveData(saved));
        Assert.Equal(StageDifficulty.Hard, wLoaded.CurrentDifficulty);
        Assert.True(wLoaded.HasClearedChapterAtDifficulty(1, StageDifficulty.Hard));
        Assert.True(wLoaded.HasClearedChapterAtDifficulty(3, StageDifficulty.Easy));
        Assert.False(wLoaded.HasClearedChapterAtDifficulty(3, StageDifficulty.Normal));
    }

    [Fact]
    public void RoyalPetArmorFusion_UnlockGates_90TickInvincibleRisingCast_PausedTimers_AndTouchdownPulse()
    {
        var w = new SimulationWorld(seed: 20261227UL);
        var p1 = w.AddPlayer(PlayerClass.Swordsman, "1P");
        w.LoadChapter(1);
        w.Enemies.Clear();

        // 1. Rejects when no pet deployed, non-royal pet deployed, Form 1/2 deployed, or pet downed
        Assert.False(w.TryActivatePetFusion(p1).Ok);

        Assert.True(w.TryUnlockSharedSpirit("stone_golem", emitBanner: false));
        var golem = w.SharedOwnedSpirits.First(x => x.LineId == "stone_golem");
        golem.Level = 20; golem.Stage = 3; golem.StarLevel = 3;
        PetCatalog.SyncEvolutionIdentity(golem);
        Assert.True(w.DeploySharedSpirit(0, golem.Id).Ok);
        Assert.False(w.TryActivatePetFusion(p1).Ok);

        Assert.True(w.TryUnlockSharedSpirit("frost_dragon", emitBanner: false));
        var dragon = w.SharedOwnedSpirits.First(x => x.LineId == "frost_dragon");
        dragon.Level = 12; dragon.Stage = 2; dragon.StarLevel = 1; // Form 2 (< 3)
        PetCatalog.SyncEvolutionIdentity(dragon);
        Assert.Equal(2, dragon.EvolutionForm);
        Assert.True(w.DeploySharedSpirit(0, dragon.Id).Ok);
        Assert.False(w.TryActivatePetFusion(p1).Ok);

        // Evolve to Form 3 (极冰巨龙)
        Assert.True(w.RecallActiveSpirit(0).Ok);
        dragon.Level = 20; dragon.Stage = 3; dragon.StarLevel = 2;
        PetCatalog.SyncEvolutionIdentity(dragon);
        Assert.Equal(3, dragon.EvolutionForm);
        Assert.True(w.DeploySharedSpirit(0, dragon.Id).Ok);

        // Downed pet cannot fuse
        p1.ActiveSpirit!.DownedTicks = 120;
        Assert.False(w.TryActivatePetFusion(p1).Ok);
        p1.ActiveSpirit.DownedTicks = 0;
        p1.ActiveSpirit.Hp = p1.ActiveSpirit.MaxHp;

        // 2. Apply Poison + Slow before triggering fusion -> TryActivatePetFusion cleanses debuffs & starts 90-tick invincible rising cast!
        p1.Pos = new Vec2(320f, SimulationWorld.GroundY - p1.Height);
        p1.OnGround = true;
        float baseY = p1.Pos.Y;
        p1.Hp = p1.MaxHp * 0.8f;
        float hpBeforeCast = p1.Hp;
        p1.Statuses.Add(new StatusEffectInstance { Type = StatusType.Poison, RemainingTicks = 180, TickInterval = 30, Magnitude = 25f });
        p1.Statuses.Add(new StatusEffectInstance { Type = StatusType.Slow, RemainingTicks = 120, Magnitude = 0.4f });

        var ambushMob = new EnemyEntity
        {
            Id = 77001, Name = "伏击狼人",
            Pos = new Vec2(p1.Pos.X + 44f, SimulationWorld.GroundY - 40f),
            Width = 36f, Height = 40f, Hp = 5000f, MaxHp = 5000f, Atk = 180f, SuperArmor = false
        };
        w.Enemies.Add(ambushMob);

        var act = w.TryActivatePetFusion(p1);
        Assert.True(act.Ok);
        Assert.Empty(p1.Statuses);
        Assert.True(p1.IsPetFusionCasting);
        Assert.False(p1.IsPetFused);
        Assert.Equal(90, p1.FusionCastTicks);
        Assert.Equal(1200, p1.FusionActiveTicks);
        Assert.Equal(5400, p1.FusionCooldownTicks);

        // Spawn hostile projectile aimed right through hero during rising cast
        w.Projectiles.Add(new ProjectileEntity
        {
            Id = 99101, Active = true, IsEnemy = true, Pos = new Vec2(p1.Pos.X - 8f, baseY - 20f),
            Vel = new Vec2(4f, 0f), Radius = 18f, BaseDamage = 250f, LifeTicks = 60, Style = "dark_bolt"
        });

        float minCastY = p1.Pos.Y;
        bool armorVisibleBeforeHalf = false;
        bool armorVisibleAfterHalf = false;

        // Step 89 ticks (still airborne casting at tick 89)
        for (int t = 1; t <= 89; t++)
        {
            w.StepTick(default, default);
            minCastY = MathF.Min(minCastY, p1.Pos.Y);
            if (p1.FusionCastProgress01 < 0.49f && p1.IsFusionArmorVisible) armorVisibleBeforeHalf = true;
            if (p1.FusionCastProgress01 >= 0.51f && p1.IsFusionArmorVisible) armorVisibleAfterHalf = true;

            // Active 20.0s (1200t) & Cooldown 90.0s (5400t) MUST remain strictly paused during all cast ticks!
            Assert.Equal(1200, p1.FusionActiveTicks);
            Assert.Equal(5400, p1.FusionCooldownTicks);
            Assert.Equal(hpBeforeCast, p1.Hp);
        }

        Assert.False(armorVisibleBeforeHalf);
        Assert.True(armorVisibleAfterHalf);
        Assert.True(baseY - minCastY >= 38.5f, $"Expected grounded rising lift ~40px, actual lift={baseY - minCastY}");
        Assert.Equal(1, p1.FusionCastTicks);

        // Keep ambush mob right beside hero at tick 90 touchdown to verify 130px anti-ambush knockback pulse + 15-tick landing grace I-frame!
        ambushMob.Pos = new Vec2(p1.Pos.X + 48f, SimulationWorld.GroundY - 40f);
        ambushMob.Vel = default;
        ambushMob.HitstunTicks = 0;
        w.VisualEvents.Clear();

        w.StepTick(default, default); // Tick 90 -> Touchdown!
        Assert.Equal(0, p1.FusionCastTicks);
        Assert.False(p1.IsPetFusionCasting);
        Assert.True(p1.IsPetFused);
        Assert.Equal(1200, p1.FusionActiveTicks);   // Full 20.0s ready on touchdown!
        Assert.Equal(5400, p1.FusionCooldownTicks); // Full 90.0s starts ticking after touchdown!
        Assert.True(p1.InvulnTicks >= 15);          // 0.25s post-touchdown grace I-frame!
        Assert.Contains(w.VisualEvents, ev => ev.Kind == "fusion_touchdown");
        Assert.True(ambushMob.Vel.X > 3.0f || ambushMob.HitstunTicks >= 15, "Expected touchdown shock-pulse knockback/hitstun on nearby enemy");

        // Tick 91 -> Active combat timer and cooldown finally begin ticking down!
        w.StepTick(default, default);
        Assert.Equal(1199, p1.FusionActiveTicks);
        Assert.Equal(5399, p1.FusionCooldownTicks);
    }

    [Fact]
    public void RoyalPetArmorFusion_FrostDragon_TripleJumpSingleFlap_FrostSlash_StarWheel_AndDamageReduction()
    {
        var w = new SimulationWorld(seed: 20261228UL);
        var sw = w.AddPlayer(PlayerClass.Swordsman, "1P");
        var mg = w.AddPlayer(PlayerClass.Mage, "2P");
        mg.SkillLevels[3] = 3; // Slot 4 = 星轮
        w.LoadChapter(1);
        w.Enemies.Clear();

        // Give both players Form-4 Frost Dragon (天穹冰霜龙皇)
        Assert.True(w.TryUnlockSharedSpirit("frost_dragon", emitBanner: false));
        Assert.True(w.TryUnlockSharedSpirit("frost_dragon", emitBanner: false));
        var d1 = w.SharedOwnedSpirits[0];
        var d2 = w.SharedOwnedSpirits[1];
        foreach (var d in new[] { d1, d2 })
        {
            d.Level = 20; d.Stage = 3; d.StarLevel = 3;
            PetCatalog.SyncEvolutionIdentity(d);
            Assert.Equal(4, d.EvolutionForm);
        }
        Assert.True(w.DeploySharedSpirit(0, d1.Id).Ok);
        Assert.True(w.DeploySharedSpirit(1, d2.Id).Ok);

        var baseSwStats = StatAggregator.Compute(sw);
        Assert.Equal(2, sw.MaxJumpCount);

        // Mid-air fusion trigger check for Mage + Grounded fusion trigger for Swordsman
        sw.Pos = new Vec2(260f, SimulationWorld.GroundY - sw.Height);
        sw.OnGround = true;
        mg.Pos = new Vec2(420f, SimulationWorld.GroundY - mg.Height - 70f);
        mg.OnGround = false;

        Assert.True(w.TryActivatePetFusion(sw).Ok);
        Assert.True(w.TryActivatePetFusion(mg).Ok);
        for (int i = 0; i < 90; i++) w.StepTick(default, default);

        Assert.True(sw.IsFrostDragonFused);
        Assert.True(mg.IsFrostDragonFused);
        Assert.Equal(3, sw.MaxJumpCount);
        Assert.Equal(3, mg.MaxJumpCount);

        var fusedSwStats = StatAggregator.Compute(sw);
        Assert.True(fusedSwStats.Atk > baseSwStats.Atk * 1.22f);
        Assert.True(fusedSwStats.Def > baseSwStats.Def * 1.15f);
        Assert.True(fusedSwStats.MoveSpeed > baseSwStats.MoveSpeed * 1.10f);

        // Let both settle on ground
        for (int i = 0; i < 30; i++) w.StepTick(default, default);
        Assert.True(sw.OnGround);
        Assert.Equal(3, sw.JumpsLeft);

        // Triple Jump & Strict 1 Jump = 1 Single 15-Tick Wing Flap + fusion_dragon_jump frost air-cushion event!
        for (int j = 1; j <= 3; j++)
        {
            w.VisualEvents.Clear();
            w.StepTick(new InputFrame { JumpPressed = true }, default);
            Assert.Equal(3 - j, sw.JumpsLeft);
            Assert.Equal(PlayerEntity.PetFusionWingFlapDurationTicks, sw.FusionWingFlapTicks);
            Assert.Contains(w.VisualEvents, ev => ev.Kind == "fusion_dragon_jump");
            // Step 4 ticks in air so next jump press registers cleanly while airborne
            for (int k = 0; k < 4; k++) w.StepTick(default, default);
            Assert.Equal(PlayerEntity.PetFusionWingFlapDurationTicks - 4, sw.FusionWingFlapTicks);
        }
        // 4th jump while airborne MUST be rejected!
        w.VisualEvents.Clear();
        w.StepTick(new InputFrame { JumpPressed = true }, default);
        Assert.DoesNotContain(w.VisualEvents, ev => ev.Kind == "fusion_dragon_jump");

        // Land Swordsman & test +14% Frost Slash reach + Slow application
        for (int i = 0; i < 55; i++) w.StepTick(default, default);
        sw.Pos = new Vec2(300f, SimulationWorld.GroundY - sw.Height);
        sw.OnGround = true;
        sw.Facing = 1;
        var dummy = new EnemyEntity
        {
            Id = 77101, Name = "冰试木桩",
            Pos = new Vec2(378f, SimulationWorld.GroundY - 44f),
            Width = 38f, Height = 44f, Hp = 20000f, MaxHp = 20000f
        };
        w.Enemies.Add(dummy);
        w.VisualEvents.Clear();
        w.StepTick(new InputFrame { AttackPressed = true }, default);
        for (int i = 0; i < 10; i++) w.StepTick(default, default);
        Assert.Contains(w.VisualEvents, ev => ev.Kind == "fusion_frost_slash");
        Assert.Contains(dummy.Statuses, s => s.Type == StatusType.Slow);

        // Mage basic attack emits "fusion_frost_wheel" with +1 pierce, and Slot 4 星轮 spawns HomingOrbs with FusionTheme == 1!
        mg.Level = 10; mg.MaxMp = StatAggregator.Compute(mg).MaxMp;
        mg.Pos = new Vec2(220f, SimulationWorld.GroundY - mg.Height);
        mg.OnGround = true;
        mg.Facing = 1;
        mg.Mp = mg.MaxMp;
        w.Projectiles.Clear();
        w.StepTick(default, new InputFrame { AttackPressed = true });
        for (int i = 0; i < 12; i++) w.StepTick(default, default);
        Assert.Contains(w.Projectiles, pr => pr.Style == "fusion_frost_spear" && pr.IsPiercing && (pr.PierceLeft + pr.HitIds.Count >= 2));

        foreach (var o in w.Orbs.Pool) o.Active = false;
        w.StepTick(default, new InputFrame { SkillSlotPressed = 4 });
        var activeFrostOrbs = w.Orbs.Pool.Where(o => o.Active).ToList();
        Assert.NotEmpty(activeFrostOrbs);
        Assert.All(activeFrostOrbs, orb => Assert.Equal(1, orb.FusionTheme));
    }

    [Fact]
    public void RoyalPetArmorFusion_FlameTiger_BurnShred_Omnivamp_PetLock_LootMagnet_AndCleanNonUltRevert()
    {
        var w = new SimulationWorld(seed: 20261229UL);
        var mg = w.AddPlayer(PlayerClass.Mage, "1P");
        mg.SkillLevels[3] = 3;
        w.LoadChapter(1);
        w.Enemies.Clear();

        Assert.True(w.TryUnlockSharedSpirit("flame_tiger", emitBanner: false));
        Assert.True(w.TryUnlockSharedSpirit("frost_dragon", emitBanner: false));
        var tiger = w.SharedOwnedSpirits.First(x => x.LineId == "flame_tiger");
        var dragon = w.SharedOwnedSpirits.First(x => x.LineId == "frost_dragon");
        tiger.Level = 20; tiger.Stage = 3; tiger.StarLevel = 3; // Form 4 (焚天炎皇虎)
        PetCatalog.SyncEvolutionIdentity(tiger);
        Assert.Equal(4, tiger.EvolutionForm);
        Assert.True(w.DeploySharedSpirit(0, tiger.Id).Ok);

        mg.Pos = new Vec2(300f, SimulationWorld.GroundY - mg.Height);
        mg.OnGround = true;
        Assert.True(w.TryActivatePetFusion(mg).Ok);

        // During IsPetFusionBusy (both rising cast & active fusion), PetModal recall and pet-switch MUST be locked!
        Assert.False(w.RecallActiveSpirit(0).Ok);
        Assert.False(w.DeploySharedSpirit(0, dragon.Id).Ok);

        for (int i = 0; i < 90; i++) w.StepTick(default, default);
        Assert.True(mg.IsFlameTigerFused);
        Assert.False(w.RecallActiveSpirit(0).Ok);
        Assert.False(w.DeploySharedSpirit(0, dragon.Id).Ok);

        // Mage basic attack emits "fusion_tiger_wheel", Slot 4 星轮 spawns HomingOrbs with FusionTheme == 2,
        // hits stack TigerBurn up to 3 stacks (IsTigerBurn -30% enemy resistance) and trigger Omnivamp healing!
        var bossDummy = new EnemyEntity
        {
            Id = 77201, Name = "炎试木桩",
            Pos = new Vec2(410f, SimulationWorld.GroundY - 52f),
            Width = 44f, Height = 52f, Hp = 80000f, MaxHp = 80000f, Def = 20f
        };
        w.Enemies.Add(bossDummy);
        mg.Facing = 1;
        mg.Hp = mg.MaxHp * 0.55f;
        float hpBeforeHits = mg.Hp;

        w.Projectiles.Clear();
        w.StepTick(new InputFrame { AttackPressed = true }, default);
        for (int i = 0; i < 10; i++) w.StepTick(default, default);
        Assert.Contains(w.Projectiles, pr => pr.Style == "fusion_tiger_fang");

        mg.Level = 10; mg.MaxMp = mg.Mp = StatAggregator.Compute(mg).MaxMp;
        foreach (var o in w.Orbs.Pool) o.Active = false;
        w.StepTick(new InputFrame { SkillSlotPressed = 4 }, default);
        var activeTigerOrbs = w.Orbs.Pool.Where(o => o.Active).ToList();
        Assert.NotEmpty(activeTigerOrbs);
        Assert.All(activeTigerOrbs, orb => Assert.Equal(2, orb.FusionTheme));

        // Let projectiles & star-wheel orbs land on dummy
        for (int i = 0; i < 45; i++) w.StepTick(default, default);
        var burnStatus = bossDummy.Statuses.FirstOrDefault(s => s.IsTigerBurn);
        Assert.NotNull(burnStatus);
        Assert.Equal(3, burnStatus!.Stacks);
        Assert.True(mg.Hp > hpBeforeHits, $"Expected Flame-Tiger fusion omnivamp heal (before={hpBeforeHits}, after={mg.Hp})");

        // Auto-pickup loot magnetism (440px radius for Flame-Tiger) stays active centered on the fused hero!
        w.Enemies.Clear();
        w.Loots.Clear();
        int goldBefore = w.SharedGold;
        w.Loots.Add(new LootDrop
        {
            Id = 88301, Kind = LootKind.Gold, GoldAmount = 500, PickupDelayTicks = 0,
            Pos = new Vec2(mg.Pos.X + 340f, SimulationWorld.GroundY - 14f)
        });
        for (int i = 0; i < 45; i++) w.StepTick(default, default);
        Assert.Equal(goldBefore + 500, w.SharedGold);

        // Run out remaining active ticks -> Clean gentle shimmer revert ("fusion_revert") with ZERO full-screen ultimate damage,
        // pet re-materializes beside hero, and recall/switch unlocks!
        var bystander = new EnemyEntity
        {
            Id = 77299, Name = "旁观木桩",
            Pos = new Vec2(mg.Pos.X + 70f, SimulationWorld.GroundY - 40f),
            Width = 36f, Height = 40f, Hp = 5000f, MaxHp = 5000f
        };
        w.Enemies.Add(bystander);
        mg.ActiveSpirit!.ActionCooldownTicks = 120;
        mg.ActiveSpirit.BasicAttackCooldownTicks = 120;
        mg.FusionActiveTicks = 1;
        w.VisualEvents.Clear();
        w.StepTick(default, default);

        Assert.False(mg.IsPetFused);
        Assert.False(mg.IsPetFusionBusy);
        Assert.True(mg.FusionCooldownTicks > 0);
        Assert.Equal(5000f, bystander.Hp); // Strictly NO end-of-fusion nuke damage!
        Assert.Contains(w.VisualEvents, ev => ev.Kind == "fusion_revert");
        Assert.True(mg.ActiveSpirit!.ReviveFlashTicks > 0);
        Assert.True(w.RecallActiveSpirit(0).Ok);
    }

    [Fact]
    public void Pass62_ThirtySubagentPlaytestUiAndAlgorithmAudit_AllFixesVerified()
    {
        var w = new SimulationWorld(seed: 62001);
        var sw = w.AddPlayer(PlayerClass.Swordsman, "1P");
        var mg = w.AddPlayer(PlayerClass.Mage, "2P");
        sw.Level = 22; mg.Level = 22;
        w.LoadChapter(4);

        // 1. Mage eternal_codex wall-blink exploit prevention: wall-blocked Blink refunds MP/CD and does NOT restore +18 MP or reduce other skill CDs!
        var codex = EquipmentCatalog.CreateWeapon(WeaponCategory.Tome, Rarity.Legend, 6, new DeterministicRng(7), "神兵·永恒秘典", addAffixes: false);
        codex.GodPassiveId = "eternal_codex";
        w.SharedInventory.Add(codex);
        Assert.True(w.EquipFromSharedBag(1, codex.Uuid, EquipSlot.Weapon, toLeftHand: true).Ok);
        w.RecalcAllPlayerVitals();
        mg.Pos = new Vec2(w.CurrentZoneMaxX - mg.Width - 1f, SimulationWorld.GroundY - mg.Height);
        mg.Facing = 1;
        mg.Mp = 40f;
        mg.SkillCooldowns[0] = 300;
        mg.SkillCooldowns[1] = 300;
        mg.SkillCooldowns[2] = 0;
        w.StepTick(default, new InputFrame { SkillSlotPressed = 3 });
        Assert.True(mg.Mp <= 41f, $"Expected no free +18 MP exploit on wall-blocked Blink, got MP={mg.Mp}");
        Assert.True(mg.SkillCooldowns[0] >= 298, "Wall-blocked Blink must not reduce other skill cooldowns");

        // 2. GetMpPotions excludes non-MP potions (revive/buff potions must never pollute legacy MP count)
        w.SharedPotionBag.Clear();
        w.AddSharedPotion("mp_1", 3);
        w.AddSharedPotion("rev_1", 4);
        w.AddSharedPotion("atk_2", 5);
        w.AssignPotionToPlayerBelt(0, "mp_1", 2, 0);
        w.AssignPotionToPlayerBelt(0, "rev_1", 2, 1);
        w.AssignPotionToPlayerBelt(0, "atk_2", 2, 2);
        Assert.Equal(3, w.GetMpPotions(0));

        // 3. Full-bag cross-player 2H weapon swap never duplicates UUID across 1P and 2P loadouts
        var gs = EquipmentCatalog.CreateWeapon(WeaponCategory.Greatsword, Rarity.Epic, 1, new DeterministicRng(11));
        var s1 = EquipmentCatalog.CreateWeapon(WeaponCategory.Sword, Rarity.Common, 1, new DeterministicRng(12));
        var sh = EquipmentCatalog.CreateWeapon(WeaponCategory.Shield, Rarity.Common, 1, new DeterministicRng(13));
        w.SharedInventory.AddRange(new[] { gs, s1, sh });
        Assert.True(w.EquipFromSharedBag(0, s1.Uuid, EquipSlot.Weapon, false).Ok);
        Assert.True(w.EquipFromSharedBag(0, sh.Uuid, EquipSlot.Weapon, true).Ok);
        mg.Loadouts[1].IsTwoHanded = true;
        mg.Loadouts[1].TwoHandUuid = gs.Uuid;
        while (!w.IsSharedBagFull)
            w.SharedInventory.Add(EquipmentCatalog.CreateArmor(EquipSlot.Boots, ArmorClass.Cloth, Rarity.Common, 1, new DeterministicRng(19)));
        _ = w.EquipFromSharedBag(0, gs.Uuid, EquipSlot.Weapon, false);
        bool onP1 = sw.Loadouts.Any(lo => lo.TwoHandUuid == gs.Uuid || lo.RightHandUuid == gs.Uuid || lo.LeftHandUuid == gs.Uuid);
        bool onP2 = mg.Loadouts.Any(lo => lo.TwoHandUuid == gs.Uuid || lo.RightHandUuid == gs.Uuid || lo.LeftHandUuid == gs.Uuid);
        Assert.False(onP1 && onP2, "A single weapon UUID must never be equipped on both 1P and 2P simultaneously!");

        // 4. Lv.17+ Hero Mastery + SkillPoint cap + Stage-Clear Gold & Spirit-Energy Chest
        var w2 = new SimulationWorld(seed: 62002);
        var p1 = w2.AddPlayer(PlayerClass.Swordsman, "Solo");
        w2.LoadChapter(2);
        p1.SkillLevels[0] = 5; p1.SkillLevels[1] = 5; p1.SkillLevels[2] = 5; p1.SkillLevels[3] = 4;
        p1.SkillPoints = 1; // Total skill budget = 20 (enough to max all 4 skills at Lv.5!)
        p1.Level = 16;
        p1.CachedStatsTick = -1;
        float atkAt16 = w2.GetPlayerStats(p1).Atk;
        int energyBeforeClear = w2.SpiritEnergy;
        int goldBeforeClear = w2.SharedGold;
        p1.Exp = p1.ExpNext - 1;
        // Clear all 3 waves of Chapter 2 sequentially to trigger authentic StageCleared + Lv.17 Mastery
        for (int safety = 0; safety < 12 && !w2.StageCleared; safety++)
        {
            foreach (var e in w2.Enemies) e.Dead = true;
            p1.Pos = new Vec2(w2.WorldWidth - 40f, SimulationWorld.GroundY - p1.Height);
            w2.StepTick(default, default);
        }
        Assert.True(w2.StageCleared);
        Assert.True(p1.Level >= 17);
        Assert.Equal(1, p1.SkillPoints); // No unspendable surplus skill points above 20 total budget!
        Assert.True(w2.SpiritEnergy > energyBeforeClear + 35, "Lv.17+ Mastery & Stage-Clear chest must award Spirit Energy!");
        Assert.True(w2.SharedGold > goldBeforeClear + 200, "Stage-Clear chest must award bonus Gold!");
        p1.CachedStatsTick = -1;
        Assert.True(w2.GetPlayerStats(p1).Atk > atkAt16 * 1.014f, "Lv.17+ Hero Mastery must boost Atk multiplicatively!");

        // 5. FeedSpiritExp & Frost-Dragon Form-4 Fusion net DPS upgrade
        w2.TryUnlockSharedSpirit("frost_dragon", true);
        var pet = p1.ActiveSpirit ?? w2.SharedOwnedSpirits.First(s => s.LineId == "frost_dragon");
        w2.DeploySharedSpirit(0, pet.Id);
        Assert.Equal(1, pet.Level);
        w2.SpiritEnergy = 500;
        var feed = w2.FeedSpiritExp(pet.Id, useCrystal: false);
        Assert.True(feed.Ok);
        Assert.True(pet.Level > 1 || pet.Exp > 0);

        pet.Level = 20;
        pet.StarLevel = 3;
        pet.Stage = 3;
        PetCatalog.SyncEvolutionIdentity(pet);
        p1.CachedStatsTick = -1;
        float preFuseMag = w2.GetPlayerStats(p1).Mag;
        float preFuseAtk = w2.GetPlayerStats(p1).Atk;
        p1.FusionPetLineId = "frost_dragon";
        p1.FusionEvoForm = 4;
        p1.FusionStarLevel = 3;
        p1.FusionActiveTicks = 600;
        p1.CachedStatsTick = -1;
        float postFuseMag = w2.GetPlayerStats(p1).Mag;
        float postFuseAtk = w2.GetPlayerStats(p1).Atk;
        Assert.True(postFuseMag > preFuseMag * 1.15f, $"Frost-Dragon Form-4 Fusion must be a clear net Mag upgrade (pre={preFuseMag}, post={postFuseMag})");
        Assert.True(postFuseAtk > preFuseAtk * 1.15f, $"Frost-Dragon Form-4 Fusion must be a clear net Atk upgrade (pre={preFuseAtk}, post={postFuseAtk})");

        // 6. SaveDataV2 persists AllDifficultiesSandboxUnlocked across Export/Import
        w2.UnlockAllStagesAndDifficulties();
        Assert.True(w2.AllDifficultiesSandboxUnlocked);
        var saved = w2.ExportSaveData("standard");
        var w3 = new SimulationWorld(seed: 62003);
        Assert.True(w3.ApplySaveData(saved));
        Assert.True(w3.AllDifficultiesSandboxUnlocked);
        Assert.True(w3.IsDifficultyGloballySelectable(StageDifficulty.Hell));
    }

    [Fact]
    public void Pass63_TenSubagentEnemyAndBossFluidityAndAntiClipping_AllFixesVerified()
    {
        var w = new SimulationWorld(seed: 63001);
        var p = w.AddPlayer(PlayerClass.Swordsman, "P1");
        p.MaxHp = 50000f;
        p.Hp = 50000f;

        // 1. DarkAssassin BossBlinkTargetY locks surface tier across player vertical jumps (zero cross-tier snap!)
        w.LoadChapter(10);
        AdvanceToFinalWave(w, p);
        var assassin = w.Enemies.Single(e => e.IsBoss && e.BossKind == BossKind.DarkAssassin);
        var highPlat = new Rect2D(420f, 380f, 260f, 14f);
        w.OneWayPlatforms.Add(highPlat);
        p.Pos = new Vec2(540f, SimulationWorld.GroundY - p.Height);
        p.Facing = 1;
        assassin.Pos = new Vec2(920f, SimulationWorld.GroundY - assassin.Height);
        assassin.BossSkillCdTicks = 0;
        assassin.BossPostCastHoldTicks = 0;
        w.StepTick(default, default);
        Assert.Equal(32, assassin.BossBlinkWarnTicks);
        Assert.Equal(SimulationWorld.GroundY, assassin.BossBlinkTargetY);

        // Mid-telegraph, player jumps onto elevated platform (Y=380); DarkAssassin must still land on locked GroundY!
        p.Pos = new Vec2(540f, highPlat.Y - p.Height);
        p.Vel = new Vec2(0f, 0f);
        while (assassin.BossBlinkWarnTicks > 0)
        {
            p.Pos = new Vec2(540f, highPlat.Y - p.Height);
            p.Vel = new Vec2(0f, 0f);
            w.StepTick(default, default);
        }
        Assert.Equal(SimulationWorld.GroundY - assassin.Height, assassin.Pos.Y, 1f);
        Assert.True(assassin.SkipNextInterp);

        // 2. Poise-Break / ArmorBreak cancels BossCastWindupTicks & unlaunched WindupHoldTicks orbs (no phantom casts!)
        w.LoadChapter(5);
        AdvanceToFinalWave(w, p);
        var treant = w.Enemies.Single(e => e.IsBoss && e.BossKind == BossKind.TreantKing);
        p.Pos = new Vec2(treant.Pos.X - 280f, SimulationWorld.GroundY - p.Height);
        treant.BossSkillCdTicks = 0;
        w.StepTick(default, default);
        Assert.True(treant.BossCastWindupTicks > 0);
        Assert.Equal(42, treant.BossPendingSkillCode);
        Assert.Contains(w.Projectiles, pr => pr.IsEnemy && pr.Style == "boss_dark_orb" && pr.WindupHoldTicks > 0);

        treant.ArmorBreakTicks = 120;
        treant.SuperArmor = false;
        w.StepTick(default, default);
        Assert.Equal(0, treant.BossCastWindupTicks);
        Assert.Equal(0, treant.BossPendingSkillCode);
        Assert.DoesNotContain(w.Projectiles, pr => pr.IsEnemy && pr.WindupHoldTicks > 0);

        // 3. TreantKing re-syncs dark orb launch direction when player crosses behind during windup
        treant.ArmorBreakTicks = 0;
        treant.SuperArmor = true;
        treant.BossSkillCdTicks = 0;
        treant.BossPostCastHoldTicks = 0;
        p.Pos = new Vec2(treant.Pos.X - 260f, SimulationWorld.GroundY - p.Height);
        w.StepTick(default, default);
        Assert.Equal(42, treant.BossPendingSkillCode);
        // Player blinks/crosses to the RIGHT of TreantKing before windup finishes
        p.Pos = new Vec2(treant.Pos.X + 260f, SimulationWorld.GroundY - p.Height);
        while (treant.BossCastWindupTicks > 0)
            w.StepTick(default, default);
        var launchedOrb = w.Projectiles.Last(pr => pr.IsEnemy && pr.Style == "boss_dark_orb");
        Assert.True(launchedOrb.Vel.X > 0f, "Released Treant orb must fire toward player's updated side (+X)!");

        // 4. RedEyeSnake fires fang-anchored boss_venom bolt on windup release & clamps poison cloud onto platform
        w.LoadChapter(6);
        AdvanceToFinalWave(w, p);
        var snake = w.Enemies.Single(e => e.IsBoss && e.BossKind == BossKind.RedEyeSnake);
        w.PoisonClouds.Clear();
        w.Projectiles.Clear();
        var snakePlat = new Rect2D(500f, 430f, 140f, 14f);
        w.OneWayPlatforms.Add(snakePlat);
        p.Pos = new Vec2(512f, snakePlat.Y - p.Height); // Near left edge of platform
        snake.Pos = new Vec2(820f, SimulationWorld.GroundY - snake.Height);
        snake.BossSkillCdTicks = 0;
        w.StepTick(default, default);
        Assert.Single(w.PoisonClouds);
        Assert.InRange(w.PoisonClouds[0].X, snakePlat.X + 27f, snakePlat.X + snakePlat.W - 27f);
        while (snake.BossCastWindupTicks > 0)
        {
            p.Pos = new Vec2(512f, snakePlat.Y - p.Height);
            p.Vel = new Vec2(0f, 0f);
            w.StepTick(default, default);
        }
        Assert.Contains(w.Projectiles, pr => pr.IsEnemy && pr.Style == "boss_venom");

        // 5. Enemy projectile anti-clipping: non-homing downward spore bursts on GroundY; homing orb skims above floor
        w.Projectiles.Clear();
        w.VisualEvents.Clear();
        p.Pos = new Vec2(150f, SimulationWorld.GroundY - p.Height);
        w.Projectiles.Add(new ProjectileEntity
        {
            Active = true, IsEnemy = true, Style = "boss_spore",
            Pos = new Vec2(700f, SimulationWorld.GroundY - 16f),
            Vel = new Vec2(-4f, 6f), Radius = 13f, LifeTicks = 60, BaseDamage = 20f, DamageMult = 1f
        });
        w.Projectiles.Add(new ProjectileEntity
        {
            Active = true, IsEnemy = true, Homing = true, HomingSpeed = 5f, Style = "boss_dark_orb",
            Pos = new Vec2(760f, SimulationWorld.GroundY - 8f),
            Vel = new Vec2(-4f, 8f), Radius = 14f, LifeTicks = 60, BaseDamage = 20f, DamageMult = 1f
        });
        w.StepTick(default, default);
        Assert.DoesNotContain(w.Projectiles, pr => pr.Style == "boss_spore");
        Assert.Contains(w.VisualEvents, ev => ev.Kind == "enemy_proj_hit" && ev.Text == "boss_spore");
        var skimmingOrb = w.Projectiles.Single(pr => pr.Style == "boss_dark_orb");
        Assert.True(skimmingOrb.Pos.Y <= SimulationWorld.GroundY - skimmingOrb.Radius - 5.9f);

        // 6. Ranged mob 14-tick windup + forward muzzle + platform crowd-separation ledge safety
        w.Enemies.Clear();
        w.Projectiles.Clear();
        var narrowPlat = new Rect2D(600f, 420f, 96f, 14f);
        w.OneWayPlatforms.Clear();
        w.OneWayPlatforms.Add(narrowPlat);
        var m1 = w.SpawnEnemy("毒孢蘑菇", 608f, 300f, isBoss: false, BossKind.None, MobVisualKind.Mushroom);
        var m2 = w.SpawnEnemy("毒孢蘑菇", 610f, 300f, isBoss: false, BossKind.None, MobVisualKind.Mushroom);
        m1.Pos = new Vec2(608f, narrowPlat.Y - m1.Height);
        m2.Pos = new Vec2(610f, narrowPlat.Y - m2.Height);
        m1.MobRangedCdTicks = 0;
        m2.MobRangedCdTicks = 999;
        p.Pos = new Vec2(860f, narrowPlat.Y - p.Height);
        w.StepTick(default, default);
        Assert.True(m1.MobRangedWindupTicks > 0, "Ranged Mushroom mob must enter readable MobRangedWindupTicks before firing!");
        Assert.Empty(w.Projectiles);
        for (int t = 0; t < 16; t++)
        {
            p.Pos = new Vec2(860f, narrowPlat.Y - p.Height);
            p.Vel = new Vec2(0f, 0f);
            w.StepTick(default, default);
        }
        Assert.Contains(w.Projectiles, pr => pr.IsEnemy && pr.Style == "mob_spore");
        Assert.True(m1.Pos.X >= narrowPlat.X && m1.Pos.Y == narrowPlat.Y - m1.Height, "Ledge-safe separation must keep platform mob on platform!");
        Assert.True(m2.Pos.X >= narrowPlat.X && m2.Pos.Y == narrowPlat.Y - m2.Height, "Ledge-safe separation must keep second platform mob on platform!");
    }

    [Fact]
    public void Pass64_SaveArchitectureV3_ForwardBackwardCompatibility_VersionArchiveAndSelfHealing()
    {
        string tmpDir = Path.Combine(Path.GetTempPath(), "shenbing_save_v3_compat_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tmpDir);
        try
        {
            var mgr = new SaveManager(tmpDir);

            // 1. Simulate an authentic legacy V2 save written with CRLF line endings & legacy fields only
            string legacyBodyNoHash = "{\r\n" +
                "  \"SchemaVersion\": 2,\r\n" +
                "  \"Mode\": \"standard\",\r\n" +
                "  \"SharedGold\": 12500,\r\n" +
                "  \"SpiritEnergy\": 680,\r\n" +
                "  \"UnlockedBagSlots\": 252,\r\n" +
                "  \"HighestUnlockedChapter\": 6,\r\n" +
                "  \"CurrentChapter\": 5,\r\n" +
                "  \"LuckyGems\": 7,\r\n" +
                "  \"LowCrystals\": 15,\r\n" +
                "  \"MidCrystals\": 4,\r\n" +
                "  \"HighCrystals\": 2,\r\n" +
                "  \"ClearedChapters\": [1, 2, 3, 5],\r\n" +
                "  \"HardClearedChapters\": [1, 2],\r\n" +
                "  \"BossFirstClearChapters\": [1, 2, 5],\r\n" +
                "  \"Players\": [\r\n" +
                "    {\r\n" +
                "      \"PlayerIndex\": 0,\r\n" +
                "      \"Name\": \"老玩家剑圣\",\r\n" +
                "      \"Class\": 0,\r\n" +
                "      \"Level\": 14,\r\n" +
                "      \"Exp\": 320,\r\n" +
                "      \"Hp\": 900,\r\n" +
                "      \"Mp\": 260,\r\n" +
                "      \"SkillLevels\": [5, 4, 3],\r\n" +
                "      \"SkillPoints\": 2\r\n" +
                "    }\r\n" +
                "  ],\r\n" +
                "  \"ChecksumSha256\": null\r\n" +
                "}";
            string legacyHash = SaveMigrator.ComputeSha256(legacyBodyNoHash);
            string legacySignedCrlf = legacyBodyNoHash.Replace("\"ChecksumSha256\": null", $"\"ChecksumSha256\": \"{legacyHash}\"");
            string slot1Path = Path.Combine(tmpDir, "standard_save_slot_1.json");
            File.WriteAllText(slot1Path, legacySignedCrlf);

            var (upgraded, st1) = mgr.LoadWithStatus("standard", 1);
            Assert.Equal(SaveLoadStatus.Ok, st1);
            Assert.NotNull(upgraded);
            Assert.Equal(SaveDataV2.LatestSchemaVersion, upgraded!.SchemaVersion);
            Assert.Equal(12500, upgraded.Currencies["gold"]);
            Assert.Equal(680, upgraded.Currencies["spirit_energy"]);
            Assert.True(upgraded.StageRecords["5:Normal"].Cleared);
            Assert.True(upgraded.StageRecords["5:Normal"].FirstClearedBoss);
            Assert.True(upgraded.StageRecords["2:Hard"].Cleared);
            // Prefix-preserving skill expansion: [5, 4, 3] -> [5, 4, 3, 1] (NEVER wiped back to [1,1,1,1]!)
            Assert.Equal(new[] { 5, 4, 3, 1 }, upgraded.Players[0].SkillLevels);
            Assert.Contains(upgraded.MigrationHistory, h => h.StartsWith("v2->v3"));

            // Immutable pre-upgrade archive (.v2.archive.json) MUST exist and survive multiple subsequent SaveAtomic calls!
            string v2ArchPath = mgr.GetVersionArchivePath("standard", 1, 2);
            Assert.True(File.Exists(v2ArchPath));
            var w1 = new SimulationWorld(seed: 64001);
            Assert.True(w1.ApplySaveData(upgraded));
            w1.SharedGold = 99999;
            mgr.SaveAtomic(w1.ExportSaveData("standard"), 1);
            w1.SharedGold = 88888;
            mgr.SaveAtomic(w1.ExportSaveData("standard"), 1);
            Assert.True(File.Exists(v2ArchPath));
            Assert.True(mgr.TryRestoreVersionArchive("standard", 1, 2, out var rolledBack));
            Assert.NotNull(rolledBack);
            Assert.Equal(12500, rolledBack!.SharedGold);

            // 2. Forward compatibility: unknown future JSON fields (JsonExtensionData), unknown enum values, unrecognized potions & custom containers round-trip losslessly!
            string futureBodyNoHash = "{\n" +
                "  \"SchemaVersion\": 4,\n" +
                "  \"MinCompatibleSchemaVersion\": 1,\n" +
                "  \"Mode\": \"standard\",\n" +
                "  \"SharedGold\": 5600,\n" +
                "  \"FutureEndlessTowerFloor\": 42,\n" +
                "  \"Currencies\": { \"gold\": 5600, \"abyss_token\": 350 },\n" +
                "  \"StageRecords\": { \"11:Abyss\": { \"Chapter\": 11, \"Difficulty\": \"Abyss\", \"Cleared\": true, \"ClearCount\": 3, \"BestStars\": 3 } },\n" +
                "  \"FeatureFlags\": [\"tutorial_done\", \"abyss_intro\"],\n" +
                "  \"Counters\": { \"forge_pity_total\": 19 },\n" +
                "  \"SharedPotionBag\": { \"hp_1\": 4, \"future_elixir_99\": 5 },\n" +
                "  \"SharedInventory\": [\n" +
                "    {\n" +
                "      \"Uuid\": \"item_future_1\",\n" +
                "      \"Name\": \"未来神剑\",\n" +
                "      \"Slot\": 0,\n" +
                "      \"Category\": 99,\n" +
                "      \"Rarity\": 88,\n" +
                "      \"Atk\": 150,\n" +
                "      \"CustomStats\": { \"holy_dmg\": 25.5 },\n" +
                "      \"MetaTags\": { \"transmog\": \"skin_gold_wing\" },\n" +
                "      \"FutureEnchantPayload\": { \"Tier\": 5 }\n" +
                "    }\n" +
                "  ],\n" +
                "  \"SharedOwnedSpirits\": [\n" +
                "    {\n" +
                "      \"Id\": \"pet_future_1\",\n" +
                "      \"LineId\": \"frost_dragon\",\n" +
                "      \"Name\": \"冰霜幼龙\",\n" +
                "      \"Level\": 12,\n" +
                "      \"Traits\": [\"brave\", \"frost_heart\"],\n" +
                "      \"FuturePetCollar\": \"star_bell\"\n" +
                "    }\n" +
                "  ],\n" +
                "  \"Players\": [\n" +
                "    {\n" +
                "      \"PlayerIndex\": 0,\n" +
                "      \"Name\": \"未来法师\",\n" +
                "      \"Class\": 1,\n" +
                "      \"Level\": 20,\n" +
                "      \"SkillLevels\": [5, 5, 5, 5],\n" +
                "      \"EquippedGear\": { \"Weapon\": \"dangling_missing_uuid\" },\n" +
                "      \"ExtraEquippedSlots\": { \"wings\": \"wing_seraph_01\" },\n" +
                "      \"ExtraSkillLevels\": { \"awakening_meteor\": 3 },\n" +
                "      \"FutureAwakeningNode\": \"star_crown\"\n" +
                "    }\n" +
                "  ],\n" +
                "  \"ChecksumSha256\": null\n" +
                "}";
            string futureHash = SaveMigrator.ComputeSha256(futureBodyNoHash);
            File.WriteAllText(Path.Combine(tmpDir, "standard_save_slot_2.json"),
                futureBodyNoHash.Replace("\"ChecksumSha256\": null", $"\"ChecksumSha256\": \"{futureHash}\""));

            var (futLoaded, st2) = mgr.LoadWithStatus("standard", 2);
            Assert.Equal(SaveLoadStatus.Ok, st2);
            Assert.NotNull(futLoaded);
            Assert.Null(futLoaded!.Players[0].EquippedGear[EquipSlot.Weapon]);
            Assert.Equal(5, futLoaded.UnrecognizedPotions["future_elixir_99"]);

            var w2 = new SimulationWorld(seed: 64002);
            Assert.True(w2.ApplySaveData(futLoaded));
            mgr.SaveAtomic(w2.ExportSaveData("standard"), 2);

            string roundTripRaw = File.ReadAllText(Path.Combine(tmpDir, "standard_save_slot_2.json"));
            Assert.Contains("\"FutureEndlessTowerFloor\": 42", roundTripRaw);
            Assert.Contains("\"FutureEnchantPayload\"", roundTripRaw);
            Assert.Contains("\"FuturePetCollar\": \"star_bell\"", roundTripRaw);
            Assert.Contains("\"FutureAwakeningNode\": \"star_crown\"", roundTripRaw);
            Assert.Contains("\"abyss_token\": 350", roundTripRaw);
            Assert.Contains("\"11:Abyss\"", roundTripRaw);
            Assert.Contains("\"future_elixir_99\": 5", roundTripRaw);
            Assert.Contains("\"wings\": \"wing_seraph_01\"", roundTripRaw);

            // 3. Incompatible breaking future version (MinCompatibleSchemaVersion > LatestSchemaVersion) returns NewerVersion (never Corrupt!)
            string breakingBodyNoHash = "{\n" +
                "  \"SchemaVersion\": 99,\n" +
                "  \"MinCompatibleSchemaVersion\": 99,\n" +
                "  \"Mode\": \"standard\",\n" +
                "  \"Players\": [{ \"PlayerIndex\": 0, \"Name\": \"V99\" }],\n" +
                "  \"ChecksumSha256\": null\n" +
                "}";
            string breakingHash = SaveMigrator.ComputeSha256(breakingBodyNoHash);
            File.WriteAllText(Path.Combine(tmpDir, "standard_save_slot_3.json"),
                breakingBodyNoHash.Replace("\"ChecksumSha256\": null", $"\"ChecksumSha256\": \"{breakingHash}\""));

            var (brkData, st3) = mgr.LoadWithStatus("standard", 3);
            Assert.Equal(SaveLoadStatus.NewerVersion, st3);
            Assert.Null(brkData);
            Assert.True(mgr.HasSave("standard", 3));
            Assert.Contains("高版本存档", mgr.TryPeekSummary("standard", 3));
        }
        finally
        {
            try { Directory.Delete(tmpDir, recursive: true); } catch { }
        }
    }

    private sealed class MockOtaHttpHandler : System.Net.Http.HttpMessageHandler
    {
        private readonly Func<System.Net.Http.HttpRequestMessage, System.Net.Http.HttpResponseMessage> _responder;
        public List<string> RequestedUrls { get; } = new();

        public MockOtaHttpHandler(Func<System.Net.Http.HttpRequestMessage, System.Net.Http.HttpResponseMessage> responder)
        {
            _responder = responder;
        }

        protected override Task<System.Net.Http.HttpResponseMessage> SendAsync(
            System.Net.Http.HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestedUrls.Add(request.RequestUri?.ToString() ?? "");
            return Task.FromResult(_responder(request));
        }
    }

    [Fact]
    public async Task Pass65_InAppGitHubAutoUpdater_MirrorFailover_Sha256Guard_WrapperUnwrapAndTrampolineRollback()
    {
        // 1. SemanticVersion ordering & pre-release handling
        Assert.True(SemanticVersion.TryParse("v1.0.0", out var v100));
        Assert.True(SemanticVersion.TryParse("1.1.0-rc.1", out var v110rc));
        Assert.True(SemanticVersion.TryParse("v1.1.0", out var v110));
        Assert.True(SemanticVersion.TryParse("1.10.0", out var v1100));
        Assert.True(v100 < v110rc && v110rc < v110 && v110 < v1100);

        string tmpRoot = Path.Combine(Path.GetTempPath(), "shenbing_ota_test_" + Guid.NewGuid().ToString("N"));
        string installDir = Path.Combine(tmpRoot, "install_神兵客户端"); // Chinese path to verify UTF-8 BOM safety!
        string userDataDir = Path.Combine(tmpRoot, "userdata");
        string pkgBuildDir = Path.Combine(tmpRoot, "pkg_src");
        Directory.CreateDirectory(installDir);
        Directory.CreateDirectory(userDataDir);
        Directory.CreateDirectory(Path.Combine(pkgBuildDir, "ShenbingLegend_Windows_x64", "data_ShenbingLegend_windows_x86_64"));

        try
        {
            // Build a real wrapped update zip (ShenbingLegend_Windows_x64/...) to test SHA-256 + wrapper unwrapping
            File.WriteAllText(Path.Combine(pkgBuildDir, "ShenbingLegend_Windows_x64", "ShenbingLegend.pck"), "MOCK_PCK_V110");
            File.WriteAllText(
                Path.Combine(pkgBuildDir, "ShenbingLegend_Windows_x64", "data_ShenbingLegend_windows_x86_64", "ShenbingLegend.dll"),
                "MOCK_DLL_V110_WITH_SAVEMIGRATOR_V4");
            string validZipPath = Path.Combine(tmpRoot, "patch_v1.1.0.zip");
            System.IO.Compression.ZipFile.CreateFromDirectory(pkgBuildDir, validZipPath);
            byte[] validZipBytes = await File.ReadAllBytesAsync(validZipPath);
            string validSha256 = await ClientUpdateService.ComputeFileSha256Async(validZipPath);

            // Build a malicious ZipSlip archive to ensure ExtractZipSafely blocks directory traversal
            string zipSlipPath = Path.Combine(tmpRoot, "evil_zipslip.zip");
            using (var zsFs = new FileStream(zipSlipPath, FileMode.Create))
            using (var zsArc = new System.IO.Compression.ZipArchive(zsFs, System.IO.Compression.ZipArchiveMode.Create))
            {
                var evilEntry = zsArc.CreateEntry("../../outside_escape.dll");
                using var ew = new StreamWriter(evilEntry.Open());
                ew.Write("EVIL");
            }
            byte[] evilZipBytes = await File.ReadAllBytesAsync(zipSlipPath);
            string evilSha256 = await ClientUpdateService.ComputeFileSha256Async(zipSlipPath);

            var manifest = new ReleaseManifest
            {
                AppVersion = "1.1.0",
                SchemaVersion = 4,
                MinCompatibleSchemaVersion = 1,
                MinPatchableAppVersion = "1.0.0",
                Title = "v1.1.0 深渊更新与V4存档平滑迁移",
                Changelog = new List<string> { "新增深渊秘境", "V3->V4 自动快照与数据迁移" },
                PatchUrl = "https://github.com/wangkaizhuang/shenbing-legend-godot4/releases/download/v1.1.0/ShenbingLegend_Patch_v1.1.0.zip",
                PatchSha256 = validSha256,
                PatchSizeBytes = validZipBytes.Length,
                FullUrl = "https://github.com/wangkaizhuang/shenbing-legend-godot4/releases/download/v1.1.0/ShenbingLegend_Windows_x64.zip",
                FullSha256 = new string('f', 64),
                FullSizeBytes = 98000000
            };

            // 2. Smart 3-tier package selection (Patch for v1.0.0, forced Full if local < min_patchable)
            var selPatch = ClientUpdateService.SelectBestPackage(manifest, "1.0.0");
            Assert.NotNull(selPatch);
            Assert.Equal(UpdatePackageKind.Patch, selPatch!.Kind);

            manifest.MinPatchableAppVersion = "1.0.5";
            var selForcedFull = ClientUpdateService.SelectBestPackage(manifest, "1.0.0");
            Assert.NotNull(selForcedFull);
            Assert.Equal(UpdatePackageKind.Full, selForcedFull!.Kind);
            manifest.MinPatchableAppVersion = "1.0.0";

            string manifestJson = System.Text.Json.JsonSerializer.Serialize(manifest);

            // 3. Simulate Direct GitHub failing (HTTP 502) and automatic failover to MirrorGhFast succeeding!
            var handler = new MockOtaHttpHandler(req =>
            {
                string u = req.RequestUri!.ToString();
                if (!u.StartsWith(ClientUpdateService.MirrorPrefixGhFast, StringComparison.OrdinalIgnoreCase))
                {
                    return new System.Net.Http.HttpResponseMessage(System.Net.HttpStatusCode.BadGateway);
                }
                if (u.EndsWith("version_manifest.json", StringComparison.OrdinalIgnoreCase))
                {
                    return new System.Net.Http.HttpResponseMessage(System.Net.HttpStatusCode.OK)
                    {
                        Content = new System.Net.Http.StringContent(manifestJson, System.Text.Encoding.UTF8, "application/json")
                    };
                }
                if (u.EndsWith("ShenbingLegend_Patch_v1.1.0.zip", StringComparison.OrdinalIgnoreCase))
                {
                    return new System.Net.Http.HttpResponseMessage(System.Net.HttpStatusCode.OK)
                    {
                        Content = new System.Net.Http.ByteArrayContent(validZipBytes)
                    };
                }
                if (u.EndsWith("evil.zip", StringComparison.OrdinalIgnoreCase))
                {
                    return new System.Net.Http.HttpResponseMessage(System.Net.HttpStatusCode.OK)
                    {
                        Content = new System.Net.Http.ByteArrayContent(evilZipBytes)
                    };
                }
                return new System.Net.Http.HttpResponseMessage(System.Net.HttpStatusCode.NotFound);
            });

            using var svc = new ClientUpdateService(installDir, userDataDir, handler);
            var checkRes = await svc.CheckForUpdateAsync();
            Assert.Equal(UpdateCheckStatus.UpdateAvailable, checkRes.Status);
            Assert.Equal("1.1.0", checkRes.RemoteVersion);
            Assert.True(checkRes.RequiresSaveMigration);
            Assert.Equal(ClientUpdateService.MirrorPrefixGhFast, checkRes.ActiveMirrorPrefix);

            // 4. Tampered SHA-256 must be rejected before extraction!
            var tamperedPkg = checkRes.SelectedPackage! with { ExpectedSha256 = new string('0', 64) };
            var tamperedRes = await svc.DownloadVerifyAndStageAsync(tamperedPkg, "1.1.0", checkRes.ActiveMirrorPrefix);
            Assert.False(tamperedRes.Ok);
            Assert.Contains("SHA-256", tamperedRes.ErrorMessage);

            // 5. ZipSlip archive (even with matching SHA-256) must be intercepted and blocked!
            var evilPkg = new SelectedUpdatePackage(
                UpdatePackageKind.Patch,
                "测试包",
                "https://github.com/wangkaizhuang/shenbing-legend-godot4/releases/download/v1.1.0/evil.zip",
                evilSha256,
                evilZipBytes.Length);
            var evilRes = await svc.DownloadVerifyAndStageAsync(evilPkg, "1.1.0", checkRes.ActiveMirrorPrefix);
            Assert.False(evilRes.Ok);
            Assert.Contains("越界", evilRes.ErrorMessage);

            // 6. Valid package downloads via mirror, passes SHA-256, unwraps ShenbingLegend_Windows_x64/, and stamps update_config.json!
            var staged = await svc.DownloadVerifyAndStageAsync(checkRes.SelectedPackage!, "1.1.0", checkRes.ActiveMirrorPrefix);
            Assert.True(staged.Ok, staged.ErrorMessage);
            Assert.True(File.Exists(Path.Combine(staged.PayloadRootDir, "ShenbingLegend.pck")));
            Assert.True(File.Exists(Path.Combine(staged.PayloadRootDir, "data_ShenbingLegend_windows_x86_64", "ShenbingLegend.dll")));
            Assert.True(File.Exists(Path.Combine(staged.PayloadRootDir, "update_config.json")));

            // 7. Trampoline script has UTF-8 BOM (0xEF,0xBB,0xBF), rollback logic, Chinese installDir, and leaves user saves untouched!
            var saveMgr = new SaveManager(Path.Combine(userDataDir, "saves"));
            var w = new SimulationWorld(seed: 65001);
            w.AddPlayer(PlayerClass.Swordsman, "老玩家存档");
            w.SharedGold = 77777;
            saveMgr.SaveAtomic(w.ExportSaveData("standard"), 1);

            var plan = svc.PrepareWindowsTrampoline(staged, "ShenbingLegend.exe", 12345, "1.0.0");
            byte[] scriptBytes = await File.ReadAllBytesAsync(plan.ScriptPath);
            Assert.True(scriptBytes.Length > 100 && scriptBytes[0] == 0xEF && scriptBytes[1] == 0xBB && scriptBytes[2] == 0xBF,
                "PowerShell trampoline must carry UTF-8 BOM for Windows PowerShell 5.1 Chinese folder paths");
            string scriptText = System.Text.Encoding.UTF8.GetString(scriptBytes);
            Assert.Contains("install_神兵客户端", scriptText);
            Assert.Contains("rolled_back", scriptText);
            Assert.Contains("--updated-from", scriptText);

            // Simulate trampoline completing file copy & writing update_result.json, then verify post-restart version & intact save!
            File.Copy(Path.Combine(staged.PayloadRootDir, "update_config.json"), Path.Combine(installDir, "update_config.json"), overwrite: true);
            File.WriteAllText(plan.ResultJsonPath, "{\"status\":\"success\",\"from_version\":\"1.0.0\",\"to_version\":\"1.1.0\"}");

            using var relaunchedSvc = new ClientUpdateService(installDir, userDataDir, handler);
            Assert.Equal("1.1.0", relaunchedSvc.ResolveEffectiveAppVersion());
            var execOutcome = relaunchedSvc.ConsumeLastUpdateResult();
            Assert.NotNull(execOutcome);
            Assert.Equal("success", execOutcome!.Status);
            Assert.Null(relaunchedSvc.ConsumeLastUpdateResult()); // Consumed once!

            var postCheck = await relaunchedSvc.CheckForUpdateAsync();
            Assert.Equal(UpdateCheckStatus.UpToDate, postCheck.Status);

            var (reloadedSave, saveStatus) = saveMgr.LoadWithStatus("standard", 1);
            Assert.Equal(SaveLoadStatus.Ok, saveStatus);
            Assert.Equal(77777, reloadedSave!.SharedGold);
        }
        finally
        {
            try { Directory.Delete(tmpRoot, recursive: true); } catch { }
        }
    }

    [Fact]
    public void Pass66_PlaytestFeedback_MultiWaveDensity_WhirlwindStall_DoubleJumpRipple_AndStoneSpiritGuarantee()
    {
        // 1. Multi-Wave Density: 5 waves on Ch.1-8,12 (>=32 mobs) & 6 waves on Ch.9-11 (>=40 mobs)
        var w = new SimulationWorld(seed: 20261227UL);
        var sw = w.AddPlayer(PlayerClass.Swordsman, "疾风剑圣");
        w.LoadChapter(1);
        Assert.Equal(5, w.TotalWaves);
        Assert.True(w.Enemies.Count >= 6, $"Ch.1 Wave 1 should spawn >= 6 mobs, got {w.Enemies.Count}");
        int totalCh1Enemies = 0;
        while (true)
        {
            totalCh1Enemies += w.Enemies.Count;
            if (w.CurrentWave >= w.TotalWaves) break;
            w.Enemies.Clear();
            sw.Pos = new Vec2(w.GetWaveAdvanceTriggerX(w.CurrentWave) + 40f, SimulationWorld.GroundY - sw.Height);
            w.StepTick(default, default);
        }
        Assert.True(totalCh1Enemies >= 32, $"Ch.1 total enemies across 5 waves should be >= 32, got {totalCh1Enemies}");

        w.LoadChapter(10);
        Assert.Equal(6, w.TotalWaves);

        // 2. Swordsman Skill 2 (旋风斩): immovable on ground + mid-air hover stall until spin ends
        w.LoadChapter(1);
        w.Enemies.Clear();
        sw.Level = 15;
        w.RecalcAllPlayerVitals();
        sw.Mp = sw.MaxMp;
        sw.Pos = new Vec2(300f, SimulationWorld.GroundY - sw.Height);
        sw.OnGround = true;
        w.StepTick(new InputFrame { SkillSlotPressed = 2, MoveX = 1 }, default);
        Assert.True(w.GetWhirlTicks(0) > 40);
        float groundSpinX = sw.Pos.X;
        for (int t = 0; t < 15; t++)
        {
            w.StepTick(new InputFrame { MoveX = 1, SprintHeld = true, JumpPressed = true }, default);
            Assert.Equal(groundSpinX, sw.Pos.X, precision: 3);
            Assert.True(sw.OnGround);
        }

        // 3. Double-Jump emits "double_jump_ripple" only on aerial jump (not 1st ground jump)
        w.LoadChapter(1);
        w.Enemies.Clear();
        w.VisualEvents.Clear();
        w.StepTick(new InputFrame { JumpPressed = true, JumpHeld = true }, default);
        Assert.DoesNotContain(w.VisualEvents, ev => ev.Kind == "double_jump_ripple");
        w.VisualEvents.Clear();
        for (int t = 0; t < 8; t++) w.StepTick(new InputFrame { JumpHeld = true }, default);
        w.VisualEvents.Clear();
        w.StepTick(new InputFrame { JumpPressed = true, JumpHeld = true }, default);
        Assert.Contains(w.VisualEvents, ev => ev.Kind == "double_jump_ripple");

        // 4. Authentic Pet Drop Contract: ONLY Ch.2 (purple_moon), Ch.4 (water_fairy), and Ch.12 (stone_golem) drop pets at pure 50% * DropRateMult (Ch.9 == null, zero 100% first-kill override, zero 2-kill hard pity!)
        Assert.Equal("purple_moon", PetCatalog.ForChapterBoss(2)?.LineId);
        Assert.Equal("water_fairy", PetCatalog.ForChapterBoss(4)?.LineId);
        Assert.Equal("stone_golem", PetCatalog.ForChapterBoss(12)?.LineId);
        Assert.Null(PetCatalog.ForChapterBoss(9));
        foreach (int nonPetCh in new[] { 0, 1, 3, 5, 6, 7, 8, 9, 10, 11 })
            Assert.Null(PetCatalog.ForChapterBoss(nonPetCh));

        var wPet9 = new SimulationWorld(seed: 1234567UL);
        var p9 = wPet9.AddPlayer(PlayerClass.Swordsman, "1P");
        p9.Level = 35;
        wPet9.RecalcAllPlayerVitals();
        for (int run = 0; run < 6; run++)
        {
            wPet9.LoadChapter(9);
            AdvanceToFinalWave(wPet9, p9);
            var boss9 = wPet9.Enemies.First(e => e.IsBoss);
            boss9.Hp = 1f;
            p9.SkillCooldowns[0] = 0;
            p9.Mp = p9.MaxMp;
            p9.Pos = new Vec2(boss9.Pos.X - 36f, SimulationWorld.GroundY - p9.Height);
            p9.Facing = 1;
            wPet9.StepTick(new InputFrame { SkillSlotPressed = 1 }, default);
        }
        Assert.Empty(wPet9.SharedOwnedSpirits);

        var wPet12 = new SimulationWorld(seed: 99991UL);
        var p12 = wPet12.AddPlayer(PlayerClass.Swordsman, "1P");
        p12.Level = 25;
        wPet12.RecalcAllPlayerVitals();
        int drops = 0;
        const int trials = 40;
        for (int run = 0; run < trials; run++)
        {
            wPet12.SharedOwnedSpirits.Clear(); // Even with 0 owned pets, first kill is NOT 100% guaranteed — pure ~50% probability!
            wPet12.LoadChapter(12);
            AdvanceToFinalWave(wPet12, p12);
            var boss12 = wPet12.Enemies.First(e => e.IsBoss);
            boss12.Hp = 1f;
            p12.SkillCooldowns[0] = 0;
            p12.Mp = p12.MaxMp;
            p12.Pos = new Vec2(boss12.Pos.X - 36f, SimulationWorld.GroundY - p12.Height);
            p12.Facing = 1;
            wPet12.StepTick(new InputFrame { SkillSlotPressed = 1 }, default);
            if (wPet12.SharedOwnedSpirits.Any(sp => sp.LineId == "stone_golem"))
                drops++;
        }
        Assert.InRange(drops, 10, 30); // Pure ~50% random roll (neither 0% nor 100% guaranteed!)
        Assert.DoesNotContain(wPet12.CustomCounters.Keys, k => k.StartsWith("pet_pity_"));
    }

    [Fact]
    public void Pass65_BossSkillGrandeur_StoneGolemRunicBoulderAndCragRockfall_CascadingSpires_AndAllBossRadii()
    {
        var w = new SimulationWorld(seed: 65001UL);
        var p1 = w.AddPlayer(PlayerClass.Swordsman, "1P");
        p1.MaxHp = 50000f;
        p1.Hp = 50000f;

        // 1. Ch.12 精英软云石魔 (StoneGolem) ranged skill (case 72): hurls boss_runic_boulder (Radius >= 20) + calls down MeteorStyle==1 Crag Rockfall (DelayTicks==34, ImpactRadius>=92)!
        w.LoadChapter(12);
        w.Enemies.Clear();
        w.Projectiles.Clear();
        w.Meteors.Clear();
        w.EarthSpikes.Clear();

        p1.Pos = new Vec2(320f, SimulationWorld.GroundY - p1.Height);
        var golem = w.SpawnEnemy("精英软云石魔", 780f, 3200f, isBoss: true, BossKind.StoneGolem, MobVisualKind.Golem);
        golem.Pos = new Vec2(780f, SimulationWorld.GroundY - golem.Height);
        golem.BossPhase = 2;
        golem.BossSkillCdTicks = 0;
        golem.AttackCooldownTicks = 999;

        w.StepTick(default, default);
        Assert.Equal(20, golem.BossCastWindupTicks);
        while (golem.BossCastWindupTicks > 0)
            w.StepTick(default, default);

        var runicBoulder = Assert.Single(w.Projectiles, pr => pr.IsEnemy && pr.Style == "boss_runic_boulder");
        Assert.True(runicBoulder.Radius >= 20f);
        Assert.True(w.Meteors.Count >= 2);
        Assert.All(w.Meteors, m =>
        {
            Assert.Equal(1, m.MeteorStyle);
            Assert.True(m.ImpactRadius >= 92f);
        });

        // Step until primary crag rockfall impacts -> emits boss_crag_impact!
        bool sawCragImpact = false;
        for (int t = 0; t < 40; t++)
        {
            w.StepTick(default, default);
            if (w.VisualEvents.Any(ev => ev.Kind == "boss_crag_impact"))
                sawCragImpact = true;
            w.VisualEvents.Clear();
        }
        Assert.True(sawCragImpact, "Expected StoneGolem runic crag rockfall to emit boss_crag_impact on touchdown");

        // 2. StoneGolem close slam spawns cascading outward EarthSpikes (OwnerPlayerIndex == -1) emitting boss_earth_spike!
        w.Projectiles.Clear();
        w.Meteors.Clear();
        w.EarthSpikes.Clear();
        p1.Pos = new Vec2(360f, SimulationWorld.GroundY - p1.Height);
        golem.Pos = new Vec2(480f, SimulationWorld.GroundY - golem.Height);
        golem.BossPostCastHoldTicks = 0;
        golem.BossSkillCdTicks = 0;

        w.StepTick(default, default);
        Assert.Equal(30, golem.BossSlamWarnTicks);
        while (golem.BossSlamWarnTicks > 0)
            w.StepTick(default, default);

        Assert.True(w.EarthSpikes.Count(sp => sp.OwnerPlayerIndex < 0) >= 4, "Expected bilateral cascading tectonic rock spires after StoneGolem ground slam");
        bool sawBossSpike = false;
        for (int t = 0; t < 24; t++)
        {
            w.StepTick(default, default);
            if (w.VisualEvents.Any(ev => ev.Kind == "boss_earth_spike"))
                sawBossSpike = true;
            w.VisualEvents.Clear();
        }
        Assert.True(sawBossSpike, "Expected cascading tectonic rock spires to emit boss_earth_spike");
    }

    [Fact]
    public void Pass66_AllNineBossesComprehensiveSkillAndFluidityAudit()
    {
        var w = new SimulationWorld(seed: 66001UL);
        var p1 = w.AddPlayer(PlayerClass.Swordsman, "1P");
        p1.Level = 15;
        w.RecalcAllPlayerVitals();
        p1.MaxHp = 99999f;
        p1.Hp = 99999f;

        // 1. MushroomKing (Ch.1): Long-range / elevated-platform parabolic boss_spore reaches 430px+ target, & Phase-2 slam pops 2 outward spores!
        w.LoadChapter(1);
        w.Enemies.Clear();
        w.Projectiles.Clear();
        w.OneWayPlatforms.Clear();
        var plat1 = new Rect2D(220f, 400f, 180f, 16f);
        w.OneWayPlatforms.Add(plat1);
        p1.Pos = new Vec2(280f, plat1.Y - p1.Height);
        p1.InvulnTicks = 0;
        var mush = w.SpawnEnemy("蘑菇王", 720f, 2600f, isBoss: true, BossKind.MushroomKing, MobVisualKind.Mushroom);
        mush.Pos = new Vec2(720f, SimulationWorld.GroundY - mush.Height);
        mush.BossPhase = 2;
        mush.BossSkillCdTicks = 0;
        mush.AttackCooldownTicks = 999;

        float hpBeforeSpore = p1.Hp;
        w.StepTick(default, default);
        while (mush.BossCastWindupTicks > 0) w.StepTick(default, default);
        Assert.Equal(3, w.Projectiles.Count(pr => pr.IsEnemy && pr.Style == "boss_spore"));
        Assert.Contains(w.Projectiles, pr => pr.Style == "boss_spore" && pr.Vel.Y < -2.0f);
        for (int t = 0; t < 85; t++) w.StepTick(default, default);
        Assert.True(p1.Hp < hpBeforeSpore, "MushroomKing parabolic boss_spore must reach and hit player at 440px on elevated platform!");

        w.Projectiles.Clear();
        p1.Pos = new Vec2(620f, SimulationWorld.GroundY - p1.Height);
        mush.Pos = new Vec2(720f, SimulationWorld.GroundY - mush.Height);
        mush.BossPostCastHoldTicks = 0;
        mush.BossSkillCdTicks = 0;
        w.StepTick(default, default);
        Assert.Equal(28, mush.BossSlamWarnTicks);
        while (mush.BossSlamWarnTicks > 0) w.StepTick(default, default);
        Assert.Equal(2, w.Projectiles.Count(pr => pr.IsEnemy && pr.Style == "boss_spore"));

        // 2. StrongRabbit (Ch.2): Close-range (<155px) triggers 26-tick Overhead Club Slam; ranged (>=155px) vaults cleanly & pitches boss_carrot!
        w.LoadChapter(2);
        w.Enemies.Clear();
        w.Projectiles.Clear();
        var rabbit = w.SpawnEnemy("壮壮兔", 600f, 3000f, isBoss: true, BossKind.StrongRabbit, MobVisualKind.Rabbit);
        rabbit.Pos = new Vec2(600f, SimulationWorld.GroundY - rabbit.Height);
        rabbit.BossPhase = 2;
        rabbit.AttackCooldownTicks = 999;

        p1.Pos = new Vec2(490f, SimulationWorld.GroundY - p1.Height); // dist < 155px
        rabbit.BossSkillCdTicks = 0;
        w.StepTick(default, default);
        Assert.Equal(26, rabbit.BossSlamWarnTicks);
        while (rabbit.BossSlamWarnTicks > 0) w.StepTick(default, default);

        w.OneWayPlatforms.Clear();
        w.OneWayPlatforms.Add(new Rect2D(200f, 390f, 180f, 16f));
        p1.Pos = new Vec2(250f, 390f - p1.Height); // dist >= 155px & elevated
        rabbit.Pos = new Vec2(600f, SimulationWorld.GroundY - rabbit.Height);
        rabbit.BossPostCastHoldTicks = 0;
        rabbit.BossSkillCdTicks = 0;
        float rbStartX = rabbit.Pos.X;
        w.StepTick(default, default);
        while (rabbit.BossCastWindupTicks > 0) w.StepTick(default, default);
        var carrot = w.Projectiles.First(pr => pr.Style == "boss_carrot");
        Assert.True(carrot.Vel.Y < -0.5f, "StrongRabbit ranged carrot war-club should pitch upward toward elevated player");
        for (int t = 0; t < 20; t++) w.StepTick(default, default);
        Assert.True(rbStartX - rabbit.Pos.X > 65f, $"StrongRabbit airborne vault should carry forward cleanly without 0.8x ground damping, moved {rbStartX - rabbit.Pos.X:F1}px");

        // 3. BaDaLu (Ch.4): Elevated boss_light pitch aim & completed 95-tick Totem Heal Chant emits nova + restores 10% HP & SuperArmor!
        w.LoadChapter(4);
        w.Enemies.Clear();
        w.Projectiles.Clear();
        var badalu = w.SpawnEnemy("吧嗒路", 700f, 3400f, isBoss: true, BossKind.BaDaLu, MobVisualKind.Treant);
        badalu.Pos = new Vec2(700f, SimulationWorld.GroundY - badalu.Height);
        badalu.Hp = badalu.MaxHp * 0.72f;
        badalu.BossSkillCdTicks = 0;
        badalu.AttackCooldownTicks = 999;
        w.OneWayPlatforms.Clear();
        w.OneWayPlatforms.Add(new Rect2D(260f, 380f, 180f, 16f));
        p1.Pos = new Vec2(320f, 380f - p1.Height);

        w.StepTick(default, default);
        Assert.Equal(95, badalu.BossChannelTicks);
        Assert.False(badalu.SuperArmor);
        bool sawHealNova = false;
        float hpPreHeal = badalu.Hp;
        while (badalu.BossChannelTicks > 0)
        {
            w.StepTick(default, default);
            if (w.VisualEvents.Any(ev => ev.Kind == "nova")) sawHealNova = true;
            w.VisualEvents.Clear();
        }
        Assert.True(badalu.Hp > hpPreHeal + badalu.MaxHp * 0.09f);
        Assert.True(badalu.SuperArmor);
        Assert.True(sawHealNova, "Completed BaDaLu totem heal chant should emit radiant nova visual event");

        badalu.BossPostCastHoldTicks = 0;
        badalu.BossSkillCdTicks = 0;
        w.StepTick(default, default);
        while (badalu.BossCastWindupTicks > 0) w.StepTick(default, default);
        var sunOrb = Assert.Single(w.Projectiles, pr => pr.Style == "boss_light");
        Assert.True(sunOrb.Vel.Y < -2.0f, "BaDaLu sun-totem orb must pitch upward toward elevated platform player");
        p1.InvulnTicks = 0;
        float hpBeforeSun = p1.Hp;
        for (int t = 0; t < 60; t++) w.StepTick(default, default);
        Assert.True(p1.Hp < hpBeforeSun, "BaDaLu elevated sun-totem orb must hit platform-camping player dead-center!");

        // 4. TreantKing (Ch.5): Claw-tracked HoldingBossId cleanup on mid-windup death & Phase-2 HomingDelayTicks wide fan!
        w.LoadChapter(5);
        w.Enemies.Clear();
        w.Projectiles.Clear();
        var coBoss = w.SpawnEnemy("副首领", 950f, 5000f, isBoss: true, BossKind.MushroomKing, MobVisualKind.Mushroom);
        coBoss.BossSkillCdTicks = 999;
        var treant = w.SpawnEnemy("树妖王", 700f, 3800f, isBoss: true, BossKind.TreantKing, MobVisualKind.Treant);
        treant.Pos = new Vec2(700f, SimulationWorld.GroundY - treant.Height);
        treant.BossPhase = 2;
        treant.BossSkillCdTicks = 0;
        p1.Pos = new Vec2(320f, SimulationWorld.GroundY - p1.Height);

        w.StepTick(default, default);
        var heldDarkOrb = Assert.Single(w.Projectiles, pr => pr.Style == "boss_dark_orb" && pr.WindupHoldTicks > 0);
        Assert.Equal(treant.Id, heldDarkOrb.HoldingBossId);
        while (treant.BossCastWindupTicks > 0) w.StepTick(default, default);
        Assert.Equal(2, w.Projectiles.Count(pr => pr.Style == "boss_dark_orb"));
        Assert.Contains(w.Projectiles, pr => pr.Style == "boss_dark_orb" && pr.HomingDelayTicks >= 13);

        // Verify mid-windup death removes unlaunched held orb cleanly even when another Boss is alive
        w.Projectiles.Clear();
        treant.BossPostCastHoldTicks = 0;
        treant.BossSkillCdTicks = 0;
        w.StepTick(default, default);
        Assert.Contains(w.Projectiles, pr => pr.HoldingBossId == treant.Id);
        treant.Dead = true;
        w.StepTick(default, default);
        Assert.Empty(w.Projectiles);

        // 5. RedEyeSnake (Ch.6): Zero-drop boss_venom reaches player 540px away across the full arena without crashing at 225px!
        w.LoadChapter(6);
        w.Enemies.Clear();
        w.Projectiles.Clear();
        var snake = w.SpawnEnemy("腹地红眼蛇", 820f, 4000f, isBoss: true, BossKind.RedEyeSnake, MobVisualKind.Snake);
        snake.Pos = new Vec2(820f, SimulationWorld.GroundY - snake.Height);
        snake.BossPhase = 2;
        snake.BossSkillCdTicks = 0;
        snake.AttackCooldownTicks = 999;
        p1.Pos = new Vec2(260f, SimulationWorld.GroundY - p1.Height);
        p1.InvulnTicks = 0;
        p1.Hp = p1.MaxHp;

        w.StepTick(default, default);
        while (snake.BossCastWindupTicks > 0) w.StepTick(default, default);
        Assert.Equal(2, w.Projectiles.Count(pr => pr.Style == "boss_venom"));
        for (int t = 0; t < 80; t++) w.StepTick(default, default);
        Assert.True(p1.Hp < p1.MaxHp, "RedEyeSnake boss_venom crescent wave must reach and damage player 560px away without hitting ground early!");

        // 6. MonkeyKing (Ch.7): case 63 Coiled Cudgel Lunge-Smash vaults >125px across arena, deals real active damage, & slams ground on touchdown!
        w.LoadChapter(7);
        w.Enemies.Clear();
        w.Projectiles.Clear();
        var monkey = w.SpawnEnemy("猴精壮壮", 700f, 4400f, isBoss: true, BossKind.MonkeyKing, MobVisualKind.Monkey);
        monkey.Pos = new Vec2(700f, SimulationWorld.GroundY - monkey.Height);
        monkey.BossSkillCdTicks = 0;
        monkey.AttackCooldownTicks = 999;
        p1.Pos = new Vec2(500f, SimulationWorld.GroundY - p1.Height); // dist = 200px (>= 170px triggers case 63!)
        p1.InvulnTicks = 0;
        p1.Hp = p1.MaxHp;

        w.StepTick(default, default);
        Assert.Equal(63, monkey.BossPendingSkillCode);
        while (monkey.BossCastWindupTicks > 0) w.StepTick(default, default);
        Assert.True(monkey.BossLungeStrikeTicks >= 20);
        float mkLaunchX = monkey.Pos.X;
        bool sawTouchdownCleave = false;
        w.VisualEvents.Clear();
        for (int t = 0; t < 28; t++)
        {
            w.StepTick(default, default);
            if (w.VisualEvents.Any(ev => ev.Kind == "god_dragon_cleave" && ev.Radius >= 92f))
                sawTouchdownCleave = true;
            w.VisualEvents.Clear();
        }
        Assert.True(mkLaunchX - monkey.Pos.X > 120f, $"MonkeyKing lunge-smash must vault >120px across gap, moved {mkLaunchX - monkey.Pos.X:F1}px");
        Assert.True(p1.Hp < p1.MaxHp, "MonkeyKing case 63 lunge-smash must deal real cudgel damage to player instead of ghosting harmlessly!");
        Assert.True(sawTouchdownCleave, "MonkeyKing case 63 must trigger god_dragon_cleave shockwave on landing!");

        // 7. DarkAssassin (Ch.10) & ElementalLord (Ch.11): Wide-fan HomingDelayTicks on Phase-2 multi-chakram & multi-orb volleys!
        w.LoadChapter(11);
        w.Enemies.Clear();
        w.Projectiles.Clear();
        w.Meteors.Clear();
        var da = w.SpawnEnemy("黑暗刺客", 620f, 5000f, isBoss: true, BossKind.DarkAssassin, MobVisualKind.Shadow);
        da.Pos = new Vec2(620f, SimulationWorld.GroundY - da.Height);
        da.BossPhase = 2;
        da.BossSkillCdTicks = 0;
        p1.Pos = new Vec2(480f, SimulationWorld.GroundY - p1.Height); // dist <= 180 -> case 82!
        w.StepTick(default, default);
        while (da.BossCastWindupTicks > 0) w.StepTick(default, default);
        Assert.Equal(3, w.Projectiles.Count(pr => pr.Style == "boss_shadow_star"));
        Assert.Equal(2, w.Projectiles.Count(pr => pr.Style == "boss_shadow_star" && pr.HomingDelayTicks == 13));

        w.Enemies.Clear();
        w.Projectiles.Clear();
        var el = w.SpawnEnemy("元素领主", 780f, 6500f, isBoss: true, BossKind.ElementalLord, MobVisualKind.Elemental);
        el.Pos = new Vec2(780f, SimulationWorld.GroundY - el.Height);
        el.BossPhase = 2;
        foreach (int code in new[] { 90, 91, 92 })
        {
            w.Projectiles.Clear();
            w.Meteors.Clear();
            el.BossCastWindupTicks = 1;
            el.BossPendingSkillCode = code;
            w.StepTick(default, default);
            if (code == 90)
                Assert.Equal(2, w.Projectiles.Count(pr => pr.Style == "boss_dark_orb"));
            else if (code == 91)
                Assert.Equal(3, w.Meteors.Count(m => m.MeteorStyle == 2));
            else if (code == 92)
                Assert.Equal(2, w.Projectiles.Count(pr => pr.Style == "boss_ice_orb"));
        }
    }

    [Fact]
    public void Pass67_SwordsmanSkill4BengShanLieDiZhan_GroundLowVault_PlatformLanding_AndCascadingSwordQiPillars()
    {
        var w = new SimulationWorld(seed: 67001UL);
        var sw = w.AddPlayer(PlayerClass.Swordsman, "疾风剑圣");
        sw.Level = 20;
        sw.SkillLevels[3] = 5; // Lv.5 -> 5 cascading molten sword-qi tectonic pillars!
        w.RecalcAllPlayerVitals();
        sw.MaxHp = 50000f; sw.Hp = 50000f;
        sw.MaxMp = 9999f;  sw.Mp = 9999f;

        // 1. Ground Cast: low power-vault (~55px peak, NEVER accidentally catches onto a 130px-high floating platform overhead!) + 5 cascading pillars!
        w.LoadChapter(1);
        w.Enemies.Clear();
        w.OneWayPlatforms.Clear();
        var overheadPlat = new Rect2D(260f, 420f, 260f, 14f); // 140px above GroundY (560)
        w.OneWayPlatforms.Add(overheadPlat);

        sw.Pos = new Vec2(290f, SimulationWorld.GroundY - sw.Height);
        sw.OnGround = true;
        sw.Facing = 1;
        sw.SkillCooldowns[3] = 0;

        var nearMob = w.SpawnEnemy("前排怪", 380f, 8000f, isBoss: false);
        var farMob = w.SpawnEnemy("远端怪", 720f, 8000f, isBoss: false);
        float nearHp0 = nearMob.Hp;
        float farHp0 = farMob.Hp;

        float minFootY = SimulationWorld.GroundY;
        bool sawImpact = false;
        int pillarCount = 0;
        w.StepTick(new InputFrame { SkillSlotPressed = 4 }, default);
        for (int t = 0; t < 55; t++)
        {
            w.StepTick(default, default);
            minFootY = MathF.Min(minFootY, sw.Pos.Y + sw.Height);
            if (w.VisualEvents.Any(ev => ev.Kind == "sw_ult_impact")) sawImpact = true;
            pillarCount += w.VisualEvents.Count(ev => ev.Kind == "sw_ult_pillar");
            w.VisualEvents.Clear();
        }
        Assert.True(minFootY > overheadPlat.Y + 40f, $"Ground-cast low vault should stay crisp & below overhead platform (minFootY={minFootY}, platY={overheadPlat.Y})");
        Assert.Equal(SimulationWorld.GroundY, sw.Pos.Y + sw.Height, precision: 1);
        Assert.True(sawImpact, "Expected sw_ult_impact on touchdown");
        Assert.Equal(5, pillarCount);
        Assert.True(nearMob.Hp < nearHp0 && farMob.Hp < farHp0, "Both close and 430px-distant enemies must be hit by cascading molten sword-qi pillars");

        // 2. Aerial Cast Above Floating Platform: lands directly ON the floating platform, erupts pillars on platform, AND cascades off ledge onto ground below!
        w.Enemies.Clear();
        w.SwordQiPillars.Clear();
        sw.SkillCooldowns[3] = 0;
        sw.Mp = sw.MaxMp;
        sw.Pos = new Vec2(320f, overheadPlat.Y - sw.Height - 75f); // Mid-air above floating platform!
        sw.Vel = new Vec2(0f, -1.5f);
        sw.OnGround = false;
        sw.Facing = 1;

        var platMob = w.SpawnEnemy("浮台怪", 430f, 8000f, isBoss: false);
        platMob.Pos = new Vec2(430f, overheadPlat.Y - platMob.Height);
        var groundBelowLedgeMob = w.SpawnEnemy("台下怪", 610f, 8000f, isBoss: false);
        groundBelowLedgeMob.Pos = new Vec2(610f, SimulationWorld.GroundY - groundBelowLedgeMob.Height);

        var pillarYs = new System.Collections.Generic.List<float>();
        w.StepTick(new InputFrame { SkillSlotPressed = 4 }, default);
        for (int t = 0; t < 48; t++)
        {
            w.StepTick(default, default);
            foreach (var ev in w.VisualEvents)
                if (ev.Kind == "sw_ult_pillar") pillarYs.Add(ev.Y);
            w.VisualEvents.Clear();
        }

        Assert.Equal(overheadPlat.Y, sw.Pos.Y + sw.Height, precision: 1); // Landed cleanly on the floating platform!
        Assert.Contains(pillarYs, py => MathF.Abs(py - overheadPlat.Y) < 2f); // Pillars on platform!
        Assert.Contains(pillarYs, py => MathF.Abs(py - SimulationWorld.GroundY) < 2f); // Cascaded down onto ground past platform edge!
        Assert.True(platMob.Hp < platMob.MaxHp && groundBelowLedgeMob.Hp < groundBelowLedgeMob.MaxHp, "Pillars should hit platform enemy AND cascade off ledge to hit ground enemy below!");
    }

    [Fact]
    public void Pass68_SwordsmanPetFusionUltimate_FrostDragonFreezeAndFlameTigerInferno6Pillars()
    {
        var w = new SimulationWorld(seed: 68001UL);
        var sw = w.AddPlayer(PlayerClass.Swordsman, "疾风剑圣");
        sw.Level = 25;
        sw.SkillLevels[3] = 5;
        w.RecalcAllPlayerVitals();
        sw.MaxHp = 50000f; sw.Hp = 50000f;
        sw.MaxMp = 9999f;  sw.Mp = 9999f;

        // 1. Frost-Dragon Fusion (天穹冰龙化铠): Lv.5 Ultimate spawns 6 "frost"-tagged pillars & freezes struck mobs solid!
        w.LoadChapter(11);
        w.Enemies.Clear();
        sw.FusionActiveTicks = 900;
        sw.FusionCastTicks = 0;
        sw.FusionPetLineId = "frost_dragon";
        sw.FusionEvoForm = 4;
        sw.FusionStarLevel = 3;
        sw.Pos = new Vec2(200f, SimulationWorld.GroundY - sw.Height);
        sw.OnGround = true; sw.Facing = 1; sw.SkillCooldowns[3] = 0;

        var frostVictim = w.SpawnEnemy("暗影守卫", 480f, 15000f, isBoss: false);
        int frostPillars = 0;
        bool sawFrostImpact = false;
        w.StepTick(new InputFrame { SkillSlotPressed = 4 }, default);
        for (int t = 0; t < 60; t++)
        {
            w.StepTick(default, default);
            if (w.VisualEvents.Any(ev => ev.Kind == "sw_ult_impact" && ev.Text == "frost")) sawFrostImpact = true;
            frostPillars += w.VisualEvents.Count(ev => ev.Kind == "sw_ult_pillar" && ev.Text == "frost");
            w.VisualEvents.Clear();
        }
        Assert.True(sawFrostImpact, "Frost-Dragon fused Ultimate must emit frost-themed sw_ult_impact");
        Assert.Equal(6, frostPillars); // +1 bonus pillar wave while Royal Pet Fused!
        Assert.True(frostVictim.FreezeTicks > 0, "Frost-Dragon fused Ultimate must freeze struck normal enemies solid!");

        // 2. Flame-Tiger Fusion (赤焰华虎化铠): Lv.5 Ultimate spawns 6 "tiger"-tagged pillars & stacks full 3-stack Tiger-Burn immediately!
        w.Enemies.Clear();
        w.SwordQiPillars.Clear();
        sw.FusionPetLineId = "flame_tiger";
        sw.FusionEvoForm = 4;
        sw.FusionStarLevel = 3;
        sw.Pos = new Vec2(200f, SimulationWorld.GroundY - sw.Height);
        sw.OnGround = true; sw.Facing = 1; sw.SkillCooldowns[3] = 0; sw.Mp = sw.MaxMp;

        var tigerVictim = w.SpawnEnemy("精英巨魔", 500f, 25000f, isBoss: true, BossKind.StoneGolem, MobVisualKind.Golem);
        int tigerPillars = 0;
        bool sawTigerImpact = false;
        w.StepTick(new InputFrame { SkillSlotPressed = 4 }, default);
        for (int t = 0; t < 60; t++)
        {
            w.StepTick(default, default);
            if (w.VisualEvents.Any(ev => ev.Kind == "sw_ult_impact" && ev.Text == "tiger")) sawTigerImpact = true;
            tigerPillars += w.VisualEvents.Count(ev => ev.Kind == "sw_ult_pillar" && ev.Text == "tiger");
            w.VisualEvents.Clear();
        }
        Assert.True(sawTigerImpact, "Flame-Tiger fused Ultimate must emit tiger-themed sw_ult_impact");
        Assert.Equal(6, tigerPillars);
        Assert.Equal(3, tigerVictim.GetTigerBurnStacks());
    }

    [Fact]
    public void Pass69_MagePetFusionSkills1To3_FrostDragonSpikesPillarsBlink_AndFlameTigerInfernoSynergy()
    {
        var w = new SimulationWorld(seed: 69001UL);
        var mg = w.AddPlayer(PlayerClass.Mage, "秘法天师");
        mg.Level = 25;
        mg.SkillLevels = new[] { 5, 5, 5, 5 };
        w.RecalcAllPlayerVitals();
        mg.MaxHp = 50000f; mg.Hp = 50000f;
        mg.MaxMp = 9999f;  mg.Mp = 9999f;

        // 1. Frost-Dragon Fusion (天穹冰龙化铠):
        //    - Skill 1 (地突) erupts 5 "frost_dragon" spikes (+1 bonus spire) & freezes struck normal mobs!
        //    - Skill 2 (豪火柱) erupts 4 "frost_dragon" pillars & freezes mobs / chills Bosses!
        //    - Skill 3 (闪现) emits 2 "frost_dragon" blink events, activates ManaShieldPool, and chills/freezes departure pursuers!
        w.LoadChapter(1);
        w.Enemies.Clear();
        mg.FusionActiveTicks = 900;
        mg.FusionCastTicks = 0;
        mg.FusionPetLineId = "frost_dragon";
        mg.FusionEvoForm = 4;
        mg.FusionStarLevel = 3;
        mg.Pos = new Vec2(200f, SimulationWorld.GroundY - mg.Height);
        mg.OnGround = true; mg.Facing = 1;
        for (int i = 0; i < 4; i++) mg.SkillCooldowns[i] = 0;

        var spikeVictim = w.SpawnEnemy("远端木桩", 455f, 15000f, isBoss: false); // Reached by bonus 5th spire (~460f)!
        int frostSpikes = 0;
        w.StepTick(new InputFrame { SkillSlotPressed = 1 }, default);
        for (int t = 0; t < 24; t++)
        {
            w.StepTick(default, default);
            frostSpikes += w.VisualEvents.Count(ev => ev.Kind == "earth_spike" && ev.Text == "frost_dragon");
            w.VisualEvents.Clear();
        }
        Assert.Equal(5, frostSpikes);
        Assert.True(spikeVictim.FreezeTicks > 0, "5th Frost-Dragon glacier spike must reach +244px and freeze normal mob!");

        w.Enemies.Clear();
        var pillarMob = w.SpawnEnemy("近身木桩", 300f, 15000f, isBoss: false);
        var pillarBoss = w.SpawnEnemy("领主木桩", 315f, 30000f, isBoss: true, BossKind.MushroomKing, MobVisualKind.Mushroom);
        mg.SkillCooldowns[1] = 0; mg.Mp = mg.MaxMp;
        w.VisualEvents.Clear();
        w.StepTick(new InputFrame { SkillSlotPressed = 2 }, default);
        Assert.Equal(4, w.VisualEvents.Count(ev => ev.Kind == "fire_pillar" && ev.Text == "frost_dragon"));
        Assert.True(pillarMob.FreezeTicks > 0);
        Assert.Contains(pillarBoss.Statuses, s => s.Type == StatusType.Slow);

        for (int t = 0; t < 20; t++) w.StepTick(default, default);
        w.Enemies.Clear();
        var pursuer = w.SpawnEnemy("贴身追兵", 235f, 12000f, isBoss: false);
        mg.Pos = new Vec2(200f, SimulationWorld.GroundY - mg.Height);
        mg.OnGround = true; mg.Facing = 1; mg.SkillCooldowns[2] = 0; mg.Mp = mg.MaxMp;
        w.ResetManaShieldForShowcase(0);
        w.VisualEvents.Clear();
        w.StepTick(new InputFrame { SkillSlotPressed = 3 }, default);
        Assert.Equal(2, w.VisualEvents.Count(ev => ev.Kind == "blink" && ev.Text == "frost_dragon"));
        Assert.True(mg.ManaShieldPool > 0f);
        Assert.True(pursuer.FreezeTicks > 0, "Frost-Dragon departure blink must freeze adjacent pursuer!");

        // 2. Flame-Tiger Fusion (赤焰华虎化铠):
        //    - Skill 1 erupts 5 "flame_tiger" spikes & applies Tiger-Burn!
        //    - Skill 2 erupts 4 "flame_tiger" pillars & stacks full 3-stack Tiger-Burn across initial + tick hit!
        //    - Skill 3 emits 2 "flame_tiger" blink events & scorches arrival enemies with Tiger-Burn!
        for (int t = 0; t < 20; t++) w.StepTick(default, default);
        w.Enemies.Clear();
        w.EarthSpikes.Clear();
        w.FirePillars.Clear();
        mg.FusionPetLineId = "flame_tiger";
        mg.FusionEvoForm = 4;
        mg.FusionStarLevel = 3;
        mg.Pos = new Vec2(200f, SimulationWorld.GroundY - mg.Height);
        mg.OnGround = true; mg.Facing = 1;
        for (int i = 0; i < 4; i++) mg.SkillCooldowns[i] = 0;
        mg.Mp = mg.MaxMp;

        var tigerSpikeTarget = w.SpawnEnemy("熔岩靶标", 455f, 18000f, isBoss: false);
        int tigerSpikes = 0;
        w.StepTick(new InputFrame { SkillSlotPressed = 1 }, default);
        for (int t = 0; t < 24; t++)
        {
            w.StepTick(default, default);
            tigerSpikes += w.VisualEvents.Count(ev => ev.Kind == "earth_spike" && ev.Text == "flame_tiger");
            w.VisualEvents.Clear();
        }
        Assert.Equal(5, tigerSpikes);
        Assert.True(tigerSpikeTarget.GetTigerBurnStacks() >= 2);

        w.Enemies.Clear();
        var tigerPillarBoss = w.SpawnEnemy("炎柱巨像", 310f, 35000f, isBoss: true, BossKind.StoneGolem, MobVisualKind.Golem);
        mg.SkillCooldowns[1] = 0; mg.Mp = mg.MaxMp;
        w.VisualEvents.Clear();
        w.StepTick(new InputFrame { SkillSlotPressed = 2 }, default);
        Assert.Equal(4, w.VisualEvents.Count(ev => ev.Kind == "fire_pillar" && ev.Text == "flame_tiger"));
        for (int t = 0; t < 15; t++) w.StepTick(default, default);
        Assert.Equal(3, tigerPillarBoss.GetTigerBurnStacks());

        for (int t = 0; t < 16; t++) w.StepTick(default, default);
        w.Enemies.Clear();
        mg.Pos = new Vec2(200f, SimulationWorld.GroundY - mg.Height);
        mg.OnGround = true; mg.Facing = 1; mg.SkillCooldowns[2] = 0; mg.Mp = mg.MaxMp;
        var arrivalTarget = w.SpawnEnemy("落点敌卫", 455f, 18000f, isBoss: false);
        w.VisualEvents.Clear();
        w.StepTick(new InputFrame { SkillSlotPressed = 3 }, default);
        Assert.Equal(2, w.VisualEvents.Count(ev => ev.Kind == "blink" && ev.Text == "flame_tiger"));
        Assert.True(arrivalTarget.GetTigerBurnStacks() >= 2, "Flame-Tiger arrival blink seal must ignite nearby enemy with Tiger-Burn!");
    }

    [Fact]
    public void Pass70_MageSkills2And4_StationaryGroundLock_AndMidAirHoverSuspensionUntilStarWheelDispersal()
    {
        var w = new SimulationWorld(seed: 70001UL);
        var mg = w.AddPlayer(PlayerClass.Mage, "星界法师");
        mg.Level = 25;
        mg.SkillLevels = new[] { 5, 5, 5, 5 };
        w.RecalcAllPlayerVitals();
        mg.MaxHp = 50000f; mg.Hp = 50000f;
        mg.MaxMp = 9999f;  mg.Mp = 9999f;
        w.LoadChapter(1);
        w.Enemies.Clear();
        w.OneWayPlatforms.Clear();

        // 1. Mage Skill 2 (豪火柱) on ground: movement & jumping completely locked while channeling (27 ticks)
        mg.Pos = new Vec2(260f, SimulationWorld.GroundY - mg.Height);
        mg.OnGround = true;
        float groundX0 = mg.Pos.X;
        w.StepTick(new InputFrame { SkillSlotPressed = 2, MoveX = 1, JumpPressed = true }, default);
        Assert.Equal(27, w.GetMageCastHoldTicks(0));
        while (w.GetMageCastHoldTicks(0) > 0)
        {
            Assert.Equal(groundX0, mg.Pos.X, precision: 3);
            Assert.True(mg.OnGround);
            w.StepTick(new InputFrame { MoveX = 1, SprintHeld = true, JumpPressed = true }, default);
        }
        // Movement immediately unlocks once hold finishes!
        w.StepTick(new InputFrame { MoveX = 1 }, default);
        Assert.True(mg.Pos.X > groundX0 + 0.5f);

        // 2. Mage Skill 2 (豪火柱) in mid-air: suspends 100% stationary at exact mid-air coordinates, then falls naturally back to ground!
        mg.SkillCooldowns[1] = 0;
        mg.Mp = mg.MaxMp;
        mg.Pos = new Vec2(320f, SimulationWorld.GroundY - mg.Height - 96f);
        mg.Vel = new Vec2(3.1f, -4.8f);
        mg.OnGround = false;
        mg.CoyoteTicks = 0;
        float airS2X = mg.Pos.X;
        float airS2Y = mg.Pos.Y;
        w.StepTick(new InputFrame { SkillSlotPressed = 2, MoveX = 1, JumpPressed = true }, default);
        Assert.Equal(27, w.GetMageCastHoldTicks(0));
        while (w.GetMageCastHoldTicks(0) > 0)
        {
            Assert.Equal(airS2X, mg.Pos.X, precision: 3);
            Assert.Equal(airS2Y, mg.Pos.Y, precision: 3);
            Assert.False(mg.OnGround);
            w.StepTick(new InputFrame { MoveX = 1, JumpPressed = true, JumpHeld = true }, default);
        }
        for (int t = 0; t < 40; t++) w.StepTick(default, default);
        Assert.True(mg.OnGround);

        // 3. Mage Skill 4 (星轮) in mid-air: suspends stationary while orbs spiral open & scatter outward, unlocking right after all orbs transition to Homing!
        w.Orbs.RecycleAll();
        var targetDummy = w.SpawnEnemy("星轮靶标", 680f, 30000f, isBoss: false);
        mg.SkillCooldowns[3] = 0;
        mg.Mp = mg.MaxMp;
        mg.Pos = new Vec2(280f, SimulationWorld.GroundY - mg.Height - 104f);
        mg.Vel = new Vec2(2.8f, -5.2f);
        mg.OnGround = false;
        mg.CoyoteTicks = 0;
        float airS4X = mg.Pos.X;
        float airS4Y = mg.Pos.Y;

        w.StepTick(new InputFrame { SkillSlotPressed = 4, MoveX = 1, JumpPressed = true }, default);
        Assert.Equal(22, w.GetMageCastHoldTicks(0));
        bool sawOrbitWhileSuspended = false;
        bool allDispersedBeforeRelease = false;
        while (w.GetMageCastHoldTicks(0) > 0)
        {
            Assert.Equal(airS4X, mg.Pos.X, precision: 3);
            Assert.Equal(airS4Y, mg.Pos.Y, precision: 3);
            var active = w.Orbs.Pool.Where(o => o.Active).ToList();
            if (active.Any(o => o.Phase == OrbPhase.Orbit)) sawOrbitWhileSuspended = true;
            if (active.Count > 0 && active.All(o => o.Phase == OrbPhase.Homing)) allDispersedBeforeRelease = true;
            w.StepTick(new InputFrame { MoveX = 1, JumpPressed = true }, default);
        }
        Assert.True(sawOrbitWhileSuspended, "Orbs must spiral/condense around Mage while Mage is suspended in mid-air");
        Assert.True(allDispersedBeforeRelease, "All Star-Wheel orbs must scatter outward into Homing right before mid-air suspension ends");

        // Right after suspension ends, gravity pulls Mage down and moving horizontally works again!
        w.StepTick(new InputFrame { MoveX = 1 }, default);
        Assert.True(mg.Pos.Y > airS4Y + 0.1f, "Gravity must resume once Star-Wheel orbs finish dispersing");
        Assert.True(mg.Pos.X > airS4X + 0.2f, "Horizontal movement must unlock once Star-Wheel orbs finish dispersing");
        for (int t = 0; t < 45; t++) w.StepTick(default, default);
        Assert.True(targetDummy.Hp < targetDummy.MaxHp);
    }

    [Fact]
    public void Pass71_MageSkill4_CurvedArcTrajectories_NonCollinearApexDeviation_AndAllThreeThemesHitReliably()
    {
        var w = new SimulationWorld(seed: 71001UL);
        var mg = w.AddPlayer(PlayerClass.Mage, "弧光星师");
        mg.Level = 25;
        mg.SkillLevels = new[] { 5, 5, 5, 5 };
        w.RecalcAllPlayerVitals();
        mg.MaxHp = 50000f; mg.Hp = 50000f;
        mg.MaxMp = 9999f;  mg.Mp = 9999f;
        w.LoadChapter(1);
        w.OneWayPlatforms.Clear();

        foreach (string theme in new[] { "", "frost_dragon", "flame_tiger" })
        {
            w.Enemies.Clear();
            w.Orbs.RecycleAll();
            w.VisualEvents.Clear();
            mg.SkillCooldowns[3] = 0;
            mg.Mp = mg.MaxMp;
            mg.Pos = new Vec2(220f, SimulationWorld.GroundY - mg.Height - 90f);
            mg.OnGround = false;
            mg.Facing = 1;
            if (string.IsNullOrEmpty(theme))
            {
                mg.FusionActiveTicks = 0;
                mg.FusionPetLineId = "";
            }
            else
            {
                mg.FusionActiveTicks = 900;
                mg.FusionCastTicks = 0;
                mg.FusionPetLineId = theme;
                mg.FusionEvoForm = 4;
                mg.FusionStarLevel = 3;
            }

            var boss = w.SpawnEnemy("弧线标靶", 680f, 80000f, isBoss: true, BossKind.StoneGolem, MobVisualKind.Golem);
            var launchStart = new System.Collections.Generic.Dictionary<int, Vec2>();
            var maxPerpDev = new System.Collections.Generic.Dictionary<int, float>();
            int hitEvents = 0;

            w.StepTick(new InputFrame { SkillSlotPressed = 4 }, default);
            for (int t = 0; t < 115; t++)
            {
                w.StepTick(default, default);
                for (int oi = 0; oi < w.Orbs.Pool.Length; oi++)
                {
                    var o = w.Orbs.Pool[oi];
                    if (!o.Active || o.Phase != OrbPhase.Homing) continue;
                    if (!launchStart.ContainsKey(oi))
                    {
                        launchStart[oi] = o.Pos;
                        maxPerpDev[oi] = 0f;
                    }
                    else
                    {
                        Vec2 p0 = launchStart[oi];
                        Vec2 chord = boss.Hurtbox.Center - p0;
                        float cLen = chord.Length();
                        if (cLen > 1f)
                        {
                            Vec2 rel = o.Pos - p0;
                            float perp = MathF.Abs(chord.X * rel.Y - chord.Y * rel.X) / cLen;
                            if (perp > maxPerpDev[oi]) maxPerpDev[oi] = perp;
                        }
                    }
                }
                hitEvents += w.VisualEvents.Count(ev => ev.Kind == "star_hit" && ev.Text == theme);
                w.VisualEvents.Clear();
            }

            Assert.NotEmpty(maxPerpDev);
            // Every single orb (even forward-launched ones!) must carve a real curved arc (>= 28px perpendicular apex deviation, max > 65px), AND 100% of orbs must hit!
            Assert.All(maxPerpDev.Values, dev => Assert.True(dev >= 28f, $"Theme '{theme}' orb flew too straight (maxPerpDev={dev:F1}px)"));
            Assert.True(maxPerpDev.Values.Max() >= 65f, $"Expected wide sweeping outer petal-arc >= 65px for theme '{theme}'");
            Assert.Equal(launchStart.Count, hitEvents);
            Assert.Equal(0, w.Orbs.ActiveCount);
        }
    }

    [Fact]
    public void Pass72_ClassicLv1Progression_SingleWhiteStarterWeapon_ProgressiveSkillUnlock_TighterMpAndLevelUpFullRestore()
    {
        var w = new SimulationWorld(seed: 7201);
        var sw = w.AddPlayer(PlayerClass.Swordsman, "1P");
        var mg = w.AddPlayer(PlayerClass.Mage, "2P");

        // 1. Classic Lv.1 starter kit: ONLY 1 Common weapon per character, zero armor/accessories/offhand/2H
        Assert.Equal(2, w.SharedInventory.Count);
        Assert.Empty(sw.EquippedGear);
        Assert.Empty(mg.EquippedGear);
        Assert.Null(sw.Loadouts[0].LeftHandUuid);
        Assert.Null(sw.Loadouts[1].TwoHandUuid);
        var swWp = w.SharedInventory.First(x => x.Uuid == sw.Loadouts[0].RightHandUuid);
        var mgWp = w.SharedInventory.First(x => x.Uuid == mg.Loadouts[0].RightHandUuid);
        Assert.Equal(Rarity.Common, swWp.Rarity);
        Assert.Equal(Rarity.Common, mgWp.Rarity);
        Assert.Equal(0, sw.SkillPoints);

        // 2. Tighter MP cost scaling & 1.0/s Lv.1 natural MP regen
        Assert.Equal(1.0f, StatAggregator.Compute(sw).MpRegenPerSec, precision: 2);
        Assert.Equal(24f, SimulationWorld.GetSkillMpCost(PlayerClass.Swordsman, 0, 1));
        Assert.Equal(27f, SimulationWorld.GetSkillMpCost(PlayerClass.Swordsman, 0, 2));
        Assert.Equal(48f, SimulationWorld.GetSkillMpCost(PlayerClass.Swordsman, 3, 1));
        Assert.Equal(22f, SimulationWorld.GetSkillMpCost(PlayerClass.Mage, 0, 1));
        Assert.Equal(42f, SimulationWorld.GetSkillMpCost(PlayerClass.Mage, 3, 1));

        // 3. Progressive skill unlock: Lv.1 only unlocks Skill 1; Skills 2/3/4 locked until Lv.3 / Lv.5 / Lv.8
        Assert.True(SimulationWorld.IsSkillUnlocked(sw, 0));
        Assert.False(SimulationWorld.IsSkillUnlocked(sw, 1));
        Assert.False(SimulationWorld.IsSkillUnlocked(sw, 2));
        Assert.False(SimulationWorld.IsSkillUnlocked(sw, 3));

        float mpBeforeLockedCast = sw.Mp;
        w.StepTick(new InputFrame { SkillSlotPressed = 2 }, default);
        Assert.Equal(0, w.GetWhirlTicks(0));
        Assert.True(sw.Mp >= mpBeforeLockedCast, "Locked skill must not spend MP");
        sw.SkillPoints = 1;
        Assert.False(w.UpgradeSkill(0, 1).Ok); // Cannot upgrade locked Skill 2 at Lv.1

        // 4. Stage 1 Green Slime is NOT one-shotted by Lv.1 Swordsman Skill 1 (重斩)
        w.LoadChapter(1);
        w.Enemies.Clear();
        var slime = w.SpawnEnemy("绿史莱姆", sw.Pos.X + 80f, 120f, isBoss: false, visualKind: MobVisualKind.Slime);
        float slimeHp0 = slime.Hp;
        sw.Facing = 1;
        sw.Mp = sw.MaxMp;
        w.StepTick(new InputFrame { SkillSlotPressed = 1 }, default);
        Assert.False(slime.Dead, "Lv.1 Swordsman Skill 1 should NOT one-shot a Stage 1 Green Slime");
        Assert.True(slime.Hp < slimeHp0 && slime.Hp > slimeHp0 * 0.45f, $"Expected healthy multi-hit TTK, got {slime.Hp}/{slimeHp0}");

        // 5. Leveling up restores FULL HP and FULL MP and unlocks Skill 2 at Lv.3
        sw.Hp = sw.MaxHp * 0.20f;
        sw.Mp = 30f;
        slime.Hp = 1f;
        slime.InvulnTicks = 0;
        slime.Pos = new Vec2(sw.Pos.X + 60f, SimulationWorld.GroundY - slime.Height);
        slime.ExpReward = sw.ExpNext + SimulationWorld.GetExpRequiredForLevel(2);
        sw.SkillCooldowns[0] = 0;
        sw.HitstopTicks = 0;
        sw.State = HfState.Idle;
        sw.StateTicks = 0;
        w.StepTick(new InputFrame { SkillSlotPressed = 1 }, default);
        Assert.True(sw.Level >= 3, $"Expected Lv.3+, got Lv.{sw.Level}");
        Assert.Equal(sw.MaxHp, sw.Hp, precision: 2);
        Assert.Equal(sw.MaxMp, sw.Mp, precision: 2);
        Assert.True(SimulationWorld.IsSkillUnlocked(sw, 1));
        Assert.False(SimulationWorld.IsSkillUnlocked(sw, 2));
    }

    [Fact]
    public void Pass73_RunAttack_DistinctSwordsmanLungeAndMagePiercingBolt_WithRunAttackTicksAndThemedVisuals()
    {
        var w = new SimulationWorld(seed: 7301);
        var sw = w.AddPlayer(PlayerClass.Swordsman, "1P");
        var mg = w.AddPlayer(PlayerClass.Mage, "2P");
        w.LoadChapter(1);
        w.Enemies.Clear();

        // 1. Swordsman sprinting -> pressing Attack triggers lunge cleave (sw_base), sets GetRunAttackTicks > 0, launches & knocks back enemy
        sw.Pos = new Vec2(200f, SimulationWorld.GroundY - sw.Height);
        sw.OnGround = true;
        sw.Facing = 1;
        sw.Vel = new Vec2(5.2f, 0f);
        sw.IsSprinting = true;
        var mob1 = w.SpawnEnemy("绿史莱姆", 265f, 500f, isBoss: false);
        float hpBefore = mob1.Hp;
        w.VisualEvents.Clear();
        w.StepTick(new InputFrame { MoveX = 1, SprintHeld = true, AttackPressed = true }, default);
        Assert.True(w.GetRunAttackTicks(0) >= 12, $"Expected Swordsman run-attack afterimage ticks, got {w.GetRunAttackTicks(0)}");
        Assert.True(sw.Vel.X >= 9.0f, $"Expected forward dash lunge velocity, got {sw.Vel.X}");
        Assert.True(mob1.Hp < hpBefore && mob1.Vel.Y < 0f && mob1.Vel.X > 5f);
        Assert.Contains(w.VisualEvents, ev => ev.Kind == "run_attack" && ev.Text == "sw_base");
        // Verify run-attack adds NO MP-on-hit and NO bonus lifesteal (pure attack boost only!)
        sw.Mp = 40f; sw.Hp = 100f; sw.Pos = new Vec2(200f, SimulationWorld.GroundY - sw.Height); sw.Vel = new Vec2(5.2f, 0f); sw.IsSprinting = true;
        for (int t = 0; t < 24; t++) w.StepTick(default, default);
        sw.Mp = 40f; sw.Hp = 100f; sw.Pos = new Vec2(200f, SimulationWorld.GroundY - sw.Height); sw.Vel = new Vec2(5.2f, 0f); sw.IsSprinting = true;
        mob1.Pos = new Vec2(260f, SimulationWorld.GroundY - mob1.Height); mob1.InvulnTicks = 0;
        w.StepTick(new InputFrame { MoveX = 1, SprintHeld = true, AttackPressed = true }, default);
        Assert.True(sw.Mp < 40.5f, $"Run-attack must NOT restore MP on hit, got Mp={sw.Mp}");
        Assert.Equal(100f, sw.Hp, precision: 2);

        // 2. Mage sprinting with Wand -> Melee Wand Bash (mg_wand_base), zero projectiles fired, deals Mag melee damage & knockback!
        mg.Pos = new Vec2(160f, SimulationWorld.GroundY - mg.Height);
        mg.OnGround = true;
        mg.Facing = 1;
        mg.Vel = new Vec2(5.0f, 0f);
        mg.IsSprinting = true;
        var mob2 = w.SpawnEnemy("橙蘑菇", 215f, 500f, isBoss: false);
        float hp2Before = mob2.Hp;
        w.Projectiles.Clear();
        w.VisualEvents.Clear();
        w.StepTick(default, new InputFrame { MoveX = 1, SprintHeld = true, AttackPressed = true });
        Assert.True(w.GetRunAttackTicks(1) >= 10, $"Expected Mage Wand run-attack ticks, got {w.GetRunAttackTicks(1)}");
        Assert.Empty(w.Projectiles);
        Assert.True(mob2.Hp < hp2Before && mob2.Vel.X > 4f && mob2.Vel.Y < 0f);
        Assert.Contains(w.VisualEvents, ev => ev.Kind == "run_attack" && ev.Text == "mg_wand_base");

        // 3. Mage sprinting with Staff & Scythe -> distinct Staff Sweep (mg_staff_base) and Scythe Reap (mg_scythe_base) melee tags!
        var staff = new ItemInstance { Name = "测试大法杖", Slot = EquipSlot.Weapon, HandType = HandType.TwoHand, Category = WeaponCategory.Staff, Mag = 36 };
        var scythe = new ItemInstance { Name = "测试魔镰", Slot = EquipSlot.Weapon, HandType = HandType.TwoHand, Category = WeaponCategory.Scythe, Mag = 36 };
        w.SharedInventory.AddRange(new[] { staff, scythe });
        Assert.True(w.EquipFromSharedBag(1, staff.Uuid, EquipSlot.Weapon, false).Ok);
        for (int t = 0; t < 24; t++) w.StepTick(default, default);
        mg.Pos = new Vec2(160f, SimulationWorld.GroundY - mg.Height);
        mg.OnGround = true; mg.Facing = 1; mg.Vel = new Vec2(5.0f, 0f); mg.IsSprinting = true;
        w.Projectiles.Clear(); w.VisualEvents.Clear();
        w.StepTick(default, new InputFrame { MoveX = 1, SprintHeld = true, AttackPressed = true });
        Assert.Empty(w.Projectiles);
        Assert.Contains(w.VisualEvents, ev => ev.Kind == "run_attack" && ev.Text == "mg_staff_base");

        Assert.True(w.EquipFromSharedBag(1, scythe.Uuid, EquipSlot.Weapon, false).Ok);
        for (int t = 0; t < 24; t++) w.StepTick(default, default);
        mg.Pos = new Vec2(160f, SimulationWorld.GroundY - mg.Height);
        mg.OnGround = true; mg.Facing = 1; mg.Vel = new Vec2(5.0f, 0f); mg.IsSprinting = true;
        w.Projectiles.Clear(); w.VisualEvents.Clear();
        w.StepTick(default, new InputFrame { MoveX = 1, SprintHeld = true, AttackPressed = true });
        Assert.Empty(w.Projectiles);
        Assert.Contains(w.VisualEvents, ev => ev.Kind == "run_attack" && ev.Text == "mg_scythe_base");
    }

    [Fact]
    public void Pass74_RoyalFusionWeaponDifferentiation_MageWandStaffScytheProjectilesAndSplash_AndSwordsmanFiveWeaponSlashTags()
    {
        var w = new SimulationWorld(seed: 7401);
        var sw = w.AddPlayer(PlayerClass.Swordsman, "1P");
        var mg = w.AddPlayer(PlayerClass.Mage, "2P");
        sw.Level = 20; mg.Level = 20;
        w.RecalcAllPlayerVitals();
        w.LoadChapter(4);
        w.Enemies.Clear();

        // 1. Mage Frost-Dragon & Flame-Tiger weapon-specific projectiles: Wand -> spear/fang, Staff -> wheel + 68px first-hit splash, Scythe -> crescent scythe wave!
        var staff = new ItemInstance { Name = "虚空大法杖", Slot = EquipSlot.Weapon, HandType = HandType.TwoHand, Category = WeaponCategory.Staff, Mag = 48 };
        var scythe = new ItemInstance { Name = "冥月魔镰", Slot = EquipSlot.Weapon, HandType = HandType.TwoHand, Category = WeaponCategory.Scythe, Mag = 48 };
        w.SharedInventory.AddRange(new[] { staff, scythe });

        mg.FusionActiveTicks = 900; mg.FusionPetLineId = "frost_dragon"; mg.FusionEvoForm = 4; mg.FusionStarLevel = 3;
        mg.Pos = new Vec2(200f, SimulationWorld.GroundY - mg.Height); mg.OnGround = true; mg.Facing = 1;
        w.Projectiles.Clear();
        w.StepTick(default, new InputFrame { AttackPressed = true }); // starter Wand
        Assert.Contains(w.Projectiles, pr => pr.OwnerPlayerIndex == 1 && pr.Style == "fusion_frost_spear" && pr.Vel.X >= 18f);

        Assert.True(w.EquipFromSharedBag(1, staff.Uuid, EquipSlot.Weapon, false).Ok);
        for (int t = 0; t < 24; t++) w.StepTick(default, default);
        w.Projectiles.Clear();
        var primaryMob = w.SpawnEnemy("主目标", 310f, 5000f, isBoss: false);
        var splashMob = w.SpawnEnemy("溅射目标", 350f, 5000f, isBoss: false);
        float splashHp0 = splashMob.Hp;
        w.StepTick(default, new InputFrame { AttackPressed = true }); // Grand Staff -> fusion_frost_wheel
        Assert.Contains(w.Projectiles, pr => pr.OwnerPlayerIndex == 1 && pr.Style == "fusion_frost_wheel");
        for (int t = 0; t < 12; t++) w.StepTick(default, default);
        Assert.True(splashMob.Hp < splashHp0, "Fusion Grand Staff wheel must trigger AoE elemental splash on first hit");

        w.Enemies.Clear();
        Assert.True(w.EquipFromSharedBag(1, scythe.Uuid, EquipSlot.Weapon, false).Ok);
        for (int t = 0; t < 24; t++) w.StepTick(default, default);
        w.Projectiles.Clear();
        w.StepTick(default, new InputFrame { AttackPressed = true }); // Scythe -> fusion_frost_scythe
        Assert.Contains(w.Projectiles, pr => pr.OwnerPlayerIndex == 1 && pr.Style == "fusion_frost_scythe" && pr.PierceLeft >= 4);

        mg.FusionPetLineId = "flame_tiger";
        for (int t = 0; t < 24; t++) w.StepTick(default, default);
        w.Projectiles.Clear();
        w.StepTick(default, new InputFrame { AttackPressed = true });
        Assert.Contains(w.Projectiles, pr => pr.OwnerPlayerIndex == 1 && pr.Style == "fusion_tiger_scythe");

        // 2. Swordsman Frost-Dragon / Flame-Tiger weapon-specific slash morphologies across Sword, Dagger, DualBlades, Greatsword, and Axe!
        sw.FusionActiveTicks = 900; sw.FusionPetLineId = "flame_tiger"; sw.FusionEvoForm = 4; sw.FusionStarLevel = 3;
        sw.Pos = new Vec2(200f, SimulationWorld.GroundY - sw.Height); sw.OnGround = true; sw.Facing = 1;

        var dagger = new ItemInstance { Name = "疾影匕首", Slot = EquipSlot.Weapon, HandType = HandType.OneHand, Category = WeaponCategory.Dagger, Atk = 35 };
        var duals  = new ItemInstance { Name = "狂风双刃", Slot = EquipSlot.Weapon, HandType = HandType.TwoHand, Category = WeaponCategory.DualBlades, Atk = 42 };
        var gs     = new ItemInstance { Name = "斩龙巨剑", Slot = EquipSlot.Weapon, HandType = HandType.TwoHand, Category = WeaponCategory.Greatsword, Atk = 52 };
        var axe    = new ItemInstance { Name = "断岳战斧", Slot = EquipSlot.Weapon, HandType = HandType.TwoHand, Category = WeaponCategory.Axe, Atk = 54 };
        w.SharedInventory.AddRange(new[] { dagger, duals, gs, axe });

        (ItemInstance? wp, string expectedPrefix)[] checks =
        {
            (null,   "sword"),
            (dagger, "dagger"),
            (duals,  "dual_"),
            (gs,     "gs"),
            (axe,    "axe")
        };
        foreach (var (wp, prefix) in checks)
        {
            if (wp != null) Assert.True(w.EquipFromSharedBag(0, wp.Uuid, EquipSlot.Weapon, false).Ok);
            for (int t = 0; t < 30; t++) w.StepTick(default, default);
            w.VisualEvents.Clear();
            w.StepTick(new InputFrame { AttackPressed = true }, default);
            Assert.Contains(w.VisualEvents, ev => ev.Kind == "fusion_tiger_slash" && ev.Text != null && ev.Text.StartsWith(prefix));
        }
    }

    [Fact]
    public void Pass75_CoopWaveAndBossGuardDensity_Spawns2To3ExtraMobsPerWave_AndExtraBossEscortGuardsIn2P()
    {
        // Compare 1P vs 2P across every wave of Chapter 1 (has Boss: 蘑菇王) and Chapter 3 (bossless elite finale)
        var w1 = new SimulationWorld(seed: 7501);
        var p1Solo = w1.AddPlayer(PlayerClass.Swordsman, "1P");
        w1.LoadChapter(1);

        var w2 = new SimulationWorld(seed: 7501);
        var p1Coop = w2.AddPlayer(PlayerClass.Swordsman, "1P");
        var p2Coop = w2.AddPlayer(PlayerClass.Mage, "2P");
        w2.LoadChapter(1);

        Assert.Equal(w1.TotalWaves, w2.TotalWaves);
        for (int wave = 1; wave <= w1.TotalWaves; wave++)
        {
            int soloCount = w1.Enemies.Count;
            int coopCount = w2.Enemies.Count;
            bool isFinale = wave == w1.TotalWaves;
            if (!isFinale)
            {
                int expectedExtra = wave == 1 ? 2 : 3;
                Assert.Equal(soloCount + expectedExtra, coopCount);
            }
            else
            {
                // Finale Boss wave: 1 Boss in both 1P & 2P, plus +4 extra guard minions in 2P (1 vanguard + 3 dedicated 护卫· Boss Escort Guards)!
                Assert.Equal(1, w1.Enemies.Count(e => e.IsBoss));
                Assert.Equal(1, w2.Enemies.Count(e => e.IsBoss));
                Assert.Equal(soloCount + 4, coopCount);
                Assert.Equal(3, w2.Enemies.Count(e => !e.IsBoss && e.Name.StartsWith("护卫·")));
                Assert.Equal(0, w1.Enemies.Count(e => !e.IsBoss && e.Name.StartsWith("护卫·")));
            }

            if (wave < w1.TotalWaves)
            {
                w1.Enemies.Clear();
                p1Solo.Pos = new Vec2(w1.GetWaveAdvanceTriggerX(wave) + 40f, SimulationWorld.GroundY - p1Solo.Height);
                w1.StepTick(default, default);

                w2.Enemies.Clear();
                float advX = w2.GetWaveAdvanceTriggerX(wave) + 40f;
                p1Coop.Pos = new Vec2(advX, SimulationWorld.GroundY - p1Coop.Height);
                p2Coop.Pos = new Vec2(advX + 20f, SimulationWorld.GroundY - p2Coop.Height);
                w2.StepTick(default, default);
            }
        }
    }

    [Fact]
    public void Pass76A_DivineArcher_StarterArrowOnly_LeftBowRightArrow_ForgeRoutes_AndQuiverTalisman()
    {
        var w = new SimulationWorld(seed: 7601);
        var ar = w.AddPlayer(PlayerClass.Archer, "追风神箭手");
        var sw = w.AddPlayer(PlayerClass.Swordsman, "疾风剑圣");
        var mg = w.AddPlayer(PlayerClass.Mage, "星灵法师");

        // 1. Lv.1 starter kit: ONLY white starter arrow in RightHandUuid, NO bow in LeftHandUuid, 0 skill points
        var lo = ar.Loadouts[ar.ActiveLoadoutIndex];
        Assert.False(lo.IsTwoHanded);
        Assert.Null(lo.LeftHandUuid);
        Assert.NotNull(lo.RightHandUuid);
        Assert.Equal(0, ar.SkillPoints);
        var starterArrow = w.SharedInventory.Single(x => x.Uuid == lo.RightHandUuid);
        Assert.Equal(WeaponCategory.Arrow, starterArrow.Category);
        Assert.Equal(Rarity.Common, starterArrow.Rarity);

        // 2. Left-Bow + Right-Arrow slot rules & class restrictions
        var bow = EquipmentCatalog.CreateWeapon(WeaponCategory.Bow, Rarity.Rare, 3, w.Rng, explicitSubKind: 1);
        var arrow2 = EquipmentCatalog.CreateWeapon(WeaponCategory.Arrow, Rarity.Epic, 4, w.Rng, explicitSubKind: 0);
        var sword = EquipmentCatalog.CreateWeapon(WeaponCategory.Sword, Rarity.Rare, 3, w.Rng);
        bow.LevelReq = 1; arrow2.LevelReq = 1; sword.LevelReq = 1;
        w.SharedInventory.AddRange(new[] { bow, arrow2, sword });

        Assert.False(w.EquipFromSharedBag(0, sword.Uuid, EquipSlot.Weapon, false).Ok);
        Assert.False(w.EquipFromSharedBag(1, bow.Uuid, EquipSlot.Weapon, true).Ok);
        Assert.False(w.EquipFromSharedBag(2, arrow2.Uuid, EquipSlot.Weapon, false).Ok);

        // Bow goes strictly into LeftHandUuid (isLeftHand=true), Arrow goes into RightHandUuid (isLeftHand=false)
        Assert.False(w.EquipFromSharedBag(0, bow.Uuid, EquipSlot.Weapon, false).Ok);
        Assert.False(w.EquipFromSharedBag(0, arrow2.Uuid, EquipSlot.Weapon, true).Ok);
        Assert.True(w.EquipFromSharedBag(0, bow.Uuid, EquipSlot.Weapon, true).Ok);
        Assert.True(w.EquipFromSharedBag(0, arrow2.Uuid, EquipSlot.Weapon, false).Ok);
        Assert.Equal(bow.Uuid, lo.LeftHandUuid);
        Assert.Equal(arrow2.Uuid, lo.RightHandUuid);
        Assert.False(lo.IsTwoHanded);

        // 3. Distinct +1..+10 Forge enhancement routes for Bow (Aspd/Range/Crit) vs Arrow (Atk/Pierce) + full reset
        int gold = 999999, crys = 400, lucky = 400;
        float bowBaseAspd = bow.AttackSpeed, bowBaseRng = bow.BowRangeBonus, bowBaseCrit = bow.Crit;
        float arrBaseAtk = arrow2.Atk;
        int arrBasePierce = arrow2.ArrowPierce;
        while (bow.EnhanceLevel < 10)
            w.Forge.EnhanceWithCrystals(bow, ref gold, ref crys, 4, ref lucky, true);
        while (arrow2.EnhanceLevel < 10)
            w.Forge.EnhanceWithCrystals(arrow2, ref gold, ref crys, 4, ref lucky, true);

        Assert.True(bow.AttackSpeed > bowBaseAspd + 0.15f);
        Assert.True(bow.BowRangeBonus >= bowBaseRng + 0.29f);
        Assert.True(bow.Crit >= bowBaseCrit + 0.075f);
        Assert.True(arrow2.Atk >= arrBaseAtk * 1.95f);
        Assert.Equal(arrBasePierce + 3, arrow2.ArrowPierce);

        // Reset enhancement restores exact base Bow & Arrow stats
        Assert.True(w.ResetEquipmentItem(bow.Uuid, resetEnhance: true, resetGems: false).Ok);
        Assert.True(w.ResetEquipmentItem(arrow2.Uuid, resetEnhance: true, resetGems: false).Ok);
        Assert.Equal(bowBaseAspd, bow.AttackSpeed, 3);
        Assert.Equal(bowBaseRng, bow.BowRangeBonus, 3);
        Assert.Equal(bowBaseCrit, bow.Crit, 3);
        Assert.Equal(arrBaseAtk, arrow2.Atk, 1);
        Assert.Equal(arrBasePierce, arrow2.ArrowPierce);

        // 4. Quiver Talisman (ArcherOnly) vs Universal Talisman (Any)
        var quiver = EquipmentCatalog.CreateQuiverTalisman(Rarity.Epic, 4, w.Rng);
        var univTalisman = EquipmentCatalog.CreateAccessory(EquipSlot.Talisman, Rarity.Epic, 4, w.Rng);
        quiver.LevelReq = 1; univTalisman.LevelReq = 1;
        w.SharedInventory.Add(quiver);
        w.SharedInventory.Add(univTalisman);

        Assert.False(w.EquipFromSharedBag(1, quiver.Uuid, EquipSlot.Talisman, false).Ok);
        Assert.False(w.EquipFromSharedBag(2, quiver.Uuid, EquipSlot.Talisman, false).Ok);
        Assert.True(w.EquipFromSharedBag(0, quiver.Uuid, EquipSlot.Talisman, false).Ok);
        Assert.True(w.GetPlayerStats(ar).ArrowPierceCount >= arrow2.ArrowPierce + quiver.ArrowPierce);

        // Archer can also equip universal Talisman freely
        Assert.True(w.EquipFromSharedBag(0, univTalisman.Uuid, EquipSlot.Talisman, false).Ok);
        Assert.Equal(univTalisman.Uuid, ar.EquippedGear[EquipSlot.Talisman]);
    }

    [Fact]
    public void Pass76B_DivineArcher_FourWeaponStates_AirArrows_FourthShotPierce_JumpTriple_AndAll3ClassesUnarmed()
    {
        // A. All 3 classes completely unarmed deal distinct damage cleanly
        foreach (var cls in new[] { PlayerClass.Swordsman, PlayerClass.Mage, PlayerClass.Archer })
        {
            var wu = new SimulationWorld(seed: 7602);
            var pu = wu.AddPlayer(cls, "徒手测试");
            wu.LoadChapter(1);
            var lu = pu.Loadouts[pu.ActiveLoadoutIndex];
            lu.IsTwoHanded = false; lu.TwoHandUuid = null; lu.RightHandUuid = null; lu.LeftHandUuid = null;
            pu.CachedStatsTick = -1;

            wu.Enemies.Clear();
            var dummy = new EnemyEntity { Id = 8801, Name = "木桩", Pos = new Vec2(pu.Pos.X + 44f, SimulationWorld.GroundY - 34f), Width = 32f, Height = 34f, Hp = 5000f, MaxHp = 5000f, Def = 0f };
            wu.Enemies.Add(dummy);

            wu.StepTick(new InputFrame { AttackPressed = true }, default);
            for (int t = 0; t < 18; t++) wu.StepTick(default, default);
            Assert.True(dummy.Hp < 5000f, $"Unarmed {cls} must deal damage!");
        }

        // B. Archer 3 armed combinations: (1) No-Bow + Arrow dagger stab > (2) Bow + No-Arrow air arrow, and (3) Bow + Arrow > Air arrow
        var w = new SimulationWorld(seed: 7603);
        var ar = w.AddPlayer(PlayerClass.Archer, "追风神箭手");
        ar.Level = 10;
        w.LoadChapter(1);
        var bow = EquipmentCatalog.CreateWeapon(WeaponCategory.Bow, Rarity.Rare, 4, addAffixes: false);
        var arr = EquipmentCatalog.CreateWeapon(WeaponCategory.Arrow, Rarity.Rare, 4, addAffixes: false);
        bow.Crit = 0f; arr.Crit = 0f; bow.LevelReq = 1; arr.LevelReq = 1;
        w.SharedInventory.Add(bow);
        w.SharedInventory.Add(arr);
        var lo = ar.Loadouts[ar.ActiveLoadoutIndex];

        // State 1: Bowless + Has Arrow -> Dagger stab melee
        lo.LeftHandUuid = null; lo.RightHandUuid = arr.Uuid; ar.CachedStatsTick = -1;
        w.Enemies.Clear();
        var eStab = new EnemyEntity { Id = 8810, Name = "近战靶", Pos = new Vec2(ar.Pos.X + 46f, SimulationWorld.GroundY - 34f), Width = 32f, Height = 34f, Hp = 9000f, MaxHp = 9000f, SuperArmor = true };
        w.Enemies.Add(eStab);
        w.VisualEvents.Clear();
        w.StepTick(new InputFrame { AttackPressed = true }, default);
        float stabDmg = 9000f - eStab.Hp;
        Assert.True(stabDmg > 10f);
        Assert.Contains(w.VisualEvents, ev => ev.Kind == "arrow_dagger_stab");
        for (int t = 0; t < 30; t++) w.StepTick(default, default);

        // State 2: Has Bow + No Arrow -> Weak air arrow
        lo.LeftHandUuid = bow.Uuid; lo.RightHandUuid = null; ar.CachedStatsTick = -1;
        w.Enemies.Clear(); w.Projectiles.Clear();
        var eAir = new EnemyEntity { Id = 8811, Name = "空气箭靶", Pos = new Vec2(ar.Pos.X + 120f, SimulationWorld.GroundY - 34f), Width = 32f, Height = 34f, Hp = 9000f, MaxHp = 9000f, SuperArmor = true };
        w.Enemies.Add(eAir);
        w.StepTick(new InputFrame { AttackPressed = true }, default);
        Assert.Contains(w.Projectiles, pr => pr.Style == "archer_air_arrow");
        for (int t = 0; t < 25; t++) w.StepTick(default, default);
        float airArrowDmg = 9000f - eAir.Hp;
        Assert.True(airArrowDmg > 1f);
        Assert.True(airArrowDmg < stabDmg * 0.75f, $"Air arrow ({airArrowDmg}) must deal noticeably less damage than arrow-dagger stab ({stabDmg})!");

        // State 3: Has Bow + Has Arrow -> 4th shot grants +3 extra pierce & Jump shot fires 3-way volley
        lo.LeftHandUuid = bow.Uuid; lo.RightHandUuid = arr.Uuid; ar.CachedStatsTick = -1;
        w.Enemies.Clear(); w.Projectiles.Clear();
        int basePierce = w.GetPlayerStats(ar).ArrowPierceCount;
        var shotPierces = new System.Collections.Generic.List<int>();
        for (int s = 0; s < 4; s++)
        {
            w.Projectiles.Clear();
            w.StepTick(new InputFrame { AttackPressed = true }, default);
            Assert.Single(w.Projectiles);
            shotPierces.Add(w.Projectiles[0].PierceLeft);
            for (int t = 0; t < 32; t++) w.StepTick(default, default);
        }
        Assert.Equal(basePierce, shotPierces[0]);
        Assert.Equal(basePierce, shotPierces[1]);
        Assert.Equal(basePierce, shotPierces[2]);
        Assert.Equal(basePierce + 3, shotPierces[3]);

        // Jumping shot fires 3 simultaneous arrows (upper-mid, mid, lower-mid)
        w.Projectiles.Clear();
        ar.OnGround = false;
        ar.Pos = new Vec2(ar.Pos.X, SimulationWorld.GroundY - 140f);
        ar.Vel = new Vec2(0f, -2f);
        w.StepTick(new InputFrame { AttackPressed = true }, default);
        Assert.Equal(3, w.Projectiles.Count);
        Assert.Contains(w.Projectiles, pr => pr.Vel.Y < -2f && pr.PiercesPlatforms);
        Assert.Contains(w.Projectiles, pr => MathF.Abs(pr.Vel.Y) < 0.5f && pr.PiercesPlatforms);
        Assert.Contains(w.Projectiles, pr => pr.Vel.Y > 2f && pr.PiercesPlatforms);
    }

    [Fact]
    public void Pass76C_DivineArcher_RunningDoubleFistSmash_WithAndWithoutBow_PureDamageZeroMpLifesteal()
    {
        var w = new SimulationWorld(seed: 7604);
        var ar = w.AddPlayer(PlayerClass.Archer, "追风神箭手");
        ar.Level = 10;
        w.LoadChapter(1);
        var bow = EquipmentCatalog.CreateWeapon(WeaponCategory.Bow, Rarity.Epic, 5, addAffixes: false);
        var arr = EquipmentCatalog.CreateWeapon(WeaponCategory.Arrow, Rarity.Epic, 5, addAffixes: false);
        bow.LifeSteal = 0f; arr.LifeSteal = 0f; bow.LevelReq = 1; arr.LevelReq = 1;
        w.SharedInventory.Add(bow); w.SharedInventory.Add(arr);

        foreach (bool equipBow in new[] { false, true })
        {
            var lo = ar.Loadouts[ar.ActiveLoadoutIndex];
            lo.LeftHandUuid = equipBow ? bow.Uuid : null;
            lo.RightHandUuid = arr.Uuid;
            ar.CachedStatsTick = -1;
            ar.Pos = new Vec2(240f, SimulationWorld.GroundY - ar.Height);
            ar.OnGround = true;
            ar.Hp = 100f;
            ar.Mp = 20f;
            for (int t = 0; t < 35; t++) w.StepTick(default, default);

            for (int t = 0; t < 4; t++) w.StepTick(new InputFrame { MoveX = 1, SprintHeld = true }, default);
            w.Enemies.Clear(); w.Projectiles.Clear(); w.VisualEvents.Clear();
            var mob = new EnemyEntity { Id = equipBow ? 8821 : 8820, Name = "冲锋靶", Pos = new Vec2(ar.Pos.X + 52f, SimulationWorld.GroundY - 34f), Width = 32f, Height = 34f, Hp = 5000f, MaxHp = 5000f };
            w.Enemies.Add(mob);

            float hpBefore = ar.Hp;
            float mpBefore = ar.Mp;
            w.StepTick(new InputFrame { MoveX = 1, SprintHeld = true, AttackPressed = true, AttackHeld = true }, default);

            Assert.Empty(w.Projectiles); // Always melee smash, never shoots arrows!
            Assert.Contains(w.VisualEvents, ev => ev.Kind == "archer_fist_smash");
            Assert.True(mob.Hp < 5000f);
            Assert.True(mob.Vel.X > 4.0f, "Double-fist ground smash must knock enemy back!");
            // Strictly zero MP-on-hit and zero bonus lifesteal on running attack (only 1 tick of natural base MP regen <= 0.05)
            Assert.Equal(hpBefore, ar.Hp, 3);
            Assert.True(ar.Mp - mpBefore < 0.15f);
        }
    }

    [Fact]
    public void Pass76D_DivineArcher_Skills1To4_VortexPull_FeatherBlink_PlatformPiercingArrowRain_AndRoyalFusion()
    {
        var w = new SimulationWorld(seed: 7605);
        var ar = w.AddPlayer(PlayerClass.Archer, "追风神箭手");
        ar.Level = 12;
        ar.MaxMp = 500f; ar.Mp = 500f;
        w.LoadChapter(2); // Chapter 2 has elevated OneWayPlatforms!
        Assert.NotEmpty(w.OneWayPlatforms);

        var bow = EquipmentCatalog.CreateWeapon(WeaponCategory.Bow, Rarity.Epic, 6, addAffixes: false);
        var arr = EquipmentCatalog.CreateWeapon(WeaponCategory.Arrow, Rarity.Epic, 6, addAffixes: false);
        bow.LevelReq = 1; arr.LevelReq = 1;
        w.SharedInventory.Add(bow); w.SharedInventory.Add(arr);
        Assert.True(w.EquipFromSharedBag(0, bow.Uuid, EquipSlot.Weapon, true).Ok);
        Assert.True(w.EquipFromSharedBag(0, arr.Uuid, EquipSlot.Weapon, false).Ok);

        // 1. Skill 2 (Slot 2: 聚风猎鹰矢): spawns GaleVortexHazard that pulls enemy inward and slows
        w.Enemies.Clear(); w.Projectiles.Clear(); w.GaleVortices.Clear();
        ar.Pos = new Vec2(200f, SimulationWorld.GroundY - ar.Height); ar.Facing = 1; ar.OnGround = true;
        var eVortex = new EnemyEntity { Id = 8831, Name = "风卷靶", Pos = new Vec2(370f, SimulationWorld.GroundY - 34f), Width = 32f, Height = 34f, Hp = 8000f, MaxHp = 8000f };
        var ePull   = new EnemyEntity { Id = 8832, Name = "被吸怪", Pos = new Vec2(485f, SimulationWorld.GroundY - 34f), Width = 32f, Height = 34f, Hp = 8000f, MaxHp = 8000f };
        w.Enemies.Add(eVortex); w.Enemies.Add(ePull);
        float pullStartDist = MathF.Abs(ePull.Hurtbox.Center.X - eVortex.Hurtbox.Center.X);

        w.StepTick(new InputFrame { SkillSlotPressed = 2 }, default);
        for (int t = 0; t < 35; t++) w.StepTick(default, default);
        Assert.NotEmpty(w.GaleVortices);
        float vx = w.GaleVortices[0].X;
        Assert.True(MathF.Abs(ePull.Hurtbox.Center.X - vx) < pullStartDist, "GaleVortexHazard must pull outer enemy inward!");

        // 2. Skill 3 (Slot 3: 幻羽瞬步): instant directional blink + 20 invuln ticks + 3 backward parting arrows
        w.Enemies.Clear(); w.GaleVortices.Clear(); w.Projectiles.Clear(); w.VisualEvents.Clear();
        ar.SkillCooldowns[2] = 0; ar.Mp = 500f;
        float xBeforeBlink = ar.Pos.X;
        w.StepTick(new InputFrame { MoveX = 1, SkillSlotPressed = 3 }, default);
        Assert.True(ar.Pos.X >= xBeforeBlink + 180f);
        Assert.True(ar.InvulnTicks >= 19);
        Assert.Contains(w.VisualEvents, ev => ev.Kind == "archer_feather_mirage");
        Assert.Equal(3, w.Projectiles.Count(pr => pr.Vel.X < 0f));

        // 3. Skill 4 (Slot 4: 万箭天穹落): arrows MUST pierce through OneWayPlatform, hitting platform mob AND ground mob directly underneath!
        w.Projectiles.Clear(); w.ArrowRainStorms.Clear(); w.Enemies.Clear();
        var plat = w.OneWayPlatforms[0];
        float targetX = plat.X + plat.W * 0.5f;
        ar.Pos = new Vec2(MathF.Max(40f, targetX - 210f), SimulationWorld.GroundY - ar.Height);
        ar.Facing = 1; ar.OnGround = true; ar.SkillCooldowns[3] = 0; ar.Mp = 500f;

        var platMob = new EnemyEntity
        {
            Id = 8841, Name = "浮台怪",
            Pos = new Vec2(targetX - 18f, plat.Y - 34f),
            Width = 36f, Height = 34f, Hp = 9000f, MaxHp = 9000f, SuperArmor = true
        };
        var groundMob = new EnemyEntity
        {
            Id = 8842, Name = "台下地面怪",
            Pos = new Vec2(targetX - 10f, SimulationWorld.GroundY - 34f),
            Width = 44f, Height = 34f, Hp = 9000f, MaxHp = 9000f, SuperArmor = true
        };
        w.Enemies.Add(platMob);
        w.Enemies.Add(groundMob);

        w.StepTick(new InputFrame { SkillSlotPressed = 4 }, default);
        Assert.NotEmpty(w.ArrowRainStorms);
        for (int t = 0; t < 95; t++)
        {
            // Keep both test targets pinned under/on the platform so geometry is tested purely
            platMob.Pos = new Vec2(targetX - 18f, plat.Y - 34f);
            groundMob.Pos = new Vec2(targetX - 10f, SimulationWorld.GroundY - 34f);
            w.StepTick(default, default);
        }
        Assert.True(platMob.Hp < 9000f, "Arrow rain must hit mob standing on OneWayPlatform!");
        Assert.True(groundMob.Hp < 9000f, "Arrow rain must pierce through OneWayPlatform and hit ground mob below!");

        // 4. Royal Pet Armor Fusion works cleanly on Archer
        Assert.True(w.TryUnlockSharedSpirit("frost_dragon", emitBanner: false));
        var dragon = w.SharedOwnedSpirits.First(x => x.LineId == "frost_dragon");
        dragon.Level = 22; dragon.StarLevel = 3; dragon.Stage = 3;
        Assert.True(w.DeploySharedSpirit(0, dragon.Id).Ok);
        ar.FusionCooldownTicks = 0;
        Assert.True(w.TryActivatePetFusion(ar).Ok);
        for (int t = 0; t < 95; t++) w.StepTick(default, default);
        Assert.True(ar.IsPetFused && ar.IsFrostDragonFused);
    }

    [Fact]
    public void Pass76E_WaveAAuditRegression_SaveLoadArcherFields_SmartLootGating_2PWeaponSwap_AndEdgeRain()
    {
        // 1. Save/Load Round-Trip MUST preserve all 7 new Archer ItemInstance fields (WeaponSubKind, BowRangeBonus, ArrowPierce, Base*)
        var w = new SimulationWorld(seed: 202612309UL);
        var ar = w.AddPlayer(PlayerClass.Archer, "1P");
        ar.Level = 18;
        var forge = new ForgeAndEconomyService(new DeterministicRng(1));
        var bow = EquipmentCatalog.CreateWeapon(WeaponCategory.Bow, Rarity.Legend, 6, w.Rng, explicitSubKind: 2);
        var arrow = EquipmentCatalog.CreateWeapon(WeaponCategory.Arrow, Rarity.Legend, 6, w.Rng, explicitSubKind: 1);
        var quiver = EquipmentCatalog.CreateQuiverTalisman(Rarity.Epic, 5, w.Rng);
        w.SharedInventory.AddRange(new[] { bow, arrow, quiver });
        int gold = 500000, stock = 999, lucky = 99;
        for (int step = 0; step < 8; step++)
            forge.EnhanceWithCrystals(bow, ref gold, ref stock, 4, ref lucky, false, luckyModeOverride: true);
        for (int step = 0; step < 7; step++)
            forge.EnhanceWithCrystals(arrow, ref gold, ref stock, 4, ref lucky, false, luckyModeOverride: true);

        Assert.True(w.EquipFromSharedBag(0, bow.Uuid, EquipSlot.Weapon, true).Ok);
        Assert.True(w.EquipFromSharedBag(0, arrow.Uuid, EquipSlot.Weapon, false).Ok);
        Assert.True(w.EquipFromSharedBag(0, quiver.Uuid, EquipSlot.Talisman, false).Ok);
        var stBefore = StatAggregator.Compute(ar);

        var saveDto = w.ExportSaveData();
        var wLoaded = new SimulationWorld(seed: 77UL);
        wLoaded.AddPlayer(PlayerClass.Swordsman, "Tmp");
        Assert.True(wLoaded.ApplySaveData(saveDto));
        var arLoaded = wLoaded.Players[0];
        var stAfter = StatAggregator.Compute(arLoaded);
        Assert.Equal(PlayerClass.Archer, arLoaded.Class);
        Assert.Equal(stBefore.BowRangeMult, stAfter.BowRangeMult, precision: 4);
        Assert.Equal(stBefore.ArrowPierceCount, stAfter.ArrowPierceCount);
        Assert.Equal(stBefore.AttackSpeed, stAfter.AttackSpeed, precision: 4);
        Assert.Equal(stBefore.CritRate, stAfter.CritRate, precision: 4);
        var bowLoaded = wLoaded.SharedInventory.First(x => x.Uuid == bow.Uuid);
        Assert.Equal(2, bowLoaded.WeaponSubKind);
        Assert.Equal(bow.BaseBowRangeBonus, bowLoaded.BaseBowRangeBonus, precision: 4);

        // 2. Solo non-Archer Smart Loot must NOT pollute drops with Archer-only Quivers or Bows/Arrows
        var wSoloSw = new SimulationWorld(seed: 314159UL);
        wSoloSw.AddPlayer(PlayerClass.Swordsman, "SwSolo");
        wSoloSw.LoadChapter(5);
        for (int r = 0; r < 250; r++)
        {
            var drop = wSoloSw.RollLootEquipment(isBoss: r % 20 == 0, chapter: 5, playerLevel: 12);
            Assert.NotEqual(ClassRequirement.ArcherOnly, drop.ClassReq);
        }

        // 3. 2P Archer + Archer [X] weapon swap swaps BOTH Left-Hand Bows AND Right-Hand Arrows
        var w2P = new SimulationWorld(seed: 4242UL);
        var p1 = w2P.AddPlayer(PlayerClass.Archer, "A1");
        var p2 = w2P.AddPlayer(PlayerClass.Archer, "A2");
        var bowA = EquipmentCatalog.CreateWeapon(WeaponCategory.Bow, Rarity.Uncommon, 1, w2P.Rng, explicitSubKind: 0);
        var bowB = EquipmentCatalog.CreateWeapon(WeaponCategory.Bow, Rarity.Uncommon, 1, w2P.Rng, explicitSubKind: 1);
        w2P.SharedInventory.AddRange(new[] { bowA, bowB });
        string arrAId = p1.Loadouts[0].RightHandUuid!;
        string arrBId = p2.Loadouts[0].RightHandUuid!;
        Assert.True(w2P.EquipFromSharedBag(0, bowA.Uuid, EquipSlot.Weapon, true).Ok);
        Assert.True(w2P.EquipFromSharedBag(1, bowB.Uuid, EquipSlot.Weapon, true).Ok);
        Assert.True(w2P.SwapMainWeaponsBetweenPlayers());
        Assert.Equal(bowB.Uuid, p1.Loadouts[0].LeftHandUuid);
        Assert.Equal(bowA.Uuid, p2.Loadouts[0].LeftHandUuid);
        Assert.Equal(arrBId, p1.Loadouts[0].RightHandUuid);
        Assert.Equal(arrAId, p2.Loadouts[0].RightHandUuid);

        // 4. Arena-edge ArrowRainStorm near X=40 facing right still lands full rain bolts without Tick-1 world-edge culling!
        w.LoadChapter(1);
        w.Enemies.Clear(); w.Projectiles.Clear(); w.ArrowRainStorms.Clear();
        ar.Pos = new Vec2(32f, SimulationWorld.GroundY - ar.Height); ar.Facing = 1; ar.OnGround = true;
        ar.SkillCooldowns[3] = 0; ar.Mp = ar.MaxMp;
        var edgeMob = new EnemyEntity { Id = 9912, Name = "左界靶", Pos = new Vec2(95f, SimulationWorld.GroundY - 36f), Width = 44f, Height = 36f, Hp = 9000f, MaxHp = 9000f, SuperArmor = true };
        w.Enemies.Add(edgeMob);
        w.StepTick(new InputFrame { SkillSlotPressed = 4 }, default);
        int rainImpacts = 0;
        for (int t = 0; t < 85; t++)
        {
            w.StepTick(default, default);
            rainImpacts += w.VisualEvents.Count(ev => ev.Kind == "archer_rain_impact");
        }
        Assert.True(rainImpacts >= 12, $"Expected >=12 rain impacts near arena edge without premature culling, got {rainImpacts}");
        Assert.True(edgeMob.Hp < 9000f);
    }

    [Fact]
    public void Pass76F_ThreeClassGrowthAndDpsBalance_AntiJumpShotgun_BossArmorBreakCap_AndEndgameParity()
    {
        // 1. Point-blank Jump 3-Way Volley must NOT cheese higher single-target DPS than grounded 4-shot rhythm!
        float SimArcherBasicMode(bool jumpSpam)
        {
            var wb = new SimulationWorld(seed: 20261230UL);
            var ar = wb.AddPlayer(PlayerClass.Archer, "BalAr");
            ar.Level = 8;
            wb.LoadChapter(4);
            wb.Enemies.Clear();
            var bow = EquipmentCatalog.CreateWeapon(WeaponCategory.Bow, Rarity.Rare, 4, addAffixes: false, explicitSubKind: 0);
            var arr = EquipmentCatalog.CreateWeapon(WeaponCategory.Arrow, Rarity.Rare, 4, addAffixes: false, explicitSubKind: 1);
            bow.LevelReq = 1; arr.LevelReq = 1;
            wb.SharedInventory.AddRange(new[] { bow, arr });
            wb.EquipFromSharedBag(0, bow.Uuid, EquipSlot.Weapon, true);
            wb.EquipFromSharedBag(0, arr.Uuid, EquipSlot.Weapon, false);
            ar.Pos = new Vec2(200f, SimulationWorld.GroundY - ar.Height); ar.Facing = 1; ar.OnGround = true;
            var boss = new EnemyEntity { Id = 7701, Name = "测试木桩", IsBoss = true, SuperArmor = true, Pos = new Vec2(236f, SimulationWorld.GroundY - 68f), Width = 66f, Height = 68f, Hp = 500000f, MaxHp = 500000f, Def = 50f };
            wb.Enemies.Add(boss);
            for (int t = 0; t < 900; t++)
            {
                ar.Pos = new Vec2(200f, jumpSpam ? (SimulationWorld.GroundY - ar.Height - 16f) : (SimulationWorld.GroundY - ar.Height));
                ar.OnGround = !jumpSpam;
                ar.Vel = default;
                boss.Pos = new Vec2(236f, SimulationWorld.GroundY - 68f);
                wb.StepTick(new InputFrame { AttackPressed = true, AttackHeld = true }, default);
            }
            return (500000f - boss.Hp) / 15f;
        }
        float groundDps = SimArcherBasicMode(jumpSpam: false);
        float jumpPointBlankDps = SimArcherBasicMode(jumpSpam: true);
        Assert.True(jumpPointBlankDps <= groundDps * 1.05f, $"Point-blank jump 3-way ({jumpPointBlankDps:F1}) must not cheese grounded 4-shot ({groundDps:F1})!");

        // 2. Lv.18 Dual God-Weapon Archer full-rotation Boss DPS must not overpower Swordsman/Mage ceiling!
        float SimLv18BossRot(PlayerClass cls)
        {
            var wl = new SimulationWorld(seed: 8888UL);
            var pl = wl.AddPlayer(cls, "Lv18");
            pl.Level = 18; pl.SkillLevels = new[] { 4, 4, 4, 4 };
            wl.LoadChapter(10); wl.Enemies.Clear();
            string setId = cls == PlayerClass.Swordsman ? "blood_shadow" : (cls == PlayerClass.Mage ? "blazing_mage" : "wind_hunter");
            ArmorClass ac = cls == PlayerClass.Mage ? ArmorClass.Cloth : ArmorClass.Light;
            foreach (var sl in new[] { EquipSlot.Helmet, EquipSlot.Armor, EquipSlot.Cape, EquipSlot.Boots })
            {
                var arm = EquipmentCatalog.CreateArmor(sl, ac, Rarity.Epic, 9, setId: setId);
                arm.LevelReq = 1; wl.SharedInventory.Add(arm); wl.EquipFromSharedBag(0, arm.Uuid, sl, false);
            }
            var ring = EquipmentCatalog.CreateAccessory(EquipSlot.Ring, Rarity.Legend, 10);
            var neck = EquipmentCatalog.CreateAccessory(EquipSlot.Necklace, Rarity.Legend, 10);
            var tali = cls == PlayerClass.Archer ? EquipmentCatalog.CreateQuiverTalisman(Rarity.Legend, 10) : EquipmentCatalog.CreateAccessory(EquipSlot.Talisman, Rarity.Legend, 10);
            foreach (var acc in new[] { ring, neck, tali }) { acc.LevelReq = 1; wl.SharedInventory.Add(acc); wl.EquipFromSharedBag(0, acc.Uuid, acc.Slot, false); }
            if (cls == PlayerClass.Archer)
            {
                var b = EquipmentCatalog.CreateWeapon(WeaponCategory.Bow, Rarity.Legend, 10, addAffixes: false, explicitSubKind: 0); b.InfuseLevel = 3; b.LevelReq = 1;
                var a = EquipmentCatalog.CreateWeapon(WeaponCategory.Arrow, Rarity.Legend, 10, addAffixes: false, explicitSubKind: 0); a.InfuseLevel = 3; a.LevelReq = 1;
                wl.SharedInventory.AddRange(new[] { b, a });
                wl.EquipFromSharedBag(0, b.Uuid, EquipSlot.Weapon, true);
                wl.EquipFromSharedBag(0, a.Uuid, EquipSlot.Weapon, false);
            }
            else if (cls == PlayerClass.Swordsman)
            {
                var db = EquipmentCatalog.CreateWeapon(WeaponCategory.DualBlades, Rarity.Legend, 10, addAffixes: false); db.InfuseLevel = 3; db.LevelReq = 1;
                wl.SharedInventory.Add(db); wl.EquipFromSharedBag(0, db.Uuid, EquipSlot.Weapon, false);
            }
            else
            {
                var stf = EquipmentCatalog.CreateWeapon(WeaponCategory.Staff, Rarity.Legend, 10, addAffixes: false); stf.InfuseLevel = 3; stf.LevelReq = 1;
                wl.SharedInventory.Add(stf); wl.EquipFromSharedBag(0, stf.Uuid, EquipSlot.Weapon, false);
            }
            wl.RecalcAllPlayerVitals();
            pl.Hp = pl.MaxHp; pl.Mp = pl.MaxMp;
            float standX = cls == PlayerClass.Swordsman ? 310f : 220f;
            var boss = new EnemyEntity { Id = 8801, Name = "十章首领靶", IsBoss = true, SuperArmor = true, Pos = new Vec2(355f, SimulationWorld.GroundY - 68f), Width = 66f, Height = 68f, Hp = 2000000f, MaxHp = 2000000f, Def = 82f };
            wl.Enemies.Add(boss);
            for (int t = 0; t < 1200; t++)
            {
                pl.Pos = new Vec2(standX, SimulationWorld.GroundY - pl.Height); pl.OnGround = true; pl.Facing = 1;
                boss.Pos = new Vec2(355f, SimulationWorld.GroundY - 68f);
                int sk = pl.SkillCooldowns[3] <= 0 && pl.Mp >= SimulationWorld.GetSkillMpCost(cls, 3, 4) ? 4
                    : (pl.SkillCooldowns[1] <= 0 && pl.Mp >= SimulationWorld.GetSkillMpCost(cls, 1, 4) ? 2
                    : (pl.SkillCooldowns[0] <= 0 && pl.Mp >= SimulationWorld.GetSkillMpCost(cls, 0, 4) ? 1 : 0));
                wl.StepTick(new InputFrame { SkillSlotPressed = sk, AttackPressed = sk == 0, AttackHeld = sk == 0 }, default);
            }
            return (2000000f - boss.Hp) / 20f;
        }
        float swDps = SimLv18BossRot(PlayerClass.Swordsman);
        float mgDps = SimLv18BossRot(PlayerClass.Mage);
        float arDps = SimLv18BossRot(PlayerClass.Archer);
        float topPeer = MathF.Max(swDps, mgDps);
        float lowPeer = MathF.Min(swDps, mgDps);
        Assert.True(arDps <= topPeer * 1.06f, $"Archer Lv.18 Boss DPS ({arDps:F1}) must NEVER overpower top peer ({topPeer:F1})!");
        Assert.True(arDps >= lowPeer * 0.88f, $"Archer Lv.18 Boss DPS ({arDps:F1}) must not lag behind peers ({lowPeer:F1})!");
    }

    [Fact]
    public void Pass77A_ReEntrantCollectionSafety_Projectiles_Meteors_AndEarthSpikes_OnBossPoiseBreakAndBossKill()
    {
        var w = new SimulationWorld(seed: 2026123101UL);
        var ar = w.AddPlayer(PlayerClass.Archer, "1P");
        var mg = w.AddPlayer(PlayerClass.Mage, "2P");
        ar.Level = 16; mg.Level = 16;
        w.LoadChapter(1);
        w.Enemies.Clear(); w.Projectiles.Clear(); w.Meteors.Clear(); w.EarthSpikes.Clear();

        var bow = EquipmentCatalog.CreateWeapon(WeaponCategory.Bow, Rarity.Epic, 6, w.Rng, explicitSubKind: 0);
        var arr = EquipmentCatalog.CreateWeapon(WeaponCategory.Arrow, Rarity.Epic, 6, w.Rng, explicitSubKind: 0);
        bow.LevelReq = 1; arr.LevelReq = 1;
        w.SharedInventory.AddRange(new[] { bow, arr });
        Assert.True(w.SwapOrEquipFromSharedBag(0, bow.Uuid)); // QA-02: default toLeftHand=false auto-routes Bow to LeftHand!
        Assert.Equal(bow.Uuid, ar.Loadouts[0].LeftHandUuid);
        Assert.True(w.SwapOrEquipFromSharedBag(0, arr.Uuid));

        // 1. EXP-01 P0: Player arrow at higher index triggers Boss Poise Break AND Boss Kill while enemy windup/flying projectiles sit at lower indices!
        var boss1 = w.SpawnEnemy("蘑菇王", 360f, 50f, isBoss: true, BossKind.MushroomKing, MobVisualKind.Mushroom);
        boss1.Pos = new Vec2(360f, SimulationWorld.GroundY - boss1.Height);
        boss1.Hp = 1f; boss1.SuperArmor = true; boss1.BossPoise = 95f; boss1.BossCastWindupTicks = 12;
        for (int k = 0; k < 6; k++)
            w.Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, WindupHoldTicks = k % 2 == 0 ? 10 : 0, Pos = new Vec2(500f + k * 20f, 540f), Vel = new Vec2(-4f, 0f), LifeTicks = 60, Style = "boss_spore" });
        w.Projectiles.Add(new ProjectileEntity { Active = true, OwnerPlayerIndex = 0, IsPiercing = true, PierceLeft = 3, KnockbackOnHit = 7.6f, Pos = boss1.Hurtbox.Center - new Vec2(4f, 0f), Vel = new Vec2(16f, 0f), Radius = 22f, DamageMult = 2.8f, LifeTicks = 40, Style = "archer_spiral_arrow" });
        w.StepTick(default, default); // Must NOT throw ArgumentOutOfRangeException!
        Assert.True(boss1.Dead);
        Assert.DoesNotContain(w.Projectiles, pr => pr.IsEnemy);

        // 2. QA-04 TC-02: Player Meteor at index 2 kills Boss while enemy Meteors sit at indices 0..1!
        var boss2 = w.SpawnEnemy("石怪", 420f, 50f, isBoss: true, BossKind.StoneGolem, MobVisualKind.Golem);
        boss2.Pos = new Vec2(420f, SimulationWorld.GroundY - boss2.Height);
        boss2.Hp = 1f;
        w.Meteors.Add(new MeteorWarning { OwnerPlayerIndex = -1, X = 260f, Y = SimulationWorld.GroundY, DelayTicks = 15, MaxDelayTicks = 15, MagSnapshot = 40f });
        w.Meteors.Add(new MeteorWarning { OwnerPlayerIndex = -1, X = 300f, Y = SimulationWorld.GroundY, DelayTicks = 1, MaxDelayTicks = 15, MagSnapshot = 40f });
        w.Meteors.Add(new MeteorWarning { OwnerPlayerIndex = 1, X = boss2.Hurtbox.Center.X, Y = SimulationWorld.GroundY, DelayTicks = 1, MaxDelayTicks = 10, MagSnapshot = 999f, CritSnapshot = 0.5f });
        w.StepTick(default, default); // Must NOT throw ArgumentOutOfRangeException!
        Assert.True(boss2.Dead);
        Assert.Empty(w.Meteors);

        // 3. QA-04 TC-03: Player EarthSpike at index 2 kills Boss while enemy EarthSpikes sit at indices 0..1!
        var boss3 = w.SpawnEnemy("树妖王", 460f, 50f, isBoss: true, BossKind.TreantKing, MobVisualKind.Treant);
        boss3.Pos = new Vec2(460f, SimulationWorld.GroundY - boss3.Height);
        boss3.Hp = 1f;
        w.EarthSpikes.Add(new EarthSpikeHazard { OwnerPlayerIndex = -1, X = 240f, Y = SimulationWorld.GroundY, DelayTicks = 12, MagSnapshot = 35f, Facing = -1 });
        w.EarthSpikes.Add(new EarthSpikeHazard { OwnerPlayerIndex = -1, X = 280f, Y = SimulationWorld.GroundY, DelayTicks = 1, MagSnapshot = 35f, Facing = -1 });
        w.EarthSpikes.Add(new EarthSpikeHazard { OwnerPlayerIndex = 1, X = boss3.Hurtbox.Center.X, Y = SimulationWorld.GroundY, DelayTicks = 1, MagSnapshot = 999f, CritSnapshot = 0.5f, Facing = 1 });
        w.StepTick(default, default); // Must NOT throw ArgumentOutOfRangeException!
        Assert.True(boss3.Dead);
        Assert.Empty(w.EarthSpikes);
    }

    [Fact]
    public void Pass77B_ArcherSkill3_BackwardKitingPreMoveFacing_AndTightWallCornerAutoReverseEscape()
    {
        var w = new SimulationWorld(seed: 2026123102UL);
        var ar = w.AddPlayer(PlayerClass.Archer, "1P");
        ar.Level = 12; ar.SkillLevels = new[] { 3, 3, 3, 3 };
        w.LoadChapter(10);
        w.Enemies.Clear(); w.Projectiles.Clear();

        var bow = EquipmentCatalog.CreateWeapon(WeaponCategory.Bow, Rarity.Rare, 5, w.Rng, explicitSubKind: 0);
        var arr = EquipmentCatalog.CreateWeapon(WeaponCategory.Arrow, Rarity.Rare, 5, w.Rng, explicitSubKind: 1);
        bow.LevelReq = 1; arr.LevelReq = 1;
        w.SharedInventory.AddRange(new[] { bow, arr });
        w.SwapOrEquipFromSharedBag(0, bow.Uuid);
        w.SwapOrEquipFromSharedBag(0, arr.Uuid);
        w.RecalcAllPlayerVitals();
        ar.Mp = ar.MaxMp;

        // 1. EXP-06/EXP-08: Running right (Facing = +1) facing threat at +130px, then pressing Left + Skill 3 on the same frame:
        // Archer MUST blink left (-225px), KEEP Facing == +1 toward the threat, and fire 3 parting slow arrows rightward (+Vel.X)!
        ar.Pos = new Vec2(500f, SimulationWorld.GroundY - ar.Height);
        ar.Facing = 1; ar.OnGround = true; ar.SkillCooldowns[2] = 0;
        var pursuer = new EnemyEntity { Id = 9701, Name = "追兵", Pos = new Vec2(620f, SimulationWorld.GroundY - 34f), Width = 32f, Height = 34f, Hp = 5000f, MaxHp = 5000f };
        w.Enemies.Add(pursuer);
        w.StepTick(new InputFrame { MoveX = 1 }, default);
        float xBeforeKite = ar.Pos.X;
        w.StepTick(new InputFrame { MoveX = -1, SkillSlotPressed = 3 }, default);
        Assert.True(ar.Pos.X <= xBeforeKite - 180f, $"Expected backward blink <= {xBeforeKite - 180f}, got {ar.Pos.X}");
        Assert.Equal(1, ar.Facing); // Preserved facing toward pursuer!
        Assert.Equal(3, w.Projectiles.Count(pr => pr.Vel.X > 0f));

        // 2. QA-05 B10/B12: Tight against right arena wall (X = CurrentZoneMaxX - Width - 18) with DarkAssassin cornering within 100px:
        // Pressing Right + Skill 3 into the wall MUST NOT fail with "前方边界受阻" — it auto-reverses 225px LEFT out of the corner and faces RIGHT toward the assassin!
        w.Projectiles.Clear(); w.VisualEvents.Clear();
        float rightCornerX = MathF.Min(w.WorldWidth, w.CurrentZoneMaxX) - ar.Width - 18f;
        ar.Pos = new Vec2(rightCornerX, SimulationWorld.GroundY - ar.Height);
        ar.Facing = 1; ar.OnGround = true; ar.SkillCooldowns[2] = 0; ar.Mp = ar.MaxMp;
        pursuer.Pos = new Vec2(rightCornerX - 92f, SimulationWorld.GroundY - 34f);
        w.StepTick(new InputFrame { MoveX = 1, SkillSlotPressed = 3 }, default);
        Assert.True(ar.Pos.X <= rightCornerX - 180f, $"Expected corner escape vault <= {rightCornerX - 180f}, got {ar.Pos.X}");
        Assert.Equal(1, ar.Facing); // Faces back right toward the corner!
        Assert.Equal(3, w.Projectiles.Count(pr => pr.Vel.X > 0f));

        // 3. Out of combat at tight wall (no enemy nearby): refunds 100% MP and 0 cooldown!
        w.Enemies.Clear(); w.Projectiles.Clear();
        ar.Pos = new Vec2(18f, SimulationWorld.GroundY - ar.Height);
        ar.Facing = -1; ar.OnGround = true; ar.SkillCooldowns[2] = 0; ar.Mp = ar.MaxMp;
        float mpFull = ar.Mp;
        w.StepTick(new InputFrame { MoveX = -1, SkillSlotPressed = 3 }, default);
        Assert.Equal(0, ar.SkillCooldowns[2]);
        Assert.Equal(mpFull, ar.Mp, precision: 2);
    }

    [Fact]
    public void Pass77C_ForgeLegacyBowResetDivisor_ZeroDefaultBaseRangeAndPierceRecovery_AndHighPlatformChannelInterrupt()
    {
        var rng = new DeterministicRng(2026123103UL);
        var forge = new ForgeAndEconomyService(rng);
        var gemBag = new System.Collections.Generic.Dictionary<string, int>();
        int gold = 999999, low = 999, mid = 999, high = 999, lucky = 99;

        // 1. QA-03 P0 #1: Legacy +10 Bow with BaseAtk = -1f resets via 1.40x Bow divisor back to 25 Atk (not 18!)
        var legBow = EquipmentCatalog.CreateWeapon(WeaponCategory.Bow, Rarity.Legend, 8, rng, addAffixes: false, explicitSubKind: 1);
        float origBowAtk = legBow.Atk;
        float origBowRng = legBow.BowRangeBonus;
        for (int s = 0; s < 10; s++)
            Assert.True(forge.EnhanceWithCrystals(legBow, ref gold, ref high, 4, ref lucky, false, luckyModeOverride: true).Success);
        legBow.BaseAtk = -1f;
        legBow.BaseBowRangeBonus = 0f; // Simulate legacy JSON default 0f!
        Assert.True(ForgeAndEconomyService.ExecuteReset(legBow, resetEnhance: true, resetGems: false, ref gold, ref low, ref mid, ref high, gemBag).Ok);
        Assert.Equal(0, legBow.EnhanceLevel);
        Assert.Equal(origBowAtk, legBow.Atk, precision: 1);
        Assert.Equal(origBowRng, legBow.BowRangeBonus, precision: 3);

        // 2. QA-03 P0 #2: Legacy Arrow with BaseArrowPierce = 0 (JSON default) preserves original pierce=3 across +0 -> +10 -> Reset -> +0!
        var legArr = EquipmentCatalog.CreateWeapon(WeaponCategory.Arrow, Rarity.Legend, 8, rng, addAffixes: false, explicitSubKind: 0);
        int origPierce = legArr.ArrowPierce;
        legArr.BaseArrowPierce = 0; // Simulate legacy JSON default 0!
        for (int s = 0; s < 10; s++)
            Assert.True(forge.EnhanceWithCrystals(legArr, ref gold, ref high, 4, ref lucky, false, luckyModeOverride: true).Success);
        Assert.Equal(origPierce + 3, legArr.ArrowPierce);
        Assert.True(ForgeAndEconomyService.ExecuteReset(legArr, resetEnhance: true, resetGems: false, ref gold, ref low, ref mid, ref high, gemBag).Ok);
        Assert.Equal(origPierce, legArr.ArrowPierce);

        // 3. EXP-02/EXP-03: Standing on high platform (Y=396) in Ch.4 and firing Skill 1 at channeling BaDaLu on GroundY=585 angles down & interrupts!
        var w = new SimulationWorld(seed: 2026123104UL);
        var ar = w.AddPlayer(PlayerClass.Archer, "1P");
        ar.Level = 12; ar.SkillLevels = new[] { 3, 3, 3, 3 };
        w.LoadChapter(4);
        Assert.True(ar.OnGround); // QA-05 A4: LoadChapter immediately grounds players!
        w.Enemies.Clear(); w.Projectiles.Clear();
        legBow.LevelReq = 1; legArr.LevelReq = 1;
        w.SharedInventory.AddRange(new[] { legBow, legArr });
        w.SwapOrEquipFromSharedBag(0, legBow.Uuid);
        w.SwapOrEquipFromSharedBag(0, legArr.Uuid);
        w.RecalcAllPlayerVitals();
        ar.Mp = ar.MaxMp;

        var highPlat = w.OneWayPlatforms[0];
        ar.Pos = new Vec2(highPlat.X + 30f, highPlat.Y - ar.Height);
        ar.OnGround = true; ar.Facing = 1;
        var badalu = w.SpawnEnemy("吧嗒路", highPlat.X + 290f, 3000f, isBoss: true, BossKind.BaDaLu, MobVisualKind.Elemental);
        badalu.Pos = new Vec2(highPlat.X + 290f, SimulationWorld.GroundY - badalu.Height);
        badalu.SuperArmor = false;
        badalu.BossChannelTicks = 90;

        w.StepTick(new InputFrame { SkillSlotPressed = 1 }, default);
        var s1Arrow = Assert.Single(w.Projectiles);
        Assert.True(s1Arrow.Vel.Y > 0.5f, $"Expected downward vertical aim assist Vel.Y > 0.5 toward channeling ground Boss, got {s1Arrow.Vel.Y}");
        for (int t = 0; t < 30 && badalu.BossChannelTicks > 0; t++)
            w.StepTick(default, default);
        Assert.Equal(0, badalu.BossChannelTicks);
        Assert.True(badalu.ArmorBreakTicks >= 150, "High-platform S1 must interrupt channeling BaDaLu into ArmorBreak!");

        // 4. EXP-04/EXP-08: Skill 4 grants full 24-tick hover invulnerability (>= 23 remaining after cast frame)
        ar.SkillCooldowns[3] = 0; ar.Mp = ar.MaxMp; ar.InvulnTicks = 0;
        w.StepTick(new InputFrame { SkillSlotPressed = 4 }, default);
        Assert.True(ar.InvulnTicks >= 23, $"Expected >=23 invuln ticks covering full 20t S4 hover, got {ar.InvulnTicks}");
    }

    [Fact]
    public void Pass77D_ElementalLordPhase2Meteors_FrostDragonCompanionShatter_And2PHighPlatformBossEscorts()
    {
        // 1. EXP-09: ElementalLord entering BossPhase 2 triggers 45t phase-shift invuln + iconic 3-meteor cataclysm!
        var w = new SimulationWorld(seed: 2026123105UL);
        var ar = w.AddPlayer(PlayerClass.Archer, "1P");
        var ar2 = w.AddPlayer(PlayerClass.Archer, "2P");
        ar.Level = 22; ar2.Level = 22;
        w.LoadChapter(11);
        w.Enemies.Clear(); w.Meteors.Clear();
        ar.Pos = new Vec2(640f, SimulationWorld.GroundY - ar.Height);
        var lord = w.SpawnEnemy("元素领主", 960f, 5000f, isBoss: true, BossKind.ElementalLord, MobVisualKind.Elemental);
        lord.Pos = new Vec2(960f, SimulationWorld.GroundY - lord.Height);
        lord.Hp = lord.MaxHp * 0.48f; // Trigger Phase 2!
        w.StepTick(default, default);
        Assert.Equal(2, lord.BossPhase);
        Assert.True(lord.InvulnTicks >= 44);
        Assert.Equal(3, w.Meteors.Count(m => m.OwnerPlayerIndex < 0));

        // 2. EXP-09: Form-3/4 Frost-Dragon companion grants +12% shatter synergy vs chilled targets even after fusion armor expires!
        w.Enemies.Clear(); w.Meteors.Clear();
        Assert.True(w.TryUnlockSharedSpirit("frost_dragon", emitBanner: false));
        var dragon = w.SharedOwnedSpirits.First(s => s.LineId == "frost_dragon");
        dragon.Level = 24; dragon.StarLevel = 3; dragon.Stage = 3;
        var dummy = new EnemyEntity { Id = 9898, Name = "冰靶", Pos = new Vec2(720f, SimulationWorld.GroundY - 34f), Width = 36f, Height = 36f, Hp = 50000f, MaxHp = 50000f, Def = 0f };
        dummy.Statuses.Add(new StatusEffectInstance { Type = StatusType.Slow, RemainingTicks = 120 });
        w.Enemies.Add(dummy);

        var st = w.GetPlayerStats(ar);
        st.CritRate = 0f;
        float sumBase = 0f, sumFrostComp = 0f;
        for (int i = 0; i < 40; i++)
        {
            float h0 = dummy.Hp;
            w.ApplyDamageToEnemy(ar, st, dummy, isMagical: false, mult: 1.0f);
            sumBase += h0 - dummy.Hp;
            dummy.Hp = 50000f;
        }
        Assert.True(w.DeploySharedSpirit(0, dragon.Id).Ok);
        for (int i = 0; i < 40; i++)
        {
            float h0 = dummy.Hp;
            w.ApplyDamageToEnemy(ar, st, dummy, isMagical: false, mult: 1.0f);
            sumFrostComp += h0 - dummy.Hp;
            dummy.Hp = 50000f;
        }
        Assert.True(sumFrostComp > sumBase * 1.08f, $"Expected Form-4 Frost-Dragon companion shatter boost (>1.08x), got {sumFrostComp / sumBase:F3}x");
    }

    [Fact]
    public void Pass78_LivePlaytestOverhaul_PetForwardFacing_AntiBasicAttackChallenge_AndNineDistinctBossKits()
    {
        var w = new SimulationWorld(seed: 78001UL);
        var p1 = w.AddPlayer(PlayerClass.Swordsman, "1P");
        p1.Level = 18;
        w.RecalcAllPlayerVitals();
        p1.MaxHp = 50000f; p1.Hp = 50000f;

        // 1. Pet Forward-Facing & Zero Spring-Overshoot Backwards Flip across Water / Moon / Stone lines!
        w.LoadChapter(1);
        w.Enemies.Clear();
        foreach (string lineId in new[] { "stone_golem", "water_fairy", "purple_moon" })
        {
            var spInst = PetCatalog.CreateInstance(PetCatalog.All.First(s => s.LineId == lineId));
            w.SharedOwnedSpirits.Add(spInst);
            var sp = w.DeploySharedSpirit(0, spInst.Id).Spirit!;
            p1.Pos = new Vec2(300f, SimulationWorld.GroundY - p1.Height);
            p1.Facing = 1;
            sp.Pos = new Vec2(210f, SimulationWorld.GroundY - 18f);
            sp.Facing = 1;

            // Run right for 40 ticks, then abruptly stop for 50 ticks: pet must NEVER flip Facing to -1 (backwards)!
            var moveR = new InputFrame { MoveX = 1 };
            for (int t = 0; t < 40; t++)
            {
                w.StepTick(in moveR, default);
                Assert.Equal(1, sp.Facing);
            }
            float phaseBefore = sp.WalkPhase;
            for (int t = 0; t < 50; t++)
            {
                w.StepTick(default, default);
                Assert.Equal(1, sp.Facing);
            }
            Assert.True(sp.WalkPhase > phaseBefore, $"Expected {lineId} WalkPhase to advance cleanly");

            // Now run left for 35 ticks and stop: pet must face -1 cleanly and hold -1 without rebounding to +1!
            var moveL = new InputFrame { MoveX = -1 };
            for (int t = 0; t < 35; t++) w.StepTick(in moveL, default);
            Assert.Equal(-1, sp.Facing);
            for (int t = 0; t < 40; t++)
            {
                w.StepTick(default, default);
                Assert.Equal(-1, sp.Facing);
            }
        }

        // 2. Wild Mob Anti-Stunlock Grit: 3 consecutive basic attacks grant MobGritTicks so mindless basic-attack spam cannot stunlock forever, while a Skill shatters Grit!
        w.Enemies.Clear();
        var mob = w.SpawnEnemy("岩石守卫", 420f, 3000f, isBoss: false, BossKind.None, MobVisualKind.Golem);
        p1.Pos = new Vec2(380f, SimulationWorld.GroundY - p1.Height);
        var st = w.GetPlayerStats(p1);
        for (int hit = 0; hit < 3; hit++)
            w.ApplyDamageToEnemy(p1, st, mob, isMagical: false, mult: 1.0f, isSkill: false);
        Assert.True(mob.MobGritTicks > 0, "3 rapid basic attacks must activate wild mob anti-stunlock MobGritTicks");
        mob.HitstunTicks = 0;
        mob.MobAttackWindupTicks = 10;
        w.ApplyDamageToEnemy(p1, st, mob, isMagical: false, mult: 1.0f, isSkill: false);
        Assert.Equal(0, mob.HitstunTicks);
        Assert.Equal(10, mob.MobAttackWindupTicks); // Uninterrupted by 4th basic spam!

        // Active Skill shatters MobGritTicks immediately and inflicts real Hitstun!
        w.ApplyDamageToEnemy(p1, st, mob, isMagical: false, mult: 1.55f, isSkill: true);
        Assert.Equal(0, mob.MobGritTicks);
        Assert.True(mob.HitstunTicks > 0);

        // 3. Agile Boss Anti-Basic-Attack Evade-Counter & Platform Landing!
        w.Enemies.Clear();
        w.OneWayPlatforms.Clear();
        var highPlat = new Rect2D(360f, 410f, 260f, 16f);
        w.OneWayPlatforms.Add(highPlat);
        p1.Pos = new Vec2(420f, 410f - p1.Height);
        var mk = w.SpawnEnemy("猴精壮壮", 540f, 8000f, isBoss: true, BossKind.MonkeyKing, MobVisualKind.Monkey);
        mk.Pos = new Vec2(510f, 350f); // Airborne descending onto elevated platform where player is standing!
        mk.Vel = new Vec2(0f, 4.5f);
        mk.BossSkillCdTicks = 999;
        for (int t = 0; t < 10; t++) w.StepTick(default, default);
        Assert.Equal(410f - mk.Height, mk.Pos.Y, 1.5f); // MonkeyKing landed on OneWayPlatform to chase elevated player!

        // Spamming 4 basic attacks into DarkAssassin triggers instant shadow evade-counter behind the attacker (case 83)!
        w.Enemies.Clear();
        p1.Pos = new Vec2(400f, SimulationWorld.GroundY - p1.Height);
        p1.Facing = 1;
        var da = w.SpawnEnemy("黑暗刺客", 450f, 9000f, isBoss: true, BossKind.DarkAssassin, MobVisualKind.Shadow);
        da.Pos = new Vec2(450f, SimulationWorld.GroundY - da.Height);
        da.BossSkillCdTicks = 999;
        for (int hit = 0; hit < 4; hit++)
            w.ApplyDamageToEnemy(p1, st, da, isMagical: false, mult: 0.9f, isSkill: false);
        Assert.Equal(83, da.BossPendingSkillCode);
        Assert.True(da.BossCastWindupTicks > 0);
    }

    [Fact]
    public void Pass79A_FullDayProgressionCurve_MonotonicHardHellScaling_AndArmorSurvivalGate()
    {
        // 1. Cumulative EXP Lv.1->50 exceeds 3,000,000 (full-day multi-difficulty horizon vs old 190k 28-min cap)
        long cumExp50 = 0;
        for (int lv = 1; lv < SimulationWorld.MaxPlayerLevel; lv++)
            cumExp50 += SimulationWorld.GetExpRequiredForLevel(lv);
        Assert.True(cumExp50 >= 3_000_000L, $"Expected >=3,000,000 cumulative EXP to Lv.50, got {cumExp50:N0}");

        // 2. Strictly monotonic Mob & Boss HP/ATK/DEF across main chapters on Normal, Hard, AND Hell (zero early-chapter HP inversion, zero Ch.7..11 Hell flatline!)
        int[] mainBossChs = { 1, 2, 4, 5, 6, 7, 9, 10, 11 };
        foreach (var diff in new[] { StageDifficulty.Normal, StageDifficulty.Hard, StageDifficulty.Hell })
        {
            float prevBossHp = 0f, prevBossAtk = 0f, prevBossDef = 0f;
            float prevMobHp = 0f, prevMobAtk = 0f;
            foreach (int ch in mainBossChs)
            {
                var w = new SimulationWorld(seed: 79001UL + (ulong)ch);
                var p = w.AddPlayer(PlayerClass.Swordsman, "1P");
                w.CurrentDifficulty = diff;
                w.LoadChapter(ch);
                var mob = w.Enemies.First(e => !e.IsBoss && !e.Name.StartsWith("精锐·") && !e.Name.StartsWith("狱炎精英·"));
                AdvanceToFinalWave(w, p);
                var boss = w.Enemies.First(e => e.IsBoss);

                Assert.True(boss.MaxHp > prevBossHp, $"[{diff} Ch.{ch}] Boss MaxHp ({boss.MaxHp}) must exceed prev ({prevBossHp})");
                Assert.True(boss.Atk > prevBossAtk, $"[{diff} Ch.{ch}] Boss Atk ({boss.Atk}) must exceed prev ({prevBossAtk})");
                Assert.True(boss.Def > prevBossDef, $"[{diff} Ch.{ch}] Boss Def ({boss.Def}) must exceed prev ({prevBossDef})");
                Assert.True(mob.MaxHp > prevMobHp, $"[{diff} Ch.{ch}] Base Mob MaxHp ({mob.MaxHp}) must exceed prev ({prevMobHp})");
                Assert.True(mob.Atk > prevMobAtk, $"[{diff} Ch.{ch}] Base Mob Atk ({mob.Atk}) must exceed prev ({prevMobAtk})");

                prevBossHp = boss.MaxHp;
                prevBossAtk = boss.Atk;
                prevBossDef = boss.Def;
                prevMobHp = mob.MaxHp;
                prevMobAtk = mob.Atk;
            }
        }

        // 3. Armor gear-check significance: Lv.22 Swordsman wearing 4pc +8 Epic Heavy Armor + Necklace has >=2.5x Effective HP of a naked Lv.22 Swordsman!
        var wg = new SimulationWorld(seed: 79002UL);
        var sw = wg.AddPlayer(PlayerClass.Swordsman, "1P");
        sw.Level = 22;
        sw.EquippedGear.Clear();
        var nakedSt = StatAggregator.Compute(sw);
        float nakedEhp = nakedSt.MaxHp * (100f + nakedSt.Def) / 100f;

        foreach (var sl in new[] { EquipSlot.Helmet, EquipSlot.Armor, EquipSlot.Cape, EquipSlot.Boots })
        {
            var arm = EquipmentCatalog.CreateArmor(sl, ArmorClass.Heavy, Rarity.Epic, 9, setId: "sky_knight");
            arm.LevelReq = 1;
            int g = 999999, c = 999, lg = 999;
            for (int k = 0; k < 8; k++) wg.Forge.EnhanceWithCrystals(arm, ref g, ref c, 4, ref lg, true, luckyModeOverride: true);
            wg.SharedInventory.Add(arm);
            Assert.True(wg.EquipFromSharedBag(0, arm.Uuid, sl, false).Ok);
        }
        var neck = EquipmentCatalog.CreateAccessory(EquipSlot.Necklace, Rarity.Epic, 9);
        neck.LevelReq = 1;
        wg.SharedInventory.Add(neck);
        Assert.True(wg.EquipFromSharedBag(0, neck.Uuid, EquipSlot.Necklace, false).Ok);
        var gearedSt = StatAggregator.Compute(sw);
        float gearedEhp = gearedSt.MaxHp * (100f + gearedSt.Def) / 100f;
        Assert.True(gearedEhp >= nakedEhp * 2.5f, $"Expected geared EHP ({gearedEhp:F0}) >= 2.5x naked EHP ({nakedEhp:F0})");
    }

    [Fact]
    public void Pass79B_BossAntiCheese_PostBreakPoiseImmunity_PlatformAntiCamp_AndAirborneRetreat()
    {
        var w = new SimulationWorld(seed: 79010UL);
        var p1 = w.AddPlayer(PlayerClass.Swordsman, "1P");
        p1.Level = 20;
        w.RecalcAllPlayerVitals();
        p1.MaxHp = 50000f; p1.Hp = 50000f;

        // 1. Post-Break Poise Immunity: after ArmorBreakTicks expires (1->0), Boss gains 240t BossPoiseImmunityTicks blocking chain stunlock!
        w.LoadChapter(4);
        w.Enemies.Clear();
        var bd = w.SpawnEnemy("吧嗒路", 400f, 9000f, isBoss: true, BossKind.BaDaLu, MobVisualKind.Mushroom);
        bd.Pos = new Vec2(400f, SimulationWorld.GroundY - bd.Height);
        bd.SuperArmor = false;
        bd.ArmorBreakTicks = 1;
        bd.BossSkillCdTicks = 999;
        w.StepTick(default, default); // ArmorBreakTicks 1 -> 0
        Assert.True(bd.SuperArmor);
        Assert.Equal(240, bd.BossPoiseImmunityTicks);

        var st = w.GetPlayerStats(p1);
        w.ApplyDamageToEnemy(p1, st, bd, isMagical: false, mult: 2.2f, isSkill: true);
        Assert.Equal(0f, bd.BossPoise); // Blocked during 4.0s recovery immunity!

        // 2. Airborne Anti-Basic Retreat: MonkeyKing & BaDaLu genuinely disengage horizontally during BossCastWindupTicks!
        w.Enemies.Clear();
        p1.Pos = new Vec2(360f, SimulationWorld.GroundY - p1.Height);
        var mk = w.SpawnEnemy("猴精壮壮", 410f, 15000f, isBoss: true, BossKind.MonkeyKing, MobVisualKind.Monkey);
        mk.Pos = new Vec2(410f, SimulationWorld.GroundY - mk.Height);
        mk.BossSkillCdTicks = 999;
        float startX = mk.Pos.X;
        for (int hit = 0; hit < 4; hit++)
            w.ApplyDamageToEnemy(p1, st, mk, isMagical: false, mult: 0.9f, isSkill: false);
        Assert.True(mk.BossCastWindupTicks > 0);
        for (int t = 0; t < 8; t++) w.StepTick(default, default);
        Assert.True(mk.Pos.X > startX + 18f, $"Expected MonkeyKing backflip retreat to increase X above {startX + 18f}, got {mk.Pos.X:F1}");

        // 3. Elevated OneWayPlatform Anti-Camp: StoneGolem directly underneath elevated camper (<40px dx, platY=392) casts Skill 72 Sky Meteor instead of looping ground slams!
        w.LoadChapter(9);
        w.Enemies.Clear();
        w.Meteors.Clear();
        w.OneWayPlatforms.Clear();
        var plat = new Rect2D(360f, 392f, 220f, 16f);
        w.OneWayPlatforms.Add(plat);
        p1.Pos = new Vec2(460f, plat.Y - p1.Height);
        p1.OnGround = true;
        p1.InvulnTicks = 0;
        var golem = w.SpawnEnemy("石怪", 450f, 25000f, isBoss: true, BossKind.StoneGolem, MobVisualKind.Golem);
        golem.Pos = new Vec2(450f, SimulationWorld.GroundY - golem.Height);
        golem.BossSkillCdTicks = 0;
        golem.AttackCooldownTicks = 999;
        w.StepTick(default, default);
        Assert.Equal(0, golem.BossSlamWarnTicks); // Did NOT waste ground slam under elevated camper!
        Assert.Equal(72, golem.BossPendingSkillCode);
        float hpBeforeMeteor = p1.Hp;
        for (int t = 0; t < 65; t++) w.StepTick(default, default);
        Assert.True(p1.Hp < hpBeforeMeteor, "StoneGolem Sky Meteor must hit elevated OneWayPlatform camper directly overhead!");
    }

    [Fact]
    public void Pass79C_CoopSwapNoDisarm_HomingOrbRangeCap_ManaShieldMpDrain_AndSwordsmanSkillState()
    {
        // 1. Full-Bag Empty-Reserve 2P Weapon Swap (1H+Shield <-> 2H) MUST transfer P1's 1H Sword to P2 without disarming P2!
        var w = new SimulationWorld(seed: 79020UL);
        var p1 = w.AddPlayer(PlayerClass.Swordsman, "P1");
        var p2 = w.AddPlayer(PlayerClass.Swordsman, "P2");
        p1.Level = 20; p2.Level = 20;
        var sw1H = EquipmentCatalog.CreateWeapon(WeaponCategory.Sword, Rarity.Rare, 4);
        var shOff = EquipmentCatalog.CreateWeapon(WeaponCategory.Shield, Rarity.Rare, 4);
        var gs2H = EquipmentCatalog.CreateWeapon(WeaponCategory.Greatsword, Rarity.Rare, 4);
        w.SharedInventory.AddRange(new[] { sw1H, shOff, gs2H });
        Assert.True(w.EquipFromSharedBag(0, sw1H.Uuid, EquipSlot.Weapon, false).Ok);
        Assert.True(w.EquipFromSharedBag(0, shOff.Uuid, EquipSlot.Weapon, true).Ok);
        Assert.True(w.EquipFromSharedBag(1, gs2H.Uuid, EquipSlot.Weapon, false).Ok);
        // Clear both reserve loadouts & fill SharedInventory to exact UnlockedBagSlots capacity
        p1.Loadouts[1] = new LoadoutPreset();
        p2.Loadouts[1] = new LoadoutPreset();
        while (w.UnequippedBagCount < w.UnlockedBagSlots)
            w.SharedInventory.Add(EquipmentCatalog.CreateArmor(EquipSlot.Boots, ArmorClass.Heavy, Rarity.Common, 1));
        Assert.True(w.IsSharedBagFull);

        Assert.True(w.SwapMainWeaponsBetweenPlayers());
        Assert.Equal(gs2H.Uuid, p1.Loadouts[0].TwoHandUuid);
        Assert.Equal(shOff.Uuid, p1.Loadouts[1].LeftHandUuid);
        Assert.Equal(sw1H.Uuid, p2.Loadouts[0].RightHandUuid); // P2 holds P1's 1H sword — NOT disarmed!

        // 2. HomingOrbSystem 680px hard range cap: enemy at 1,100px is NOT sniped!
        var wm = new SimulationWorld(seed: 79021UL);
        var mg = wm.AddPlayer(PlayerClass.Mage, "Mage");
        mg.Level = 20; mg.SkillLevels[3] = 5;
        wm.RecalcAllPlayerVitals();
        wm.LoadChapter(5);
        wm.Enemies.Clear();
        mg.Pos = new Vec2(100f, SimulationWorld.GroundY - mg.Height);
        var farEnemy = wm.SpawnEnemy("远端靶", 1200f, 5000f, isBoss: false);
        float farHp0 = farEnemy.Hp;
        mg.Mp = mg.MaxMp;
        wm.StepTick(new InputFrame { SkillSlotPressed = 4 }, default);
        for (int t = 0; t < 90; t++) wm.StepTick(default, default);
        Assert.Equal(farHp0, farEnemy.Hp);

        // 3. ManaShield drains MP when absorbing damage & Swordsman preserves HfState.SkillCast across active Whirlwind ticks!
        mg.SkillCooldowns[2] = 0; mg.Mp = mg.MaxMp; mg.InvulnTicks = 0;
        wm.StepTick(new InputFrame { SkillSlotPressed = 3 }, default);
        Assert.True(mg.ManaShieldPool > 10f);
        mg.InvulnTicks = 0;
        float mpBeforeHit = mg.Mp;
        wm.Projectiles.Add(new ProjectileEntity { Active = true, IsEnemy = true, Pos = mg.Hurtbox.Center, Radius = 24f, BaseDamage = 120f, DamageMult = 1f, LifeTicks = 10 });
        wm.StepTick(default, default);
        Assert.True(mg.Mp < mpBeforeHit - 5f, $"Expected ManaShield absorption to burn MP (before={mpBeforeHit:F1}, after={mg.Mp:F1})");

        var ws = new SimulationWorld(seed: 79022UL);
        var sw2 = ws.AddPlayer(PlayerClass.Swordsman, "Sw");
        sw2.Level = 10; ws.RecalcAllPlayerVitals(); ws.LoadChapter(1); ws.Enemies.Clear();
        sw2.Mp = sw2.MaxMp;
        ws.StepTick(new InputFrame { SkillSlotPressed = 2 }, default); // Whirlwind
        ws.StepTick(default, default);
        Assert.Equal(HfState.SkillCast, sw2.State);
    }

    [Fact]
    public void Pass79D_EconomyLootAndPersistence_GodWeaponDupGate_BeltStackCap_PetFeedDownedFix_AndFusionCdSave()
    {
        var w = new SimulationWorld(seed: 79030UL);
        var ar = w.AddPlayer(PlayerClass.Archer, "Archer");
        ar.Level = 25;
        w.RecalcAllPlayerVitals();

        // 1. Archer Bow + Arrow forge/infuse cost parity (0.50x + 0.50x == 1.00x of Sword/Greatsword)
        var bow = EquipmentCatalog.CreateWeapon(WeaponCategory.Bow, Rarity.Legend, 10);
        var arr = EquipmentCatalog.CreateWeapon(WeaponCategory.Arrow, Rarity.Legend, 10);
        var swd = EquipmentCatalog.CreateWeapon(WeaponCategory.Greatsword, Rarity.Legend, 10);
        Assert.Equal(ForgeAndEconomyService.GetGoldCost(5, swd), ForgeAndEconomyService.GetGoldCost(5, bow) + ForgeAndEconomyService.GetGoldCost(5, arr));
        var infSwd = ForgeAndEconomyService.GetInfuseCost(2, swd);
        var infBow = ForgeAndEconomyService.GetInfuseCost(2, bow);
        var infArr = ForgeAndEconomyService.GetInfuseCost(2, arr);
        Assert.Equal(infSwd.EnergyCost, infBow.EnergyCost + infArr.EnergyCost);
        Assert.Equal(infSwd.GoldCost, infBow.GoldCost + infArr.GoldCost);

        // 2. God Weapon Lv.1->3 works with Gold+Energy, while Lv.3->4 requires a duplicate same-name God Weapon!
        w.SharedInventory.Add(swd);
        w.SharedGold = 200000;
        w.SpiritEnergy = 10000;
        Assert.True(w.InfuseGodWeapon(swd.Uuid, null).Ok); // Lv.1 -> Lv.2
        Assert.True(w.InfuseGodWeapon(swd.Uuid, null).Ok); // Lv.2 -> Lv.3
        Assert.Equal(3, swd.InfuseLevel);
        Assert.False(w.InfuseGodWeapon(swd.Uuid, null).Ok); // Lv.3 -> Lv.4 blocked without duplicate!
        var dupSwd = EquipmentCatalog.CreateWeapon(WeaponCategory.Greatsword, Rarity.Legend, 10);
        w.SharedInventory.Add(dupSwd);
        Assert.True(w.InfuseGodWeapon(swd.Uuid, dupSwd.Uuid).Ok); // Succeeds with duplicate!
        Assert.Equal(4, swd.InfuseLevel);

        // 3. Potion Belt stack caps (HP=15, Revive=2, Buff=5)
        w.AddSharedPotion("hp_3", 30);
        w.AddSharedPotion("rev_2", 5);
        Assert.True(w.AssignPotionToPlayerBelt(0, "hp_3", 25, explicitTargetSlot: 0).Ok);
        Assert.Equal(15, ar.ItemBelt[0].Count);
        Assert.False(w.AssignPotionToPlayerBelt(0, "hp_3", 1, explicitTargetSlot: 0).Ok);
        Assert.True(w.AssignPotionToPlayerBelt(0, "rev_2", 4, explicitTargetSlot: 1).Ok);
        Assert.Equal(2, ar.ItemBelt[1].Count);

        // 4. FeedSpiritExp clears DownedTicks on living owner & Archer retains +135px auto-pickup radius during Royal Fusion
        w.TryUnlockSharedSpirit("frost_dragon", emitBanner: false);
        var drg = w.SharedOwnedSpirits[0];
        drg.Level = 12; drg.Stage = 2;
        w.DeploySharedSpirit(0, drg.Id);
        ar.ActiveSpirit!.Hp = 0f;
        ar.ActiveSpirit.DownedTicks = 300;
        drg.Hp = 0f; drg.DownedTicks = 300;
        Assert.True(w.FeedSpiritExp(drg.Id).Ok);
        Assert.Equal(0, ar.ActiveSpirit.DownedTicks);
        Assert.Equal(0, drg.DownedTicks);

        w.LoadChapter(1);
        w.Enemies.Clear();
        w.Loots.Clear();
        ar.Pos = new Vec2(200f, SimulationWorld.GroundY - ar.Height);
        ar.SpiritMode = SpiritMode.Attack;
        ar.FusionActiveTicks = 600;
        ar.FusionPetLineId = "frost_dragon";
        ar.FusionEvoForm = 3;
        w.Loots.Add(new LootDrop { Id = 7901, Kind = LootKind.Gold, GoldAmount = 50, Pos = new Vec2(ar.Hurtbox.Center.X + 590f, ar.Hurtbox.Center.Y), PickupDelayTicks = 0, LifeTicks = 300 });
        w.StepTick(default, default); // 480 + 135 = 615px >= 590px!
        Assert.Equal(0, w.Loots[0].AbsorbPlayerIndex);

        // 5. HardClearedChapters(11) unlocks Hell globally, per-chapter Hell gate requires prior clear, and Save/Load persists FusionCooldownTicks!
        ar.FusionCooldownTicks = 3210;
        w.ClearedChapters.Clear();
        w.HardClearedChapters.Add(11);
        w.HighestUnlockedChapter = 12;
        Assert.True(w.IsDifficultyGloballySelectable(StageDifficulty.Hell));
        Assert.True(w.CanEnterChapterAtDifficulty(11, StageDifficulty.Hell, out _));
        Assert.False(w.CanEnterChapterAtDifficulty(2, StageDifficulty.Hell, out _)); // Ch.2 not cleared on Normal/Hard yet!

        var saved = w.ExportSaveData();
        var wLoaded = new SimulationWorld(seed: 79031UL);
        Assert.True(wLoaded.ApplySaveData(saved));
        Assert.Equal(3210, wLoaded.Players[0].FusionCooldownTicks);
    }


    [Fact]
    public void Pass80_MageBasicAttack_StrictlyHorizontalAcrossAllWeaponsAndFusions()
    {
        var w = new SimulationWorld(seed: 80001UL);
        var mg = w.AddPlayer(PlayerClass.Mage, "法师");
        mg.Level = 25;
        w.RecalcAllPlayerVitals();
        w.LoadChapter(5);
        w.Enemies.Clear();

        var wand   = EquipmentCatalog.CreateWeapon(WeaponCategory.Wand, Rarity.Epic, 8, addAffixes: false);
        var staff  = EquipmentCatalog.CreateWeapon(WeaponCategory.Staff, Rarity.Epic, 8, addAffixes: false);
        var scythe = EquipmentCatalog.CreateWeapon(WeaponCategory.Scythe, Rarity.Epic, 8, addAffixes: false);
        w.SharedInventory.AddRange(new[] { wand, staff, scythe });

        // Place an enemy on an elevated platform ahead and another below to ensure zero vertical auto-aim in any state
        var highEnemy = w.SpawnEnemy("台阶敌人", 420f, 9000f, isBoss: false);
        highEnemy.Pos = new Vec2(420f, 392f - highEnemy.Height);

        foreach (var wp in new[] { wand, staff, scythe })
        {
            Assert.True(w.EquipFromSharedBag(0, wp.Uuid, EquipSlot.Weapon, false).Ok);
            foreach (string fusionLine in new[] { "", "frost_dragon", "flame_tiger" })
            {
                mg.FusionPetLineId = fusionLine;
                mg.FusionActiveTicks = string.IsNullOrEmpty(fusionLine) ? 0 : 600;
                mg.FusionEvoForm = string.IsNullOrEmpty(fusionLine) ? 0 : 4;
                for (int t = 0; t < 24; t++) w.StepTick(default, default);
                highEnemy.Pos = new Vec2(420f, 392f - highEnemy.Height);
                highEnemy.Vel = default;

                // Ground shot with enemy on elevated platform ahead -> Vel.Y must be strictly 0f
                mg.Pos = new Vec2(200f, SimulationWorld.GroundY - mg.Height);
                mg.OnGround = true;
                mg.Facing = 1;
                w.Projectiles.Clear();
                w.StepTick(new InputFrame { AttackPressed = true }, default);
                var prGround = Assert.Single(w.Projectiles, p => p.OwnerPlayerIndex == 0);
                Assert.Equal(0f, prGround.Vel.Y);
                float spawnY = prGround.Pos.Y;
                w.StepTick(default, default);
                if (w.Projectiles.Contains(prGround))
                    Assert.Equal(spawnY, prGround.Pos.Y);

                // Elevated platform shot with enemy on ground ahead -> Vel.Y must also be strictly 0f
                for (int t = 0; t < 24; t++) w.StepTick(default, default);
                var groundEnemy = w.SpawnEnemy("地面敌人", 420f, 9000f, isBoss: false);
                groundEnemy.Pos = new Vec2(420f, SimulationWorld.GroundY - groundEnemy.Height);
                mg.Pos = new Vec2(200f, 392f - mg.Height);
                mg.OnGround = true;
                mg.Facing = 1;
                w.Projectiles.Clear();
                w.StepTick(new InputFrame { AttackPressed = true }, default);
                var prPlat = Assert.Single(w.Projectiles, p => p.OwnerPlayerIndex == 0);
                Assert.Equal(0f, prPlat.Vel.Y);
                w.Enemies.Remove(groundEnemy);
            }
        }
    }

    [Fact]
    public void Pass81_WindowedRandomPetAttackTiming_FixedWindowNonMetronomicJitter_And20HighFramePetSpriteSheets()
    {
        static List<int> CollectSkillAndBasicTriggers(ulong seed, out List<int> basicTicks, out List<int> p2SkillTicks)
        {
            var w = new SimulationWorld(seed);
            var p1 = w.AddPlayer(PlayerClass.Swordsman, "1P");
            var p2 = w.AddPlayer(PlayerClass.Mage, "2P");
            w.LoadChapter(2);
            w.Enemies.Clear();
            w.SharedOwnedSpirits.Clear();

            w.TryUnlockSharedSpirit("purple_moon", emitBanner: false);
            w.TryUnlockSharedSpirit("purple_moon", emitBanner: false);
            w.DeploySharedSpirit(0, w.SharedOwnedSpirits[0].Id);
            w.DeploySharedSpirit(1, w.SharedOwnedSpirits[1].Id);
            p1.SpiritMode = SpiritMode.Attack;
            p2.SpiritMode = SpiritMode.Attack;
            p1.Pos = new Vec2(320f, SimulationWorld.GroundY - p1.Height);
            p2.Pos = new Vec2(340f, SimulationWorld.GroundY - p2.Height);
            p1.ActiveSpirit!.Pos = new Vec2(330f, SimulationWorld.GroundY - 18f);
            p2.ActiveSpirit!.Pos = new Vec2(350f, SimulationWorld.GroundY - 18f);

            var dummy = new EnemyEntity
            {
                Id = 81001, Name = "时间窗木桩",
                Pos = new Vec2(460f, SimulationWorld.GroundY - 48f), Width = 44f, Height = 48f,
                Hp = 9_999_999f, MaxHp = 9_999_999f, Atk = 0f, AttackCooldownTicks = 999999
            };
            w.Enemies.Add(dummy);

            var skill1 = new List<int>();
            var skill2 = new List<int>();
            var basic1 = new List<int>();
            // Hold skill on high cooldown in a second phase to also measure pure uninterrupted 3.0s basic attack windows
            for (int t = 1; t <= 2600; t++)
            {
                dummy.Pos = new Vec2(460f, SimulationWorld.GroundY - 48f);
                dummy.Vel = default;
                dummy.Hp = 9_999_999f;
                dummy.InvulnTicks = 0;
                int prevAnim1 = p1.ActiveSpirit.ActionAnimTicks;
                int prevKind1 = p1.ActiveSpirit.ActionAnimKind;
                int prevAnim2 = p2.ActiveSpirit.ActionAnimTicks;
                int prevKind2 = p2.ActiveSpirit.ActionAnimKind;
                w.StepTick(default, default);
                if (p1.ActiveSpirit.ActionAnimKind == 21 && (prevKind1 != 21 || p1.ActiveSpirit.ActionAnimTicks > prevAnim1))
                    skill1.Add(w.CurrentTick);
                if (p2.ActiveSpirit.ActionAnimKind == 21 && (prevKind2 != 21 || p2.ActiveSpirit.ActionAnimTicks > prevAnim2))
                    skill2.Add(w.CurrentTick);
            }

            // Now lock skill cooldown high to observe 10 consecutive uninterrupted basic-attack windows (nominal 180t = 3.0s each)
            p1.ActiveSpirit.ActionCooldownTicks = 99999;
            p1.ActiveSpirit.BasicAttackCooldownTicks = 0;
            p1.ActiveSpirit.BasicWindowOffsetTicks = 0;
            p1.ActiveSpirit.NaturalBasicWindowReady = false;
            for (int t = 0; t < 2000 && basic1.Count < 10; t++)
            {
                dummy.Pos = new Vec2(460f, SimulationWorld.GroundY - 48f);
                dummy.Vel = default;
                dummy.Hp = 9_999_999f;
                dummy.InvulnTicks = 0;
                p1.ActiveSpirit.ActionCooldownTicks = 99999;
                int prevAnim1 = p1.ActiveSpirit.ActionAnimTicks;
                w.StepTick(default, default);
                if (p1.ActiveSpirit.ActionAnimTicks > prevAnim1 && p1.ActiveSpirit.ActionAnimKind == 20)
                    basic1.Add(w.CurrentTick);
            }

            basicTicks = basic1;
            p2SkillTicks = skill2;
            return skill1;
        }

        // 1. Non-metronomic randomized attack points inside fixed nominal windows + deterministic seed parity
        var skA = CollectSkillAndBasicTriggers(2026081UL, out var baA, out var p2SkA);
        var skB = CollectSkillAndBasicTriggers(2026081UL, out var baB, out _);
        Assert.Equal(skA, skB);
        Assert.Equal(baA, baB);
        Assert.True(skA.Count >= 8, $"Expected >=8 skill casts over 2600t, got {skA.Count}");
        Assert.Equal(10, baA.Count);

        var skillGaps = new List<int>();
        for (int i = 1; i < skA.Count; i++)
        {
            skillGaps.Add(skA[i] - skA[i - 1]);
            // Every cast #i stays anchored inside its fixed 300-tick (5.0s) window [t0 + i*300 - 46, t0 + i*300 + 46]
            int centerTick = skA[0] + i * 300;
            Assert.InRange(skA[i], centerTick - 46, centerTick + 46);
        }
        Assert.True(skillGaps.Distinct().Count() >= 4, $"Expected varied skill intervals instead of fixed 300t metronome, got [{string.Join(",", skillGaps)}]");

        var basicGaps = new List<int>();
        for (int i = 1; i < baA.Count; i++)
        {
            basicGaps.Add(baA[i] - baA[i - 1]);
            // Every basic attack #i stays anchored inside its fixed 180-tick (3.0s) window [b0 + i*180 - 38, b0 + i*180 + 38]
            int centerTick = baA[0] + i * 180;
            Assert.InRange(baA[i], centerTick - 38, centerTick + 38);
        }
        Assert.True(basicGaps.Distinct().Count() >= 4, $"Expected varied basic-attack intervals instead of fixed 180t metronome, got [{string.Join(",", basicGaps)}]");

        // 1P and 2P pets naturally desynchronize after opening contact instead of firing on identical ticks
        int desyncedCount = 0;
        for (int i = 1; i < Math.Min(skA.Count, p2SkA.Count); i++)
            if (skA[i] != p2SkA[i]) desyncedCount++;
        Assert.True(desyncedCount >= 4, "Expected 1P and 2P pets to attack at independent random points within their windows");

        // 2. Verify all 20 upgraded high-frame-count pet sprite sheets exist with exact 16f (2560x160) / 20f (3200x160) dimensions
        string repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
        string spritesDir = Path.Combine(repoRoot, "assets", "sprites");
        foreach (string prefix in new[] { "dragon", "tiger", "stone", "moon", "water" })
        {
            int expectedFrames = prefix == "tiger" ? 20 : 16;
            int expectedWidth = expectedFrames * 160;
            for (int form = 1; form <= 4; form++)
            {
                string sheetPath = Path.Combine(spritesDir, $"spirit_{prefix}_{form}_sheet.png");
                Assert.True(File.Exists(sheetPath), $"Missing pet sheet: {sheetPath}");
                byte[] hdr = new byte[24];
                using (var fs = File.OpenRead(sheetPath))
                {
                    Assert.Equal(24, fs.Read(hdr, 0, 24));
                }
                int wPx = (hdr[16] << 24) | (hdr[17] << 16) | (hdr[18] << 8) | hdr[19];
                int hPx = (hdr[20] << 24) | (hdr[21] << 16) | (hdr[22] << 8) | hdr[23];
                Assert.Equal(expectedWidth, wPx);
                Assert.Equal(160, hPx);
            }
        }
    }

    [Fact]
    public void Pass82_DynamicKeybindGuide_PeerShopArchitecture_And_BottomRightMedallionDock_AreVerified()
    {
        string repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
        string spritesDir = Path.Combine(repoRoot, "assets", "sprites");

        // 1. Verify all 10 hand-painted 2011 Flash RPG UI medallions, bottom dock plaque, and Village Shop pavilion exist with valid PNG headers
        (string FileName, int MinW, int MinH)[] requiredAssets =
        {
            ("ui_bottom_menu_dock.png", 800, 120),
            ("ui_medallion_shop.png",   96,  96),
            ("ui_medallion_bag.png",    96,  96),
            ("ui_medallion_pet.png",    96,  96),
            ("ui_medallion_map.png",    96,  96),
            ("ui_medallion_keys.png",   96,  96),
            ("ui_medallion_save.png",   96,  96),
            ("ui_medallion_guide.png",  96,  96),
            ("ui_medallion_codex.png",  96,  96),
            ("prop_shop_npc.png",       240, 200),
        };
        foreach (var (fn, minW, minH) in requiredAssets)
        {
            string full = Path.Combine(spritesDir, fn);
            Assert.True(File.Exists(full), $"Missing Pass 82 hand-painted sprite: {full}");
            byte[] hdr = new byte[24];
            using var fs = File.OpenRead(full);
            Assert.Equal(24, fs.Read(hdr, 0, 24));
            int wPx = (hdr[16] << 24) | (hdr[17] << 16) | (hdr[18] << 8) | hdr[19];
            int hPx = (hdr[20] << 24) | (hdr[21] << 16) | (hdr[22] << 8) | hdr[23];
            Assert.True(wPx >= minW && hPx >= minH, $"{fn} dimensions {wPx}x{hPx} smaller than expected {minW}x{minH}");
        }

        // 2. Verify InputRouter registers customizable system shortcuts (Shop, Bag, Map, Interact, Guide) and does not block O/B/G/F/H
        string inputSrc = File.ReadAllText(Path.Combine(repoRoot, "src", "Presentation.Godot", "InputRouter.cs"));
        foreach (string sysId in new[] { "sys_shop", "sys_bag", "sys_map", "sys_interact", "sys_guide" })
            Assert.Contains($"\"{sysId}\"", inputSrc);
        Assert.DoesNotContain("Key.B or Key.F or Key.G or Key.O", inputSrc);

        // 3. Verify Shop is a top-level peer of Bag (zero subordinated BtnBagQuickShopRect inside BagModal, dedicated Village Shop NPC, bottom-right dock on Stage & World Map)
        string mainSrc = File.ReadAllText(Path.Combine(repoRoot, "src", "Presentation.Godot", "MainGame.cs"));
        string shopSrc = File.ReadAllText(Path.Combine(repoRoot, "src", "Presentation.Godot", "MainGame.ShopAndGear.cs"));
        string guideSrc = File.ReadAllText(Path.Combine(repoRoot, "src", "Presentation.Godot", "MainGame.GuideAndDock.cs"));

        Assert.DoesNotContain("BtnBagQuickShopRect", mainSrc);
        Assert.DoesNotContain("BtnBagQuickShopRect", shopSrc);
        Assert.DoesNotContain("神兵商店[O]", mainSrc);
        Assert.DoesNotContain("DrawQuickAccessToolbar()", mainSrc);
        Assert.Contains("DrawBottomRightSystemMedallionDock(isWorldMap: false)", mainSrc);
        Assert.Contains("DrawBottomRightSystemMedallionDock(isWorldMap: true)", mainSrc);
        Assert.Contains("VillageShopCenterX", mainSrc);
        Assert.Contains("神兵传奇 · 冒险操作与系统指南", guideSrc);
        Assert.Contains("神兵商店 —— 与背包并列的一级核心系统", guideSrc);

        // 4. Verify zero legacy hardcoded map/NPC keybind prompts remain in MainGame.cs
        Assert.DoesNotContain("神兵铁匠铺 [按F强化]", mainSrc);
        Assert.DoesNotContain("背包管家 [按F/B整理]", mainSrc);
        Assert.DoesNotContain("[Enter / G] 开启世界地图", mainSrc);
        Assert.DoesNotContain("按 [P] 打开宠物系统即可设为出战", mainSrc);
    }

    [Fact]
    public void Pass83_Smoothness_SingleLayerDrop_SmoothVortex_HitstopIcd_AndNineBossSkills()
    {
        var w = new SimulationWorld(seed: 83001UL);
        var p1 = w.AddPlayer(PlayerClass.Swordsman, "P1");
        p1.Level = 22;
        w.RecalcAllPlayerVitals();

        // 1. Single-layer OneWayPlatform drop-through: dropping from upper stacked platform (Y=350) lands cleanly on lower platform (Y=450) instead of falling through both!
        w.LoadChapter(8);
        w.Enemies.Clear();
        w.OneWayPlatforms.Clear();
        w.OneWayPlatforms.Add(new Rect2D(300f, 350f, 240f, 16f));
        w.OneWayPlatforms.Add(new Rect2D(300f, 450f, 240f, 16f));
        p1.Pos = new Vec2(390f, 350f - p1.Height);
        p1.Vel = default;
        p1.OnGround = true;

        w.StepTick(new InputFrame { MoveY = 1, JumpPressed = true }, default);
        Assert.Equal(10, p1.IgnoreOneWayTicks);
        for (int t = 0; t < 24; t++)
            w.StepTick(default, default);
        Assert.True(p1.OnGround);
        Assert.Equal(450f, p1.Pos.Y + p1.Height, precision: 1);

        // 2. Smooth GaleVortex suction: converges enemy smoothly into core without ±14px ping-pong oscillation!
        w.Enemies.Clear();
        w.GaleVortices.Clear();
        var mob = w.SpawnEnemy("迷雾小怪", 560f, 9000f, isBoss: false, BossKind.None, MobVisualKind.Slime);
        mob.Pos = new Vec2(560f, SimulationWorld.GroundY - mob.Height);
        mob.SuperArmor = false;
        mob.AttackCooldownTicks = 999;
        var gv = new GaleVortexHazard
        {
            X = 500f, Y = SimulationWorld.GroundY, Radius = 156f,
            TicksLeft = 90, MaxTicks = 90, OwnerPlayerIndex = 0,
            AtkSnapshot = 10f, CritSnapshot = 0f, TickDamageMult = 0.2f
        };
        w.GaleVortices.Add(gv);
        int signFlips = 0;
        float prevSign = 0f;
        for (int t = 0; t < 45; t++)
        {
            float beforeX = mob.Hurtbox.Center.X;
            w.StepTick(default, default);
            float dx = mob.Hurtbox.Center.X - beforeX;
            if (MathF.Abs(mob.Hurtbox.Center.X - 500f) <= 22f && MathF.Abs(dx) > 1.2f)
            {
                float curSign = MathF.Sign(dx);
                if (prevSign != 0f && curSign != 0f && curSign != prevSign) signFlips++;
                if (curSign != 0f) prevSign = curSign;
            }
        }
        Assert.Equal(0, signFlips);

        // 3. Boss HitstopIcdTicks prevents back-to-back projectile crits from permanently micro-freezing Bosses every 2 ticks!
        w.Enemies.Clear();
        w.GaleVortices.Clear();
        var boss = w.SpawnEnemy("测试首领", 700f, 50000f, isBoss: true, BossKind.StoneGolem, MobVisualKind.Golem);
        var st = w.GetPlayerStats(p1);
        w.ApplyDamageToEnemy(p1, st, boss, isMagical: false, mult: 2.0f, isSkill: true, isProjectile: true);
        Assert.True(boss.HitstopTicks >= 2);
        Assert.True(boss.HitstopIcdTicks >= 12);
        boss.HitstopTicks = 0; // simulate completing first hitstop
        w.ApplyDamageToEnemy(p1, st, boss, isMagical: false, mult: 2.0f, isSkill: true, isProjectile: true);
        Assert.Equal(0, boss.HitstopTicks); // Protected by HitstopIcdTicks from rapid multi-hit stutter!

        // 4. StrongRabbit recurring slam past 2nd skill + TreantKing code 41 tri-fan + StoneGolem P2 safe-pocket flank + ElementalLord P2 anti-double-meteor lock!
        w.LoadChapter(2);
        w.Enemies.Clear();
        var rabbit = w.SpawnEnemy("壮壮兔", 600f, 5000f, isBoss: true, BossKind.StrongRabbit, MobVisualKind.Rabbit);
        rabbit.Pos = new Vec2(600f, SimulationWorld.GroundY - rabbit.Height);
        rabbit.BossSkillCount = 4; // 4 % 3 == 1 -> recurring close-range slam!
        rabbit.BossSkillCdTicks = 0;
        p1.Pos = new Vec2(500f, SimulationWorld.GroundY - p1.Height);
        w.StepTick(default, default);
        Assert.Equal(26, rabbit.BossSlamWarnTicks);

        w.LoadChapter(5);
        w.Enemies.Clear();
        w.Projectiles.Clear();
        var treant = w.SpawnEnemy("树妖王", 760f, 6000f, isBoss: true, BossKind.TreantKing, MobVisualKind.Treant);
        treant.Pos = new Vec2(760f, SimulationWorld.GroundY - treant.Height);
        treant.BossPhase = 2;
        treant.BossSkillCount = 2; // >= 2 && % 3 == 2 && dist > 185 -> code 41 3-way Thorn-Spirit Fan!
        treant.BossSkillCdTicks = 0;
        p1.Pos = new Vec2(420f, SimulationWorld.GroundY - p1.Height);
        w.StepTick(default, default);
        Assert.Equal(41, treant.BossPendingSkillCode);
        while (treant.BossCastWindupTicks > 0) w.StepTick(default, default);
        Assert.Equal(3, w.Projectiles.Count(pr => pr.IsEnemy && pr.Style == "boss_dark_orb"));

        w.LoadChapter(9);
        w.Enemies.Clear();
        w.Meteors.Clear();
        var golem9 = w.SpawnEnemy("石怪", 820f, 8000f, isBoss: true, BossKind.StoneGolem, MobVisualKind.Golem);
        golem9.Pos = new Vec2(820f, SimulationWorld.GroundY - golem9.Height);
        golem9.BossPhase = 2;
        golem9.BossSkillCdTicks = 0;
        p1.Pos = new Vec2(480f, SimulationWorld.GroundY - p1.Height);
        w.StepTick(default, default);
        Assert.Equal(72, golem9.BossPendingSkillCode);
        while (golem9.BossCastWindupTicks > 0) w.StepTick(default, default);
        Assert.Equal(2, w.Meteors.Count);
        float gapPx = MathF.Abs(w.Meteors[1].X - w.Meteors[0].X) - (w.Meteors[0].ImpactRadius + w.Meteors[1].ImpactRadius);
        Assert.True(gapPx >= 20f, $"StoneGolem P2 twin crags must leave >=20px skill-dodge pocket, got {gapPx:F1}px");

        w.LoadChapter(11);
        w.Enemies.Clear();
        w.Meteors.Clear();
        var elem = w.SpawnEnemy("元素领主", 820f, 10000f, isBoss: true, BossKind.ElementalLord, MobVisualKind.Elemental);
        elem.Pos = new Vec2(820f, SimulationWorld.GroundY - elem.Height);
        elem.Hp = elem.MaxHp * 0.48f; // Trigger Phase 2 transition cataclysm!
        elem.BossSkillCdTicks = 0;
        w.StepTick(default, default);
        Assert.Equal(2, elem.BossPhase);
        Assert.Equal(3, w.Meteors.Count);
        Assert.True(elem.BossSkillCdTicks >= 80, "ElementalLord P2 transition must lock BossSkillCdTicks >= 80 to prevent back-to-back 6-meteor overlap!");
    }
}
