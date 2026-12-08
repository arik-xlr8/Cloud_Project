# Phase 3A.1 — Azure hazırlık düzeltmeleri ve provisioning kararı

**Tarih: 7 Aralık 2026. Karar: CONDITIONAL GO (koşullu geçiş).** Bu karar, aşağıdaki düzeltilmiş yerel Terraform yapılandırması için ayrıca ve açıkça onaylanacak Phase 3B denemesine yöneliktir. Kaynak tahsisi, uygulama dağıtımı veya üretime hazır olma onayı değildir. Önceki tümü-North-Europe seçimi Cosmos abonelik kısıtı nedeniyle **NO-GO** kalır.

Gerekli beş Azure provider kaydı tamamlandı. Bulutta yapılan tek yapılandırma değişikliği bu kayıtlardır. Kaynak grubu, Storage, App Service, Cosmos, Key Vault, Entra uygulaması veya IAM rolü oluşturulmadı. Terraform apply/destroy, deployment, commit, push, hesap yükseltmesi ve kalıcı anahtar üretimi yapılmadı. Phase 3B başlatılmadı.

## 1. Kaydedilen Azure provider'ları ve gerekçeleri

Mevcut oturumda aktif aboneliğin **Cloud-Homework**, durumunun **Enabled**, varsayılan seçiminin **true** olduğu doğrulandı; abonelik kimliği önceki özel kanıtla karşılaştırıldı. Dört Terraform kökü incelendi. Kayıt istekleri 15:08:25–15:08:44 UTC / 18:08:25–18:08:44 İstanbul aralığında gönderildi.

| Namespace | Önceki durum | Çalıştırılan temel komut | Teknik gereklilik | Son durum |
| --- | --- | --- | --- | --- |
| Microsoft.Web | NotRegistered | `az provider register --namespace Microsoft.Web` | Windows F1 planı ve web uygulaması | Registered |
| Microsoft.DocumentDB | NotRegistered | `az provider register --namespace Microsoft.DocumentDB` | Cosmos hesabı, paylaşımlı DB, container'lar ve veri RBAC | Registered |
| Microsoft.Storage | NotRegistered | `az provider register --namespace Microsoft.Storage` | Terraform state ve ayrı uygulama anahtar deposu | Registered |
| Microsoft.KeyVault | NotRegistered | `az provider register --namespace Microsoft.KeyVault` | Standard vault ve Data Protection sarmalama anahtarı | Registered |
| Microsoft.ManagedIdentity | NotRegistered | `az provider register --namespace Microsoft.ManagedIdentity` | Uygulamaya ait user-assigned managed identity | Registered |

Komutlara doğrulanan abonelik için `--subscription`, sessiz çıktı için `--output none --only-show-errors` eklendi. Kimlik değerleri rapora kopyalanmadı. Her isteğin çıkış kodu 0; geçici Registering durumu ardından son durumlar ayrıca okundu. Kayıt kendi başına bu hizmetlerden kaynak oluşturmaz veya ücretsiz kullanım hakkını kanıtlamaz.

## 2. Nihai kayıt sınırı

Beş gerekli namespace **Registered**. `Microsoft.Authorization` önceden Registered idi; değiştirilmedi. Mevcut Terraform'da gerekmediği için `microsoft.insights` NotRegistered bırakıldı. Toplu kayıt, unregister, marketplace anlaşması veya ek izin verme yapılmadı. AzureRM yapılandırmalarında `resource_provider_registrations = "none"` korundu; Terraform ilgisiz provider'ları otomatik kaydetmeyecek.

Tekrar çalıştırılacak adım kayıt değil, mevcut durum kontrolüdür. Kayıt gerekçeleri [README](../README.md) ve [manuel kurulum belgesine](MANUAL_SETUP.md) işlendi. Yerel kanıtlar Git dışında `.cache/phase3a1/provider-registration.json` içinde tutulur.

## 3. Windows App Service F1 uygunluğu

| Kontrol | Gerçek sonuç | Kanıtın sınırı |
| --- | --- | --- |
| `az appservice list-locations --sku F1` | Windows kataloğunda North Europe var | Genel SKU kataloğu, tahsis değildir |
| Windows runtime kataloğu | `.NET 10.0 (LTS)`, `dotnet:10`, Active | Bu uygulamanın bulutta çalıştığını kanıtlamaz |
| Abonelik / North Europe kullanımı | F1 mevcut 0, limit 30 | Anlık sayaç; kapasite rezervasyonu değil |
| Aynı kullanım yanıtındaki toplam VM satırı | Total Regional VMs 0 / 0 | Görmezden gelinmedi; F1 satırından kesin tahsis çıkarılmadı |
| Microsoft.Web validation-only | Windows ServerFarm, F1, capacity 1, North Europe: **Success**, hata yok | Kaynak oluşturmaz; gerçek allocation testi değil |
| Microsoft.Web SKU listesi | Boş `value` | Ek uygunluk kanıtı olarak kullanılmadı |
| Abonelik ve miras alınan policy listesi | Görünen atama sayısı 0 | Gelecekteki bütün yazmaları garanti etmez |

