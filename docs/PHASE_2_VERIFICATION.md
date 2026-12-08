# Phase 2 — Tooth Fairy yerel MVP doğrulama raporu

Tarih: **7 Aralık 2026, Europe/Istanbul**. Kapsam: onaylı Phase 2, 2A–2I. Bu rapor gerçek yerel uygulama ve çalıştırılmış kontrolleri anlatır; bulut projesinin tamamlandığı anlamına gelmez.

## 1. Yönetici özeti

Tooth Fairy artık yalnızca Phase 0 bağlantı ekranından oluşmuyor. Türkçe Angular uygulaması; gerçek ASP.NET Core API, kalıcı SQLite verisi, yerel kullanıcı oturumları, yönetici paneli, hasta/uyarı/randevu/işlem/hoca kontrolü/kota/hatırlatıcı ekranları ve özel yerel görsellerle çalışıyor. Ana giriş `https://localhost:4200`; eski teknik kontrol `/foundation` adresinde korunuyor.

Başlangıç hesapları güvenli mekanizmayla oluşturuldu. Sahibin çalışma alanına otomatik klinik demo verisi eklenmedi. Otomatik testlerde yalnızca ayrı geçici hesaplar, rastgele test parolaları ve sentetik kayıtlar kullanıldı. **Gerçek bulut altyapısı, dağıtım, commit veya push yapılmadı.**

## 2. Tamamlanan iç kilometre taşları

| Aşama | Teslim edilen sonuç | Doğrulama |
| --- | --- | --- |
| 2A | Kalıcı SQLite, alan kuralları, indeksler, sahiplik ve işlem sınırı | PersistenceTests, API kuralları |
| 2B | Yerel kimlik, oturum, güvenli ilk kurulum, yönetici işlemleri | IdentityTests, SecurityMatrixTests, BoundaryTests |
| 2C | Türkçe beyaz/turkuaz kabuk, özgün SVG kimliği, rol menüleri | Bileşen ve gerçek tarayıcı testleri |
| 2D | Hasta profili, arşiv, yedi uyarı kategorisi, geçmiş ve sayım | PatientWarningTests, uyarı bileşeni, tarayıcı akışı |
| 2E | Gün/hafta/ay randevuları, çakışma ve hatırlatıcılar | AppointmentReminderTests, saat sınırları |
| 2F | İşlem/FDI şeması, hoca kontrolü ve döngü geçmişi | ProcedureReviewTests, klavye/bileşen testleri |
| 2G | Türetilmiş kota ve dashboard verileri | QuotaDashboardTests, dolu/boş dashboard |
| 2H | Gerçek yerel yükleme, özel erişim ve küçük görsel | AttachmentTests, silme sırasında işleme yarışı |
| 2I | Tam iş akışı, ekran görüntüleri, düzeltmeler ve belgeler | Aşağıdaki sonuçlar ve 97 senaryoluk matris |

Her aşamada ilgili testler çalıştırıldı; son birleşik regresyon aşağıda ayrıca kaydedildi. Başlangıçtaki 5 backend, 3 frontend ve 2 tarayıcı testi korundu; yalnızca ürünün Türkçe başlığı/etiketleri ve HTTPS adresine ilişkin beklentiler güncellendi.

## 3. Uygulanan özellikler

Hasta oluşturma/düzenleme/arama/filtreleme/arşiv/geri yükleme, manuel uyarı oluşturma ve geçmişi koruyarak geri çekme; randevu planlama ve durumları; tek/çok diş veya tüm ağız işlemleri; bağımsız hoca kontrolü; hesaplanan kotalar; kalıcı okunma/kapatma durumlu hatırlatıcılar; kategori ve varsayılan ayarlar; özel görseller uygulandı. Hiçbir özellik tıbbi teşhis, öneri veya hastaya otomatik mesaj üretmiyor.

## 4. Ekranlar ve gezinme

