# Phase 3B.3 — Son F1 denemesi ve alternatif mimari değerlendirmesi

**7 Aralık 2026 — Provisioning kararı: NO-GO.** Yetkilendirilen son ve tek UK South Windows F1 tahsisi de reddedildi. **F1 denemeleri sona erdi.** Mevcut altyapı korundu; uygulama, fallback, DNS ve deployment değiştirilmedi. **B seçeneği mimari aday olarak CONDITIONAL GO**, ancak aşağıdaki koşullar ve yeni açık sahip onayı olmadan uygulanamaz.

## 1. UK South sonucu

Mevcut Azure CLI oturumu Cloud-Homework / Enabled / default olarak doğrulandı. AWS geçici browser oturumu aynı hesapta çalıştı; FREE / ACTIVE ve 120 USD kredi gözlendi. UK South Windows F1 katalogda mevcut; bölgesel Windows **v10.0**, preview=false, hidden=false. F1 kota API'si deneme öncesi ve sonrası **kullanım 0 / limit 30**; Total Regional VMs kullanımı/limiti **0/0**. Bunlar gerçek tahsis hakkı olarak yorumlanmadı.

İncelenen saved plan yalnız `azurerm_service_plan.app` için **create**, mevcut `azurerm_resource_group.app` için **no-op** içeriyordu: **1 create, 0 update/delete/replace**, başka kaynak/data-source eylemi yok. Windows/F1/UK South, plan hash eşleşmesi, state locking ve `parallelism=1` denetlendi. **18:40:09–18:40:22 UTC / 21:40 İstanbul**, tek `terraform apply`, **exit 1**. Tek-deneme kaydı özel kanıtta korundu; tekrar yapılmadı.

## 2. Gerçek hata

Azure yanıtının kimliklerden arındırılmış alanları:

```text
HTTP 401 Unauthorized
Code: Unauthorized
ExtendedCode: 70007
Operation cannot be completed without additional quota.
Current Limit (F1 App Service instances): 0
Current Usage: 0
Amount required for this deployment (F1 App Service instances): 1
(Minimum) New Limit that you should request to enable this deployment: 1
```

Location alanı yanıtta boş; UK South hedefi incelenen plandan doğrulandı. Bu, Azure tahsis servisinin reddidir. Kota API'sinin 0/30 göstermesi ile gerçek tahsis limitinin 0 olması arasındaki çelişki çözülmedi. Önceki başarısız kota talebi çözüm sayılmadı; yeni kota talebi, bölge denemesi veya ücretli SKU seçilmedi.

## 3. Kaynak ve state korunması

| Remote root | Managed nesne önce → sonra | Serial önce → sonra | Sonuç |
| --- | ---: | ---: | --- |
| Azure bootstrap | 6 → 6 | 8 → 8 | Kaynak/output/lineage aynı |
| AWS bootstrap | 7 → 7 | 1 → 1 | Kaynak/output/lineage aynı |
| Azure application | 1 → 1 | 3 → 4 | Yalnız mevcut boş North Europe RG; kaynak/output/lineage aynı |

Üç state yeniden uzaktan okunabildi. Başarısız apply yalnız uygulama state serial'ini ilerletti; F1 eklenmedi. Subscription genelinde App Service Plan **0**; önce/sonra Azure RG/ARM ve AWS bucket envanterleri aynı. **14 managed adres** korundu. Azure state: private, North Europe/LRS, HTTPS/TLS1.2, shared key kapalı, firewall Deny. AWS state: AES256, versioning Enabled, dört public-access block açık, IsPublic=false. Bütçe yanıtları da aynı.

Eski faz raporları ve dört provider lock dosyasının hashleri değişmedi. Yeni kanıtlar yalnız ignored/ACL-kısıtlı `.cache/phase3b/phase3b3/` altında. State edit, import, migration, force-unlock veya silme yapılmadı; AWS application backend'i başlatılmadı.

## 4. Yerel Terraform ve doğrulama

Yalnız gerekli hosting ayarları UK South'a geçirildi: [variables.tf](../infra/azure/variables.tf) `hosting_location=uksouth` varsayılanı/izinli değeri; [örnek](../infra/azure/terraform.tfvars.example), özel gerçek değişkenler ve [bölge koruma testleri](../infra/azure/tests/safety.tftest.hcl). North Europe RG/identity/vault/state, West Europe Cosmos/key-ring hedefleri ve AWS **eu-north-1** aynı. Fallback Terraform'u yazılmadı.