Validation-only istek, resmi `Microsoft.Web/validate` API'sine `api-version=2025-03-01` ile gönderildi. URL'deki `tf-readiness-validation` kaynak grubu adı yalnızca doğrulama kapsamıydı; grup oluşturulmadı. Sonraki envanterde kaynak grubu ve ARM kaynak sayısı hâlâ 0.

Yerel tasarım `Windows`, `F1`, `.NET v10.0`, 32-bit worker, `always_on=false` kullanır. Angular production çıktısını ASP.NET publish `wwwroot` içine koyan tek paket yaklaşımı mevcut static-file/SPA-fallback koduyla uyumludur. Gerçek Windows paketi, native bağımlılıklar ve 32-bit çalışma Phase 4'te ayrıca doğrulanmalıdır; mevcut yerel testler bulut runtime kanıtı değildir.

F1 sınırları: paylaşılan işlemci, 60 CPU dakikası/gün, 1 GB RAM, 1 GB depolama; Always On ve VNet integration yok. Kısa, sentetik akademik demo için seçildi; üretim SLA/performans sözü verilmedi. Tahsis reddedilirse durulacak. B1 veya başka ücretli plana geçiş yok; alternatif bölge/servis ancak ayrı, fiyatlandırılmış sahip onayıyla değerlendirilebilir.

