using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Timers;
using CounterStrikeSharp.API.Modules.Utils;
using Supermoce.src.player;
using System.Collections.Concurrent;
using static Supermoce.Supermoce;

namespace Supermoce
{
    public class Inheritance : ISkill
    {
        private const Skills skillName = Skills.Inheritance;
        private static readonly ConcurrentDictionary<int, byte> holders = [];

        public static void LoadSkill()
        {
            SkillUtils.RegisterSkill(
                skillName,
                "Drenaż",
                "Przejmujesz supermoc pierwszego poległego kolegi z drużyny.",
                HudColor.Yellow);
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
            var victim = @event.Userid;
            if (victim == null || !victim.IsValid) return;

            var victimInfo = SkillUtils.GetPlayerInfo(victim);
            if (victimInfo == null || victimInfo.IsDrawing) return;

            Skills copied = victimInfo.Skill;
            if (copied == Skills.None || copied == skillName || copied == Skills.Chameleon) return;

            foreach (var holderSlot in holders.Keys.ToArray())
            {
                var holder = Utilities.GetPlayerFromSlot(holderSlot);
                if (holder == null || !holder.IsValid || !holder.PawnIsAlive) continue;
                if (holder == victim || holder.Team != victim.Team) continue;

                var holderInfo = SkillUtils.GetPlayerInfo(holder);
                if (holderInfo?.Skill != skillName)
                {
                    holders.TryRemove(holderSlot, out _);
                    continue;
                }

                if (!CanInherit(holder, copied)) continue;

                holders.TryRemove(holderSlot, out _);
                Instance?.AddTimer(.1f, () => CopySkill(holderSlot, copied), TimerFlags.STOP_ON_MAPCHANGE);
            }
        }

        private static void CopySkill(int holderSlot, Skills copied)
        {
            var player = Utilities.GetPlayerFromSlot(holderSlot);
            if (player == null || !player.IsValid) return;

            var info = SkillUtils.GetPlayerInfo(player);
            if (info == null || info.Skill != skillName) return;

            info.Skill = copied;
            info.SpecialSkill = skillName;
            info.RandomPercentage = "";
            info.SkillChance = 0;

            Instance?.SkillAction(copied.ToString(), "EnableSkill", [player]);
            SkillUtils.PrintToChat(player, $"Przejęto supermoc: {SkillData.Find(copied)?.Name ?? copied.ToString()}");
        }

        private static bool CanInherit(CCSPlayerController player, Skills copied)
        {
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
