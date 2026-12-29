using System.Collections.Generic;
using System.IO;
using Shop.Data;
using UnityEditor;
using UnityEngine;

namespace Shop.Editor
{
    /// <summary>
    /// tools/make_sprites.py が書き出した絵の取り込み設定と、データへの登録。
    /// 1 マス = 128px = 1 ユニット。4 倍に拡大済みのドット絵なので、縮めてもドットがそろうように Bilinear ＋ ミップマップにする。
    /// </summary>
    public sealed class SpriteImport : AssetPostprocessor
    {
        const string Root = "Assets/_Project/Sprites";
        const string DataRoot = "Assets/_Project/Data";
        const int PixelsPerTile = 128;

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root + "/")) return;
            var ti = (TextureImporter)assetImporter;
            if (assetPath.StartsWith(Root + "/UI/"))
            {
                // ボタンなどの枠。縮めずに出すので、ドットをぼかさない
                ti.textureType = TextureImporterType.GUI;
                ti.npotScale = TextureImporterNPOTScale.None;
                ti.filterMode = FilterMode.Point;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                return;
            }
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = PixelsPerTile;
            ti.filterMode = FilterMode.Bilinear;
            ti.mipmapEnabled = true;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            // 床や壁を敷き詰められるように、余白を切り詰めない四角のメッシュにする
            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            ti.SetTextureSettings(settings);
            ti.textureCompression = TextureImporterCompression.Uncompressed;
        }

        public override uint GetVersion() => 3;

        /// <summary>ファイル名（客は「職業_」で始まる名前）を ID と合わせて、アセットに絵を登録する。絵のない物は変えない。</summary>
        [MenuItem("Shop/Assign Sprites")]
        public static void Assign()
        {
            int n = 0;
            foreach (var d in LoadAll<ItemData>("Items")) n += Set(d, "_icon", Find("Items", d.Id));
            foreach (var d in LoadAll<RareItemData>("RareItems")) n += Set(d, "_icon", Find("Items", d.Id));
            foreach (var d in LoadAll<FixtureData>("Fixtures")) n += Set(d, "_sprite", Find("Fixtures", d.Id));
            foreach (var d in LoadAll<JobData>("Jobs")) n += SetList(d, "_sprites", "Customers", $"{d.Id}_*.png");
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(GameDatabase.DefaultPath);
            n += Set(db, "_shopkeeper", Find("Characters", "shopkeeper"));
            n += Set(db, "_merchant", Find("Characters", "merchant"));
            n += SetList(db, "_viewSprites", "View", "*.png");
            AssetDatabase.SaveAssets();
            Debug.Log($"絵を {n} 枚登録しました");
        }

        static int SetList(Object target, string field, string folder, string pattern)
        {
            var sprites = new List<Sprite>();
            foreach (var path in Directory.GetFiles($"{Root}/{folder}", pattern))
                sprites.Add(AssetDatabase.LoadAssetAtPath<Sprite>(path.Replace('\\', '/')));
            sprites.RemoveAll(s => s == null);
            sprites.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            if (sprites.Count == 0) return 0;
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            p.arraySize = sprites.Count;
            for (int i = 0; i < sprites.Count; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
            return sprites.Count;
        }

        static int Set(Object target, string field, Sprite sprite)
        {
            if (target == null || sprite == null) return 0;
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = sprite;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
            return 1;
        }

        static Sprite Find(string folder, string id) => AssetDatabase.LoadAssetAtPath<Sprite>($"{Root}/{folder}/{id}.png");

        static IEnumerable<T> LoadAll<T>(string folder) where T : Object
        {
            foreach (var guid in AssetDatabase.FindAssets($"t:{typeof(T).Name}", new[] { $"{DataRoot}/{folder}" }))
                yield return AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
        }
    }
}
