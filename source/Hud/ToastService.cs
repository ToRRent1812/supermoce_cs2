using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;

namespace Supermoce
{
    public enum ToastKind
    {
        Info,
        Damage,
        Poison,
        Blind,
        Slow,
        Disarm,
        Steal,
        Money,
        Teleport,
        Jam,
        Bomb,
    }

    public static class ToastService
    {
        public const float DefaultDuration = 3f;
        private const string Separator = " · ";

        private sealed class Entry
        {
            public string Text = "";
            public float Expires;
            public long Sequence;
        }

        private sealed class State
        {
            public readonly Dictionary<ToastKind, Entry> Entries = [];
            public string? Cache;
            public bool Dirty = true;
        }

        private static readonly Dictionary<int, State> _states = [];
        private static long _nextSequence;

        public static void Show(CCSPlayerController? player, ToastKind kind, string text, float duration = DefaultDuration)
        {
            if (player == null || !player.IsValid || player.IsBot) return;

            if (!_states.TryGetValue(player.Slot, out var state))
            {
                state = new State();
                _states[player.Slot] = state;
            }

            float expires = Server.CurrentTime + duration;

            if (state.Entries.TryGetValue(kind, out var existing))
            {
                existing.Expires = expires;
                if (existing.Text == text) return;

                existing.Text = text;
                state.Dirty = true;
                return;
            }

            state.Entries[kind] = new Entry
            {
                Text = text,
                Expires = expires,
                Sequence = ++_nextSequence,
            };
            state.Dirty = true;
        }

        public static void ShowAll(ToastKind kind, string text, float duration = DefaultDuration)
        {
            foreach (var player in SkillUtils.CachedHumans)
                Show(player, kind, text, duration);
        }

        public static bool TryGetActive(int slot, out string text)
        {
            text = "";
            if (!_states.TryGetValue(slot, out var state)) return false;

            if (PruneExpired(state, Server.CurrentTime))
                state.Dirty = true;

            if (state.Entries.Count == 0)
            {
                _states.Remove(slot);
                return false;
            }

            if (state.Dirty)
                Rebuild(state);

            text = state.Cache ?? "";
            return text.Length > 0;
        }

        public static void Tick()
        {
            if (_states.Count == 0) return;

            float now = Server.CurrentTime;
            foreach (var (slot, state) in _states.ToArray())
            {
                if (PruneExpired(state, now))
                    state.Dirty = true;

                if (state.Entries.Count == 0)
                {
                    _states.Remove(slot);
                    continue;
                }

                if (state.Dirty)
                    Rebuild(state);
            }
        }

        public static void ClearSlot(int slot) => _states.Remove(slot);

        public static void ClearAll() => _states.Clear();

        private static bool PruneExpired(State state, float now)
        {
            bool removed = false;
            foreach (var (kind, entry) in state.Entries.ToArray())
            {
                if (entry.Expires > now) continue;
                state.Entries.Remove(kind);
                removed = true;
            }

            return removed;
        }

        private static void Rebuild(State state)
        {
            state.Cache = string.Join(Separator, state.Entries.Values
                .OrderByDescending(entry => entry.Sequence)
                .Select(entry => entry.Text));
            state.Dirty = false;
        }
    }
}