Ortodontist: **Genel Bakış, Randevular, Hastalar, İşlemler, Hoca Kontrolü, Kota Takibi, Hatırlatıcılar, Ayarlar**. Yönetici: ayrı Genel Bakış, Kullanıcı Yönetimi ve Ayarlar. Ortak giriş, şifre değiştirme, çıkış, bildirim zili/paneli, mobil menü ve bağlam başlıkları mevcut. Hasta profili ilgili kayıtları sekmelerde gösteriyor. Yükleniyor/boş/hata/başarı durumları var; başarısız dashboard isteği sahte sıfırlar göstermiyor.

## 5. Veri kalıcılığı

`.local/tooth-fairy.db` gerçek SQLite veritabanıdır. Kimlik dizini ile kullanıcı bölümleri ayrıdır. Sürüm 1 şema, `(owner,kind,id)` anahtarı; kullanıcı adı, çocuk kayıt, kategori ve randevu indeksleri kullanır. WAL, tam senkron kayıt ve anında yazma işlemleri yerel eşzamanlılığı kontrol eder. `IDocumentStore` / `IStoreTransaction` uygulama sınırları gelecekte farklı adaptöre izin verir; Cosmos işlemleri ayrıca tasarlanıp test edilecektir.

UTC zamanlar, İstanbul gösterimi, ETag ve 24 saatlik tekrar anahtarları uygulanmıştır. Sayım tüm aktif uyarı kayıtlarından gelir. Kota sayacı düzenlenemez. Gerçek API işlemi kapatılıp aynı veritabanıyla yeniden başlatıldığında oturum, hasta, iki aktif uyarı ve görsel erişimi korundu. Bu, Cosmos kalıcılığına kanıt değildir.

## 6. Yerel kimlik doğrulama

ASP.NET Core Identity'nin adaptif PasswordHasher uygulaması; NFC/Türkçe kullanıcı adı normalizasyonu ve atomik benzersizlik; Secure/HttpOnly/SameSite çerez; sunucuda hash'lenmiş rastgele oturum; 30 dakika hareketsizlik/8 saat mutlak sınır; kalıcı deneme sınırı ve 15 dakika kilit; CSRF/Origin; şifre değişikliği/sıfırlama ve oturum sürümü iptali uygulandı. Beş hatalı şifre kanıtı da kilit ve oturum iptaline yol açar.

Yerel zayıf geçici başlangıç parolaları yalnızca Development başlatıcısında kullanılabilir. Normal yeni/sıfırlanan/değiştirilen parolalar güçlü politika ister. Production yerel adaptör ayarıyla açılmayı reddeder. Microsoft seçeneği açıkça yapılandırılmamış durumdadır; başarılı Entra girişi taklit edilmez. Ayrıntı: [AUTHENTICATION_SECURITY.md](AUTHENTICATION_SECURITY.md).

## 7. Yönetici özellikleri

Toplam/aktif/pasif kullanıcı sayıları; güvenli arama/filtre/sayfalama; yeni ortodontist; ad/kullanıcı adı düzenleme; geçici parola sıfırlama; hesap kapatma/açma; kendi şifresini değiştirme ve çıkış mevcut. Yeni hesabın çalışma alanı boştur. Yeni/sıfırlanan geçici parola 24 saat geçerlidir, sonraki erişim zorunlu değişim akışına sınırlandırılır. Son aktif yönetici kapatılamaz. Güvenlik olayları klinik içerik/parola olmadan kaydedilir.

## 8. İzolasyon ve güvenlik doğrulaması

API testleri hastalar, randevular, işlemler, uyarılar, inceleme/geçmiş, kotalar, hatırlatıcılar, özel dosyalar, dashboard ve ayar/kategorilerde sunucu sahipliğini doğrular. Diğer ortodontistin bilinen kayıtları 404; yöneticinin klinik uçları 403 döndürür. Sahte rol/owner alanları, bilinmeyen alanlar ve eksik/null zorunlu girdiler reddedilir. Hesap kapatıldıktan sonra önceki oturumla görsel okunamaz; tekrar açmak eski oturumu geçerli yapmaz.

