using UnityEngine;
namespace Wild
{
    /// Storybook wilderness at golden hour. Every UI, particle and light colour comes from here.
    public static class Palette
    {
        public static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
        public static Color Cream => Hex("#FFF4DC"); public static Color Gold => Hex("#FFC94A"); public static Color Danger => Hex("#FF5A4E");
        public static Color Leaf => Hex("#7ED07A"); public static Color Night => Hex("#10202B"); public static Color Aqua => Hex("#7DE8FF"); public static Color Dust => Hex("#C9B48A");
        public static Color Biome(Biome b) => b switch { Wild.Biome.Meadow => Hex("#FFD65A"), Wild.Biome.Blossom => Hex("#FF86C4"), Wild.Biome.Frost => Hex("#8FE3FF"), Wild.Biome.Ember => Hex("#FF7E33"), _ => Hex("#A98BFF") };
    }
    public class WingTheme { public string id, name, hint; public Color trail; public int wisps; public bool tails, boss; }
    public static class WingThemes
    {
        public static WingTheme[] Create() => new[] {
            new WingTheme{id="Monarch",name="Monarch Blaze",trail=Palette.Hex("#FF9E00")}, new WingTheme{id="Morpho",name="Blue Morpho",trail=Palette.Hex("#00E5FF")},
            new WingTheme{id="Emerald",name="Emerald Tail",trail=Palette.Hex("#34D399"),tails=true}, new WingTheme{id="Empress",name="Crimson Empress",trail=Palette.Hex("#F43F5E")},
            new WingTheme{id="Frostwing",name="Frostwing",trail=Palette.Hex("#BFEBFF"),wisps=8}, new WingTheme{id="Emberwing",name="Emberwing",trail=Palette.Hex("#FF6A2B"),wisps=18}, new WingTheme{id="Lunar",name="Lunar Silk",trail=Palette.Hex("#B79BFF"),wisps=30,tails=true},
            new WingTheme{id="Dawnbreaker",name="Dawnbreaker",trail=Palette.Hex("#8CFFE6"),boss=true} };
    }
}
