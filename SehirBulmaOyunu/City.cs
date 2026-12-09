using System.Drawing;

namespace SehirBulmaOyunu
{
    public class City
    {
        public string SehirAdi { get; set; }

        public int Plaka { get; set; }

        public Color HitColor { get; set; }

        public string Bolge { get; set; }

        public int BolgeIndeksi { get; set; }

        public City(string sehirAdi, int plaka, Color hitColor)
            : this(sehirAdi, plaka, hitColor, "", -1)
        {
        }

        public City(string sehirAdi, int plaka, Color hitColor, string bolge, int bolgeIndeksi)
        {
            SehirAdi = sehirAdi;
            Plaka = plaka;
            HitColor = hitColor;
            Bolge = bolge;
            BolgeIndeksi = bolgeIndeksi;
        }

        public override string ToString()
        {
            return SehirAdi + " (" + Plaka.ToString("D2") + ")";
        }
    }
}