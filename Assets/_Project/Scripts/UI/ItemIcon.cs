using Shop.Core;
using Shop.Data;
using UnityEngine;

namespace Shop.Game
{
    /// <summary>IMGUI のパネルに商品のアイコンを出す。絵は 1 枚 1 スプライトなので、テクスチャをそのまま描く。</summary>
    public static class ItemIcon
    {
        static Texture TextureOf(GameDatabase db, ItemDef item)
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

        /// <summary>
        /// 左にアイコンのついた切り替えボタン。長い文字は折り返す。
        /// アイコンを GUIContent に入れると、元の大きさ（128px）でボタンの幅が計算されてパネルからはみ出すので、別に重ねて描く。
        /// </summary>
        public static bool Toggle(GameDatabase db, ItemDef item, bool on, string text)
        {
            const float size = 32f;
            var style = new GUIStyle(GUI.skin.button) { wordWrap = true, alignment = TextAnchor.MiddleLeft };
            style.padding.left = (int)size + 10;
            // 高さを指定すると折り返したぶんが足されないので、文字に任せる
            bool result = GUILayout.Toggle(on, text, style);
            var tex = TextureOf(db, item);
            if (tex != null && Event.current.type == EventType.Repaint)
            {
                var r = GUILayoutUtility.GetLastRect();
                GUI.DrawTexture(new Rect(r.x + 5, r.y + (r.height - size) * 0.5f, size, size), tex, ScaleMode.ScaleToFit);
            }
            return result;
        }
    }
}
