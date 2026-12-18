# MediStock sınıf diyagramı

Stok giriş ve çıkış sınıfları, `StokIslemi` sınıfından türetilir. İki işlem de `IStokIslemi` üzerinden çağrılır.

[PNG sürümünü aç](MediStock-Sinif-Diyagrami.png)

```mermaid
classDiagram
    direction TB
    class IStokIslemi {
        <<interface>>
        +YeniMiktariHesapla(int mevcutMiktar) int
        +AciklamaOlustur(int yeniMiktar) string
    }
    class StokIslemi {
        <<abstract>>
        #StokIslemi(int miktar)
        +int Miktar
        +YeniMiktariHesapla(int mevcutMiktar) int
        +AciklamaOlustur(int yeniMiktar) string
    }
    class StokGirisIslemi {
        +StokGirisIslemi(int miktar)
        +YeniMiktariHesapla(int mevcutMiktar) int
        +AciklamaOlustur(int yeniMiktar) string
    }
    class StokCikisIslemi {
        +StokCikisIslemi(int miktar)
        +YeniMiktariHesapla(int mevcutMiktar) int
        +AciklamaOlustur(int yeniMiktar) string
    }
    class Ilac {
        -int miktar
        +string IlacAdi
        +int Miktar
    }
    class Kullanici {
        -string rol
        +string KullaniciAdi
        +string Rol
    }
    class Form1
    class Form2
    class Form3
    class Form4
    class AccountStore
    class StockDatabase

    IStokIslemi <|.. StokIslemi
    StokIslemi <|-- StokGirisIslemi
    StokIslemi <|-- StokCikisIslemi
    Form1 ..> AccountStore
    Form1 ..> Form2
    Form2 ..> Form3
    Form2 ..> Form4
    Form3 ..> IStokIslemi
    Form3 ..> StockDatabase
    Form4 ..> StockDatabase
    AccountStore ..> StockDatabase
    StockDatabase ..> Ilac
    StockDatabase ..> Kullanici
```
