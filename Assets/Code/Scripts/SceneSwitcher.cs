using System;
using System.Collections;
using DG.Tweening;
using SoundSystem;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace YNQ.SceneSwitching
{
    [Flags]

    public enum SwitchFlags
    {
        None = 0,
        PlayAnimation = 1 << 0,
        AutoFadeOut = 1 << 1,
    }

    public static class SwitchSettings
    {
        public static readonly SwitchFlags Default = SwitchFlags.PlayAnimation | SwitchFlags.AutoFadeOut;
        public static readonly SwitchFlags NoAnimation = SwitchFlags.AutoFadeOut;
    }

    public class SceneSwitcher : MonoBehaviour
    {
        private struct SceneLoadRequest
        {
            public int sceneIndex;
            public string sceneName;

            public bool useID;
            public bool useName;
            public float fadeOutDuration;
            public SwitchFlags flags;

            public SceneLoadRequest(int sceneID, float fadeOutDuration, SwitchFlags flags)
            {
                sceneIndex = sceneID;
                sceneName = string.Empty;
                this.fadeOutDuration = fadeOutDuration;
                this.flags = flags;

                useID = true;
                useName = false;
            }

            public SceneLoadRequest(string sceneName, float fadeOutDuration, SwitchFlags flags)
            {
                sceneIndex = -1;
                this.sceneName = sceneName;
                this.fadeOutDuration = fadeOutDuration;
                this.flags = flags;

                useID = false;
                useName = true;
            }

            public bool Check(SwitchFlags flags)
                => (this.flags & flags) == flags;
        }

        [SerializeField] private Image _blackout;
        [SerializeField] private GameObject _animation;
        [SerializeField] private Canvas mainCanvas;
        [SerializeField] private Canvas animationCanvas;

        private static SceneSwitcher _instance;
        private bool _switching;

        private const float FADE_IN_DURATION = 0.3f;
        private const float FADE_OUT_DURATION = 1;

        public static SceneSwitcher Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = Instantiate(Resources.Load<SceneSwitcher>("SceneSwitcher"));
                    DontDestroyOnLoad(_instance);
                }

                return _instance;
            }
        }

        private static void SwitchScene(SceneLoadRequest request)
        {
            if (Instance == null || Instance._switching)
                return;

            Instance._switching = true;
            Instance.mainCanvas.gameObject.SetActive(true);

            Instance._blackout.DOFade(1, FADE_IN_DURATION)
                .SetUpdate(true)
                .onComplete = () => 
                {
                    Instance.StartCoroutine(HandleSceneTransition(request));

                    if (request.Check(SwitchFlags.PlayAnimation))
                        Instance.animationCanvas.gameObject.SetActive(true);
                };
        }

        public static void SwitchScene(string sceneName, SwitchFlags flags)
            => SwitchScene(new SceneLoadRequest(sceneName, FADE_OUT_DURATION, flags));

        public static void SwitchScene(int sceneID, SwitchFlags flags)
            => SwitchScene(new SceneLoadRequest(sceneID, FADE_OUT_DURATION, flags));

        public static void SwitchScene(string sceneName) =>
            SwitchScene(new SceneLoadRequest(sceneName, FADE_OUT_DURATION, SwitchSettings.Default));

        public static void SwitchScene(int sceneID) =>
            SwitchScene(new SceneLoadRequest(sceneID, FADE_OUT_DURATION, SwitchSettings.Default));

        private static IEnumerator HandleSceneTransition(SceneLoadRequest request)
        {
            Instance._animation.SetActive(true);

            var operation = request.useID
                ? SceneManager.LoadSceneAsync(request.sceneIndex)
                : SceneManager.LoadSceneAsync(request.sceneName);

            if (operation == null)
                yield break;

            yield return new WaitUntil(() => operation.isDone);

            Instance._animation.gameObject.SetActive(false);
            Time.timeScale = 1;
            Instance._switching = false;

            if (request.Check(SwitchFlags.AutoFadeOut))
            {
                Hide();
            }
        }

        public static void Hide()
        {
            Instance.animationCanvas.gameObject.SetActive(false);

            Instance._blackout.DOFade(0, FADE_OUT_DURATION)
                .SetUpdate(UpdateType.Fixed)
                .SetDelay(0.2f)
                .OnComplete(() =>
                {
                    Instance.mainCanvas.gameObject.SetActive(false);
                });
        }
    }

}