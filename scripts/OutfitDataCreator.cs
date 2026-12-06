using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Menü: Outfits > Create OutfitData Assets
/// Projede (hangi klasörde olursa olsun) Outfit_[Ad]_Start / _Mid / _Fit adlı sprite'ları bulur ve
/// her kıyafet için Assets/Data/Outfits altında bir OutfitData oluşturur (varsa günceller).
/// İkon olarak Outfit_[Ad] adlı sprite kullanılır (ör. Outfit_Kot). Bulunamazsa ikon boş kalır, uyarı verir.
/// </summary>
public static class OutfitDataCreator
{
    private const string OutDir = "Assets/Data/Outfits";

    [MenuItem("Outfits/Create OutfitData Assets")]
    public static void Create()
    {
        Directory.CreateDirectory(OutDir);
        AssetDatabase.Refresh();

        int count = 0;
        var seen = new System.Collections.Generic.HashSet<string>();

        foreach (string guid in AssetDatabase.FindAssets("_Start t:Sprite"))
        {
            string file = Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(guid));
            if (!file.StartsWith("Outfit_") || !file.EndsWith("_Start")) continue;

            string baseName = file.Substring(0, file.Length - "_Start".Length);   // Outfit_Kot
            if (!seen.Add(baseName)) continue;
            string shortName = baseName.Substring("Outfit_".Length);              // Kot

            string assetPath = OutDir + "/" + baseName + ".asset";
            var data = AssetDatabase.LoadAssetAtPath<OutfitData>(assetPath);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<OutfitData>();
                AssetDatabase.CreateAsset(data, assetPath);
            }

            data.id = shortName.ToLowerInvariant();
            if (string.IsNullOrEmpty(data.displayName)) data.displayName = shortName;
            data.start = FindSprite(baseName + "_Start");
            data.mid = FindSprite(baseName + "_Mid");
            data.fit = FindSprite(baseName + "_Fit");
            data.icon = FindSprite(baseName);

            if (data.mid == null || data.fit == null)
                Debug.LogWarning($"{baseName}: Mid ya da Fit sprite'ı bulunamadı.");
            if (data.icon == null)
                Debug.LogWarning($"{baseName}: ikon bulunamadı. '{baseName}.png' adlı bir ikon ekle ya da OutfitData'ya elle ata.");

            EditorUtility.SetDirty(data);
            count++;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"OutfitData: {count} kıyafet oluşturuldu/güncellendi ({OutDir}).");
    }

    // Adı birebir eşleşen sprite'ı projede arar (ör. "Outfit_Kot" , "Outfit_Kot_Start" ile karışmaz).
    private static Sprite FindSprite(string exactName)
    {
        foreach (string guid in AssetDatabase.FindAssets(exactName + " t:Sprite"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(path) == exactName)
                return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        return null;
    }
}
