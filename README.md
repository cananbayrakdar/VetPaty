# VetPaty 🐾 Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| | |
|---|---|
| **Öğrenci No** | b241200070 |
| **Ad Soyad** | Canan Bayrakdar |
| **Ders** | Web Programlama (2026–2027 Güz) |
| **Ders Grubu** | A |
| **GitHub** | https://github.com/cananbayrakdar/VetPaty |

## İçindekiler

1. [Projenin Tanıtımı](#projenin-tanıtımı)
2. [Kurulum](#kurulum)
3. [Demo Hesapları](#demo-hesapları)
4. [Mimari](#mimari)
5. [Veritabanı Modeli](#veritabanı-modeli)
6. [Ekran Görüntüleri](#ekran-görüntüleri)
7. [REST API](#rest-api)
8. [MCP Sunucusu](#mcp-sunucusu)

## Projenin Tanıtımı

VetPaty, bir veteriner kliniğinin randevu ve hasta takibini yürüten bir ASP.NET Core MVC uygulamasıdır. Web sayfalarının yanında bir **REST API** ve bir **MCP (Model Context Protocol) sunucusu** içerir. Böylece bir yapay zekâ asistanı "Pamuk'un bir sonraki aşısı ne zaman?" sorusunu doğrudan bu uygulamadan yanıtlayabilir.

### Rollere göre özellikler

| Rol | Yapabildikleri |
|---|---|
| **Ziyaretçi** | Hizmetleri, ücretleri ve veterinerleri görür (uzmanlığa göre süzer), üye olur |
| **Üye** | Hayvanlarını fotoğrafla kaydeder; aşı geçmişini ve yaklaşan aşıları görür; hizmet, veteriner ve saat seçip randevu alır; bekleyen randevusunu düzenler, başlamadan iptal eder; muayene notunu okur; yapay zekâ asistanı için token üretir |
| **Veteriner** | Yalnızca kendi randevularını onaylar, reddeder, tamamlar ve muayene notu yazar; tüm hastaları görür, aşı kaydı tutar |
| **Admin** | Hizmet, uzmanlık, veteriner, mesai, izin, klinik ayarları ve kullanıcıları yönetir; tüm randevuları süzer ve yönetir; hizmet bazında ciro raporunu görür |

### Öne çıkanlar

- **Randevu uygunluğu:** klinik saatleri, veterinerin mesaisi ve izni, önceki randevular ve **hizmetin süresi** birlikte hesaplanır. Uygun olmayan saatin nedeni yazar.
- **Eşzamanlılık:** aynı saate aynı anda birden fazla istek gelirse yalnızca biri kaydedilir (SQL Server `sp_getapplock`).
- **Onay mekanizması:** randevu "Bekliyor" oluşur; veteriner veya Admin onaylar ya da reddeder.
- **Veri gizliliği:** adres çubuğunda Id değiştirerek başkasının hayvanına veya randevusuna ulaşılamaz; cevap 404'tür.

### Kullanılan teknolojiler

ASP.NET Core MVC (.NET 10) · C# · SQL Server LocalDB · Entity Framework Core (Code First, Migrations) · LINQ · ASP.NET Core Identity · ModelContextProtocol.AspNetCore · OpenAPI + Scalar · Bootstrap 5 · HTML5 · CSS3 · JavaScript / jQuery · Chart.js

## Kurulum

**Gereksinimler:** Windows, [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), SQL Server LocalDB (Visual Studio veya SQL Server Express ile gelir).

```powershell
git clone https://github.com/cananbayrakdar/VetPaty.git
cd VetPaty
dotnet restore                            # paketleri indirir
dotnet tool install --global dotnet-ef    # daha önce kurulmadıysa
dotnet ef database update                 # veritabanını ve başlangıç verilerini oluşturur
dotnet run                                # http://localhost:5155
```

Uygulama ilk açılışta rolleri ve aşağıdaki demo hesaplarını kendisi ekler. Bağlantı dizesi Windows kimlik doğrulaması kullanır, parola içermez.

> **LocalDB başlamazsa:** `sqllocaldb delete MSSQLLocalDB`, ardından `sqllocaldb create MSSQLLocalDB`. Bu işlem o örnekteki veritabanlarını siler; sonra `dotnet ef database update` yeniden çalıştırılır.

## Demo Hesapları

| Rol | E-posta | Parola |
|---|---|---|
| Admin | `b241200070@sakarya.edu.tr` | `sau` |
| Veteriner | `elif@vetpaty.example` | `Veteriner123!` |
| Veteriner | `mert@vetpaty.example` | `Veteriner123!` |
| Veteriner | `zeynep@vetpaty.example` | `Veteriner123!` |
| Üye | `uye@vetpaty.example` | `DemoUye123!` |

## Mimari

Web sayfaları, REST API ve MCP araçları **aynı servis katmanını** çağırır. İş kuralları yalnızca servislerde yazılıdır; randevu web formundan da, API'den de, yapay zekâ asistanından da gelse aynı kurallardan geçer.

```mermaid
flowchart LR
    T[Tarayıcı] -->|cookie| MVC[MVC Controller + Razor]
    T -->|cookie, AJAX| API[API Controller]
    D[Dış istemci] -->|Bearer token| API
    A[Yapay zekâ asistanı] -->|Bearer token| MCP[MCP araçları]
    MVC --> S[Servis katmanı<br/>iş kuralları ve sahiplik]
    API --> S
    MCP --> S
    S --> EF[EF Core] --> DB[(SQL Server)]
```

| Klasör | İçerik |
|---|---|
| `Controllers/`, `Areas/Admin`, `Areas/Vet` | MVC sayfaları |
| `Api/` | REST API controller'ları |
| `Mcp/` | MCP araçları |
| `Services/` | İş kuralları, sahiplik kontrolü, kilitler |
| `Dtos/` | Form ve API modelleri |
| `Models/Entities`, `Data/` | Veritabanı modeli, Fluent API, seed |
| `Auth/` | Token ile kimlik doğrulama |

## Veritabanı Modeli

Veritabanı EF Core Code First ile oluşturulur. `AspNetUsers`, Identity'nin kullanıcı tablosudur; rol tabloları (`AspNetRoles`, `AspNetUserRoles`) diyagramda sadeleştirilmiştir.

```mermaid
erDiagram
    AspNetUsers ||--o| Veterinarians : "hesabı"
    AspNetUsers ||--o{ Pets : "sahibi"
    AspNetUsers ||--o{ ApiTokens : "üretir"
    AspNetUsers }o--o{ AspNetRoles : "AspNetUserRoles"
    Clinics ||--o{ ClinicWorkingHours : "çalışma saatleri"
    Veterinarians }o--o{ Specialties : "SpecialtyVeterinarian"
    Veterinarians }o--o{ ClinicServices : "ClinicServiceVeterinarian"
    Veterinarians ||--o{ VetAvailabilities : "haftalık mesai"
    Veterinarians ||--o{ VetTimeOffs : "izin"
    Veterinarians ||--o{ Appointments : "bakar"
    Veterinarians |o--o{ VaccineRecords : "uygular"
    PetBreeds |o--o{ Pets : "ırkı"
    Pets ||--o{ VaccineRecords : "aşıları"
    Pets ||--o{ Appointments : "randevuları"
    ClinicServices ||--o{ Appointments : "hizmeti"
    Appointments ||--o| ExaminationNotes : "muayene notu"

    AspNetUsers {
        string Id PK
        string FirstName
        string LastName
        string Email
        string PasswordHash
    }
    AspNetRoles {
        string Id PK
        string Name "Admin, Veterinarian, Member"
    }
    Veterinarians {
        int Id PK
        string UserId FK, UK
        string Bio
        bool IsActive
    }
    Specialties {
        int Id PK
        string Name UK
    }
    ClinicServices {
        int Id PK
        string Name UK
        string Description
        int DurationMinutes
        decimal Price
        bool IsActive
    }
    VetAvailabilities {
        int Id PK
        int VeterinarianId FK
        int DayOfWeek
        time StartTime
        time EndTime
    }
    VetTimeOffs {
        int Id PK
        int VeterinarianId FK
        datetime StartDateTime
        datetime EndDateTime
        string Reason
    }
    PetBreeds {
        int Id PK
        string Species
        string Name
    }
    Pets {
        int Id PK
        string OwnerId FK
        int BreedId FK "boş olabilir"
        string Name
        string Species
        date BirthDate
        decimal Weight
        string PhotoPath
        bool IsActive
    }
    VaccineRecords {
        int Id PK
        int PetId FK
        int VeterinarianId FK "boş olabilir"
        string VaccineName
        date AdministeredDate
        date NextDueDate
        string Notes
    }
    Appointments {
        int Id PK
        int PetId FK
        int VeterinarianId FK
        int ClinicServiceId FK
        datetime StartTime
        datetime EndTime
        int DurationMinutes "randevu anındaki süre"
        decimal Price "randevu anındaki ücret"
        string Status "Pending, Approved, Rejected, Completed, Cancelled"
        string OwnerNote
        string RejectionReason
        datetime CreatedAt
        datetime StatusChangedAt
    }
    ExaminationNotes {
        int Id PK
        int AppointmentId FK, UK
        string Notes
        string Treatment
        datetime CreatedAt
    }
    ApiTokens {
        int Id PK
        string UserId FK
        string Name
        string TokenHash UK "SHA-256"
        datetime CreatedAt
        datetime LastUsedAt
        datetime RevokedAt
    }
    Clinics {
        int Id PK
        string Name
        string Address
        string Phone
        string Email
        string Description
    }
    ClinicWorkingHours {
        int Id PK
        int ClinicId FK
        int DayOfWeek
        time Open
        time Close
        bool IsClosed
    }
```

Süre ve ücret randevuya kopyalanır: hizmetin fiyatı sonradan değişse de eski randevular ve ciro raporu değişmez.

## Ekran Görüntüleri

### Ziyaretçi

| Ana sayfa | Giriş |
|---|---|
| ![Ana sayfa](screenshots/01-ana-sayfa.png) | ![Giriş](screenshots/02-giris.png) |

### Üye

| Hayvanlarım ve aşı uyarıları | Hayvan detayı ve aşı geçmişi |
|---|---|
| ![Hayvanlarım](screenshots/05-hayvanlarim.png) | ![Hayvan detayı](screenshots/06-hayvan-detayi.png) |

| Randevu formu: uygun saatler ve nedenleri | Randevularım |
|---|---|
| ![Randevu formu](screenshots/07-randevu-formu.png) | ![Randevularım](screenshots/08-randevularim.png) |

### Veteriner

| Veteriner paneli | Randevu detayı: onay ve red |
|---|---|
| ![Veteriner paneli](screenshots/10-veteriner-paneli.png) | ![Randevu detayı](screenshots/12-randevu-detayi.png) |

| Hastalar | Mesai ve izin |
|---|---|
| ![Hastalar](screenshots/11-hastalar.png) | ![Mesai ve izin](screenshots/17-mesai-ve-izin.png) |

### Admin

| Admin paneli | Randevu yönetimi |
|---|---|
| ![Admin paneli](screenshots/13-admin-paneli.png) | ![Randevu yönetimi](screenshots/14-randevu-yonetimi.png) |

**Hizmet bazında ciro grafiği:** Admin panelinde, `GET /api/reports/services` ucundan AJAX ile beslenir; tarih aralığı seçilebilir.

![Ciro grafiği](screenshots/19-ciro-grafigi.png)

| Hizmetler | Veterinerler |
|---|---|
| ![Hizmetler](screenshots/15-hizmetler.png) | ![Veterinerler](screenshots/16-veteriner-yonetimi.png) |

## REST API

Geliştirme ortamında deneme sayfası: `http://localhost:5155/scalar`

![Scalar](screenshots/18-scalar.png)

| Uç | Kim | Açıklama | Durum kodları |
|---|---|---|---|
| `GET /api/veterinarians?specialtyId=` | Herkes | Veterinerler; LINQ ile uzmanlığa göre süzme | 200, 400 |
| `GET /api/veterinarians/available?serviceId=&date=` | Herkes | Uygun veterinerler ve saatler, uygun değilse nedeni | 200, 400 |
| `GET /api/pets/{id}/vaccines` | Hayvanın sahibi | Aşı geçmişi ve sıradaki dozlar | 200, 401, 403, 404 |
| `POST /api/appointments` | Üye | Randevu talebi oluşturur | 201, 400, 401, 403, 404, 409 |
| `GET /api/appointments/{id}` | Randevunun sahibi | Tek randevu | 200, 401, 403, 404 |
| `GET /api/reports/services?from=&to=` | Admin | Hizmet bazında randevu sayısı ve ciro | 200, 400, 401, 403 |

- Cevaplarda entity değil **DTO** döner; hatalar `ProblemDetails` biçimindedir.
- Tarayıcı **cookie** ile, dış istemciler **Bearer token** ile tanınır. Token, üyenin "Yapay Zekâ Asistanı" sayfasında üretilir.
- Cookie ile yapılan `POST` isteğinde `RequestVerificationToken` başlığı gerekir (CSRF koruması).

### Örnekler

**Uygun saatler**

```http
GET /api/veterinarians/available?serviceId=1&date=2026-12-21
```

```json
HTTP/1.1 200 OK

[
  {
    "veterinarianId": 1,
    "fullName": "Dr. Elif Yılmaz",
    "reason": null,
    "slots": [
      { "start": "2026-12-21T09:00:00", "end": "2026-12-21T09:30:00", "isAvailable": true, "reason": null },
      { "start": "2026-12-21T09:15:00", "end": "2026-12-21T09:45:00", "isAvailable": false, "reason": "09:30–10:00 arası dolu." }
    ]
  },
  {
    "veterinarianId": 3,
    "fullName": "Dr. Zeynep Demir",
    "reason": "Pazartesi günü çalışmıyor.",
    "slots": []
  }
]
```

**Randevu oluşturma**

```http
POST /api/appointments
Authorization: Bearer vp_...
Content-Type: application/json

{
  "petId": 12,
  "clinicServiceId": 1,
  "veterinarianId": 1,
  "startTime": "2026-12-21T15:00:00",
  "ownerNote": "Son iki gündür iştahsız."
}
```

```json
HTTP/1.1 201 Created
Location: http://localhost:5155/api/appointments/48

{
  "id": 48,
  "petName": "Pamuk",
  "serviceName": "Genel Muayene",
  "veterinarianName": "Dr. Elif Yılmaz",
  "startTime": "2026-12-21T15:00:00",
  "endTime": "2026-12-21T15:30:00",
  "durationMinutes": 30,
  "price": 450.00,
  "status": "Pending"
}
```

Saat doluysa:

```json
HTTP/1.1 409 Conflict

{
  "title": "Conflict",
  "status": 409,
  "detail": "Dr. Elif Yılmaz, 21.12.2026 15:00: 15:00–15:30 arası dolu."
}
```

**Aşı geçmişi**

```http
GET /api/pets/12/vaccines
Authorization: Bearer vp_...
```

```json
HTTP/1.1 200 OK

{
  "petId": 12,
  "petName": "Pamuk",
  "history": [
    { "vaccineName": "Kuduz", "administeredDate": "2026-01-01", "nextDueDate": "2027-01-01", "veterinarianName": "Dr. Elif Yılmaz" }
  ],
  "nextDoses": [
    { "vaccineName": "Kuduz", "dueDate": "2027-01-01", "isOverdue": false }
  ]
}
```

**Hizmet raporu** (Admin oturumuyla)

```http
GET /api/reports/services?from=2026-12-01&to=2026-12-31
```

```json
HTTP/1.1 200 OK

[
  { "serviceId": 6, "serviceName": "Küçük Cerrahi", "appointmentCount": 1, "completedCount": 1, "revenue": 1800.00 },
  { "serviceId": 1, "serviceName": "Genel Muayene", "appointmentCount": 3, "completedCount": 1, "revenue": 450.00 }
]
```

`appointmentCount` iptal ve reddedilenleri saymaz; `revenue` yalnızca tamamlanan randevuların ücretidir.

## MCP Sunucusu

Adres: `http://localhost:5155/mcp` (Streamable HTTP, stateless)

| Araç | Parametreler | Ne yapar |
|---|---|---|
| `uygun_saatler` | `hizmetId`, `tarih` | Boş randevu saatlerini listeler |
| `asi_takvimi` | `hayvanAdi`, `hayvanId` (isteğe bağlı) | Kullanıcının kendi hayvanının aşılarını ve sıradaki dozları verir |
| `randevu_olustur` | `hayvanAdi`, `hizmetId`, `veterinerId`, `baslangic`, `not` ve `hayvanId` (isteğe bağlı) | **Veri yazar:** onay bekleyen randevu talebi oluşturur; saat doluysa nedenini söyler |

**Güvenlik**

- `/mcp` yalnızca kişisel token kabul eder; tarayıcı oturumu (cookie) yetmez, token yoksa 401 döner.
- Kullanıcı araç parametresinden değil token'dan belirlenir. Araçlar yalnızca token sahibinin verisini görür.
- Token yalnızca bir kez gösterilir, veritabanında SHA-256 özeti saklanır ve istenince iptal edilir.

### Bağlanma ve MCP Inspector ile deneme

1. `uye@vetpaty.example` ile giriş yapın, menüden **Yapay Zekâ Asistanı** sayfasını açın, token üretip kopyalayın.
2. Inspector'ı başlatın (Node.js 22.23.4+ veya 24.22.1+ gerekir, önerilen 24):

   ```powershell
   npx @modelcontextprotocol/inspector --web --server-url http://localhost:5155/mcp --transport http --header "Authorization: Bearer vp_..."
   ```

3. Açılan sayfada sunucuyu bağlayın, **Tools** sekmesinden aracı seçip **Execute Tool** deyin.

Başka bir MCP istemcisi için örnek ayar (istemciye göre alan adları değişebilir):

```json
{
  "mcpServers": {
    "vetpaty": {
      "type": "http",
      "url": "http://localhost:5155/mcp",
      "headers": { "Authorization": "Bearer vp_..." }
    }
  }
}
```

![Yapay Zekâ Asistanı sayfası](screenshots/09-yapay-zeka-asistani.png)

### MCP Inspector'dan çağrılar

| `uygun_saatler` | `asi_takvimi` |
|---|---|
| ![uygun_saatler](screenshots/mcp-1-uygun-saatler.png) | ![asi_takvimi](screenshots/mcp-2-asi-takvimi.png) |

| `randevu_olustur` (kayıt oluşur) | `randevu_olustur` (saat dolu, nedeni döner) |
|---|---|
| ![randevu_olustur](screenshots/mcp-3-randevu-olustur.png) | ![Çakışma](screenshots/mcp-4-cakisma.png) |
