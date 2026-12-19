using AbonelikTakip.Exceptions;

namespace AbonelikTakip.Entities
{
    public class OdemeKaydi
    {
        private decimal _odenenTutar;

        public int Id { get; set; }
        public int OdemeKalemiId { get; set; }
        public OdemeKalemi? OdemeKalemi { get; set; }

        public decimal OdenenTutar
        {
            get { return _odenenTutar; }
            set
            {
                if (value <= 0)
                {
                    throw new GecersizOdemeHatasi("Ödenen tutar sıfırdan büyük olmalıdır.");
                }

                _odenenTutar = value;
            }
        }

        public DateTime OdemeTarihi { get; set; } = DateTime.Now;
        public string? Aciklama { get; set; }

        public OdemeKaydi()
        {
        }

        public OdemeKaydi(int odemeKalemiId, decimal odenenTutar, DateTime? odemeTarihi = null, string? aciklama = null)
        {
            OdemeKalemiId = odemeKalemiId;
            OdenenTutar = odenenTutar;
            if (odemeTarihi.HasValue)
            {
                OdemeTarihi = odemeTarihi.Value;
            }
            else
            {
                OdemeTarihi = DateTime.Now;
            }
            Aciklama = aciklama?.Trim();
        }
    }
}
