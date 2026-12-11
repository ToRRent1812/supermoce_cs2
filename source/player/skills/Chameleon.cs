using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Timers;
using CounterStrikeSharp.API.Modules.Utils;
using Supermoce.src.player;
using System.Collections.Concurrent;
using static Supermoce.Supermoce;

namespace Supermoce
{
    public class Chameleon : ISkill
    {
        private const Skills skillName = Skills.Chameleon;
        private static readonly ConcurrentDictionary<int, byte> holders = [];

        public static void LoadSkill()
        {
            SkillUtils.RegisterSkill(
                skillName,
                "Kameleon",
                "Otrzymujesz supermoc twojej pierwszej ofiary",
                HudColor.Green);
        }

        public static void NewRound()
        {
            holders.Clear();
        }

        public static void EnableSkill(CCSPlayerController player)
        {
            if (player == null || !player.IsValid) return;
            holders[player.Slot] = 0;
        }

        public static void DisableSkill(CCSPlayerController player)
        {
            if (player == null) return;
            holders.TryRemove(player.Slot, out _);
        }

        public static void PlayerDisconnect(int slot) => holders.TryRemove(slot, out _);

        public static void PlayerDeath(EventPlayerDeath @event)
        {
            var attacker = @event.Attacker;
            var victim = @event.Userid;
            if (attacker == null || victim == null || !attacker.IsValid || !victim.IsValid) return;
            if (attacker == victim || attacker.Team == victim.Team) return;
            if (!holders.ContainsKey(attacker.Slot)) return;

            var attackerInfo = SkillUtils.GetPlayerInfo(attacker);
            if (attackerInfo?.Skill != skillName) return;

            var victimInfo = SkillUtils.GetPlayerInfo(victim);
            if (victimInfo == null || victimInfo.IsDrawing) return;

            Skills copied = victimInfo.Skill;
            if (!CanCopy(attacker, copied)) return;

            holders.TryRemove(attacker.Slot, out _);
            int attackerSlot = attacker.Slot;

            Instance?.AddTimer(.1f, () => CopySkill(attackerSlot, copied), TimerFlags.STOP_ON_MAPCHANGE);
        }

        private static void CopySkill(int attackerSlot, Skills copied)
        {
            var player = Utilities.GetPlayerFromSlot(attackerSlot);
            if (player == null || !player.IsValid) return;

            var info = SkillUtils.GetPlayerInfo(player);
            if (info == null || info.Skill != skillName) return;

            Instance?.SkillAction(skillName.ToString(), "DisableSkill", [player]);

            info.Skill = copied;
            info.SpecialSkill = skillName;
            info.RandomPercentage = "";
            info.SkillChance = 0;

            Instance?.SkillAction(copied.ToString(), "EnableSkill", [player]);
            SkillUtils.PrintToChat(player, $"Skopiowano supermoc: {SkillData.Find(copied)?.Name ?? copied.ToString()}");
        }

        private static bool CanCopy(CCSPlayerController player, Skills copied)
        {
            if (copied == Skills.None || copied == skillName || copied == Skills.Inheritance)
                return false;

            var data = SkillData.Find(copied);
            if (data == null) return false;

            if (data.TeamNumber == 1 && player.Team != CsTeam.Terrorist) return false;
            if (data.TeamNumber == 2 && player.Team != CsTeam.CounterTerrorist) return false;
            if (data.Objective == 1 && !GameState.IsBombMap) return false;
            if (data.Objective == 2 && !GameState.IsHostageMap) return false;

            return true;
        }
    }
}
