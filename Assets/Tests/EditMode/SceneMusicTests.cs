using System.Linq;
using NUnit.Framework;
using Shop.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Shop.Tests.EditMode
{
    /// <summary>どのシーンにも BGM と、音を聞く AudioListener が 1 つずつあるか。</summary>
    public class SceneMusicTests
    {
        [TestCase(SceneFlow.Title, "bgm_title")]
        [TestCase(SceneFlow.Opening, "bgm_title")]
        [TestCase(SceneFlow.Game, "bgm_shop")]
        [TestCase(SceneFlow.Ending, "bgm_ending")]
        public void Scene_HasMusicAndListener(string sceneName, string clipName)
        {
            var scene = EditorSceneManager.OpenPreviewScene($"Assets/_Project/Scenes/{sceneName}.unity");
            try
            {
                var roots = scene.GetRootGameObjects();
                Assert.That(roots.Sum(r => r.GetComponentsInChildren<AudioListener>(true).Length), Is.EqualTo(1));
                var music = roots.SelectMany(r => r.GetComponentsInChildren<SceneMusic>(true)).ToList();
                Assert.That(music.Count, Is.EqualTo(1));
                var so = new SerializedObject(music[0]);
                var clip = so.FindProperty("_clip").objectReferenceValue as AudioClip;
                Assert.That(clip != null ? clip.name : null, Is.EqualTo(clipName));
                // 曲を作り直して長さが変わったら、Shop/Add Scene Music で登録し直す
                Assert.That(so.FindProperty("_loopSeconds").floatValue, Is.EqualTo(MusicPlayer.LoopSecondsOf(clip)));
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        [TestCase("bgm_title")]
        [TestCase("bgm_shop")]
        [TestCase("bgm_ending")]
        public void CutLoop_JoinsWithoutGap(string clipName)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/_Project/Audio/{clipName}.wav");
            clip.LoadAudioData();
            float seconds = MusicPlayer.LoopSecondsOf(clip);
            var loop = MusicPlayer.CutLoop(clip, seconds);
            try
            {
                Assert.That(loop.samples, Is.EqualTo(Mathf.RoundToInt(seconds * loop.frequency)));
                // 切り出した曲の続き（頭）は、元の音で 1 周の後ろに付けた部分と同じはず
                int ch = clip.channels, n = clip.frequency / 20 * ch;
                var head = new float[n];
                var after = new float[n];
                loop.GetData(head, 0);
                clip.GetData(after, Mathf.RoundToInt((float)MusicPlayer.Margin * clip.frequency) + loop.samples);
                Assert.That(head.Max(Mathf.Abs), Is.GreaterThan(0.01f));
                Assert.That(head.Zip(after, (a, b) => Mathf.Abs(a - b)).Max(), Is.LessThan(0.05f));   // 圧縮による差は許す
            }
            finally
            {
                Object.DestroyImmediate(loop);
            }
        }
    }
}
