using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Entities.Constants;
using CounterStrikeSharp.API.Modules.Utils;
using Supermoce.src.player;
using System.Collections.Concurrent;
using static Supermoce.Supermoce;
using Vector = CounterStrikeSharp.API.Modules.Utils.Vector;

namespace Supermoce
{
    public class BlastShot : ISkill, IActiveSkill
    {
        private const Skills skillName = Skills.BlastShot;
        private const float CooldownSeconds = 5f;
        private const float ExplosionDamage = 60f;
        private const float ExplosionRadius = 400f;
        private const float Force = 1000f;
        private const string Mp5DesignerName = "weapon_mp5sd";

        private static readonly QAngle angle = new(13, -5, 5);
        private static readonly ConcurrentQueue<int> pendingOwners = [];

        public static void LoadSkill()
        {
            SkillUtils.RegisterActiveSkill(
                skillName,
                "Granatnik",
                "Prawy myszki na MP5 odpala granatnik (5 sekund ładowania)",
                HudColor.Purple,
                minCooldown: (int)CooldownSeconds,
                maxCooldown: (int)CooldownSeconds,
                cooldownStep: 1);
        }

        public static void NewRound()
        {
            pendingOwners.Clear();
            ActiveSkillFramework.OnNewRound();
        }

        public static void EnableSkill(CCSPlayerController player)
        {
            if (Instance?.IsPlayerValid(player) == false) return;

            var config = SkillUtils.GetActiveSkillConfig(skillName);
            if (config != null)
                ActiveSkillFramework.OnSkillEnabled(skillName, player, config);

            SkillUtils.TryGiveWeapon(player, CsItem.MP5SD);
        }

        public static void DisableSkill(CCSPlayerController player)
        {
            if (Instance?.IsPlayerValid(player) == false) return;
            ActiveSkillFramework.OnSkillDisabled(skillName, player);
        }

        public static void UseSkill(CCSPlayerController player)
        {
            TryFire(player);
        }

        public static void OnTick()
        {
            foreach (var player in SkillUtils.CachedPlayers)
            {
                if (player == null || !player.IsValid || !player.PawnIsAlive) continue;

                var playerInfo = SkillUtils.GetPlayerInfo(player);
                if (playerInfo?.Skill != skillName) continue;
                if (!player.Buttons.HasFlag(PlayerButtons.Attack2)) continue;
                if (!HoldingMp5(player)) continue;

                TryFire(player);
            }
        }

        private static void TryFire(CCSPlayerController player)
        {
            if (player == null || !player.IsValid || !player.PawnIsAlive) return;
            if (SkillUtils.IsFreezetime()) return;
            if (!ActiveSkillFramework.CanUseSkill(skillName, player)) return;

            if (!HoldingMp5(player))
            {
                SkillUtils.PrintToChat(player, "Musisz trzymać MP5, aby użyć Granatnika!", true);
                return;
            }

            ActiveSkillFramework.MarkSkillUsed(skillName, player);
            FireGrenade(player);
        }

        private static bool HoldingMp5(CCSPlayerController player)
        {
            var activeWeapon = player.PlayerPawn?.Value?.WeaponServices?.ActiveWeapon.Value;
            if (activeWeapon == null || !activeWeapon.IsValid) return false;
            return SkillUtils.GetDesignerName(activeWeapon) == Mp5DesignerName;
        }

        private static void FireGrenade(CCSPlayerController player)
        {
            var pawn = player.PlayerPawn?.Value;
            if (pawn == null || !pawn.IsValid || pawn.AbsOrigin == null) return;

            Vector position = new(pawn.AbsOrigin.X, pawn.AbsOrigin.Y, pawn.AbsOrigin.Z + pawn.ViewOffset.Z);
            Vector velocity = SkillUtils.GetForwardVector(pawn.EyeAngles) * Force;

            pendingOwners.Enqueue(player.Slot);
            SkillUtils.CreateHEGrenadeProjectile(position, angle, velocity, player.TeamNum);
        }

        public static HookResult OnEntityTakeDamage(CEntityInstance entity, CTakeDamageInfo info)
        {
            if (entity == null || !entity.IsValid || info == null) return HookResult.Continue;
            if (entity.DesignerName != "player") return HookResult.Continue;

            CBaseEntity? source = info.Attacker?.Value;
            if (source == null || source.DesignerName != "hegrenade_projectile")
                source = info.Inflictor?.Value;
            if (source == null || source.DesignerName != "hegrenade_projectile") return HookResult.Continue;

            string? name = source.Entity?.Name;
            if (string.IsNullOrEmpty(name) || !name.StartsWith("blastshot_")) return HookResult.Continue;

            var parts = name.Split('_');
            if (parts.Length < 2 || !int.TryParse(parts[1], out int ownerSlot)) return HookResult.Continue;

            var owner = Utilities.GetPlayerFromSlot(ownerSlot);
            if (owner == null || !owner.IsValid) return HookResult.Continue;

            var victimPawn = entity.As<CCSPlayerPawn>();
            if (victimPawn == null || !victimPawn.IsValid) return HookResult.Continue;

            KillfeedOverride.Credit(victimPawn, owner, "hegrenade", 1f);
            return HookResult.Continue;
        }

        public static void OnEntitySpawned(CEntityInstance entity)
        {
            if (entity.DesignerName != "hegrenade_projectile") return;

            var grenade = entity.As<CBaseCSGrenadeProjectile>();
            if (grenade == null || !grenade.IsValid || grenade.AbsRotation == null) return;

            Server.NextFrame(() =>
            {
                if (grenade == null || !grenade.IsValid) return;
                if (!NearlyEquals(angle.X, grenade.AbsRotation.X) ||
                    !NearlyEquals(angle.Y, grenade.AbsRotation.Y) ||
                    !NearlyEquals(angle.Z, grenade.AbsRotation.Z))
                    return;

                if (pendingOwners.TryDequeue(out int ownerSlot) && grenade.Entity != null)
                    grenade.Entity.Name = $"blastshot_{ownerSlot}_{grenade.Index}";

                grenade.TicksAtZeroVelocity = 100;
                grenade.Damage = ExplosionDamage;
                grenade.DmgRadius = ExplosionRadius;
                grenade.DetonateTime = 0;
            });
        }

        private static bool NearlyEquals(float a, float b, float epsilon = 0.001f) =>
            Math.Abs(a - b) < epsilon;
    }
}
