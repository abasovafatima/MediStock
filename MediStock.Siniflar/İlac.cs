
namespace MediStock.Siniflar
{
    public class Ilac
    {
        // Kapsülleme: miktarı private (sınıfın icinde saklar) tutuyoruz
        private int miktar;

        // İlaç adı özelliği
        public string IlacAdi { get; set; } = "";
        public int Miktar
        {
            get { return miktar; }

            set
            {
                if (value >= 0)
                {
                    miktar = value;
                }
            }
        }

        // Parametresiz 
        public Ilac()
        {
        }
        // Parametreli 
        public Ilac(string ilacAdi, int miktar)
        {
            IlacAdi = ilacAdi;
            Miktar = miktar;
        }
    }
}
