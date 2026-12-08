# Phase 5 — Doğrulama raporu

8 Aralık 2026. **Phase 5 kapsamı VERIFIED:** kaynak yayını, korumalı Azure/AWS OIDC plan/apply/publish akışı ve izinli GA4 özel olayının gerçek alımı tamamlandı. Phase 6 başlatılmadı ve ayrıca onay gerektirir. Bu sonuç, aşağıda ayrı tutulan tüm proje kabul senaryolarının tamamlandığı anlamına gelmez.

## Canlı GA4 kanıtı

Stream: **Tooth Fairy Web / 16500827521 / G-31NKR4WPM3**. Sahip, Gelişmiş ölçüm ve otomatik ölçümlerin kapalı olduğunu teyit etti; panel ayarı Admin API ile okunmadı. Google Tag Manager kullanılmıyor.

Yayımlanan uygulamada sahip kendi hesabıyla giriş yaptı ve Ayarlar'daki kullanım ölçümü anahtarını kendisi açtı. Gerçek Google isteği **8 Aralık 2026 01:34:17 UTC / 04:34:17 Türkiye saati** gönderildi ve **HTTP 204** aldı. Canlı tarayıcı denetiminin **10 kontrolü geçti**:

| Denetlenen alan | Gerçek gözlem |
| --- | --- |
| Measurement ID ve olay | `tid=G-31NKR4WPM3`, `en=app_action`, `ep.action=dashboard_opened` |
| İzin / reklam | `gcs=G101`, `npa=1`; reklam depolama, kullanıcı verisi ve kişiselleştirme izni kapalı |
| Konum ve başlık | Yalnız public kök URL, boş referrer, sabit `Tooth Fairy` başlığı |
| Kimlikler | Herkes için ortak `cid=1.1`, `sid=1`; uygulama/kullanıcı kimliği yok |
| Hassas içerik | Hasta/klinik veri, kullanıcı adı, token, hassas URL, Cookie veya Authorization başlığı yok; sentetik gizlilik işaretleri gönderilmedi |
| İzin yaşam döngüsü | Girişten ve izinden önce istek yok; izin açılınca geçmiş olay gönderilmedi; izin geri alındıktan sonra yeni istek yok |

**Sahip GA4 Realtime panelinde gerçek alımı doğruladı:** son 30 ve 5 dakikada 1 aktif kullanıcı, `app_action: 1`, `action=dashboard_opened`, ayrıca `first_visit: 1` ve `session_start: 1`. Panel gözleminin ayrı saati paylaşılmadı; yukarıdaki zaman ağ kaydına aittir. Bu panel kanıtı sahibin teyididir, otomatik panel denetimi değildir.

İstek üzerindeki `_fv=1` / `_ss=1` işaretleri ve panelde görülen `first_visit` / `session_start` ayrı kaydedildi. Bunlar GA4'ün ilk ziyaret/oturum kayıtlarıdır; tarayıcıda ayrıca `page_view` veya Enhanced Measurement olayı gönderildiği gözlenmedi. Otomatik ölçümler açılmadı, gizlilik ayarları gevşetilmedi ve üretimde `debug_mode` etkinleştirilmedi. Ortak client/session değerleri nedeniyle kullanıcı ve oturum sayıları anlamlı değildir; kullanım amacı toplam genel olay sayısıdır.

İlk “veri yok” sonucu, olay gönderilmeden duran belirsiz test menü seçicisiyle uyumluydu. Yalnız test seçicisi düzeltildi; başarılı yeniden denemenin HTTP kanıtı ve sonraki Realtime teyidi bu eksikliği kapattı. İlk başarısız denemenin kanıtı korundu.

Google normal ağ/tarayıcı bağlantı metadatasını almaya devam eder. Boş aynı-origin analitik iframe'i DOM içeriğini ayırır; ayrı bir origin güvenlik sınırı veya yasal anonimlik garantisi değildir. [Tasarım ve sınırlar](ANALYTICS_PLAN.md).

## CI/CD, OIDC ve yayın

Canlı uygulama sürümü: **`4b12440cb976e57271f675d68647a73af715df3d`**. Sonraki belge güncellemeleri bu uygulama sürümünü değiştirmez; yeni bir yayın ayrıca kesin commit ve plan incelemesinden geçer.

