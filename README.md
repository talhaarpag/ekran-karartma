# Ekran Karartma

Tepside duran, ekranı %100'den %0'a kadar karartan Windows 11 uygulaması.

**[EkranKarartma.exe dosyasını indir](https://github.com/talhaarpag/ekran-karartma/raw/main/EkranKarartma.exe)** ve çalıştır. Kurulum gerekmez. Dosya imzalı olmadığı için Windows ilk açılışta "Windows kişisel bilgisayarınızı korudu" uyarısı gösterebilir. İstersen aşağıdaki adımla kaynak koddan kendin de derleyebilirsin.

| Kısayol | İşlev |
|---|---|
| **Ctrl+Alt+Home** veya **Ctrl+Alt+Backspace** | Ekranı geri getir (%100) |
| Ctrl+Alt+End | %0, karanlık |
| Ctrl+Alt+Aşağı / Yukarı | 10 puan azalt / artır |

Tepsi simgesine sol tık kaydırıcıyı, sağ tık hazır seviyeleri ve **Çıkış**'ı açar.

## Bilinmesi gereken

Karartma yazılımla yapılır, **arka ışık kapanmaz**. %0'da görüntü tamamen siyahtır, ama LCD panel arka ışığı az da olsa sızdırır; karanlık odada ekran hafif gri görünebilir. En koyu sonuç için monitörün kendi parlaklığını da 0'da bırakın.

## Ekranı göremez halde kalmamak için

- Uygulama her zaman %100'de açılır; son seviyeyi hatırlamaz.
- Kapanınca, çökünce ya da Görev Yöneticisi'nden sonlandırılınca Windows ekranı normale döndürür.
- Arayüz donarsa geri dönüş kısayolu 1 saniye sonra uygulamayı sonlandırır.
- İki geri dönüş kısayolu da başka programdaysa en düşük seviye %20 olur.
- Bilgisayar kilitlenince ekran normale döner, kilit açılınca seçili seviye yeniden uygulanır.

## Yöntem (26.12.2026 ölçümleri: KAZE Q80, 2560x1440, SDR, RTX 4070 SUPER)

- **DDC/CI:** monitör parlaklık ve kontrast sorgularına boş yanıt verdi (`6E-80-BE`); kullanılamıyor.
- **Gamma rampası:** Windows %50'ye kadar kabul etti, %49 ve altını reddetti.
- **Magnification API tam ekran renk matrisi:** %0'a kadar çalıştı ve süreç bitince kendiliğinden kalktı. Kullanılan yöntem bu; bütün masaüstüne, dolayısıyla bütün monitörlere uygulanır.

## Derleme ve test

`.\build.bat` derler. `.\testler.exe` uygulamayı gerçek tuşlarla dener; yaklaşık 20 saniye sürer, ekran birkaç kez kısa süre kararır. Önce çalışan uygulamayı kapatın (`EkranKarartma.exe --kapat`).

Otomatik başlatma ayarlanmamıştır.
