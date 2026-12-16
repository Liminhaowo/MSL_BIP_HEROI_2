using UnityEngine;

public static class AetherPalette
{
    public static readonly Color Cyan = Hex("32D9F5");
    public static readonly Color Green = Hex("56E88A");
    public static readonly Color Mint = Hex("7AF5CA");
    public static readonly Color Violet = Hex("B17AFF");
    public static readonly Color Gold = Hex("FFC45C");
    public static readonly Color Ruby = Hex("E34B59");
    public static readonly Color Void = Hex("09121D");
    public static readonly Color Steel = Hex("172634");
    public static readonly Color White = Hex("E6F2FA");
    public static Color Alpha(Color color, float alpha) { color.a = alpha; return color; }
    private static Color Hex(string value) { ColorUtility.TryParseHtmlString("#" + value, out Color color); return color; }
}
