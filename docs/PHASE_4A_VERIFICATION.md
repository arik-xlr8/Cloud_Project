# PHASE 4A — Tooth Fairy gerçek altyapı doğrulaması

**Tarih:** 8 Aralık 2026, Europe/Istanbul. **Sınıflandırma: COMPLETE — yalnız Phase 4A kapsamı.** Phase 4B başlatılmadı. UTC kanıtlarının bir bölümü saat farkı nedeniyle 7 Aralık tarihini taşır.

## 1. Yönetici özeti

Onaylı Alternative B altyapısı gerçekten oluşturuldu: Azure'da **9**, AWS'de **27** yeni Terraform nesnesi; toplam **36 ekleme, 0 değişiklik, 0 silme**. Önceki 14 nesne korundu; dört state'te toplam 50 yönetilen nesne var. Angular yayımlanmadı, cloud kullanıcıları/HMAC değeri kurulmadı. DNS, GitHub ayarları, commit/push, hesap yükseltmesi ve destroy yapılmadı.

## 2. Provisioning öncesi kapılar

| Kontrol | Gerçek sonuç |
| --- | --- |
| Azure | Cloud-Homework, Enabled/default; önceki subscription ve tenant ile aynı |
| AWS | Aynı AccountFullAccessRole hesabı, eu-north-1; geçici browser oturumu çalışıyor |
| Terraform kimliği | AWS 6.75 native geçici kimlik ve AzureRM/AzureAD salt okunur provider planları başarılı; credential_process gerekmedi |
| Başlangıç state | Azure bootstrap 6/serial 8; AWS bootstrap 7/serial 1; Azure uygulama 1/serial 4; içerik ve lineage Phase 3C ile aynı |
| Envanter | Uygulama RG boş; uygulama Lambda/table/API/secret/bucket yok; AWS application key 404 |
| Bütçe | İki aylık 5 USD bütçesi ve Azure 4/AWS 3 bildirim korunuyor |
| Uygunluk | North Europe StorageV2 Standard_LRS kısıtsız katalogda; Storage provider Registered; Entra Global Administrator; 21 AWS operatör eylemi simülasyonda allowed |
| Maliyet ve güvenlik | Güncel resmî bölgesel fiyatlar modelle aynı; 18 eski bulgu tek tek incelendi; başlangıç yayın taraması 273 dosyada 0 bulgu |

Listeleme/simülasyon oluşturma hakkının kanıtı sayılmadı. Seçilen kaynaklar için gerçek başarılı apply bu belirsizliği giderdi. F1, Cosmos DB, Cloudflare, ACM, ücretli hosting/compute ve kalıcı erişim anahtarları hiçbir uygulanan planda yok.

## 3. Gerçek Azure kaynakları

Mevcut `tf-720a0b85` RG, North Europe korunuyor. Yeni `tfweb720a0b85` StorageV2/Hot/Standard_LRS hesabı, static website ayarı ve yalnız `$web` kapsamlı operatör Storage Blob Data Contributor ataması oluştu. Ek olarak iki Entra application, iki service principal, API identifier URI ve SPA preauthorization oluştu. Yeni public hesap private state hesabı `tfstate720a0b85` ile ayrı.

## 4. Gerçek AWS kaynakları

Stockholm'da `tf-720a0b85-api`, `tf-720a0b85-processor`, HTTP API `b92jhrmo4d`, `tf-720a0b85-records`, `tf-images-720a0b85`, `tf-720a0b85-upload-intent-signing`, iki runtime rol/policy ve üç log group oluştu. Trigger, izin, CORS, lifecycle ve bucket güvenlik ayarları 27 Terraform nesnesine dahildir.

