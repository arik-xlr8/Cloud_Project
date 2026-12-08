# Phase 3B.2 — Norway East F1 tahsis doğrulaması

**7 Aralık 2026 — Karar: NO-GO.** Yetkilendirilen **tek** Terraform Windows F1 denemesi Norway East'te yapıldı ve **HTTP 401 / ExtendedCode 70007** ile reddedildi. Tahsis limiti **0**, kullanım **0**, gereken **1**. Yeni veya kısmi App Service Plan kalmadı; iki remote-state altyapısı ve mevcut North Europe uygulama kaynak grubu korundu. Phase 3B tamamlanmadı; uygulama buluta dağıtılmadı.

## 1. Norway East ön kontrolleri

| Kontrol | Gerçek sonuç |
| --- | --- |
| Azure oturumu | Mevcut CLI oturumu çalışıyor; Cloud-Homework / Enabled / default; subscription ve tenant önceki özel kanıtla aynı |
| AWS oturumu | Aynı hesapta geçici browser oturumu çalışıyor; FREE / ACTIVE, 120 USD kredi; kalıcı anahtar oluşturulmadı |
| Başlangıç envanteri | 2 Azure RG, 1 state Storage hesabı; App Service Plan 0; uygulama RG'si boş. AWS'de mevcut tek state bucket |
| Remote state | Azure bootstrap, Azure application ve AWS bootstrap için gerçek `terraform state pull` başarılı |
| F1 kota | Norway East Microsoft.Web usages ve Microsoft.Quota GET: **kullanım 0 / limit 30**, F1 `isQuotaApplicable=true` |
| OS / runtime | Windows F1 bölge kataloğunda Norway East; bölgesel Windows `v10.0`, preview=false, hidden=false |
| Bütçeler | Azure aylık 5 USD / 4 etkin bildirim; AWS aylık 5 USD / 3 bildirim; Azure yıllık 25 USD de korundu |
| Plan sınırı | Yalnız Windows F1; ücretli alternatif yok; update/delete/replace yok |

Bu katalog/kota sonuçları tahsis garantisi sayılmadı. Total Regional VMs kullanım/limit yine 0/0; bu satırın `isQuotaApplicable=false` bulgusu önceki Phase 3B.1 kanıtıdır ve bu fazda ayrı quota GET ile tekrarlanmadı. Önceki portal 0/1 görünümü veya başarısız limit 31 talebi çözüm kabul edilmedi. [Önceki inceleme](PHASE_3B_1_VERIFICATION.md).

## 2. Kesin Terraform değişiklikleri

- [variables.tf](../infra/azure/variables.tf): ayrı `hosting_location`, varsayılan ve izin verilen değer yalnız `norwayeast`. `location=northeurope` korunuyor. Key-ring ayrılık koşulu artık `data_location != hosting_location`.
- [main.tf](../infra/azure/main.tf): yalnız `azurerm_service_plan.app.location` ve gelecekteki `azurerm_windows_web_app.app.location`, `var.hosting_location` kullanıyor. SKU **F1**, OS **Windows**, web app hedef runtime **v10.0** aynı.
- [Örnek değişkenler](../infra/azure/terraform.tfvars.example) ve ignored gerçek `.tfvars.json`: `hosting_location=norwayeast`. Diğer gerçek değerler korundu.
- [Koruma testleri](../infra/azure/tests/safety.tftest.hcl): hosting bölgesi, RG/identity/vault North Europe, Cosmos/key ring West Europe, Windows/F1/.NET 10 ve onaysız bölge reddi denetleniyor.

Bootstrap kökleri, provider sürümleri/dört lock dosyası, AWS eu-north-1, kimlik/federasyon izinleri, firewall ve uygulama kodu/UI değiştirilmedi. Gelecekteki web app bu fazda oluşturulmadı. Hosting değişimi, kaynak grubunu taşımadı.

## 3. Saved plan ve kapsam incelemesi

Terraform **1.17.3**, AzureRM **5.16.0**, AzureAD **3.10.0**. Mevcut backend ile `init -lockfile=readonly` başarılı. Yeni `plan -target=azurerm_service_plan.app -out=...` üretildi; JSON değişiklik listesinin tamamı incelendi:

| Adres | Eylem | Ayar |
| --- | --- | --- |
| `azurerm_resource_group.app` | no-op | `tf-720a0b85`, North Europe |
| `azurerm_service_plan.app` | create | `tf-720a0b85-f1`, Norway East, Windows, F1 |

