# Yuva Köy Tycoon

Unity 6 masaüstü prototipi. Arazi, yapılar, araçlar, insanlar ve hayvanlar çalışma sırasında üretilir. Harici görsel dosyası gerekmez.

## Açılış

Projeyi Unity 6 ile açın ve Play düğmesine basın. Windows uygulaması oluşturmak için Windows Build Support modülüyle **Yuva → Windows uygulamasini olustur** menüsünü kullanın. Çıktı `Builds/Windows/Yuva.exe` konumuna yazılır. Veri dosyalarını uygulamayla birlikte tutun.

## Kontroller

- Sol tık: seçili yapıyı yerleştir veya incele
- R: yapı yönünü değiştir
- WASD / oklar: kamerayı kaydır
- Tekerlek: yakınlaş
- Q / E: kamerayı döndür
- İncele ile bir yapı seçip duvar rengini değiştirebilir veya yapıyı genişletebilirsiniz.
- Üst çubuk: duraklatma ve 1×, 2×, 4×, 8×, 16× hız
- Kaydet / Aç: yerel kayıt

## Dünya ve ekonomi

Harita 48×48 hücredir. Dağlar, çimenler, çiçekler ve ağaçlar doğal alanlarda oluşur. Yollarda otomobiller ve teslimat araçları hareket eder. Yayalar ve yaban hayvanları simülasyonla ilerler.

Bir gün 1× hızda 30 saniyedir. Üç gün bir oyun ayıdır. Hız kademelerinin brüt işletme gelirine eklediği bonus sırasıyla %0, %12,5, %25, %37,5 ve %50'dir. Giderler simülasyon süresine göre hesaplanır. Konut ve işletmelerin çalışması için başlangıç yoluna bağlı yol gerekir.

## Doğrulama

C# sözdizimi ve çalışma zamanı API türleri Unity referanslarıyla derleyici üzerinden kontrol edildi. Unity Editor kurulumu bu ortamda başarısız olduğu için Play ve Windows derlemesi doğrulanamadı.
