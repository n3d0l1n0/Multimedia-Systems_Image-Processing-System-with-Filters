using System;
using System.Collections.Generic;
using System.IO;

namespace MmsFormat
{    public sealed class ShannonFano : IKoder
    {
        private sealed class Cvor
        {
            public byte Simbol;
            public long Frekvencija;
        }

        public byte[] Kompresuj(byte[] sirovi, int sirina, int visina, int kanali)
        {
            if (sirovi == null) throw new ArgumentNullException(nameof(sirovi));
            if (sirovi.Length == 0) return BitanZapis(new Dictionary<byte, long>(), sirovi);

            var frekvencije = new long[256];
            foreach (byte b in sirovi) frekvencije[b]++;

            var mapa = new Dictionary<byte, long>();
            for (int i = 0; i < 256; i++)
                if (frekvencije[i] > 0) mapa[(byte)i] = frekvencije[i];

            return BitanZapis(mapa, sirovi);
        }

        private byte[] BitanZapis(Dictionary<byte, long> frekvencije, byte[] sirovi)
        {
            var kodovi = NapraviKodove(frekvencije);

            using var ms = new MemoryStream();
            using var bw = new BinaryWriter(ms);
            bw.Write(frekvencije.Count);
            foreach (var par in frekvencije)
            {
                bw.Write(par.Key);
                bw.Write(par.Value);
            }

            var upis = new BitUpisivac();
            long brojBitova = 0;
            if (kodovi.Count == 1)
            {
                foreach (byte b in sirovi) { upis.UpisiBit(0); brojBitova++; }
            }
            else
            {
                foreach (byte b in sirovi)
                {
                    string kod = kodovi[b];
                    upis.UpisiKod(kod);
                    brojBitova += kod.Length;
                }
            }
            byte[] bitPodaci = upis.Zavrsi();
            bw.Write(brojBitova);
            bw.Write(bitPodaci.Length);
            bw.Write(bitPodaci);
            return ms.ToArray();
        }

        public byte[] Dekompresuj(byte[] kompresovani, int sirina, int visina, int kanali)
        {
            using var ms = new MemoryStream(kompresovani);
            using var br = new BinaryReader(ms);
            int brojSimbola = br.ReadInt32();
            var frekvencije = new Dictionary<byte, long>(brojSimbola);
            for (int i = 0; i < brojSimbola; i++)
            {
                byte sim = br.ReadByte();
                long fr = br.ReadInt64();
                frekvencije[sim] = fr;
            }
            long brojBitova = br.ReadInt64();
            int duzinaBita = br.ReadInt32();
            byte[] bitPodaci = br.ReadBytes(duzinaBita);

            long ukupnoSimbola = 0;
            foreach (var f in frekvencije.Values) ukupnoSimbola += f;
            var rezultat = new byte[ukupnoSimbola];

            if (frekvencije.Count == 0) return rezultat;
            if (frekvencije.Count == 1)
            {
                byte jedini = 0;
                foreach (var k in frekvencije.Keys) jedini = k;
                for (long i = 0; i < ukupnoSimbola; i++) rezultat[i] = jedini;
                return rezultat;
            }

            var kodovi = NapraviKodove(frekvencije);
            var obrnuta = new Dictionary<string, byte>(kodovi.Count);
            foreach (var par in kodovi) obrnuta[par.Value] = par.Key;

            var citac = new BitCitac(bitPodaci);
            var tekuci = new System.Text.StringBuilder();
            long upisano = 0;
            long procitanoBita = 0;
            while (upisano < ukupnoSimbola && procitanoBita < brojBitova)
            {
                int bit = citac.CitajBit();
                if (bit < 0) break;
                procitanoBita++;
                tekuci.Append(bit == 1 ? '1' : '0');
                if (obrnuta.TryGetValue(tekuci.ToString(), out byte sim))
                {
                    rezultat[upisano++] = sim;
                    tekuci.Clear();
                }
            }
            return rezultat;
        }
        private static Dictionary<byte, string> NapraviKodove(Dictionary<byte, long> frekvencije)
        {
            var kodovi = new Dictionary<byte, string>();
            if (frekvencije.Count == 0) return kodovi;
            if (frekvencije.Count == 1)
            {
                foreach (var k in frekvencije.Keys) kodovi[k] = "0";
                return kodovi;
            }

            var lista = new List<Cvor>();
            foreach (var par in frekvencije)
                lista.Add(new Cvor { Simbol = par.Key, Frekvencija = par.Value });

            lista.Sort((a, b) =>
            {
                int c = b.Frekvencija.CompareTo(a.Frekvencija);
                return c != 0 ? c : a.Simbol.CompareTo(b.Simbol);
            });

            var prefiks = new Dictionary<byte, string>();
            foreach (var c in lista) prefiks[c.Simbol] = "";
            Podeli(lista, 0, lista.Count - 1, prefiks);

            foreach (var par in prefiks) kodovi[par.Key] = par.Value;
            return kodovi;
        }

        private static void Podeli(List<Cvor> lista, int levo, int desno,
                                   Dictionary<byte, string> prefiks)
        {
            if (levo >= desno) return;

            long ukupno = 0;
            for (int i = levo; i <= desno; i++) ukupno += lista[i].Frekvencija;

            long akumulirano = 0;
            int podela = levo;
            long najboljaRazlika = long.MaxValue;
            for (int i = levo; i < desno; i++)
            {
                akumulirano += lista[i].Frekvencija;
                long razlika = Math.Abs((2 * akumulirano) - ukupno);
                if (razlika < najboljaRazlika)
                {
                    najboljaRazlika = razlika;
                    podela = i;
                }
            }

            for (int i = levo; i <= podela; i++) prefiks[lista[i].Simbol] += "0";
            for (int i = podela + 1; i <= desno; i++) prefiks[lista[i].Simbol] += "1";

            Podeli(lista, levo, podela, prefiks);
            Podeli(lista, podela + 1, desno, prefiks);
        }
    }
}