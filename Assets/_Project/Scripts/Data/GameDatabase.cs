using System.Collections.Generic;
using UnityEngine;

namespace Shop.Data
{
    /// <summary>数値のアセットをまとめて持つ 1 つのアセット（shousaisekkei.md 11.1）。</summary>
    [CreateAssetMenu(menuName = "Shop/Game Database")]
    public sealed class GameDatabase : ScriptableObject
    {
        public const string DefaultPath = "Assets/_Project/Data/GameDatabase.asset";

        [SerializeField] List<ItemData> _items = new List<ItemData>();
        [SerializeField] List<RareItemData> _rareItems = new List<RareItemData>();
        [SerializeField] List<JobData> _jobs = new List<JobData>();
        [SerializeField] StarTable _starTable;
        [SerializeField] List<FixtureData> _fixtures = new List<FixtureData>();
        [SerializeField] ShopSizeTable _sizes;
        [SerializeField] BalanceConfig _balance;
        [Tooltip("カウンターの奥に立つ店主の絵")]
        [SerializeField] Sprite _shopkeeper;
        [SerializeField] Sprite _merchant;
        [Tooltip("床・壁・道と、客の気持ちの吹き出し。名前で引く")]
        [SerializeField] List<Sprite> _viewSprites = new List<Sprite>();

        public IReadOnlyList<ItemData> Items => _items;
        public IReadOnlyList<RareItemData> RareItems => _rareItems;
        public IReadOnlyList<JobData> Jobs => _jobs;
        public StarTable StarTable => _starTable;
        public IReadOnlyList<FixtureData> Fixtures => _fixtures;
        public ShopSizeTable Sizes => _sizes;
        public BalanceConfig Balance => _balance;
        public Sprite Shopkeeper => _shopkeeper;
        public Sprite Merchant => _merchant;

        /// <summary>ID から配置物のアセットを引く（View が見た目を取るため）。</summary>
        public FixtureData FixtureOf(string id)
        {
            foreach (var f in _fixtures) if (f != null && f.Id == id) return f;
            return null;
        }

        /// <summary>職業の客の絵。複数あれば customerId で変える（同じ客はいつも同じ絵）。なければ null。</summary>
        public Sprite CustomerSpriteOf(string jobId, int customerId)
        {
            foreach (var j in _jobs)
                if (j != null && j.Id == jobId && j.Sprites.Count > 0)
                    return j.Sprites[(int)((uint)customerId * 2654435761u >> 16) % j.Sprites.Count];
            return null;
        }

        /// <summary>床や吹き出しなどの絵を名前（ファイル名）で引く。なければ null。</summary>
        public Sprite ViewSpriteOf(string name)
        {
            foreach (var s in _viewSprites) if (s != null && s.name == name) return s;
            return null;
        }

        /// <summary>ID から商品のアイコンを引く。</summary>
        public Sprite IconOf(string id)
        {
            foreach (var i in _items) if (i != null && i.Id == id) return i.Icon;
            foreach (var r in _rareItems) if (r != null && r.Id == id) return r.Icon;
            return null;
        }

#if UNITY_EDITOR
        public void EditorSet(List<ItemData> items, List<RareItemData> rareItems, List<JobData> jobs, StarTable starTable,
            List<FixtureData> fixtures, ShopSizeTable sizes, BalanceConfig balance)
        {
            _items = items; _rareItems = rareItems; _jobs = jobs; _starTable = starTable;
            _fixtures = fixtures; _sizes = sizes; _balance = balance;
        }
#endif
    }
}
