namespace ShenbingLegend.Core.Simulation;

/// <summary>
/// Pre-allocated pooling homing orb system for Mage Skill 4 (星轮) with zero per-tick LINQ/GC allocations.
/// </summary>
public sealed class HomingOrbSystem
{
    public readonly HomingOrbEntity[] Pool;
    private readonly List<EnemyEntity> _validTargets = new(32);

    public HomingOrbSystem(int capacity = 48)
    {
        Pool = new HomingOrbEntity[capacity];
        for (int i = 0; i < capacity; i++) Pool[i] = new HomingOrbEntity();
    }

    public int ActiveCount
    {
        get
        {
            int c = 0;
            for (int i = 0; i < Pool.Length; i++) if (Pool[i].Active) c++;
            return c;
        }
    }

    public void RecycleAll()
    {
        for (int i = 0; i < Pool.Length; i++)
        {
            Pool[i].Active = false;
            Pool[i].Phase = OrbPhase.Recycled;
            Pool[i].TargetEnemyId = -1;
            Pool[i].FusionTheme = 0;
        }
    }

    public void RecycleForOwner(int ownerPlayerIndex)
    {
        for (int i = 0; i < Pool.Length; i++)
        {
            if (Pool[i].Active && Pool[i].OwnerPlayerIndex == ownerPlayerIndex)
            {
                Pool[i].Active = false;
                Pool[i].Phase = OrbPhase.Recycled;
                Pool[i].TargetEnemyId = -1;
                Pool[i].FusionTheme = 0;
            }
        }
    }

    public bool SpawnSingleStarOrb(PlayerEntity owner, float magSnapshot, float critSnapshot)
    {
        for (int i = 0; i < Pool.Length; i++)
        {
            var orb = Pool[i];
            if (orb.Active) continue;
            orb.Active = true;
            orb.Phase = OrbPhase.Orbit;
            orb.OwnerPlayerIndex = owner.PlayerIndex;
            orb.SpawnOrdinal = 0;
            orb.OrbitAngle = 0f;
            orb.OrbitTicksLeft = 8;
            orb.LaunchDelayTicks = 0;
            orb.FlightTicks = 0;
            orb.MaxLifetimeTicks = 220;
            orb.DamageMult = 1f;
            orb.MagSnapshot = magSnapshot * 0.72f;
            orb.CritSnapshot = critSnapshot;
            orb.AllowGearProc = false;
            int fTheme = owner.IsPetFused ? (owner.FusionPetLineId == "frost_dragon" ? 1 : (owner.FusionPetLineId == "flame_tiger" ? 2 : 0)) : 0;
            orb.FusionTheme = fTheme;
            orb.FusionEvoForm = fTheme > 0 ? owner.FusionEvoForm : 0;
            orb.FusionStarLevel = fTheme > 0 ? owner.FusionStarLevel : 0;
            orb.Pos = new Vec2(owner.Pos.X + owner.Width * 0.5f, owner.Pos.Y + owner.Height * 0.4f);
            orb.Vel = new Vec2(0f, 0f);
            orb.TargetEnemyId = -1;
            return true;
        }
        return false;
    }

    public int SpawnOrbs(PlayerEntity owner, int skillLevel, bool isTwoHanded, float magSnapshot, float critSnapshot)
    {
        int count = Math.Clamp(2 + skillLevel + (isTwoHanded ? 1 : 0), 3, 8);
        int spawned = 0;
        for (int i = 0; i < Pool.Length && spawned < count; i++)
        {
            var orb = Pool[i];
            if (orb.Active) continue;
            orb.Active = true;
            orb.Phase = OrbPhase.Orbit;
            orb.OwnerPlayerIndex = owner.PlayerIndex;
            orb.SpawnOrdinal = spawned;
            orb.OrbitAngle = spawned * (MathF.Tau / count);
            orb.OrbitTicksLeft = 15;
            orb.LaunchDelayTicks = spawned % 2; // Simultaneous burst-scatter right after the spin!
            orb.FlightTicks = 0;
            orb.MaxLifetimeTicks = 240;
            orb.TargetEnemyId = -1;
            orb.DamageMult = 0.68f + skillLevel * 0.04f;
            orb.MagSnapshot = magSnapshot;
            orb.CritSnapshot = critSnapshot;
            orb.AllowGearProc = spawned == 0;
            int fTheme = owner.IsPetFused ? (owner.FusionPetLineId == "frost_dragon" ? 1 : (owner.FusionPetLineId == "flame_tiger" ? 2 : 0)) : 0;
            orb.FusionTheme = fTheme;
            orb.FusionEvoForm = fTheme > 0 ? owner.FusionEvoForm : 0;
            orb.FusionStarLevel = fTheme > 0 ? owner.FusionStarLevel : 0;
            orb.Pos = owner.Hurtbox.Center + new Vec2(MathF.Cos(orb.OrbitAngle) * 44f, MathF.Sin(orb.OrbitAngle) * 44f);
            orb.Vel = new Vec2(owner.Facing * 4f, 0f);
            spawned++;
        }
        return spawned;
    }

    private EnemyEntity? FindTargetById(int id)
    {
        for (int i = 0; i < _validTargets.Count; i++)
            if (_validTargets[i].Id == id) return _validTargets[i];
        return null;
    }

