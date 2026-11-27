using System;
using Mapsui.Styles;

public static class RouteColorGenerator
{
    public static Color FromLegProgress(int legIndex, int totalLegs, double startHue = 35.0, double endHue = 210.0)
    {
        double t = totalLegs <= 1 ? 0.0 : (double)legIndex / (totalLegs - 1);
        t = Math.Clamp(t, 0.0, 1.0);

        double hue = startHue + (endHue - startHue) * t;
        return HslToColor(hue, saturation: 0.85, lightness: 0.52);
    }

    private static Color HslToColor(double hue, double saturation, double lightness)
    {
        hue = ((hue % 360.0) + 360.0) % 360.0;
        double c = (1.0 - Math.Abs(2.0 * lightness - 1.0)) * saturation;
        double x = c * (1.0 - Math.Abs((hue / 60.0) % 2.0 - 1.0));
        double m = lightness - c / 2.0;

        double r1 = 0, g1 = 0, b1 = 0;
        if (hue < 60)      { r1 = c; g1 = x; b1 = 0; }
        else if (hue < 120){ r1 = x; g1 = c; b1 = 0; }
        else if (hue < 180){ r1 = 0; g1 = c; b1 = x; }
        else if (hue < 240){ r1 = 0; g1 = x; b1 = c; }
        else if (hue < 300){ r1 = x; g1 = 0; b1 = c; }
        else               { r1 = c; g1 = 0; b1 = x; }

        int r = (int)Math.Round((r1 + m) * 255.0);
        int g = (int)Math.Round((g1 + m) * 255.0);
        int b = (int)Math.Round((b1 + m) * 255.0);

        return new Color(
            Math.Clamp(r, 0, 255),
            Math.Clamp(g, 0, 255),
            Math.Clamp(b, 0, 255));
    }
}