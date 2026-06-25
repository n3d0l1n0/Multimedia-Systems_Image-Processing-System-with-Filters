using System.Collections.Generic;

namespace MmsServer.Dto
{
    public sealed class KorakFiltera
    {
        public string Filter { get; set; } = "";
        public Dictionary<string, double> Parametri { get; set; } = new();
    }

    public sealed class ZahtevObrade
    {
        public string Korisnik { get; set; } = "anoniman";
        public string? IdSesije { get; set; }
        public string? PikseliBase64 { get; set; }
        public int Sirina { get; set; }
        public int Visina { get; set; }
        public int Kanali { get; set; } = 3;
        public List<KorakFiltera> Filteri { get; set; } = new();
    }

    public sealed class OdgovorObrade
    {
        public bool Uspeh { get; set; }
        public string? Greska { get; set; }
        public string IdSesije { get; set; } = "";
        public int Sirina { get; set; }
        public int Visina { get; set; }
        public int Kanali { get; set; }
        public string PikseliBase64 { get; set; } = "";
        public long UkupnoMs { get; set; }
        public List<MerenjeFiltera> Merenja { get; set; } = new();
    }

    public sealed class MerenjeFiltera
    {
        public string Filter { get; set; } = "";
        public long TrajanjeMs { get; set; }
    }

    public sealed class OdgovorUploada
    {
        public bool Uspeh { get; set; }
        public string? Greska { get; set; }
        public string IdSesije { get; set; } = "";
        public int Sirina { get; set; }
        public int Visina { get; set; }
        public int Kanali { get; set; }
        public string PikseliBase64 { get; set; } = "";
    }
}