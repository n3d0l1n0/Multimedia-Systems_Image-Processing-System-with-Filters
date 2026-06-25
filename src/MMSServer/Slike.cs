using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using MmsFormat;

namespace MmsServer
{
    public static class Slike
    {
        public static Bitmapa IzSystemDrawing(Bitmap bmp)
        {
            int w = bmp.Width, h = bmp.Height;
            var nasa = new Bitmapa(w, h, 3);

            var rect = new Rectangle(0, 0, w, h);
            var data = bmp.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
            try
            {
                int stride = data.Stride;
                var red = new byte[stride];
                for (int y = 0; y < h; y++)
                {
                    Marshal.Copy(data.Scan0 + y * stride, red, 0, stride);
                    for (int x = 0; x < w; x++)
                    {
                        int src = x * 3;
                        int dst = nasa.Indeks(x, y);
                        nasa.Pikseli[dst] = red[src + 2];
                        nasa.Pikseli[dst + 1] = red[src + 1];
                        nasa.Pikseli[dst + 2] = red[src];
                    }
                }
            }
            finally
            {
                bmp.UnlockBits(data);
            }
            return nasa;
        }

        public static Bitmap USystemDrawing(Bitmapa nasa)
        {
            int w = nasa.Sirina, h = nasa.Visina;
            var bmp = new Bitmap(w, h, PixelFormat.Format24bppRgb);
            var rect = new Rectangle(0, 0, w, h);
            var data = bmp.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
            try
            {
                int stride = data.Stride;
                var red = new byte[stride];
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        int dst = x * 3;
                        if (nasa.BrojKanala == 1)
                        {
                            byte g = nasa.Pikseli[nasa.Indeks(x, y)];
                            red[dst] = g; red[dst + 1] = g; red[dst + 2] = g;
                        }
                        else
                        {
                            int src = nasa.Indeks(x, y);
                            red[dst] = nasa.Pikseli[src + 2];
                            red[dst + 1] = nasa.Pikseli[src + 1];
                            red[dst + 2] = nasa.Pikseli[src];
                        }
                    }
                    Marshal.Copy(red, 0, data.Scan0 + y * stride, stride);
                }
            }
            finally
            {
                bmp.UnlockBits(data);
            }
            return bmp;
        }
    }
}