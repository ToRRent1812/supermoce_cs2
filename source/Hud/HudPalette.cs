namespace Supermoce
{
    public enum HudColor
    {
        Gray,
        Red,
        Orange,
        Yellow,
        Lime,
        Green,
        Cyan,
        Blue,
        Purple,
        Pink,
        White,
        Brown,
    }

    public static class HudPalette
    {
        public const HudColor Danger = HudColor.Red;
        public const HudColor Warn = HudColor.Orange;
        public const HudColor Info = HudColor.Blue;
        public const HudColor Success = HudColor.Green;

        public static string ClassFor(HudColor color) => $"tone-{Name(color)}";

        public static string BorderClassFor(HudColor color) => $"bl-{Name(color)}";

        private static string Name(HudColor color) => color.ToString().ToLowerInvariant();
    }
}
