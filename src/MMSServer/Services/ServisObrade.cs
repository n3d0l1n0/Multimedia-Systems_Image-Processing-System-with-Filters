using System;
using System.Diagnostics;
using MmsFormat;
using MmsServer.Dto;

namespace MmsServer
{    public sealed class ServisObrade
    {
        private readonly RegistarFiltera _registar;
        private readonly Logger _log;

        public ServisObrade(RegistarFiltera registar, Logger log)
        {
            _registar = registar;
            _log = log;
        }

        public (Bitmapa rezultat, System.Collections.Generic.List<MerenjeFiltera> merenja)
        PrimeniLanac(Bitmapa ulaz, System.Collections.Generic.List<KorakFiltera> koraci,string korisnik)
        {
            var merenja = new System.Collections.Generic.List<MerenjeFiltera>();
            Bitmapa tekuca = ulaz;

            foreach (var korak in koraci)
            {
                var filter = _registar.Uzmi(korak.Filter); 
                var parametri = new ParametriFiltera(korak.Parametri);

                var sat = Stopwatch.StartNew();
                tekuca = filter.Primeni(tekuca, parametri);
                sat.Stop();

                merenja.Add(new MerenjeFiltera
                {
                    Filter = korak.Filter,
                    TrajanjeMs = sat.ElapsedMilliseconds
                });
                _log.Info($"Filter primenjen ({tekuca.Sirina}x{tekuca.Visina})",korisnik, korak.Filter, sat.ElapsedMilliseconds, tekuca.Pikseli.Length);
            }
            return (tekuca, merenja);
        }
    }
}