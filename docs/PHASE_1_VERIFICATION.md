# Faz 1 doğrulama raporu — Tooth Fairy

İlk tasarım/doğrulama: **6 Aralık 2026**; gereksinim değişiklikleri: **7 Aralık 2026, Europe/Istanbul**. Bu rapor Tooth Fairy marka, çift giriş, yönetici paneli ve **hasta uyarı sistemi** eklerini içerir. Önceki klinik gereksinimler, güvenlik ve çalışma alanı ayrımı korunmuştur. Faz 0 kabul edilmiştir; bu fazda uygulama geliştirilmemiş, hesap veya parola başlatılmamıştır. Teknik belgeler İngilizce, bu teslim raporu Türkçedir.

## 1. Kesinleşen uygulama kapsamı

Uygulama adı **Tooth Fairy**, roller **Orthodontist** ve **Administrator** olarak güncellendi. Ortodontist kendi hasta/randevu/işlem/FDI/hoca kontrolü/kota/hatırlatıcı/görsellerini yönetir. Yönetici yalnızca kullanıcı hesaplarını yönetir; klinik kayıt/not/görsel erişimi yoktur. Yerel kullanıcı adı/parola ve zorunlu Microsoft Entra girişi birlikte tasarlanmıştır. Sekiz klinik ekran, ayrı yönetici arayüzü ve giriş ekranı Türkçedir. Hasta/hoca hesabı, ödeme/fatura, reçete, tıbbi yapay zekâ, DICOM/OCR, SMS/e-posta ve mobil uygulama kapsam dışıdır.

Yalnızca sentetik klinik kayıt/görsel kullanılacaktır. [16 kullanıcı hikâyesi ve iş kuralları](PRODUCT_REQUIREMENTS.md), [97 planlanan kabul senaryosu](ACCEPTANCE_CRITERIA.md) ve [izlenebilirlik matrisi](REQUIREMENTS_TRACEABILITY.md) hazırlanmıştır. Klinik kullanım sertifikasyonu iddiası yoktur.

Hasta uyarıları yeni kapsamdır: ortodontist kendi hastasına elle uyarı verir, geçmişi görür ve aktif uyarıyı geri çeker. Yedi varsayılan Türkçe kategori ve Diğer için özel neden alanı tanımlıdır. Randevuya gelmeme dahil hiçbir olay otomatik uyarı üretmez; hastaya mesaj gönderilmez, tedavi erişimi kısıtlanmaz.

## 2. Kesinleştirilen iş kuralları

Kayıt sahipliği kimliği doğrulanmış **iç `appUserId`** değeridir. Yerel oturum ve açıkça bağlanmış Entra `(tid,oid)` aynı kullanıcıya çözülür; ad/e-posta eşleşmesiyle otomatik bağlama yapılmaz. Her istek aktiflik, güncel oturum sürümü, rol ve sahiplik kontrolünden geçer. Hasta arşivleme, kategoriler, Türkçe arama ve klinik tarih kuralları korunur.

İlk kurulumda tam iki aktif hesap tasarlanmıştır: `<owner-clinician>` / Orthodontist ve `<owner-admin>` / Administrator. Yeni kullanıcılar varsayılan ve sunucu tarafından sabitlenen Orthodontist rolüyle boş çalışma alanı alır. Verilen geçici parolalar hiçbir dosyaya eklenmemiştir; ileride gizli etkileşimli girdi veya onaylı secret sağlayıcıdan alınacaktır. Yönetici oluşturma/yetki yükseltme arayüzü yoktur; son aktif yönetici pasifleştirilemez. Hesap pasifleştirme hasta kayıtlarını silmez.

Randevular UTC saklanır, İstanbul saatinde gösterilir; planlanmış aralıklar aynı ortodontist için çakışamaz. Bitiş ve sonraki başlangıcın eşit olması uygundur. Eşzamanlı kayıt da denetlenir. Randevunun tamamlanması işlemleri veya hoca kontrolünü tamamlamaz. İşlem tamamlanmasının geri alınması güncel tamamlanma tarihini temizler, geçmişi korur. ETag ve idempotency kuralları tekrar gönderim/eski ekran hatalarını ele alır.

