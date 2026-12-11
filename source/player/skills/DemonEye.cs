using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using Supermoce.src.player;
using static Supermoce.Supermoce;

namespace Supermoce
{
    public class DemonEye : ISkill
    {
        private const Skills skillName = Skills.DemonEye;
        private const int MinDamage = 1;
        private const int MaxDamage = 10;
        private const float SoundVolume = 0.3f;

        public static void LoadSkill()
        {
            SkillUtils.RegisterSkill(
                skillName,
                "Oko Saurona",
                "Zadajesz obrażenia wrogom, na których patrzysz.",
                HudColor.Red);
        }

        public static void EnableSkill(CCSPlayerController player)
        {
            var info = SkillUtils.GetPlayerInfo(player);
            if (info != null)
                info.RandomPercentage = $"{MinDamage}-{MaxDamage} / 1s";
        }

        public static void DisableSkill(CCSPlayerController player)
        {
            var info = SkillUtils.GetPlayerInfo(player);
            if (info != null)
                info.RandomPercentage = null;
        }

        public static void OnTick()
        {
            if (SkillUtils.IsFreezetime()) return;
            if (Server.TickCount % 64 != 0) return;

            foreach (var player in SkillUtils.CachedPlayers)
            {
                if (player == null || !player.IsValid || !player.PawnIsAlive) continue;

                var info = SkillUtils.GetPlayerInfo(player);
                if (info?.Skill != skillName) continue;

                int damage = Instance?.Random.Next(MinDamage, MaxDamage + 1) ?? MinDamage;
                uint mask = 1u << (player.Slot % 32);

                foreach (var enemy in SkillUtils.GetAliveEnemies(player))
                {
                    if (enemy == null || !enemy.IsValid || !enemy.PawnIsAlive) continue;
                    if (SkillUtils.GetPlayerInfo(enemy)?.Skill == Skills.Ghost) continue;

                    var pawn = enemy.PlayerPawn?.Value;
                    if (pawn == null || !pawn.IsValid) continue;
                    if ((pawn.EntitySpottedState.SpottedByMask[0] & mask) == 0) continue;

                    SkillUtils.TakeHealth(pawn, damage, playSound: false, creditTo: player, killfeedWeapon: "world");
                    pawn.EmitSound("Player.DamageBody.Victim", volume: SoundVolume);
                }
            }
        }
    }
}
