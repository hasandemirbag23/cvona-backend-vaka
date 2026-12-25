# Kararlar

## Temel kararlar

### 1. İsteği yapan kullanıcıyı `X-User-Id` başlığından alıyorum

**Karar:** Her API isteği `X-User-Id` başlığıyla geliyor. `CurrentUserMiddleware` kullanıcıyı veritabanından buluyor; başlık yoksa, sayı değilse veya kullanıcı bulunamazsa istek 401 ile reddediliyor (`src/TeamTasks.Api/Auth`).

**Neden:** Giriş ekranı ve JWT istenmiyor. Başlık her istekte aynı yerde duruyor, adreslere ve istek gövdelerine karışmıyor. Swagger'da bir kez yazılınca bütün isteklere ekleniyor; başka bir kullanıcı olarak denemek için tek sayıyı değiştirmek yetiyor.

**Alternatif:** Kullanıcı numarasını sorgu parametresi veya istek gövdesi olarak almak.

**Bedeli:** Gerçek bir güvenlik sağlamıyor, isteyen herkes başka birinin numarasını yazabilir. Her istekte veritabanına bir sorgu daha gidiyor.

### 2. Veritabanı olarak SQLite kullanıyorum

**Karar:** Veriler tek bir SQLite dosyasında duruyor, tablolar ve hazır kullanıcılar uygulama açılırken EF Core migration'larıyla oluşuyor (`src/TeamTasks.Api/Data`).

**Neden:** Projenin temiz bir bilgisayarda birkaç komutla çalışması gerekiyor. SQLite için sunucu, Docker veya şifre gerekmiyor. Dört kişilik bir ekibin görevleri için de yeterli.

**Alternatif:** PostgreSQL veya SQL Server.

**Bedeli:** SQLite aynı anda tek bir yazma işlemine izin veriyor. Uygulama birden fazla sunucuda çalışacak olsaydı PostgreSQL'e geçmek gerekirdi.

### 3. İş kurallarını tek bir sınıfta topladım

**Karar:** Durum sırası, yetki, alt görev ve 3 aktif görev kuralları `TaskRules` sınıfında (`src/TeamTasks.Api/Services/TaskRules.cs`). Controller'larda kural yok; `TaskStatusService` ve `TaskService` işlemi yapmadan önce ilgili kuralı çağırıyor.

**Neden:** 3 görev sınırı iki yerde gerekiyor: görev başlatılırken ve başlamış bir görev başka birine atanırken. Kural tek yerde durduğu için iki yol aynı kontrolden geçiyor. Kuralları okumak isteyen de tek bir dosyaya bakıyor.

**Alternatif:** Kuralları `TaskItem` sınıfının içine koymak. Aktif görev sayısı diğer görevlere bağlı olduğu için bu kuralın veritabanına bakması gerekiyor; kurallar ikiye bölünecekti.

**Bedeli:** `TaskItem.Status` koddan doğrudan değiştirilebiliyor. Yeni bir servis yazan kişi `TaskRules`'u çağırmayı unutursa kural atlanır.

### 4. Durum geçmişini ayrı tabloda, başlama ve bitiş zamanını görevde tutuyorum

**Karar:** Her durum değişikliği `StatusChanges` tablosuna kim, ne zaman, hangi durumdan hangi duruma bilgisiyle yazılıyor. Görevin kendisinde de `StartedAt` ve `CompletedAt` var. Hepsi tek kayıt işleminde yazılıyor (`src/TeamTasks.Api/Services/TaskStatusService.cs`).

**Neden:** Geçmiş "kim yaptı" sorusunu cevaplıyor. Ortalama tamamlama süresi ise yalnızca iki zamanı istiyor; görevler geri taşınamadığı için her biri en fazla bir kez yazılıyor ve sonradan değişmiyor.

**Alternatif:** Zamanları yalnızca geçmişte tutup süreyi oradan hesaplamak. Her görev için geçmişten iki satır bulup eşleştirmek gerekirdi.

**Bedeli:** Aynı zaman iki yerde duruyor. Görev silinince geçmişi de siliniyor.

## Belgede belirtilmeyen durumlar

### Görev güncelleme isteği durumu değiştirmiyor

**Karar:** Görev oluşturma ve güncelleme isteklerinde durum alanı yok (`src/TeamTasks.Api/Contracts/SaveTaskRequest.cs`). Gönderilirse dikkate alınmıyor.

**Neden:** Görevi herkes güncelleyebiliyor ama durumu yalnızca atanan kişi veya yönetici değiştirebiliyor. İki işlem aynı istekte olsaydı bir kısmı serbest, bir kısmı yasak bir güncelleme ortaya çıkardı.

**Alternatif:** Durumu da güncelleme isteğine koyup değiştiyse kuralları ayrıca kontrol etmek.

**Bedeli:** Hem bilgileri hem durumu değişecek bir görev için iki istek gerekiyor.

### Bütün hatalar aynı biçimde dönüyor

**Karar:** Reddedilen her istek `title`, `status` ve nedeni anlatan `detail` alanlarını taşıyan ProblemDetails biçiminde dönüyor. Alan hatalarında hangi alanın neden geçersiz olduğu `errors` içinde (`src/TeamTasks.Api/Errors`).

**Neden:** API'yi kullanan taraf tek bir hata biçimini okuyor. ASP.NET Core'un hazır doğrulama cevabını olduğu gibi bırakmadım: İngilizceydi ve `TaskPriority` gibi kodun içindeki tür adlarını dışarı veriyordu.

**Alternatif:** Kendi hata biçimimi tasarlamak veya hazır cevapları bırakmak.

**Bedeli:** Hazır doğrulama mesajlarını Türkçeleştiren kodun bakımı bana ait. Bozuk bir JSON'da tam olarak neyin yanlış olduğu değil, yalnızca hangi alanda olduğu görünüyor.

### Görev listesi son tarihe göre sıralanıyor

**Karar:** Liste en yakın son tarihten başlıyor, aynı tarihli görevlerde görev numarasına bakılıyor. Sayfa boyutu varsayılan 20, en fazla 100 (`src/TeamTasks.Api/Services/TaskService.cs`).

**Neden:** Ekibin önce görmesi gereken, süresi en yakın iş. Aynı güne düşen çok görev olabildiği için yalnızca tarihe göre sıralasaydım bir görev iki sayfada birden çıkabilir veya hiç görünmeyebilirdi. Üst sınır da tek istekle bütün görevlerin çekilmesini önlüyor.

**Alternatif:** En yeni eklenen görevi üstte göstermek.

**Bedeli:** Yeni eklenen ama son tarihi uzak olan bir görev son sayfalarda kalıyor.

### Tamamlanmış görevin alt görevleri değiştirilemiyor

**Karar:** Görev Done durumundaysa alt görev ekleme, güncelleme ve silme istekleri 409 ile reddediliyor (`src/TeamTasks.Api/Services/SubtaskService.cs`).

**Neden:** Tamamlanmamış alt görevi olan bir görev Done yapılamıyor. Done olduktan sonra alt görev eklenebilseydi veya tamamlanan alt görev geri açılabilseydi aynı durum arka kapıdan oluşurdu.

**Alternatif:** Alt görev eklenince görevi yeniden In Progress yapmak. Görevler geri taşınamadığı için bu mümkün değil.

**Bedeli:** Bitmiş bir görevde unutulan iş için yeni bir görev açmak gerekiyor.