Uyarı kategorileri: Randevuya gelmeme; Ağız hijyeni yetersizliği; Elastik kullanımına uyulmaması; Şeffaf plak kullanımına uyulmaması; Braket veya aparey hasarı; Tedavi talimatlarına uyulmaması; Diğer. Açıklama isteğe bağlıdır. Geri çekme zamanı ve isteğe bağlı gerekçe korunur; tekrar gönderim ikinci bir geri çekme veya negatif sayı oluşturamaz. Geçmiş kalıcıdır; normal silme/yeniden etkinleştirme yoktur. Hasta başına keyfî uyarı sınırı yoktur. Arşivlenmiş hastada geçmiş/geri çekme açıktır; yeni uyarı için geri yükleme gerekir.

## 3. Önerilen veri modeli

Bir Cosmos NoSQL veritabanında ortak throughput kullanan iki container önerilir: `/ownerKey = appUserId` ile klinik `records`, hesap/kanonik kullanıcı adı/Entra bağlantısı/oturum/güvenlik denetimi için korunan `identity`. Kimlik alanında kullanıcı adı ve bağlantı benzersizliği atomik tutulur; hesap değişiklikleri klinik kaydı taşımaz. Strong kimlik okumaları güncel pasifleştirme/oturum sürümünü doğrular; RU maliyeti ayrıca ölçülecektir. Klinik `ownerGuard` tasarımı korunur.

ER diyagramı, alanlar, ilişkiler, sorgu/indeks planı, arşivleme, sayfalama ve görsel durum makinesi [veri modelinde](DATA_MODEL.md) bulunur. Randevu çakışmaları için güncel oturum belirteciyle okuma ve ETag koşullu aynı-partition batch önerilir; gerçek Cosmos davranışı sonraki bulut testlerinde kanıtlanmalıdır.

`patientWarning` aynı klinik container/sahip partition'ında tutulur: kimlik, hasta/sahip, kategori/özel neden, açıklama, oluşturulma zamanı, aktif/geri çekildi durumu ve geri çekme ayrıntıları. **Sayı, kalıcı aktif uyarı kayıtlarından türetilir; düzenlenebilir veya bağımsız saklanan sayaç yoktur.** Sayılar hasta kimliği grupları için sayfalı küçük projeksiyonlarla toplu hesaplanır; hasta başına ayrı sorgu yapılmaz. Uyarı filtresi/sıralaması tüm eşleşen hastalara sayfalamadan önce uygulanır. Tutarlılık için guard revizyonu kontrol edilir; eksik sayım sıfır gibi sunulmaz. Yeni container/bulut hizmeti eklenmedi.

## 4. Önerilen API mimarisi

Mevcut `GET /api/health` değişmez. `/api/v1/auth` yerel/Microsoft oturum, me, CSRF, çıkış, parola değişimi ve açık bağlantı akışını; `/api/v1/admin` hesap dashboard/listesi/oluşturma/düzenleme/sıfırlama/aktiflik işlemlerini kapsar. Klinik uçlar korunur. Yerel giriş doğrulanmış sunucu oturumu; Entra girişi buna ek olarak her istekte doğrulanan Microsoft API access token ister. Yönetici klinik uçlardan 403 alır. Parola içeren komutlar genel body-hash/idempotency kayıtlarına konulmaz.

DTO'lar, yanıt alanları, tarih biçimleri, sayfalama, `If-Match`, `Idempotency-Key`, Türkçe hata karşılıkları ve HTTP durumları [API sözleşmesinde](API_CONTRACT.md) tanımlıdır. Normal uygulamada sahte kullanıcı veya kimlik doğrulama atlama seçeneği olmayacaktır. Bu uçlar henüz uygulanmamıştır.

Uyarı sözleşmeleri eklendi: `POST /patients/{patientId}/warnings`, `GET /patients/{patientId}/warnings`, `POST /patients/{patientId}/warnings/{warningId}/withdraw`, toplu okuma `POST /patients/warning-counts/query` ve hasta listesinde `warningFilter`/aktif sayı sıralaması. Bunlar `/api/v1` altındadır. Yönetici 403, yabancı hasta/uyarı 404 alır; istemci sahiplik/durum/zaman/sayı belirleyemez. Kaydetme başarılı ama sayı yenileme başarısızsa kayıt korunur, arayüze sayı-yenileme hatası bildirilir; sahte geri alma yapılmaz.

