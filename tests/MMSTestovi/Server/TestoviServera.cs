using System;
using System.Collections.Generic;
using System.IO;
using Xunit;
using MmsFormat;
using MmsServer;
using MmsServer.Dto;
using System.Threading.Tasks;

namespace MmsTestovi
{
    public sealed class TestoviServera
    {
        [Fact]
        public void Lanac_Primenjuje_ViseFiltera()
        {
            var servis = Servis();
            var koraci = new List<KorakFiltera>
            {
                new() { Filter = "brightness", Parametri = new() { ["jacina"] = 20 } },
                new() { Filter = "grayscale" }
            };
            var (rez, merenja) = servis.PrimeniLanac(Slika(), koraci, "test");
            Assert.Equal(1, rez.BrojKanala);
            Assert.Equal(2, merenja.Count);
        }

        [Fact]
        public void Lanac_Meri_SvakiKorak()
        {
            var servis = Servis();
            var koraci = new List<KorakFiltera>
            {
                new() { Filter = "gaussian_blur", Parametri = new() { ["n"] = 4 } }
            };
            var (_, merenja) = servis.PrimeniLanac(Slika(64, 64), koraci, "test");
            Assert.Single(merenja);
            Assert.Equal("gaussian_blur", merenja[0].Filter);
            Assert.True(merenja[0].TrajanjeMs >= 0);
        }

        [Fact]
        public void Lanac_NepoznatFilter_BacaIzuzetak()
        {
            var servis = Servis();
            var koraci = new List<KorakFiltera> { new() { Filter = "xyz" } };
            Assert.Throws<ArgumentException>(() =>
                servis.PrimeniLanac(Slika(), koraci, "test"));
        }

        [Fact]
        public void Lanac_PrazanLanac_VracaUlaz()
        {
            var servis = Servis();
            var ulaz = Slika(16, 16, 3, 77);
            var (rez, merenja) = servis.PrimeniLanac(ulaz, new List<KorakFiltera>(), "test");
            Assert.Empty(merenja);
            Assert.Equal(ulaz.Pikseli, rez.Pikseli);
        }

        [Fact]
        public void Sesija_SacuvajIVratiID()
        {
            var s = new UpravljacSesija();
            var slika = Slika(8, 8, 3);
            string id = s.Sacuvaj(slika);
            Assert.True(s.Probaj(id, out var vraceno));
            Assert.Same(slika, vraceno);
        }

        [Fact]
        public void Sesija_NepoznatId_BacaIzuzetak()
        {
            var s = new UpravljacSesija();
            Assert.Throws<ArgumentException>(() => s.Uzmi("nepostojeci"));
        }

        [Fact]
        public void Sesija_Azuriraj()
        {
            var s = new UpravljacSesija();
            string id = s.Sacuvaj(Slika(8, 8, 3, 10));
            var nova = Slika(8, 8, 3, 200);
            s.Azuriraj(id, nova);
            Assert.Same(nova, s.Uzmi(id));
        }

        [Theory]
        [InlineData("slika.png", "image/png", true)]
        [InlineData("foto.jpg", "image/jpeg", true)]
        [InlineData("../tajna.png", "image/png", false)]
        [InlineData("virus.exe", "application/exe", false)]
        [InlineData("slika.png", "text/html", false)]
        public void Validator_Slike(string ime, string mime, bool ocekivano)
        {
            bool rez = ValidatorUlaza.DozvoljenaSlika(ime, mime, out _);
            Assert.Equal(ocekivano, rez);
        }

        [Theory]
        [InlineData("slika.msi", true)]
        [InlineData("slika.png", false)]
        [InlineData("..\\izlaz.msi", false)]
        public void Validator_Msi(string ime, bool ocekivano)
        {
            bool rez = ValidatorUlaza.DozvoljenMsi(ime, out _);
            Assert.Equal(ocekivano, rez);
        }

        [Fact]
        public void MostSlike_Konverzija()
        {

            var ulaz = new Bitmapa(4, 4, 3);
            var rnd = new Random(7);
            rnd.NextBytes(ulaz.Pikseli);
            using var sd = Slike.USystemDrawing(ulaz);
            var nazad = Slike.IzSystemDrawing(sd);
            Assert.Equal(ulaz.Pikseli, nazad.Pikseli);
        }
        
        [Fact]
        public void DesetParalelnihKorisnika()
        {
 
            var servis = Servis();
            var sesije = new UpravljacSesija();
            const int brojKlijenata = 10;
 
            var koraci = new List<KorakFiltera>
            {
                new() { Filter = "brightness", Parametri = new() { ["jacina"] = 20 } },
                new() { Filter = "gaussian_blur", Parametri = new() { ["n"] = 4 } },
                new() { Filter = "grayscale" }
            };
 
            var sat = System.Diagnostics.Stopwatch.StartNew();
 
            var zadaci = new Task[brojKlijenata];
            for (int i = 0; i < brojKlijenata; i++)
            {
                int klijent = i;
                zadaci[i] = Task.Run(() =>
                {
 
                    var slika = Slika(256, 256, 3, (byte)(50 + klijent * 10));
                    string id = sesije.Sacuvaj(slika);
 
                    var ulaz = sesije.Uzmi(id);
                    var (rezultat, merenja) = servis.PrimeniLanac(ulaz, koraci, $"klijent{klijent}");
                    sesije.Azuriraj(id, rezultat);
 
                    Assert.Equal(3, merenja.Count);
                    Assert.Equal(1, rezultat.BrojKanala);
                    Assert.True(sesije.Probaj(id, out _));
                });
            }
 
            var greska = Record.Exception(() => Task.WaitAll(zadaci));
            sat.Stop();
 
            Assert.Null(greska);
            Assert.True(sat.ElapsedMilliseconds <= 4250,
                $"10 paralelnih zahteva za {sat.ElapsedMilliseconds} ms");
        }

        private static Bitmapa Slika(int w = 32, int h = 32, int k = 3, byte v = 100)
        {
            var b = new Bitmapa(w, h, k);
            for (int i = 0; i < b.Pikseli.Length; i++) b.Pikseli[i] = v;
            return b;
        }

        private static ServisObrade Servis()
        {
            var log = new Logger(Path.Combine(Path.GetTempPath(), "mms_test_server.log"));
            return new ServisObrade(new RegistarFiltera(), log);
        }
    }
}