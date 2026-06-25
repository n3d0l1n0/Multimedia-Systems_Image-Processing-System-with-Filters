using System;
using System.IO;

namespace MmsServer
{
    public enum NivoLoga { INFO, ERROR }

    public sealed class Logger
    {
        private readonly object _brava = new object();
        private readonly string _putanja;

        public Logger(string putanja)
        {
            _putanja = putanja;
            var dir = Path.GetDirectoryName(putanja);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        }

        public void Loguj(NivoLoga nivo, string poruka, string korisnik = "-", string filter = "-", long trajanjeMs = -1, long velicinaIO = -1)
        {
            string red = string.Format("{0:yyyy-MM-dd HH:mm:ss.fff} | {1,-5} | {2} | {3} | {4} ms | {5} B | {6}",
                DateTime.Now, nivo, korisnik, filter,
                trajanjeMs >= 0 ? trajanjeMs.ToString() : "-",
                velicinaIO >= 0 ? velicinaIO.ToString() : "-",
                poruka);

            lock (_brava)
            {
                try
                {
                    Console.WriteLine(red);
                    File.AppendAllText(_putanja, red + Environment.NewLine);
                }
                catch
                {
                }
            }
        }

        public void Info(string poruka, string korisnik = "-", string filter = "-", long trajanjeMs = -1, long velicinaIO = -1)
            => Loguj(NivoLoga.INFO, poruka, korisnik, filter, trajanjeMs, velicinaIO);

        public void Greska(string poruka, string korisnik = "-", string filter = "-")
            => Loguj(NivoLoga.ERROR, poruka, korisnik, filter);
    }
}