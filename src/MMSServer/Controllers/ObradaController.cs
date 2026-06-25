using System;
using System.Diagnostics;
using System.IO;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using MmsFormat;
using MmsServer.Dto;

namespace MmsServer.Controllers
{

    [ApiController]
    [Route("api")]
    public sealed class ObradaController : ControllerBase
    {
        private const long MaksUpload = 20L * 1024 * 1024;

        private readonly RegistarFiltera _registar;
        private readonly UpravljacSesija _sesije;
        private readonly ServisObrade _servis;
        private readonly Logger _log;

        public ObradaController(RegistarFiltera registar, UpravljacSesija sesije, ServisObrade servis, Logger log)
        {
            _registar = registar;
            _sesije = sesije;
            _servis = servis;
            _log = log;
        }

        [HttpGet("filteri")]
        public IActionResult Filteri() => Ok(_registar.SvaImena);

        [HttpPost("upload")]
        public IActionResult Upload(IFormFile fajl, [FromForm] string korisnik = "anoniman")
        {
            try
            {
                if (fajl == null || fajl.Length == 0)
                    return BadRequest(new OdgovorUploada { Greska = "Fajl nije poslat" });
                if (fajl.Length > MaksUpload)
                    return BadRequest(new OdgovorUploada { Greska = "Fajl prelazi 20 MB" });
                if (!ValidatorUlaza.DozvoljenaSlika(fajl.FileName, fajl.ContentType, out string razlog))
                    return BadRequest(new OdgovorUploada { Greska = razlog });

                using var tok = fajl.OpenReadStream();
                using var bmp = new System.Drawing.Bitmap(tok);
                var nasa = Slike.IzSystemDrawing(bmp);
                string id = _sesije.Sacuvaj(nasa);

                _log.Info($"Upload '{fajl.FileName}' ({nasa.Sirina}x{nasa.Visina})", korisnik, "-", -1, fajl.Length);

                return Ok(new OdgovorUploada
                {
                    Uspeh = true,
                    IdSesije = id,
                    Sirina = nasa.Sirina,
                    Visina = nasa.Visina,
                    Kanali = nasa.BrojKanala,
                    PikseliBase64 = Convert.ToBase64String(nasa.Pikseli)
                });
            }
            catch (Exception e)
            {
                _log.Greska($"Upload neuspeo: {e.Message}");
                return BadRequest(new OdgovorUploada { Greska = "Neispravan ili ostecen fajl slike." });
            }
        }

        [HttpPost("obrada")]
        public IActionResult Obrada([FromBody] ZahtevObrade zahtev)
        {
            var sat = new Stopwatch();
            try
            {
                if (zahtev == null)
                    return BadRequest(new OdgovorObrade { Greska = "Prazan zahtev." });

                Bitmapa ulaz = UcitajUlaz(zahtev);

                sat.Start();
                var (rezultat, merenja) = _servis.PrimeniLanac(ulaz, zahtev.Filteri, zahtev.Korisnik);
                sat.Stop();

                string id = zahtev.IdSesije ?? _sesije.Sacuvaj(rezultat);
                _sesije.Azuriraj(id, rezultat);

                return Ok(new OdgovorObrade
                {
                    Uspeh = true,
                    IdSesije = id,
                    Sirina = rezultat.Sirina,
                    Visina = rezultat.Visina,
                    Kanali = rezultat.BrojKanala,
                    PikseliBase64 = Convert.ToBase64String(rezultat.Pikseli),
                    UkupnoMs = sat.ElapsedMilliseconds,
                    Merenja = merenja
                });
            }
            catch (ArgumentException e)
            {
                _log.Greska($"Obrada - los ulaz: {e.Message}", zahtev?.Korisnik ?? "-");
                return BadRequest(new OdgovorObrade { Greska = e.Message });
            }
            catch (Exception e)
            {
                _log.Greska($"Obrada neuspela: {e.Message}", zahtev?.Korisnik ?? "-");
                return StatusCode(500, new OdgovorObrade { Greska = "Interna greska pri obradi." });
            }
        }

