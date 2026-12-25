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

### 5. İş yükü raporunu tek bir SQL sorgusuyla hesaplıyorum

**Karar:** Rapor, `Users` tablosundan başlayıp görevleri `LEFT JOIN` ile bağlayan ve kullanıcıya göre gruplayan tek bir sorgu (`src/TeamTasks.Api/Services/WorkloadReportService.cs`). `Tasks` tablosunda `(AssigneeId, Status, DueDate, CompletedAt, StartedAt)` indeksi var.

**Neden:** `LEFT JOIN` hiç görevi olmayan kullanıcıları da getiriyor. Sayma ve ortalama veritabanında yapıldığı için 10.000 görev belleğe yüklenmiyor, yalnızca dört satır dönüyor. İndeks raporun okuduğu bütün sütunları içeriyor; SQLite görev tablosuna hiç gitmiyor (`EXPLAIN QUERY PLAN` çıktısında `COVERING INDEX`).

**Ölçüm:** `ornek-veri` komutunun eklediği 10.000 görevle, Release derlemesinde, kendi bilgisayarımda (Apple Silicon) API'ye art arda 100 istek attım:

| | Ortanca | En yavaş %5'in başladığı süre |
|---|---|---|
| Bu indeksle | 3,9 ms | 4,2 ms |
| `Tasks` üzerinde indeks yokken | 10,0 ms | 10,5 ms |

Uygulama açıldıktan sonraki ilk istek, hazırlık yüzünden yaklaşık 145 ms sürüyor.

**Alternatif:** Sorguyu LINQ ile yazmak. EF Core, SQLite'ta iki zamanın farkının ortalamasını sorguya çeviremediği için tamamlanan görevleri belleğe çekmem gerekirdi.

**Bedeli:** Sorgu SQLite'a özgü `julianday` işlevini kullanıyor, başka bir veritabanına geçilirse değişmesi gerekir. Beş sütunlu indeks her görev yazma işlemini biraz ağırlaştırıyor.

## Düşünme sorusu: Aynı anda başlatılan iki görev

**1. Benim kodumda ne olur? Neden?**

İsteklerden yalnızca biri başarılı olur, diğeri 409 alır ve Mehmet'in 3 aktif görevi olur. Durum değiştiren istek, aktif görevleri saymadan önce SQLite'ın yazma kilidini alıyor (`AppDbContext.BeginWriteAsync`). İkinci istek birincinin bitmesini bekliyor, sonra saydığında 3 görev görüyor ve reddediliyor.

Kodun ilk hâli böyle değildi. Bütün istekler görevleri aynı anda sayıyor, hepsi 2 görüyor ve hepsi yazıyordu. Aynı anda altı görev başlatan testte, yalnızca birinin başlaması gerekirken üç denemede 4, 4 ve 6 görev başladı.

**2. Sınırın aşılması nasıl önlenir?**

Sayma ve yazma arasına başka bir yazma girmemeli. Bunu, ikisini aynı transaction içinde ve kilidi baştan alarak sağladım. Atanan kişi değiştirme aynı sınırı etkilediği için o da aynı yolu kullanıyor.

PostgreSQL kullansaydım bütün veritabanını değil, yalnızca Mehmet'in kullanıcı satırını `SELECT ... FOR UPDATE` ile kilitlerdim; başka kullanıcıların istekleri beklemezdi.

## Belgede belirtilmeyen durumlar

### Görev güncelleme isteği durumu değiştirmiyor

**Karar:** Görev oluşturma ve güncelleme isteklerinde durum alanı yok (`src/TeamTasks.Api/Contracts/SaveTaskRequest.cs`). Gönderilirse dikkate alınmıyor.

**Neden:** Görevi herkes güncelleyebiliyor ama durumu yalnızca atanan kişi veya yönetici değiştirebiliyor. İki işlem aynı istekte olsaydı bir kısmı serbest, bir kısmı yasak bir güncelleme ortaya çıkardı.

**Alternatif:** Durumu da güncelleme isteğine koyup değiştiyse kuralları ayrıca kontrol etmek.

**Bedeli:** Hem bilgileri hem durumu değişecek bir görev için iki istek gerekiyor.

### Bütün hatalar aynı biçimde dönüyor

**Karar:** Reddedilen her istek `title`, `status` ve nedeni anlatan `detail` alanlarını taşıyan ProblemDetails biçiminde dönüyor. Alan hatalarında hangi alanın neden geçersiz olduğu `errors` içinde (`src/TeamTasks.Api/Errors`).

**Neden:** API'yi kullanan taraf tek bir hata biçimini okuyor. ASP.NET Core'un hazır cevaplarını olduğu gibi bırakmadım: İngilizceydiler, doğrulama cevabı `TaskPriority` gibi kodun içindeki tür adlarını dışarı veriyordu, olmayan adres cevabında ise `detail` yoktu.

