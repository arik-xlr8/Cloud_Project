# Phase 4B — Gerçek bulut yayını ve doğrulama

Tarih: 8 Aralık 2026 (Türkiye). Phase 4B kullanıcı tarafından açıkça onaylandı. Phase 5 onaylanmadı ve başlatılmadı. Phase 4A raporu ve önceki özel kanıtlar korunmuştur.

## Yönetici başlatma engeli: KAPALI

Kullanıcı, `<owner-admin>` kullanıcı adıyla düzeltilmiş Release operator aracının başarıyla tamamlandığını bildirdi: `Approved initialization completed; no credential or key value was printed.` Sonraki salt okunur, güçlü tutarlı DynamoDB sayımı tam bir kullanıcı kaydı gösterdi. HMAC secret sürüm kimlikleri/aşamaları önceki başarılı başlatma sonrasıyla aynı kaldı. Secret değeri okunmadı; secret veya yönetici yeniden oluşturulmadı.

**Kesin neden:** kurulu Windows/.NET konsolunda CP 65001 ile eski `Console.ReadLine()` bayt yolu Türkçe harfleri NUL'a dönüştürüyordu (`arık` → `ar\0k`). Doğrulayıcı bu bozuk girdiyi haklı olarak reddediyordu. Sadece UTF-8 seçmek çözüm değildi; eski kod sayfaları sessiz harf dönüşümü de yapabiliyordu.

**Düzeltme:** etkileşimli Windows konsolu `Encoding.Unicode` üzerinden .NET `ReadConsoleW`/`WriteConsoleW` yolunu kullanıyor; yönlendirilmiş akışlar/diğer işletim sistemleri strict UTF-8 kullanıyor. Önceki encoding kapsam sonunda geri yükleniyor. Kullanıcı adı ve görünen ad, gizli parola girişinden önce doğrulanıyor. NFC, Türkçe büyük/küçük harf eşlemesi, benzersizlik, yasak karakterler ve güçlü parola kuralları korundu; ASCII kısıtı veya indeks göçü yok.

Önceki odaklı doğrulama kanıtları korunmuş, ilgisiz testler yeniden çalıştırılmamıştır:

| Kontrol | Sonuç |
| --- | --- |
| Backend/operator Unicode ve başlatma regresyonları | 67 geçti |
| Angular giriş/admin form regresyonları | 12 geçti |
| Windows konsolu: 6 ad × 5 kod sayfası | 30/30 geçti |
| Release operator derlemesi | 0 hata, 0 uyarı |
| Değişen kaynaklarda secret taraması | 0 bulgu |

İstenen adlar: `arık`, `gözler`, `çağrı`, `ışık`, `şükrü`, `özge`. HTTP oluşturma/düzenleme/giriş, NFC/NFD eşdeğerliği, Türkçe I/İ ayrımı, DynamoDB Local kalıcılığı ve eşzamanlı mükerrer kayıt reddi kapsandı. Kanıt: `.cache/phase3b/phase4b-username/`.

## Azure yayını: VERIFIED

- Arayüz: <https://tfweb720a0b85.z16.web.core.windows.net>
- AWS API: <https://b92jhrmo4d.execute-api.eu-north-1.amazonaws.com/api/health>
- 26 dosya, 897.809 bayt; yayın öncesi Gitleaks 0 bulgu. HTTPS üzerinden bütün dosyaların SHA-256 özeti incelenen paketle eşleşti.
- Mevcut Entra CLI oturumu ve yalnız `$web` kapsamındaki rol kullanıldı. Shared Key/SAS/deployment token kullanılmadı. Varlıklar önce, runtime ve index son yüklendi. Hiçbir blob silinmedi.
- Gerçek API ve Entra kimlikleri, bellekte bearer oturumu, boş cookie-origin listesi; GA4 kapalı. CSP yalnız gerekli API/Entra/Stockholm S3 adreslerine izin veriyor.
- Gerekli tek uygulama derleme ayarı: `frontend/angular.json` içindeki `inlineCritical: false`. Böylece `script-src 'self'` ile engellenecek satır içi CSS yükleme scripti üretilmiyor. Minification ve mevcut UI korunuyor.
- Windows PowerShell, Azure CLI ilerleme stderr'ını hata sayınca ilk yayın index aşamasından önce durmuştu. Script gerçek çıkış kodunu denetleyecek şekilde düzeltilip aynı paketle tamamlandı.

**45/45 canlı yayın kontrolü geçti:** dosya bütünlüğü/cache, API health 200, anonim klinik/oturum 401, onaylı/izinsiz origin CORS, 1440 ve 390 piksel Chromium görünümü, taşma/JS/CSP hatası olmaması, anonim tarayıcı depolamasında token olmaması, derin bağlantı yönlendirmeleri ve auth bridge. Blob derin bağlantıları HTTP 404 ile index döndürür; Angular guard çalışır. Bu sağlayıcı sınırlaması önceki tasarımla aynıdır. Fiziksel iPhone/Safari testi yapıldığı iddia edilmez.