Kaynaklar: [CLI](https://learn.microsoft.com/cli/azure/appservice?view=azure-cli-latest), [abonelik kullanım API'si](https://learn.microsoft.com/en-us/rest/api/appservice/get-usages-in-location/list?view=rest-appservice-2025-05-01), [validation API](https://learn.microsoft.com/en-us/rest/api/appservice/validate/validate?view=rest-appservice-2025-03-01), [F1 planları](https://learn.microsoft.com/en-us/azure/app-service/overview-hosting-plans), [limitler](https://learn.microsoft.com/en-us/azure/azure-resource-manager/management/azure-subscription-service-limits).

## 4. Cosmos DB free-tier uygunluğu ve bölge düzeltmesi

Mevcut Cosmos hesabı **0**, free-tier kullanan hesap **0**. Genel provider kataloğunda bir bölgenin bulunması yeterli kabul edilmedi; aboneliğe özgü locations yanıtı ayrıca okundu:

| Bölge | Durum | Regular erişim | AZ erişim | Residency kısıtı | Karar |
| --- | --- | --- | --- | --- | --- |
| North Europe | Online | false | false | false | Bu abonelikte önceki seçim engelli |
| West Europe | Online | true | true | false | Yerel yapılandırmada seçilen veri bölgesi |

Terraform'a `data_location="westeurope"` eklendi. Cosmos **tek bölge** olarak West Europe kullanır; F1, managed identity, Key Vault ve bootstrap state North Europe'da kalır. Bu yerel değişiklik Phase 3B onayının açık parçası olmalıdır; bulutta bölge değişikliği yapılmadı.

`free_tier_enabled=true`, provisioned throughput, DB seviyesinde **400 ortak RU/s**, hesap toplam sınırı **1000 RU/s**, iki container (`records`, `identity`), Strong consistency, bir geo_location korunur. Container başına dedicated throughput, autoscale, ikinci bölge veya serverless yok. Resim dosyaları S3'te; Cosmos kayıt/index/identity için tahmini toplam <=1 GB, 25 GB ücretsiz sınırının altında. Bu depolama hedefi otomatik sert kota değildir; büyüme izlenmelidir.

Free-tier kullanımının boş olması ve bölge erişimi olumlu olsa da gerçek ücretsiz teklif kabulü kaynak oluşturma sırasında belli olur. Reddedilirse `free_tier_enabled=false` yapılmayacak, serverless'a geçilmeyecek ve ücretli alternatif denenmeyecek. [Abonelik bölge bayrakları](https://learn.microsoft.com/en-us/rest/api/cosmos-db-resource-provider/locations/list?view=rest-cosmos-db-resource-provider-2025-10-15), [free-tier kapsamı](https://learn.microsoft.com/en-us/azure/cosmos-db/free-tier).

## 5. Diğer Azure hazırlığı ve kalan sınırlar

Storage Standard_LRS / StorageV2 için North Europe ve West Europe SKU yanıtlarında restriction yok. North Europe storage kullanımı 0/250. North Europe vault ve user-assigned identity katalogda mevcut; bunların gerçek oluşturulması denenmedi. Etkin abonelik izinleri `*` içeriyor, NotActions dönmedi. Entra app-registration policy izin veriyor ve mevcut kullanıcı için Global Administrator üyeliği ayrı okundu; abonelik rolü tek başına Entra yetkisi kabul edilmedi. App registration, consent ve federated credential oluşturulmadı.

Yerel incelemede şu dört düzeltme tamamlandı:

1. **Cosmos bölgesi:** engelli North Europe yerine erişimi doğrulanan West Europe; ücretsiz teklif ve kapasite sınırları değişmedi.
2. **Anahtar deposu ağı:** F1 ile aynı bölgedeki Blob'a public outbound-IP allowlist üzerinden erişim güvenilir bir çözüm değildir; Azure Storage aynı bölge trafiğinde private adres kullanır. F1'de VNet integration yok. Uygulamanın ayrı key-ring Storage hesabı bu yüzden West Europe'a taşındı. Default Deny, IP listesi, private container, kapalı shared keys ve managed-identity RBAC korundu; ücretli ağ servisi eklenmedi. Service endpoint kullanılmadığından paired-region service-endpoint istisnası bu yol için geçerli değil. Gerçek bölgesel erişim hâlâ sonraki test kapısıdır.
3. **CI state kapsamı:** tek state hesabında `tfstate` yalnız bootstrap; yeni `appstate` yalnız application state. Gelecekteki CI reader/writer atamaları sadece appstate'e daraltıldı. Operatör iki container'a erişir; runtime hiçbir state'e erişmez. State silme izni CI'ye verilmez.
4. **Fazla vault izni:** kullanılmayan vault genelindeki Secrets User ataması kaldırıldı. Runtime yalnız ilgili anahtarda Crypto Service Encryption User / wrap-unwrap yetkisini korur. Bulutta rol değiştirilmedi.

App Service outbound IP'leri paylaşımlı olabilir; IP listesi kimlik doğrulamanın yerine geçmez. Entra/RBAC ve container kapsamları zorunlu kalır. Blob/S3 backend'leri henüz yok; authentication, gerçek lock/lease ve CI bootstrap-state erişim reddi testleri uygulanamadı. Provider probe başarısı backend başarısı sayılmadı.

Azure mevcut aylık **5 USD / 4 bildirim** bütçesi ve yıllık **25 USD / 1 bildirim** bütçesi korundu. Okunan aylık actual spend 0; yıllık değer yaklaşık 3,65 USD. Aynı gün Phase 3A'da doğrulanan Azure kredi bakiyesi 0 USD idi; Phase 3A.1'de ayrı kredi API sorgusu tekrarlanmadı. Bildirimler harcamayı durdurmaz.

Kaynaklar: [Storage ağ sınırlamaları](https://learn.microsoft.com/en-us/azure/storage/common/storage-network-security-limitations), [trusted services kapsamı](https://learn.microsoft.com/en-us/azure/storage/common/storage-network-security-trusted-azure-services), [F1/VNet tier şartı](https://learn.microsoft.com/en-us/azure/app-service/overview-vnet-integration), [Key Vault firewall](https://learn.microsoft.com/en-us/azure/key-vault/general/network-security).

## 6. AWS hazırlığı

AWS CLI **2.43.3**, mevcut geçici browser-login oturumu ve STS kimliği tekrar çalıştı. Hesap/rol özel olarak doğrulandı; kalıcı erişim anahtarı veya yeni profil gerekmiyor. Bölge **eu-north-1 / Stockholm**, ENABLED_BY_DEFAULT.

Terraform AWS provider **6.75.0** mevcut native login-session zinciriyle caller/region data-source planını **exit 0** tamamladı. AzureRM **5.16.0** / AzureAD **3.10.0** ayrı read-only probe'u da exit 0. Dolayısıyla CLI başarısından Terraform uyumluluğu varsayılmadı. `credential_process` ile geçici `aws configure export-credentials --format process` köprüsü desteklenen alternatif olarak belgeli; bu oturumda gerekmedi ve çalıştırılmadı. Export çıktısı gösterilmedi veya dosyalara yapıştırılmadı. [Browser login](https://docs.aws.amazon.com/cli/latest/userguide/cli-configure-sign-in.html), [SDK desteği](https://docs.aws.amazon.com/sdkref/latest/guide/feature-login-credentials.html).

Free Plan **FREE / ACTIVE**, kalan kredi **120 USD**, bitiş **6 Haziran 2027 13:00:59 UTC**. Bu bilgi her servisin tüm create işlemlerinin izinli olduğunu kanıtlamaz. S3 bucket sayısı 0; Stockholm Lambda, HTTP/REST API, Secrets Manager ve log grubu sayısı 0. Önceden mevcut 10 IAM rolü korunur; listelenen rollerin boundary sayısı 0, OIDC provider sayısı 0. Önceki Phase 3A'da bölge bağlamı ile olumlu IAM simulation, bu fazda yeni bir yazma izni testi olarak sunulmadı.

Lambda concurrency/unreserved **10**, code storage 300 GB, zip 50 MB / açılmış paket 250 MB. API bölgesel limit 10.000 istek/s ve burst 5.000; yerel tasarım stage limiti 2/s, burst 5. Reserved concurrency eklenmedi. List/describe ve kota sorguları çalıştı; Free Plan'ın seçili kaynakları gerçekten oluşturma izni yalnız onaylı denemede belli olabilir. Reddedilirse plan yükseltilmez.

Mevcut aylık 5 USD bütçe, 0 USD actual spend ve üç notification tekrar doğrulandı; yeni bütçe yok. Son salt okunur kontrolde Azure kaynak grubu/ARM kaynak sayısı 0/0 ve AWS oturumu geçerli kaldı. Backend'in Terraform içindeki SDK'sı provider'dan ayrıdır: S3 init/lock testi bootstrap sonrasına kalır.

## 7. On sekiz altyapı güvenlik bulgusunun tek tek kararı

Scanner **Trivy 0.77.0**; son tarama **0 critical / 2 high / 5 medium / 11 low = 18**. Hiçbir bulgu scanner suppression ile gizlenmedi. Tablo her kaynak örneğini ayrı gösterir. “Koru” kararı, yalnız sentetik akademik ortam için Phase 3B kapsamıyla incelenecek istisnadır; üretim güvenliği belgesi değildir. Aşağıdaki satırlarda ücretli CMK/logging/tracing eklenmedi; mevcut korumalar korunur. Dört ilave manuel bulgu ve yapılan düzeltmeler bölüm 5'tedir.

| # / kural / önem | Etkilenen Terraform kaynağı | Gerçek etki | Düşük maliyetli değerlendirme ve yapılan işlem | Kalan risk / istisna gerekçesi |
| --- | --- | --- | --- | --- |
| 1 AWS-0017 LOW | `infra/aws: aws_cloudwatch_log_group.api` | Projeye ait CMK yok; AWS-managed şifreleme var | Mevcut şifreleme ve 7 gün retention korundu; ücretli CMK eklenmedi | Ayrı key-policy kontrolü yok; log sadece request ID/status/length |
| 2 AWS-0017 LOW | `infra/aws: aws_cloudwatch_log_group.function["bridge"]` | Log anahtarı proje kontrolünde değil | AWS-managed encryption / kısa retention korundu | Gelecek handler token, URL veya klinik body loglamamalı |
| 3 AWS-0017 LOW | `infra/aws: aws_cloudwatch_log_group.function["processor"]` | Projeye ait log CMK yok | Mevcut encryption korundu; ek anahtar maliyeti yok | Görsel bytes/kişisel metadata loglanmamalı |
| 4 AWS-0066 LOW | `infra/aws: aws_lambda_function.workflow["bridge"]` | X-Ray trace yok | Mevcut sınırlı loglar korundu; isteğe bağlı tracing eklenmedi | Teşhis ayrıntısı azalır; token/body trace riski ve ek kullanım maliyeti önlenir |
| 5 AWS-0066 LOW | `infra/aws: aws_lambda_function.workflow["processor"]` | Event trace yok | Süre/retry sınırları ve loglar korundu | Phase 4'te güvenli işlem-sonuç korelasyonu gerekir |
| 6 AWS-0098 LOW | `infra/aws: aws_secretsmanager_secret.intent_signing` | Secret AWS-managed key ile şifreli | Named-secret GetSecretValue korunur; Terraform'a secret value eklenmedi | Ayrı CMK engeli yok; değer başlatma/rotation Phase 4 |
| 7 AZU-0001 LOW | `infra/azure: azurerm_windows_web_app.app` | Client TLS sertifikası zorunlu değil | HTTPS/TLS1.2 ve tasarlanan browser/local/Entra auth korundu | Uygulama auth/CSRF/owner testleri dağıtım öncesi zorunlu |
| 8 AZU-0003 MEDIUM | `infra/azure: azurerm_windows_web_app.app` | Platform EasyAuth kapalı | Tasarlanan local + Entra uygulama session modeli korundu; bypass eklenmedi | Bulut adapter'ları tamamlanmış değil; anonim klinik erişim varsa dağıtım bloke |
| 9 AZU-0057 MEDIUM | `infra/azure: azurerm_storage_account.keyring` | Blob operation audit yok | Sırf scanner için logging açılmadı; private/encrypted/Deny korundu | Forensic ayrıntı sınırlı; gerçek allow/deny testleri gerekir |
| 10 AZU-0058 LOW | `infra/azure: azurerm_storage_account.keyring` | LRS, bölgesel replika yok | LRS korundu; West Europe seçimi replika değildir | Bölgesel kesinti demo riski; anahtar/version recovery korunmalı |
| 11 AZU-0060 MEDIUM | `infra/azure: azurerm_storage_account.keyring` | Storage CMK yerine Microsoft-managed key | Platform + infrastructure encryption korundu; içerik ayrıca Key Vault ile sarılacak | Uygulama key wrapping, Storage CMK ile aynı kontrol değildir |
| 12 AZU-0057 MEDIUM | `infra/bootstrap/azure: azurerm_storage_account.state` | Blob data-operation audit yok | Versioning/private Entra/firewall korundu; CI appstate'e ayrıldı | Version geçmişi tam erişim günlüğü değildir; güvenilir operatör/runner gerekir |
| 13 AZU-0058 LOW | `infra/bootstrap/azure: azurerm_storage_account.state` | State LRS, geo-replica yok | LRS korundu; migration öncesi özel offline backup runbook'ta | Bölgesel felakette recovery zorlaşabilir; üretim DR iddiası yok |
| 14 AZU-0060 MEDIUM | `infra/bootstrap/azure: azurerm_storage_account.state` | Storage-account CMK yok | Microsoft-managed + infrastructure encryption; shared keys kapalı | State hassas kalır; şifreleme authorization yerine geçmez |
| 15 AWS-0089 LOW | `infra/aws: module.images.aws_s3_bucket.this` | S3 server access log yok | Private/versioned/TLS-only/IAM korundu; ek logging bucket yok | Object-operation forensic ayrıntı sınırlı; anonim/yabancı owner reddi test edilecek |
| 16 AWS-0089 LOW | `infra/bootstrap/aws: module.state.aws_s3_bucket.this` | State access-log hedefi yok | Versioning ve application-key/lockfile IAM korundu | Version history access audit değildir; state okuyan principal güvenilir olmalı |
| 17 AWS-0132 HIGH | `infra/aws: module.images.aws_s3_bucket.this` | SSE-S3 AES256 var; customer-managed KMS yok | Şifreleme, dört public block, BucketOwnerEnforced/TLS korundu; ücretli CMK yok | Ayrı CMK key-policy engeli yok; sentetik-only istisna, public/unencrypted storage değil |
| 18 AWS-0132 HIGH | `infra/bootstrap/aws: module.state.aws_s3_bucket.this` | State SSE-S3 ile şifreli; projeye ait CMK yok | Şifreleme/versioning/scoped temporary IAM korundu | Object okuma yetkili principal'a karşı ikinci CMK engeli yok; private state şart |

İki HIGH etiketi şifrelemenin kapalı olduğu anlamına gelmez; ayrı customer-managed key kontrolü önerisidir. İncelemede çözülmeden bırakılmış public-object, secret exposure veya auth bypass kusuru saptanmadı. Bu, gelecekteki runtime'ın güvenli olduğunun kanıtı değildir. Gerçek bir kritik/yüksek riskli authentication, izinsiz erişim, state/secret sızıntısı veya kullanıcılar arası izolasyon kusuru çıkarsa provisioning/deployment durmalıdır; istisna tablosu böyle bir kusuru meşrulaştırmaz.

Özel kontroller: S3 public-block/TLS/ownership; yalnız gerekli IAM actions ve object prefix'leri; exact immutable GitHub subject/branch; CI default false; state/runtime ayrımı; Terraform'da secret value olmaması; HTTP API'nin dört route'unda JWT authorizer; Cosmos local-auth kapalı/data RBAC; incoming-only S3 event. API JWT tek başına yeterli değil: Phase 4 bridge exact caller/role, uygulama owner ve klinik attachment yetkisini ayrıca uygulamalı. Mevcut Lambda scaffold fail-closed; gerçek upload/işleme henüz uygulanmış sayılmıyor. [Ayrıntılı audit ve ilk-push prosedürü](REPOSITORY_SECURITY_AUDIT.md).

## 8. Güncel maliyet

`python scripts/estimate-cloud-costs.py` yeniden çalıştırıldı. Yedi ve otuz gün için aynı toplam etkinlik varsayılır; storage/aylık secret maliyeti süreye göre değişir. Modelde 1.000 image event, 10.000 bridge request, küçük storage/log hacimleri, provider başına 1 GB internet çıkışı ve Azure için iki yönün toplamı **2 GB bölgeler arası trafik** vardır. F1 ve Cosmos ücretsiz kabul edilirse sıfır; ücretli hosting alternatifi yok.

| USD, vergi hariç | 7 gün | 30 gün |
| --- | ---: | ---: |
| Brüt kullanım modeli, kredi öncesi | 0,507844 | 0,839243 |
| AWS kısmı / uygun kullanım için beklenen kredi tüketimi | 0,340523 | 0,668733 |
| Azure kısmı / internet ücretsiz kotası öncesi nakit | 0,167321 | 0,170510 |

Azure Europe-to-Europe çıkışı 0,02 USD/GB üzerinden 0,04 USD modelde. North Europe ve West Europe Blob meter fiyatları ayrı kullanıldı. Azure internet ilk 100 GB/ay hakkı kullanılabiliyorsa 0,087 USD rezerv düşer; AWS kredisi uygun kalırsa beklenen nakit her iki dönem için yaklaşık **0,08–0,17 USD**. Azure doğrulanmış kredi 0; AWS mevcut kredi 120 USD. Brüt, kredi ve cepten ödeme birbirine karıştırılmadı. Diğer hesap harcamaları, trafik, vergi, sürüm birikimi ve retry/timeout bu tahmini aşabilir. Bütçeler sert tavan değildir.

Birimler/varsayımlar [maliyet belgesinde](COST_ESTIMATE.md). Kaynaklar [Azure retail API](https://learn.microsoft.com/en-us/rest/api/cost-management/retail-prices/azure-retail-prices), [bölgeler arası ve internet transferi](https://azure.microsoft.com/en-us/pricing/details/bandwidth/) ve maliyet belgesindeki resmi Stockholm AWS fiyat listeleri. Bu bir fatura garantisi değildir.

## 9. Gerçek doğrulama ve test sonuçları

| Kontrol | Sonuç / kapsam |
| --- | --- |
| `terraform fmt -check -recursive infra` | Başarılı |
| Dört kökte `init -backend=false -input=false -lockfile=readonly` | Başarılı; remote backend oluşturulmadı/kullanılmadı |
| Dört kökte `validate -json` | valid=true, 0 hata, 0 uyarı |
| Azure bootstrap mock test | 2 başarılı |
| AWS bootstrap mock test | 4 başarılı |
| Azure uygulama mock test | 4 başarılı |
| AWS uygulama mock test | 2 başarılı |
| Toplam altyapı testi | **12 başarılı, 0 başarısız**; hepsi mock provider / plan, gerçek apply yok |
| Yeni güvenlik regresyonları | Aynı bölge key-ring seçimi reddedilir; CI appstate ile sınırlıdır ve bootstrap container ayrıdır |
| AWS ve Azure provider auth probe | Her ikisi exit 0; data-source-only plan |
| Trivy 0.77.0 | 18 bulgu; dağılım ve kararlar bölüm 7'de; temiz-scan iddiası yok |
| actionlint | Başarılı; remote workflow çalıştırılmadı |
| Lambda deterministic packaging | İki ardışık paketleme aynı hash'leri verdi; scaffold runtime işlevi kanıtlanmadı |
| Uygulama korunumu | 119 application candidate dosyasının önce/sonra hash'i aynı; değişen 0 |
| Yerel erişim | localhost ve 127.0.0.1 frontend health 200; backend health 200; anonim patients endpoint 401 |
| Uygulama regresyon baseline'ı | Önceki Phase 3A'da **144 başarılı**; bu altyapı fazında tam uygulama suite'i **yeniden çalıştırılmadı** |
| Gitleaks release-candidate scan | 214 dosya; **0 secret bulgusu, 0 tehlikeli candidate yolu**, exit 0 |
| Belge bağlantıları | **235 yerel yol / 0 kırık**, **64 public HTTPS URL / 0 başarısız** |

İlk yeni mock testinde hesaplanan resource ID plan aşamasında unknown kaldı; plan-time mock override düzeltilince tekrar koşum geçti. Bu geçici test hatası gizlenerek başarılı sayılmadı. Mock plan testleri kapasite, gerçek IAM, uygulama owner izolasyonu veya ücretsiz teklif kanıtı değildir.

Son secret audit snapshot'ında 38.113 ignored dosya envantere alındı; ilgili 111 runtime metin dosyası ayrıca tarandı. Audit snapshot'ları oluşturuldukça ignored dosya sayısı büyür. **39 redacted match**: 32'si önceki ignored TLS/Data Protection/yerel-demo backup materyali, 7'si yeni hash-baseline dosyasında SHA-256 digest yanlış pozitifi. Tüm 119 baseline değerinin dosya hash'i olduğu doğrulandı. Bu materyal release candidate içinde değil; secret değerleri gösterilmedi veya silinmedi. Binary DB/resim içerikleri taranmadı; bütün workspace'in sırsız olduğu iddia edilmiyor. Ayrıntılar [repository audit](REPOSITORY_SECURITY_AUDIT.md) belgesinde. Ham scan/plan/account logları `.cache/phase3a*` altında ignored; yayımlanabilir kanıt bu temizlenmiş rapordur. Önceki dependency audit bulguları Phase 3A raporunda tutulur; bağımlılıklar bu fazda değiştirilmedi.

## 10. GitHub hazırlığı ve güvenli ilk push

Origin `https://github.com/arik-xlr8/Cloud_Project.git` ile eşleşir. Authenticated GET/git read başarılı; remote **public**, empty, branch/tag ref **0**, default branch adı main. Henüz commit olmadığı için fiilen remote main branch yok. Local repo unborn main; HEAD/commit yok, staging yapılmadı. Şu an history reconciliation gerekmiyor; ilk push öncesi remote yeniden kontrol edilir. API push/admin yetkisi bildirdi; yazma ile denenmedi.

GitHub immutable OIDC subject kullanımını doğruladı. Gelecekteki trusted-plan environment ve main branch subject'leri exact olacak; wildcard yok. Environment sayısı 0; account plan API'den doğrulanamadı. Mevcut Actions ayarı açık olsa da bu fazda cloud deployment workflow etkinleştirilmedi, remote job çalıştırılmadı. Yerel kalite workflow'u cloud credential almaz.

**İlk push şimdi yapılmayacak.** Ayrı commit/push talimatı sonrasında sıralama: exact origin/boş refs/unborn HEAD kontrolü → candidate secret audit ve local checks → yalnız açık kaynak listesiyle `git add` → staged dosya ve whitespace inceleme → Gitleaks dir → onay kapsamındaki commit → Gitleaks history → remote hâlâ boş kontrolü → `git push -u origin main`. Her başarısız adımda durulur. Eksiksiz kopyalanabilir komutlar [audit belgesindeki Safe first-push procedure](REPOSITORY_SECURITY_AUDIT.md#safe-first-push-procedure--not-executed) bölümündedir. Remote değişmişse force push/unrelated-history merge yok; önce mevcut geçmiş incelenir. `.cache`, `.local`, state/plan/secret ve klinik veriler staging'e alınmaz.

## 11. Kalan sahip/operatör adımları

1. Phase 3B'yi **ayrıca** onaylamak: F1/vault/state North Europe, Cosmos/key-ring West Europe, AWS eu-north-1; rapordaki maliyet ve sentetik-only scanner istisnaları kapsamda olmalı.
2. Kaynak suffix'i ve gerçek operator public IPv4 CIDR'lerini ignored değişkenlerde hazırlamak; örnek documentation IP'lerini kullanmamak. Sohbetten credential gönderilmesi gerekmiyor. Oturum süresi dolmuşsa mevcut browser-login yöntemleriyle yenilemek.
3. Plan öncesi F1 spesifik validation/kota, Cosmos West Europe erişimi ve boş free-tier hakkı, AWS plan/kredi/bütçe/kimlikleri tekrar kontrol etmek. Bir create reddi ücretli fallback izni değildir.
4. Gerçek bootstrap sonrası backend authentication ve locking; ileride CI için appstate allow/bootstrap deny testlerini tamamlamak. CI federation şimdilik false; runner ağı ve repo protection Phase 5 incelemesinde.
5. Phase 4 öncesi bulut adapter'larını ve Entra/runtime güvenlik kontrollerini tamamlamak; production AllowedHosts placeholder'ını gerçek hostla değiştirmek; güvenli yeni account initialization ve yalnız sentetik veri. Yerel DB veya zayıf geçici demo parolası buluta taşınmayacak. Ignored eski credential kopyalarının retention/rotation işlemi ayrıca yönetilmeli.

Bu fazın tamamlanması yukarıdaki gelecek işleri otomatik olarak yetkilendirmez.

## 12. Phase 3B için kesin sıra ve durma noktaları

1. Açık Phase 3B onayını ve düzeltilmiş bölge/kaynak kapsamını kaydet; ilgili hesap/tenant/region/plan/kota/provider/free-tier envanterini tekrar doğrula. Başkasına ait kaynaklara dokunma.
2. Ignored variables/backend örneklerini gerçek non-secret identifier/CIDR ile doldur; CI kapalı. fmt/validate/mock/probe/package kontrollerini çalıştır. Planlarda F1, explicit free tier, shared 400 RU/s, tek Cosmos bölgesi, default Deny ve sınırlı IAM şartlarını denetle.
3. **Azure bootstrap** için planı özel dosyaya kaydet, tam kaynak/değişiklik listesini incele; yalnız onaylı planı uygula. State account, tfstate/appstate private container ve operator RBAC'ı doğrula. Ortamda private Entra Blob erişimi başarısızsa shared keys/firewall açma; dur.
4. **AWS bootstrap** için ayrı plan inceleme/uygulama; private SSE-S3/versioned state bucket, TLS/public-block kontrolleri. CI/OIDC oluşturma kapalı. Her iki local bootstrap state'i Git dışında güvenle yedekle.
5. Azure bootstrap'ı `tfstate/bootstrap/azure.tfstate`, AWS bootstrap'ı `bootstrap/aws.tfstate` key'lerine review edilen migration ile taşı; lineage/serial ve gerçek lock/lease kontrolü yap. Application root'larını Azure `appstate/application/azure.tfstate`, AWS `application/aws.tfstate` ile initialize et. Beklenmedik state'i overwrite etme; auth hatasında kalıcı key oluşturma.
6. **Azure application** planını incele: North Europe Windows F1/vault/MI, West Europe Cosmos/key-ring, explicit free tier/400 shared RU/s, gerekli Entra/RBAC, exact default-host redirects. Yalnız onaylı planı uygula; tahsis/offer reddinde dur ve oluşmuş kısmi kaynakları raporla. Ücretli SKU/free-tier kapatma otomatik denemesi veya yetkisiz destroy yok.
7. F1/Cosmos gerçek SKU/region/throughput/free-tier, identity, private storage ve firewall/RBAC envanterini doğrula. AWS'ye yalnız non-secret Azure identity/audience/issuer/actual-origin çıktılarını aktar. Global ad çakışmalarını yeni planla çöz; mevcut kaynağı körlemesine import/replace etme.
8. **AWS application** scaffold ZIP'lerini deterministik paketle; ayrı AWS planını incele/uygula. Private image bucket, incoming-only notification, JWT route'ları, scoped roles, iki fail-closed Lambda, kısa loglar ve Secrets Manager **metadata-only** doğrula. Secret value veya gerçek uygulama deployment'ı bu sıranın parçası değil.
9. Kaynak ve maliyet snapshot'ı al; **Phase 3B sınırında dur**. Phase 4'te ayrıca onaylı runtime implementation/deployment ve gerçek negatif testler; Phase 5'te korumalı OIDC/CI. Cross-region key-ring + Key Vault wrap/unwrap, Cosmos owner izolasyonu ve gerçek bridge token enforcement workload açılmadan kanıtlanmalı.

Komut ayrıntıları [bootstrap runbook](TERRAFORM_BOOTSTRAP_GUIDE.md) ve [deployment planında](CLOUD_DEPLOYMENT_PLAN.md). Bu raporda gelecek apply/migration anlatılması, bu fazda çalıştırıldığı anlamına gelmez.

## 13. Nihai karar

**CONDITIONAL GO — yalnız düzeltilmiş yerel tasarım ve ayrı onaylı, hata halinde duran Phase 3B provisioning denemesi için.** Önceki kayıt engelleri giderildi; belirlenen Cosmos bölge engeli ve yerel network/state-permission kusurları düzeltildi. Kalan belirsizlikler gerçek F1 kapasitesi, Cosmos free-tier kabulü, AWS Free Plan servis yaratma izinleri ve henüz var olmayan backend/runtime kaynaklarının data-plane doğrulamasıdır. Bunlar ücretli plana geçmeden ve kullanıcı verisi yüklemeden, onaylı oluşturma/erişim denemesindeki durma koşullarıyla çözülebilir.

North Europe Cosmos'a geri dönmek, ücretsiz teklifi kapatmak, F1 yerine ücretli SKU seçmek, broad IAM/OIDC veya açık storage kullanmak bu kararı geçersiz kılar. Gerçek yüksek riskli auth/secret/public-object/owner-isolation kusuru ortaya çıkarsa **NO-GO**. Runtime uygulaması henüz bulutta hazır olmadığından deployment için GO verilmedi.

**Yetki sınırı teyidi:** yalnız gerekli beş Azure provider registration değiştirildi. Uygulama kaynakları oluşturulmadı; Terraform apply/destroy, deployment, commit/push, duplicate budget veya paid-plan upgrade yapılmadı. Onaylı uygulama kodu/UI ve yerel veriler korundu. Phase 3A.1 tamamlanıp Phase 3B öncesinde duruldu.