Gizli veri taraması, çalışma ağacı ve sahip parolalarının düz metin bulunmaması için ayrıca yapılır. Gitleaks taraması yerel veritabanını güvenli kabul eden bir sağlık verisi denetimi değildir; `.local` bilerek Git dışında tutulur. Disk/Windows hesabı korunmalıdır. Otomatik testlerde gerçek sahip parolaları kullanılmaz.

## 9. Hasta uyarıları

Yedi onaylı kategori, Diğer için özel neden, isteğe bağlı not ve geri çekme nedeni desteklenir. 3 uyarı → 1 geri çekme → **2 aktif uyarı** gerçek tarayıcıda doğrulandı. Geri çekilen kayıt kaybolmaz. Eşzamanlı tekrarlar çift azaltma yapmaz; değiştirilmiş tekrar içeriği 409 verir. 28 uyarılık geçmiş birden çok sayfada eksiksiz okundu. Filtre/sıralama toplam sonuç kümesine uygulanır; değişen revizyonda eski sayfa bağlantısı reddedilir.

Ortak hasta adı bileşeni 9px, `#DC2626` dolu daireler kullanır. 0/1/2/3/5/6/8 örnekleri; beş daire + doğru `+N`; tam sayı etiketleri; odak/hover açıklaması ve Escape kontrol edildi. Paylaşılan revizyon daha eski yanıtın güncel sayımı bozmasını engeller. Gelmedi/işlem tamamlandı gibi olaylar otomatik uyarı üretmez.

## 10. Odontogram

Özgün SVG diş şekilleri, kesici/köpek/küçük azı/büyük azı ayrımı ve doğru üst/alt yönlendirme kullanır. Üst sıra **18–11, 21–28**; alt sıra **48–41, 31–38**. 32 benzersiz FDI dişi, tek/çok seçim, numara etiketleri, seçimi kaldırma/temizleme, tüm ağız, işlemle ilişki ve geçmiş filtresi var. Oklar/Home/End odağı taşır; Enter/Space seçim yapar. Seçim ve klavye odağı farklı görselleştirilir. Küçük ekranlarda şema kendi alanında yatay kayar.

## 11. Hoca kontrolü

“Hocaya gösterilecek” bağımsız bir inceleme döngüsü açar. Tekrar etkinleştirme aynı bekleyen kaydı çoğaltmaz. Kapatma talebi geri çeker; “Gösterildi” zaman/not kaydeder. Yeniden işaretleme yeni döngü başlatır, eski gösterildi komutu yeni döngüyü kapatamaz. İşlem/randevu durumu bu kaydı otomatik değiştirmez. Ekran, durumu ortodontistin kendi kaydı olarak ifade eder; bağımsız hoca onayı iddia etmez.

## 12. Kota hesaplaması

Kategori ve İstanbul tarih aralığına uyan **güncel tamamlanmış benzersiz işlem** sayılır. Çok diş tek işlemdir. Başlangıç 00:00 ve son gün 23:59:59 dahil; ertesi gün hariçtir. İptal/geri alma hesaplamayı azaltır, tekrar tamamlama çift saymaz. Gerçek sayı korunur; çubuk en fazla %100, kalan en az sıfırdır. Arşiv, ilgili etkin hatırlatıcıyı kaldırır; geri yükleme önceki kapatma durumunu korur.

## 13. Randevu ve hatırlatıcılar

Yalnızca planlı randevular yarı açık `[başlangıç,bitiş)` aralığıyla yer tutar. Komşu saatler kabul edilir; aynı anda iki çakışan isteğin biri başarılıdır. Başarısız yeniden planlama önceki saati korur. Gece yarısını geçen randevu ilgili iki tarihte aralık kesişimiyle bulunur. İptal edilen saatin yeniden kullanılması ve erken tamamlandı/gelmedi engelleri test edildi.

