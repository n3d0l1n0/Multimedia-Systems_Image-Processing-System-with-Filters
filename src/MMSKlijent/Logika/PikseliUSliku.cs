using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace MmsKlijent
{
    public static class PikseliUSliku
    {
        public static Bitmap Napravi(byte[] pikseli, int sirina, int visina, int kanali)
        {
            var bmp = new Bitmap(sirina, visina, PixelFormat.Format24bppRgb);
            var rect = new Rectangle(0, 0, sirina, visina);
            var data = bmp.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
            try
            {
                int stride = data.Stride;
                var red = new byte[stride];
                for (int y = 0; y < visina; y++)
                {
                    for (int x = 0; x < sirina; x++)
                    {
                        int dst = x * 3;
                        if (kanali == 1)
                        {
                            byte g = pikseli[y * sirina + x];
                            red[dst] = g; red[dst + 1] = g; red[dst + 2] = g;
                        }
                        else
                        {
                            int src = (y * sirina + x) * 3;
                            red[dst] = pikseli[src + 2];     
                            red[dst + 1] = pikseli[src + 1];
                            red[dst + 2] = pikseli[src];     
                        }
                    }
                    Marshal.Copy(red, 0, data.Scan0 + y * stride, stride);
                }
            }
            finally { bmp.UnlockBits(data); }
            return bmp;
        }
    }
}