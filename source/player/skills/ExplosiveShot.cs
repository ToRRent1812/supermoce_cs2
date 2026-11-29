using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Utils;
using Supermoce.src.player;
using static Supermoce.Supermoce;
using Vector = CounterStrikeSharp.API.Modules.Utils.Vector;

namespace Supermoce
{
    public class ExplosiveShot : ISkill, IPassiveSkill
    {
        private const Skills skillName = Skills.ExplosiveShot;

        private static readonly QAngle angle = new(5, 10, -4);
        private static int lastTick = 0;

        public static void LoadSkill()
        {
            SkillUtils.RegisterPassiveSkill(
                skillName,
                "Wybuchowy strzał",
                "Szansa na zamianę trafionego pocisku w wybuch",
                HudColor.Red,
                minValue: 10,
                maxValue: 40,
                step: 3,
                customValueFormatter: (value) => $"{value}%");
        }

        public static void EnableSkill(CCSPlayerController player)
        {
            if (Instance?.IsPlayerValid(player) == false) return;

            var playerInfo = SkillUtils.GetPlayerInfo(player);
            if (playerInfo == null) return;

            var config = SkillUtils.GetPassiveSkillConfig(skillName);
            if (config != null)
            {
                PassiveSkillFramework.OnSkillEnabled(skillName, player, config);

                int randomRoll = PassiveSkillFramework.GetRandomRoll(skillName, player, config);
                playerInfo.SkillChance = randomRoll / 100f;
            }
        }

        public static void NewRound()
        {
            foreach (var player in SkillUtils.CachedPlayers)
                DisableSkill(player);
        }

        public static void DisableSkill(CCSPlayerController player)
        {
            if (Instance?.IsPlayerValid(player) == false) return;
            PassiveSkillFramework.OnSkillDisabled(skillName, player);

            var playerInfo = SkillUtils.GetPlayerInfo(player);
            if (playerInfo == null) return;
            playerInfo.SkillChance = 1f;
        }

        private static void SpawnExplosion(Vector vector, CCSPlayerController owner)
        {
            lastTick = Server.TickCount;
            CreditNearbyPlayers(vector, owner);
            SkillUtils.CreateHEGrenadeProjectile(vector, angle, new Vector(0, 0, 0), 0);
        }

        private static void CreditNearbyPlayers(Vector position, CCSPlayerController owner)
        {
            const float radius = 500f;

            foreach (var player in SkillUtils.CachedPlayers)
            {
                if (player == null || !player.IsValid || !player.PawnIsAlive) continue;

                var pawn = player.PlayerPawn?.Value;
                if (pawn == null || !pawn.IsValid || pawn.AbsOrigin == null) continue;
                if (SkillUtils.GetDistance(position, pawn.AbsOrigin) > radius) continue;

                KillfeedOverride.Credit(player, owner, "hegrenade", 3f);
            }
        }

        public static void OnEntitySpawned(CEntityInstance entity)
        {
            if (entity.DesignerName != "hegrenade_projectile") return;

            var heProjectile = entity.As<CBaseCSGrenadeProjectile>();
            if (heProjectile == null || !heProjectile.IsValid || heProjectile.AbsRotation == null) return;

            Server.NextFrame(() =>
            {
                if (heProjectile == null || !heProjectile.IsValid) return;
                if (!(NearlyEquals(angle.X, heProjectile.AbsRotation.X) && NearlyEquals(angle.Y, heProjectile.AbsRotation.Y) && NearlyEquals(angle.Z, heProjectile.AbsRotation.Z)))
                    return;

                heProjectile.TicksAtZeroVelocity = 100;
                heProjectile.TeamNum = (byte)CsTeam.None;
                heProjectile.Damage = 150f;
                heProjectile.DmgRadius = 500f;
                heProjectile.DetonateTime = 0;
            });
        }

        private static bool NearlyEquals(float a, float b, float epsilon = 0.001f) => Math.Abs(a - b) < epsilon;

        public static HookResult OnEntityTakeDamage(CEntityInstance entity, CTakeDamageInfo info)
        {
            if (lastTick == Server.TickCount) return HookResult.Continue;

            if (entity == null || entity.Entity == null || info == null || info.Attacker == null || info.Attacker.Value == null)
                return HookResult.Continue;

            CCSPlayerPawn attackerPawn = new(info.Attacker.Value.Handle);

            if (attackerPawn.DesignerName != "player")
                return HookResult.Continue;

            if (attackerPawn == null || attackerPawn.Controller?.Value == null)
                return HookResult.Continue;

            CCSPlayerController attacker = attackerPawn.Controller.Value.As<CCSPlayerController>();
            var playerInfo = SkillUtils.GetPlayerInfo(attacker);
            if (playerInfo == null || playerInfo.Skill != skillName) return HookResult.Continue;
            var activeWeapon = attackerPawn.WeaponServices?.ActiveWeapon.Value;
            if (activeWeapon != null && activeWeapon.IsValid)
            {
                string wname = SkillUtils.GetDesignerName(activeWeapon);
                if (string.IsNullOrEmpty(wname)) wname = activeWeapon.DesignerName ?? string.Empty;
                if (wname.Contains("weapon_knife")) return HookResult.Continue;
            }
            if (Instance?.Random.NextDouble() <= playerInfo.SkillChance)
                SpawnExplosion(info.DamagePosition, attacker);

            return HookResult.Continue;
        }
    }
}