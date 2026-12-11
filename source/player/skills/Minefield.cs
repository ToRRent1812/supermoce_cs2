using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Utils;
using Supermoce.src.player;
using static Supermoce.Supermoce;

namespace Supermoce
{
    public class Minefield : ISkill
    {
        private const Skills skillName = Skills.Minefield;
        private const float Chance = 0.02f;
        private const float ExplosionDamage = 200f;
        private const float ExplosionRadius = 300f;

        private static readonly QAngle angle = new(11, 11, -11);

        public static void LoadSkill()
        {
            SkillUtils.RegisterSkill(
                skillName,
                "Pole minowe",
                "Wrogowie mają 2% szans że wdepną w minę na bombsite.",
                HudColor.Brown);
        }

        public static void EnableSkill(CCSPlayerController player)
        {
            var info = SkillUtils.GetPlayerInfo(player);
            if (info != null)
                info.RandomPercentage = "2%";
        }

        public static void OnTick()
        {
            if (Server.TickCount % 32 != 0) return;

            foreach (var player in SkillUtils.CachedPlayers)
            {
                if (player == null || !player.IsValid || !player.PawnIsAlive) continue;

                var info = SkillUtils.GetPlayerInfo(player);
                if (info?.Skill != skillName) continue;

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

                    if ((Instance?.Random.NextDouble() ?? 1.0) > Chance) continue;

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
