# Blade Light

Blade Light, Rampage Blade Plus **KB-R28** klavyesinin aydınlatmasını Windows üzerinden kontrol eden bir C# ve Windows Forms uygulamasıdır. Efekt, parlaklık ve hız değişikliklerini USB üzerinden klavyeye gönderir.

## Özellikler

- Sabit ışık, nefes, tuşa tepki ve ışık halkaları dahil 19 yerleşik efekt
- 0–13 parlaklık kademesi ve **En parlak** düğmesi
- Desteklenen efektler için üç hız seçeneği
- Klavyeye kaydedilmiş M1, M2 ve M3 profillerini açma
- Türkçe Q klavye çizimi ve tüm yerleşik efektler için önizleme

## Kullanım

1. Blade Plus klavyeyi USB ile bağla ve `BladeLight.exe` dosyasını çalıştır.
2. Efekt, parlaklık veya hız seç. Ayarlar otomatik gönderilir.
3. Klavye görünmüyorsa sağ üstteki **USB tara** düğmesine bas.

Uygulama KB-R28'in **USB 1.16** sürümünü hedefler. Tek tuşun ışığını değiştirmek için klavyenin kendi M profil kayıt özelliğini kullan. Uygulama bu kayıtları açabilir.

Animasyonlar **Tahmini önizleme** etiketiyle gösterilir. Klavyedeki desen ve zamanlama farklı olabilir.

## Kaynaktan derleme

64 bit Windows'ta, .NET Framework C# derleyicisiyle derlenir. Bu klasörde PowerShell üzerinden çalıştır.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Derle_BladeLight.ps1
```

Derleme sonucunda aynı klasörde çalıştırılabilir tek dosya olan `BladeLight.exe` oluşur.

| Dosya | Görevi |
| --- | --- |
| `BladePlusIsik.cs` | Uygulama arayüzü ve ayar gönderimi |
| `BladeHidModeControl.cs` | USB HID bağlantısı ve ışık komutları |
| `BladeKeyboardPreview.cs` | Türkçe Q klavye çizimi ve efekt önizlemeleri |
| `BladeLight.ico` | Uygulama simgesi |
| `BladeLight.manifest` | Windows ekran ölçekleme ayarı |
| `Derle_BladeLight.ps1` | Tek EXE üreten derleme betiği |