**1 create, 0 update/delete/replace; başka kaynak/data-source eylemi yok.** Cosmos, Key Vault, Entra, managed identity, web app ve AWS uygulama kaynakları planda yok. Targeting, bu istisnai tahsis kurtarmasını diğer kaynaklardan ayırmak için kullanıldı; rutin tam-stack doğrulaması yerine geçmez. [Terraform targeting sınırı](https://developer.hashicorp.com/terraform/cli/commands/plan#resource-targeting).

Saved plan SHA-256 değeri apply öncesi yeniden eşleştirildi; yalnız bu plan, locking açık, `parallelism=1` ile uygulandı. Özel tek-deneme kaydı ikinci apply'ı engelliyor. Plan/state/loglar yayımlanmadı; başarısız saved plan yeniden kullanılmamalı.

## 4. Gerçek tek tahsis sonucu

**18:22:33–18:22:45 UTC (21:22 İstanbul), apply exit 1.** Azure yanıtının kimliklerden arındırılmış esas alanları:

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

Yanıtın Location alanı boş; isteğin Norway East olduğu incelenmiş saved planla doğrulandı. Bu gerçek Azure servis reddidir, yerel onay incelemesi reddi değildir. Yeniden deneme yapılmadı. Sonraki GET hâlâ F1 **0/30** döndürüyor; okunabilen kota ile tahsis denetimi arasındaki çelişki Norway East'te de doğrulandı, nedeni kesinleşmedi.

## 5. Gerçek SKU / bölge ve kısmi kaynak

**Tahsis edilmiş SKU/bölge yok:** subscription genelinde App Service Plan listesi boş; ARM envanterinde yalnız önceki state storage hesabı var. Mevcut uygulama RG'si hâlâ boş. İstenen **F1 / Windows / Norway East**, başarılı oluşturulmuş kaynak olarak raporlanamaz. Yeni ücretli compute veya kısmi F1 kalmadı.

## 6. Terraform state doğrulaması

| Remote kök | Managed nesne önce → sonra | Serial önce → sonra | İçerik / lineage |
| --- | ---: | ---: | --- |
| Azure bootstrap | 6 → 6 | 8 → 8 | Kaynak/output/lineage aynı |
| AWS bootstrap | 7 → 7 | 1 → 1 | Kaynak/output/lineage aynı |
| Azure application | 1 → 1 | 2 → 3 | Yalnız mevcut RG; kaynak/output/lineage aynı |

Başarısız apply uygulama state'inin seri numarasını ilerletti; F1 state'e eklenmedi. Üç state tekrar uzaktan okunabildi. Azure bootstrap blob zamanı değişmedi; application blob **18:22:45 UTC**, iki lease de `available`. S3 state sürümü ve AES256 korunuyor; son değişiklik zamanı önceki **15:57:44 UTC**. State edit/import/force-push/force-unlock veya yeniden migration yapılmadı. AWS uygulama backend'i hâlâ başlatılmadı.

## 7. Mevcut kaynakların korunması

Önce/sonra RG/ARM envanteri, AWS bucket listesi ve iki sağlayıcının budget yanıtları aynı. Azure state: Standard_LRS, North Europe, HTTPS/TLS1.2, shared key/public blob kapalı, infrastructure encryption açık, firewall Deny. AWS state: dört public-access block açık, IsPublic=false, versioning Enabled, AES256. Mevcut Azure/AWS bootstrap state kaynaklarının tüm içerikleri aynı.

Eski Phase 3B ve 3B.1 raporları ve özel kanıtları korundu; yeni kanıtlar yalnız ACL-kısıtlı ignored `.cache/phase3b/phase3b2/` altında. Bir yardımcı karşılaştırmada PowerShell'in tek elemanlı diziyi nesne olarak kaydetmesi sayım farkı doğurdu; asıl kanıt değiştirilmeden dizi/nesne normalize edildi ve gerçek eşitlik doğrulandı. Bu bir cloud kaynak değişikliği değildi.

## 8. Altyapı testleri

`terraform fmt -check -recursive infra` ve dört kökün `validate` kontrolleri başarılı. **13/13 mock plan testi:** Azure bootstrap 2, AWS bootstrap 4, Azure application 5, AWS application 2. Mock testler gerçek tahsis başarısı değildir; gerçek apply başarısızdır.

**119 uygulama dosyasının SHA-256 değeri aynı.** Önceki **144 uygulama testi bu fazda tekrar çalıştırılmadı**; son başarılı uygulama regresyonu Phase 3B'ye aittir.

## 9. Güvenlik ve yayın taraması

Trivy yeniden çalıştı: **18 bulgu, önceki listeyle aynı** — 0 critical, 2 high, 5 medium, 11 low. Önceki CMK/logging/LRS istisnaları devam ediyor; yeni tarama bulgusu yok. Bunlar sıfır risk anlamına gelmez. [Mevcut güvenlik değerlendirmesi](REPOSITORY_SECURITY_AUDIT.md).

**217 yayın adayı dosyada Gitleaks exit 0 / 0 secret; tehlikeli dosya yolu 0; gerçek subscription/tenant/AWS hesap kimliği eşleşmesi 0.** Dört provider lock dosyası taramaya dahil. **265 yerel belge bağlantısı, 0 kırık.** Yeni özel kanıt dizininde geniş kullanıcı gruplarına allow izni 0; staged dosya 0. Private state içindeki provider-computed storage key/connection-string alanları yayımlanabilir kabul edilmedi; ignored çalışma alanının tamamı “secretsiz” diye raporlanmıyor. Gerçek hasta verisi, demo parola, credential veya state yayımlanmadı.

## 10. Maliyet

**18:23 UTC** sonrası budget GET: Azure ve AWS aylık actual **0 USD**; Azure yıllık actual **3,6457857 USD**, önceki hesap harcaması. Bütçeler değişmedi. Bu kesinleşmiş fatura değildir; [maliyet verisi gecikebilir](https://learn.microsoft.com/en-us/azure/cost-management-billing/costs/understand-cost-mgt-data).

| Vergi/kredi öncesi model | 7 gün USD | 30 gün USD |
| --- | ---: | ---: |
| **Mevcut state altyapısı + boş RG** | **0,014720** | **0,018170** |
| Gelecekte F1 ve Cosmos free tier kabul edilirse tam hedef | 0,507844 | 0,839243 |

Hesap script'i yeniden çalıştırıldı; birimler/hacim varsayımları [maliyet belgesinde](COST_ESTIMATE.md). Başarısız deneme yeni kalıcı compute maliyeti bırakmadı; state işlemleri/sürümleri kullanım modeline tabidir. F1 fiyatı başarılı F1 tahsisinde sıfırdır; ücretli SKU seçilmedi. [Resmî F1 fiyatı](https://azure.microsoft.com/en-us/pricing/details/app-service/windows/). Tahminler **1 USD/7 gün ve 2 USD/30 gün** sınırlarının altında, harcama garantisi veya sert limit değil.

## 11. Kalan altyapı

Gerçekte var olanlar: Azure state RG/storage/iki container/writer rolü ve ataması; boş uygulama RG'si; AWS state bucket ve güvenlik ayarları. Toplam **14 managed Terraform adresi**; uygulama altyapısı tamamlanmadı.

Bekleyenler: F1 plan/web app, managed identity, Cosmos free-tier hesap/veritabanı/container/RBAC, Key Vault/key, uygulama key-ring Blob/RBAC, Entra kayıtları/izinleri ve AWS uygulama kaynakları. Başarı koşulu sağlanmadığı için kalan altyapının yeni full planı üretilmedi veya uygulanmadı. Eski 26-create plan yalnız tarihsel kanıttır.

## 12. Karar

**NO-GO.** Norway East gerçek F1 tahsis engelini çözmedi. Tam Phase 3B devamı, Cosmos free-tier kabulü ve uygulama deployment için GO verilmiyor. Container Apps hazır/onaylı fallback değil. Yeni provisioning durduruldu.

## 13. Önerilen sonraki adım

**Yeni ve açık sahip onayıyla UK South'ta tek, izole F1 denemesi** bir sonraki adaydır; Phase 3B.1'de 0/30 ve Windows/.NET 10 görülmüştü, gerçek tahsis denenmedi. Yeni faz önce bu bilgileri tekrar kontrol etmeli; Norway East sonucu aynı reddin UK South'ta da mümkün olduğunu gösteriyor.

Onay gelirse yalnız hosting_location doğrulaması/varsayılanı, örnek ve özel değerler ile bölge testleri UK South'a uyarlanmalı. RG/identity/vault/state North Europe, Cosmos/key ring West Europe, AWS eu-north-1 kalmalı. Yeni saved plan yalnız F1 create + mevcut RG no-op içermeli. **Bu değişiklik veya UK South denemesi yapılmadı.** Alternatif olarak kota/tahsis çelişkisi mevcut kanıtlarla sağlayıcıya açıklatılabilir; yeni kota talebi, ücretli destek veya yükseltme bu fazda yetkili değildir.

Otomatik tekrar, Container Apps, ücretli SKU, kota talebi, account upgrade, destroy, uygulama deployment, commit veya push yapılmadı. Sahip yönlendirmesi beklenerek duruldu.
