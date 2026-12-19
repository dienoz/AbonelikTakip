using System;
using System.Collections.Generic;
using System.Text;

namespace AbonelikTakip.Entities
{
    public class Kategori
    {
        private string _ad = string.Empty;

        public int Id { get; set; }

        public string Ad
        {
            get { return _ad; }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    throw new ArgumentException("Kategori adı boş olamaz.");
                }

                _ad = value.Trim();
            }
        }

        public string? Aciklama { get; set; }

        public ICollection<OdemeKalemi> OdemeKalemleri { get; set; } = new List<OdemeKalemi>();

        public Kategori()
        {
        }

        public Kategori(string ad, string? aciklama = null)
        {
            Ad = ad;
            Aciklama = aciklama?.Trim();
        }

        public override string ToString()
        {
            return Ad;
        }
    }
}