Kanıt: `.cache/phase3b/phase4b/public-manifest.json`, `publication.json`, `public-smoke.json`, `login-1440.png`, `login-390.png`. İlk deneme yardımcı script hataları (yanlış health yolu ve mobil display beklentisi) düzeltildikten sonra son koşum 45/45'tir; bulut uygulamasında bu nedenlerle değişiklik yapılmadı.

## Kimlik doğrulamalı AWS kontrolleri: VERIFIED

Sahip, geçici Chromium penceresinde gerçek Azure sitesine `<owner-admin>` ile giriş yaptı. Parola alanı/istek gövdesi okunmadı; başarılı HTTPS yanıtının geçici oturumu yalnız süreç belleğinde kullanıldı. HAR, trace, video, parola, token veya imzalı S3 URL kaydı yok. **31/31 kontrol geçti; test yardımcı aracı 42 API isteği yaptı** (arayüzün kendi istekleri ayrıca aşağıdaki Lambda gözlemlerine dahildir).

| Gerçek bulut akışı | Sonuç |
| --- | --- |
| Azure Angular → AWS login ve yönetici paneli | Başarılı; var olan `<owner-admin>` hesabı kullanıldı |
| Oturum ömrü ve tarayıcı depolaması | 7 günlük mutlak süre; tokenlar local/sessionStorage'da bulunmadı |
| Rol sınırı | Yönetici klinik erişimi 403; Orthodontist admin erişimi 403 |
| Türkçe kimlikler | İki sentetik Türkçe kullanıcı oluşturuldu; Türkçe büyük harfle giriş başarılı |
| Güçlü geçici parola / ilk değişim | İlk değişim zorunlu; değişim eski oturumu 401 ile iptal etti |
| DynamoDB kalıcılığı | Bir hasta oluşturuldu; çıkış ve yeni girişten sonra aynı kayıt okundu |
| Komut güvenliği | Aynı idempotency anahtarı aynı hastayı döndürdü; eski ETag ile yazma reddedildi |
| Kullanıcı veri izolasyonu | Diğer Orthodontist'in hasta/görsel erişimi 404 |
| Özel S3 yükleme | Gerçek tarayıcıdan CORS üzerinden imzalı POST 204 |
| Gerçek S3 → Lambda olayı | Doğrudan Lambda invoke yapılmadan attachment `ready`, provider `aws` |
| Özel orijinal / thumbnail | Yetkili kısa ömürlü linkler 200; imzasız erişim 403 |
| Oturum yenileme ve replay | Eski access token iptal; refresh tekrar kullanımı aileyi iptal etti |
| Çıkış ve devre dışı bırakma | Önceki oturumlar 401; iki test hesabı sonunda pasif |

Bağımsız, güçlü tutarlı DynamoDB sayımları **3 kullanıcı (mevcut admin + 2 pasif test hesabı), test owner bölümünde 1 hasta ve 1 attachment** gösterdi. Kullanıcıların parola/hash içeren belge gövdeleri okunmadı. S3 test alanında **1 orijinal (897 bayt), 1 thumbnail (409 bayt), 0 incoming** gözlendi; incoming temizliği normal işlemci davranışıdır. Sentetik kayıtlar denetim izi olarak korundu; gerçek klinik veri kullanılmadı. Test parolaları yalnız bellekte üretildi ve kalıcı olarak saklanmadı.

CloudWatch REPORT satırları yayın sonrası gözlem penceresinde **70 API çağrısı / 15.066 ms faturalanan toplam süre** ve **1 processor çağrısı / 1.781 ms faturalanan süre** gösterdi. Her fonksiyon için bir cold start görüldü. Processor çalışma süresi 1.436,85 ms idi. Bu, özel nesnenin gerçek olayla işlendiğini destekleyen bağımsız kanıttır. Lambda kod hash/son-değişiklik değerleri preflight ile aynı, HMAC sürüm metadatası da değişmedi.

Kanıt: `.cache/phase3b/phase4b/authenticated-smoke.json`, `postflight-summary.json`, özel DynamoDB sayım ve Lambda REPORT dosyaları. Doğrulama yöneticisinin geçici oturumu test sonunda kapatıldı; mevcut hesap değiştirilmedi.

## Microsoft Entra: VERIFIED

**Bağlama sırasında görülen hata çözüldü:** Sahip `Şifre doğrulanamadı.` mesajından sonra, Tooth Fairy'nin “Mevcut şifre” alanına Microsoft parolasını yazdığını açıkça doğruladı. İlk salt okunur SecurityAudit incelemesindeki iki `password_proof / denied` olayı ve sonraki denemenin `/auth/reauthenticate → 401 / invalid_password` yanıtı bununla uyumludur. Bu alan **Tooth Fairy giriş parolasını** ister; Microsoft parolası yalnız Microsoft'un açılan penceresine girilir. Doğru uygulama parolasıyla aynı endpoint **204**, ardından `/auth/link-entra` **204** döndü. Uygulama kusuru saptanmadı; kod, parola veya güvenlik politikası değiştirilmedi. İlk denemenin zaman aşımı kanıtı korundu.