Terraform **1.17.3**, AzureRM **5.16.0**, AzureAD **3.10.0**, AWS **6.75.0**. Mevcut Azure backend `init -lockfile=readonly`, `fmt -check -recursive infra`, dört root `validate` başarılı. **13/13 mock test:** Azure app 5, Azure bootstrap 2, AWS bootstrap 4, AWS app 2. Mock başarı gerçek tahsis başarısı değildir. **119 uygulama dosyası değişmedi; tarihsel 144 uygulama testi yeniden çalıştırılmadı.** Başarısızlık nedeniyle kalan altyapı için yeni full plan üretilmedi.

## 5. Güvenlik taraması

Trivy tekrarlandı: **18 bulgu**, önceki listeyle aynı; **0 critical / 2 high / 5 medium / 11 low**. Önceki CMK/logging/LRS istisnaları devam ediyor; yeni bulgu yok. [Risk kaydı](REPOSITORY_SECURITY_AUDIT.md).

**220 yayın adayı dosyada Gitleaks exit 0 / 0 secret; tehlikeli yol 0; gerçek subscription/tenant/AWS hesap kimliği eşleşmesi 0; dört provider lock taramaya dahil. 280 yerel belge bağlantısı, 0 kırık; staged dosya 0.** Özel kanıt dizininde geniş kullanıcı gruplarına allow izni **0**. Private state içindeki provider-computed key/connection-string alanları yayımlanabilir kabul edilmedi; ignored çalışma alanının tamamı secretsiz ilan edilmez.

## 6. Mevcut ve öngörülen maliyet

Son bütçe GET'leri: Azure/AWS aylık actual **0 USD**; Azure yıllık actual **3,6457857 USD** önceki hesap harcaması. Aylık 5 USD uyarıları, Azure'da dört/AWS'de üç bildirim ve Azure yıllık 25 USD bütçesi korundu. Bu gecikmeli hesap verisidir, kesin fatura değildir.

| Vergi ve promosyon kredisi öncesi model | 7 gün USD | 30 gün USD |
| --- | ---: | ---: |
| Şu anda kalan state altyapısı + boş RG | **0,014720** | **0,018170** |
| Önerilen B, mevcut state dahil | **0,720540** | **1,256670** |
| B + dönem başına 0,20 USD ihtiyat | **0,920540** | **1,456670** |
| A, güvenli ağ/kimlik yolu hariç eksik alt sınır | 0,650874 | 0,980770 |
| C, ağ/kimlik + frontend dağıtımı hariç eksik alt sınır | 0,680874 | 1,010770 |

