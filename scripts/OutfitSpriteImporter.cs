using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Adı "Outfit_" ile başlayan tüm PNG'leri (kıyafet sprite'ları ve ikonlar) klasörden bağımsız olarak
/// doğru sprite ayarlarıyla içe aktarır: sıkıştırma yok, pivot ortada, tam dikdörtgen mesh.
/// Tüm kıyafet sprite'ları aynı tuvalde (536x800) ve aynı pivotta olmalı ki kafa katmanıyla hizalı kalsın.
/// Ayar zaten içe aktarılmış dosyalara uygulanmaz: onları seçip sağ tık > Reimport yap.
/// </summary>
public class OutfitSpriteImporter : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        string file = Path.GetFileNameWithoutExtension(assetPath);
        if (!file.StartsWith("Outfit_")) return;

        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.spritePixelsPerUnit = 100;

        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)SpriteAlignment.Center;
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
    }
}
