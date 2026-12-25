# Ekip Görev API'si

Küçük bir yazılım ekibinin görevlerini takip ettiği REST API. Görevler To Do → In Progress → Done sırasıyla ilerler; API iş kurallarını uygular, durum geçmişini tutar ve kullanıcı bazında iş yükü raporu verir.

.NET'i ilk kez bu projede kullandım. Verdiğim kararlar ve nedenleri [KARARLAR.md](KARARLAR.md) dosyasında.

**Kullanılanlar:** .NET 10, ASP.NET Core Web API, Entity Framework Core, SQLite, xUnit

## Kurulum

Tek gereken [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). Ayrıca bir veritabanı kurmak gerekmiyor.

```bash
git clone https://github.com/hasandemirbag23/cvona-backend-vaka.git
cd cvona-backend-vaka
```

## Çalıştırma

```bash
dotnet run --project src/TeamTasks.Api
```

Swagger sayfası: <http://localhost:5119/swagger>

Veritabanı (`src/TeamTasks.Api/teamtasks.db`) ve hazır kullanıcılar ilk açılışta kendiliğinden oluşur. Baştan başlamak için uygulamayı durdurup bu dosyayı silmek yeterli.

## Farklı kullanıcılarla istek atma

Her istek, onu yapan kullanıcının numarasını `X-User-Id` başlığında taşır. Başlık yoksa veya kullanıcı bulunamazsa API 401 döner.

| Id | Kullanıcı | Rol |
|---|---|---|
| 1 | Ayşe | Yönetici |
| 2 | Mehmet | Üye |
| 3 | Zeynep | Üye |
| 4 | Can | Üye |

**Swagger'da:** Sağ üstteki **Authorize** düğmesine basıp numarayı yazın. Kullanıcı değiştirmek için **Logout** deyip yeni numarayı girin.

**Komut satırında:**

```bash
curl http://localhost:5119/api/users/me -H "X-User-Id: 2"
```

## Testler

```bash
dotnet test
```

Testler gerçek API'ye istek atar ve her biri kendi geçici veritabanını kullanır.

## Örnek veri

```bash
dotnet run --project src/TeamTasks.Api -- ornek-veri
```

Veritabanına 10.000 görev ekleyip kapanır; ardından API'yi yeniden başlatıp raporu deneyebilirsiniz. Komut her çalıştığında 10.000 görev daha ekler. Örnek veri 3 aktif görev sınırına uymaz, bu yüzden sonrasında yeni görev başlatma istekleri reddedilir.

## Adresler

| İstek | Açıklama |
|---|---|
| `GET /api/users` | Kullanıcılar |
| `GET /api/users/me` | İsteği yapan kullanıcı |
| `GET /api/tasks` | Görev listesi. Filtreler: `status`, `assigneeId`, `overdue`; sayfalama: `page`, `pageSize` |
| `POST /api/tasks` | Görev oluşturma |
| `GET /api/tasks/{id}` | Alt görevleriyle birlikte tek görev |
| `PUT /api/tasks/{id}` | Görev güncelleme (durum hariç) |
| `DELETE /api/tasks/{id}` | Görev silme |
| `PUT /api/tasks/{id}/status` | Görevi sonraki duruma taşıma |
| `GET /api/tasks/{id}/history` | Durum geçmişi |
| `POST /api/tasks/{taskId}/subtasks` | Alt görev ekleme |
| `PUT /api/tasks/{taskId}/subtasks/{id}` | Alt görevi güncelleme veya tamamlama |
| `DELETE /api/tasks/{taskId}/subtasks/{id}` | Alt görev silme |
| `GET /api/reports/workload` | İş yükü raporu |

Örnek görev:

```json
{ "title": "Giriş hatası", "assigneeId": 2, "priority": "High", "dueDate": "2027-01-05" }
```

Öncelik `Low`, `Medium` veya `High`; durum `ToDo`, `InProgress` veya `Done` olabilir.

## Klasörler

```
src/TeamTasks.Api
  Auth          İsteği yapan kullanıcının bulunması
  Controllers   Adresler
  Services      İş kuralları (TaskRules), görev işlemleri ve rapor
  Entities      Veritabanı tabloları
  Contracts     İstek ve cevap modelleri
  Data          Veritabanı ayarları, migration'lar ve örnek veri
  Errors        Hata cevapları
tests/TeamTasks.Api.Tests
```
