using System.Collections.Generic;

namespace MmsKlijent
{
    public sealed class StanjeSlike
    {
        public byte[] Pikseli { get; }
        public int Sirina { get; }
        public int Visina { get; }
        public int Kanali { get; }
        public string Opis { get; }

        public StanjeSlike(byte[] pikseli, int sirina, int visina, int kanali, string opis)
        {
            Pikseli = pikseli;
            Sirina = sirina;
            Visina = visina;
            Kanali = kanali;
            Opis = opis;
        }
    }

    public sealed class OperacijeIStanje
    {
        private const int MaksKoraka = 3;
        private readonly LinkedList<StanjeSlike> _nazad = new();
        private readonly Stack<StanjeSlike> _napred = new();
        private StanjeSlike? _trenutno;

        public StanjeSlike? Trenutno => _trenutno;
        public bool MozeNazad => _nazad.Count > 0;
        public bool MozeNapred => _napred.Count > 0;

        public void Pocni(StanjeSlike stanje)
        {
            _trenutno = stanje;
            _nazad.Clear();
            _napred.Clear();
        }

        public void Dodaj(StanjeSlike novo)
        {
            if (_trenutno != null)
            {
                _nazad.AddLast(_trenutno);
                while (_nazad.Count > MaksKoraka) _nazad.RemoveFirst();
            }
            _trenutno = novo;
            _napred.Clear();
        }

        public StanjeSlike? Nazad()
        {
            if (_nazad.Count == 0 || _trenutno == null) return _trenutno;
            _napred.Push(_trenutno);
            _trenutno = _nazad.Last!.Value;
            _nazad.RemoveLast();
            return _trenutno;
        }

        public StanjeSlike? Napred()
        {
            if (_napred.Count == 0) return _trenutno;
            if (_trenutno != null)
            {
                _nazad.AddLast(_trenutno);
                while (_nazad.Count > MaksKoraka) _nazad.RemoveFirst();
            }
            _trenutno = _napred.Pop();
            return _trenutno;
        }
    }
}