using System;

namespace MmsFormat.Filteri
{

    internal struct TackaOfseta
    {
        public int X;
        public int Y;
    }

    public sealed class SphereFilter : IFilter
    {
        public string Ime => "sphere";

        public Bitmapa Primeni(Bitmapa ulaz, ParametriFiltera parametri)
        {
            int nWidth = ulaz.Sirina;
            int nHeight = ulaz.Visina;
            int brojKanala = ulaz.BrojKanala;

            int midX = nWidth / 2;
            int midY = nHeight / 2;

            var pt = new TackaOfseta[nWidth, nHeight];

            for (int y = 0; y < nHeight; y++)
            {
                for (int x = 0; x < nWidth; x++)
                {
                    int trueX = x - midX;
                    int trueY = y - midY;
                    double theta = Math.Atan2(trueY, trueX);
                    double radius = Math.Sqrt(trueX * trueX + trueY * trueY);
                    double newRadius = radius * radius / Math.Max(midX, midY);

                    double newX = midX + (newRadius * Math.Cos(theta));
                    if (newX > 0 && newX < nWidth)
                        pt[x, y].X = (int)newX;
                    else
                        pt[x, y].X = 0;

                    double newY = midY + (newRadius * Math.Sin(theta));
                    if (newY > 0 && newY < nHeight && newX > 0 && newX < nWidth)
                        pt[x, y].Y = (int)newY;
                    else
                        pt[x, y].X = pt[x, y].Y = 0;
                }
            }

            return PrimeniOfset(ulaz, pt, nWidth, nHeight, brojKanala);
        }

        private static Bitmapa PrimeniOfset(Bitmapa ulaz, TackaOfseta[,] pt, int nWidth, int nHeight, int brojKanala)
        {
            var izlaz = new Bitmapa(nWidth, nHeight, brojKanala);
            for (int y = 0; y < nHeight; y++)
            {
                for (int x = 0; x < nWidth; x++)
                {
                    int izvorX = pt[x, y].X;
                    int izvorY = pt[x, y].Y;
                    if (izvorX < 0) izvorX = 0; else if (izvorX >= nWidth) izvorX = nWidth - 1;
                    if (izvorY < 0) izvorY = 0; else if (izvorY >= nHeight) izvorY = nHeight - 1;

                    int izvorIdx = ulaz.Indeks(izvorX, izvorY);
                    int ciljIdx = izlaz.Indeks(x, y);
                    for (int c = 0; c < brojKanala; c++)
                        izlaz.Pikseli[ciljIdx + c] = ulaz.Pikseli[izvorIdx + c];
                }
            }
            return izlaz;
        }
    }

    public sealed class PixelateFilter : IFilter
    {
        public string Ime => "pixelate";

        public Bitmapa Primeni(Bitmapa ulaz, ParametriFiltera parametri)
        {
            int nWidth = ulaz.Sirina;
            int nHeight = ulaz.Visina;
            int brojKanala = ulaz.BrojKanala;

            int pixel = (int)Math.Round(parametri.Uzmi("pixel", 8));
            if (pixel < 2) pixel = 2;
            if (pixel > Math.Max(nWidth, nHeight)) pixel = Math.Max(nWidth, nHeight);

            bool bGrid = parametri.Uzmi("bGrid", 0) >= 0.5;

            var pt = new TackaOfseta[nWidth, nHeight];

            for (int y = 0; y < nHeight; y++)
            {
                for (int x = 0; x < nWidth; x++)
                {
                    int newX = pixel - x % pixel;
                    if (bGrid && newX == pixel)
                        pt[x, y].X = -x;
                    else if (x + newX > 0 && x + newX < nWidth)
                        pt[x, y].X = newX;
                    else
                        pt[x, y].X = 0;

                    int newY = pixel - y % pixel;
                    if (bGrid && newY == pixel)
                        pt[x, y].Y = -y;
                    else if (y + newY > 0 && y + newY < nHeight)
                        pt[x, y].Y = newY;
                    else
                        pt[x, y].Y = 0;
                }
            }

            return PrimeniOfset(ulaz, pt, nWidth, nHeight, brojKanala, bGrid);
        }

        private static Bitmapa PrimeniOfset(Bitmapa ulaz, TackaOfseta[,] pt, int nWidth, int nHeight, int brojKanala, bool bGrid)
        {
            var izlaz = new Bitmapa(nWidth, nHeight, brojKanala);
            for (int y = 0; y < nHeight; y++)
            {
                for (int x = 0; x < nWidth; x++)
                {
                    int ciljIdx = izlaz.Indeks(x, y);

                    if (bGrid && (pt[x, y].X == -x || pt[x, y].Y == -y))
                    {
                        for (int c = 0; c < brojKanala; c++)
                            izlaz.Pikseli[ciljIdx + c] = 0;
                        continue;
                    }

                    int izvorX = x + pt[x, y].X;
                    int izvorY = y + pt[x, y].Y;
                    if (izvorX < 0) izvorX = 0; else if (izvorX >= nWidth) izvorX = nWidth - 1;
                    if (izvorY < 0) izvorY = 0; else if (izvorY >= nHeight) izvorY = nHeight - 1;      

                    int izvorIdx = ulaz.Indeks(izvorX, izvorY);
                    for (int c = 0; c < brojKanala; c++)
                        izlaz.Pikseli[ciljIdx + c] = ulaz.Pikseli[izvorIdx + c];
                }
            }
            return izlaz;
        }
    }
}