    private EnemyEntity? PickBestTarget(Vec2 fromPos, int slotBias)
    {
        if (_validTargets.Count == 0) return null;
        // Prefer boss if present, otherwise round-robin across nearby enemies using SpawnOrdinal
        EnemyEntity? best = null;
        float bestScore = float.MaxValue;
        int cnt = _validTargets.Count;
        for (int i = 0; i < cnt; i++)
        {
            var e = _validTargets[i];
            float d = (e.Hurtbox.Center - fromPos).Length();
            if (d > 680f) continue;
            float score = d - (e.IsBoss ? 140f : 0f) + ((i + slotBias) % cnt) * 26f;
            if (score < bestScore) { bestScore = score; best = e; }
        }
        return best ?? _validTargets[slotBias % cnt];
    }

    public void Tick(IReadOnlyList<PlayerEntity> players, IReadOnlyList<EnemyEntity> enemies, Action<HomingOrbEntity, EnemyEntity> onHit)
    {
        _validTargets.Clear();
        for (int i = 0; i < enemies.Count; i++)
        {
            var e = enemies[i];
            if (!e.Dead && e.InvulnTicks <= 0) _validTargets.Add(e);
        }

        for (int i = 0; i < Pool.Length; i++)
        {
            var orb = Pool[i];
            if (!orb.Active) continue;

            PlayerEntity? owner = (orb.OwnerPlayerIndex >= 0 && orb.OwnerPlayerIndex < players.Count)
                ? players[orb.OwnerPlayerIndex] : null;
            if (owner == null || owner.State == HfState.Dead)
            {
                orb.Active = false;
                orb.Phase = OrbPhase.Recycled;
                orb.TargetEnemyId = -1;
                continue;
            }

            if (orb.Phase == OrbPhase.Orbit)
            {
                orb.OrbitAngle += 0.22f;
                // Keep fireball ring centered neatly on Mage's torso so bottom fireballs stay above grass floor
                float cx = owner.Hurtbox.Center.X;
                float cy = MathF.Min(owner.Hurtbox.Center.Y - 6f, SimulationWorld.GroundY - 46f);
                orb.Pos = new Vec2(cx + MathF.Cos(orb.OrbitAngle) * 44f, cy + MathF.Sin(orb.OrbitAngle) * 34f);
                if (orb.TargetEnemyId < 0 || FindTargetById(orb.TargetEnemyId) == null)
                {
                    var t = PickBestTarget(orb.Pos, orb.SpawnOrdinal);
                    orb.TargetEnemyId = t?.Id ?? -1;
                }
                if (orb.OrbitTicksLeft > 0) orb.OrbitTicksLeft--;
                else if (orb.LaunchDelayTicks > 0) orb.LaunchDelayTicks--;
                else
                {
                    orb.Phase = OrbPhase.Homing;
                    // Burst radially outward from the ring before curving cleanly toward targets!
                    orb.Vel = new Vec2(MathF.Cos(orb.OrbitAngle) * 7.8f, MathF.Sin(orb.OrbitAngle) * 6.2f);
                    if (orb.TargetEnemyId < 0 || FindTargetById(orb.TargetEnemyId) == null)
                    {
                        var t = PickBestTarget(orb.Pos, orb.SpawnOrdinal);
                        orb.TargetEnemyId = t?.Id ?? -1;
                    }
                }
                continue;
            }

            orb.FlightTicks++;
            if (orb.FlightTicks > orb.MaxLifetimeTicks)
            {
                orb.Active = false;
                orb.Phase = OrbPhase.Recycled;
                orb.TargetEnemyId = -1;
                continue;
            }

            var target = orb.TargetEnemyId >= 0 ? FindTargetById(orb.TargetEnemyId) : null;
            if (target == null)
            {
                target = PickBestTarget(orb.Pos, orb.SpawnOrdinal);
                orb.TargetEnemyId = target?.Id ?? -1;
            }

            if (target != null)
            {
                float ramp = Math.Clamp(orb.FlightTicks / 45f, 0f, 1f);
                float spd = 11.8f + ramp * 3.0f;
                float turn = 0.24f + ramp * 0.18f;
                var toTarget = target.Hurtbox.Center - orb.Pos;
                var desired = toTarget.Normalized() * spd;
                orb.Vel = new Vec2(orb.Vel.X + (desired.X - orb.Vel.X) * turn, orb.Vel.Y + (desired.Y - orb.Vel.Y) * turn);
                // Prevent 180-degree U-turn lerp from stalling orb velocity through zero
                float vLen = orb.Vel.Length();
                float minTurnSpd = spd * 0.78f;
                if (vLen > 1e-4f && vLen < minTurnSpd)
                    orb.Vel = orb.Vel * (minTurnSpd / vLen);
                else if (vLen <= 1e-4f)
                    orb.Vel = desired;

                orb.Pos += orb.Vel;

                if ((target.Hurtbox.Center - orb.Pos).Length() <= target.Width * 0.55f + 13f)
                {
                    onHit(orb, target);
                    orb.Active = false;
                    orb.Phase = OrbPhase.Recycled;
                    orb.TargetEnemyId = -1;
                }
            }
            else
            {
                // 无可锁定目标时返回宿主短暂环绕（若场上仍有处于短暂无敌帧的存活敌人则温和计步，不瞬间自毁）
                bool anyLivingEnemy = false;
                for (int ei = 0; ei < enemies.Count; ei++)
                    if (!enemies[ei].Dead) { anyLivingEnemy = true; break; }
                orb.FlightTicks += anyLivingEnemy ? 2 : 8;
                if (orb.FlightTicks >= 200)
                {
                    orb.Active = false;
                    orb.Phase = OrbPhase.Recycled;
                    orb.TargetEnemyId = -1;
                }
                else
                {
                    orb.Phase = OrbPhase.Orbit;
                    orb.OrbitTicksLeft = 10;
                    orb.Vel = new Vec2(0f, 0f);
                }
            }
        }
    }
}
