namespace MediStock.Siniflar;

public sealed class StokIslemiHatasi : InvalidOperationException
{
    public StokIslemiHatasi(string message) : base(message)
    {
    }
}
