using System.Collections.Generic;
using Shop.Core;

namespace Shop.Game
{
    /// <summary>
    /// 最初の数か月に出す「次は○○をしよう」のヒントを選ぶ。上から順に、当てはまった最初の 1 つを返す。
    /// やることが見つからなければ、その月の一般的なヒントを順番に返す。文言は仮（T-13 と一緒に見直す）。
    /// </summary>
    public static class TipAdvisor
    {
        static readonly string[] Month1 =
        {
            "お客さんの吹き出しを見てみよう。欲しい品がないと、しょんぼりして帰ってしまいます",
            "品が売れると評判が上がります。評判がたまると、月末に★が上がります",
            "右上の ▶▶ を押すと 2 倍速で進みます",
            "月末に収支が出ます。よく売れた品は多めに仕入れよう",
        };

        static readonly string[] Month2 =
        {
            "★が上がると、新しい品と、新しいお客さんが来るようになります",
            "「配置」で観葉植物や絨毯を置くと、店の雰囲気が上がります",
            "行商人が来たら、限定品を買えます。並べるには特売台が必要です",
            "棚が足りなくなったら「拡張」で店を広げよう",
        };

        /// <param name="rotation">一般的なヒントを選ぶ番号（時間で増やす）</param>
        public static string Next(GameSession s, bool placementOpen, bool wholesalerOpen, bool userPaused, int rotation)
        {
            int shelves = 0;
            Shelf unassigned = null, empty = null;
            foreach (var shelf in s.Shelves)
            {
                if (shelf.IsBargainTable) continue;
                shelves++;
                if (shelf.Item == null) unassigned ??= shelf;
                else if (shelf.Displayed == 0 && s.Warehouse.Count(shelf.Item) == 0) empty ??= shelf;
            }

            if (wholesalerOpen)
            {
                if (empty != null) return $"{empty.Item.Name}の「+」で買う数を決めて、「購入」を押そう。買った品は店員が棚に並べます";
                return "買い終わったら「閉じる」。品が減ってきたら、また仕入れよう";
            }

            if (placementOpen)
            {
                if (shelves == 0) return "左の「武器棚」「防具棚」「道具棚」を押してから、店の床をクリックすると棚を置けます";
                int free = s.State.FreeShelvesLeft;
                if (free > 0) return $"あと {free} 台、棚を無料で置けます。武器・防具・道具の棚をそろえよう";
                if (unassigned != null) return "置いた棚をクリックして、並べる品を選ぼう";
                if (empty != null) return $"「仕入れ（問屋）」を押して、{empty.Item.Name}を買おう";
                return "準備ができたら、左下の「完了」を押してお店を開けよう";
            }

            if (shelves == 0) return "下の「配置」を押して、棚を置こう";
            if (unassigned != null) return "棚をクリックして、並べる品を選ぼう";
            if (empty != null) return $"{empty.Def.Name}が空です。下の「仕入れ」で{empty.Item.Name}を買い足そう";
            if (userPaused) return "時間が止まっています。右上の ▶ を押すと進みます";

            IReadOnlyList<string> general = s.Clock.Month <= 1 ? Month1 : Month2;
            return general[((rotation % general.Count) + general.Count) % general.Count];
        }
    }
}
