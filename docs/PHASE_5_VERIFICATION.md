# Phase 5 — Doğrulama kaydı

8 Aralık 2026. Phase 5 sahibi tarafından açıkça onaylandı; Phase 6 onaylanmadı. Bu dosya çalışma ilerledikçe gerçek kanıtlarla güncellenir. Tamamlanmamış adımlar VERIFIED sayılmaz.

## GA4

- Sahip tarafından oluşturulan web stream: Tooth Fairy Web / 16500827521 / G-31NKR4WPM3.
- Sahip, Gelişmiş ölçüm ve otomatik ölçümlerin kapalı olduğunu teyit etti.
- İzin varsayılan kapalı; yalnız izin sonrası genel bakış ziyaretinde `app_action / dashboard_opened`. Hasta/hesap/klinik parametre yok. Reklam kişiselleştirmesi ve otomatik page_view kapalı.
- Gerçek Google etiketinin ürettiği istek, gönderim durdurularak incelendi: sabit kök URL, boş referrer, `npa=1`, kişileri ayırmayan ortak `cid=1.1` ve `sid=1`. Kullanıcı/oturum metrikleri bu tasarımda anlamlı değildir; amaç toplam olay sayısıdır.
- 10 ilgili Angular analitik/oturum testi geçti; lint ve üretim derlemesi başarılı. Çıkış/oturum kaybı izni sıfırlar; geri alma sırasında Google disable bayrağı da ayarlanır. Son ağ testinde yalnız app_action oluştu; izin geri alınmasından sonra yeni istek yok.
- Canlı yayımlanmış sürüm ve GA4 Realtime/DebugView doğrulaması henüz tamamlanmadı. Ayrıntılar: [analitik tasarımı](ANALYTICS_PLAN.md).

## GitHub ve OIDC

- Mevcut public depo ve admin erişimi salt okunur doğrulandı; başlangıçta depo boştu, runner ve ortam yoktu.
- Üç korumalı ortam oluşturuldu: terraform-plan, production-infrastructure, production-deployment. Sahip incelemesi gerekli; üretim yalnız main, plan main veya phase5/* dallarıyla sınırlı. Tek sahipli depoda kendi çalışmasını inceleme açıktır; ikinci bir bağımsız inceleyen varmış gibi raporlanmaz.
- GitHub varsayılan workflow token yetkisi read; PR onaylama kapalı. Değişmez owner/repository kimliklerini içeren OIDC subject doğrulandı.
- İncelenen planlarda AWS için 16 IAM/OIDC nesnesi, Azure için 17 kimlik/yetki nesnesi oluşturuldu. Dört mevcut Entra uygulama/service-principal kaydına yalnız bakım kimliği sahipliği eklendi. Silme/değiştirerek yeniden oluşturma yok.
- Dört eski Terraform state ve yerel değişkenleri özel kanıt klasöründe korundu. HMAC değeri okunmadı; secret ve yönetici yeniden başlatılmadı.
- Appstate container için üç ayrı state erişim rol ataması eklendi; mevcut iki AWS runtime rolüne izin sınırı bağlandı. Eski state firewall kuralları korundu.
- Kaynak yayınlandı; main PR ve başarılı quality/plan kontrolleriyle korunuyor. [PR #1](https://github.com/arik-xlr8/Cloud_Project/pull/1) için [kalite CI](https://github.com/arik-xlr8/Cloud_Project/actions/runs/47957551009) başarılı. İlk CI'deki Linux provider checksum eksikleri sürüm değiştirmeden tamamlandı.
- Gerçek Actions OIDC/PR planı ve main dağıtımı doğrulamaları devam ediyor. İlk iki plan girişimi buluta girişten önce geçici runner'ın .NET kurulum dizini ve eksik zip bağımlılığında durdu; runner düzeltildi. Phase 5 tamamlandı denmez.
- [Üçüncü plan çalışması](https://github.com/arik-xlr8/Cloud_Project/actions/runs/47958698992) gerçek Azure/AWS OIDC girişini ve beklenen hesap/rol kimliğini doğruladı; Azure planı sıfır değişiklik. AWS yenilemesinde eksik `lambda:GetFunctionCodeSigningConfig` okuma yetkisi görüldü. [Sabitlenmiş sağlayıcı kaynağı](https://github.com/hashicorp/terraform-provider-aws/blob/v6.75.0/internal/service/lambda/function.go) bu çağrıyı gerektiriyor; yalnız proje Lambda kapsamındaki metadata politikaları düzeltildi.

## Yayın güvenliği

İlk yayın öncesi denetim: 288 aday dosya; varsayılan Gitleaks kurallarıyla 0 bulgu; özel hesap metadata eşleşmesi 0; hassas yol 0; beş Terraform lock dosyası dahil. Gerçek hesap adlarıyla ilişki kuran eski belge satırları public yayın için temizlendi, asılları özel kanıt klasöründe korundu. Türkçe Unicode regresyon örnekleri ve uygulama davranışı korundu. İlk belge kontrolünde 249 yerel bağlantı, 0 kırık bağlantı.

Kanıtlar `.cache/phase5/` altında özel tutulur; state, ham plan, token veya özel runtime dosyaları GitHub'a gönderilmez. Bulut kaynaklarına ücretli SKU/servis eklenmedi. Phase 6'ya geçilmez.
