using System;
using System.IO;

namespace MmsKlijent
{    public sealed class KlijentLogger
    {
        private readonly object _lock = new();
        private readonly string _putanja;

        public KlijentLogger(string putanja)
        {
            _putanja = putanja;
            var dir = Path.GetDirectoryName(putanja);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        }

        public void Loguj(string nivo, string poruka, string korisnik = "-",
                          string filter = "-", long trajanjeMs = -1)
        {
            string red = string.Format("{0:yyyy-MM-dd HH:mm:ss.fff} | {1,-5} | {2} | {3} | {4} ms | {5}",
                DateTime.Now, nivo, korisnik, filter,
                trajanjeMs >= 0 ? trajanjeMs.ToString() : "-", poruka);
            lock (_lock)
            {
                try { File.AppendAllText(_putanja, red + Environment.NewLine); }
                catch {  }
            }
        }

        public void Info(string poruka, string korisnik = "-", string filter = "-", long ms = -1)
            => Loguj("INFO", poruka, korisnik, filter, ms);
        public void Greska(string poruka, string korisnik = "-")
            => Loguj("ERROR", poruka, korisnik);
    }
}