## 5. Arayüz ve gezinme planı

Genel Bakış, Randevular, Hastalar, İşlemler, Hoca Kontrolü, Kota Takibi, Hatırlatıcılar ve Ayarlar için ekran davranışları hazırlanmıştır. Turkuaz tema, kompakt kart/tablo düzeni, mobil çekmece, Türkçe yükleniyor/boş/hata durumları ve erişilebilir formlar tanımlıdır. Gösterge paneli gerçek kayıt sorgularından hesaplanacaktır; hata halinde sahte sıfır gösterilmeyecektir.

Yeni giriş ekranı: Tooth Fairy, “Kullanıcı adı”, “Şifre”, göster/gizle, “Giriş Yap”, “Microsoft ile Giriş Yap” ve açık Türkçe hatalar. Yönetici menüsü: Genel Bakış, Kullanıcı Yönetimi, Ayarlar, Çıkış Yap; yalnızca toplam/aktif/pasif kullanıcı sayıları. Tablo/oluşturma/düzenleme/parola sıfırlama/aktiflik formları ve başlıkta oturum sahibinin adı tanımlıdır. Mevcut parola/hash hiçbir ekranda gösterilmez.

Özgün [SVG logo](assets/tooth-fairy-logo.svg) ve [diş simgesi](assets/tooth-fairy-icon.svg) beyaz/turkuaz profesyonel temayla hazırlandı. Yerel font, sade çizgiler ve küçük parlaklık işareti kullanılır. SVG'ler yerel olarak render edildi ve logo görsel olarak incelendi. [Arayüz belgesindeki](UI_UX_SPECIFICATION.md) wireframe'ler çalışan ekran iddiası değildir.

Hasta profiline **Hasta Uyarıları** bölümü, aktif sayı, **Uyarı Ver**, geçmiş ve **Uyarıyı Geri Çek** eklendi. Hasta adının hemen yanında 9px (8–10px aralığında), #DC2626, animasyonsuz dolu daireler gösterilir: 0→yok, 1→bir, 3→üç; en fazla beş daire, 6→+1 ve 8→+3. Daire içinde yazı yoktur. Hover/odak/dokunma ile erişilen tam sayı açıklaması ve profil metni rengi tek bilgi kaynağı olmaktan çıkarır.

Aynı gösterge hasta listesi/profili/araması, takvim, yaklaşan randevular, işlem ve hoca kontrol listesinde kullanılır. Başarılı kayıttan sonra ortak durum/revizyonla açık ekranlar birlikte güncellenir; eski yanıt yeni sayıyı ezemez. Listeye **Tüm hastalar / Uyarısı olan hastalar / Uyarısı olmayan hastalar** ve aktif uyarı sayısına göre artan/azalan sıralama eklendi. Geri çekilen kayıtlar geçmişte kalır; yönetici ekranına uyarı sayısı taşınmaz.

## 6. Ortodontik şema tasarımı

Özgün SVG yollarıyla kesici, kanin, premolar ve molar şekilleri önerilmiştir. Üst sıra **18→11 | 21→28**, alt sıra **48→41 | 31→38**; hastanın sağı görüntüleyenin solundadır. Tam 32 kalıcı diş bulunacaktır.

Tekli/çoklu seçim, seçilen numara etiketleri, temizleme, tüm ağız seçeneği ve mevcut işlem geçmişi tanımlıdır. Tüm ağız boş diş dizisiyle temsil edilir. Klavye okları/Home/End/Enter/Space, görünür odak, Türkçe erişilebilir adlar ve mobilde kontrollü yatay kaydırma planlanmıştır. Şema tanı veya tedavi önerisi üretmez.

## 7. Hoca kontrol akışı

**“Hocaya gösterilecek”** açılınca yeni bekleyen döngü ve zaman damgası oluşur. Kapatılınca talep geri çekilir. Ayrı **“Gösterildi”** eylemi, ortodontistin kendi kaydını zaman damgası ve isteğe bağlı notla tamamlar. Daha sonra yeniden işaretlemek yeni döngüdür; eski komut yeni döngüyü kapatamaz. Talep/geri çekme/gösterildi geçmişi korunur. Bu kayıt bağımsız hoca onayı olarak sunulmaz.