**Alternatif:** Kendi hata biçimimi tasarlamak veya hazır cevapları bırakmak.

**Bedeli:** Hazır hata mesajlarını Türkçeleştiren kodun bakımı bana ait. Bozuk bir JSON'da tam olarak neyin yanlış olduğu değil, yalnızca hangi alanda olduğu görünüyor.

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

### Raporda gün sınırı ve tamamlama süresi

**Karar:** Son tarihi bugün olan görev gecikmiş sayılmıyor, ertesi gün sayılıyor. "Bugün" Türkiye saatine göre belirleniyor. Tamamlama süresi, görevi Done yapan kişiye değil atanan kişiye yazılıyor. Son 30 günde tamamlanan görevi olmayan kullanıcının ortalaması `null` dönüyor.

**Neden:** Son tarihte saat yok, o yüzden iş gün bitene kadar yetişebilir. Zamanlar UTC saklandığı için UTC'ye göre baksaydım, gece 00.00 ile 03.00 arasında dün bitmesi gereken işler gecikmemiş görünürdü. Ortalama için 0 dönmek de "anında bitiriyor" anlamına gelirdi.

**Alternatif:** Son tarihi saatiyle birlikte tutmak.

**Bedeli:** Başka saat dilimindeki bir ekip için kodun değişmesi gerekir. Bir görev bittikten sonra başkasına atanırsa süresi de yeni kişiye geçer.

### Geçmiş tarihli görev oluşturulabiliyor

**Karar:** Son tarihin bugünden önce olması engellenmiyor.

**Neden:** Ekip, gecikmiş bir işi sonradan kaydedebilmeli. Güncelleme isteği son tarihi de taşıdığı için yasak olsaydı gecikmiş bir görevin başlığı bile düzeltilemezdi.

**Alternatif:** Geçmiş tarihi yalnızca görev oluştururken reddetmek.

**Bedeli:** Yılı yanlış yazılan bir tarih fark edilmeden kaydedilir ve görev hemen gecikmiş görünür.

## Ek özellikler

### Aynı anda gelen isteklere karşı koruma

**Karar:** Bir kuralı kontrol edip sonra yazan işlemler (durum değiştirme, görev güncelleme ve silme, alt görev işlemleri) yazma kilidini baştan alan bir transaction içinde çalışıyor.

**Neden ekledim:** Düşünme sorusundaki durum bu kodda gerçekten oluyordu. Aynı açık alt görevlerde de vardı: görev Done yapılırken aynı anda yeni bir alt görev eklenebilirdi.

**Kazandırdığı:** 3 görev sınırı istekler aynı anda gelse de aşılmıyor. Aynı görev aynı anda iki kez silinirse ikinci istek 500 yerine 404 alıyor. İkisini de `ConcurrentRequestTests` testleri doğruluyor.

**Alternatif:** Uygulama içinde `SemaphoreSlim` ile kilitlemek. API iki kopya hâlinde çalışırsa işe yaramazdı; veritabanı kilidi yarıyor.

**Bedeli:** Yazma istekleri sıraya giriyor. Dört kişilik bir ekipte fark edilmez, yoğun kullanımda beklemeye yol açar.

### Geciken görev filtresi

**Karar:** Görev listesi `overdue=true` ile yalnızca son tarihi geçmiş ve bitmemiş görevleri getiriyor. "Bugün" hesabı raporla ortak (`src/TeamTasks.Api/Services/TeamCalendar.cs`).

**Neden ekledim:** Rapor "Mehmet'in 5 geciken görevi var" diyor ama hangileri olduğunu göstermiyordu.

**Kazandırdığı:** Rapordaki sayıdan görevlerin kendisine `overdue=true&assigneeId=2` ile geçiliyor. İki yer aynı gün hesabını kullandığı için sayılar birbirini tutuyor.

**Alternatif:** Raporun içinde geciken görevleri de listelemek. 10.000 görevde rapor cevabı gereksiz büyürdü.

**Bedeli:** Gecikme koşulu hem rapordaki SQL'de hem listede yazılı; tanım değişirse ikisi de değişmeli.

### GitHub Actions ile otomatik test

**Karar:** `main` dalına her gönderimde testler GitHub'da temiz bir Linux makinede çalışıyor (`.github/workflows/testler.yml`).

**Neden ekledim:** Projeyi yalnızca kendi Mac'imde deniyorum. Değerlendirecek kişinin bilgisayarında da derlendiğini görmek istedim.

**Kazandırdığı:** Bir iş kuralı bozulursa bunu gönderimden hemen sonra görüyorum. Projenin benim bilgisayarımdaki bir ayara bağlı olmadığı da her seferinde sınanıyor.

**Alternatif:** Testleri her commit'ten önce elle çalıştırmak.

**Bedeli:** Hata gönderimden sonra ortaya çıkıyor, gönderimi engellemiyor. Windows'ta otomatik denenmiyor.
