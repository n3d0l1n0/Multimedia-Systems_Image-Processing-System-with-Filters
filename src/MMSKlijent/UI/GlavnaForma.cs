using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MmsKlijent
{
    public sealed class GlavnaForma : Form
    {
        private static readonly Color RozePozadina = Color.FromArgb(255, 245, 248);
        private static readonly Color RozeAkcenat = Color.FromArgb(244, 143, 177);
        private static readonly Color RozeTamno = Color.FromArgb(216, 96, 145);
        private static readonly Color Belo = Color.White;
        private static readonly Color Tekst = Color.FromArgb(74, 44, 58);

        private readonly ServerKlijent _klijent = new();
        private readonly KlijentLogger _log = new(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logovi", "klijent.log"));
        private readonly OperacijeIStanje _istorija = new();

        private PrikazSlike _panelOriginal = null!;
        private PrikazSlike _panelRezultat = null!;
        private ComboBox _comboFilter = null!;
        private FlowLayoutPanel _panelParametri = null!;
        private ListBox _listaLanca = null!;
        private Label _statusna = null!;
        private Button _dugmeUndo = null!, _dugmeRedo = null!;
        private TextBox _poljeKorisnik = null!;

        private string _korisnik = "korisnik";
        private string? _idSesije;
        private StanjeSlike? _original; 

        private readonly List<(string filter, Dictionary<string, double> par)> _lanac = new();

        public GlavnaForma()
        {
            Text = "Klijent za obradu slika";
            Width = 1280;
            Height = 820;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = RozePozadina;
            Font = new Font("Segoe UI", 9.5f);
            ForeColor = Tekst;

            NapraviUI();
            Load += async (s, e) => await UcitajFiltere();
        }

        private void NapraviUI()
        {
            var traka = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 92,
                BackColor = Belo,
                Padding = new Padding(12, 10, 12, 10),
                WrapContents = true
            };

            traka.Controls.Add(NapraviAsyncDugme("Otvori sliku", OtvoriSliku));
            traka.Controls.Add(NapraviAsyncDugme("Otvori .msi", OtvoriMsi));
            traka.Controls.Add(NapraviAsyncDugme("Izvoz .msi", IzvozMsi));
            traka.Controls.Add(NapraviDugme("Izvoz PNG/JPEG/BMP/GIF", IzvozStandard));

            _dugmeUndo = NapraviDugme("Undo", Undo);
            _dugmeRedo = NapraviDugme("Redo", Redo);
            traka.Controls.Add(_dugmeUndo);
            traka.Controls.Add(_dugmeRedo);

            var lblKor = new Label { Text = "Korisnik:", AutoSize = true, Padding = new Padding(12, 12, 4, 0) };
            traka.Controls.Add(lblKor);
            _poljeKorisnik = new TextBox { Width = 120, Text = _korisnik, Margin = new Padding(0, 8, 0, 0) };
            _poljeKorisnik.TextChanged += (s, e) => _korisnik = string.IsNullOrWhiteSpace(_poljeKorisnik.Text) ? "korisnik" : _poljeKorisnik.Text.Trim();
            traka.Controls.Add(_poljeKorisnik);

            Controls.Add(traka);

            var desni = new Panel { Dock = DockStyle.Right, Width = 320, BackColor = Belo, Padding = new Padding(12) };

            var lblFilter = new Label { Text = "Filter:", AutoSize = true, Top = 8, Left = 12 };
            desni.Controls.Add(lblFilter);

            _comboFilter = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Left = 12, Top = 30, Width = 290
            };
            _comboFilter.SelectedIndexChanged += (s, e) => OsveziParametre();
            desni.Controls.Add(_comboFilter);

            _panelParametri = new FlowLayoutPanel
            {
                Left = 12, Top = 64, Width = 290, Height = 160,
                FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true
            };
            desni.Controls.Add(_panelParametri);

            var dugmePrimeni = NapraviAsyncDugme("Primeni filter", PrimeniJedan);
            dugmePrimeni.Left = 12; dugmePrimeni.Top = 232; dugmePrimeni.Width = 290;
            desni.Controls.Add(dugmePrimeni);

            var dugmeDodaj = NapraviDugme("Dodaj u lanac", DodajULanac);
            dugmeDodaj.Left = 12; dugmeDodaj.Top = 272; dugmeDodaj.Width = 290;
            desni.Controls.Add(dugmeDodaj);

            var lblLanac = new Label { Text = "Lanac filtera:", AutoSize = true, Left = 12, Top = 312 };
            desni.Controls.Add(lblLanac);

            _listaLanca = new ListBox { Left = 12, Top = 334, Width = 290, Height = 150 };
            desni.Controls.Add(_listaLanca);

            var dugmePokreni = NapraviAsyncDugme("Primeni lanac", PrimeniLanac);
            dugmePokreni.Left = 12; dugmePokreni.Top = 492; dugmePokreni.Width = 142;
            desni.Controls.Add(dugmePokreni);

            var dugmeOcisti = NapraviDugme("Ocisti lanac", () => { _lanac.Clear(); _listaLanca.Items.Clear(); });
            dugmeOcisti.Left = 160; dugmeOcisti.Top = 492; dugmeOcisti.Width = 142;
            desni.Controls.Add(dugmeOcisti);

            Controls.Add(desni);

            var centar = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, BackColor = RozePozadina,
                Padding = new Padding(8)
            };
            centar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            centar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            centar.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
            centar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            centar.Controls.Add(NapraviNaslov("Original"), 0, 0);
            centar.Controls.Add(NapraviNaslov("Rezultat (preview)"), 1, 0);

            _panelOriginal = new PrikazSlike { Dock = DockStyle.Fill, BorderStyle = BorderStyle.FixedSingle };
            _panelRezultat = new PrikazSlike { Dock = DockStyle.Fill, BorderStyle = BorderStyle.FixedSingle };
            centar.Controls.Add(_panelOriginal, 0, 1);
            centar.Controls.Add(_panelRezultat, 1, 1);

            Controls.Add(centar);
            centar.BringToFront();

            _statusna = new Label
            {
                Dock = DockStyle.Bottom, Height = 26, BackColor = RozeAkcenat, ForeColor = Belo,
                TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(10, 0, 0, 0),
                Text = "Spremno. Otvorite sliku da pocnete."
            };
            Controls.Add(_statusna);

            AzurirajUndoRedo();
        }

        private Label NapraviNaslov(string tekst) => new()
        {
            Text = tekst, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = RozeTamno, Font = new Font("Segoe UI Semibold", 10f)
        };

        private Button NapraviDugme(string tekst, Action akcija)
        {
            var b = StilizovanoDugme(tekst);
            b.Click += (s, e) => { try { akcija(); } catch (Exception ex) { Greska(ex.Message); } };
            return b;
        }
        private Button NapraviAsyncDugme(string tekst, Func<Task> akcija)
        {
            var b = StilizovanoDugme(tekst);
            b.Click += async (s, e) =>
            {
                b.Enabled = false;
                try { await akcija(); }
                catch (Exception ex) { Greska(ex.Message); }
                finally { b.Enabled = true; }
            };
            return b;
        }

        private Button StilizovanoDugme(string tekst)
        {
            var b = new Button
            {
                Text = tekst, AutoSize = true, Height = 34, Margin = new Padding(4),
                BackColor = RozeAkcenat, ForeColor = Belo, FlatStyle = FlatStyle.Flat,
                Padding = new Padding(8, 4, 8, 4)
            };
            b.FlatAppearance.BorderColor = RozeTamno;
            b.FlatAppearance.MouseOverBackColor = RozeTamno;
            return b;
        }

        private OpisFiltera TrenutniOpis() =>
            KatalogFiltera.Svi.FirstOrDefault(f => f.Naziv == (string)_comboFilter.SelectedItem)
            ?? KatalogFiltera.Svi[0];

        private async Task UcitajFiltere()
        {
            var serverske = await _klijent.UzmiFiltere();
            _comboFilter.Items.Clear();
            foreach (var f in KatalogFiltera.Svi)
                _comboFilter.Items.Add(f.Naziv);
            if (_comboFilter.Items.Count > 0) _comboFilter.SelectedIndex = 0;
            Status(serverske.Count > 0
                ? "Povezano na server. Spremno."
                : "Server nedostupan - pokrenite MmsServer pa probajte ponovo.");
        }

        private readonly Dictionary<string, NumericUpDown> _kontroleParam = new();

        private void OsveziParametre()
        {
            _panelParametri.Controls.Clear();
            _kontroleParam.Clear();
            var opis = TrenutniOpis();
            foreach (var p in opis.Parametri)
            {
                var lbl = new Label { Text = p.Naziv, AutoSize = true, Margin = new Padding(0, 6, 0, 0) };
                var num = new NumericUpDown
                {
                    Minimum = (decimal)p.Min, Maximum = (decimal)p.Max,
                    DecimalPlaces = p.Max <= 1.5 ? 2 : (p.Min < 0 || p.Max > 50 ? 0 : 1),
                    Increment = p.Max <= 1.5 ? 0.05m : 1m,
                    Value = (decimal)p.Podrazumevano, Width = 120
                };
                _kontroleParam[p.Kljuc] = num;
                _panelParametri.Controls.Add(lbl);
                _panelParametri.Controls.Add(num);
            }
            if (opis.Parametri.Count == 0)
                _panelParametri.Controls.Add(new Label { Text = "(bez parametara)", AutoSize = true });
        }

        private Dictionary<string, double> TrenutniParametri()
        {
            var d = new Dictionary<string, double>();
            foreach (var kv in _kontroleParam) d[kv.Key] = (double)kv.Value.Value;
            return d;
        }

        private async Task OtvoriSliku()
        {
            using var of = new OpenFileDialog
            { Filter = "Slike|*.png;*.jpg;*.jpeg;*.bmp;*.gif" };
            if (of.ShowDialog() != DialogResult.OK) return;

            Status("Ucitavanje slike...");
            var odg = await _klijent.UploadSlike(of.FileName, _korisnik);
            if (!odg.Uspeh) { Greska(odg.Greska ?? "Neuspesno ucitavanje."); return; }

            _idSesije = odg.IdSesije;
            var stanje = new StanjeSlike(Convert.FromBase64String(odg.PikseliBase64), odg.Sirina, odg.Visina, odg.Kanali, "Original");
            _original = stanje;
            _istorija.Pocni(stanje);
            PrikaziStanje(stanje, prikaziKaoOriginal: true);
            _log.Info($"Ucitana slika {odg.Sirina}x{odg.Visina}", _korisnik);
            Status($"Ucitano: {odg.Sirina}x{odg.Visina}, {odg.Kanali} kanal(a).");
            AzurirajUndoRedo();
        }

        private async Task OtvoriMsi()
        {
            using var of = new OpenFileDialog { Filter = "MSI slika|*.msi" };
            if (of.ShowDialog() != DialogResult.OK) return;

            Status("Uvoz .msi...");
            var odg = await _klijent.UvozMsi(of.FileName, _korisnik);
            if (!odg.Uspeh) { Greska(odg.Greska ?? "Neispravan .msi fajl."); return; }

            _idSesije = odg.IdSesije;
            var stanje = new StanjeSlike(Convert.FromBase64String(odg.PikseliBase64),
                odg.Sirina, odg.Visina, odg.Kanali, "Original (.msi)");
            _original = stanje;
            _istorija.Pocni(stanje);
            PrikaziStanje(stanje, prikaziKaoOriginal: true);
            _log.Info($"Uvezen .msi {odg.Sirina}x{odg.Visina}", _korisnik);
            Status($"Uvezeno iz .msi: {odg.Sirina}x{odg.Visina}.");
            AzurirajUndoRedo();
        }

        private async Task PrimeniJedan()
        {
            if (!ImaSliku()) return;
            var osnova = _istorija.Trenutno;
            if (osnova == null) { Status("Nema slike"); return; }
            var opis = TrenutniOpis();
            var zahtev = new
            {
                korisnik = _korisnik,
                pikseliBase64 = Convert.ToBase64String(osnova.Pikseli),
                sirina = osnova.Sirina,
                visina = osnova.Visina,
                kanali = osnova.Kanali,
                filteri = new[] { new { filter = opis.Ime, parametri = TrenutniParametri() } }
            };
            await PosaljiObradu(zahtev, opis.Naziv);
        }

        private void DodajULanac()
        {
            var opis = TrenutniOpis();
            var par = TrenutniParametri();
            _lanac.Add((opis.Ime, par));
            string opisPar = par.Count > 0
                ? " [" + string.Join(", ", par.Select(p => $"{p.Key}={p.Value:0.##}")) + "]"
                : "";
            _listaLanca.Items.Add(opis.Naziv + opisPar);
        }

        private async Task PrimeniLanac()
        {
            if (!ImaSliku()) return;
            if (_lanac.Count == 0) { Status("Lanac je prazan"); return; }
            var osnova = _istorija.Trenutno;
            if (osnova == null) { Status("Nema slike"); return; }
            var zahtev = new
            {
                korisnik = _korisnik,
                pikseliBase64 = Convert.ToBase64String(osnova.Pikseli),
                sirina = osnova.Sirina,
                visina = osnova.Visina,
                kanali = osnova.Kanali,
                filteri = _lanac.Select(k => new { filter = k.filter, parametri = k.par }).ToArray()
            };
            await PosaljiObradu(zahtev, $"lanac ({_lanac.Count})");
        }

        private async Task PosaljiObradu(object zahtev, string opisOperacije)
        {
            Status($"Obrada: {opisOperacije}...");
            var sat = System.Diagnostics.Stopwatch.StartNew();
            var odg = await _klijent.Obradi(zahtev);
            sat.Stop();
            if (!odg.Uspeh) { Greska(odg.Greska ?? "Obrada neuspela."); return; }

            _idSesije = odg.IdSesije;
            var stanje = new StanjeSlike(Convert.FromBase64String(odg.PikseliBase64), odg.Sirina, odg.Visina, odg.Kanali, opisOperacije);
            _istorija.Dodaj(stanje);
            PrikaziStanje(stanje, prikaziKaoOriginal: false);
            _log.Info($"Obrada '{opisOperacije}' za {odg.UkupnoMs} ms (server)", _korisnik, opisOperacije, odg.UkupnoMs);
            string detalji = string.Join(", ", odg.Merenja.Select(m => $"{m.Filter}:{m.TrajanjeMs}ms"));
            Status($"Gotovo za {odg.UkupnoMs} ms (server). {detalji}");
            AzurirajUndoRedo();
        }

        private void Undo()
        {
            var s = _istorija.Nazad();
            if (s != null) { PrikaziStanje(s, prikaziKaoOriginal: false); Status($"Undo -> {s.Opis}"); }
            AzurirajUndoRedo();
        }

        private void Redo()
        {
            var s = _istorija.Napred();
            if (s != null) { PrikaziStanje(s, prikaziKaoOriginal: false); Status($"Redo -> {s.Opis}"); }
            AzurirajUndoRedo();
        }

        private void AzurirajUndoRedo()
        {
            _dugmeUndo.Enabled = _istorija.MozeNazad;
            _dugmeRedo.Enabled = _istorija.MozeNapred;
        }

        private async Task IzvozMsi()
        {
            var s = _istorija.Trenutno;
            if (s == null) { Status("Nema slike za izvoz."); return; }

            using var sf = new SaveFileDialog { Filter = "MSI slika|*.msi", FileName = "slika.msi" };
            if (sf.ShowDialog() != DialogResult.OK) return;

            var zahtev = new
            {
                korisnik = _korisnik,
                pikseliBase64 = Convert.ToBase64String(s.Pikseli),
                sirina = s.Sirina, visina = s.Visina, kanali = s.Kanali,
                kompresija = 1
            };
            Status("Izvoz u .msi...");
            var bajtovi = await _klijent.IzvozMsi(zahtev);
            if (bajtovi == null) { Greska("Server nije uspeo da kodira .msi."); return; }
            await File.WriteAllBytesAsync(sf.FileName, bajtovi);
            _log.Info($"Izvezeno u .msi ({bajtovi.Length} B)", _korisnik);
            Status($"Sacuvano: {Path.GetFileName(sf.FileName)} ({bajtovi.Length} B).");
        }

        private void IzvozStandard()
        {
            var s = _istorija.Trenutno;
            if (s == null) { Status("Nema slike za izvoz."); return; }

            using var sf = new SaveFileDialog
            { Filter = "PNG|*.png|JPEG|*.jpg|BMP|*.bmp|GIF|*.gif", FileName = "slika.png" };
            if (sf.ShowDialog() != DialogResult.OK) return;

            using var bmp = PikseliUSliku.Napravi(s.Pikseli, s.Sirina, s.Visina, s.Kanali);
            ImageFormat fmt = Path.GetExtension(sf.FileName).ToLower() switch
            {
                ".jpg" or ".jpeg" => ImageFormat.Jpeg,
                ".bmp" => ImageFormat.Bmp,
                ".gif" => ImageFormat.Gif,
                _ => ImageFormat.Png
            };
            bmp.Save(sf.FileName, fmt);
            _log.Info($"Izvezeno u {fmt}", _korisnik);
            Status($"Sacuvano: {Path.GetFileName(sf.FileName)}.");
        }

        private void PrikaziStanje(StanjeSlike s, bool prikaziKaoOriginal)
        {
            var slika = PikseliUSliku.Napravi(s.Pikseli, s.Sirina, s.Visina, s.Kanali);
            _panelRezultat.PostaviSliku(slika);
            if (prikaziKaoOriginal && _original != null)
            {
                var orig = PikseliUSliku.Napravi(_original.Pikseli, _original.Sirina, _original.Visina, _original.Kanali);
                _panelOriginal.PostaviSliku(orig);
            }
            else if (_original != null && _panelOriginal != null)
            {
            }
        }

        private bool ImaSliku()
        {
            if (_istorija.Trenutno == null) { Status("Prvo otvorite sliku."); return false; }
            return true;
        }

        private void Status(string poruka) => _statusna.Text = poruka;

        private void Greska(string poruka)
        {
            _log.Greska(poruka, _korisnik);
            _statusna.Text = "Greska: " + poruka;
            MessageBox.Show(poruka, "Greska", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}