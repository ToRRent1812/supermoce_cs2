using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using System.Collections.Concurrent;
using Supermoce.src.player;

namespace Supermoce
{
    public class BrokenKnee : ISkill, IMenuSkill
    {
        private const Skills skillName = Skills.BrokenKnee;

        private static readonly ConcurrentDictionary<int, int> affectedPlayers = [];

        public static void LoadSkill()
        {
            SkillUtils.RegisterMenuSkill(
                skillName, 
                "Strzał w kolano", 
                "Wybierasz gracza, który będzie chodzić wolniej", 
                HudColor.Orange);
        }

        public static void NewRound()
        {
            MenuSkillFramework.OnNewRound();
            affectedPlayers.Clear();
            foreach (var player in SkillUtils.CachedPlayers)
            {
                var playerPawn = player.PlayerPawn.Value;
                if (playerPawn != null && player.PawnIsAlive)
                    playerPawn.VelocityModifier = 1f;
            }
        }

        public static void OnTick()
        {
            foreach (var player in SkillUtils.CachedPlayers)
            {
                if (!affectedPlayers.ContainsKey(player.Slot)) continue;

                var playerPawn = player.PlayerPawn?.Value;
                if (playerPawn == null || !player.PawnIsAlive || playerPawn.VelocityModifier == 0.75f) continue;

                var buttons = player.Buttons;
                if (buttons.HasFlag(PlayerButtons.Moveleft) || buttons.HasFlag(PlayerButtons.Moveright) || buttons.HasFlag(PlayerButtons.Forward) || buttons.HasFlag(PlayerButtons.Back))
                    playerPawn.VelocityModifier = 0.75f;
            }
        }

        public static void TypeSkill(CCSPlayerController player, string[] commands)
        {
            if (!SkillUtils.TryGetTargetFromCommand(player, skillName, commands, out var playerInfo, out var enemy))
                return;
            
            if(enemy == null || !enemy.IsValid || !enemy.PawnIsAlive) return;
            ToastService.Show(enemy, ToastKind.Slow, "SPOWOLNIENIE");
            affectedPlayers.TryAdd(enemy.Slot, 0);
            if (playerInfo != null) playerInfo.SkillChance = 1;
        }

        public static void EnableSkill(CCSPlayerController player)
        {
            MenuSkillFramework.OnSkillEnabled(skillName, player);
            SkillUtils.InitTargetingSkill(player, skillName);
        }

        public static void DisableSkill(CCSPlayerController player)
        {
            MenuSkillFramework.OnSkillDisabled(player);
            SkillUtils.DestroyTargetingSkill(player);
        }
    }
}