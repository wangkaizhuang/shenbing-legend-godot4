namespace ShenbingLegend.Core.Simulation;

public sealed class EquipmentService
{
    public (bool Ok, string Message) EquipWeapon(PlayerEntity p, string itemUuid, bool toLeftHand)
    {
        var item = p.Inventory.FirstOrDefault(x => x.Uuid == itemUuid);
        if (item == null) return (false, "物品不存在");
        if (item.Slot != EquipSlot.Weapon) return (false, "该装备不是武器，无法放入武器槽");

        if (!EquipmentCatalog.CanClassWear(item, p.Class))
        {
            string reqLabel = EquipmentCatalog.GetClassReqLabel(item.ClassReq);
            return (false, $"职业不符：【{item.Name}】仅限 {reqLabel} 佩戴");
        }
        if (p.Level < item.LevelReq)
            return (false, $"等级不足：需要 Lv.{item.LevelReq} 才能佩戴【{item.Name}】");

        if (p.Class == PlayerClass.Archer)
        {
            if (item.Category == WeaponCategory.Bow && !toLeftHand)
                return (false, $"【{item.Name}】为左手长弓，请放入左手长弓槽位");
            if (item.Category == WeaponCategory.Arrow && toLeftHand)
                return (false, $"【{item.Name}】为右手箭矢，请放入右手箭矢槽位");
        }
        else
        {
            if (item.IsOffHandOnly && !toLeftHand)
                return (false, $"【{item.Name}】为副手专精装备，请放入副手槽位");
            if (toLeftHand && !item.IsOffHandOnly)
                return (false, $"副手槽位仅可佩戴盾牌、魔典、法珠或战旗，无法放入【{item.Name}】");
        }

        var lo = p.Loadouts[p.ActiveLoadoutIndex];
        if (item.HandType == HandType.TwoHand)
        {
            // 双手武器自动锁定副手槽（原副手仍在共享背包中，安全卸下）
            lo.IsTwoHanded = true;
            lo.TwoHandUuid = item.Uuid;
            lo.RightHandUuid = null;
            lo.LeftHandUuid = null;
        }
        else
        {
            if (toLeftHand && lo.IsTwoHanded)
                return (false, "当前主手装备了双手武器（双手占），请先更换单手武器再装备副手");

            lo.IsTwoHanded = false;
            lo.TwoHandUuid = null;
            if (toLeftHand)
            {
                lo.LeftHandUuid = item.Uuid;
            }
            else
            {
                lo.RightHandUuid = item.Uuid;
            }
        }

        ClampVitalsAfterStatChange(p);
        return (true, "装备成功");
    }

    public bool TrySwapLoadout(PlayerEntity p)
    {
        if (p.SwapDebounceTicks > 0) return false;
        if (p.State is HfState.Hitstun or HfState.Knockdown or HfState.Dead or HfState.SkillCast)
            return false;

        p.ActiveLoadoutIndex = 1 - p.ActiveLoadoutIndex;
        p.SwapDebounceTicks = 15; // 15-tick debounce per SDD Ch5.1
        ClampVitalsAfterStatChange(p);
        return true;
    }

    private static void ClampVitalsAfterStatChange(PlayerEntity p)
    {
        p.CachedStatsTick = -1;
        StatAggregator.ComputeInto(p, p.CachedStats);
        p.MaxHp = p.CachedStats.MaxHp;
        p.MaxMp = p.CachedStats.MaxMp;
        p.Hp = Math.Clamp(p.Hp, p.Hp > 0 ? 1f : 0f, p.MaxHp);
        p.Mp = Math.Clamp(p.Mp, 0f, p.MaxMp);
    }
}
