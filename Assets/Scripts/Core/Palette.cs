using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Incremental.Core
{
    /// <summary>
    /// Single source of truth for the "Elwynn Dusk Camp" art bible palette.
    /// Every material, light tint, particle, and runtime UI highlight reads from here.
    /// </summary>
    [NoAutoStaticsCleanup]
    public static class Palette
    {
        public static readonly Color MeadowGround    = Hex("#5A7D42");
        public static readonly Color MeadowAccent    = Hex("#4C6D36");
        public static readonly Color CampDirt        = Hex("#8B6B4A");
        public static readonly Color CampDirtRing    = Hex("#735639");
        public static readonly Color PineFoliage     = Hex("#2F5233");
        public static readonly Color PineFoliageDark = Hex("#223D26");
        public static readonly Color TreeBark        = Hex("#6E4B32");
        public static readonly Color GraniteStone    = Hex("#7C8288");
        public static readonly Color GraniteDark     = Hex("#5A6066");

        public static readonly Color BoarHide        = Hex("#6B442A");
        public static readonly Color BoarHideDark    = Hex("#4C2F1C");
        public static readonly Color BoarSnout       = Hex("#C58B73");
        public static readonly Color BoarTusk        = Hex("#EDE4D3");
        public static readonly Color GoldenBoar      = Hex("#E6B438");

        public static readonly Color PeasantTunic    = Hex("#B89B72");
        public static readonly Color PeasantBelt     = Hex("#5B3C26");
        public static readonly Color PeasantSkin     = Hex("#E2B996");
        public static readonly Color PeasantHair     = Hex("#4A3321");
        public static readonly Color PeasantBoots    = Hex("#4D3624");

        public static readonly Color TentCanvas      = Hex("#DFD3B8");
        public static readonly Color TentTrim        = Hex("#8C3B2B");
        public static readonly Color CampfireEmber   = Hex("#FF7A2F");
        public static readonly Color CampfireFlame   = Hex("#FFB84D");
        public static readonly Color CampfireWood    = Hex("#4E3220");
        public static readonly Color WorkTableWood   = Hex("#9A6B42");
        public static readonly Color StoneToolHead   = Hex("#8F969E");
        public static readonly Color BoneClub        = Hex("#EDE3CF");

        public static readonly Color SunWarm         = Hex("#FFE6BE");
        public static readonly Color SkyTop          = Hex("#4E6E9A");
        public static readonly Color SkyHorizon      = Hex("#C7B59C");
        public static readonly Color ShadowBounce    = Hex("#3B4C6B");
        public static readonly Color FogTint         = Hex("#8E9C9A");

        public static readonly Color XpGold          = Hex("#F5C542");
        public static readonly Color StaminaGreen    = Hex("#58C46A");
        public static readonly Color StaminaWarm     = Hex("#FF9E42");
        public static readonly Color StaminaLow      = Hex("#E05347");
        public static readonly Color DamageWhite     = Hex("#FFF7E8");
        public static readonly Color DamageCrit      = Hex("#FFD247");
        public static readonly Color HitFlash        = Hex("#FFF1D6");

        public static readonly Color MeatRed         = Hex("#D4554A");
        public static readonly Color WoodBrown       = Hex("#B67B48");
        public static readonly Color StoneGray       = Hex("#A6B0BA");

        public static Color Hex(string hex)
        {
            if (ColorUtility.TryParseHtmlString(hex, out var color))
                return color;
            return Color.magenta;
        }
    }
}
