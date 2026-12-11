using CounterStrikeSharp.API.Core;
using Supermoce.src.player;
using System.Collections.Concurrent;
using static Supermoce.Supermoce;

namespace Supermoce
{
    public class Punisher : ISkill
    {
        private const Skills skillName = Skills.Punisher;
        private const float StoreRatio = 0.3f;
        private const float MaxStored = 200f;

        private static readonly ConcurrentDictionary<int, float> stored = [];

        public static void LoadSkill()
        {
            SkillUtils.RegisterSkill(
                skillName,
                "Gigakoks",
                "Gromadzisz 30% otrzymanych obrażeń i wypuszczasz je w następnym trafieniu.",
                HudColor.Orange);
        }

        public static void NewRound()
        {
            stored.Clear();
        }

        public static void EnableSkill(CCSPlayerController player)
        {
            if (player == null || !player.IsValid) return;

            stored[player.Slot] = 0f;
            UpdateHud(player, 0f);
        }

        public static void DisableSkill(CCSPlayerController player)
        {
            if (player == null) return;

            stored.TryRemove(player.Slot, out _);
            var info = SkillUtils.GetPlayerInfo(player);
            if (info != null)
                info.RandomPercentage = null;
        }

        public static void PlayerDisconnect(int slot) => stored.TryRemove(slot, out _);

        public static void PlayerDeath(EventPlayerDeath @event)
        {
            var victim = @event.Userid;
            if (victim == null || !victim.IsValid) return;

            if (stored.ContainsKey(victim.Slot))
            {
                stored[victim.Slot] = 0f;
                UpdateHud(victim, 0f);
            }
        }

        public static HookResult OnPlayerTakeDamage(CCSPlayerPawn victimPawn, CTakeDamageInfo info)
        {
            if (victimPawn == null || !victimPawn.IsValid || info == null) return HookResult.Continue;
            if (info.Attacker == null || info.Attacker.Value == null) return HookResult.Continue;

            var victim = victimPawn.Controller?.Value?.As<CCSPlayerController>();
            if (victim == null || !victim.IsValid) return HookResult.Continue;

            CCSPlayerPawn attackerPawn = new(info.Attacker.Value.Handle);
            if (attackerPawn.DesignerName != "player" || attackerPawn.Controller?.Value == null)
                return HookResult.Continue;

            var attacker = attackerPawn.Controller.Value.As<CCSPlayerController>();
            if (attacker == null || !attacker.IsValid) return HookResult.Continue;
            if (attacker == victim || attacker.Team == victim.Team) return HookResult.Continue;

            if (stored.TryGetValue(attacker.Slot, out float banked) && banked > 0f)
            {
                info.Damage += banked;
                stored[attacker.Slot] = 0f;
                UpdateHud(attacker, 0f);
            }

            if (!stored.TryGetValue(victim.Slot, out float current)) return HookResult.Continue;

            float added = Math.Max(info.Damage, 0f) * StoreRatio;
            if (added <= 0f) return HookResult.Continue;

            float next = Math.Min(current + added, MaxStored);
            stored[victim.Slot] = next;
            UpdateHud(victim, next);

            return HookResult.Continue;
        }

        private static void UpdateHud(CCSPlayerController player, float amount)
        {
            var info = SkillUtils.GetPlayerInfo(player);
            if (info != null)
                info.RandomPercentage = $"{amount:0}";
        }
    }
}
