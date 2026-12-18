namespace MediStock.Siniflar;

public interface IStokIslemi
{
    int YeniMiktariHesapla(int mevcutMiktar);
    string AciklamaOlustur(int yeniMiktar);
}
