# Şehir Bulma Oyunu

Türkiye haritası üzerinde illeri bulmaya dayalı, **C#** ve **Windows Forms** ile geliştirilmiş bir masaüstü oyunu.

## Özellikler

- 4 oyun modu: Tüm Türkiye, Bölge Bölge (7 bölge, yakınlaşan harita), Plakadan İl Bul, Zamana Karşı
- Bulunan iller haritada yeşil kalır ve adı yazılır; aynı tur içinde sorular tekrar etmez
- İpucu, can sistemi, seri (combo) çarpanı ve rekorlar
- Oyun sonunda sonuç ekranı ve en çok zorlanılan iller listesi
- Koyu tema, fare ile üzerine gelinen ilin vurgulanması

## Teknik Notlar

- İl sınırları vektör olarak çizilir; harita yakınlaştırıldığında bulanıklaşmaz.
- Tıklanan ili bulmak için gizli bir "hit map" kullanılır: her il bellekteki bir bitmap'e benzersiz bir renkle boyanır, tıklanan pikselin renginden hangi il olduğu bulunur.
- Harita verisi: [Natural Earth](https://www.naturalearthdata.com) (public domain).

## Çalıştırma

Windows ve .NET 10 SDK gerekir. `SehirBulmaOyunu.slnx` dosyasını Visual Studio ile açıp çalıştırabilir ya da terminalden şu komutu kullanabilirsiniz:

```
dotnet run --project SehirBulmaOyunu
```
