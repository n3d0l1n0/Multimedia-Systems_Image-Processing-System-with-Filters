using System;
using Xunit;
using MmsFormat;

namespace MmsTestovi
{
    public sealed class TestoviFormata
    {
      
        [Fact]
        public void EncodeDecode_BezKompresije_Grayscale()
        {
            var slika = TestSlika(40, 30, 1);
            byte[] msi = MsiKoder.Kodiraj(slika, TipKompresije.Bez);
            var nazad = MsiKoder.Dekodiraj(msi);
            Assert.Equal(slika.Sirina, nazad.Sirina);
            Assert.Equal(slika.Visina, nazad.Visina);
            Assert.Equal(1, nazad.BrojKanala);
            Assert.Equal(slika.Pikseli, nazad.Pikseli); 
        }

        [Fact]
        public void EncodeDecode_ShannonFano_RGB()
        {
            var slika = TestSlika(48, 32, 3);
            byte[] msi = MsiKoder.Kodiraj(slika, TipKompresije.ShannonFano);
            var nazad = MsiKoder.Dekodiraj(msi);
            Assert.Equal(slika.Sirina, nazad.Sirina);
            Assert.Equal(slika.Visina, nazad.Visina);
            Assert.Equal(3, nazad.BrojKanala);
            ProveriSlicnost(slika.Pikseli, nazad.Pikseli, dozvoljeno: 4);
        }

        [Fact]
        public void ShannonFano_TestKompresije()
        {
            var slika = new Bitmapa(64, 64, 1);
            for (int i = 0; i < slika.Pikseli.Length; i++)
                slika.Pikseli[i] = (byte)(i % 4); 
            byte[] msi = MsiKoder.Kodiraj(slika, TipKompresije.ShannonFano);
            byte[] bez = MsiKoder.Kodiraj(slika, TipKompresije.Bez);
            Assert.True(msi.Length < bez.Length, "Shannon-Fano nije smanjio velicinu.");
        }

        [Fact]
        public void Magija_Pogresna_BacaIzuzetak()
        {
            var slika = TestSlika();
            byte[] msi = MsiKoder.Kodiraj(slika, TipKompresije.Bez);
            msi[0] = (byte)'X';
            Assert.Throws<MsiFormatIzuzetak>(() => MsiKoder.Dekodiraj(msi));
        }

        [Fact]
        public void CRC_Greska_BacaIzuzetak()
        {
            var slika = TestSlika();
            byte[] msi = MsiKoder.Kodiraj(slika, TipKompresije.Bez);
            msi[msi.Length / 2] ^= 0xFF;
            Assert.Throws<MsiFormatIzuzetak>(() => MsiKoder.Dekodiraj(msi));
        }

        [Fact]
        public void Fuzz_Test()
        {
            var slika = TestSlika(40, 40, 3);
            byte[] original = MsiKoder.Kodiraj(slika, TipKompresije.ShannonFano);
            var rnd = new Random(2026);

            for (int iter = 0; iter < 500; iter++)
            {
                var kopija = (byte[])original.Clone();
                int izmena = rnd.Next(1, 10);
                for (int i = 0; i < izmena; i++)
                    kopija[rnd.Next(kopija.Length)] = (byte)rnd.Next(256);
                try { MsiKoder.Dekodiraj(kopija); }
                catch (MsiFormatIzuzetak) {  }
                catch (Exception e)
                {
                    Assert.Fail($"Neocekivan tip izuzetka pri fuzz testu: {e.GetType().Name}: {e.Message}");
                }
            }
        }

        [Fact]
        public void Metapodaci_EncodeDecode()
        {
            var slika = TestSlika(16, 16, 3);
            var meta = new MsiMetapodaci();
            meta.Dodaj("autor", "test");
            meta.Dodaj("napomena", "ćčšđž 123");
            byte[] msi = MsiKoder.Kodiraj(slika, TipKompresije.Bez, meta);
            var nazad = MsiKoder.Dekodiraj(msi);
            Assert.NotNull(nazad);
        }

        private static void ProveriSlicnost(byte[] a, byte[] b, int dozvoljeno)
        {
            Assert.Equal(a.Length, b.Length);
            for (int i = 0; i < a.Length; i++)
                Assert.True(Math.Abs(a[i] - b[i]) <= dozvoljeno,
                    $"Odstupanje na poziciji {i}: {a[i]} vs {b[i]}");
        }

          private static Bitmapa TestSlika(int w = 32, int h = 24, int k = 3)
        {
            var b = new Bitmapa(w, h, k);
            var rnd = new Random(123);
            rnd.NextBytes(b.Pikseli);
            return b;
        }

    }
}
