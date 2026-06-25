using System;

namespace MmsFormat
{
    public static class KonverzijaBoja
    {
        private static byte Odseci(double v)
        {
            if (v < 0) return 0;
            if (v > 255) return 255;
            return (byte)Math.Round(v);
        }

        public static Bitmapa RGBuYCbCr(Bitmapa rgb)
        {
            if (rgb.BrojKanala != 3)
                throw new ArgumentException("Ocekivana RGB slika sa 3 kanala");

            var izlaz = new Bitmapa(rgb.Sirina, rgb.Visina, 3);
            var ulP = rgb.Pikseli;
            var izP = izlaz.Pikseli;
            for (int i = 0; i < ulP.Length; i += 3)
            {
                double r = ulP[i], g = ulP[i + 1], b = ulP[i + 2];
                double y = 0.299 * r + 0.587 * g + 0.114 * b;
                double cb = 128.0 - 0.168736 * r - 0.331264 * g + 0.5 * b;
                double cr = 128.0 + 0.5 * r - 0.418688 * g - 0.081312 * b;
                izP[i] = Odseci(y);
                izP[i + 1] = Odseci(cb);
                izP[i + 2] = Odseci(cr);
            }
            return izlaz;
        }
        public static Bitmapa YCbCrURGB(Bitmapa ycc)
        {
            if (ycc.BrojKanala != 3)
                throw new ArgumentException("Ocekivana YCbCr slika sa 3 kanala");

            var izlaz = new Bitmapa(ycc.Sirina, ycc.Visina, 3);
            var ulP = ycc.Pikseli;
            var izP = izlaz.Pikseli;
            for (int i = 0; i < ulP.Length; i += 3)
            {
                double y = ulP[i], cb = ulP[i + 1] - 128.0, cr = ulP[i + 2] - 128.0;
                double r = y + 1.402 * cr;
                double g = y - 0.344136 * cb - 0.714136 * cr;
                double b = y + 1.772 * cb;
                izP[i] = Odseci(r);
                izP[i + 1] = Odseci(g);
                izP[i + 2] = Odseci(b);
            }
            return izlaz;
        }
    }
}