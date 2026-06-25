using System;
using System.Collections.Concurrent;
using MmsFormat;

namespace MmsServer
{
    public sealed class UpravljacSesija
    {
        private readonly ConcurrentDictionary<string, Bitmapa> _sesije = new ConcurrentDictionary<string, Bitmapa>();

        public string Sacuvaj(Bitmapa slika)
        {
            string id = Guid.NewGuid().ToString("N");
            _sesije[id] = slika;
            return id;
        }

        public void Azuriraj(string id, Bitmapa slika) => _sesije[id] = slika;

        public bool Probaj(string id, out Bitmapa slika)
        {
            if (string.IsNullOrEmpty(id)) { slika = null; return false; }
            return _sesije.TryGetValue(id, out slika);
        }

        public Bitmapa Uzmi(string id)
        {
            if (!Probaj(id, out var slika))
                throw new ArgumentException($"Nepoznata sesija: '{id}'.");
            return slika;
        }

        public bool Obrisi(string id) => _sesije.TryRemove(id, out _);
    }
}