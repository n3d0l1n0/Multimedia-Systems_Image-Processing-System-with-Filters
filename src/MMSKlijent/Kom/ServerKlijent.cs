using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;

namespace MmsKlijent
{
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

    public sealed class ServerKlijent
    {
        private readonly HttpClient _http;
        private readonly JsonSerializerOptions _opcije = new(JsonSerializerDefaults.Web);

        public ServerKlijent(string baznaAdresa = "http://localhost:5050")
        {
            _http = new HttpClient { BaseAddress = new Uri(baznaAdresa) };
            _http.Timeout = TimeSpan.FromSeconds(30);
        }

        public async Task<List<string>> UzmiFiltere()
        {
            try
            {
                var lista = await _http.GetFromJsonAsync<List<string>>("api/filteri", _opcije);
                return lista ?? new List<string>();
            }
            catch { return new List<string>(); }
        }

        public async Task<OdgovorUploada> UploadSlike(string putanja, string korisnik)
        {
            try
            {
                using var sadrzaj = new MultipartFormDataContent();
                var bajtovi = await System.IO.File.ReadAllBytesAsync(putanja);
                var fajlSadrzaj = new ByteArrayContent(bajtovi);
                fajlSadrzaj.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(PogodiMime(putanja));
                sadrzaj.Add(fajlSadrzaj, "fajl", System.IO.Path.GetFileName(putanja));
                sadrzaj.Add(new StringContent(korisnik), "korisnik");

                var odg = await _http.PostAsync("api/upload", sadrzaj);
                return await CitajIli<OdgovorUploada>(odg, r => r.Greska = Opis(odg));
            }
            catch (Exception e)
            {
                return new OdgovorUploada { Uspeh = false, Greska = OpisIzuzetka(e) };
            }
        }

        public async Task<OdgovorUploada> UvozMsi(string putanja, string korisnik)
        {
            try
            {
                using var sadrzaj = new MultipartFormDataContent();
                var bajtovi = await System.IO.File.ReadAllBytesAsync(putanja);
                sadrzaj.Add(new ByteArrayContent(bajtovi), "fajl", System.IO.Path.GetFileName(putanja));
                sadrzaj.Add(new StringContent(korisnik), "korisnik");

                var odg = await _http.PostAsync("api/msi/uvoz", sadrzaj);
                return await CitajIli<OdgovorUploada>(odg, r => r.Greska = Opis(odg));
            }
            catch (Exception e)
            {
                return new OdgovorUploada { Uspeh = false, Greska = OpisIzuzetka(e) };
            }
        }

        private static string PogodiMime(string putanja)
        {
            string ext = System.IO.Path.GetExtension(putanja).ToLowerInvariant();
            return ext switch
            {
                ".png" => "image/png",
                ".jpg" or ".jpeg" => "image/jpeg",
                ".bmp" => "image/bmp",
                ".gif" => "image/gif",
                _ => "application/octet-stream"
            };
        }

        public async Task<OdgovorObrade> Obradi(object zahtev)
        {
            try
            {
                var odg = await _http.PostAsJsonAsync("api/obrada", zahtev, _opcije);
                return await CitajIli<OdgovorObrade>(odg, r => r.Greska = Opis(odg));
            }
            catch (Exception e)
            {
                return new OdgovorObrade { Uspeh = false, Greska = OpisIzuzetka(e) };
            }
        }

        public async Task<byte[]?> IzvozMsi(object zahtev)
        {
            var odg = await _http.PostAsJsonAsync("api/msi/izvoz", zahtev, _opcije);
            if (!odg.IsSuccessStatusCode) return null;
            return await odg.Content.ReadAsByteArrayAsync();
        }

        private async Task<T> CitajIli<T>(HttpResponseMessage odg, Action<T> postaviGresku) where T : new()
        {
            try
            {
                var rez = await odg.Content.ReadFromJsonAsync<T>(_opcije);
                if (rez != null) return rez;
            }
            catch
            {
            }
            var prazno = new T();
            postaviGresku(prazno);
            return prazno;
        }

        private static string Opis(HttpResponseMessage odg)
            => $"Server je vratio {(int)odg.StatusCode} {odg.StatusCode}.";

        private static string OpisIzuzetka(Exception e)
            => e is HttpRequestException or TaskCanceledException
                ? "Server nije dostupan na http://localhost:5050."
                : "Greska u komunikaciji sa serverom: " + e.Message;
    }
}