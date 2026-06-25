using System;

namespace MmsFormat.Filteri
{

    internal static class Konvolucija
    {

        public static Bitmapa Primeni(Bitmapa ulaz, double[,] kernel, double faktor, double pomeraj)
        {
            int kv = kernel.GetLength(0);
            int kh = kernel.GetLength(1);
            int polaV = kv / 2;
            int polaH = kh / 2;
            if (faktor == 0) faktor = 1;

            var izlaz = new Bitmapa(ulaz.Sirina, ulaz.Visina, ulaz.BrojKanala);
            int kanali = ulaz.BrojKanala;

            System.Threading.Tasks.Parallel.For(0, ulaz.Visina, y =>
            {
                for (int x = 0; x < ulaz.Sirina; x++)
                {
                    for (int c = 0; c < kanali; c++)
                    {
                        double suma = 0;
                        for (int kj = 0; kj < kv; kj++)
                        {
                            for (int ki = 0; ki < kh; ki++)
                            {
                                int px = x + ki - polaH;
                                int py = y + kj - polaV;
                                suma += ulaz.UzmiClamp(px, py, c) * kernel[kj, ki];
                            }
                        }
                        double v = (suma / faktor) + pomeraj;
                        if (v < 0) v = 0; if (v > 255) v = 255;
                        izlaz.Pikseli[izlaz.Indeks(x, y) + c] = (byte)Math.Round(v);
                    }
                }
            });
            return izlaz;
        }
    }

    public sealed class GaussianBlurFilter : IFilter
    {
        public string Ime => "gaussian_blur";

        public Bitmapa Primeni(Bitmapa ulaz, ParametriFiltera parametri)
        {
            int n = (int)Math.Round(parametri.Uzmi("n", 4));
            if (n < 0) n = 0;
            if (n > 64) n = 64;

            int prolazi = (int)Math.Round(parametri.Uzmi("prolazi", 1));
            if (prolazi < 1) prolazi = 1;
            if (prolazi > 20) prolazi = 20;

            Bitmapa tekuca = ulaz;
            for (int i = 0; i < prolazi; i++)
                tekuca = JedanProlaz(tekuca, n);
            return tekuca;
        }

        private static Bitmapa JedanProlaz(Bitmapa ulaz, int n)
        {
            int w = ulaz.Sirina, h = ulaz.Visina, k = ulaz.BrojKanala;
            double faktor = n + 12;
            var medju = new double[w * h * k];
            var pikseli = ulaz.Pikseli;

            System.Threading.Tasks.Parallel.For(0, h, y =>
            {
                for (int x = 0; x < w; x++)
                {
                    int xl = x > 0 ? x - 1 : 0;
                    int xr = x < w - 1 ? x + 1 : w - 1;
                    int baza = (y * w + x) * k;
                    int bl = (y * w + xl) * k;
                    int br = (y * w + xr) * k;
                    for (int c = 0; c < k; c++)
                        medju[baza + c] = pikseli[bl + c] + 2.0 * pikseli[baza + c] + pikseli[br + c];
                }
            });

            var izlaz = new Bitmapa(w, h, k);
            double centarDodatak = n - 4;
            System.Threading.Tasks.Parallel.For(0, h, y =>
            {
                int yg = y > 0 ? y - 1 : 0;
                int yd = y < h - 1 ? y + 1 : h - 1;
                for (int x = 0; x < w; x++)
                {
                    int baza = (y * w + x) * k;
                    int bg = (yg * w + x) * k;
                    int bd = (yd * w + x) * k;
                    int origBaza = (y * w + x) * k;
                    for (int c = 0; c < k; c++)
                    {
                        double s = medju[bg + c] + 2.0 * medju[baza + c] + medju[bd + c];
                        s += centarDodatak * pikseli[origBaza + c];
                        double v = s / faktor;
                        if (v < 0) v = 0; if (v > 255) v = 255;
                        izlaz.Pikseli[baza + c] = (byte)Math.Round(v);
                    }
                }
            });
            return izlaz;
        }
    }

    public sealed class EdgeDetectDifferenceFilter : IFilter
    {
        public string Ime => "edge_detect_difference";

        public Bitmapa Primeni(Bitmapa ulaz, ParametriFiltera parametri)
        {
            int threshold = (int)Math.Round(parametri.Uzmi("threshold", 0));
            if (threshold < 0) threshold = 0;
            if (threshold > 255) threshold = 255;

            int w = ulaz.Sirina, h = ulaz.Visina, k = ulaz.BrojKanala;
            var izlaz = new Bitmapa(w, h, k);
            var p = ulaz.Pikseli;

            System.Threading.Tasks.Parallel.For(0, h, y =>
            {
                int yg = y > 0 ? y - 1 : 0;
                int yd = y < h - 1 ? y + 1 : h - 1;
                for (int x = 0; x < w; x++)
                {
                    int xl = x > 0 ? x - 1 : 0;
                    int xr = x < w - 1 ? x + 1 : w - 1;

                    int rg = yg * w, rs = y * w, rd = yd * w;
                    int ciljIdx = (rs + x) * k;
                    for (int c = 0; c < k; c++)
                    {
                        int A = p[(rg + xl) * k + c];
                        int B = p[(rg + x) * k + c];
                        int C = p[(rg + xr) * k + c];
                        int D = p[(rs + xl) * k + c];
                        int F = p[(rs + xr) * k + c];
                        int G = p[(rd + xl) * k + c];
                        int H = p[(rd + x) * k + c];
                        int I = p[(rd + xr) * k + c];

                        int m = Math.Abs(C - G);
                        int t = Math.Abs(I - A); if (t > m) m = t;
                        t = Math.Abs(H - B); if (t > m) m = t;
                        t = Math.Abs(F - D); if (t > m) m = t;

                        if (m < threshold) m = 0;
                        if (m > 255) m = 255;
                        izlaz.Pikseli[ciljIdx + c] = (byte)m;
                    }
                }
            });
            return izlaz;
        }
    }
}