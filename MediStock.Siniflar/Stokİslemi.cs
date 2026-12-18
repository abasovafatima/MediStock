namespace MediStock.Siniflar;

public abstract class StokIslemi : IStokIslemi
{
    protected StokIslemi(int miktar)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(miktar);
        Miktar = miktar;
    }

    public int Miktar { get; }

    public abstract int YeniMiktariHesapla(int mevcutMiktar);

    public virtual string AciklamaOlustur(int yeniMiktar) => $"Güncel stok: {yeniMiktar} adet.";
}