Test edilebilir saatle 24 saat/1 saat eşikleri, en yakın uygun hatırlatıcı, randevu revizyonu, süresi geçen randevu, bekleyen kontrol ve yaklaşan/geçen kota son tarihi doğrulandı. Kalıcı okunma/kapatma ve tekrar önleme mevcut. Uygulama açılışı/yenilemesiyle hesaplanır; kapalı uygulamada push/SMS/e-posta vaadi yoktur.

## 14. Görsel işleme

JPEG/PNG içeriği gerçekten çözümlenir; sahte MIME, bozuk/hareketli içerik, 5.000.001 bayt, 8192 sınırını aşan eksen ve piksel sınırı reddedilir. Yerel SkiaSharp yön düzeltme, beyaz zemin ve en fazla 512px JPEG küçük görsel üretir; kaynağın EXIF verisini kopyalamaz. Gerçek sentetik dosyada küçük görselin okunabildiği doğrulandı. Silme sırasında işlem tamamlanırsa tombstone hazır duruma geri dönmeyi engeller ve dosyalar temizlenir.

Dosyalar `wwwroot` altında değildir. Sahip, aktif oturum ve hazır durum her yeni okumada kontrol edilir. 20/hasta, 100/çalışma alanı, 50/gün rezervasyon ve iki eşzamanlı işleme sınırı vardır. Ekran **yerel işleme** der. S3, ObjectCreated, Lambda, sürümlü imzalı URL ve gerçek AWS sonucu doğrulanmadı. Lisanslar [MIT](licenses/SkiaSharp-LICENSE.txt) ve [native bildirimler](licenses/Skia-THIRD-PARTY-NOTICES.txt) altında korundu.

## 15. Otomatik test ve kalite sonuçları

Son birleşik doğrulama **15/15 kalite kontrolüyle başarılı** oldu. Otomatik test toplamı **97: 75 backend + 17 frontend + 5 tarayıcı**, başarısız/atlanan test yok. Son görsel düzeltmeden sonra frontend lint/build ve beş tarayıcı testi ayrıca yeniden geçti (40,1 saniye). Üretim frontend paketi 498,28 kB, tahmini aktarım 119,60 kB; backend Release build 0 uyarı/0 hata.

| Kontrol | Sonuç |
| --- | --- |
| Backend xUnit | 75/75 geçti, 14 saniye |
| Frontend Vitest | 17/17 geçti, 6 test dosyası |
| Gerçek Chromium / Playwright | 5/5 geçti; birleşik koşum 49,9 saniye, son UI tekrarı 40,1 saniye |
| Korunan temel testler | 5 backend + 3 frontend + 2 tarayıcı = 10 |
| Lint, üretim build, kilitli restore | Geçti; API + test + ayrı yerel operatör projesi derlendi |
| npm / NuGet güvenlik taraması | npm 0 açık; NuGet 3 projede transitif dahil 0 raporlanan açık |
| Canlı sağlık testi | Gerçek API, 5081, orijinal JSON |
| Terraform | Dört kök; yalnızca `fmt`, `init -backend=false`, `validate` |
| Gitleaks / actionlint / belge bağları | Kaynak taraması geçti; actionlint çıkış 0; 151 yerel bağ, 0 kırık |

Gerçek komutlar:

```powershell
./scripts/Validate.ps1
. ./scripts/Use-LocalTools.ps1
dotnet test backend/CloudProject.slnx -c Release
npm.cmd --prefix frontend test
npm.cmd --prefix frontend run test:e2e
./.tools/actionlint/actionlint.exe .github/workflows/ci.yml
dotnet list backend/CloudProject.slnx package --vulnerable --include-transitive --format json
```

