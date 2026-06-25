using System;

namespace MmsFormat
{
    public static class CRC32
    {
        private static readonly uint[] Tabela = NapraviTabelu();

        private static uint[] NapraviTabelu()
        {
            const uint polinom = 0xEDB88320u;
            var tabela = new uint[256];
            for (uint i = 0; i < 256; i++)
            {
                uint c = i;
                for (int j = 0; j < 8; j++)
                    c = (c & 1) != 0 ? (polinom ^ (c >> 1)) : (c >> 1);
                tabela[i] = c;
            }
            return tabela;
        }

        public static uint Izracunaj(byte[] podaci, int pocetak, int duzina)
        {
            if (podaci == null) throw new ArgumentNullException(nameof(podaci));
            if (pocetak < 0 || duzina < 0 || pocetak + duzina > podaci.Length)
                throw new ArgumentOutOfRangeException(nameof(duzina));

            uint crc = 0xFFFFFFFFu;
            for (int i = pocetak; i < pocetak + duzina; i++)
                crc = Tabela[(crc ^ podaci[i]) & 0xFF] ^ (crc >> 8);
            return crc ^ 0xFFFFFFFFu;
        }

        public static uint Izracunaj(byte[] podaci) => Izracunaj(podaci, 0, podaci.Length);
    }
}