## 8. Kota hesaplama kuralları

Kategori ve İstanbul takviminde iki uç dahil tarih aralığına uyan, **güncel durumu tamamlandı olan farklı işlem kimlikleri** sayılır. Bir işlemde çok diş seçilmesi sayacı artırmaz. Aynı işlem farklı uygun hedeflerde birer kez sayılabilir.

Tamamlamayı geri alma/iptal, kategori/tarih değişikliği ve hedef düzenleme sonucu yeniden hesaplanır. Gerçek sayı hedefi aşabilir; ilerleme çubuğu en çok %100, kalan miktar en az sıfırdır. Geçmiş olaylardan artan bir sayaç tutulmaz. Arşivleme geçmiş tanımı korur ve kota hatırlatıcısını bastırır.

## 9. Hatırlatıcı davranışı

Uygulama açılınca veya yenilenince yaklaşan 24 saat/1 saat randevuları, süresi geçen planlanmış takip randevuları, bekleyen hoca kontrolleri ve yaklaşan/geçen kota son tarihleri hesaplanır. Uygulama kapalıyken bildirim sözü verilmez.

Okundu/kapatıldı durumu kalıcıdır. Kaynak, revizyon, eşik ve kontrol döngüsüne bağlı kimlikler yinelenmeyi önler. Kapatılmış günlük hatırlatıcıdan sonra saatlik eşik yeni bir hatırlatıcı olabilir; sıradan yenileme kapatılan kaydı yeniden açmaz. SMS/e-posta/push servisi eklenmez.

## 10. İki bulutlu görsel işleme akışı

Azure API sahiplik ve sınırları doğrular; kimliği doğrulanmış AWS arayüzü en çok 120 saniyelik, tam nesne anahtarına bağlı presigned POST üretir. Tarayıcı sentetik JPEG/PNG'yi özel S3'e yükler. **Gerçek `ObjectCreated` olayı** işlem Lambda'sını çalıştırır; bayt/tür/checksum/boyut doğrulanır, metadata temizlenmiş en çok 512 piksel küçük görsel özel `processed/` alanına yazılır.

Değişmez sonuç kaydı kaynak sürümüne bağlanır; Azure sınırlı sorgulamayla doğrulanmış sonucu Cosmos'a işler. Okuma sahiplik kontrolünden sonra en çok 60 saniyelik, sürüme bağlı URL ile yapılır. Dosya üst sınırı **5.000.000 bayt**, önerilen kapasite 20/hasta ve 100/kullanıcı; 50 yeni yükleme niyeti/kullanıcı/gün. Decode sınırları 20 milyon piksel ve eksen başına 8192'dir.

Tekrarlı/sırasız olay, zaman aşımı, yeniden deneme, silme sırasında gelen geç olay, eski sürümler ve sonuçsuz yükleme durumları [mimaride](ARCHITECTURE.md) tanımlıdır. HTTP yükleme başarısı işlem başarısı değildir. Faz 1'de dosya yüklenmemiş, Lambda çalıştırılmamıştır.

## 11. Güvenlik ve mahremiyet

Identity'nin uyarlanabilir parola hash'i, Türkçe Unicode kullanıcı adı normalizasyonu/benzersizliği, üretimde 12–128 karakterlik güçlü parola politikası, login rate limit/lockout, HttpOnly/Secure/SameSite oturum, 30 dakika boşta/8 saat mutlak süre, CSRF, HTTPS ve sunucu rol denetimi tasarlandı. Parola değişimi/sıfırlama veya pasifleştirme oturum sürümünü artırarak iki yöntemin de eski uygulama oturumlarını iptal eder. Bu, Microsoft'un tüm dış oturumlarını iptal ettiği iddiası değildir. Geçici parola değişimi Entra ile atlanamaz.

