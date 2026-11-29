using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using Supermoce.src.player;
using static Supermoce.Supermoce;

namespace Supermoce
{
    public class Thief : ISkill, IMenuSkill
    {
        private const Skills skillName = Skills.Thief;

        public static void LoadSkill()
        {
            SkillUtils.RegisterMenuSkill(skillName, 
            "Złodziej", 
            "Możesz ukraść supermoc 1 wroga", 
            HudColor.Gray);
        }

        public static void NewRound()
        {
            MenuSkillFramework.OnNewRound();
        }

        public static void TypeSkill(CCSPlayerController player, string[] commands)
        {
            if (!SkillUtils.ValidateSkillUse(player, skillName, out var playerInfo))
                return;

            string enemyId = commands[0];
            var enemy = SkillUtils.CachedPlayers.FirstOrDefault(p => p.Index.ToString() == enemyId);
            if (enemy == null)
            {
                SkillUtils.PrintToChat(player, $"Nie znaleziono gracza o takim ID.", true);
                return;
            }

            StealSkill(player, enemy);
        }

        public static void EnableSkill(CCSPlayerController player)
        {
            MenuSkillFramework.OnSkillEnabled(skillName, player);

            SkillUtils.CreateTargetingMenu(
                player,
                enemy =>
                {
                    var enemyInfo = SkillUtils.GetPlayerInfo(enemy);
                    var skillData = enemyInfo == null ? null : SkillData.Find(enemyInfo.Skill);
                    return skillData != null && skillData.TeamNumber == 0;
                },
                null,
                () => Event.SetRandomSkill(player));
        }

        public static void DisableSkill(CCSPlayerController player)
        {
            MenuSkillFramework.OnSkillDisabled(player);
            var playerInfo = SkillUtils.GetPlayerInfo(player);
            if (playerInfo == null) return;
            playerInfo.SpecialSkill = Skills.None;
        }

        private static void StealSkill(CCSPlayerController player, CCSPlayerController enemy)
        {
            var playerInfo = SkillUtils.GetPlayerInfo(player);
            var enemyInfo = SkillUtils.GetPlayerInfo(enemy);
            if (playerInfo == null || enemyInfo == null) return;
            var enemySkill = enemyInfo.Skill;

            SkillUtils.CloseMenu(player);
            Instance?.AddTimer(.1f, () =>
            {
                playerInfo.Skill = enemySkill;
                playerInfo.SpecialSkill = skillName;
                playerInfo.RandomPercentage = "";
                SkillUtils.CloseMenu(player);
                Instance?.SkillAction(enemySkill.ToString(), "EnableSkill", [player]);
            });

            Instance?.AddTimer(.1f, () =>
            {
                Instance?.SkillAction(enemySkill.ToString(), "DisableSkill", [enemy]);
                enemyInfo.SpecialSkill = enemySkill;
                enemyInfo.Skill = Skills.None;
                enemyInfo.RandomPercentage = "";
                ToastService.Show(enemy, ToastKind.Steal, "KRADZIEŻ MOCY!");
            });
        }
    }
}