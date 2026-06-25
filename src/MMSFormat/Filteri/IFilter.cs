using System.Collections.Generic;

namespace MmsFormat
{

    public sealed class ParametriFiltera
    {
        private readonly Dictionary<string, double> _vrednosti;

        public ParametriFiltera(Dictionary<string, double>? vrednosti = null)
        {
            _vrednosti = vrednosti ?? new Dictionary<string, double>();
        }

        public double Uzmi(string kljuc, double podrazumevano)
            => _vrednosti.TryGetValue(kljuc, out double v) ? v : podrazumevano;

        public void Postavi(string kljuc, double vrednost) => _vrednosti[kljuc] = vrednost;
    }

    public interface IFilter
    {
        string Ime { get; }
        Bitmapa Primeni(Bitmapa ulaz, ParametriFiltera parametri);
    }
}