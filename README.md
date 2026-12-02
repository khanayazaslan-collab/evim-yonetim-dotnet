# Evim Yönetim — ASP.NET Core 8

Görevleri, stok ve giderleri, ortak takvimi ve haftalık yemek planını yöneten Türkçe bir aile içi web uygulaması. ASP.NET Core 8, Entity Framework Core ve SQL Server LocalDB kullanır.

> **Durum:** Eğitim ve yerel geliştirme için başlangıç projesidir. Uygulamayı internete açmadan önce README'de belirtilen güvenlik ve çoklu hane gereksinimlerini tamamlayın.

## Özellikler

- Kayıt, giriş/çıkış ve rol tabanlı temel erişim
- Görev ekleme ve durum takibi
- Gider ve stok yönetimi
- Ortak takvim etkinlikleri
- Haftalık yemek planı
- SQL Server LocalDB bağlantısı

## Gereksinimler

- .NET 8 SDK
- Visual Studio 2022 veya `dotnet` CLI
- SQL Server LocalDB (Visual Studio ile kurulabilir)

## Çalıştırma

```powershell
dotnet restore
dotnet run --launch-profile EvimYonetim
```

Tarayıcıda `http://localhost:5043` adresini açın. Visual Studio kullanıyorsanız `EvimYonetim.sln` dosyasını açıp `EvimYonetim` profilini çalıştırın.

İlk kayıt olan kullanıcı kurulum kolaylığı için Admin rolü alır; sonraki kullanıcılar Member rolüyle eklenir. Bu davranış üretim dağıtımı için tasarlanmamıştır.

## Güvenlik ve sınırlar

- Parolalar ASP.NET Core `PasswordHasher` ile özetlenir.
- Çerezlerde HttpOnly ve SameSite ayarları kullanılır.
- İlk kullanıcıya Admin rolü veren açık kayıt akışı yerel ilk kurulum kolaylığıdır.
- Veriler hane/hesap bazında ayrılmıyor; kullanıcılar aynı veritabanını paylaşır.
- HTTPS, CSRF, e-posta doğrulama, parola sıfırlama ve tenant ayrımı üretim öncesinde tamamlanmalıdır.

Bağlantı dizesi yerel LocalDB örneğidir. Gerçek parola veya üretim bilgilerini `appsettings.json` dosyasına eklemeyin.