Kısa demo parolaları yalnızca ayrı loopback geliştirme kurulumunda kabul edilebilir; üretim validator'ı gevşetilmez. İki başlangıç hesabında güçlü değişim tamamlanmadan public deployment geçidi açılmaz. Başlangıç işlemi hash dışında parola saklamaz; hiçbir hesap bu fazda oluşturulmadı. Hassas üretim auth yapılandırması ve Data Protection koruması Key Vault'ta; özel Blob key-ring alanı Terraform state'ten ayrıdır. Yönetici işlemlerinin kim/ne/zaman/sonuç denetimi parola/hash/klinik içerik tutmaz. Entra access-token doğrulaması ve mevcut S3/IAM/ETag sınırları korunur.

GA4 için parametresiz `file_upload_completed` korunur. Kullanıcı adı, kimlik/parola/hash ve hesap verisi de klinik veriler gibi yasaktır. Giriş/yönetici/parola/bağlama sayfalarında tag başlatılmaz; otomatik takip kapalı ve güvenli sabit Tooth Fairy başlığı kullanılır. İlk istekler dahil ağ içeriği doğrulanmadan analitik açılmaz. [Güvenlik](SECURITY_DESIGN.md) ve [analitik planı](ANALYTICS_PLAN.md) güncellendi.

Hasta uyarısı, açıklaması/özel nedeni/geri çekme gerekçesi, kimlikleri ve aktif sayısı da klinik veridir: yalnızca sahibi ortodontist erişir, yönetici ve başka ortodontist erişemez. Uyarı olayları, tooltip metni ve filtre/sıra değerleri GA4'e gönderilmez; gövde veya klinik sorgu değerleri loglanmaz. Testler sentetiktir. Uyarı, hasta bildirimi veya tedaviye engel değildir.

## 12. MVP uygulama öncelikleri ve karmaşıklık

Önce birleşik kimlik/rol/oturum ve yönetici sınırları, Türkçe giriş/iskelet; sonra hasta ve korunmuş klinik akışlar uygulanmalıdır. Bütün onaylı ekranlar MVP'de kalır; öncelik sırası özellik çıkarma izni değildir.

Uyarı sistemiyle Faz 2 **34–48 saat**, bulut/CI/gerçek kabul **25–36 saat**, son kanıt/video/temizlik **6–8 saat**; toplam **65–92 odaklı saat** olarak güncellendi. Önceki 60–84 saat auth/yönetim ekini içeriyor, hasta uyarısını içermiyordu. Hasta/uyarı ve ortak gösterge altyapısı hasta ekranlarından başlayarak uygulanmalıdır. 13 Aralık için risk artmıştır; hesap bekleme süresi ayrıca eklenir. Entra veya klinik gereksinimler sessizce çıkarılmaz. [Yol haritası](PROJECT_ROADMAP.md) günceldir.

## 13. Kalan kararlar ve engeller

- Azure F1 bölge/işletim sistemi/.NET 10 uygunluğu ve Cosmos ücretsiz katman hakkı hesapta doğrulanmadı. Ücretli yükseltme onayı yoktur.
- Entra uygulama kaydı/izin/onay yetkisi, AWS Free Plan hizmet ve IAM/OIDC/STS erişimi doğrulanmadı. Subscription Owner tek başına Entra yetkisi kanıtı değildir.
- Azure–AWS servis kimliği için managed-identity JWT, STS veya HMAC yedeğinden biri kanıtlanmalıdır. Her iki yönetilen gizli bilgi servisinin anlamlı kullanımı netleşmelidir; göstermelik secret oluşturulmaz.
- Mevcut aylık 5 USD bütçeler ve AWS kredi bilgisi kullanıcı beyanıdır. Hesap envanteri, Azure kredisi ve bölgesel maliyetler incelenmedi; bütçeler çoğaltılmaz, AWS planı yükseltilmez.
- GA4 property/stream, üretim adresi/consent; GitHub OIDC subject/protection; Linux uyumlu görsel kütüphanesi paketleme ve gerçek performans sonraki fazların kapılarıdır.
- Yeni auth kararları: Cosmos Identity store/Strong okuma ve F1 hash CPU maliyeti, kalıcı limit/oturum altyapısı, özel Blob key-ring/Key Vault koruması gerçek ortamda doğrulanmalı. Ayrı yerel demo host/initializer paketlemesi uygulamadan önce gözden geçirilmeli. Başlangıç görüntülenen adları ve gerçek Microsoft bağlantıları kurulumda sağlanıp kanıtlanmalı; parola chat veya dosya üzerinden tekrar istenmez.
- Entra uygulama oturumu + access-token modelinin uçtan uca güvenlik testi, tek yöneticinin güvenli kurtarılması ve public deployment parola geçidi ek doğrulama yüküdür. Hâlihazırda yetkilendirilmiş istek veya en çok 60 saniyelik görsel URL'si geriye dönük iptal edilemez; sınır açıkça belgelenmiştir.
- Parola sıfırlama yetkisi önemli bir güven sınırıdır: yöneticinin belirlediği geçici parola, kötüye kullanım halinde o kullanıcı adına yeni girişe imkân verebilir. Yönetici rolüne doğrudan klinik izin verilmez; yeniden doğrulama, audit ve zorunlu parola değişimi bu riski tamamen ortadan kaldırmaz. Daha güçlü ayrım için kullanıcı kontrollü bağımsız kurtarma gerekir; bu fazda istenmeyen e-posta/SMS sistemi eklenmemiştir.