| Gerçek çalışma | Sonuç |
| --- | --- |
| [PR #1](https://github.com/arik-xlr8/Cloud_Project/pull/1) / [kalite](https://github.com/arik-xlr8/Cloud_Project/actions/runs/47959618710) | Başarılı: 56 frontend, 188 backend, 20 tarayıcı, 17 Terraform, 3 Worker testi; lint/build/dependency audit ve secret taraması |
| [PR salt okunur plan](https://github.com/arik-xlr8/Cloud_Project/actions/runs/47959618716) | Gerçek Azure/AWS plan OIDC kimlikleri doğrulandı; Azure 0, AWS iki Lambda paket güncellemesi |
| Korunan main birleştirmesi | Zorunlu quality/plan kontrolleri atlanmadan yukarıdaki kesin commit birleştirildi |
| [Main kalite](https://github.com/arik-xlr8/Cloud_Project/actions/runs/47960644570) | Aynı kesin commit için başarılı; release bu kalite sonucunu yeniden kullandı |
| [Main yayın öncesi plan](https://github.com/arik-xlr8/Cloud_Project/actions/runs/47960647659) | Sıfır oluşturma/silme/yeniden oluşturma; iki Lambda paket güncellemesi |
| [Korumalı main yayını](https://github.com/arik-xlr8/Cloud_Project/actions/runs/47961471682) | Başarılı: ayrı Azure/AWS apply ve publisher OIDC kimlikleri, eşleşen plan özeti, kilitli apply, iki Lambda paketi ve Angular/GA4 yayını |
| [Yayın sonrası salt okunur plan](https://github.com/arik-xlr8/Cloud_Project/actions/runs/47963202002) | Başarılı: Azure ve AWS için **0 kaynak ve 0 çıktı değişikliği** |

İncelenen main plan özeti: `0ab1e293f64a1f06011eb31db8ccdecbab62938494a73f1c3d97859c6695a774`. Apply sırasında yeniden hesaplanan commit/özet tam eşleşti. Sahip production-infrastructure kapısını onayladı; aynı sürümün yayın kapısı mevcut açık yayın izni kapsamında ilerletildi.

Gerçek Azure yayınındaki **27 dosyanın SHA-256 değerleri CI çıktısıyla eşleşti**. Runtime Measurement ID ve CSP doğrulandı; HTTPS API health 200, anonim `/auth/me` ve `/patients` 401/no-store. GA4 testi yeni sürümde gerçek girişle tamamlandı. Önceden doğrulanan Phase 4B klinik/S3/Entra testleri gereksiz yere tekrar edilmedi.

Üç ortam (`terraform-plan`, `production-infrastructure`, `production-deployment`) korumalı; üretim yalnız main. Plan için yalnız açıkça izin verilen branch/PR merge ref'leri kullanılır. OIDC trust değişmez depo/sahip kimlikleri, kesin environment subject ve audience ile sınırlı. Kalıcı bulut kimlik bilgisi eklenmedi. Tek sahipli depoda kendi incelemesi açıktır; bağımsız iki kişi onayı iddia edilmez.

Yirmi IAM politika simülasyonu veri/secret erişimini, CI trust değiştirmeyi, state silmeyi ve plan/publisher state yazmayı reddetti. Bunlar simülasyon kanıtıdır; gerçek OIDC kimlik doğrulaması ayrıca yukarıdaki işler içinde gerçekleştirildi. İş başına tek kullanımlık yerel Linux runner kullanıldı; host çalışma alanı/kimlik bilgisi/Docker socket bağlanmadı. Kanıt alındıktan sonra tamamlanan container'lar ve geçici kayıtlar temizlendi. Gelecekteki cloud işi için güvenilen runner yeniden başlatılmalıdır; sürekli açık runner servisi kurulmadı.

İlk CI denemelerindeki Linux checksum, runner .NET dizini ve eksik zip bağımlılığı düzeltildi. AWS sağlayıcısının gerekli `lambda:GetFunctionCodeSigningConfig` okuması yalnız proje Lambda metadata politikalarına eklendi. Sağlayıcı sürümleri değiştirilmedi; hatalı denemelerin özel kayıtları saklandı.

## Koruma, test ve yayın denetimi

- Dört state lineage ve önceki tüm kaynak ID'leri yayın sonrasında aynı. Kaynak sayıları: Azure uygulama 10→27, AWS uygulama 27→27, Azure bootstrap 6→9, AWS bootstrap 7→23; toplam 50→86. Yeni 36 nesne OIDC/kimlik/yetki nesneleridir. Mevcut state firewall korundu.
- HMAC sürüm eşlemesi ve son değişiklik zamanı aynı; değeri okunmadı, secret veya yönetici yeniden başlatılmadı. Mevcut iki AWS runtime rolüne izin sınırı bağlandı.
- 10 ilgili analitik/oturum testi, başarılı CI'daki 56 frontend testinin alt kümesidir; sayıya ikinci kez eklenmez. Belge kapanışı için ek uygulama değişikliği veya yerel tam test tekrarı yapılmadı.
- Son yayın adayı: **291 dosya, 0 varsayılan-kural Gitleaks bulgusu, 0 özel hesap metadata eşleşmesi, 0 hassas yol**; beş Terraform lock dosyası dahil. Yayınlanan Git geçmişinde de varsayılan-kural taraması temiz. Bu, ignored çalışma alanında secret bulunmadığı iddiası değildir.
- Belge kapanışı: 263 yerel bağlantı kontrol edildi, 0 kırık bağlantı; whitespace kontrolü temiz. Public belge PR'si mevcut zorunlu quality/plan kapılarını kullanır.
- State, ham planlar, runtime kimlikleri ve ayrıntılı kanıtlar yalnız özel `.cache/phase5/` altında; public GitHub'a gönderilmedi. Önceki public giriş dosyaları geri alma için korundu; hash'li eski dosyalar silinmedi. Canlı rollback uygulanmadı.

## Maliyet ve kapanış

Yeni ücretli hosting/SKU eklenmedi. IAM/OIDC, standart GA4, public standart Actions ve mevcut yerel runner için ayrı sabit hosting bedeli öngörülmüyor. Mevcut trafik/depolama modelinde sınırlı doğrulama rezervi dahil **7 gün 0,614257 USD**, **30 gün 1,930470 USD**. Bunlar tahmindir, gerçekleşmiş fatura değildir; yoğun kullanım senaryosu ve sınırlar [maliyet raporunda](COST_ESTIMATE.md) geçerlidir. Mevcut iki bütçe uyarısı korunur.

**Karar: Phase 5 için GO / VERIFIED; Phase 6 için onay beklenir.** Fiziksel iPhone Safari, daha geniş klinik kabul/race senaryoları, canlı rollback gösterimi, video ve gecikmeli gerçek fatura kanıtı bu raporda tamamlanmış sayılmaz. DNS, HMAC, yönetici hesabı ve ilgisiz uygulama/UI işlevleri korunmuştur.
