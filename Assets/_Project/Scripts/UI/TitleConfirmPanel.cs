using Shop.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Shop.Game
{
    /// <summary>
    /// 「タイトルに戻る」の確認（SC-13）。下のメニューの「タイトルへ」で開く。開いている間は時間を止める（Quit）。
    /// 途中のデータは保存していないので、戻る前に必ず確かめる。続ける / Esc で閉じる。
    /// 仮の UI: IMGUI で描く。uGUI ＋ TextMeshPro に置き換える（kousei.md 11 章）。
    /// </summary>
    public sealed class TitleConfirmPanel : MonoBehaviour, IGameEventHandler
    {
        const float Width = 400f, Height = 190f;

        [SerializeField] GameRunner _runner;

        GUIStyle _text;

        public bool IsOpen { get; private set; }

        public void Open()
        {
            IsOpen = true;
            _runner.Pause(PauseReason.Quit);
        }

        public void Close()
        {
            // 切り替えが始まったら、暗くなる間に時間が動かないよう開いたままにする
            if (SceneFlow.Busy) return;
            IsOpen = false;
            _runner.Resume(PauseReason.Quit);
        }

        public void Handle(GameEvent e)
        {
            if (e is SessionStartedEvent) Close();
        }

        void Update()
        {
            if (!IsOpen) return;
            var k = Keyboard.current;
            if (k != null && k.escapeKey.wasPressedThisFrame) Close();
        }

        void OnGUI()
        {
            if (!IsOpen) return;
            _text ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            ModalQueue.DimBackground();

            GUILayout.BeginArea(new Rect((Screen.width - Width) / 2, (Screen.height - Height) / 2, Width, Height), GUI.skin.window);
            GUILayout.FlexibleSpace();
            GUILayout.Label("タイトルに戻りますか？\nここまでの進みは保存されません。", _text);
            GUILayout.FlexibleSpace();
            GUILayout.BeginHorizontal();
            bool stay = GUILayout.Button("続ける（Esc）", GUILayout.Height(36));
            bool quit = GUILayout.Button("タイトルに戻る", GUILayout.Height(36));
            GUILayout.EndHorizontal();
            GUILayout.EndArea();

            if (quit) SceneFlow.Go(SceneFlow.Title);
            else if (stay) Close();
        }
    }
}