Bunlar tasarımın tamamlanmasını engellemez; gerçek altyapı/entegrasyon öncesi çözülmelidir. Faz 2 için açık uygulama onayı henüz verilmemiştir.

Uyarı eki yeni hesap/hizmet engeli getirmez. Sayfalı toplu sayım ve tüm hasta kümesinde sıralamanın gerçek Cosmos RU/yanıt süresi ölçülmelidir. Bütçe veya eşzamanlılık nedeniyle okuma tamamlanamazsa açık hata gerekir; keyfî uyarı üst sınırı, sessiz eksik toplam veya sahte sıfır çözüm değildir.

## 14. Oluşturulan ve güncellenen dosyalar

Yeni **6 belge**: [PRODUCT_REQUIREMENTS.md](PRODUCT_REQUIREMENTS.md), [DATA_MODEL.md](DATA_MODEL.md), [API_CONTRACT.md](API_CONTRACT.md), [UI_UX_SPECIFICATION.md](UI_UX_SPECIFICATION.md), [ACCEPTANCE_CRITERIA.md](ACCEPTANCE_CRITERIA.md), bu [PHASE_1_VERIFICATION.md](PHASE_1_VERIFICATION.md).

Değişiklik talebi bu 6 belgeyi ve aşağıdaki 10 dosyayı yeniden güncelledi; ek olarak **2 yeni tasarım dosyası** oluşturuldu: [tooth-fairy-logo.svg](assets/tooth-fairy-logo.svg), [tooth-fairy-icon.svg](assets/tooth-fairy-icon.svg). Uygulama paket/proje adları ve health çıktısı Faz 0 uyumluluğu için değiştirilmedi; gelecekteki ürün adı ve tüm etkin tasarım referansları Tooth Fairy'dir.

Hasta uyarısı eki mevcut ürün, veri/API/UI, kabul, mimari, izlenebilirlik, yol haritası, güvenlik/analitik/maliyet, katkı belgeleri, README, AGENTS ve bu raporu günceller; yeni uygulama dosyası veya bulut kaynağı oluşturmaz. Logo ve önceki kimlik/rol tasarımı korunmuştur.

Güncellenen **10 dosya**: [ARCHITECTURE.md](ARCHITECTURE.md), [REQUIREMENTS_TRACEABILITY.md](REQUIREMENTS_TRACEABILITY.md), [PROJECT_ROADMAP.md](PROJECT_ROADMAP.md), [ANALYTICS_PLAN.md](ANALYTICS_PLAN.md), [SECURITY_DESIGN.md](SECURITY_DESIGN.md), [MANUAL_SETUP.md](MANUAL_SETUP.md), [COST_ESTIMATE.md](COST_ESTIMATE.md), [CONTRIBUTIONS.md](CONTRIBUTIONS.md), [README.md](../README.md), [AGENTS.md](../AGENTS.md). Ek belgeler önceki “konu seçilmedi/Faz 1 başlamadı” talimatlarını ve güvenlik/analitik planını yeni tasarımla uyumlu tutar.

