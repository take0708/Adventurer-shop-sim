using Shop.Core;
using Shop.Data;
using UnityEngine;

namespace Shop.Game
{
    /// <summary>IMGUI のパネルに商品のアイコンを出す。絵は 1 枚 1 スプライトなので、テクスチャをそのまま描く。</summary>
    public static class ItemIcon
    {
        public static Texture TextureOf(GameDatabase db, ItemDef item)
        {
            var sprite = db.IconOf(item.Id);
            return sprite != null ? sprite.texture : null;
        }

        /// <summary>size 四方の場所を取って描く。絵がなければ空ける。</summary>
        public static void Draw(GameDatabase db, ItemDef item, float size)
        {
            var rect = GUILayoutUtility.GetRect(size, size, GUILayout.Width(size), GUILayout.Height(size));
            var tex = TextureOf(db, item);
            if (tex != null) GUI.DrawTexture(rect, tex, ScaleMode.ScaleToFit);
        }
    }
}
