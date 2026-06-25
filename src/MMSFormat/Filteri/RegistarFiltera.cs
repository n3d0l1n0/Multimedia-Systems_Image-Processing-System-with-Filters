using System;
using System.Collections.Generic;
using MmsFormat.Filteri;

namespace MmsFormat
{
    public sealed class RegistarFiltera
    {
        private readonly Dictionary<string, IFilter> _filteri = new Dictionary<string, IFilter>(StringComparer.OrdinalIgnoreCase);

        public RegistarFiltera()
        {
            Registruj(new GrayscaleFilter());
            Registruj(new BrightnessFilter());
            Registruj(new GaussianBlurFilter());
            Registruj(new EdgeDetectDifferenceFilter());
            Registruj(new SphereFilter());
            Registruj(new PixelateFilter());
            Registruj(new BurkesFilter());
            Registruj(new KuwaharaFilter());
        }

        private void Registruj(IFilter filter) => _filteri[filter.Ime] = filter;

        public bool Postoji(string ime) => _filteri.ContainsKey(ime);

        public IFilter Uzmi(string ime)
        {
            if (string.IsNullOrWhiteSpace(ime))
                throw new ArgumentException("Ime filtera ne sme da bude prazno");
            if (!_filteri.TryGetValue(ime, out var f))
                throw new ArgumentException("Nepoznat filter");
            return f;
        }

        public IEnumerable<string> SvaImena => _filteri.Keys;
    }
}