Windows PowerShell, yönlendirilmiş native stderr uyarılarını hata nesnesi olarak temsil edebildiğinden validator native araçları çıkış koduyla değerlendirir. Bu düzeltme testleri atlamaz; sıfır olmayan kodlar başarısızlık sayılır. Önceki başarısız koşumlar son başarılı sonuç gibi sunulmaz.

## 16. Gerçek tarayıcı sonuçları

Playwright, gerçek Angular proxy ve gerçek HTTPS .NET API ile çalıştı. İlk iki test orijinal canlı health ve hata/tekrar davranışını korur. Tam iş akışı: yönetici girişi → yeni ortodontist → zorunlu parola değişimi → boş alan → hasta → üç uyarı → bir geri çekme → randevu → kota → iki dişli işlem → hoca kontrolü/gösterildi → tamamlama/%100 kota → sentetik yükleme/küçük görsel → **gerçek API süreç yeniden başlatma** → kalıcılık → diğer hekim 404 / yönetici 403.

Duyarlı testler on ekranı dört boyutta yakalar ve sayfa yatay taşmasını ölçer. Ek test dashboard hatası/yeniden deneme, hızlı işlem bağlantısı, diş klavyesi, diyalog/menü odak dönüşü, uyarı tooltip/tap ve harici ağ isteği olmamasını denetler. Sunucu veya veritabanı taklidiyle tam akış başarılı gösterilmedi.

## 17. Duyarlı arayüz ve görsel inceleme

**1920×1080, 1366×768, 768×1024, 390×844** boyutları kullanıldı; takvim ve diş şeması gerektiğinde kendi alanında kayar. 375/768/1440 CSS pikselde klavye testi ve 720×450 dar alan kontrolü de var. Bunlar gerçek tarayıcı %200 zoom veya ekran okuyucu insan testinin yerine geçmez.

Gerçek PNG görüntüleri görüntü aracıyla incelendi: giriş, dolu dashboard, mobil dashboard, hasta listesi/profili, uyarı geçmişi, odontogram, masaüstü/mobil takvim, hoca kontrolü, kotalar ve yönetici listesi. Dolu dashboard'un gecikmeli veritabanı okuması, geçici parola yönlendirme döngüsü, UTF-8 başlangıç girdisi, mobil çıkış etiketi ve menü odağı sorunları bulunup düzeltildi. Hasta profil başlığı güçlendirildi; takvimde adların harf harf kırılması giderildi, işlem/randevu formları ilk veriler yüklenmeden açılmaz hale getirildi. Bu son değişikliklerden sonra ekran görüntüleri ve tarayıcı testleri yenilendi.

Seçili ana renk çiftlerinin hesaplanan kontrastı: ana metin/beyaz **12,08:1**, ikincil metin/beyaz **4,76:1**, beyaz/koyu turkuaz buton **5,47:1**, kırmızı/beyaz **4,83:1**. Bu ölçüm tüm DOM öğelerini kapsayan otomatik kontrast taraması veya tam WCAG sertifikası değildir; manuel erişilebilirlik kapısı korunmuştur.

## 18. Kabul senaryosu izlenebilirliği

