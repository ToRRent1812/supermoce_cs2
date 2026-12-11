using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using Supermoce.src.player;
using System.Collections.Concurrent;
using static Supermoce.Supermoce;

namespace Supermoce
{
    public class Nemesis : ISkill, IMenuSkill
    {
        private const Skills skillName = Skills.Nemesis;
        private static readonly ConcurrentDictionary<int, byte> marked = [];
        private static readonly ConcurrentDictionary<int, int> owners = [];

        public static void LoadSkill()
        {
            SkillUtils.RegisterMenuSkill(
                skillName,
                "Naznaczenie",
                "Naznaczasz wroga który będzie dostawać +25% obrażeń.",
                HudColor.Red);
        }

        public static void NewRound()
        {
            MenuSkillFramework.OnNewRound();
            marked.Clear();
            owners.Clear();
        }

        public static void EnableSkill(CCSPlayerController player)
        {
            var info = SkillUtils.GetPlayerInfo(player);
            if (info == null) return;

            info.SkillChance = 0;
            info.RandomPercentage = "+25%";
            MenuSkillFramework.OnSkillEnabled(skillName, player);
            SkillUtils.CreateTargetingMenu(player, null, "Nie znaleziono wroga.");
        }

        public static void DisableSkill(CCSPlayerController player)
        {
            if (player == null) return;

            MenuSkillFramework.OnSkillDisabled(player);
            if (owners.TryRemove(player.Slot, out int target))
                marked.TryRemove(target, out _);
            marked.TryRemove(player.Slot, out _);
        }

        public static void PlayerDisconnect(int slot)
        {
            if (owners.TryRemove(slot, out int target))
                marked.TryRemove(target, out _);

            marked.TryRemove(slot, out _);

            foreach (var (owner, value) in owners.ToArray())
                if (value == slot)
                    owners.TryRemove(owner, out _);
        }

        public static void TypeSkill(CCSPlayerController player, string[] commands)
        {
            if (!SkillUtils.TryGetTargetFromCommand(
                    player,
                    skillName,
                    commands,
                    out var playerInfo,
                    out var enemy,
                    alreadyUsedMsg: "Twoja moc została już wykorzystana.",
                    notFoundMsg: "Nie znaleziono gracza o takim ID."))
                return;

            if (playerInfo == null || enemy == null) return;

            marked[enemy.Slot] = 0;
            owners[player.Slot] = enemy.Slot;
            playerInfo.SkillChance = 1;

            MenuSkillFramework.OnSkillDisabled(player);
            SkillUtils.PrintToChat(player, $"Naznaczono: {enemy.PlayerName}");
            ToastService.Show(enemy, ToastKind.Steal, "NAZNACZONY!");
        }

        public static HookResult OnPlayerTakeDamage(CCSPlayerPawn victimPawn, CTakeDamageInfo info)
        {
            if (victimPawn == null || !victimPawn.IsValid || info == null) return HookResult.Continue;

            var victim = victimPawn.Controller?.Value?.As<CCSPlayerController>();
            if (victim == null || !victim.IsValid || !marked.ContainsKey(victim.Slot))
                return HookResult.Continue;

            if (info.Attacker == null || info.Attacker.Value == null)
                return HookResult.Continue;

            CCSPlayerPawn attackerPawn = new(info.Attacker.Value.Handle);
            if (attackerPawn.DesignerName != "player" || attackerPawn.Controller?.Value == null)
                return HookResult.Continue;

            var attacker = attackerPawn.Controller.Value.As<CCSPlayerController>();
            if (attacker == null || !attacker.IsValid) return HookResult.Continue;
            if (attacker == victim || attacker.Team == victim.Team) return HookResult.Continue;

            info.Damage *= 1.25f;
            return HookResult.Continue;
        }

        public static void PlayerDeath(EventPlayerDeath @event)
        {
            var victim = @event.Userid;
            if (victim == null) return;

            if (marked.TryRemove(victim.Slot, out _))
            {
                foreach (var (owner, target) in owners.ToArray())
                    if (target == victim.Slot)
                        owners.TryRemove(owner, out _);
            }
        }

        public static void OnTick()
        {
            if (owners.IsEmpty || Server.TickCount % 32 != 0) return;

            foreach (var (owner, target) in owners.ToArray())
            {
                var targetPlayer = Utilities.GetPlayerFromSlot(target);
                if (targetPlayer != null && targetPlayer.IsValid && targetPlayer.PawnIsAlive) continue;

                owners.TryRemove(owner, out _);
                marked.TryRemove(target, out _);
            }
        }
    }
}
