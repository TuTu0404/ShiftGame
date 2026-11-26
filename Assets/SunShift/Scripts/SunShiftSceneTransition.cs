using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SunShift
{
    public sealed class SunShiftSceneTransition : MonoBehaviour
    {
        public static bool IsRunning { get; private set; }
        SunShiftIrisGraphic iris;
        float previousTimeScale;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() { IsRunning = false; }

        public static bool LoadScene(string path, float closeDuration, float openDuration, AnimationCurve openCurve = null)
        {
            if (IsRunning || !Application.CanStreamedLevelBeLoaded(path)) return false;
            var host = new GameObject("Circular Scene Transition", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(SunShiftSceneTransition));
            DontDestroyOnLoad(host);
            var canvas = host.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32767;
            var transition = host.GetComponent<SunShiftSceneTransition>();
            var curve = openCurve != null && openCurve.length >= 2 ? new AnimationCurve(openCurve.keys) : null;
            transition.StartCoroutine(transition.Run(path, closeDuration, openDuration, curve));
            return true;
        }

        IEnumerator Run(string path, float closeDuration, float openDuration, AnimationCurve openCurve)
        {
            IsRunning = true;
            previousTimeScale = Time.timeScale;
            Time.timeScale = 0;
            var mask = new GameObject("Screen Mask", typeof(RectTransform), typeof(RectMask2D), typeof(Image));
            mask.transform.SetParent(transform, false);
            Stretch(mask.GetComponent<RectTransform>());
            mask.GetComponent<Image>().color = Color.clear;
            var graphic = new GameObject("Circular Reveal", typeof(RectTransform), typeof(SunShiftIrisGraphic));
            graphic.transform.SetParent(mask.transform, false);
            Stretch(graphic.GetComponent<RectTransform>());
            iris = graphic.GetComponent<SunShiftIrisGraphic>();
            iris.color = Color.black;
            yield return Animate(1, 0, closeDuration);
            // Keep the mask opaque while the new scene and its Start methods initialize.
            var load = SceneManager.LoadSceneAsync(path);
            if (load == null) { Finish(); yield break; }
            while (!load.isDone) yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
            yield return null;
            yield return Animate(0, 1, openDuration, openCurve);
            Finish();
        }

        IEnumerator Animate(float from, float to, float duration, AnimationCurve curve = null)
        {
            duration = Mathf.Max(.05f, duration);
            float startedAt = Time.unscaledTime;
            float elapsed = 0;
            iris.SetOpen(from);
            while (elapsed < duration)
            {
                float t = Mathf.Clamp01(elapsed / duration);
                float progress = curve != null ? Mathf.Clamp01(curve.Evaluate(t)) : t * t * (3 - 2 * t);
                iris.SetOpen(Mathf.Lerp(from, to, progress));
                yield return null;
                elapsed = Time.unscaledTime - startedAt;
            }
            iris.SetOpen(to);
        }

        void Finish()
        {
            IsRunning = false;
            Time.timeScale = previousTimeScale;
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (!IsRunning) return;
            IsRunning = false;
            Time.timeScale = previousTimeScale;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