8 Aralık 2026 saat 02:53'te (Türkiye), sahip Microsoft hesabını mevcut `<owner-admin>` hesabına bağladı ve gerçek Azure arayüzünden **Microsoft ile Giriş Yap** akışını tamamladı. **14/14 Entra kontrolü geçti:**

| Gerçek kontrol | Sonuç |
| --- | --- |
| Mevcut uygulama parolasıyla yakın zamanlı doğrulama ve açık hesap bağlama | Başarılı |
| Gerçek Microsoft oturumu → aynı internal appUserId / Administrator rolü | Başarılı; yeni admin oluşturulmadı |
| Microsoft token + bağlı uygulama oturumu ile `/auth/me` ve admin dashboard | 200 |
| Entra Administrator ile klinik erişim | 403 |
| Microsoft token var, uygulama oturumu eksik | 401 |
| Uygulama oturumu var, Microsoft token eksik | 401 |
| Tokenların localStorage/sessionStorage'da bulunmaması | Geçti |
| Entra oturum yenileme, eski access token iptali, yeni oturum erişimi | 200 / 401 / 200 |
| Çıkış ve ardından aynı oturumla erişim | 204 / 401 |

Backend gerçek tokenı mevcut issuer/audience/imza/scope doğrulayıcısından geçirdi; bu test yeni bir sahte JWT veya e-posta eşlemesi kullanmadı. Entra kaynağı, Graph izni veya uygulama sırrı oluşturulmadı/değiştirilmedi. Sadece sahibin açık seçimiyle mevcut uygulama hesabına Microsoft kimliği bağlandı. Tokenlar yalnız test süreci belleğinde kullanıldı; parola/ham token kaydı yok. Doğrulama sonunda test oturumu kapatıldı.

Kanıt: `.cache/phase3b/phase4b/entra-retry-2/entra-smoke.json`, `sanitized-responses.json`, `entra-status.json`. Toplam canlı doğrulama **45 yayın + 31 AWS akışı + 14 Entra = 90 başarılı kontrol**. Unicode ve ilgili yerel testler gereksiz yere yeniden çalıştırılmadı.

**Diğer açık kontroller:** Fiziksel iPhone Safari popup/yenileme henüz doğrulanmadı. Yeni Lambda instance'ında SSM key recovery, gerçek paralel randevu yarışları ve S3 duplicate/delete yarışları bu sınırlı canlı koşumda tetiklenmedi; önceki yerel testler gerçek bulut kanıtı yerine sayılmıyor. Yapılmayan kontroller VERIFIED işaretlenmez.

## Koruma ve maliyet sınırı

Yeni bulut kaynağı, Terraform apply/destroy, DNS değişikliği, secret/admin başlatma, commit veya push yapılmadı. Mevcut remote-state altyapısı, IAM ve bütçeler korundu. Backend/processor dağıtımı yapılmadı; mevcut Phase 4A sürümleri kullanılıyor.

Bu turda değişen Angular derleme ayarı ve 8 dokümantasyon dosyası, varsayılan Gitleaks kurallarıyla ayrıca tarandı: **9 dosya, 0 bulgu**. İncelenen dosya hashleri `source-audit.json` içinde tutuluyor.

Son onaylı model ek rezervle **0,614257 USD/7 gün**, **1,930470 USD/30 gün**; sınırlar 1 USD/7 gün ve 2 USD/30 gündür. Bu, Phase 4A'da doğrulanmış fiyatlara dayanan tahmindir, fatura veya bu turda yeniden fiyatlandırma değildir. Yeni servis veya sabit ücret eklenmedi. 23:18–23:27 UTC gözlem penceresinde DynamoDB 741 read / 879 write capacity unit bildirdi; metrik aktarımı gecikebilir. Bu ölçümler ile yukarıdaki Lambda/API sayımlarının model fiyatlarındaki **kısmi değişken maliyeti yaklaşık 0,00093 USD**'dir. Azure yükleme/okuma/egress, S3, secret/SSM/KMS, log ve denetim API kalemleri bu ara toplama dahil değildir; toplam fatura değildir. Sınırlı test trafiği mevcut 0,20 USD rezervi kullanır; bütçe alarmı harcama tavanı değildir.

**Karar: CONDITIONAL GO.** Yönetici ve Entra bağlama engelleri kapalı; frontend yayını, gerçek Microsoft/yerel giriş ve AWS DynamoDB/özel S3/olay işlemcisi akışı VERIFIED. Kapsamlı Phase 4B kapanışı için yukarıdaki fiziksel Safari ve açıkça listelenen ileri kontroller tamamlanmalıdır. Phase 5 başlatılmadı; ayrıca onay gerekir.
