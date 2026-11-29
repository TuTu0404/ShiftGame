using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace SunShift
{
    [DisallowMultipleComponent]
    public sealed class SunShiftPhoneAppLayout : MonoBehaviour
    {
        [Serializable] public class State
        {
            public string key, label;
            public RectTransform root;
            public TMP_Text[] nightInk;
        }

        public State[] states;
        readonly Dictionary<string, List<GameObject>> elements = new Dictionary<string, List<GameObject>>();
        readonly Dictionary<Button, UnityAction> bindings = new Dictionary<Button, UnityAction>();
        readonly Dictionary<TMP_Text, Color> dayInk = new Dictionary<TMP_Text, Color>();
        State current;
        GameObject nightScreen;
        public RectTransform ActiveState => current?.root;

        public void Show(string key)
        {
            State state = Array.Find(states, s => s.key == key);
            if (state == null) throw new ArgumentException($"手机页面 {name} 缺少状态 {key}");
            foreach (var entry in bindings)
                if (entry.Key != null) entry.Key.onClick.RemoveListener(entry.Value);
            bindings.Clear();
            if (ActiveState == state.root && state.root.gameObject.activeSelf && elements.Count > 0) return;
            RestoreDayPaper();
            foreach (var item in states) item.root.gameObject.SetActive(item == state);
            current = state;
            elements.Clear();
            IndexChildren(ActiveState);
        }

        public void SetNightPaper(bool dark)
        {
            var screen = Element("夜间屏幕");
            if (!dark)
            {
                RestoreDayPaper();
                if (screen != null && screen.activeSelf) screen.SetActive(false);
                return;
            }
            if (screen == null || nightScreen == screen) return;
            nightScreen = screen;
            screen.SetActive(true);
            if (current.nightInk == null) return;
            foreach (var label in current.nightInk)
            {
                if (label == null || dayInk.ContainsKey(label)) continue;
                var original = label.color;
                dayInk.Add(label, original);
                Color ink = original.grayscale > .4f ? new Color32(235, 210, 178, 255) : new Color32(255, 244, 220, 255);
                ink.a = original.a;
                label.color = ink;
            }
        }

        void RestoreDayPaper()
        {
            if (nightScreen != null) nightScreen.SetActive(false);
            nightScreen = null;
            foreach (var entry in dayInk)
                if (entry.Key != null) entry.Key.color = entry.Value;
            dayInk.Clear();
        }

        void OnDisable() => RestoreDayPaper();

        void IndexChildren(Transform parent)
        {
            foreach (Transform child in parent)
            {
                if (!elements.TryGetValue(child.name, out var matches))
                    elements.Add(child.name, matches = new List<GameObject>());
                matches.Add(child.gameObject);
                IndexChildren(child);
            }
        }

        public GameObject Element(string elementName, int occurrence = 0) =>
            elements.TryGetValue(elementName, out var matches) && occurrence >= 0 && occurrence < matches.Count
                ? matches[occurrence] : null;

        public TMP_Text Text(string elementName) => Text(elementName, 0);
        public TMP_Text Text(string elementName, int occurrence) => Element(elementName, occurrence)?.GetComponent<TMP_Text>();
        public Button Button(string elementName) => Element(elementName)?.GetComponent<Button>();
        public RawImage Picture(string elementName) => Element(elementName)?.GetComponent<RawImage>();
        public void Title(string value)
        {
            var title = Text("页面标题");
            if (title != null) title.text = value;
        }

        public void Bind(string elementName, UnityAction action)
        {
            var button = Button(elementName);
            if (button == null) throw new MissingComponentException($"{name}/{ActiveState.name} 缺少按钮 {elementName}");
            if (bindings.TryGetValue(button, out var previous)) button.onClick.RemoveListener(previous);
            button.onClick.AddListener(action);
            bindings[button] = action;
        }
    }
}
