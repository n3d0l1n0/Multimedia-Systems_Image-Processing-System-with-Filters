using System;
using System.Collections.Generic;
using Xunit;
using MmsFormat;
using MmsFormat.Filteri;

namespace MmsTestovi
{

    public sealed class TestoviFiltera
    {
        [Fact]
        public void Grayscale_PretvaraU1Kanal()
        {
            var f = new GrayscaleFilter();
            var rez = f.Primeni(Slika(20, 20, 3), Par());
            Assert.Equal(1, rez.BrojKanala);
            Assert.Equal(20, rez.Sirina);
            Assert.Equal(20, rez.Visina);
        }

        [Fact]
        public void Brightness_PovecavaVrednosti()
        {
            var f = new BrightnessFilter();
            var ulaz = Slika(8, 8, 3, 100);
            var rez = f.Primeni(ulaz, Par(("jacina", 50)));
            Assert.Equal(150, rez.Pikseli[0]);
        }

        [Fact]
        public void GaussianBlur_UniformnaSlikaOstajeIsta()
        {

            var f = new GaussianBlurFilter();
            var rez = f.Primeni(Slika(16, 16, 1, 120), Par(("n", 4)));
            for (int i = 0; i < rez.Pikseli.Length; i++)
                Assert.InRange(rez.Pikseli[i], 119, 121);
        }

        [Fact]
        public void EdgeDetect_UniformnaSlikaDajeCrno()
        {

            var f = new EdgeDetectDifferenceFilter();
            var rez = f.Primeni(Slika(16, 16, 1, 130), Par());

            int idx = rez.Indeks(8, 8);
            Assert.Equal(0, rez.Pikseli[idx]);
        }

        [Fact]
        public void Sphere_CuvaDimenzijeIKanale()
        {
            var f = new SphereFilter();
            var rez = f.Primeni(Slika(40, 40, 3), Par());
            Assert.Equal(40, rez.Sirina);
            Assert.Equal(3, rez.BrojKanala);
        }

        [Fact]
        public void Pixelate_Grid_DajeCrneLinije()
        {

            var ulaz = new Bitmapa(8, 8, 1);
            for (int i = 0; i < ulaz.Pikseli.Length; i++) ulaz.Pikseli[i] = 200;
            var f = new PixelateFilter();
            var rez = f.Primeni(ulaz, Par(("pixel", 4), ("bGrid", 1)));

            bool imaCrn = false;
            foreach (var p in rez.Pikseli) if (p == 0) { imaCrn = true; break; }
            Assert.True(imaCrn, "Ocekivane su grid linije (crni pikseli).");
        }

        [Fact]
        public void Burkes_DajeOgranicenBrojNivoa()
        {

            var ulaz = Slika(16, 16, 1, 123);
            var f = new BurkesFilter();
            var rez = f.Primeni(ulaz, Par(("nivoa", 2)));
            foreach (var p in rez.Pikseli)
                Assert.True(p == 0 || p == 255, $"Vrednost {p} nije 0 ili 255.");
        }

        [Fact]
        public void Kuwahara_CuvaDimenzije()
        {
            var f = new KuwaharaFilter();
            var rez = f.Primeni(Slika(30, 30, 3), Par(("radius", 3)));
            Assert.Equal(30, rez.Sirina);
            Assert.Equal(30, rez.Visina);
            Assert.Equal(3, rez.BrojKanala);
        }

        [Fact]
        public void Registar_NepoznatFilter_BacaIzuzetak()
        {
            var r = new RegistarFiltera();
            Assert.Throws<ArgumentException>(() => r.Uzmi("ne_postoji"));
        }

         private static Bitmapa Slika(int w = 32, int h = 32, int k = 3, byte popuna = 100)
        {
            var b = new Bitmapa(w, h, k);
            for (int i = 0; i < b.Pikseli.Length; i++) b.Pikseli[i] = popuna;
            return b;
        }

        private static ParametriFiltera Par(params (string, double)[] p)
        {
            var d = new Dictionary<string, double>();
            foreach (var (k, v) in p) d[k] = v;
            return new ParametriFiltera(d);
        }
    }
}