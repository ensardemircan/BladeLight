# Blade Light
Rampage Blade Plus **KB-R28** için Türkçe, açık kaynak Windows aydınlatma uygulaması.

**Rampage Blade Plus KB-R28 modelinde kullanıcı tarafından test edildi ve çalıştığı doğrulandı.**

[**EXE indir**](https://github.com/ensardemircan/BladeLight/releases/latest) · [Hata bildir](https://github.com/ensardemircan/BladeLight/issues/new/choose) · [Değişiklikler](CHANGELOG.md)

## Özellikler
- Sabit ışık, nefes, tuşa tepki ve ışık halkaları dahil 19 yerleşik efekt.
- 0–13 parlaklık kademesi ve En parlak düğmesi.
- Desteklenen efektler için üç hız seçeneği.
- Klavyeye kaydedilmiş M1, M2 ve M3 profillerini açma.
- Türkçe Q klavye çizimi, animasyonlu tahmini önizlemeler ve USB yeniden tarama.

## Uyumluluk
Kaynak kodu **KB-R28 / USB 1.16** sürümünü hedefler: VID `1A2C`, PID `9EF4`, revizyon `0116`. Diğer model veya revizyonlar için uyumluluk iddiası yoktur. Birden fazla eşleşen aygıt olduğunda uygulama işlem yapmaz.

Windows ve .NET Framework çalışma zamanı gereklidir. EXE tek dosyadır; .NET çalışma zamanı dosyanın içine gömülü değildir. Derleme betiği 64 bit Windows ortamını kullanır.

Önizleme desenleri ve zamanlaması fiziksel klavyeden farklı olabilir. Tuş başına özel ışık için klavyenin kendi M profil kayıt özelliğini kullan; uygulama mevcut profilleri açabilir.

## Kullanım
1. [Releases](https://github.com/ensardemircan/BladeLight/releases/latest) bölümünden `BladeLight.exe` dosyasını indir.
2. Klavyeyi USB ile bağla, uygulamayı aç.
3. Efekt, parlaklık veya hız seç; ayarlar otomatik gönderilir.
4. Cihaz görünmezse **USB tara** düğmesine bas.

Kurulum paketi gerekmez. Bu bağımsız bir topluluk projesidir; Rampage tarafından yayımlanmış resmî yazılım değildir.

## Sorun giderme
USB bağlantısını, model ve revizyonu kontrol et. Birden fazla eşleşen cihaz varsa yalnızca hedef klavyeyi bağlı bırak. Hata bildirirken Windows sürümü, aygıt revizyonu, hata metni ve tekrar oluşturma adımlarını ekle.

## İndirme doğrulaması
v5.2.0 sürümünde sağlanan EXE için SHA-256:
```text
577ED49E7612188E44C5B2DC14504AE3C5A82DF027275BCD397FE44F9AA356B6
```
```powershell
Get-FileHash .\BladeLight.exe -Algorithm SHA256
```

## Kaynaktan derleme
Kaynak ZIP dosyasını aç veya depoyu klonla. 64 bit Windows üzerinde, proje klasöründe:
```powershell
powershell.exe -NoProfile -File .\Derle_BladeLight.ps1
```
Betik Windows .NET Framework `Framework64\v4.0.30319\csc.exe` derleyicisini kullanır ve aynı klasörde EXE üretir. PowerShell betik çalıştırma politikanın bu işleme izin vermesi gerekir. GitHub Actions kaynakları Windows üzerinde derler; fiziksel klavye davranışını test etmez.

| Dosya | Görevi |
| --- | --- |
| BladePlusIsik.cs | Arayüz ve ayar gönderimi |
| BladeHidModeControl.cs | USB HID bağlantısı ve komutlar |
| BladeKeyboardPreview.cs | Klavye çizimi ve önizleme |
| BladeLight.ico | Uygulama simgesi |
| BladeLight.manifest | Ekran ölçekleme ayarı |
| Derle_BladeLight.ps1 | Derleme betiği |

## Katkı ve lisans
[Katkı yönergeleri](CONTRIBUTING.md) · [MIT lisansı](LICENSE).
Proje MIT lisansı altında açık kaynak olarak yayımlanır.
