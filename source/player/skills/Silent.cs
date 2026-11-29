using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Modules.UserMessages;
using Supermoce.src.player;
using static Supermoce.Supermoce;

namespace Supermoce
{
    public class Silent : ISkill
    {
        private const Skills skillName = Skills.Silent;

        public static void LoadSkill()
        {
            SkillUtils.RegisterSkill(skillName, 
            "Cichociemny", 
            "Twoje kroki i skoki są niesłyszalne dla INNYCH graczy", 
            HudColor.Gray);
        }

        public static void PlayerMakeSound(UserMessage um)
        {
            var soundevent = um.ReadUInt("soundevent_hash");
            var userIndex = um.ReadUInt("source_entity_index");
            if (userIndex == 0) return;

            if (Instance?.footstepSoundEvents.Contains(soundevent) == false && Instance?.silentSoundEvents.Contains(soundevent) == false)
                return;

            var player = Utilities.GetPlayers().FirstOrDefault(p => p.Pawn?.Value != null && p.Pawn.Value.IsValid && p.Pawn.Value.Index == userIndex);
            if (Instance?.IsPlayerValid(player) == false) return;

            var playerInfo = SkillUtils.GetPlayerInfo(player);
            if (playerInfo?.Skill != skillName) return;

            um.Recipients.Clear();
        }
    }
}