Faz 0 raporu tarihsel kanıt olarak korundu. Uygulama, test, bağımlılık kilitleri, Terraform, CI ve betikleri kapsayan **63 temel dosyanın SHA-256 değeri aynı**; bu alanlara yeni dosya eklenmedi. `.cache/phase1-baseline.json` yalnızca yok sayılan yerel doğrulama kaydıdır. Repo hâlâ commit içermeyen `main` dalındadır; origin değiştirilmedi.

## 15. Gerçekte çalıştırılan doğrulamalar

6 Aralık yaklaşık **23:26–23:27 İstanbul**: mevcut `./scripts/Validate.ps1` çalıştırıldı, çıkış kodu **0**, **15/15 kontrol başarılı**. Bunlar Tooth Fairy özellik testleri değil, korunmuş Faz 0 regresyonlarıdır.

| Kontrol | Gözlenen sonuç |
| --- | --- |
| Frontend lint / production build | Başarılı; çıktı 134,27 kB, tahmini aktarım 40,08 kB |
| Frontend birim testleri | **3/3** başarılı |
| npm dependency audit | **0 güvenlik açığı** |
| .NET locked restore / Release build | Başarılı; **0 uyarı, 0 hata** |
| Backend entegrasyon testleri | **5/5** başarılı, atlanan yok |
| Gerçek yerel health smoke | 5081 portunda `healthy / cloud-project-api / version 1` yanıtı başarılı |
| Playwright, Angular proxy → gerçek .NET API | **2/2** başarılı; bağlantı ve hata/yeniden deneme davranışları |
| Terraform fmt | Başarılı |
| Dört Terraform kökü | Azure/AWS uygulama ve bootstrap: `init -backend=false -input=false -lockfile=readonly` ve `validate` başarılı |
| Gitleaks çalışma ağacı taraması | Validator içinde başarılı; rapor dahil 23:51 tekrarında da sızıntı bulunmadı |
| Actionlint | Yerel `.tools/actionlint/actionlint.exe` ile başarılı, çıkış 0 |
| Git geçmişi taraması | **Atlandı: commit yok.** Çalıştırılmış/geçmişi temiz tarama diye raporlanmadı |
| Faz 0 kaynak bütünlüğü | **63/63 SHA-256 aynı**, beklenmeyen belge dışı yeni dosya yok |
| İlk tasarım kapsamı (6 Aralık) | **12/12 hikâye**, **59 senaryo**; değişiklikle 15 hikâye ve 81 planlanan senaryoya genişledi |
| İlk belge kontrolü (6 Aralık) | **27 Markdown, 105 yerel bağlantı**; kırık bağlantı/kod bloğu yok; bu sayılar değişiklik öncesi çalışmaya aittir |

İlk teslimin araç notu: `actionlint` adı PATH'te bulunmadığı için ilk çağrı çalışmadı; mevcut yerel exe'nin tam yoluyla tekrar başarılı oldu. Yeni araç kurulmadı. İlk teslimin belge/hash/tarama kontrolü 6 Aralık 23:51'de başarılıydı. Uygulama/test/config dosyaları değişmediği için tam validator bu belge değişikliğinde tekrar çalıştırılmadı.

**7 Aralık 00:05 değişiklik doğrulaması:** 63/63 temel SHA-256 aynı, belge/tasarım dışı yeni dosya yok. 27 Markdown dosyasındaki **117 yerel bağlantı** kontrol edildi; kırık bağlantı, bozuk karakter veya açık kod bloğu yok. **15/15 hikâye** izlenebilirlikte ve **81 benzersiz kabul senaryosu** var. Eski marka referansı kalmadı. İki SVG XML olarak doğrulandı, yerel önizlemeleri render edildi ve görsel olarak incelendi; dış kaynak/script içermezler. Önizlemeler yalnızca yok sayılan `.cache/` alanındadır.

Gitleaks tekrar taraması **sızıntı bulmadı**, Actionlint çıkış **0**. Ek olarak talep ekindeki iki geçici parola bellekte alınarak taranan repo dosyalarıyla karşılaştırıldı: **hiçbir dosyada bulunmadı**; değerler çıktıya veya dosyaya yazılmadı. Commit geçmişi hâlâ boş. Auth/admin/başlangıç hesapları kabul senaryoları **çalıştırılmadı**; önceki 15/15 sonucu bu ek özelliklerin testi olarak gösterilmez.

