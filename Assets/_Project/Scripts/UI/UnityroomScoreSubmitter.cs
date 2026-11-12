using System;
using System.Collections;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Shop.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace Shop.Game
{
    /// <summary>
    /// unityroom のランキングへスコアを送る（shousaisekkei.md 11.7）。
    /// 送り方は公式ライブラリ（naichilab/unityroom-client-library v0.9.6、MIT）と同じ。
    /// ライブラリは結果を返さないため、結果発表の「送信しました / できませんでした」を出せるよう自前で送る。
    /// HMAC キーは Git に入れない `Assets/_Project/Secrets/Resources/unityroom_hmac.txt` から読む。
    /// エディタでは送らずにログだけ出す（送り先の相対パスは unityroom の上でしか届かない）。
    /// </summary>
    public sealed class UnityroomScoreSubmitter : MonoBehaviour, IScoreSubmitter
    {
        public const string KeyResource = "unityroom_hmac";
        const int TimeoutSeconds = 10;

        [Tooltip("unityroom のスコアボードの番号")]
        [SerializeField] int _boardNo = 1;

        public void Submit(int score, Action<bool> onDone)
        {
            string key = LoadKey();
            if (Application.isEditor)
            {
                Debug.Log($"[unityroom] スコア {score}（ボード {_boardNo}）。エディタでは送らない。キー {(key != null ? "あり" : "なし")}");
                onDone?.Invoke(true);
                return;
            }
            if (key == null)
            {
                Debug.LogError($"[unityroom] HMAC キーがありません（Resources/{KeyResource}）");
                onDone?.Invoke(false);
                return;
            }
            StartCoroutine(Send(score, key, onDone));
        }

        static string LoadKey()
        {
            var asset = Resources.Load<TextAsset>(KeyResource);
            if (asset == null) return null;
            string key = asset.text.Trim();
            return key.Length > 0 ? key : null;
        }

        IEnumerator Send(int score, string key, Action<bool> onDone)
        {
            string path = ScorePath(_boardNo);
            string time = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
            string scoreText = score.ToString(CultureInfo.InvariantCulture);

            var form = new WWWForm();
            form.AddField("score", scoreText);
            using var request = UnityWebRequest.Post(path, form);
            request.timeout = TimeoutSeconds;
            request.SetRequestHeader("X-Unityroom-Signature", Sign(path, time, scoreText, key));
            request.SetRequestHeader("X-Unityroom-Timestamp", time);
            yield return request.SendWebRequest();

            bool ok = request.result == UnityWebRequest.Result.Success;
            Debug.Log($"[unityroom] スコア {score} の送信{(ok ? "成功" : "失敗")}: {request.responseCode} {request.error}");
            onDone?.Invoke(ok);
        }

        public static string ScorePath(int boardNo) => $"/gameplay_api/v1/scoreboards/{boardNo}/scores";

        /// <summary>署名。"POST\n{パス}\n{UNIX 秒}\n{スコア}" を base64 のキーで HMAC-SHA256 し、小文字の 16 進にする。</summary>
        public static string Sign(string path, string unixTime, string scoreText, string base64Key) =>
            Hmac($"POST\n{path}\n{unixTime}\n{scoreText}", base64Key);

        public static string Hmac(string data, string base64Key)
        {
            using var sha = new HMACSHA256(Convert.FromBase64String(base64Key));
            byte[] hash = sha.ComputeHash(new UTF8Encoding(false).GetBytes(data));
            var sb = new StringBuilder(hash.Length * 2);
            foreach (byte b in hash) sb.Append(b.ToString("x2"));
            return sb.ToString();
        }
    }
}
