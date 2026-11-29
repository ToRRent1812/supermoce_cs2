using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;

namespace Supermoce
{
    public static class KillfeedOverride
    {
        private sealed class Entry
        {
            public int KillerSlot;
            public string Weapon = "world";
            public float Expires;
            public bool OnlyIfUncredited = true;
        }

        private sealed class Original
        {
            public CCSPlayerController? Attacker;
            public string Weapon = "";
        }

        private static readonly Dictionary<int, Entry> _pending = [];
        private static readonly Dictionary<int, Original> _original = [];

        public static void Credit(
            CCSPlayerController? victim,
            CCSPlayerController? killer,
            string weapon,
            float ttl = 1f,
            bool onlyIfUncredited = true)
        {
            if (victim == null || !victim.IsValid) return;
            if (killer == null || !killer.IsValid || killer == victim) return;

            _pending[victim.Slot] = new Entry
            {
                KillerSlot = killer.Slot,
                Weapon = string.IsNullOrWhiteSpace(weapon) ? "world" : weapon,
                Expires = Server.CurrentTime + ttl,
                OnlyIfUncredited = onlyIfUncredited,
            };
        }

        public static void Credit(
            CCSPlayerPawn? victimPawn,
            CCSPlayerController? killer,
            string weapon,
            float ttl = 1f,
            bool onlyIfUncredited = true)
        {
            var victim = victimPawn?.Controller?.Value?.As<CCSPlayerController>();
            if (victim != null)
                Credit(victim, killer, weapon, ttl, onlyIfUncredited);
        }

        public static bool TryApply(EventPlayerDeath @event)
        {
            var victim = @event.Userid;
            if (victim == null || !victim.IsValid) return false;

            if (!_pending.Remove(victim.Slot, out var entry))
            {
                _original.Remove(victim.Slot);
                return false;
            }
            if (entry.Expires <= Server.CurrentTime) return false;

            var killer = Utilities.GetPlayerFromSlot(entry.KillerSlot);
            if (killer == null || !killer.IsValid) return false;

            var existing = @event.Attacker;
            if (entry.OnlyIfUncredited &&
                existing != null && existing.IsValid && existing != victim)
                return false;

            _original[victim.Slot] = new Original
            {
                Attacker = existing,
                Weapon = @event.Weapon,
            };

            @event.Attacker = killer;
            @event.Weapon = entry.Weapon;
            @event.Headshot = false;
            @event.Noscope = false;
            @event.Thrusmoke = false;
            @event.Attackerblind = false;
            @event.Attackerinair = false;
            @event.Assistedflash = false;
            @event.Assister = null;

            return true;
        }

        public static void Tick()
        {
            if (_pending.Count == 0) return;

            float now = Server.CurrentTime;
            foreach (var (slot, entry) in _pending.ToArray())
                if (entry.Expires <= now)
                    _pending.Remove(slot);
        }

        public static void Restore(EventPlayerDeath @event)
        {
            var victim = @event.Userid;
            if (victim == null) return;
            if (!_original.Remove(victim.Slot, out var original)) return;

            @event.Attacker = original.Attacker;
            @event.Weapon = original.Weapon;
        }

        public static void ClearSlot(int slot)
        {
            _pending.Remove(slot);
            _original.Remove(slot);
        }

        public static void ClearAll()
        {
            _pending.Clear();
            _original.Clear();
        }
    }
}