        [HttpPost("msi/uvoz")]
        public IActionResult MsiUvoz(IFormFile fajl, [FromForm] string korisnik = "anoniman")
        {
            try
            {
                if (fajl == null || fajl.Length == 0)
                    return BadRequest(new OdgovorUploada { Greska = "Fajl nije poslat" });
                if (fajl.Length > MaksUpload)
                    return BadRequest(new OdgovorUploada { Greska = "Fajl prelazi 20 MB" });       
                if (!ValidatorUlaza.DozvoljenMsi(fajl.FileName, out string razlog))
                    return BadRequest(new OdgovorUploada { Greska = razlog });

                using var ms = new MemoryStream();
                fajl.CopyTo(ms);
                var bmp = MsiKoder.Dekodiraj(ms.ToArray());
                string id = _sesije.Sacuvaj(bmp);
                _log.Info($"MSI uvoz '{fajl.FileName}'", korisnik, "-", -1, fajl.Length);

                return Ok(new OdgovorUploada
                {
                    Uspeh = true,
                    IdSesije = id,
                    Sirina = bmp.Sirina,
                    Visina = bmp.Visina,
                    Kanali = bmp.BrojKanala,
                    PikseliBase64 = Convert.ToBase64String(bmp.Pikseli)
                });
            }
            catch (MsiFormatIzuzetak e)
            {
                _log.Greska($"MSI uvoz - nevalidan fajl: {e.Message}");
                return BadRequest(new OdgovorUploada { Greska = $"Neispravan .msi fajl: {e.Message}" });
            }
            catch (Exception e)
            {
                _log.Greska($"MSI uvoz neuspeo: {e.Message}");
                return BadRequest(new OdgovorUploada { Greska = "Neuspesno citanje .msi fajla" });
            }
        }

        [HttpPost("msi/izvoz")]
        public IActionResult MsiIzvoz([FromBody] ZahtevMsiIzvoz zahtev)
        {
            try
            {
                if (zahtev == null || string.IsNullOrEmpty(zahtev.PikseliBase64))
                    return BadRequest(new { greska = "Nedostaju pikseli" });

                byte[] pikseli = Convert.FromBase64String(zahtev.PikseliBase64);
                var bmp = new Bitmapa(zahtev.Sirina, zahtev.Visina, zahtev.Kanali, pikseli);

                var tip = (TipKompresije)zahtev.Kompresija;
                var meta = new MsiMetapodaci();
                meta.Dodaj("autor", zahtev.Korisnik ?? "anoniman");
                meta.Dodaj("kreirano", DateTime.Now.ToString("o"));

                byte[] msi = MsiKoder.Kodiraj(bmp, tip, meta);
                _log.Info($"MSI izvoz (kompresija={tip})", zahtev.Korisnik ?? "-", "-", -1, msi.Length);
                return File(msi, "application/octet-stream", "slika.msi");
            }
            catch (Exception e)
            {
                _log.Greska($"MSI izvoz neuspeo: {e.Message}");
                return BadRequest(new { greska = "Neuspesno kodiranje u .msi" });
            }
        }

        private Bitmapa UcitajUlaz(ZahtevObrade zahtev)
        {
            if (!string.IsNullOrEmpty(zahtev.IdSesije))
                return _sesije.Uzmi(zahtev.IdSesije);

            if (string.IsNullOrEmpty(zahtev.PikseliBase64))
                throw new ArgumentException("Nije zadata ni slika ni ID sesije");

            byte[] pikseli = Convert.FromBase64String(zahtev.PikseliBase64);
            return new Bitmapa(zahtev.Sirina, zahtev.Visina, zahtev.Kanali, pikseli);
        }
    }

    public sealed class ZahtevMsiIzvoz
    {
        public string Korisnik { get; set; } = "anoniman";
        public string PikseliBase64 { get; set; } = "";
        public int Sirina { get; set; }
        public int Visina { get; set; }
        public int Kanali { get; set; } = 3;

        public int Kompresija { get; set; } = 1;
    }
}