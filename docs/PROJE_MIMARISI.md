# Proje Mimarisi

```text
Tarayıcı
  index.html + app.css + app.js
       | JavaScript fetch / JSON
       v
ASP.NET Core Web API (C#)
  Program.cs — API uç noktaları ve uygulama başlangıcı
       | Entity Framework Core
       v
SQL Server — EvimYonetimDb
  Tasks / Expenses / Inventory
```

## Örnek istek akışı: görev ekleme
1. Kullanıcı görev formunu doldurur.
2. `wwwroot/js/app.js`, `POST /api/tasks` adresine JSON gönderir.
3. C# endpoint'i başlığı doğrular ve `TaskItem` nesnesi oluşturur.
4. `EvimDbContext` üzerinden EF Core kaydı SQL Server'a yazar.
5. API oluşturulan kaydı JSON olarak JavaScript'e döndürür.
6. JavaScript görev tablosunu yeniden yükler.

## Mevcut kapsam ve sonraki adımlar
- [x] C# ASP.NET Core API
- [x] JavaScript Fetch API ile frontend bağlantısı
- [x] SQL Server / EF Core bağlantısı
- [x] Görev CRUD temel işlemleri
- [x] Gider ekleme/listeleme/silme
- [x] Stok ekleme/listeleme/güncelleme/silme
- [ ] Güvenli kullanıcı kaydı ve giriş (parola hash + cookie/JWT)
- [ ] Rol ve yetki sistemi
- [ ] Alışveriş listesi ve stok bağlantısı
- [ ] Aylık bütçe, takvim, yemek planı, fatura ve bakım modülleri
- [ ] EF Core migrations ve otomatik testler
