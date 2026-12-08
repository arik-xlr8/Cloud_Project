# PHASE 3C — Tooth Fairy doğrulama raporu

**Tarih:** 7–8 Aralık 2026 (Europe/Istanbul; bulut snapshot ve testler 7 Aralık, rapor kapanışı 8 Aralık)  
**Karar:** **CONDITIONAL GO** — yerel uygulama ve altyapı hazırlığı tamamlandı; gerçek provisioning/deployment için ayrı açık onay ve aşağıdaki doğrulamalar gerekiyor.

Bu fazda bulut kaynağı oluşturulmadı/değiştirilmedi, Terraform apply/destroy çalıştırılmadı, DNS/nameserver değiştirilmedi, uygulama deploy edilmedi, commit/push veya hesap yükseltmesi yapılmadı. Üç başarısız F1 denemesinden sonra F1 tamamen bırakıldı; yeni deneme/kota talebi yok.

## 1. Yerel mimari değişiklikler ve korunan başlangıç

Onaylanan Alternative B uygulandı: ayrı Azure Blob statik Angular hesabı; Entra API/SPA kayıtları; AWS Stockholm eu-north-1 üzerinde mevcut ASP.NET Core API için .NET Lambda/HTTP API, DynamoDB, özel S3, ayrı olay işlemcisi, Secrets Manager ve kalıcı kimlik altyapısı. SQLite ve özel yerel dosyalar geliştirmede korunuyor.

Hasta/uyarı geçmişi, takvim, randevuya bağlı işlemler, odontogram, gösterildi/review geçmişi, hatırlatmalar, görseller, yönetici sınırları, Türkçe arayüz, dark mode ve mobil geri dönüş akışları korundu. Kota takibi yeniden eklenmedi. Yerel hesap verileri/parolaları buluta aktarılmadı.

| Mevcut state | Yönetilen nesne | Serial | Son karşılaştırma |
| --- | ---: | ---: | --- |
| Azure bootstrap | 6 | 8 | Lineage, kaynaklar, çıktılar ve anlamlı içerik aynı |
| AWS bootstrap | 7 | 1 | Lineage, kaynaklar, çıktılar ve anlamlı içerik aynı |
| Azure uygulama | 1, yalnız mevcut RG | 4 | Aynı; RG boş |
| AWS uygulama | — | — | Backend hâlâ initialize edilmedi |

Toplam 14 mevcut nesne korundu. Terraform'un sırasız check_results alanı normalize edilerek karşılaştırıldı; kaynak özellikleri yeniden sıralanmadı. Azure kaynak/RG listesi, AWS bucket listesi ve S3 state nesnesi metadata'sı değişmedi. AWS proje Lambda/DynamoDB/HTTP API/Secrets Manager envanteri sıfır. Önceki **10 PHASE doğrulama raporunun hash'i aynı**; önceki fallback önerisi ayrıca arşivlendi.

## 2. AWS Lambda ve .NET 10 uyumluluğu

Backend başka dile çevrilmedi. Amazon.Lambda.AspNetCoreServer.Hosting 2.2.1 HTTP API v2 entegrasyonu mevcut ASP.NET hattını kullanıyor. AWS'nin resmi .NET 10 duyurusu Stockholm dahil bölgesel desteği doğruluyor; yapılandırılan runtime dotnet10, mimari x86_64.

Amazon.Lambda.Tools 7.0.0 ile iki gerçek Linux ZIP üretildi: API yaklaşık **8.64 MB**, işlemci **8.66 MB**. Runtimeconfig net10.0 ve Skia Linux ELF varlığı, 50 MB sıkıştırılmış/250 MB açılmış sınırlar ve hassas dosya yokluğu kontrol edildi. Paketleme sonrası normal locked restore başarılı; Linux RID kilit dosyalarıyla uyumlu.

Gerçek AWS SDK adaptörü yerelde HTTPS, cookie dizisi, path ve gateway source IP davranışıyla test edildi. **Gerçek AWS çağrısı/Amazon Linux yürütmesi/cold start ölçümü yapılmadı.** Docker daemon başlatılmadı. Resmi destek ve yerel ZIP kontrolleri, gerçek dağıtım kanıtı olarak sunulmuyor.

