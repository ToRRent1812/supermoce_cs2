using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Utils;
using Supermoce.src.player;
using static Supermoce.Supermoce;

namespace Supermoce
{
    public class Minefield : ISkill, IPassiveSkill
    {
        private const Skills skillName = Skills.Minefield;
        private const int MinChance = 1;
        private const int MaxChance = 5;
        private const float ExplosionDamage = 200f;
        private const float ExplosionRadius = 300f;

        private static readonly QAngle angle = new(11, 11, -11);

        public static void LoadSkill()
        {
            SkillUtils.RegisterPassiveSkill(
                skillName,
                "Pole minowe",
                "Wrogowie mają szansę wdepnąć w minę na bombsite.",
                HudColor.Brown,
                minValue: MinChance,
                maxValue: MaxChance,
                step: 1,
                customValueFormatter: value => $"{value}%");
        }

        public static void NewRound()
        {
            PassiveSkillFramework.OnNewRound();
        }

        public static void EnableSkill(CCSPlayerController player)
        {
            if (Instance?.IsPlayerValid(player) == false) return;

            var config = SkillUtils.GetPassiveSkillConfig(skillName);
            if (config != null)
                PassiveSkillFramework.OnSkillEnabled(skillName, player, config);
        }

        public static void DisableSkill(CCSPlayerController player)
        {
            if (Instance?.IsPlayerValid(player) == false) return;
            PassiveSkillFramework.OnSkillDisabled(skillName, player);
        }

        public static void OnTick()
        {
            if (Server.TickCount % 32 != 0) return;

            var config = SkillUtils.GetPassiveSkillConfig(skillName);
            if (config == null) return;

            foreach (var player in SkillUtils.CachedPlayers)
            {
                if (player == null || !player.IsValid || !player.PawnIsAlive) continue;

                var info = SkillUtils.GetPlayerInfo(player);
                if (info?.Skill != skillName) continue;

                int chancePercent = PassiveSkillFramework.GetRandomRoll(skillName, player, config);
                if (chancePercent <= 0) continue;
                float chance = chancePercent / 100f;

                foreach (var enemy in SkillUtils.GetAliveEnemies(player))
                {
                    if (enemy == null || !enemy.IsValid || !enemy.PawnIsAlive) continue;

                    var pawn = enemy.PlayerPawn?.Value;
                    if (pawn == null || !pawn.IsValid || pawn.AbsOrigin == null) continue;
                    if (!pawn.InBombZone) continue;

                    var velocity = pawn.AbsVelocity;
                    bool moving = Math.Abs(velocity.X) + Math.Abs(velocity.Y) > 10f;
                    bool jumping = enemy.Buttons.HasFlag(PlayerButtons.Jump) ||
                                   !((PlayerFlags)pawn.Flags).HasFlag(PlayerFlags.FL_ONGROUND);
                    if (!moving && !jumping) continue;

                    if ((Instance?.Random.NextDouble() ?? 1.0) > chance) continue;

                    Vector position = pawn.AbsOrigin;
                    SkillUtils.CreditExplosion(position, player, ExplosionRadius);
                    SkillUtils.CreateHEGrenadeProjectile(position, angle, new Vector(0, 0, 0), player.TeamNum);
                }
            }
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
