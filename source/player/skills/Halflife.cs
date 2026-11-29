using CounterStrikeSharp.API.Core;
using Supermoce.src.player;

namespace Supermoce
{
    public class Halflife : ISkill, IMenuSkill
    {
        private const Skills skillName = Skills.Halflife;

        public static void LoadSkill()
        {
            SkillUtils.RegisterMenuSkill(skillName, 
            "Half-Life", 
            "Wybierasz gracza, który straci połowę zdrowia", 
            HudColor.Orange);
        }

        public static void NewRound()
        {
            MenuSkillFramework.OnNewRound();
        }

        public static void TypeSkill(CCSPlayerController player, string[] commands)
        {
            if (!SkillUtils.TryGetTargetFromCommand(player, skillName, commands, out var playerInfo, out var enemy))
                return;

            var enemyPawn = enemy!.PlayerPawn?.Value;
            if (enemyPawn != null && enemyPawn.IsValid)
                SkillUtils.TakeHealth(enemyPawn, enemyPawn.Health / 2);

            ToastService.Show(enemy, ToastKind.Damage, "-50% HP!");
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