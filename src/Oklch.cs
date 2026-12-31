using System;

namespace GradientWallpaper
{
    internal enum Filter { Original, Vivid, Muted, Sepia, Contrast, Cool, Mono }

    internal struct FilterSettings
    {
        public readonly Filter Kind;
        public readonly int Strength;

        public FilterSettings(Filter kind, int strength)
        {
            Kind = Enum.IsDefined(typeof(Filter), kind) ? kind : Filter.Original;
            Strength = Math.Max(0, Math.Min(100, strength));
        }
    }

    // Blend filter contributions before RGB conversion, even when a new choice
    // interrupts a transition. Only the final FilterSettings are persisted.
    internal sealed class FilterMix
    {
        public readonly double Vivid, Muted, Sepia, Contrast, Cool, Mono;

        public FilterMix(FilterSettings settings)
        {
            double t = settings.Strength * .01;
            switch (settings.Kind)
            {
                case Filter.Vivid: Vivid = t; break;
                case Filter.Muted: Muted = t; break;
                case Filter.Sepia: Sepia = t; break;
                case Filter.Contrast: Contrast = t; break;
                case Filter.Cool: Cool = t; break;
                case Filter.Mono: Mono = t; break;
            }
        }

        public FilterMix(FilterMix from, FilterMix to, double t)
        {
            Vivid = from.Vivid + (to.Vivid - from.Vivid) * t;
            Muted = from.Muted + (to.Muted - from.Muted) * t;
            Sepia = from.Sepia + (to.Sepia - from.Sepia) * t;
            Contrast = from.Contrast + (to.Contrast - from.Contrast) * t;
            Cool = from.Cool + (to.Cool - from.Cool) * t;
            Mono = from.Mono + (to.Mono - from.Mono) * t;
        }
    }

    internal struct Oklch
    {
        public double L, C, H;

        private static double Linear(int channel)
        {
            double x = (channel & 255) / 255.0;
            return x <= .04045 ? x / 12.92 : Math.Pow((x + .055) / 1.055, 2.4);
        }

        public static Oklch FromRgb(int rgb)
        {
            double r = Linear(rgb >> 16), g = Linear(rgb >> 8), b = Linear(rgb);
            double l = Math.Pow(.4122214708*r + .5363325363*g + .0514459929*b, 1.0/3);
            double m = Math.Pow(.2119034982*r + .6806995451*g + .1073969566*b, 1.0/3);
            double s = Math.Pow(.0883024619*r + .2817188376*g + .6299787005*b, 1.0/3);
            double a = 1.9779984951*l - 2.428592205*m + .4505937099*s;
            double y = .0259040371*l + .7827717662*m - .808675766*s;
            return new Oklch {
                L = .2104542553*l + .793617785*m - .0040720468*s,
                C = Math.Sqrt(a*a + y*y),
                H = Math.Atan2(y, a)
            };
        }

        // Keep hue continuous across red before interpolating the four sky layers.
        public double Near(double hue)
        {
            return hue + Math.IEEERemainder(H - hue, 2 * Math.PI);
        }

        // Avoid per-pixel powers and trigonometry in the live frame loop.
        private const int Circle = 16384;
        private static readonly double[] Sine = new double[Circle];
        private static readonly double[] Gamma = new double[65537];

        static Oklch()
        {
            for (int i = 0; i < Circle; i++) Sine[i] = Math.Sin(i * 2 * Math.PI / Circle);
            for (int i = 0; i < Gamma.Length; i++)
            {
                double x = i / 65536.0;
                Gamma[i] = 255 * (x <= .0031308 ? 12.92*x : 1.055*Math.Pow(x, 1/2.4) - .055);
            }
        }

        private static int Encode(double x, double noise)
        {
            if (x <= 0) return 0;
            if (x >= 1) return 255;
            return (int)(Gamma[(int)(x * 65536 + .5)] + noise);
        }

        public int Rgb(FilterMix filter, double noise)
        {
            int angle = (int)(H * (Circle / (2 * Math.PI)) + .5);
            double a = C * Sine[(angle + Circle/4) & (Circle-1)];
            double b = C * Sine[angle & (Circle-1)];
            double falloff = L * (1 - L);
            double light = L + .14 * (1-L) * filter.Vivid + (.62-L) * .18 * filter.Muted
                + (L-.5) * 1.9 * falloff * filter.Contrast;
            double chroma = 1 + .65*filter.Vivid - .64*filter.Muted - filter.Sepia - filter.Mono;
            double tint = 4 * falloff * filter.Sepia;
            a = a * (chroma - .25*filter.Cool) + .025*tint - .023*filter.Cool;
            b = b * (chroma - .35*filter.Cool) + .073*tint - .065*filter.Cool;
            double l = light + .3963377774*a + .2158037573*b;
            double m = light - .1055613458*a - .0638541728*b;
            double s = light - .0894841775*a - 1.291485548*b;
            l *= l*l; m *= m*m; s *= s*s;
            return Encode(4.0767416621*l - 3.3077115913*m + .2309699292*s, noise) << 16 |
                Encode(-1.2684380046*l + 2.6097574011*m - .3413193965*s, noise) << 8 |
                Encode(-.0041960863*l - .7034186147*m + 1.707614701*s, noise);
        }
    }
}
