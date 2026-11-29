using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Entities.Constants;
using CounterStrikeSharp.API.Modules.Utils;
using Supermoce.src.player;
using System.Collections.Concurrent;
using static Supermoce.Supermoce;

namespace Supermoce
{
    public class ToxicSmoke : ISkill
    {
        private const Skills skillName = Skills.ToxicSmoke;

        private sealed class SmokeInfo
        {
            public CsTeam Team;
            public CCSPlayerController Owner = null!;
        }

        private static readonly ConcurrentDictionary<Vector, SmokeInfo> smokes = [];

        public static void LoadSkill()
        {
            SkillUtils.RegisterSkill(skillName, 
            "Chemik", 
            "Twoje granaty dymne zadają wrogom obrażenia. Granat po wypaleniu wraca do ręki", 
            HudColor.Green);
        }

        public static void NewRound()
        {
            smokes.Clear();
        }

        public static void EnableSkill(CCSPlayerController player)
        {
            SkillUtils.TryGiveWeapon(player, CsItem.SmokeGrenade);
        }

        public static void SmokegrenadeDetonate(EventSmokegrenadeDetonate @event)
        {
            var player = @event.Userid;
            if(player == null) return;
            if (Instance?.IsPlayerValid(player) == false) return;
            var playerInfo = SkillUtils.GetPlayerInfo(player);
            if (playerInfo?.Skill != skillName) return;
            smokes.TryAdd(new Vector(@event.X, @event.Y, @event.Z), new SmokeInfo
            {
                Team = player.Team,
                Owner = player,
            });

        }

        public static void SmokegrenadeExpired(EventSmokegrenadeExpired @event)
        {
            var player = @event.Userid;
            if(player == null) return;
            if (Instance?.IsPlayerValid(player) == false) return;
            var playerInfo = SkillUtils.GetPlayerInfo(player);
            if (playerInfo?.Skill != skillName) return;
            foreach (var smoke in smokes.Keys.Where(v => v.X == @event.X && v.Y == @event.Y && v.Z == @event.Z))
                smokes.TryRemove(smoke, out _);
            
            SkillUtils.TryGiveWeapon(player, CsItem.SmokeGrenade);
        }

        public static void OnTick()
        {
            if (Server.TickCount % 32 != 0) return;

            int rngDamage = Instance?.Random.Next(5, 11) ?? 5;

            foreach (var kv in smokes)
            {
                Vector smokePos = kv.Key;
                SmokeInfo smoke = kv.Value;
                CsTeam ownerTeam = smoke.Team;

                foreach (var player in Utilities.GetPlayers())
                {
                    if (player == null || !player.IsValid || player.PlayerPawn.Value == null || !player.PlayerPawn.Value.IsValid) continue;
                    if (player.PlayerPawn.Value.LifeState != (byte)LifeState_t.LIFE_ALIVE || player.PlayerPawn.Value.AbsOrigin == null) continue;
                    if (player.Team == CsTeam.Spectator) continue;
                    if (player.Team == ownerTeam) continue;

                    if (SkillUtils.GetDistance(smokePos, player.PlayerPawn.Value.AbsOrigin) <= 160)
                        {
                            SkillUtils.TakeHealth(player.PlayerPawn.Value, rngDamage, creditTo: smoke.Owner, killfeedWeapon: "smokegrenade");
                            ToastService.Show(player, ToastKind.Poison, "GAZOWANIE!", 2f);
                        }
                }
            }
        }
    }
}