## 3. DynamoDB kalıcılığı

Üretim adaptörü gerçek AWS SDK GetItem/Query/koşullu yazma/TransactWrite kullanıyor. Sahip ve directory partition'ları ayrılmış; rutin işlemlerde Scan yok. Kullanıcı adı, hasta alt kayıtları ve gün/takvim erişimleri güçlü tutarlılıklı ana tablo indeks satırlarıyla karşılanıyor.

Partition yazıcısı önce süreli fence/lease alıyor; sorgu/doğrulama ve indeks güncellemeleri aynı protokole bağlı. Büyük komutlar sınırlı parçalarda hazırlanıyor ve son commit işaretiyle atomik görünür oluyor. Tamamlanmayan bir hazırlık sonraki yazmayla yanlışlıkla görünür olmuyor. Resmî DynamoDB Local testleri eşzamanlı randevuda bir başarı/bir 409, kullanıcı adı tekilliği, uyarı sayıları/izolasyon, oturum iptali, **220 satırlık commit** ve ara-batch arızasını kapsıyor.

PAY_PER_REQUEST/Standard, yönetilen şifreleme, deletion protection ve 100 read/write üst throughput ayarı hazır. PITR kapalı. Partition içi serileştirme ve bazı owner-list projeksiyonları küçük akademik kullanım içindir; performans/RU gerçek AWS'de ölçülmeli. Commit işaretleri/tombstone geçmişi otomatik temizlenmiyor; uzun süreli büyüme maliyete dahildir. [Ayrıntılı model ve göç sınırı](DYNAMODB_MIGRATION.md).

## 4. Kimlik doğrulama ve oturumlar

Kullanıcı adı/parola ve Microsoft Entra birlikte korundu. Her korumalı istekte güncel kullanıcı/rol/aktiflik/securityVersion/oturum iptali kontrol ediliyor. Parola değişimi/reset, devre dışı bırakma ve yeniden açma eski oturumları geçersiz kılıyor. Entra issued-at cutoff, eski Microsoft tokenının yeni uygulama oturumu kurmasını da engelliyor.

Özel same-site alan adlarında Secure/HttpOnly/host-only SameSite=Lax cookie ve **7 günlük mutlak süre** korunuyor. Cookie mutation işlemlerinde antiforgery + exact Origin gerekiyor. CORS yalnız izinli HTTPS origin/method/header kullanıyor.

Data Protection anahtarları kalıcı Standard SSM SecureString altında, AWS-managed alias/aws/ssm ile korunuyor. Anahtarlar yalnız Lambda belleği veya /tmp'ye bağlı değil. Ayrı servis örneğinde anahtar okuma/decrypt yerel SSM ikamesiyle doğrulandı; gerçek IAM/SSM testi henüz yok.

MSAL PKCE popup ve memoryStorage kullanıyor. JWT signature/RS256, issuer/tenant/audience, süre, iat, oid, v2 ve scope doğrulanıyor. Microsoft hesabı e-posta ile otomatik eşleşmiyor; yakın tarihli yerel parola kanıtı ve açık bağlantı gerekiyor. Bir Microsoft kimliği başka hesaba bağlanamıyor ve MVP hesap başına tek link koruyor. Her Entra isteğinde JWT **ve** ona bağlı uygulama oturumu şart. Zayıf demo credential cloud modunda reddediliyor. [Kimlik tasarımı](SERVERLESS_AUTHENTICATION.md).

## 5. Azure anahtarsız frontend dağıtımı

AzureRM 5.16 gerçek sağlayıcı şeması ve kaynak kodu incelendi. Static website kaynağı Entra destekleyen storage data-plane istemcisini kullanıyor; provider storage_use_azuread=true, shared_access_key_enabled=false.

Ayrı public-asset hesabı mevcut private state hesabına karıştırılmadı. Gelecekte yayıncı kimliğinin Storage Blob Data Contributor kapsamı yalnız $web container. OIDC azure/login sonrasında upload-batch ve upload çağrılarında **--auth-mode login** var; key/SAS/deployment token yok.

