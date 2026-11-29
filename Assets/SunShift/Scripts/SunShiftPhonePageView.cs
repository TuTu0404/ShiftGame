using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace SunShift
{
    // References stay bound when a designer moves, renames or restyles controls in the Canvas.
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class SunShiftPhonePageView : MonoBehaviour
    {
        public SunShiftPhoneApp app;
        public RawImage artwork;
        public TMP_Text time, battery;
        public Button home;

        [Serializable] public class OrderFields
        {
            public TMP_Text state, number, title, description, reward, pickup, destination;
            public TMP_Text primaryText, secondaryText;
            public Button primary, secondary;
        }
        [Serializable] public class MapFields
        {
            public SunShiftMapGraphic map;
            public TMP_Text target, distance;
            public Button order;
        }
        [Serializable] public class ProductFields
        {
            public SunShiftPhoneApp app;
            public TMP_Text state, price, tagText;
            public Image tagBorder, tagPaper;
            public Button buy;
        }
        [Serializable] public class StoreFields
        {
            public TMP_Text balance, earnings;
            public ProductFields[] products;
        }

        public OrderFields order;
        public MapFields map;
        public StoreFields store;
        readonly Dictionary<Button,UnityAction> listeners = new Dictionary<Button,UnityAction>();
        readonly Dictionary<TMP_Text,Color> paperColors = new Dictionary<TMP_Text,Color>();

#if UNITY_EDITOR
        void OnEnable()
        {
            if (!Application.isPlaying && app == SunShiftPhoneApp.Browser)
                UnityEditor.EditorApplication.delayCall += RefreshEditorMap;
        }

        void OnDisable() => UnityEditor.EditorApplication.delayCall -= RefreshEditorMap;

        // Map geometry is generated from the open city and is deliberately not saved in a prefab.
        public void RefreshEditorMap()
        {
            if (this == null || Application.isPlaying || !isActiveAndEnabled || map?.map == null) return;
            var apps = GetComponentInParent<SunShiftPhoneApps>();
            if (apps == null) return;
            var player = apps.deliveryPlayer;
            if (player == null)
                foreach (var root in gameObject.scene.GetRootGameObjects())
                {
                    var city = root.GetComponentInChildren<SunShiftPrototype>();
                    if (city != null) { player = city.actor; break; }
                }
            map.map.ReadCity();
            map.map.SetLocation(player,null);
        }
#endif

        public void Bind(Button button, UnityAction callback)
        {
            if (listeners.TryGetValue(button, out var previous)) button.onClick.RemoveListener(previous);
            listeners[button] = callback;
            button.onClick.AddListener(callback);
        }

        public void Unbind()
        {
            foreach (var pair in listeners)
                if (pair.Key != null) pair.Key.onClick.RemoveListener(pair.Value);
            listeners.Clear();
        }

        public void SetPaperTheme(bool light, Func<Color,Color> textColor)
        {
            if (paperColors.Count == 0)
                foreach (var text in GetComponentsInChildren<TMP_Text>(true)) paperColors.Add(text, text.color);
            artwork.color = light ? Color.white : new Color32(86,78,71,255);
            foreach (var pair in paperColors)
                if (pair.Key != null) pair.Key.color = light ? pair.Value : textColor(pair.Value);
        }
    }
}
