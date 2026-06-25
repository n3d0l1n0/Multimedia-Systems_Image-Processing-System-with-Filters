using System;
using Xunit;
using MmsKlijent;

namespace MmsTestovi
{
    public sealed class TestoviUI
    {
        [Fact]
        public void Undo()
        {
            var ist = new OperacijeIStanje();
            ist.Pocni(St("original"));
            ist.Dodaj(St("filter1"));
            Assert.Equal("filter1", ist.Trenutno!.Opis);
            var nazad = ist.Nazad();
            Assert.Equal("original", nazad!.Opis);
        }

        [Fact]
        public void Redo()
        {
            var ist = new OperacijeIStanje();
            ist.Pocni(St("original"));
            ist.Dodaj(St("filter1"));
            ist.Nazad();
            var napred = ist.Napred();
            Assert.Equal("filter1", napred!.Opis);
        }

        [Fact]
        public void Undo_3puta()
        {
            var ist = new OperacijeIStanje();
            ist.Pocni(St("original"));
            ist.Dodaj(St("f1"));
            ist.Dodaj(St("f2"));
            ist.Dodaj(St("f3"));
            ist.Dodaj(St("f4")); 
            Assert.Equal("f3", ist.Nazad()!.Opis);
            Assert.Equal("f2", ist.Nazad()!.Opis);
            Assert.Equal("f1", ist.Nazad()!.Opis);
            Assert.False(ist.MozeNazad);
        }

        [Fact]
        public void UcitavanjeNoveSlike()
        {
            var ist = new OperacijeIStanje();
            ist.Pocni(St("a"));
            ist.Dodaj(St("b"));
            ist.Pocni(St("novo"));
            Assert.False(ist.MozeNazad);
            Assert.False(ist.MozeNapred);
            Assert.Equal("novo", ist.Trenutno!.Opis);
        }

        [Fact]
        public void Katalog_Sadrzi_Sve_Filtere()
        {
            Assert.Equal(8, KatalogFiltera.Svi.Count);
        }

        [Fact]
        public void Katalog_Brightness_ImaParametarJacina()
        {
            var b = KatalogFiltera.Svi.Find(f => f.Ime == "brightness");
            Assert.NotNull(b);
            Assert.Contains(b!.Parametri, p => p.Kljuc == "jacina");
        }

        [Fact]
        public void Pikseli_U_Sliku()
        {
            var p = new byte[2 * 2 * 3];
            using var bmp = PikseliUSliku.Napravi(p, 2, 2, 3);
            Assert.Equal(2, bmp.Width);
            Assert.Equal(2, bmp.Height);
        }

        private static StanjeSlike St(string opis, byte v = 0)
        {
            var p = new byte[12];
            for (int i = 0; i < p.Length; i++) p[i] = v;
            return new StanjeSlike(p, 2, 2, 3, opis);
        }
    }
}
