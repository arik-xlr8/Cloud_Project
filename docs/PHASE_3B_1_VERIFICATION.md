# Phase 3B.1 — Azure F1 kota incelemesi

**7 Aralık 2026, 17:55–18:03 UTC. Karar: yalnız ayrı onaylı, tek bir Norway East F1 tahsis denemesi için CONDITIONAL GO.** Tam altyapıya devam için GO yok. North Europe sorunu çözülmüş sayılmıyor; Container Apps bugün hazır bir alternatif değil. Bu faz yalnız salt okunur inceleme yaptı.

## 1. Kota çelişkisinin gerçek sonucu

- **Cloud-Homework / Enabled**, önceki subscription ve tenant ile eşleşiyor. North Europe için hem Microsoft.Web usages **2025-05-01 / 2026-08-01**, hem Microsoft.Quota **2025-09-01** aynı sonucu verdi: **F1 kullanım 0, limit 30**. F1 kaydı `isQuotaApplicable=true`.
- Portalda yapılan talep API'de bulundu: **17:49:25 UTC**, istenen limit **31**, son durum **Failed**, hata **`QuotaNotAvailableForResource`**. Activity Log'daki `Accepted`, isteğin kabul edilip işleme alınmasıdır; sonucun başarılı olduğu anlamına gelmez. Yeni talep gönderilmedi.
- North Europe **Total Regional VMs: 0/0**, fakat quota kaydında **`isQuotaApplicable=false`**. Bu Microsoft.Web satırıdır; Microsoft.Compute vCPU kotasıyla aynı şey değildir. Tek başına sıfırı zorunlu tahsis engeli veya bölgesel 30'u kesin kapasite kanıtı saymadım.
- Önceki gerçek Terraform hatası yeniden okundu: **HTTP 401 / 70007**, `Current Limit (F1 App Service instances): 0`, kullanım **0**, gereken **1**. Hata kota bildiriyor; OS/runtime reddi bildirmiyor. RG oluşturma başarılıydı. Bu fazda create tekrarlanmadı.

