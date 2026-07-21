# LeaveTrack

Kurumsal izin (leave) talep ve onay sistemi. CQRS ve Domain-Driven Design
prensipleriyle yazılmış bir .NET 8 backend, JWT tabanlı rol yönetimi ve
React ile geliştirilmiş bir arayüzden oluşuyor.

İzin talebi oluşturma, iki aşamalı onay akışı (Manager → HR) ve buna bağlı
izin bakiyesi takibini uçtan uca modelliyor.

## Özellikler

- **CQRS**: Yazma (command) ve okuma (query) tarafları ayrı modeller
  üzerinden çalışıyor. Onay bekleyen taleplerin listelendiği ekran, yazma
  modelinden bağımsız, denormalize bir MongoDB koleksiyonundan (
  `pending_approvals_view`) okunuyor.
- **DDD**: İş kuralları (bakiye kontrolü, tarih çakışması, onay durum
  makinesi) domain katmanında, aggregate sınırları içinde uygulanıyor.
- **JWT tabanlı kimlik doğrulama**: Employee / Manager / HR rolleri, her
  rolün görebileceği ve yapabileceği işlemler `[Authorize(Roles = ...)]`
  ile API seviyesinde kısıtlanıyor. Hiçbir endpoint istemciden gelen bir
  kullanıcı/manager id'sine güvenmiyor — kimlik her zaman token'daki
  claim'lerden okunuyor.
- **Domain event'leri ile read model senkronizasyonu**: Bir izin talebi
  onaylandığında/reddedildiğinde/iptal edildiğinde, ilgili event handler'lar
  hem read model'i günceller hem de (HR onayında) çalışanın izin bakiyesini
  düşürür.

## Teknoloji

| Katman | Teknoloji |
|---|---|
| Backend | .NET 8, MediatR, FluentValidation |
| Kimlik doğrulama | JWT (Microsoft.AspNetCore.Authentication.JwtBearer), ASP.NET Core Identity'nin PasswordHasher'ı |
| Veritabanı | MongoDB (MongoDB.Driver) |
| Frontend | React (Vite), plain CSS |
| Test | xUnit, FluentAssertions |

## Proje Yapısı

```
LeaveTrack/
├── Domain/            # Framework'ten bağımsız iş kuralları
│   ├── Common/         # AggregateRoot, Entity, ValueObject, IDomainEvent
│   ├── LeaveRequests/  # LeaveRequest aggregate + durum makinesi + event'ler
│   ├── Employees/      # Employee aggregate, EmployeeRole, LeaveBalance
│   └── Exceptions/     # DomainException hiyerarşisi
├── Application/        # Use case orkestrasyonu (CQRS burada)
│   ├── Auth/            # Login command
│   ├── Employees/       # Kayıt (CreateEmployee) ve manager sorgusu
│   ├── LeaveRequests/   # Talep oluşturma, onay/red/iptal command'leri, pending query
│   └── Common/          # Repository/servis interface'leri, MediatR pipeline behavior
├── Infrastructure/     # Dış dünya bağlantıları
│   ├── Auth/            # JWT üretimi, şifre hash'leme
│   ├── Persistence/     # MongoDbContext, repository'ler, read model'ler
│   └── EventHandlers/   # Domain event'lerini read model'e/bakiyeye yansıtan handler'lar
├── API/                # ASP.NET Core — controller'lar, middleware, JWT yapılandırması
├── frontend/           # React — giriş/kayıt ekranı, rol bazlı paneller
└── Tests/              # Domain aggregate'i için xUnit testleri
```

## Kurulum

### Gereksinimler
- .NET 8 SDK
- Node.js (LTS)
- MongoDB (native kurulum veya Docker: `docker run -d -p 27017:27017 --name leavetrack-mongo mongo:7`)

### Backend

```bash
cd API
dotnet restore
dotnet user-secrets init
dotnet user-secrets set "Jwt:Secret" "<32+ karakterlik rastgele bir metin>"
dotnet run
```