97 özgün senaryo korunup tek tek [matriste](ACCEPTANCE_CRITERIA.md#phase-2-local-execution-matrix) sınıflandırıldı: **81 PASSED (yerel kapsam), 13 DEFERRED TO CLOUD PHASE, 3 BLOCKED, 0 FAILED**. PASSED, bulut varyantının geçtiği anlamına gelmez. Yerel adaptasyonlar açıkça yazıldı.

BLOCKED: AC-TOOTH-04, AC-UI-02, AC-WARN-14 için gerçek ekran okuyucu/yüksek tarayıcı zoom insan doğrulaması. Otomatik klavye/etiket/odak/duyarlı testler geçtiği halde bu manuel kısmı tamamlanmış sayılmadı. Entra eşleme, AWS olay/sürümlü erişim ve altı gerçek bulut senaryosu sonraki faza bırakıldı. **97 senaryo sayısı ile otomatik test sayısı farklı ölçümlerdir.**

## 19. Kanıt dosyaları

- `.cache/phase2/validation.log`: son tüm kalite kapısı çıktısı; yerel/ignored.
- `.cache/phase2/screenshots/`: `login`, `dashboard`, `patients`, `profile`, `warnings`, `odontogram`, `calendar`, `reviews`, `quotas`, `admin` × `1920`, `1366`, `768`, `390`: toplam 40 PNG. Tümü sentetiktir.
- `.cache/phase2/gitleaks.json`, `nuget-audit.json`: redakte tarama ve bağımlılık raporu.
- `.cache/phase2/final-audit.json`: 151 bağ/97 senaryo sayımı, sahip parolası kaynak eşleşmesi 0, iki başlangıç hesabı ve boş klinik alan, seçili renk ölçümleri.
- `.cache/phase2/live-login.png`: normal sahibin çalışma alanında, giriş yapmadan canlı login sayfası; API health 200 ve anonim klinik istek 401 ayrıca doğrulandı.
- `.cache/e2e-*/`: izole tarayıcı veritabanları ve sentetik dosyalar; teslim/commit edilmez.
- [Backend testleri](../backend/CloudProject.Api.Tests), [tarayıcı akışı](../tests/e2e/mvp.spec.ts), [frontend](../frontend/src/app): yeniden üretilebilir kaynak kanıtı.

Otomatik hata DOM dökümleri sentetik test parolası alanlarını içerebilir; `.cache` Git dışında tutulur. Gerçek hesapla kayıt/trace/screenshot testi çalıştırılmadı. Görselleri incelemek için PNG dosyaları doğrudan açılabilir; bu dosyalar CI'da yayımlanmadı.

## 20. Kalan zorunlu bulut entegrasyonları

Gerçek Entra kayıtları/MSAL/token-scope doğrulaması ve açık hesap bağlama; Cosmos adaptörü/Strong kimlik okumaları/işlem korumaları; Azure barındırma ve Key Vault; özel S3/ObjectCreated/Lambda/trusted sonuç ve Secrets Manager; GA4 onaylı parametresiz olay ve ağ gizlilik kanıtı; Terraform Blob/S3 remote state/locking; GitHub OIDC plan/deploy; maliyet ve gerçek uçtan uca gösterim eksiktir. Hiçbiri yerel sonuçla VERIFIED yapılmadı.

## 21. Bilinen sınırlar ve kalan manuel kontroller

Uygulama Development/loopback içindir; public production kurulumuna hazır diye sunulmaz. SQLite tam küme projeksiyonları bu akademik ölçek için uygundur; büyük veri ve Cosmos RU performansı doğrulanmadı. Yerel veriler/key ring uygulama tarafından diskte şifrelenmez. Self-signed localhost sertifikası ilk ziyaret uyarısı verir ve üç ay sonra yenilenmelidir. Açılmış bir görsel akışı veya önceden alınmış byte hesabı kapatarak geri çekilemez.

Gerçek ekran okuyucu, gerçek browser zoom ve tam kontrast/yardımcı teknoloji denetimi kalan manuel çıkış kapısıdır. Takvim gün/hafta görünümü kompakt gündem sütunlarıdır; sürükle-bırak saat çizelgesi eklenmedi. Hasta geçmişi ilgili sekmelere bölünmüştür. Tek yönetici parolasının kaybı için herkese açık kurtarma yoktur; kilit süresi beklenebilir, parolanın kaybında ayrı onaylı operatör akışı gerekir. Yerel dosya işleme AWS olay kuyruğu değildir; antivirüs veya tıbbi değerlendirme yapmaz. Sunucuya ait olmayan kaynak/önceden başlamış akış hataları genel Türkçe mesaj verir; gerçek hasta verisi kullanılmamalıdır.

## 22. Tam yerel başlatma talimatı

Bu çalışma alanında araçlar, bağımlılıklar, sertifika ve başlangıç hesapları hazırdır:

```powershell
./scripts/Start-Local.ps1
```

Tarayıcı: **https://localhost:4200**. Gerekirse yalnızca localhost sertifika istisnasını kabul edin. Durdurma: `./scripts/Stop-Local.ps1`. Ayrı terminaller: `Start-Backend.ps1`, `Start-Frontend.ps1`. Yeni makinede önce `Install-LocalTools.ps1`, `Install-Dependencies.ps1`, ardından güvenli hesap başlatma kullanılır. Ayrıntı: [LOCAL_USER_GUIDE.md](LOCAL_USER_GUIDE.md).

Teslimde iki yerel sunucu arka planda başlatıldı ve gerçek tarayıcıda login ekranı doğrulandı. Sahip parolasıyla otomatik oturum açılmadı. Türkçe PowerShell betikleri Windows PowerShell 5 uyumluluğu için UTF-8 BOM ile kaydedildi; sistem kod sayfası değiştirilmedi.

İsteğe bağlı demo: `./scripts/Initialize-DemoData.ps1`; hedef kullanıcı sorulur. Demo otomatik eklenmedi. Güvenli demo sıfırlama: `./scripts/Reset-DemoData.ps1`; hedef/ifade onayı ve ek kayıt kontrolü vardır. Bu komut genel veri silme değildir.

## 23. Güvenli başlangıç hesapları

`<owner-clinician>` Ortodontist ve `<owner-admin>` Yönetici olarak başlatıldı. Önceden verilen parolalar yalnızca bellekten güvenli yönlendirilmiş girdiye aktarıldı; komut satırı veya kaynak dosyasına yazılmadı. SQLite'a yalnızca adaptif hash'ler kaydedildi. Görünen ad/kullanıcı adlarının Türkçe karakterleri ayrı güvenli metadata kontrolüyle doğrulandı. Yeniden çalıştırma parolaları değiştirmez:

```powershell
./scripts/Initialize-LocalAccounts.ps1
```

Boş dizinde maskeleme ve tekrar doğrulaması ister. Mevcut kurulumda değişiklik yapmadan döner. Buluta geçmeden güçlü yeni parolalar ve ayrı üretim yapılandırması zorunludur. Kullanıcıdan parolaları tekrar sohbete göndermesi istenmedi.

## 24. Git ve yürütme sınırları

Dal `main`; repository henüz ilk commit'e sahip değil. Kaynak/belgeler untracked durumdadır; mevcut başlangıç yapısı korunmuştur. `.local`, `.cache`, `.tools`, bağımlılık/build çıktıları ignore edilir. Remote değiştirilmedi. **Commit, push, merge, geçmiş yeniden yazma yapılmadı. Terraform apply/destroy, gerçek dağıtım, ücretli kaynak veya hesap planı değişikliği yapılmadı.** Mevcut bütçeler yeniden oluşturulmadı; bu fazda hesaplar/bütçeler bağımsız incelenmedi. Boş Git geçmişi nedeniyle history taraması açıkça SKIP; kaynak taraması ayrı çalıştırılır.

## 25. Önerilen Phase 3 kapsamı ve durma noktası

Önce hesap/bütçe/free-tier/bölge/izin ve güncel fiyat kanıtlarını doğrulayın; ardından küçük ve somut Terraform planı, state bootstrap/migration/locking ile Entra/iki bulut/iki secret store tasarımını onaya sunun. Yerel adaptörler gerçek Cosmos/S3/Entra kanıtının yerine geçmez. Mevcut kurs son tarihi için gerçek bulut gösterimi, maliyet ve video zamanı ayrıca ayrılmalıdır. **Phase 3'e geçilmedi; Phase 2 sınırında duruldu.**