**7 Aralık 00:15 hasta uyarısı eki doğrulaması:** 63/63 temel dosya SHA-256 aynı, beklenmeyen belge dışı yeni dosya yok. **27 Markdown / 120 yerel bağlantı** kontrol edildi; kırık bağlantı, bozuk karakter veya eşleşmeyen kod bloğu yok. **16/16 kullanıcı hikâyesi** izlenebilirlikte, **97 benzersiz kabul senaryosu** mevcut; bunların **16'sı AC-WARN-01–16**. Raporun 16 bölümü ve önceki SVG'lerin XML yapısı korundu. Gitleaks sızıntı bulmadı, Actionlint çıkış 0, verilen geçici parolaların dosyalara yazılmadığı tekrar doğrulandı. Tam uygulama validator'ı bu belge değişikliği için yeniden çalıştırılmadı; önceki regresyon sonuçları üstte tarihleriyle korunur.

Hasta uyarısı özellik testleri ve gerçek Cosmos sayım/persistence/RU testleri **henüz çalıştırılmadı**. Gerçek geliştirme veya bulut kanıtı yerine belge kontrolü sunulmaz. Uyarı geçmişi, erişilebilir göstergeler, toplu/global sayım ve izolasyon kabulü Faz 2 ve sonraki gerçek bulut testlerinde kanıtlanacaktır.

**Yerel / entegrasyon / bulut ayrımı:** Mevcut 10 otomatik test ve gerçek yerel health isteği geçti. Yeni Tooth Fairy kabul senaryolarının hiçbiri çalıştırılmadı. Terraform doğrulaması kaynak oluşturma, uzaktan state, ücretsiz katman veya bulut bağlantısı kanıtı değildir. Entra, Cosmos, S3, Lambda, GA4 ve GitHub Actions bulut doğrulaması yapılmadı. Cloud hesap değişikliği, provisioning, deployment, commit ve push yapılmadı.

## 16. Kesin önerilen Faz 2 kapsamı ve durma noktası

Faz 2 onayından sonra: Tooth Fairy marka/giriş ekranı; yerel hash/oturum ve Entra policy/link sözleşmeleri; kullanıcı/rol/sahiplik ve hesap yönetimi; Türkçe yönetici paneli; sekiz klinik ekran ve mevcut klinik/görsel akışlar geliştirilecektir. **Hasta uyarısı oluşturma/geçmiş/geri çekme, yedi kategori/özel neden, toplu türetilen sayılar, tüm kümede filtre/sıralama ve bütün hasta-adı yüzeylerinde erişilebilir daire/+N göstergesi** bu önerilen kapsama eklenmiştir. AC-WARN-01–16 dahil testler yazılacak; otomatik uyarı/bildirim/tedavi kısıtlaması veya düzenlenebilir sayaç eklenmeyecektir.

Yerel auth hizmetleri test-only depolama ve çalışma anında üretilen test parolalarıyla sınanır; verilen parolalar test fixture'ına girmez. Sahte principal/owner bypass normal uygulamaya taşınmaz. Gerçek yerel auth ile test kimliği ayrıdır; normal host gerekli güvenli store yapılandırılana kadar kapalı kalır. Ayrı yerel demo-host/secure initializer paketlemesi ayrıca gözden geçirilecektir. Gerçek Entra/bulut kanıtı sonraki fazdadır; AWS test double başarısı gerçek işleme diye sunulmaz.

Anlamlı birim/API/tarayıcı testleri eklenir, mevcut test davranışları korunur; sonuçlar Türkçe Faz 2 raporuyla teslim edilir. Gerçek Cosmos/Entra/AWS/GA4 entegrasyonu, Terraform kaynakları, hesap değişikliği, deploy, commit/push bu yerel kapsamın dışındadır. Tam iş listesi ve sınırlar [PROJECT_ROADMAP.md](PROJECT_ROADMAP.md) içinde verilmiştir.

**Faz 1 tamamlandı. Faz 2 başlatılmadı; açık onay bekleniyor.**
