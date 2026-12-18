namespace MediStock.Siniflar;

public sealed class StokCikisIslemi : StokIslemi
{
    public StokCikisIslemi(int miktar) : base(miktar)
    {
    }

    public override int YeniMiktariHesapla(int mevcutMiktar)
    {
        if (Miktar > mevcutMiktar)
            throw new StokIslemiHatasi($"Çıkış miktarı mevcut stoku ({mevcutMiktar} adet) aşıyor.");

        return mevcutMiktar - Miktar;
    }

    public override string AciklamaOlustur(int yeniMiktar)
        => $"Stok çıkışı: {Miktar} adet.{Environment.NewLine}{base.AciklamaOlustur(yeniMiktar)}";
}
