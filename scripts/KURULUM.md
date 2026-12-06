# Glow Up – Mini oyun kurulumu (Unity 2D, mobil dikey)

## 1) Proje ayarları
- Scriptleri `Assets/Scripts/` içine at.
- Input: PlayerController yeni Input System paketini kullanır (Player Settings > Active Input Handling = Input System Package veya Both, ikisinde de çalışır). Sahnedeki EventSystem'de **InputSystemUIInputModule** olmalı (Unity "Replace with InputSystemUIInputModule" butonu çıkarırsa tıkla).
- Game görünümü: **1080×1920** (Portrait). Main Camera: Orthographic, Size ≈ 9.6 (PPU 100 ise 1920/100/2).
- Sprite import: arka planlar ve eşyalar için **Pixels Per Unit = 100**, Filter Mode = Bilinear.

## 2) Sahne
1. `Background` : bg_room.png, Sprite Renderer, Order in Layer = -10.
2. `GameManager` : boş obje + GameManager scripti.
3. `Player` : karakter sprite'ı, **Tag = Player**, y ≈ ekran altından 3-4 birim yukarı (halının üstü),
   + PlayerController, + BoxCollider2D (**Is Trigger**), + Rigidbody2D (Kinematic).
4. `ItemSpawner` : boş obje + ItemSpawner, `itemPrefab` ve `items` alanlarını doldur.
5. Canvas (Screen Space - Overlay, Canvas Scaler: Scale With Screen Size, 1080×1920, Match 0.5):
   - Glow ve Özgüven için: bar_track (Image) + üstünde bar_fill_* (Image) + ikon. Her ölçere bir `MeterUI` bağla.
   - Sayaç için TMP Text + `RoundTimerUI`.
6. Sahnede bir **EventSystem** olsun (UI butonlarına dokununca karakter kımıldamasın).

## 3) FallingItem prefab'ı
Boş obje > `FallingItem` scripti ekle, otomatik gelen bileşenler: SpriteRenderer, Rigidbody2D.
Ekle: **CircleCollider2D (Is Trigger)**, yarıçapı görselin gövdesine göre ayarla (aura hariç, yaklaşık %35 → PPU 100'de r≈0.45).
Prefab'ı `itemPrefab` alanına sürükle.

## 4) ItemData asset'leri (Create > GlowUp > Item Data), 12 tane
| Eşya | İyi mi | Glow | Özgüven | Ağırlık |
|---|---|---|---|---|
| good_su | ✔ | +5 | 0 | 1.2 |
| good_serum | ✔ | +7 | +1 | 1.0 |
| good_uyku | ✔ | +6 | +2 | 1.0 |
| good_spor | ✔ | +4 | +4 | 0.9 |
| good_kiyafet | ✔ | +6 | +3 | 0.7 |
| good_gunes | ✔ | +5 | 0 | 0.9 |
| bad_burger | ✘ | -6 | -1 | 1.0 |
| bad_seker | ✘ | -5 | 0 | 1.0 |
| bad_duman | ✘ | -8 | -2 | 0.8 |
| bad_el | ✘ | -7 | -2 | 0.8 |
| bad_stres | ✘ | -6 | -4 | 0.9 |
| bad_telefon | ✘ | -5 | -3 | 1.0 |
(Sayılar başlangıç değeri; test edip dengele. Eşya sprite'larını ItemData.sprite'a ata, kategoriyi seç.)

## 5) Aşama sprite'ları
Karakterde `GlowStageVisual` scriptini kullan, 4 sprite'ı (ham, düzen, stil, parlayan) sırayla ata.
E�ikler GameManager'daki `Stage Thresholds` alanında (varsayılan %25, %50, %75).

## 6) Günlük görev bağlantısı (sonraki adım)
Görev seçilince: `spawner.ClearMultipliers(); spawner.SetCategoryMultiplier(ItemCategory.Skincare, 2f);`
Tur bitince `GameManager.OnRoundEnded` sonucu hikaye katmanına gider.
