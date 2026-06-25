using System.Collections.Generic;

namespace MmsFormat
{
    public sealed class BitUpisivac
    {
        private readonly List<byte> _baferi = new List<byte>();
        private int _trenutni;
        private int _brojBitova;

        public void UpisiBit(int bit)
        {
            _trenutni = (_trenutni << 1) | (bit & 1);
            _brojBitova++;
            if (_brojBitova == 8)
            {
                _baferi.Add((byte)_trenutni);
                _trenutni = 0;
                _brojBitova = 0;
            }
        }

        public void UpisiKod(string kod)
        {
            foreach (char c in kod) UpisiBit(c == '1' ? 1 : 0);
        }
        public byte[] Zavrsi()
        {
            if (_brojBitova > 0)
            {
                _trenutni <<= (8 - _brojBitova);
                _baferi.Add((byte)_trenutni);
                _trenutni = 0;
                _brojBitova = 0;
            }
            return _baferi.ToArray();
        }
    }
    public sealed class BitCitac
    {
        private readonly byte[] _podaci;
        private int _pozicijaBajt;
        private int _pozicijaBit;

        public BitCitac(byte[] podaci)
        {
            _podaci = podaci;
        }

        public bool ImaJos => _pozicijaBajt < _podaci.Length;

        public int CitajBit()
        {
            if (_pozicijaBajt >= _podaci.Length) return -1;
            int bit = (_podaci[_pozicijaBajt] >> (7 - _pozicijaBit)) & 1;
            _pozicijaBit++;
            if (_pozicijaBit == 8)
            {
                _pozicijaBit = 0;
                _pozicijaBajt++;
            }
            return bit;
        }
    }
}