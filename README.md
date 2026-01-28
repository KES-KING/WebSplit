# WebSplit

WebSplit, aynı ekranda birden fazla içeriği yan yana (veya alt alta) görüntülemek için tasarlanmış bir Windows uygulamasıdır. Amaç; tek bir ekranda web sayfaları, YouTube içerikleri ve (isteğe bağlı) uzak masaüstü (RDP) oturumlarını düzenli bir “grid” içinde birlikte kullanabilmektir.

## Neler Yapabilirsiniz?

- **Ekranı bölerek** birden fazla kutu oluşturabilir, her kutuda farklı içerik gösterebilirsiniz.
- Kolonlar ekleyip her kolonun iç yerleşimini **Altlı Üstlü** veya **Yan Yana** olarak seçebilirsiniz.
- Kutuların boyutlarını **sürükleyerek** ayarlayabilirsiniz (kolon genişlikleri ve kutu oranları).
- Web kutularında normal web adresleri açabilirsiniz.
- YouTube kutularında YouTube linki/ID ile video açabilirsiniz.
- RDP kutularında uzak masaüstü bağlantısını uygulama içinde görüntüleyebilirsiniz.
- İstediğiniz kutuyu **Grid** seçeneği ile ana ekranda gizleyebilir/gösterebilirsiniz.
- Ayarları `.config` dosyasına **dışa aktarabilir** ve istediğiniz zaman **içe aktararak** geri yükleyebilirsiniz.
- Kiosk kullanımına uygun şekilde tam ekranda çalıştırabilirsiniz.

## Kısa Kullanım

1. Uygulamayı açın.
2. Üst menüden **Dosya > Ayarlar** bölümüne girin.
3. Kolon ekleyin, her kolonun iç yerleşimini seçin ve kutu sayısını belirleyin.
4. “Ekran” sekmesinde her kutu için:
   - **Normal**: Web adresi girin
   - **YouTube**: YouTube linki/ID girin
   - **RDP**: RDP adresi seçin/girin
   - **Grid**: Kutunun ana ekranda görünüp görünmeyeceğini belirleyin
5. “RDP” sekmesinde bağlantıları (adres, kullanıcı adı, şifre) yönetin ve **Grid** seçeneğiyle gösterimini kontrol edin.
6. Kaydedin; uygulama düzeni hemen güncellenir.

## Kiosk / Tam Ekran

- Üst menüdeki **Tam Ekran** butonu ile kiosk kullanımı için tam ekrana geçebilirsiniz.
- Kiosk modundan çıkmak için **ESC** veya **F11** kullanın.

## Ayarları Yedekleme

Ayarlar ekranının altındaki:

- **Dışa Aktar...** ile mevcut ayarları `.config` dosyasına kaydedebilirsiniz.
- **İçe Aktar...** ile daha önce kaydettiğiniz `.config` dosyasını yükleyebilirsiniz.

## Lisans

Bu proje **GNU GPL v2** lisansı ile dağıtılır. Kurulum sırasında lisans metni gösterilir.

