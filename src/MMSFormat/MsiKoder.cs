using System;
using System.IO;

namespace MmsFormat
{

    public static class MsiKoder
    {
        private static IKoder? Napravi(TipKompresije tip)
        {
            switch (tip)
            {
                case TipKompresije.ShannonFano: return new ShannonFano();
                case TipKompresije.DownsamplingMpeg1: return new Downsampling420MPEG1();
                case TipKompresije.Bez: return null;
                default:
                    throw new MsiFormatIzuzetak($"Kompresija {tip} nije podrzana za ovaj indeks");
            }
        }

        public static byte[] Kodiraj(Bitmapa slika, TipKompresije kompresija, MsiMetapodaci? meta = null)
        {
            if (slika == null) throw new ArgumentNullException(nameof(slika));
            meta ??= new MsiMetapodaci();

            ProstorBoja prostor;
            Bitmapa zaUpis;
            if (slika.BrojKanala == 1)
            {
                prostor = ProstorBoja.Linear;
                zaUpis = slika;
            }
            else
            {
                prostor = ProstorBoja.YCbCr;
                zaUpis = KonverzijaBoja.RGBuYCbCr(slika);
            }

            byte[] pikselPodaci = zaUpis.Pikseli;
            var kodek = Napravi(kompresija);
            if (kodek != null)
                pikselPodaci = kodek.Kompresuj(zaUpis.Pikseli, zaUpis.Sirina, zaUpis.Visina, zaUpis.BrojKanala);
            byte[] metaPodaci = meta.Serijalizuj();

            using var ms = new MemoryStream();
            using var bw = new BinaryWriter(ms);

            bw.Write(MsiKonstante.Magija);
            bw.Write(MsiKonstante.Verzija);
            bw.Write(MsiKonstante.DuzinaZaglavlja);
            bw.Write((uint)slika.Sirina);
            bw.Write((uint)slika.Visina);
            bw.Write((byte)slika.BrojKanala);
            bw.Write((byte)prostor);
            bw.Write((byte)kompresija);
            bw.Write((byte)0);
            bw.Write((uint)metaPodaci.Length);
            bw.Write((uint)pikselPodaci.Length);
            bw.Write(metaPodaci);
            bw.Write(pikselPodaci);

            byte[] bezCrc = ms.ToArray();
            uint crc = CRC32.Izracunaj(bezCrc, 0, bezCrc.Length);

            byte[] konacni = new byte[bezCrc.Length + 4];
            Array.Copy(bezCrc, konacni, bezCrc.Length);
            konacni[bezCrc.Length] = (byte)(crc & 0xFF);
            konacni[bezCrc.Length + 1] = (byte)((crc >> 8) & 0xFF);
            konacni[bezCrc.Length + 2] = (byte)((crc >> 16) & 0xFF);
            konacni[bezCrc.Length + 3] = (byte)((crc >> 24) & 0xFF);
            return konacni;
        }

        public static Bitmapa Dekodiraj(byte[] fajl)
        {
            if (fajl == null) throw new ArgumentNullException(nameof(fajl));
            if (fajl.LongLength > MsiKonstante.MaksimalnaVelicinaFajla)
                throw new MsiFormatIzuzetak("Fajl prevazilazi dozvoljenu velicinu");
            if (fajl.Length < MsiKonstante.DuzinaZaglavlja + 4)
                throw new MsiFormatIzuzetak("Fajl je prekratak da bi bio validan");

            for (int i = 0; i < MsiKonstante.DuzinaMagije; i++)
                if (fajl[i] != MsiKonstante.Magija[i])
                    throw new MsiFormatIzuzetak("Pogresan magicni broj");

            uint sacuvanCrc = BitConverter.ToUInt32(fajl, fajl.Length - 4);
            uint izracunat = CRC32.Izracunaj(fajl, 0, fajl.Length - 4);
            if (sacuvanCrc != izracunat)
                throw new MsiFormatIzuzetak("CRC32 se ne poklapa, fajl je korumpiran.");

            using var ms = new MemoryStream(fajl);
            using var br = new BinaryReader(ms);
            br.ReadBytes(4);
            ushort verzija = br.ReadUInt16();
            if (verzija != MsiKonstante.Verzija)
                throw new MsiFormatIzuzetak("Nepodrzana verzija formata");
            ushort duzinaZag = br.ReadUInt16();
            uint sirina = br.ReadUInt32();
            uint visina = br.ReadUInt32();
            byte kanali = br.ReadByte();
            byte prostor = br.ReadByte();
            byte kompresija = br.ReadByte();
            br.ReadByte();
            uint metaLen = br.ReadUInt32();
            uint pikselLen = br.ReadUInt32();

            if (kanali != 1 && kanali != 3)
                throw new MsiFormatIzuzetak("Nepodrzan broj kanala");
            if (sirina == 0 || visina == 0 ||
                sirina > MsiKonstante.MaksimalnaDimenzija ||
                visina > MsiKonstante.MaksimalnaDimenzija)
                throw new MsiFormatIzuzetak("Neispravne dimenzije u zaglavlju");

            long ocekivanaMin = (long)MsiKonstante.OffsetMeta + metaLen + pikselLen + 4;
            if (ocekivanaMin > fajl.Length)
                throw new MsiFormatIzuzetak("Deklarisane duzine prevazilaze velicinu fajla");

            byte[] metaPodaci = br.ReadBytes((int)metaLen);
            _ = MsiMetapodaci.Deserijalizuj(metaPodaci);
            byte[] pikselPodaci = br.ReadBytes((int)pikselLen);

            var tipKompr = (TipKompresije)kompresija;
            var kodek = Napravi(tipKompr);
            byte[] sirovi = kodek == null
                ? pikselPodaci
                : kodek.Dekompresuj(pikselPodaci, (int)sirina, (int)visina, kanali);

            long ocekivano = (long)sirina * visina * kanali;
            if (sirovi.LongLength != ocekivano)
                throw new MsiFormatIzuzetak($"Dekompresovani podaci ({sirovi.LongLength}) ne odgovaraju dimenzijama ({ocekivano}).");

            var bmp = new Bitmapa((int)sirina, (int)visina, kanali, sirovi);

            if (kanali == 3 && prostor == (byte)ProstorBoja.YCbCr)
                bmp = KonverzijaBoja.YCbCrURGB(bmp);

            return bmp;
        }
    }
}