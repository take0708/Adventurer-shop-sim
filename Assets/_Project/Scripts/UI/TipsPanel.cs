using UnityEngine;

namespace Shop.Game
{
    /// <summary>
    /// 最初の数か月だけ、画面の左上の空きに「次は○○をしよう」を出す（中身は TipAdvisor）。
    /// 左上に入りきらない（配置モードで画面が狭い）ときは、店の下の余白に出す。
    /// パネルやダイアログが開いている間は出さない。
    /// 仮の UI: IMGUI で描く。日本語フォントを決めたら uGUI ＋ TextMeshPro に置き換える（kousei.md 11 章）。
    /// </summary>
    public sealed class TipsPanel : MonoBehaviour
    {
        const float MinWidth = 200f, MaxWidth = 320f, BottomMenuHeight = 52f;

        [SerializeField] GameRunner _runner;
        [SerializeField] Camera _camera;
        [SerializeField] PlacementMode _placement;
        [SerializeField] WholesalerPanel _wholesaler;
        [SerializeField] ShelfAssignPanel _shelfPanel;
        [SerializeField] ExpandPanel _expand;
        [SerializeField] MerchantPanel _merchant;
        [SerializeField] ModalQueue _modal;
        [SerializeField] TitleConfirmPanel _titleConfirm;
        [Tooltip("この月まで出す")]
        [SerializeField] int _months = 2;
        [Tooltip("一般的なヒントを切り替える間隔（秒、実時間）")]
        [SerializeField] float _rotateSeconds = 8f;

        GUIStyle _title, _text;

        void OnGUI()
        {
            var s = _runner.Session;
            if (s == null || s.IsEnded || s.Clock.Month > _months || HelpPanel.AnyOpen) return;
            if (_shelfPanel.IsOpen || _expand.IsOpen || _merchant.IsOpen || _titleConfirm.IsOpen || _modal.IsShowing) return;
            if (_title == null)
            {
                _title = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, wordWrap = false };
                _title.normal.textColor = new Color(1f, 0.9f, 0.5f);
                _text = new GUIStyle(GUI.skin.label) { wordWrap = true };
            }

            bool placing = _placement.IsOpen;
            int rotation = (int)(Time.unscaledTime / _rotateSeconds);
            string tip = TipAdvisor.Next(s, placing, _wholesaler.IsOpen, _runner.IsPausedBy(PauseReason.User), rotation);

            // 左は配置モードのパネルの右、右は店の左の壁まで
            float left = placing ? PlacementMode.PanelWidth + 16 : 8;
            float wall = _camera.WorldToScreenPoint(TilePosition.Origin + new Vector3(-0.3f, 0f) * TilePosition.TileSize).x;
            float gap = wall - 8 - left;
            bool top = gap >= MinWidth;
            float width = top ? Mathf.Min(gap, MaxWidth) : Mathf.Min(MaxWidth + 60, Screen.width - left - 8);

            var box = GUI.skin.box;
            float inner = width - box.padding.horizontal;
            float height = box.padding.vertical + _title.CalcHeight(new GUIContent("ヒント"), inner) + _text.CalcHeight(new GUIContent(tip), inner) + 4;
            float y = top ? 8 : Screen.height - height - 8 - (placing ? 0 : BottomMenuHeight);

            var rect = new Rect(left, y, width, height);
            ImGuiBlocker.Register(rect);
            GUILayout.BeginArea(rect, box);
            GUILayout.Label($"ヒント（{_months} か月目まで）", _title);
            GUILayout.Label(tip, _text);
            GUILayout.EndArea();
        }
    }
}
