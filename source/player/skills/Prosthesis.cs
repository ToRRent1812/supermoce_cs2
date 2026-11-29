using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using Supermoce.src.player;
using static Supermoce.Supermoce;

namespace Supermoce
{
    public class Prosthesis : ISkill
    {
        private const Skills skillName = Skills.Prosthesis;

        public static void LoadSkill()
        {
            SkillUtils.RegisterSkill(skillName, 
            "Robot", 
            "Ramiona i nogi są kuloodporne", 
            HudColor.Gray);
        }

        public static void PlayerHurt(EventPlayerHurt @event)
        {
            var attacker = @event.Attacker;
            var victim = @event.Userid;
            int damage = @event.DmgHealth;
            var hitgroup = (HitGroup_t)@event.Hitgroup;

            if (Instance?.IsPlayerValid(attacker) == false || Instance?.IsPlayerValid(victim) == false) return;
            var victimInfo = SkillUtils.GetPlayerInfo(victim);
            if (victimInfo == null || victimInfo.Skill != skillName) return;

            HitGroup_t[] disabledHitbox = [HitGroup_t.HITGROUP_LEFTARM, HitGroup_t.HITGROUP_RIGHTARM, HitGroup_t.HITGROUP_LEFTLEG, HitGroup_t.HITGROUP_RIGHTLEG];
            if (disabledHitbox.Contains(hitgroup))
                RestoreHealth(victim!, damage);
        }

        private static void RestoreHealth(CCSPlayerController victim, float damage)
        {
            var playerPawn = victim.PlayerPawn.Value;
            if (playerPawn == null || !playerPawn.IsValid) return;
            var newHealth = playerPawn.Health + damage;

            if (newHealth > 100)
                newHealth = 100;

            playerPawn.Health = (int)newHealth;
            Utilities.SetStateChanged(playerPawn, "CBaseEntity", "m_iHealth");
        }
    }
}