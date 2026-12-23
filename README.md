# DES Çalışma Merkezi V2

Windows 10/11 için Türkçe ve İngilizce taşınabilir klasör kataloğu. .NET Framework 4.8 gerekir.

![Örnek klasörler](docs/preview.png)

## Başlangıç

1. Taşınabilir ZIP dosyasını yazma izniniz olan bir klasöre çıkarın. DES.exe dosyasını çalıştırın. Uygulama dijital olarak imzalanmamıştır.
2. **Klasör ekle** ile bir veya birkaç konum seçin. Alt klasörler de taranır. Üst klasörü eklemek içindeki ayrı kaynakları birleştirir.
3. **Kategoriyi değiştir** ile bir kategori seçin veya kendi adınızı yazın. **Otomatiğe dön** seçimi kaldırır. Tercihler klasör yoluna bağlıdır.
4. **Gizle** seçilen dalı tarama dışında tutar. **Görünümü yönet → Tekrar göster → Uygula** ile geri alın. Bir kaynağın tamamını çıkarmak için **Listeden çıkar** seçin ve uygulayın.
5. F5 ile yenileyin. Ctrl+F ile arayın. Bir klasöre çift tıklayarak içine girin veya **Klasörü aç** ile Windows'ta görüntüleyin.

## Analiz ve gizlilik

Dosya içeriği açılmaz. Ad, uzantı, boyut ve tarih kullanılır. Alt klasörler dahil dosyaların en az %55’i aynı türdeyse o tür önerilir. Aksi durumda Karma gösterilir. package.json gibi proje işaretleri önceliklidir. Üst satırlar alt satırları da içerir.

İncelenecekler bölümünde boş veya karma klasörler, doğrudan 100 veya daha fazla dosya içerenler, en az 1 GiB büyüklüğünde dosya barındıranlar ve okuma sorunları gösterilir. Bunlar silme önerisi değildir.

Gizli ve sistem öğeleri, bağlantılar ve bazı bulut yer tutucuları atlanır. Bağımlılık ve önbellek atlama ayarı değiştirilebilir. Sınır 50.000 klasör ve 90 alt düzeydir. Sonuçlar eksik olabilir.

Uygulama klasör taşımaz ve dosya silmez. Ayarlar uygulamanın yanında preferences.xml içinde tutulur. Kişisel yollar içerebilir. Bu dosyayı paylaşmayın. Paylaşmak için orijinal ZIP paketini kullanın.

## Kaynaktan derleme

Windows komut satırında build.cmd çalıştırın. Derleme ve geçici örneklerle test için build.cmd test kullanın. Harici paket gerekmez.

## English

Extract the portable ZIP to a writable folder and run DES.exe on Windows with .NET Framework 4.8. Switch to EN if needed. Add folders to scan, change categories or type custom names. Hide excludes an entire branch. Manage visibility restores hidden folders or removes sources. F5 rescans. Local settings in preferences.xml contain private paths. Do not distribute that file. Build and test with build.cmd test.

MIT License