B: her dönem aynı 10.000 API çağrısı (1 GiB × 1 sn), 1.000 görsel işlemi (1 GiB × 2 sn), 1 GB görsel/versiyon, 1 GB DynamoDB veri/index, boyut/transaction çarpanları dahil 100.000 WRU/200.000 RRU, bir secret, kısa loglar, istekler, transfer ve KMS payı. Süreler ölçüm değil varsayım. DynamoDB on-demand seçeneği saatlik provisioned kapasiteye dayanmaz; depolama ücretsiz kotası ve AWS promosyon kredisi hesapta düşülmedi. [Tekrarlanabilir hesap](../scripts/estimate-fallback-costs.py), [birim fiyatlar, kapsam ve duyarlılık](FALLBACK_ARCHITECTURE_PLAN.md#cost-and-work-estimate).

Mevcut alan adına yeni satın alma, seçilen DNS kayıtlarına veya SWA/ACM entegre public TLS sertifikalarına ek ücret öngörülmüyor. Mevcut domain yenilemesi/Hostinger aboneliği yeni proje maliyeti değildir; faturaları incelenmedi. B belirtilen kullanımda **1 USD/7 gün ve 2 USD/30 gün** sınırlarını karşılıyor. Trafik, retry ve log artışı aşım yaratabilir; bütçe uyarıları harcamayı durdurmaz. A/C'nin eksik toplamları maliyet onayı değildir; güvenli ağ/kimlik maliyeti çözülmeden geçerli toplam verilemez.

## 7. Alternatif karşılaştırması

| Seçenek | İşlevsel dağılım | Temel engel | Değerlendirme |
| --- | --- | --- | --- |
| A | Azure SWA Free Angular; AWS .NET Lambda/HTTP API; Azure Cosmos; private S3/event Lambda | Cosmos gerçek free-tier kabulü, Lambda → Cosmos kısıtlı ağ ve Entra runtime kimliği çözülmedi | **NO-GO** mevcut tasarımla |
| B | Azure SWA Free Angular; AWS .NET Lambda/HTTP API, DynamoDB, private S3/event Lambda | SWA gerçek Free tahsisi, kalıcı anahtarsız içerik deployment, yetkili DNS erişimi ve runtime testleri | **Önerilen aday; CONDITIONAL GO** |
| C | AWS S3/CloudFront Angular + .NET Lambda; Azure Cosmos/uygun Key Vault | A'nın engelleri + CDN/custom TLS bölge uygunluğu ve ek maliyet | **NO-GO** mevcut tasarımla |

SWA Free için ücretli linked-backend özelliği varsayılmadı; tarayıcı doğrudan AWS API'ye gider. Blob static custom HTTPS ayrıca CDN/Front Door düzeni gerektirir. A/C'de tüm ağlara Cosmos açmak, sabit çıkışlı ücretli NAT eklemek veya AWS role credential'ını Entra JWT sanmak kabul edilmedi. Ayrıntılar ve birincil kaynaklar: [alternatif mimari planı](FALLBACK_ARCHITECTURE_PLAN.md).

## 8. Hesaba özgü erişim ve belirsizlikler

| Kontrol | Gerçek salt okunur bulgu | Kanıtlamadığı |
| --- | --- | --- |
| Azure yetki/policy | Subscription actions `*`, etkili NotActions yok; policy assignment listesi boş | Her servis için kapasite veya başarılı create |
| SWA | Mevcut site 0; subscription provider kataloğunda West Europe destekli | Free tahsis kotası: subscription usages isteği `InvalidResourceType`; genel 10-site sınırı hesapta tahsis garantisi değil |
| Cosmos | Hesap 0; West Europe Online ve regular/AZ erişimi true | Free-tier creation kabulü, gerçek RU/network/auth testi |
| Entra | App oluşturma policy'si açık; Global Administrator üyeliği | Yeni kayıt, consent, federasyon ve login başarısı |
| AWS Lambda | Fonksiyon 0, concurrency/unreserved **10**, kod alanı 300 GiB, zip 50 MiB/unzip 250 MiB | Yeni fonksiyon oluşturma ve .NET uygulamanın gerçek çalışma başarısı |
| API/DynamoDB | HTTP API 0; throttle 10.000/s; tablo 0; provisioned account R/W limitleri 80.000, tablo limitleri 40.000 | Bunlar ücretsiz kullanım kotası veya on-demand harcama sınırı değil |
| S3/secrets/SSM/ACM | Mevcut private state bucket erişilebilir; secret 0, SSM parametre 0, API domain/sertifika 0 | Fallback create/write/certificate issuance yapılmadı |
| AWS IAM | 23 ilgili eylem + 5 SSM/KMS eylemi region-context simülasyonunda allowed; eksik context yok | Free Plan özellik filtresi veya bütün resource-dependent koşullar için gerçek write garantisi |
| Free Plan | FREE/ACTIVE, 120 USD; free-tier usage listesi boş | Boş liste her servis için bedava kullanım hakkı ispatı değil |

Resmî Free Plan listesinde Lambda, HTTP API, DynamoDB, S3, Secrets Manager, SSM, KMS, ACM ve CloudFront bulunuyor; exportable ACM ve bazı cross-region özellikleri hariç. Bu genel belge, hesabın denenmemiş create yetkisini kanıtlamaz. CloudFront liste komutu exit 0/boş çıktı verdi; envanteri doğrulandı sayılmadı. Provider şemalarında gereken SWA/custom-domain ve AWS kaynakları mevcut. [AWS servis/özellik sınırları](https://docs.aws.amazon.com/accounts/latest/reference/supported-services-sign-up-new.html).

## 9. On bir zorunlu akademik gereksinim

**Aşağıdakiler tasarım eşlemesidir; cloud uygulama başarısı değildir.** `Koşullu` hücreler çözülmeden ilgili mimari kabul edilemez.

| Gereksinim | A | B | C |
| --- | --- | --- | --- |
| 1. İşlevsel multi-cloud iletişim | Azure UI → AWS API → Azure Cosmos; son yol koşullu | **Azure UI → AWS API**, kimlikli tarayıcı çağrıları | AWS API → Azure Cosmos; koşullu |
| 2. Browser frontend | Azure SWA Free | Azure SWA Free | AWS S3 + CloudFront |
| 3. Backend API | Mevcut .NET 10 Lambda + HTTP API | Aynı | Aynı |
| 4. Kalıcı veritabanı | Cosmos free tier, koşullu | DynamoDB adapter | Cosmos free tier, koşullu |
| 5. HTTP dışı event function | Ayrı S3 ObjectCreated thumbnail Lambda | Aynı | Aynı |
| 6. Private uygulama nesneleri | Private S3 + yetkili signed erişim | Aynı | Aynı; frontend bucket ayrı |
| 7. Managed secrets | Secrets Manager + SSM; Azure kimliği ayrıca çözülmeli | Secrets Manager upload imzası + SSM DP | Bunlar + uygun Key Vault; kimlik koşullu |
| 8. Entra + backend JWT | PKCE, JWT doğrulama, bound session ve rol/owner | Aynı | Aynı |
| 9. GA4 custom event | Onaylı, parametresiz `file_upload_completed` | Aynı | Aynı |
| 10. Terraform + remote state | İki mevcut backend korunur; yeni app IaC gerekli | Aynı | Aynı |
| 11. GitHub checks/plan/deploy/OIDC | AWS OIDC + Azure SWA içerik OIDC kapısı | Aynı kapı | AWS deploy OIDC + Azure IaC OIDC; henüz denenmedi |

Yalnız Azure remote state kullanan AWS-only uygulama reddedilir. B'de Azure gerçek frontend barındırır. Entra, GA4, event processor veya OIDC, deadline gerekçesiyle çıkarılamaz; hiçbir alternatif şu anda **11/11 VERIFIED** değildir.

## 10. Değişiklik ve iş yükü

B tahmini **5–8 yoğun geliştirici günü**: DynamoDB transaction/owner adapter ve bulk tutarlılık 2–3; session/Entra/DP/browser güvenliği 1–2; görsel/event 1; Terraform/OIDC/DNS/gerçek cihaz testleri 1–2, kısmen paralel ilerleyebilir. 13 Aralık 23:59 deadline'ı sıkışık; teslim garantisi değildir.

.NET backend korunur; `Amazon.Lambda.AspNetCoreServer.Hosting` HTTP API entegrasyonu değerlendirilmiştir. SQLite ve disk key ring Lambda'da kalıcı çözüm değildir. DynamoDB atomik işlem sınırları, revoke/active kontrolü, async TTL, eşzamanlı değişiklikler ve büyük arşivleme akışları korunarak adapter gerekir. SSM SecureString ile paylaşılan DP anahtarı; Secrets Manager ile upload-intent imzası önerilir. HTTP API 30 sn/10 MB ve Lambda buffered 6 MB sınırları nedeniyle görseller API üzerinden geçirilmez; private S3 signed yükleme/event işleme kullanılır. Cold-start ve native Linux bağımlılıkları gerçek ölçüm bekler. [Ayrıntılı uygulama ve güvenlik planı](FALLBACK_ARCHITECTURE_PLAN.md#existing-api-adaptation-without-rewriting-the-backend).

## 11. Önerilen mimari ve güvenlik koşulları

**B: Azure SWA Free West Europe + AWS Stockholm .NET 10 Lambda/HTTP API/DynamoDB/S3.** API cookie'si Secure/HttpOnly/host-only; mevcut yedi günlük idle/absolute session ve server-side invalidation korunur. Entra JWT + uygulama session/role/owner denetimi zorunlu; Administrator klinik verilere erişemez.

`https://toothfairy.project-domain.site` ile `https://api.toothfairy.project-domain.site` **same-site, cross-origin** olur. Credentials dahil çağrı, yalnız tam frontend origin'ine CORS, API'den alınan `X-CSRF-Token`, Origin kontrolü, mutasyonlarda antiforgery ve `no-store` gerekir. Angular'ın varsayılan XSRF davranışına cross-origin için güvenilmez. Entra top-level redirect/PKCE ve gerçek iPhone Safari testleri gerekir; aynı domain tek başına test yerine geçmez. UI/iş kuralları korunur; gerçek klinik veri kullanılmaz.

Terraform değişikliği yalnız gelecekte, ayrı onayla: uncreated F1/Cosmos/bridge hedeflerini B hedefleriyle değiştirmek; mevcut RG adresi ve iki bootstrap'ı korumak; SWA Free/custom domain, .NET Lambda/HTTP API, DynamoDB, SSM izinleri, ACM/domain/mapping ve public DNS outputs eklemek. Mevcut kaynaklara delete/replace içeren plan kabul edilmez. **Hiçbiri bu fazda uygulanmadı.**

## 12. Domain, DNS ve kalan sahip adımları

Sahip domain'in doğru olduğunu ve **yalnız Hostinger'a eriştiğini** teyit etti. Salt okunur public DNS: yetkili NS **`keaton.ns.cloudflare.com` / `penny.ns.cloudflare.com`**; iki önerilen alt alan NXDOMAIN; root CAA kaydı dönmedi. Hostinger registrar/panel erişimi, aktif Cloudflare zone'una yazma yetkisini kanıtlamıyor. **Aktif zone yönetimi mevcut yönetici/Hostinger desteği üzerinden açıklığa kavuşmalı.** Nameserver değiştirmek, root siteyi veya e-posta DNS'ini taşımak bu fazda önerilmedi/yapılmadı.

Seçilen akışta sonraki kayıtlar: **CNAME `toothfairy` → gerçek SWA default hostname**, **CNAME `api.toothfairy` → gerçek API Gateway regional target**, **ACM'nin üreteceği CNAME adı/değeri → sertifika doğrulaması**; hepsi **TTL 300 sn**. Bunlar yalnız aktif yetkili DNS paneline, yeni açık onaydan sonra girilebilir. Henüz oluşturulmamış servislerin hostname/token değerleri bilinmiyor; **uydurulmuş kopyala-yapıştır kayıt vermek mümkün değil**. [Kesin alan adları, Terraform output kaynakları, sıralama ve TLS tablosu](FALLBACK_ARCHITECTURE_PLAN.md#dns-and-free-tls-do-not-enter-records-yet) hazır; gerçek değerler onaylı allocation sonrası tamamlanmalı. Hiçbir DNS değişmedi, sertifika/domain satın alınmadı.

Kalan adımlar: B için ayrı kapsam/onay; yetkili DNS kontrolü; SWA Free uygunluğu; **kalıcı cloud deployment token'ı saklamayan Azure içerik OIDC yolunun kanıtı**; korunan GitHub plan/deploy ortamları; Entra kayıt/consent, GA4 sahip adımları; sentetik cloud verisiyle session/CSRF/role/owner/event/cold-start/Safari testleri. SWA'nın mevcut resmî action'ında hem API token girdisi hem GitHub ID token bulunuyor; `github_id_token` eklemek tek başına kalıcı anahtar sorununu çözdü sayılmadı. [Resmî action girdileri](https://raw.githubusercontent.com/Azure/static-web-apps-deploy/v1/action.yml).

## 13. Karar ve durma noktası

**F1 ve mevcut tam-stack provisioning: NO-GO.** North Europe, Norway East ve son UK South denemeleri 70007 ile başarısız. Başka F1 denemesi yapılmayacak; eski saved planlar yeniden kullanılmamalı.

**B mimarisinin sonraki tasarım/uygulama adayı olması: CONDITIONAL GO.** DNS kontrolü, Azure OIDC içerik deployment ve gerçek Free Plan/SWA allocation koşulları açık. **Şu anda fallback provisioning/deployment için GO verilmedi.** Yeni açık sahip onayı gelmeden fallback kaynak, kod, DNS, workflow veya deployment değişikliği yapılmaz. Mevcut kaynaklar, bütçeler ve tüm önceki kanıtlar korunarak duruldu; destroy, upgrade, kalıcı AWS anahtarı, commit veya push yapılmadı.
