using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using Supermoce.src.player;
using System.Collections.Concurrent;
using static Supermoce.Supermoce;

namespace Supermoce
{
    public class NoMoney : ISkill
    {
        private const Skills skillName = Skills.NoMoney;
        private static readonly ConcurrentDictionary<int, byte> zeroAtFreeze = [];

        public static void LoadSkill()
        {
            SkillUtils.RegisterSkill(skillName, 
            "Komornik", 
            "Zabij wroga, by ukraść mu pieniądze", 
            HudColor.Blue);
        }

        public static void PlayerDeath(EventPlayerDeath @event)
        {
            CCSPlayerController? victimPlayer = @event.Userid;
            CCSPlayerController? attackerPlayer = @event.Attacker;

            if (attackerPlayer == null || !attackerPlayer.IsValid || victimPlayer == null || !victimPlayer.IsValid || attackerPlayer.TeamNum == victimPlayer.TeamNum) return;
            if (attackerPlayer == victimPlayer) return;

            var attackerInfo = SkillUtils.GetPlayerInfo(attackerPlayer);
            if (attackerInfo?.Skill == skillName)
            {
                var vmoneyServices = victimPlayer?.InGameMoneyServices;
                var amoneyServices = attackerPlayer?.InGameMoneyServices;
                if (vmoneyServices == null || amoneyServices == null) return;

                amoneyServices!.Account += vmoneyServices!.Account;
                vmoneyServices!.Account = 0;
                if (victimPlayer != null)
                    zeroAtFreeze.TryAdd(victimPlayer.Slot, 0);
                Utilities.SetStateChanged(victimPlayer!, "CCSPlayerController", "m_pInGameMoneyServices");
                Utilities.SetStateChanged(attackerPlayer!, "CCSPlayerController", "m_pInGameMoneyServices");
            }
        }

        public static void NewRound()
        {
             ProcessZeroAtFreeze();
        }

        public static void ProcessZeroAtFreeze()
        {
            if (zeroAtFreeze.IsEmpty) return;

            foreach (var kv in zeroAtFreeze)
            {
                int slot = kv.Key;
                var player = Utilities.GetPlayerFromSlot(slot);
                if(player == null) return;
                if (Instance?.IsPlayerValid(player) == false) continue;
                var moneyServices = player.InGameMoneyServices;
                if (moneyServices == null) continue;

                moneyServices.Account = 0;
                Utilities.SetStateChanged(player, "CCSPlayerController", "m_pInGameMoneyServices");
            }

            zeroAtFreeze.Clear();
        }
    }
}
