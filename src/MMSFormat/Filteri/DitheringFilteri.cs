using System;

namespace MmsFormat.Filteri
{

    public sealed class BurkesFilter : IFilter
    {
        public string Ime => "burkes";

        public Bitmapa Primeni(Bitmapa ulaz, ParametriFiltera parametri)
        {
            int nivoa = (int)Math.Round(parametri.Uzmi("nivoa", 2));
            if (nivoa < 2) nivoa = 2;
            if (nivoa > 256) nivoa = 256;

            int w = ulaz.Sirina, h = ulaz.Visina, k = ulaz.BrojKanala;

            var radni = new double[w * h * k];
            var ulP = ulaz.Pikseli;
            for (int i = 0; i < radni.Length; i++) radni[i] = ulP[i];

            double korak = 255.0 / (nivoa - 1);

            for (int y = 0; y < h; y++)
            {
                bool imaDole = y + 1 < h;
                int redOvaj = y * w;
                int redDole = (y + 1) * w;
                for (int x = 0; x < w; x++)
                {
                    for (int c = 0; c < k; c++)
                    {
                        int idx = (redOvaj + x) * k + c;
                        double stara = radni[idx];
                        double nova = Math.Round(stara / korak) * korak;
                        if (nova < 0) nova = 0; if (nova > 255) nova = 255;
                        radni[idx] = nova;

                        double e = (stara - nova) / 32.0;
                        if (e == 0) continue;

                        if (x + 1 < w) radni[(redOvaj + x + 1) * k + c] += e * 8;
                        if (x + 2 < w) radni[(redOvaj + x + 2) * k + c] += e * 4;

                        if (imaDole)
                        {
                            if (x - 2 >= 0) radni[(redDole + x - 2) * k + c] += e * 2;
                            if (x - 1 >= 0) radni[(redDole + x - 1) * k + c] += e * 4;
                            radni[(redDole + x) * k + c] += e * 8;
                            if (x + 1 < w) radni[(redDole + x + 1) * k + c] += e * 4;
                            if (x + 2 < w) radni[(redDole + x + 2) * k + c] += e * 2;
                        }
                    }
                }
            }

            var izlaz = new Bitmapa(w, h, k);
            var izP = izlaz.Pikseli;
            for (int i = 0; i < radni.Length; i++)
            {
                double v = radni[i];
                izP[i] = (byte)(v < 0 ? 0 : (v > 255 ? 255 : Math.Round(v)));
            }
            return izlaz;
        }
    }

    public sealed class KuwaharaFilter : IFilter
    {
        public string Ime => "kuwahara";

        public Bitmapa Primeni(Bitmapa ulaz, ParametriFiltera parametri)
        {
            int radius = (int)Math.Round(parametri.Uzmi("radius", 3));
            if (radius < 1) radius = 1;
            if (radius > 10) radius = 10;

            int w = ulaz.Sirina, h = ulaz.Visina, k = ulaz.BrojKanala;
            var izlaz = new Bitmapa(w, h, k);
            var pikseli = ulaz.Pikseli;

            var lum = new double[w * h];
            System.Threading.Tasks.Parallel.For(0, h, yy =>
            {
                for (int xx = 0; xx < w; xx++)
                {
                    int idx = (yy * w + xx) * k;
                    double s = 0;
                    for (int c = 0; c < k; c++) s += pikseli[idx + c];
                    lum[yy * w + xx] = s / k;
                }
            });

            int W = w + 1;
            int povrsina = W * (h + 1);
            var integralLum = new double[povrsina];
            var integralLum2 = new double[povrsina];
            var integralKanal = new double[k][];
            for (int c = 0; c < k; c++) integralKanal[c] = new double[povrsina];

            for (int y = 0; y < h; y++)
            {
                int gore = y * W;
                int ovde = (y + 1) * W;
                for (int x = 0; x < w; x++)
                {
                    double l = lum[y * w + x];
                    int a = ovde + (x + 1);
                    integralLum[a] = l + integralLum[gore + (x + 1)] + integralLum[ovde + x] - integralLum[gore + x];
                    integralLum2[a] = l * l + integralLum2[gore + (x + 1)] + integralLum2[ovde + x] - integralLum2[gore + x];
                    int pidx = (y * w + x) * k;
                    for (int c = 0; c < k; c++)
                    {
                        var ik = integralKanal[c];
                        ik[a] = pikseli[pidx + c] + ik[gore + (x + 1)] + ik[ovde + x] - ik[gore + x];
                    }
                }
            }

            System.Threading.Tasks.Parallel.For(0, h, y =>
            {
                var najboljiProsek = new double[k];
                for (int x = 0; x < w; x++)
                {
                    double najmanjaVar = double.MaxValue;

                    for (int qi = 0; qi < 4; qi++)
                    {
                        int qx0, qy0, qx1, qy1;
                        switch (qi)
                        {
                            case 0: qx0 = -radius; qy0 = -radius; qx1 = 0; qy1 = 0; break;
                            case 1: qx0 = 0; qy0 = -radius; qx1 = radius; qy1 = 0; break;
                            case 2: qx0 = -radius; qy0 = 0; qx1 = 0; qy1 = radius; break;
                            default: qx0 = 0; qy0 = 0; qx1 = radius; qy1 = radius; break;
                        }

                        int x0 = x + qx0; if (x0 < 0) x0 = 0;
                        int x1 = x + qx1; if (x1 >= w) x1 = w - 1;
                        int y0 = y + qy0; if (y0 < 0) y0 = 0;
                        int y1 = y + qy1; if (y1 >= h) y1 = h - 1;

                        int broj = (x1 - x0 + 1) * (y1 - y0 + 1);

                        int A = y0 * W + x0;
                        int B = y0 * W + (x1 + 1);
                        int C = (y1 + 1) * W + x0;
                        int D = (y1 + 1) * W + (x1 + 1);

                        double sumaLum = integralLum[D] - integralLum[B] - integralLum[C] + integralLum[A];
                        double sumaLum2 = integralLum2[D] - integralLum2[B] - integralLum2[C] + integralLum2[A];

                        double srLum = sumaLum / broj;
                        double varijansa = (sumaLum2 / broj) - (srLum * srLum);
                        if (varijansa < najmanjaVar)
                        {
                            najmanjaVar = varijansa;
                            for (int c = 0; c < k; c++)
                            {
                                var ik = integralKanal[c];
                                double suma = ik[D] - ik[B] - ik[C] + ik[A];
                                najboljiProsek[c] = suma / broj;
                            }
                        }
                    }

                    int ciljIdx = (y * w + x) * k;
                    for (int c = 0; c < k; c++)
                    {
                        double v = najboljiProsek[c];
                        izlaz.Pikseli[ciljIdx + c] =
                            (byte)(v < 0 ? 0 : (v > 255 ? 255 : Math.Round(v)));
                    }
                }
            });
            return izlaz;
        }
    }
}