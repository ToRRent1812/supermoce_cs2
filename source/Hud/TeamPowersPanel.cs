using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Utils;
using PanoramaManager;

namespace Supermoce
{
    public static class TeamPowersPanel
    {
        public const float ShowSeconds = 10f;

        private sealed class State
        {
            public float HideAt;
            public float NextRefresh;
            public string Signature = "";
            public HudColor?[] Tones = new HudColor?[HudContract.TeamRows];
        }

        private static readonly Dictionary<int, State> _states = [];

        public static void ShowForTeams()
        {
            var hud = PanoramaBootstrap.TeamPowers;
            if (hud == null) return;

            foreach (var player in SkillUtils.CachedHumans)
            {
                if (player == null || !player.IsValid) continue;
                if (player.Team is not (CsTeam.CounterTerrorist or CsTeam.Terrorist)) continue;
                Show(player, hud);
            }
        }

        public static void Show(CCSPlayerController player, PanelHandle hud)
        {
            if (player == null || !player.IsValid || player.IsBot) return;

            hud.Open(player);
            hud.SetClassFor(player, HudContract.TeamPowersRoot, HudContract.HiddenClass, false);

            if (!_states.TryGetValue(player.Slot, out var state))
            {
                state = new State();
                for (int i = 0; i < state.Tones.Length; i++) state.Tones[i] = null;
                _states[player.Slot] = state;
            }

            state.HideAt = Server.CurrentTime + ShowSeconds;
            state.NextRefresh = 0f;
            Render(player, hud, state);
        }

        public static void Tick()
        {
            var hud = PanoramaBootstrap.TeamPowers;
            if (hud == null || _states.Count == 0) return;

            foreach (var (slot, state) in _states.ToArray())
            {
                var player = Utilities.GetPlayerFromSlot(slot);
                if (player == null || !player.IsValid)
                {
                    _states.Remove(slot);
                    continue;
                }

                if (Server.CurrentTime >= state.HideAt)
                {
                    Hide(player, hud);
                    continue;
                }

                if (Server.CurrentTime >= state.NextRefresh)
                {
                    state.NextRefresh = Server.CurrentTime + 0.5f;
                    Render(player, hud, state);
                }
            }
        }

        public static void Hide(CCSPlayerController player, PanelHandle hud)
        {
            _states.Remove(player.Slot);

            if (hud.IsOpenFor(player))
            {
                for (int i = 0; i < HudContract.TeamRows; i++)
                {
                    hud.SetVariableFor(player, $"sm_t{i}_name", "");
                    hud.SetVariableFor(player, $"sm_t{i}_skill", "");
                }
            }

            hud.SetClassFor(player, HudContract.TeamPowersRoot, HudContract.HiddenClass, true);
            hud.Close(player);
        }

        public static void Clear()
        {
            var hud = PanoramaBootstrap.TeamPowers;
            if (hud == null)
            {
                _states.Clear();
                return;
            }

            foreach (var player in SkillUtils.CachedHumans)
                if (player != null && player.IsValid)
                    Hide(player, hud);

            _states.Clear();
        }

        public static void ClearSlot(int slot) => _states.Remove(slot);

        public static void ResetRendered()
        {
            foreach (var state in _states.Values)
            {
                state.Signature = "";
                for (int i = 0; i < state.Tones.Length; i++) state.Tones[i] = null;
            }
        }

        private static void Render(CCSPlayerController player, PanelHandle hud, State state)
        {
            var teammates = SkillUtils.CachedPlayers
                .Where(p => p.Slot != player.Slot
                         && p.Team == player.Team
                         && p.Team is CsTeam.CounterTerrorist or CsTeam.Terrorist)
                .OrderBy(p => p.Slot)
                .Take(HudContract.TeamRows)
                .ToArray();

            var signature = string.Join('|', teammates.Select(p =>
            {
                var info = SkillUtils.GetPlayerInfo(p) ?? Event.EnsurePlayerInfo(p);
                return $"{info?.PlayerName}:{info?.Skill}:{p.PawnIsAlive}";
            }));

            if (signature == state.Signature) return;
            state.Signature = signature;

            for (int i = 0; i < HudContract.TeamRows; i++)
            {
                string rowId = $"SmTeamRow{i}";

                if (i >= teammates.Length)
                {
                    hud.SetClassFor(player, rowId, HudContract.HiddenClass, true);
                    ToggleTone(hud, player, i, ref state.Tones[i], null);
                    continue;
                }

                var mate = teammates[i];
                var info = SkillUtils.GetPlayerInfo(mate) ?? Event.EnsurePlayerInfo(mate);
                var skill = info == null ? null : SkillData.Find(info.Skill);

                hud.SetClassFor(player, rowId, HudContract.HiddenClass, false);
                hud.SetClassFor(player, rowId, "sm-dead", !mate.PawnIsAlive);

                hud.SetVariableFor(player, $"sm_t{i}_name", info?.PlayerName ?? mate.PlayerName);
                hud.SetVariableFor(player, $"sm_t{i}_skill", skill?.Name ?? "—");
                ToggleTone(hud, player, i, ref state.Tones[i], skill?.Color);
            }
        }

        private static void ToggleTone(PanelHandle hud, CCSPlayerController player, int row, ref HudColor? current, HudColor? tone)
        {
            if (current == tone) return;

            string panelId = $"SmTeamSkill{row}";
            if (current is { } oldTone) hud.SetClassFor(player, panelId, HudPalette.ClassFor(oldTone), false);
            if (tone is { } newTone) hud.SetClassFor(player, panelId, HudPalette.ClassFor(newTone), true);
            current = tone;
        }
    }
}
