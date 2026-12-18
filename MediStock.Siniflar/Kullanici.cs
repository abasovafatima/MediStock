namespace MediStock.Siniflar
{
    public class Kullanici
    {
        // Kapsülleme: rol bilgisini saklama
        private string rol = "Çalışan";

        public string KullaniciAdi { get; set; } = "";

        // Rol özelliğini kontrol etme
        public string Rol
        {
            get { return rol; }

            set
            {
                if (value == "Yönetici" || value == "Çalışan")
                {
                    rol = value;
                }
            }
        }

        // Parametresiz kurucu metot
        public Kullanici()
        {
        }

        // Parametreli kurucu metot
        public Kullanici(string kullaniciAdi, string rol)
        {
            KullaniciAdi = kullaniciAdi;
            Rol = rol;
        }
    }
}
