using System.Collections.Generic;

namespace MmsKlijent
{

    public sealed class OpisParametra
    {
        public string Kljuc { get; }
        public string Naziv { get; }
        public double Min { get; }
        public double Max { get; }
        public double Podrazumevano { get; }
        public OpisParametra(string kljuc, string naziv, double min, double max, double podrazumevano)
        {
            Kljuc = kljuc; Naziv = naziv; Min = min; Max = max; Podrazumevano = podrazumevano;
        }
    }

    public sealed class OpisFiltera
    {
        public string Ime { get; }
        public string Naziv { get; }
        public List<OpisParametra> Parametri { get; }
        public OpisFiltera(string ime, string naziv, List<OpisParametra> parametri)
        {
            Ime = ime; Naziv = naziv; Parametri = parametri;
        }
    }

    public static class KatalogFiltera
    {
        public static readonly List<OpisFiltera> Svi = new()
        {
            new OpisFiltera("grayscale", "Grayscale", new()),
            new OpisFiltera("brightness", "Brightness", new()
            {
                new OpisParametra("jacina", "Jacina", -255, 255, 40)
            }),
            new OpisFiltera("gaussian_blur", "Gaussian blur", new()
            {
                new OpisParametra("n", "Centar: manja vrednost daje jace dejstvo", 0, 64, 0),
                new OpisParametra("prolazi", "Veci broj prolaza daje jace dejstvo", 1, 20, 5)
            }),
            new OpisFiltera("edge_detect_difference", "Edge detect difference", new()
            {
                new OpisParametra("threshold", "Prag", 0, 255, 0)
            }),
            new OpisFiltera("sphere", "Sphere", new()),
            new OpisFiltera("pixelate", "Pixelate", new()
            {
                new OpisParametra("pixel", "Velicina bloka", 2, 64, 8),
                new OpisParametra("bGrid", "Grid linije (0/1)", 0, 1, 0)
            }),
            new OpisFiltera("burkes", "Burkes", new()
            {
                new OpisParametra("nivoa", "Nivoa po kanalu", 2, 16, 2)
            }),
            new OpisFiltera("kuwahara", "Kuwahara", new()
            {
                new OpisParametra("radius", "Radius", 1, 10, 3)
            })
        };
    }
}