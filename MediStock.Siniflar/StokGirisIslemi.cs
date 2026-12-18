namespace MediStock.Siniflar;

public sealed class StokGirisIslemi : StokIslemi
{
    public StokGirisIslemi(int miktar) : base(miktar)
    {
    }

    public override int YeniMiktariHesapla(int mevcutMiktar)
    {
        if (mevcutMiktar > int.MaxValue - Miktar)
            throw new StokIslemiHatasi("Bu giriş, stok miktarının üst sınırını aşıyor.");

        return mevcutMiktar + Miktar;
    }

    public override string AciklamaOlustur(int yeniMiktar)
        => $"Stok girişi: {Miktar} adet.{Environment.NewLine}{base.AciklamaOlustur(yeniMiktar)}";
}
