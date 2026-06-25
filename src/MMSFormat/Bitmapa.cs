using System;

namespace MmsFormat
{
    public sealed class Bitmapa
    {
        public int Sirina { get; }
        public int Visina { get; }
        public int BrojKanala { get; }

        public byte[] Pikseli { get; }

        public Bitmapa(int sirina, int visina, int brojKanala)
        {
            if (sirina <= 0 || visina <= 0)
                throw new ArgumentException("Dimenzije slike moraju biti pozitivne");
            if (brojKanala != 1 && brojKanala != 3)
                throw new ArgumentException("Podrzan0 je samo 1 ili 3 kanala");
            if ((long)sirina > MsiKonstante.MaksimalnaDimenzija ||
                (long)visina > MsiKonstante.MaksimalnaDimenzija)
                throw new ArgumentException("Dimenzija prelazi dozvoljeni limit");

            Sirina = sirina;
            Visina = visina;
            BrojKanala = brojKanala;
            Pikseli = new byte[(long)sirina * visina * brojKanala];
        }

        public Bitmapa(int sirina, int visina, int brojKanala, byte[] pikseli)
            : this(sirina, visina, brojKanala)
        {
            if (pikseli == null) throw new ArgumentNullException(nameof(pikseli));
            if (pikseli.Length != Pikseli.Length)
                throw new ArgumentException("Duzina niza piksela != duzini dimenzija");
            Array.Copy(pikseli, Pikseli, pikseli.Length);
        }

        public int Indeks(int x, int y) => (y * Sirina + x) * BrojKanala;

        public Bitmapa Kopija()
        {
            return new Bitmapa(Sirina, Visina, BrojKanala, Pikseli);
        }
        public byte UzmiClamp(int x, int y, int kanal)
        {
            if (x < 0) x = 0; else if (x >= Sirina) x = Sirina - 1;
            if (y < 0) y = 0; else if (y >= Visina) y = Visina - 1;
            return Pikseli[Indeks(x, y) + kanal];
        }
    }
}