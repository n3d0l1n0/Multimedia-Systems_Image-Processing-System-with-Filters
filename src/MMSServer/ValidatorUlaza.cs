using System;
using System.IO;
using System.Linq;

namespace MmsServer
{
    public static class ValidatorUlaza
    {
        private static readonly string[] DozvoljeneSlikeExt = { ".png", ".jpg", ".jpeg", ".bmp", ".gif" };
        private static readonly string[] DozvoljeniMime = { "image/png", "image/jpeg", "image/bmp", "image/gif", "image/x-ms-bmp" };

        public static bool BezbednoIme(string ime)
        {
            if (string.IsNullOrWhiteSpace(ime)) return false;
            if (ime.Length > 255) return false;
            if (ime.Contains("..") || ime.Contains('/') || ime.Contains('\\')) return false;
            if (ime.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return false;
            return true;
        }

        public static bool DozvoljenaSlika(string ime, string mime, out string razlog)
        {
            razlog = "";
            if (!BezbednoIme(ime)) { razlog = "Nedozvoljeno ime fajla."; return false; }
            string ext = Path.GetExtension(ime).ToLowerInvariant();
            if (!DozvoljeneSlikeExt.Contains(ext))
            {
                razlog = "Nedozvoljena ekstenzija (dozvoljeno: PNG/JPEG/BMP/GIF).";
                return false;
            }
            if (!string.IsNullOrEmpty(mime) && !DozvoljeniMime.Contains(mime.ToLowerInvariant()))
            {
                razlog = $"Nedozvoljen MIME tip: {mime}.";
                return false;
            }
            return true;
        }

        public static bool DozvoljenMsi(string ime, out string razlog)
        {
            razlog = "";
            if (!BezbednoIme(ime)) { razlog = "Nedozvoljeno ime fajla."; return false; }
            if (Path.GetExtension(ime).ToLowerInvariant() != ".msi")
            {
                razlog = "Ocekivana .msi ekstenzija.";
                return false;
            }
            return true;
        }
    }
}