using System;
using System.IO;

namespace MmsFormat
{    public sealed class Downsampling420MPEG1 : IKoder
    {
        public byte[] Kompresuj(byte[] sirovi, int sirina, int visina, int kanali)
        {
            if (kanali == 1)
            {
                using var ms1 = new MemoryStream();
                using var bw1 = new BinaryWriter(ms1);
                bw1.Write(sirina); bw1.Write(visina);
                bw1.Write(sirovi);
                bw1.Write(0); bw1.Write(0);
                return ms1.ToArray();
            }

            int wC = (sirina + 1) / 2;
            int hC = (visina + 1) / 2;

            var y = new byte[sirina * visina];
            var cb = new byte[wC * hC];
            var cr = new byte[wC * hC];

            for (int j = 0; j < visina; j++)
                for (int i = 0; i < sirina; i++)
                    y[j * sirina + i] = sirovi[(j * sirina + i) * 3];

            for (int j = 0; j < hC; j++)
            {
                for (int i = 0; i < wC; i++)
                {
                    int sumCb = 0, sumCr = 0, broj = 0;
                    for (int dj = 0; dj < 2; dj++)
                    {
                        int yy = j * 2 + dj;
                        if (yy >= visina) continue;
                        for (int di = 0; di < 2; di++)
                        {
                            int xx = i * 2 + di;
                            if (xx >= sirina) continue;
                            int idx = (yy * sirina + xx) * 3;
                            sumCb += sirovi[idx + 1];
                            sumCr += sirovi[idx + 2];
                            broj++;
                        }
                    }
                    cb[j * wC + i] = (byte)(sumCb / broj);
                    cr[j * wC + i] = (byte)(sumCr / broj);
                }
            }

            using var ms = new MemoryStream();
            using var bw = new BinaryWriter(ms);
            bw.Write(sirina); bw.Write(visina);
            bw.Write(y);
            bw.Write(wC); bw.Write(hC);
            bw.Write(cb);
            bw.Write(cr);
            return ms.ToArray();
        }

        public byte[] Dekompresuj(byte[] kompresovani, int sirina, int visina, int kanali)
        {
            using var ms = new MemoryStream(kompresovani);
            using var br = new BinaryReader(ms);
            int wY = br.ReadInt32();
            int hY = br.ReadInt32();
            var y = br.ReadBytes(wY * hY);
            int wC = br.ReadInt32();
            int hC = br.ReadInt32();

            if (kanali == 1 || wC == 0 || hC == 0)
                return y;

            var cb = br.ReadBytes(wC * hC);
            var cr = br.ReadBytes(wC * hC);

            var rezultat = new byte[wY * hY * 3];
            for (int j = 0; j < hY; j++)
            {
                for (int i = 0; i < wY; i++)
                {
                    int idx = (j * wY + i) * 3;
                    rezultat[idx] = y[j * wY + i];
                    rezultat[idx + 1] = Uzmi(cb, wC, hC, i, j);
                    rezultat[idx + 2] = Uzmi(cr, wC, hC, i, j);
                }
            }
            return rezultat;
        }
        private static byte Uzmi(byte[] hroma, int wC, int hC, int x, int y)
        {
            double fx = (x - 0.5) / 2.0;
            double fy = (y - 0.5) / 2.0;
            int x0 = (int)Math.Floor(fx);
            int y0 = (int)Math.Floor(fy);
            double tx = fx - x0;
            double ty = fy - y0;

            int x1 = x0 + 1, y1 = y0 + 1;
            x0 = Clamp(x0, 0, wC - 1); x1 = Clamp(x1, 0, wC - 1);
            y0 = Clamp(y0, 0, hC - 1); y1 = Clamp(y1, 0, hC - 1);

            double g00 = hroma[y0 * wC + x0];
            double g10 = hroma[y0 * wC + x1];
            double g01 = hroma[y1 * wC + x0];
            double g11 = hroma[y1 * wC + x1];

            double gornji = g00 + (g10 - g00) * tx;
            double donji = g01 + (g11 - g01) * tx;
            double v = gornji + (donji - gornji) * ty;
            if (v < 0) v = 0; if (v > 255) v = 255;
            return (byte)Math.Round(v);
        }

        private static int Clamp(int v, int lo, int hi)
            => v < lo ? lo : (v > hi ? hi : v);
    }
}