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
                var clip = new SerializedObject(music[0]).FindProperty("_clip").objectReferenceValue;
                Assert.That(clip != null ? clip.name : null, Is.EqualTo(clipName));
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }
    }
}
