using UnityEngine;
using System.Collections.Generic;
public static class World
{
    static readonly Dictionary<string, Material> paints = new Dictionary<string, Material>();
    public static Color RGB(string hex)
    {
        Color c;
        if (!ColorUtility.TryParseHtmlString("#" + hex, out c)) throw new System.Exception(hex);
        return c;
    }
    public static Material Mat(string hex)
    {
        if (paints.TryGetValue(hex, out var paint) && paint) return paint;
        var shader = Shader.Find("Mountain/Daylight");
        if (!shader) shader = Shader.Find("Unlit/Color");
        paint = new Material(shader) { color = RGB(hex), name = hex };
        paints[hex] = paint;
        return paint;
    }
}