`appsettings.json` içinde `Jwt:Secret` kasıtlı olarak boş bırakıldı — gerçek
değer git'e hiç girmesin diye [.NET User Secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets)
mekanizmasıyla, proje klasörünün dışında bir yerde tutuluyor. `dotnet
user-secrets set` komutunu çalıştırmadan API başlamaz, açık bir hata
mesajıyla ne yapman gerektiğini söyler.

Swagger arayüzü `https://localhost:<port>/swagger` adresinde açılır
(port her çalıştırmada değişebilir, konsol çıktısında görünür).

### Frontend

```bash
cd frontend
npm install
npm run dev
```

`src/api/leaveRequestsApi.js` dosyasındaki `BASE_URL` değerini backend'in
gerçek portuyla güncelleyin.

`http://localhost:5173` adresinde açılır. Sistemde henüz hiç hesap yokken
ilk kayıt **HR** rolüyle yapılmalı (bootstrap istisnası) — sonrasında
Manager/HR hesapları yalnızca giriş yapmış bir HR kullanıcısı tarafından
(HR panelindeki "New staff account" ile) oluşturulabilir, Employee hesapları
ise her zaman serbestçe kayıt olabilir.

1. "New account" sekmesinden rol olarak **HR** seçip ilk hesabı oluştur.
2. HR olarak giriş yap, panelindeki "New staff account" ile bir **Manager**
   hesabı oluştur (bir departman seç).
3. "New account" sekmesinden rol olarak **Employee** seç, aynı departmanı
   seç — dropdown'da az önce oluşturduğun manager'ı göreceksin.

Bu adımları her test döngüsünde tekrar tekrar tıklamak yerine,
`scripts/seed-demo-data.ps1` (PowerShell) bu üç hesabı tek komutla
oluşturur:

```powershell
.\scripts\seed-demo-data.ps1 -ApiUrl https://localhost:<port>/api
```

## API Uç Noktaları

| Metot | Yol | Yetki | Açıklama |
|---|---|---|---|
| POST | `/api/auth/login` | — | Giriş yapar, JWT döner |
| POST | `/api/employees` | — | Kayıt (yeni employee/manager/HR hesabı) |
| GET | `/api/employees/managers?department=X` | — | Departmandaki manager'ları listeler |
| POST | `/api/leave-requests` | Herhangi bir rol | İzin talebi oluşturur |
| GET | `/api/leave-requests/pending/manager` | Manager | Manager'ın onay bekleyen talepleri |
| GET | `/api/leave-requests/pending/hr` | Hr | HR'ın onay bekleyen talepleri |
| POST | `/api/leave-requests/{id}/approve-by-manager` | Manager | İlk aşama onayı |
| POST | `/api/leave-requests/{id}/approve-by-hr` | Hr | Son onay, bakiyeyi düşürür |
| POST | `/api/leave-requests/{id}/reject` | Manager, Hr | Talebi reddeder |
| POST | `/api/leave-requests/{id}/cancel` | Herhangi bir rol | Kendi talebini iptal eder |

## Mimari Notlar

**Neden CQRS?**
Yazma tarafı (`LeaveRequest` aggregate) onay akışı, bakiye kontrolü ve
tarih çakışması gibi karmaşık iş kurallarını barındırıyor. Okuma tarafı
ise ("hangi talepler onay bekliyor") tamamen farklı bir erişim paterni
istiyor: hızlı, tek dokümanlık, join'siz. `pending_approvals_view`
koleksiyonu bunun için var; `LeaveRequestedEvent` tetiklendiğinde
`LeaveRequestedEventHandler` tarafından senkron tutuluyor.

**Neden DDD / Aggregate pattern?**
`LeaveRequest.Create(...)` factory metodu, bakiye yetersizse veya tarih
çakışması varsa nesnenin var olmasına izin vermiyor — invariant, aggregate
sınırının dışına sızamıyor. Durum geçişleri (`ApproveByManager`,
`ApproveByHr`, `Reject`, `Cancel`) private `Status` alanını sadece
aggregate içinden, kurallara uygun şekilde değiştirebiliyor.

