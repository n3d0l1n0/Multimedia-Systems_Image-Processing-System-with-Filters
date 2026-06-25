using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace MmsFormat
{
    public class MsiFormatIzuzetak : Exception
    {
        public MsiFormatIzuzetak(string poruka) : base(poruka) { }
        public MsiFormatIzuzetak(string poruka, Exception unutrasnji) : base(poruka, unutrasnji) { }
    }
    public sealed class MsiMetapodaci
    {
        public Dictionary<string, string> Stavke { get; } = new Dictionary<string, string>();

        public void Dodaj(string kljuc, string vrednost) => Stavke[kljuc] = vrednost;

        public byte[] Serijalizuj()
        {
            using var ms = new MemoryStream();
            using var bw = new BinaryWriter(ms);
            bw.Write(Stavke.Count);
            foreach (var par in Stavke)
            {
                var k = Encoding.UTF8.GetBytes(par.Key);
                var v = Encoding.UTF8.GetBytes(par.Value ?? "");
                bw.Write(k.Length); bw.Write(k);
                bw.Write(v.Length); bw.Write(v);
            }
            return ms.ToArray();
        }

        public static MsiMetapodaci Deserijalizuj(byte[] podaci)
        {
            var meta = new MsiMetapodaci();
            if (podaci == null || podaci.Length == 0) return meta;
            try
            {
                using var ms = new MemoryStream(podaci);
                using var br = new BinaryReader(ms);
                int broj = br.ReadInt32();
                if (broj < 0 || broj > 10000)
                    throw new MsiFormatIzuzetak("Neispravan broj metapodataka.");
                for (int i = 0; i < broj; i++)
                {
                    int lk = br.ReadInt32();
                    if (lk < 0 || lk > podaci.Length) throw new MsiFormatIzuzetak("Los kljuc");
                    string k = Encoding.UTF8.GetString(br.ReadBytes(lk));
                    int lv = br.ReadInt32();
                    if (lv < 0 || lv > podaci.Length) throw new MsiFormatIzuzetak("Losa vrednost");
                    string v = Encoding.UTF8.GetString(br.ReadBytes(lv));
                    meta.Stavke[k] = v;
                }
            }
            catch (EndOfStreamException e)
            {
                throw new MsiFormatIzuzetak("Metapodaci su korumpirani", e);
            }
            return meta;
        }
    }
}