ARM Blob Services 2026-04-01 şeması staticWebsite alanını da belgeliyor; gerekirse ayrıca incelenecek AzAPI seçeneği mevcut. Seçili AzureRM yolunda buna ihtiyaç görülmedi. **Abonelikte gerçek Entra static-website yazması yapılmadı**; paylaşımlı anahtar açmak kabul edilebilir çözüm değil.

SPA path routing korundu. Blob index/404=index.html; derin bağlantı HTML'i 404 HTTP durumuyla gelebilir ama Angular route/guard çalışır. Bağımsız auth-bridge.html/JS ve derin link/refresh yerelde test edildi. Index/runtime config son yükleniyor, eski hashed chunk'lar tutuluyor. [Dağıtım ayrıntıları](STATIC_FRONTEND_DEPLOYMENT.md).

## 6. Yetkili DNS bulguları

Tekrarlanan salt okunur NS sorgusu:
- keaton.ns.cloudflare.com
- penny.ns.cloudflare.com

Alan adı project-domain.site doğru; kullanıcı yalnız Hostinger erişimini doğruladı. Bu delegasyonda Hostinger DNS paneline kayıt eklemek authoritative zone'u değiştirmez. Nameserver, root website, MX/TXT/email veya SSL ayarı değiştirilmedi.

## 7. Kalan kesin DNS adımları

Önce mevcut Cloudflare zone'una yetkili erişim geri kazanılmalı; nameserver taşıma varsayılmıyor. Provider HTTPS yolu için DNS gerekmiyor.

| Gelecekte onay sonrası kayıt | Tür / ad | Değer kaynağı | TTL / proxy |
| --- | --- | --- | --- |
| ACM doğrulama | CNAME; certificate_dns_records çıktısındaki tam ad | Aynı çıktının tam value alanı | 300 sn, DNS only |
| API | CNAME; api.toothfairy veya onaylı api-toothfairy | api_dns_record.value, bölgesel AWS hedefi | 300 sn, DNS only |
| Frontend Worker custom domain | toothfairy.project-domain.site | Terraform Workers Custom Domain kaynağı yönetir | Cloudflare yönetimli; manuel Blob CNAME yok |

