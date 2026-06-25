using System;

namespace MmsFormat.Filteri
{
    public sealed class GrayscaleFilter : IFilter
    {
        public string Ime => "grayscale";

        public Bitmapa Primeni(Bitmapa ulaz, ParametriFiltera parametri)
        {
            if (ulaz.BrojKanala == 1) return ulaz.Kopija();

            var izlaz = new Bitmapa(ulaz.Sirina, ulaz.Visina, 1);
            var u = ulaz.Pikseli;
            var iz = izlaz.Pikseli;
            int p = 0;
            for (int i = 0; i < u.Length; i += 3)
            {
                double siva = 0.299 * u[i] + 0.587 * u[i + 1] + 0.114 * u[i + 2];
                iz[p++] = (byte)Math.Round(siva);
            }
            return izlaz;
        }
    }

    public sealed class BrightnessFilter : IFilter
    {
        public string Ime => "brightness";

        public Bitmapa Primeni(Bitmapa ulaz, ParametriFiltera parametri)
        {
            int pomeraj = (int)Math.Round(parametri.Uzmi("jacina", 40));
            if (pomeraj < -255) pomeraj = -255;
            if (pomeraj > 255) pomeraj = 255;

            var izlaz = ulaz.Kopija();
            var iz = izlaz.Pikseli;
            for (int i = 0; i < iz.Length; i++)
            {
                int v = iz[i] + pomeraj;
                iz[i] = (byte)(v < 0 ? 0 : (v > 255 ? 255 : v));
            }
            return izlaz;
        }
    }
}