**Sonuç:** portalın sonradan gösterdiği **0/1**, kalıcı kota artışı olarak API tarafından doğrulanmıyor. Bunun UI/istek gösterimi mi, ayrı tahsis denetimi mi olduğunu mevcut kayıtlar kesin açıklamıyor. Yönetim API'sindeki 30 ile create servisinin uyguladığı 0 arasındaki çelişki devam ediyor; başarısız 31 talebi bunu çözmüş değildir. [Kota GET](https://learn.microsoft.com/en-us/rest/api/quota/quota/get?view=rest-quota-2025-09-01), [talep durum API'si](https://learn.microsoft.com/en-us/rest/api/quota/quota-request-status/list?view=rest-quota-2025-09-01).

## 2. Bölgesel bulgular

Her satırda **Windows F1 SKU kataloğu mevcut** ve bölgesel runtime API'sinde **Windows `v10.0`, preview=false, hidden=false** görüldü. Bunlar hizmet desteğidir; bu abonelikte gerçek F1 tahsis başarısı değildir. `—`, F1 kota satırının gelmediğini belirtir; 0 veya sınırsız anlamına gelmez. Değerler **kullanım/limit**.

| Bölge | F1 kotası | Total Regional VMs | Tahsis değerlendirmesi |
| --- | ---: | ---: | --- |
| North Europe | 0/30 | 0/0 | Önceki gerçek create 0 limit nedeniyle reddedildi; sorun sürüyor |
| West Europe | — | 0/30 | F1 GET `InvalidResourceName`; F1 kotası bilinmiyor |
| Sweden Central | — | 0/30 | F1 GET `InvalidResourceName`; F1 kotası bilinmiyor |
| Germany West Central | 0/0 | 0/0 | Pozitif F1 kotası yok |
| France Central | 0/0 | 0/0 | Pozitif F1 kotası yok |
| UK South | 0/30 | 0/0 | Açık F1 kotası var; gerçek tahsis denenmedi |
| Switzerland North | 0/0 | 0/0 | Pozitif F1 kotası yok |
| **Norway East** | **0/30** | **0/0** | **Ek Avrupa incelemesindeki ilk deneme adayı; tahsis doğrulanmadı** |
| Poland Central | — | 0/30 | Katalog/runtime uygun; F1 kotası bilinmiyor |
| UK West | — | 0/30 | Katalog/runtime uygun; F1 kotası bilinmiyor |
| Italy North | — | 0/30 | Katalog/runtime uygun; F1 kotası bilinmiyor |
| Spain Central | — | 0/30 | Katalog/runtime uygun; F1 kotası bilinmiyor |

North Europe, UK South ve Norway East doğrudan F1 quota GET sonucu **30 / applicable=true**. Germany West Central, France Central ve Switzerland North aynı kontrolde **0 / applicable=true**. North Europe, Norway East, West Europe ve Sweden Central'ın incelenen toplam kota kayıtları **applicable=false**. West Europe/Sweden Central tam quota listesi de yalnız bu toplam satırı döndürdü. Dolayısıyla bu bölgeleri “30 F1 hakkı var” diye sınıflandırmak yanlış olur. [Bölgesel kullanım API'si](https://learn.microsoft.com/en-us/rest/api/appservice/get-usages-in-location/list?view=rest-appservice-2025-05-01), [runtime API'si](https://learn.microsoft.com/en-us/rest/api/appservice/provider/get-web-app-stacks-for-location?view=rest-appservice-2026-07-15).

**Deneme sıralaması, garanti sıralaması değil:**

1. **Norway East:** açık F1 kotası + Windows/.NET 10; AWS Stockholm'a coğrafi yakınlık; West Europe Cosmos/key ring ile aynı bölge sorununa yol açmaz. F1 fiyatı değişmez. North Europe ile benzer quota görünümü bulunduğundan aynı create reddi burada da mümkündür.
2. **UK South:** öncelikli yedi bölge içindeki alternatif açık pozitif F1 kaydı; West Europe'a yakın, Stockholm'a Norway East'ten daha uzak. Gerçek tahsis yine bilinmiyor.
3. **Sweden Central:** AWS Stockholm'a yakın ve key ring ayrı bölgede kalır; ancak eksik F1 quota kaydı yüzünden önceki iki adaydan daha az açık kota kanıtı var.
4. **West Europe:** hedef Cosmos'a en yakın; F1 kotası belirsiz ve mevcut key ring ile aynı bölgede olur. Ayrı key-ring bölgesi değişkeni ve yeni ağ incelemesi gerektirir. Poland Central, UK West, Italy North, Spain Central daha güçlü kota kanıtı sunmuyor.

Bu yakınlık sıralaması coğrafi değerlendirmedir; gecikme ölçülmedi. **West Europe Cosmos henüz oluşturulmuş değil, onaylı hedef bölgedir.** North Europe yeniden denemesi için yeni bir çözüm kanıtı; F1 limiti 0 olan üç bölge içinse pozitif kota kanıtı gerekir.

## 3. Container Apps Consumption alternatifi

**Teknik olarak uyarlanabilir; mevcut abonelikte provisioning için NO-GO.** Yedi öncelikli bölgede Microsoft.App usages GET, **ManagedEnvironmentCount kullanım 0 / limit 0** döndürdü. Microsoft.App **NotRegistered**, Microsoft.Network Registered. Kayıt yapılmadı; registration sonrasında kotanın değişip değişmeyeceği bilinmiyor. Ortam yokken ortamın consumption-core kotası da doğrulanamaz. App Service kotasından bağımsız olması, otomatik olarak kullanılabilir olduğu anlamına gelmez. [ACA kota kapsamları](https://learn.microsoft.com/en-us/azure/container-apps/quotas).

| Alan | Gerekli uyarlama / sınır |
| --- | --- |
| OS ve .NET | Windows hosting yerine `linux/amd64` ASP.NET 10 container; Angular statikleri aynı pakette. SkiaSharp/native bağımlılıklar, ICU/tzdata ve bellek ayrıca test edilmeli. Uygulama bu fazda değiştirilmedi |
| Managed identity / Cosmos | Mevcut tasarımdaki user-assigned identity ve Cosmos data RBAC korunabilir; West Europe free-tier/400 shared RU/s şartları değişmez |
| Key Vault / oturumlar | Key-scoped wrap/unwrap + harici Blob Data Protection key ring korunur; geçici container diski kalıcı oturum anahtar deposu olamaz |
| Entra / AWS | API/SPA/bridge kayıtları ve audience/role modeli korunur; yeni HTTPS FQDN için redirect, CORS, AllowedHosts ve proxy/HTTPS davranışı doğrulanır |
| Ağ | ACA outbound IP'leri değişebilir. Mevcut App Service `possible_outbound_ip_address_list` doğrudan taşınamaz. Cosmos/Vault/Blob Deny kurallarını koruyan ağ yolu çözülmeden GO yok; NAT/private endpoint/özel ağ maliyeti gizlice eklenemez |
| Terraform | Sabit AzureRM 5.16.0, `azurerm_container_app_environment` ve `azurerm_container_app` destekliyor. F1 plan/webapp yerine bunlar; yalnız Consumption profili, tek revision, min=0/max=1, başlangıçta 0.5 CPU/1 GiB, HTTPS ingress ve health probe gerekir |
| OIDC / yayınlama | Exact repo/subject ve ayrı plan/deploy kimlikleri korunur; App Service publish izni ACA güncelleme kapsamına yeniden tasarlanır. Bu izin container ayarlarını da değiştirebildiğinden ayrıca incelenmeli. Federation false kalır; image build/publish ve gerçek OIDC sonraki fazdır |
| Yan maliyetler | ACR, NAT, Dedicated profil, paid monitoring veya private endpoint varsayılan olarak eklenmez. Onaylı secretsiz public image/digest ve stream-only log seçeneği değerlendirilebilir; kalıcı log olmamasının audit sınırı kaydedilmeli |

[Linux container desteği](https://learn.microsoft.com/en-us/azure/container-apps/containers), [managed identity](https://learn.microsoft.com/en-us/azure/container-apps/managed-identity), [ağ ve outbound IP sınırları](https://learn.microsoft.com/en-us/azure/container-apps/networking), [sabit provider environment şeması](https://raw.githubusercontent.com/hashicorp/terraform-provider-azurerm/v5.16.0/website/docs/r/container_app_environment.html.markdown), [app şeması](https://raw.githubusercontent.com/hashicorp/terraform-provider-azurerm/v5.16.0/website/docs/r/container_app.html.markdown).

## 4. Maliyet karşılaştırması

USD, vergi/promosyon kredisi öncesi; gerçek fatura değildir. F1 bölgesini **yalnız hosting için** Norway East'e taşımak state/vault/data bölgelerini değiştirmez; önceki Avrupa içi trafik rezervi korunur. F1 gerçekten kabul edilirse hosting ücretsizdir. [F1 fiyatı](https://azure.microsoft.com/en-us/pricing/details/app-service/windows/), [mevcut kullanım modeli](COST_ESTIMATE.md).

| Senaryo | 7 gün | 30 gün |
| --- | ---: | ---: |
| Şu an kalan iki state altyapısı + boş RG | 0,014720 | 0,018170 |
| Norway East F1 kabul edilirse tam hedef model | 0,507844 | 0,839243 |
| ACA örneği, aylık ücretsiz hak tamamen uygunsa | 0,507844 | 0,839243 |
| Aynı ACA örneği, ücretsiz hak kullanılabilir değilse | 0,889844 | 2,463243 |

ACA örneği: Sweden Central, tek 0.5 vCPU/1 GiB replica, dönem boyunca **7 / 30 toplam aktif saat**, 10.000 HTTP isteği; startup/cooldown bu saat bütçesine dahil olmalı, ölçülmüş süre değildir. Güncel Retail Prices API: aktif CPU **0,000024 USD/vCPU-s**, bellek **0,000003 USD/GiB-s**, istek **0,40 USD/milyon**. North Europe aynı; West Europe sırasıyla **0,000034 / 0,000004 / 0,56**. Yalnız ACA compute/request liste bedeli **0,382 / 1,624 USD**.

ACA aylık ücretsiz hakları abonelik genelinde **180.000 vCPU-s, 360.000 GiB-s, 2 milyon HTTP isteği**; kullanılabilirliği ve gerçek tahsis ayrıca doğrulanmalı. 0.5/1 için iki compute hakkı da 100 aktif saatte dolar. Aynı ayda 720 saat sürekli aktif kullanım, haklar sonrası yalnız compute için yaklaşık **33,48 USD** olur. Scale-to-zero ve bütçe bildirimi sert harcama sınırı değildir. Ağ/registry/kalıcı log çözümü eklenirse bu örnek tam maliyet sayılmaz. [ACA faturalama](https://learn.microsoft.com/en-us/azure/container-apps/billing), [resmî fiyat API'si](https://learn.microsoft.com/en-us/rest/api/cost-management/retail-prices/azure-retail-prices).

**30 günlük hak-dışı ACA örneği önceki 2 USD onay eşiğini aşıyor; bu koşulda provisioning önerilmez.** Önceki aylık budget actual=0 kayıtları bu fazın yeni faturası diye sunulmadı; mevcut AWS kredisi ve Azure kredi yokluğu [Phase 3B](PHASE_3B_VERIFICATION.md) snapshot'ıdır. Bu fazdaki okuma trafiği küçüktür fakat mutlak sıfır ücret iddiası yok.

## 5. Norway East denemesi için kesin Terraform değişiklikleri

**Aşağıdakiler öneridir; hiçbir `.tf`, gerçek `.tfvars` veya backend dosyası değiştirilmedi.** `var.location` değerini topluca değiştirmeyin: mevcut North Europe RG'sini replacement'a götürebilir; state/vault/identity yerleşimini de gereksiz değiştirir.

1. `infra/azure/variables.tf`: ayrı `hosting_location` ekleyin; mevcut `location=northeurope` ve guard korunur:

```hcl
variable "hosting_location" {
  type    = string
  default = "northeurope"
  validation {
    condition     = contains(["northeurope", "norwayeast"], var.hosting_location)
    error_message = "Use only the reviewed hosting regions."
  }
}
```

2. Aynı dosyada `data_location` kontrolünü `var.data_location == "westeurope" && var.data_location != var.hosting_location` yapın; açıklamasını hosting ayrımına göre düzeltin.
3. `infra/azure/main.tf`: **yalnız** `azurerm_service_plan.app.location` ve `azurerm_windows_web_app.app.location` → `var.hosting_location`. `sku_name="F1"`, Windows, `v10.0`, `always_on=false` korunur. RG/identity/vault North Europe; Cosmos/key ring West Europe; iki bootstrap ve AWS eu-north-1 aynen kalır.
4. İlgili örnek ve ignored Azure değişken dosyasına `hosting_location="norwayeast"` ekleyin. `local.app_origin`, Entra redirect ve IP allowlist'leri mevcut dinamik webapp referanslarını kullanmaya devam eder; eski hostname/IP yazılmaz.
5. `infra/azure/tests/safety.tftest.hcl`: Norway East hosting, değişmeyen North Europe RG/vault/identity ve West Europe data/key ring için assertion; onaysız hosting bölgesi reddi ve aynı-bölge key-ring koruması. Dört root fmt/validate/mock testleri yeni değişikliklerden sonra çalıştırılır.

West Europe seçilirse bu minimal değişiklik yeterli olmaz: `data_location` şu anda Cosmos ve key ring'i birlikte taşır. Cosmos West Europe'da korunarak ayrı `keyring_location` eklenmeli, farklı bölge ve fiyat/ağ incelemesi yapılmalıdır. Container Apps seçilirse bölüm 3'teki hosting, identity bağlantıları, hostname/egress referansları, container paketi ve OIDC izin değişiklikleri ayrıca tasarlanır; basit SKU değişimi değildir.

## 6. Sonraki deneme ve durma sınırı

**Öneri: Norway East, yalnız bir F1 tahsis kapısı için CONDITIONAL GO.** Koşullar: yeni bölge/değişiklik için açık sahip onayı; güncel kimlik/kota/bütçe kontrolü; yukarıdaki yerel değişiklikler ve testler; mevcut remote state üzerinden yeni full plan incelemesi. Ayrı hedeflenmiş F1 gate planında **1 create, 0 update/delete/replace** ve mevcut RG için no-op beklenir. Bu fazda plan/apply çalıştırılmadı.

İleride yalnız incelenmiş gate planı uygulanır; gerçek SKU/region doğrulanmadan Cosmos veya başka uygulama kaynağı oluşturulmaz. Yine 70007 veya ücretsiz tahsis reddi gelirse durulur; diğer bölgeleri otomatik create ile dolaşmak, paid fallback, yeni kota isteği veya otomatik destroy yok. Eski Phase 3B saved plan'ı yeniden kullanılmaz. Norway East başarılı olursa Cosmos West Europe free-tier kabulü hâlâ ayrı zorunlu kapıdır.

## 7. Koruma ve doğrulama

Azure'da iki RG ve tek state storage hesabı; AWS'de mevcut private/versioned/AES256 state nesnesi korunuyor. Azure bootstrap/app state son yazımları **16:00:59 / 16:07:38 UTC**, S3 state **15:57:44 UTC**; inceleme başlangıcından eski. Blob lease'leri available. State içeriği indirilmedi; yalnız metadata okundu. Önceki **215 yayın dosyasının** ve **119 uygulama dosyasının** hashleri değişmedi; Phase 3B raporları ve evidence korunuyor. Yeni özel kanıt `.cache/phase3b/phase3b1/` altında, Git dışında.

144 uygulama / 12 altyapı testinin önceki başarısı korunmuş baseline'dır; bu salt okunur fazda yeniden koşulmadı. **216 yayın adayında 0 secret; 256 yerel bağlantıda 0 kırık; rapordaki 13 dış bağlantıda 0 başarısız; staged dosya 0.** İlk runtime sorgusundaki yerel CLI URL ayrıştırma hatası düzeltilerek 12 bölgenin tamamında katalog doğrulandı; hata Azure kapasite reddi değildi.

**Kaynak oluşturma/değiştirme/silme, provider registration, kota talebi, Terraform apply/destroy/state migration, uygulama/UI değişikliği, deployment, commit ve push yapılmadı.** Activity Log'daki 17:49 Microsoft.Quota registration/talep kaydı sahibin önceki portal işlemidir; bu incelemenin işlemi değildir.