**Aggregate sınırları ve bakiye düşürme**
Bir aggregate, aynı transaction içinde başka bir aggregate'i doğrudan
mutasyona uğratmıyor. `LeaveApprovedByHrEvent` yayınlanıyor,
`LeaveApprovedByHrEventHandler` bunu dinleyip `Employee.DeductBalance()`
çağırıyor — eventual consistency, tek process içinde MediatR ile senkron
çalıştığı için pratikte anlık.

**Kimlik doğrulama tasarımı**
Giriş yapan kullanıcının kimliği ve rolü JWT claim'lerinden okunuyor;
hiçbir endpoint request body/query'de gelen bir id'ye güvenmiyor. Böylece
bir manager başka bir manager'ın onay kuyruğunu göremiyor, bir çalışan
başkasının adına izin talebi oluşturamıyor.

## CQRS'in Eventual-Consistency Ödünleşimi

Bu proje, event handler'ların write model'i güncelledikten **sonra**,
aynı senkron istek içinde ama ayrı bir adımda read model'i güncellediği
bir model kullanıyor (gerçek dağıtık transaction yok — bkz. `IMPROVEMENTS.md`
H7). Bu, geliştirme sürecinde gerçekten karşılaştığımız somut bir hataya
yol açmıştı: `LeaveApprovedByHrEventHandler` önce çalışanın bakiyesini
güncelliyor, sonra onay kuyruğundaki kaydı siliyordu. Bakiye güncellemesi
bir concurrency çakışmasıyla başarısız olduğunda, talep zaten "Approved"
durumuna geçmiş olmasına rağmen kuyruktan hiç silinmiyordu — kullanıcı
aynı talebi tekrar onaylamaya çalışınca kafa karıştırıcı bir hata alıyordu.

**Ders:** Bir event handler'da birden fazla yan etki varsa (read model
güncelleme + domain state güncelleme gibi), en "görünür"/kullanıcı
deneyimini etkileyen adımı **önce ve koşulsuz** yapın; daha az kritik
olan adımı (örn. bakiye düzeltmesi) best-effort + loglama ile ele alın.
Sıralama seçimi, hangi tutarsızlığın kullanıcı için en az zararlı
olduğuna dair bilinçli bir karardır — "hiçbiri başarısız olmasın" diye
ummak değil.

**Genel olarak bu mimaride bilinen tutarsızlık pencereleri:**
- Bir command başarıyla tamamlanabilir (write model güncellenir) ama
  event handler'lardan biri başarısız olursa, read model(ler) geçici
  olarak write model'den geride kalabilir.
- Bu proje, event'leri MediatR üzerinden **senkron, aynı HTTP isteği
  içinde** yayınlıyor (arka planda kuyruklama/worker yok) — bu, gerçek
  bir prodüksiyon sisteminden daha az tutarsızlık riski taşır, ama sıfır
  değildir (bkz. yukarıdaki örnek).
- Gerçek bir prodüksiyon dağıtımı için önerilen sonraki adım: outbox
  pattern + arka plan worker'ı (H7'de detaylandırıldı) — event'leri
  write model ile **aynı** MongoDB dökümanına/transaction'ına yazıp,
  ayrı bir process'in bunları okuyup read model'lere güvenilir şekilde
  yaymasını sağlamak.

## Genişletme Fikirleri

- Çalışanın kendi geçmiş izin taleplerini listeleyen bir query
- Takım takvimi read model'i (`team_calendar_view`)
- Kıdem bazlı otomatik izin hakkı hesaplama (`LeavePolicy` aggregate'i)
- Entegrasyon testleri (Testcontainers ile gerçek MongoDB'ye karşı)
- Refresh token / token yenileme akışı