ACM rastgele doğrulama adı ve API bölgesel hedefi henüz oluşmadığı için literal değer uydurulmadı. Yeni kaynaklar onayla oluşturulunca belirtilen Terraform JSON çıktıları sahibin gireceği **tam ad/değeri** verir. [Adım adım DNS talimatı](STATIC_FRONTEND_DEPLOYMENT.md#exact-remaining-owner-actions-only-after-new-approval).

## 8. Özel alan adında HTTPS

Azure Blob'a basit CNAME özel alan adı sertifikası sağlamaz. Opsiyonel Cloudflare Worker yalnız statik frontend için Azure'ın kendi HTTPS host'una normal sertifika doğrulamasıyla bağlanır; cookie/Authorization/query API'ye taşınmaz. Kaynak Angular dosyaları Azure'dadır.

Frontend ilk seviye host'tur. Çok seviyeli api.toothfairy için Universal SSL kapsamı varsayılmıyor: API DNS-only, AWS regional custom domain ve tam host için ACM sertifikası kullanıyor. Böylece API TLS doğrudan AWS'de sonlanıyor. İki HTTPS host aynı site altında olduğu için cookie yaklaşımı Safari açısından uygundur; gerçek iPhone testi halen gereklidir.

Workers Free sınırı 100.000 istek/gün ve 10 ms CPU. Ücretli Worker/CDN/Front Door seçilmedi. Cloudflare native GitHub OIDC bu tasarıma dahil değil; yalnız onaylı operatörün süreli/scoped tokenıyla opsiyonel Terraform işlemi belgeleniyor. Token alınmadı, Actions'a kalıcı token konmadı.

## 9. Sağlayıcı HTTPS adresleriyle alternatif

Azure web.core.windows.net ve AWS execute-api adresleri farklı site olduğu için üçüncü taraf cookie kullanılmıyor. **5 dakikalık bellek içi erişim tokenı**, tek kullanımlı/rotating renewal handle, server-side hash ve replay-family iptali uygulanıyor. Mutlak süre ilk girişten itibaren yedi gün; refresh bunu uzatmıyor.

Tokenlar localStorage/sessionStorage/IndexedDB/URL'ye yazılmıyor. Yenileme/tab kapatma sonrasında yeniden giriş gerekir. Aynı-site parola cookie'si sayfa yenilemede kalır; Entra MSAL cache'i de bellek içi olduğundan Microsoft akışında yeniden etkileşim gerekebilir. Bu sınırlama gizlenmedi. Silent Entra yenileme iframe/üçüncü taraf cookie yerine token grant kullanır.

## 10. Gerçek yerel test sonuçları

| Kontrol | Sonuç |
| --- | --- |
| .NET Release build | 0 hata / 0 uyarı |
| Backend | **124 başarılı, 0 başarısız, 0 atlanan** |
| Angular unit | **39 başarılı** |
| Playwright Chromium | **20 başarılı** |
| Uygulama testleri toplam | **183 başarılı** |
| Statik Worker sınır testleri | **3 başarılı** |
| Frontend lint / production build | Başarılı |
| .NET locked restore, paketlemeden sonra da | Başarılı |
| Python script derleme / actionlint | Başarılı |
| İki .NET Lambda ZIP / ELF / boyut kontrolü | Başarılı |

Önceki güncel yerel set 92 backend + 34 frontend + 18 browser = 144 testti; geçmiş istemlerdeki 131 farklı bir eski faz sayısıdır. Yeni testler gerçek AWS adaptörü, DynamoDB emulator, dağıtık oturum/reset/aktiflik, RSA claim kontrolleri, SSM key replacement, S3 event/duplicate/deletion, signed POST ve compiled static hosting kapsamını ekledi.

Bir frontend çalıştırması sandbox esbuild spawn EPERM ile engellendi; yetkili yerel subprocess çalıştırmasıyla aynı testler başarıyla tamamlandı. Gerçek bulut/IAM/Entra/GA4 ve gerçek cihaz Safari testi olarak sunulmuyor. Testler izole sentetik veriler kullandı; mevcut kullanıcı DB'si test fixture yapılmadı.

## 11. Terraform ve geçici kimlik uyumluluğu

Beş izole kopyada init -backend=false, validate ve mock test:
- Azure uygulama: 4 test.
- AWS uygulama: 4 test.
- Azure bootstrap: 2 test.
- AWS bootstrap: 4 test.
- Opsiyonel Cloudflare edge: 2 test.

**5/5 schema validation ve 16/16 test başarılı**, fmt başarılı. AzureRM 5.16.0, AzureAD 3.10.0, AWS 6.75.0, Cloudflare 5.30.0 kilitli. Normal test köklerine state/private variables/backend metadata kopyalanmadı; apply/destroy yok.

Bundan ayrı gerçek salt okunur data-source probe'larında **AWS native geçici browser credentials + Terraform sağlayıcısı başarılı**, Azure sağlayıcıları başarılı. credential_process fallback gerekmedi; alternatif mekanizma belgeli ve değerleri loglamıyor. CLI girişinin tek başına yeterli olduğu varsayılmadı.

## 12. Güvenlik bulguları

npm ve NuGet direct/transitive audit: bilinen açık yok. Gitleaks **273 yayın adayında 0 bulgu**, hassas aday yolu 0; beş provider lock dahil. **2.060 private runtime metin dosyasında 215 redakte eşleşme** var: 91 Data Protection, 6 yerel TLS, 70 state kopyası, 6 tarihsel demo credential alanı/kopyası ve 42 hash-inventory eşleşmesi. Workspace'in secretsiz olduğu iddia edilmiyor; bunlar ignored/private dosyalarda, yayın adaylarında değil. Git geçmişi/commit olmadığı için history taraması uygulanamaz.

Trivy: **18 bulgu — 1 critical, 2 high, 4 medium, 11 low**; bastırma yok. Critical, kasıtlı public statik Angular hesabının network allow ayarıdır; private state ayrı ve Deny/IP kuralı korunuyor. High bulgular, iki S3 bucket'ta müşteri yönetimli anahtar yerine SSE-S3 seçimine aittir; şifreleme yok anlamına gelmez. PITR, ek log/CMK/geo-redundancy/tracing tercihleri ve artık riskler [audit raporunda](REPOSITORY_SECURITY_AUDIT.md) açıklanmıştır.

S3 event processor gerçek içerik/checksum/type/size kontrolü, private thumbnail, incoming-only trigger, sürüm bağlama, duplicate idempotency ve delete-race tombstone uygular. 5.000.000 byte doğrudan S3 POST ile korunur; Lambda payload sınırından dolayı base64 proxy'ye güvenilmez.

Geçmiş private state içinde provider-computed anahtar alanları bulunabilmesi gizlenmiyor; state güvenli/özel tutuluyor. Değerler rapora/sohbete/CI artifact'ına aktarılmadı. Cloud workflow/operatör araçları kapalı; gerçek cloud denial testleri yapılmadı.

## 13. Güncel maliyet

| Brüt USD, kredi/free offset/vergi öncesi | 7 gün normal trafik | 30 gün |
| --- | ---: | ---: |
| Model | 0.414257 | 1.730470 |
| 0.20 rezerv dahil | **0.614257** | **1.930470** |
| Önceki onay sınırı | 1.00 | 2.00 |

Aylık varsayım: 10.000 API çağrısı, 1.000 görsel; API 512 MB/2 sn, processor 1 GB/2 sn; 500 bin DynamoDB WRU/1 milyon RRU; 1 GB tablo/1 GB versiyonlu S3; 0.1 GB Azure asset/log; her cloud için 1 GB egress; bir Secrets Manager secret ve standart SSM anahtarları. Detaylar ve fiyat kaynakları [COST_ESTIMATE.md](COST_ESTIMATE.md).

**Tüm aylık trafik 7 güne sıkışırsa rezerv dahil 1.392654 USD**: haftalık 1 USD sınırını aşar. Bu kullanım onaylanmış sayılmıyor. Normal aylık modelin rezerv sonrası marjı da yaklaşık 0.07 USD; trafik/süre/history artışı izlenmeli. Bütçe uyarısı harcamayı durdurmaz.

Son read-only hesap gözlemi: mevcut aylık 5 USD bütçelerinde gösterilen harcama 0; Azure yıllık bütçesinde 3.6457857 USD hesap harcaması var ve projeye atfedilmedi. AWS FREE ACTIVE, kalan kredi 120 USD, son tarih 6 Haziran 2027. Bu gözlemler servis free-tier uygunluğu veya net faturanın sıfır olacağı garantisi değildir. Bütçe/notification tanımları aynı kaldı.

## 14. Zorunlu 11 kriter

İki cloud'un işlevsel iletişimi, browser frontend, backend API, kalıcı DB, event-triggered serverless, private object storage, managed secrets, Entra, GA4 custom event, Terraform remote state ve OIDC CI/CD için somut yerel uygulama mevcut. [11 satırlık güncel izlenebilirlik](REQUIREMENTS_TRACEABILITY.md) her birinin dosya/kanıt/kalan gerçek gösterimini ayırıyor.

**11/11 cloud tamamlandı iddiası yok.** Azure'da gerçekten yayınlanan Angular'ın AWS API'ye bağlandığı gösterilmeli; yalnız Azure state yeterli değil. Entra ve GA4 gerçek gösterimleri hâlâ zorunlu. Mevcut iki remote-state altyapısının önceki gerçek doğrulaması korunuyor.

## 15. Kalan provisioning/dağıtım kapıları

Yeni açık provisioning ve maliyet onayı; Azure OAuth static-website yazma/tenant consent hakkı; AWS servis allocation/Free Plan/gerçek IAM; güçlü cloud başlangıç hesabı/secret; gerçek Lambda Linux/cold start ve S3 olay zinciri; gerçek Safari/Entra/GA4 testleri gerekiyor.

Cloudflare erişimi yalnız özel alan adı seçeneğini engelliyor, sağlayıcı HTTPS yolunu ve yerel implementasyonu engellemiyor. GitHub protected environment/reviewer/immutable subject ve state firewall'a uyan trusted runner henüz kurulmadı; kalıcı credential veya geniş firewall açma çözüm sayılmıyor.

## 16. Sonraki önerilen kesin sıra

1. Hesap/servis/tenant haklarını ve maliyet modelini yeniden incele; mevcut state/bütçeleri koru.
2. Yeni onay kapsamında private somut Terraform planlarını incele; delete/replace/F1/Cosmos/secret-value değişikliğini reddet.
3. Mevcut RG içinde ayrı Azure keyless static hesap ve Entra kayıtları; federasyon ilk aşamada kapalı.
4. Mevcut AWS state bucket'ında ayrı application key ile backend initialize; Stockholm uygulama kaynakları ve iki gerçek .NET paket.
5. Ayrı korumalı operatör aracıyla HMAC secret ve güçlü yeni admin; eski demo parolası/yerel hastalar taşınmaz.
6. Provider HTTPS + memory bearer ile deploy; gerçek event, revocation, isolation, Entra, SSM ve Safari testleri.
7. Ayrı onay/Cloudflare erişimi varsa ACM doğrulama -> regional API domain/DNS-only CNAME -> Worker frontend -> exact origins/redirects -> cookie mode.
8. Scoped OIDC kimlikleri/permissions boundary/state grants/protected runner; gerçek deny testleri -> trusted PR plan.
9. Private plan digest + exact main commit onayıyla ayrı infrastructure apply ve asset/Lambda publishing; normal backend locking.
10. GA4 consent/payload/DebugView, gerçek maliyet ve sentetik multi-cloud demo kanıtlarını topla.

Bu sıra **çalıştırılmadı**. Scriptler resource create/apply/deploy için açık activation olmadan kapanır. Ayrıntılı operasyon sırası [CLOUD_DEPLOYMENT_PLAN.md](CLOUD_DEPLOYMENT_PLAN.md).

## 17. Son karar ve kanıt sınırı

**CONDITIONAL GO:** yerel Alternative B implementasyonu sonraki inceleme/onay için hazır. Mevcut faz kapsamında gerçek provisioning veya deployment **NO-GO**; kullanıcıdan yeni açık onay olmadan başlanmayacak. F1'e dönüş, ücretli hosting, yeni alan adı veya hesap yükseltmesi önerilmiyor.

Yerel sunucu test sonrası yeniden başlatıldı: frontend 200, backend/proxy health 200, anonim klinik istek 401 ve auth bridge 200 doğrulandı. Erişim https://localhost:4200. Faz burada, kaynak oluşturmadan durur.

Özel kanıt dizinleri: .cache/phase3c/ (test/build/audit özetleri), .cache/phase3b/phase3c/ ve final/ (kısıtlı erişimli state/account/DNS karşılaştırmaları). Bunlar yayın/commit kapsamı dışındadır. Eski doğrulama raporları değiştirilmedi.

Birincil teknik dayanaklar: [AWS .NET 10](https://aws.amazon.com/about-aws/whats-new/2026/01/aws-lambda-dot-net-10/), [Azure statik hosting](https://learn.microsoft.com/en-us/azure/storage/blobs/storage-blob-static-website), [AzureRM static-website kaynağı](https://raw.githubusercontent.com/hashicorp/terraform-provider-azurerm/v5.16.0/internal/services/storage/resources/storage_account_static_website/r_create.go), [DynamoDB transactions](https://docs.aws.amazon.com/amazondynamodb/latest/developerguide/transaction-apis.html), [MSAL redirect bridge](https://learn.microsoft.com/en-us/entra/msal/javascript/browser/redirect-bridge), [Cloudflare fiyat/sınırlar](https://developers.cloudflare.com/workers/platform/pricing/).