Terraform dışında iki beklenen servis nesnesi gözlendi: API Gateway'nin otomatik `AWSServiceRoleForAPIGateway` rolü ve API'nin oluşturduğu bir SSM anahtarı. Eski 10 IAM rolünün tüm özellikleri aynı. Otomatik rol yalnız `ops.apigateway.amazonaws.com` servisine güvenir; ek hosting veya ayrı aylık servis ücreti getirmez. [AWS'nin belgelenmiş davranışı](https://docs.aws.amazon.com/apigateway/latest/developerguide/using-service-linked-roles.html).

## 5. Azure anahtarsız yapılandırma

Shared Key **false**, OAuth default **true**, TLS 1.2/HTTPS, public nested blob access **false**, platform ve infrastructure encryption doğrulandı. Static website enabled; index ve 404 document `index.html`.

AzureRM 5.16'nın account read işleminin Shared Key kapalıyken bile ListKeys çağırdığı ve computed anahtarları state'e yazdığı kaynak kodunda bulundu. İlk plan **uygulanmadan reddedildi**. Yalnız henüz oluşturulmamış storage account yönetimi AzAPI **2.14.0**, ARM `2025-08-01` GET/PUT'a geçirildi; hizmet, bölge, SKU ve maliyet değişmedi. Çıktı yalnız public website endpoint'ini alır. Static website AzureRM `storage_use_azuread=true` ile oluşturuldu; key/SAS kullanılmadı. Yeni uygulama plan/state dosyalarında secret değeri yok. [Sağlayıcı kaynak kanıtı](https://raw.githubusercontent.com/hashicorp/terraform-provider-azurerm/v5.16.0/internal/services/storage/resources/storage_account/r_flatten.go), [ARM şeması](https://learn.microsoft.com/en-us/azure/templates/microsoft.storage/2025-08-01/storageaccounts).

Entra `--auth-mode login` ile yalnız `phase4a-verification.txt` yüklendi; gerçek HTTPS 200 ve beklenen zararsız içerik doğrulandı. `$web` bu tek dosyayı içeriyor; Angular/index/runtime config yayımlanmadı.

## 6. Entra kayıtları

`tf-720a0b85-api` ve `tf-720a0b85-spa` single-tenant. API v2 access token, tek delegated `access_as_user` scope ve yalnız bu SPA için preauthorization doğrulandı. Redirect tam olarak `https://tfweb720a0b85.z16.web.core.windows.net/auth-bridge.html`. Client secret/certificate yok; tenant genelinde ilgisiz Graph consent verilmedi. Client/tenant/object ID'leri özel Terraform çıktılarında tutuluyor. Gerçek Microsoft girişi/JWT/consent/iPhone testi bu fazda yapılmadı.

## 7. AWS uygulama state kurulumu

Mevcut private `tf-state-720a0b85` bucket kullanıldı; yeni key yalnız `application/aws.tfstate`, region eu-north-1, encryption ve `use_lockfile=true`. Bootstrap key tekrar kullanılmadı. Yeni lineage bootstrap'tan farklı; normal `.tflock` sürüm/serbest bırakma geçmişi görüldü. Bootstrap nesnesinin VersionId/metadata'sı aynı. State veya plan yayımlanmadı.

## 8. API Lambda

Managed **dotnet10 / x86_64**, 512 MB, 28 saniye, 512 MB geçici alan; Active/Successful. Reserved/provisioned concurrency, VPC/NAT ve aktif X-Ray yok. Hesap concurrency limiti 10. Üretim cloud adaptörü açık, SQLite/local adaptör kapalı; exact origin ve gerçek Entra audience ayarlı. API code hash yerel deterministik ZIP ile aynı:
`5304f9635754167da430e9bc2e9dc94759bf6454bb632e3a79963804815a0845`.

8.64 MB ZIP içeriği/JSON/ELF/net10 kontrol edildi; DB, TLS/private key, parola, clinical attachment, state veya build cache bulunmadı. Gerçek health 200, yalnız process liveness kanıtıdır.

## 9. HTTP API ve erişim reddi

`https://b92jhrmo4d.execute-api.eu-north-1.amazonaws.com`; `$default` AWS_PROXY, payload v2.0, 29 saniye integration timeout, 2 istek/sn ve burst 5. Üç log group 7 gün retention; API logları yalnız requestId/status/responseLength.

Gateway `authorization_type=NONE`; zorunlu session/rol/owner doğrulaması mevcut ASP.NET hattında. Anonim ve sahte memory-bearer klinik GET **401/no-store**. İzinli preflight **204 + tam frontend origin**; yabancı origin **204 fakat CORS izin başlığı yok**. Wildcard credentialed CORS yok. Başarılı klinik erişim için hiçbir bypass eklenmedi.

## 10. DynamoDB

Table ACTIVE, PAY_PER_REQUEST/Standard; string `pk`/`sk`, 100 read/100 write üst sınırı, AWS-managed KMS encryption, deletion protection açık; PITR kapalı. GSI yok: indeksler uygulamanın strong-consistent ana tablo satırlarıdır. Directory üzerinde gerçek consistent COUNT **0**; kullanıcı başlatılmadı. SQLite/patient kaydı aktarılmadı. Gerçek veri yazma/kalıcılık/eşzamanlılık Phase 4B'de test edilecek.

## 11. Private S3

Block Public Access dört ayarı açık, policy public değil, BucketOwnerEnforced, SSE-S3/AES256, versioning açık. TLS zorunlu; CORS yalnız gerçek Azure origin. Incoming current/noncurrent sürümler 1 günde, yarım multipart işler 1 günde temizlenir; accepted outputs otomatik expire edilmez. Bucket boş. Anonim list ve originals prefix isteği **403**. 5.000.000-byte uygulama sınırı korundu; gerçek hasta görseli yüklenmedi.

## 12. Olay işlemcisi Lambda

Managed dotnet10/x86_64, 1024 MB, 60 saniye, 512 MB geçici alan; Active/Successful. Code hash:
`be001d67d59baaa97397d70a030a4f2846f1ec0a0cbd3acd40e3f24da974fba8`.

Yalnız `incoming/` ObjectCreated tetiklenir; originals/thumbnails döngü başlatmaz. İzin bucket ARN + source account ile sınırlı; retry 2, event age 3600 saniye. Gerçek upload→thumbnail zinciri **test edilmedi**; kaynak/trigger varlığı bunun yerine sunulmuyor.

## 13. Secret ve kalıcı kimlik altyapısı

Secrets Manager container mevcut, **0 secret version**, public resource policy yok; HMAC değeri okunmadı/yazılmadı. Recovery window 7 gün. İlk API çalışmasında uygulama kendi rolüyle `/toothfairy/720a0b85/data-protection/` altında **bir Standard SecureString**, `alias/aws/ssm` ile oluşturdu. Operatör key değerini okumadı; Terraform state'e key konmadı. Bu gerçek runtime key yazma kanıtıdır; yeniden başlatma/decrypt/oturum devamlılığı testi değildir.

## 14. IAM ve state güvenliği

Runtime trust yalnız Lambda; inline izinler kendi log group/table/secret ve onaylı S3 prefix'leriyle sınırlı. API'nin SSM/KMS hakkı sadece proje prefix'i ve SSM encryption context; processor'ın SSM/KMS hakkı yok. Runtime rollerde managed admin policy, IAM yönetimi, secret value yazma veya state bucket erişimi yok. İki rol için 8 negatif eylem simülasyonunun tamamı deny; bunlar gerçek impersonation testleri olarak sunulmuyor.

Azure state Shared Key kapalı, default Deny + önceki tek IP kuralı; container private. AWS state private/versioned/encrypted. Anonim AWS state **403**, Azure state **409 / Public access is not permitted on this storage account**. İlk test 409'u beklemedi; yanıt açıklaması ayrıca doğrulandı, koruma gevşetilmedi.

## 15. Plan/apply sonuçları

| Plan | Sonuç |
| --- | --- |
| İlk AzureRM account planı | 9 create; key/state şartına aykırı sağlayıcı davranışı nedeniyle uygulanmadı |
| Azure keyless kaydedilmiş plan | 9 create; apply exit 0, 0 change/delete |
| AWS kaydedilmiş plan | 27 create; apply exit 0, 0 change/delete |
| Bootstrap'lar | Apply/reinit/migration yapılmadı |

Planların tüm kaynakları ve hassas/maliyet alanları incelendi; SHA256 kontrolüyle yalnız bu saved plan'lar uygulandı. `-auto-approve`, `-lock=false`, destroy, force-unlock veya state push kullanılmadı. Ham dosyalar özel kanıt dizininde.

## 16. Drift ve koruma

İlk Azure drift kontrolü parent application'ın ayrı identifier-URI kaynağına ait URI'yi kaldırmak istediğini gösterdi. Silen plan uygulanmadı; [sağlayıcının önerdiği](https://raw.githubusercontent.com/hashicorp/terraform-provider-azuread/v3.10.0/docs/resources/application_identifier_uri.md) yalnız `identifier_uris` lifecycle ownership düzeltildi. URI hâlâ ayrı Terraform kaynağı tarafından yönetiliyor. İkinci apply gerekmedi.

Son normal kilitli plan: **Azure exit 0, AWS exit 0 — no changes**. Azure bootstrap 6/serial 8, AWS bootstrap 7/serial 1 tamamen aynı; Azure uygulama 10/serial 7 ve eski RG/lineage korunuyor; AWS uygulama 27/serial 3. Önceki 11 faz raporu ve 144 uygulama/test/operatör kaynak dosyasının hash'i değişmedi.

## 17. Otomatik testler

| Bu fazda tekrar çalıştırılan kontrol | Sonuç |
| --- | --- |
| Backend / Angular unit / Playwright | 124 / 39 / 20 başarılı: **183 uygulama testi** |
| Worker local sınır testleri | 3 başarılı; Worker deploy edilmedi |
| Terraform | 5 kök validate, **17 test başarılı**; yeni keyless kontrol dahil |
| Toplam | **203 başarılı test** |
| Ek kontroller | fmt, değişen Python script syntax, gerçek cloud ayar karşılaştırmaları ve HTTPS denial kontrolleri başarılı |

Browser testleri izole sentetik veri kullandı; normal yerel sunucular yeniden başlatıldı. Canlı Microsoft/GA4/görsel işleme testi bu sayılara dahil değil.

## 18. Güvenlik taramaları

Gitleaks **274 yayın adayında 0 bulgu**, hassas yayın yolu 0; beş Terraform lock dosyası dahil. Orijinal ignored runtime metinlerinden **1896 dosyada 118 redakte eşleşme** var; bunlar ayrı sır sayısı değildir, özel DP/TLS/state/tarihsel alanlar ile hash/metadata eşleşmelerini içerir. Workspace secretsiz ilan edilmedi. Eski tarama kopyalarını tekrar kopyalayan ilk son taramada uzun yol uyarısı oluştu; bu kanıt korundu. Tarama aracı yalnız üretilmiş snapshot kopyalarını hariç tutacak ve Git longpaths'i sadece komut kapsamında kullanacak şekilde düzeltildi; kaynakların yeni taraması uyarısız bitti. Yayın taramasına suppression eklenmedi. Commit/history yok.

Trivy güncel kaynakta **15 bulgu: 2 high, 3 medium, 10 low**. Önceki 18 bulgunun **tamamı** incelendi; hiçbir ignore eklenmedi. AzAPI hesabı tarayıcının AzureRM kontrollerinin dışında kaldığından public-network critical, frontend logging medium ve frontend LRS low artık scanner çıktısında yok; bu üç istisna **manuel incelemede aynen korunuyor**, giderilmiş sayılmıyor. Public ağ istisnası yalnız public asset hesabıdır. SSE-S3, PITR kapalı, platform CMK/logging/geo/tracing kararları [audit'te tek tek](REPOSITORY_SECURITY_AUDIT.md) kayıtlı. Yeni credential/clinical/state exposure bulunmadı.

## 19. Maliyet ve kredi

| Brüt USD; kredi/free offset/vergi hariç | 7 gün normal | 30 gün |
| --- | ---: | ---: |
| Model | 0.414257 | 1.730470 |
| 0.20 rezerv dahil | **0.614257** | **1.930470** |
| Yetki sınırı | 1.00 | 2.00 |

Resmî AWS Stockholm price list ve Azure North Europe Retail API girdileri 8 Aralık'ta yenilendi; fiyatlar aynı. AzAPI, Entra ve service-linked rol yeni ücretli SKU eklemiyor. Aylık trafik 7 güne sıkıştırılırsa **1.392654 USD** olur ve yetki sınırını aşar; bu kullanım onaylı değil. Doğrulamada yalnız birkaç sentetik API isteği/tek public metin kullanıldı.

AWS FREE ACTIVE. Kredi başlangıçta 120, ara okumada 140, son okumada **160 USD**; Lambda ve DynamoDB etkinliklerinin 20'şer USD ödülleri completed. Son kullanım tarihi 6 Haziran 2027 13:00:59 UTC. Hesap yükseltilmedi. Kredi net faturanın sıfır olacağını garanti etmez.

İki aylık bütçe actual spend **0** gösteriyor; Azure yıllık bütçesi **3.6457857 USD** hesap toplamı gösteriyor, projeye atfedilmedi. AWS Cost Explorer 1–8 Aralık için henüz servis satırı döndürmedi, tüm günler estimated. Geciken fatura verisi nedeniyle gerçek toplam maliyet kesinleşmiş değil. Bir Cost Explorer okuması dahil operasyon masrafları rezerv kapsamında; alert hard cap değil. Beklenmedik ücretli hosting/NAT/CMK/PITR/provisioned concurrency yok.

## 20. Gerçek HTTPS adresleri

- Frontend altyapısı: https://tfweb720a0b85.z16.web.core.windows.net — **Angular yok; root'ta index bulunmaması beklenir**.
- Sentetik kanıt: https://tfweb720a0b85.z16.web.core.windows.net/phase4a-verification.txt — 200.
- API: https://b92jhrmo4d.execute-api.eu-north-1.amazonaws.com — health yolu `/api/health`, 200.

Hiçbiri placeholder değil. Özel domain/ACM/Cloudflare oluşturulmadı; Hostinger erişimi bu fazı engellemedi.

## 21. Kalan sahip adımları ve OIDC

Phase 4B için ayrı onay; aşağıdaki güvenli operatör kurulumu; UI yayını sonrası güçlü orthodontist hesabı ve açık Entra bağlantısı gerekiyor. DNS değişikliği gerekmez.

GitHub public `arik-xlr8/Cloud_Project`, main ve özel config'teki immutable owner/repo ID subject eşleşmesi read-only doğrulandı. Gelecekte üç ayrı plan/apply/deploy kimliği, tam repository + environment subject, protected environments/reviewer, private state kapsamları, runtime boundary ve mevcut state firewall'a uyan trusted runner gerekir. Azure `terraform-plan`, `production-infrastructure`, `production-deployment` ile AWS karşılıkları henüz oluşturulmadı/etkinleştirilmedi. Untrusted PR kodu kalıcı trusted runner'da çalıştırılamaz. Public repo için required reviewers GitHub Free'de kullanılabilir; gerçek ayarlar/hesap planı/ikinci reviewer ihtiyacı Phase 5'te doğrulanmalı. [GitHub kısıtları](https://docs.github.com/en/actions/reference/workflows-and-actions/deployments-and-environments). Workflow veya repo ayarı değiştirilmedi.

## 22. Kesin güvenli başlangıç prosedürü — şimdi çalıştırılmadı

Gerçek çıktılarla secretsiz, ignored ve erişimi kısıtlı `.cache/phase3b/phase4a/operator-config.json` hazır. Yeni Phase 4B onayından sonra sahibi kendi interaktif PowerShell penceresinde, proje kökünde:

```powershell
. ./scripts/Use-LocalTools.ps1
Get-Command aws -ErrorAction Stop | Out-Null
$env:TOOTH_FAIRY_CLOUD_CHANGE_APPROVED = 'true'
try {
  dotnet run --project tools/ToothFairy.Cloud -c Release --no-build -- initialize-secret .cache/phase3b/phase4a/operator-config.json
  if ($LASTEXITCODE -ne 0) { throw 'Secret initialization failed; stop.' }
  dotnet run --project tools/ToothFairy.Cloud -c Release --no-build -- initialize-admin .cache/phase3b/phase4a/operator-config.json
  if ($LASTEXITCODE -ne 0) { throw 'Administrator initialization failed; stop.' }
} finally {
  Remove-Item Env:TOOTH_FAIRY_CLOUD_CHANGE_APPROVED -ErrorAction SilentlyContinue
}
```

Secret 32 rastgele byte olarak yalnız işlem belleğinde üretilir ve Secrets Manager'a yazılır; mevcut version varsa araç durur. Admin username/display name interaktif; yeni güçlü parola ve teyidi **gizli klavye girişi**. Parolayı argümana/env/file/chat'e koyma; transcript/screen recording açma. Araç doğru account/project kontrolü yapar, directory boş değilse admin bootstrap'ı reddeder. Sonradan yeniden çalıştırmayı otomatik deneme; kısmi başarıyı metadata ile incele.

Onaylı Phase 4B frontend yayını ve authentication doğrulamasından sonra admin UI'dan bir Orthodontist oluştur; yeni güçlü geçici parolayı özel kanalla teslim et, ilk girişte değiştir. Orthodontist kendi oturumunda yakın tarihli parola kanıtıyla Microsoft hesabını açıkça bağlar; e-posta üzerinden otomatik eşleştirme yok. Provider URL config `bearer`, tokenlar yalnız bellekte, cookie origins boş kalır. Ayrıntılı sıra [MANUAL_SETUP.md](MANUAL_SETUP.md).

## 23. Phase 4B'de kalan dağıtım/doğrulama

Güçlü hesap/HMAC kurulumu, public runtime config/CSP/bridge dahil Entra-authenticated Angular yayını; gerçek sign-in/JWT/Entra linking, reset/deactivation/refresh replay, SSM instance değişimi, DynamoDB kalıcılık/booking concurrency, S3 signed upload→event→thumbnail/idempotency/owner denial, gerçek iPhone Safari ve ölçülmüş runtime/maliyet gerekiyor. GA4 gerçek property/consent/payload/DebugView ayrıca doğrulanmalı. Gerçek GitHub OIDC CI/CD Phase 5'e ait.

## 24. Kapanış

**COMPLETE (Phase 4A).** Altyapı allocation/configuration ve sınırlı gerçek HTTPS/security kanıtı var; tam cloud uygulaması/end-to-end/Entra/GA4/OIDC tamamlandı iddiası yok. Phase 4B, frontend yayını, hesap kurulumu, DNS, commit/push veya cleanup başlatılmadan duruldu.

Özel kanıt: `.cache/phase3b/phase4a/` — before/auth, reddedilen ve uygulanan saved plan'lar, hash incelemeleri, apply logları, azure-after/aws-after/final snapshot'ları, drift/test/audit raporları. Bunlar yayın kapsamı dışında. [Güncel cleanup sınırı](CLOUD_CLEANUP_GUIDE.md) ayrıca onay gerektirir.

Otomatik onay denetimi, belge paketine eklenmiş AGENTS.md değişikliğini kapsam dışı olduğu için reddetti. Bu değişiklik çıkarıldı; AGENTS.md aynı kaldı ve yetkili rapor/belge işleri tamamlandı. Bulut apply işlemleri bu retten etkilenmedi.
