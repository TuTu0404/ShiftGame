using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SunShift
{
    public sealed partial class SunShiftPhoneApps
    {
        const float ArtWidth = 480f, ArtHeight = 930f;
        const string ArtDirectory = "SunShift/PhoneArt/";
        static readonly Color32 TicketInk = new Color32(88, 58, 40, 255);
        static readonly Color32 TicketOlive = new Color32(82, 99, 73, 255);
        static readonly Color32 TicketMuted = new Color32(121, 95, 72, 255);
        static readonly Color32 TicketCream = new Color32(255, 244, 220, 255);
        static readonly string[] Compass = { "北", "东北", "东", "东南", "南", "西南", "西", "西北" };
        [SerializeField, HideInInspector] bool authoredTicketHome;
        [SerializeField, HideInInspector] RectTransform ticketBoard, launcherOverlay, sizeHint;
        [SerializeField, HideInInspector] TMP_Text sizeKey, sizeAction, launcherHint;
        [SerializeField, HideInInspector] Button deliveryNotice;
        [SerializeField, HideInInspector] RawImage ticketBackground;
        [SerializeField, HideInInspector] TMP_Text orderSummary, orderReward, orderDetail, shiftCaption;
        public bool HasAuthoredTicketHome => authoredTicketHome && ticketBoard != null;
        readonly List<Graphic> hiddenChrome = new List<Graphic>();
        Texture2D homeArt, shellArt;
        TMP_Text mapTargetLabel;
        DeliveryTask summaryTask;
        int summaryStage = -1, shiftPeriod = -1;
        readonly bool?[] displayedLock = new bool?[11];
        string DeliveryState => ActiveDelivery == null ? "待派单" : deliveryStage == 0 ? "待接单" : deliveryStage == 1 ? "待取餐" : "配送中";

        void InstallTicketSkin()
        {
            if (!Application.isPlaying || phone.device == null) return;
            LoadTicketArtwork();
            if (ticketBoard == null) CreateTicketHome();
            ticketBoard.gameObject.SetActive(true);
            ticketBackground.texture = homeArt;
            deliveryNotice.onClick.RemoveListener(OpenTicketOrder);
            deliveryNotice.onClick.AddListener(OpenTicketOrder);
            hintBinding = null;
            RefreshTicketSummary();
            phone.LayoutTicketSkin = LayoutTicketPhone;
            phone.ApplyLayout();
        }

        void OpenTicketOrder() => OpenApp((int)SunShiftPhoneApp.Food);

        void LoadTicketArtwork()
        {
            homeArt = HasAuthoredTicketHome && ticketBackground.texture is Texture2D authoredHome
                ? authoredHome : Resources.Load<Texture2D>(ArtDirectory + "Home");
            shellArt = Resources.Load<Texture2D>(ArtDirectory + "Shell");
        }

        void CreateTicketHome()
        {
            authoredTicketHome = false;
            summaryStage = shiftPeriod = -1;
            Array.Clear(displayedLock, 0, displayedLock.Length);
            ticketBoard = Rect(phone.device, "Courier Phone Skin", 0, 0, ArtWidth, ArtHeight);
            ticketBoard.SetAsFirstSibling();
            ticketBackground = ticketBoard.gameObject.AddComponent<RawImage>();
            ticketBackground.texture = homeArt;
            ticketBackground.raycastTarget = false;
            hintBinding = null;
            sizeHint = Rect(phone.transform, "手机缩放按键票签", 0, 0, 313, 43);
            sizeHint.anchorMin = sizeHint.anchorMax = Vector2.zero;
            var hintPaper = sizeHint.gameObject.AddComponent<RawImage>();
            hintPaper.texture = Resources.Load<Texture2D>(ArtDirectory + "SizeHint");
            hintPaper.raycastTarget = false;
            sizeKey = NewTicketLabel(sizeHint, "", 13, 7, 27, 27, 15, TicketInk, true, TextAnchor.MiddleCenter);
            NewTicketLabel(sizeHint, "HOME", 52, 6, 51, 27, 15, TicketInk, true, TextAnchor.MiddleCenter);
            sizeAction = NewTicketLabel(sizeHint, "放大手机", 135, 3, 162, 32, 17, TicketCream, true);
            NewTicketLabel(ticketBoard, "SUNSHIFT", 182, 67, 116, 28, 13, TicketMuted, true, TextAnchor.MiddleCenter);
            launcherOverlay = Rect(ticketBoard, "Shift Ticket", 0, 0, ArtWidth, ArtHeight);
            shiftCaption = NewTicketLabel(launcherOverlay, "", 68, 201, 219, 32, 18, TicketMuted, true);
            NewTicketLabel(launcherOverlay, "今天，也是一只努力的鼠。", 68, 224, 237, 35, 18, TicketOlive, false);
            launcherHint = NewTicketLabel(launcherOverlay, "", 75, 812, 330, 42, 14, TicketMuted, true, TextAnchor.MiddleCenter);
            orderSummary = NewTicketLabel(launcherOverlay, "", 79, 698, 174, 41, 20, TicketInk, true);
            orderReward = NewTicketLabel(launcherOverlay, "", 272, 697, 125, 41, 22, TicketOlive, true, TextAnchor.MiddleRight);
            orderDetail = NewTicketLabel(launcherOverlay, "", 79, 738, 318, 41, 17, TicketMuted, false);
            deliveryNotice = AddTicketHit(launcherOverlay, "配送提醒", 50, 682, 380, 118, null);
            sizeKey.name = "快捷键";
            sizeAction.name = "按键操作";
            shiftCaption.name = "配送时段";
            orderSummary.name = "订单状态";
            orderReward.name = "订单报酬";
            orderDetail.name = "订单说明";
            launcherHint.name = "收起手机提示";
            HideNativeChrome();
            for (int i = 0; i < phone.tiles.Length; i++)
            {
                if (phone.tiles[i] == null) continue;
                if (i >= AppNames.Length)
                {
                    phone.tiles[i].gameObject.SetActive(false);
                    if (i < phone.labels.Length && phone.labels[i] != null) phone.labels[i].gameObject.SetActive(false);
                    continue;
                }
                var glyph = i < phone.glyphs.Length ? phone.glyphs[i] : null;
                if (glyph != null) glyph.enabled = false;
                var label = i < phone.labels.Length ? phone.labels[i] : null;
                if (label != null)
                {
                    label.font = font;
                    FormatTicketText(label, 15, TicketInk, true, TextAnchor.MiddleCenter);
                    label.text = AppNames[i];
                }
                var tile = phone.tiles[i];
                tile.color = Color.white;
                tile.raycastTarget = true;
                var button = tile.GetComponent<Button>();
                if (button != null) SetHitColors(button, Color.clear);
            }
            if (phone.launcherTime != null) FormatTicketText(phone.launcherTime, 70, TicketInk, true, TextAnchor.MiddleLeft);
            if (phone.statusTime != null) FormatTicketText(phone.statusTime, 14, TicketInk, true, TextAnchor.MiddleLeft);
            if (phone.statusBattery != null) FormatTicketText(phone.statusBattery, 14, TicketInk, true, TextAnchor.MiddleRight);
        }

#if UNITY_EDITOR
        public void BakeTicketHome()
        {
            if (Application.isPlaying || HasAuthoredTicketHome) return;
            phone = GetComponent<SunShiftPhoneUI>();
            if (phone == null || phone.device == null) return;
            const string undoName = "保存手机桌面";
            UnityEditor.Undo.RegisterFullObjectHierarchyUndo(phone.gameObject, undoName);
            phone.ApplyLayout();
            phone.useScriptLayout = false;
            font = SunShiftPhoneTypography.Font;
            LoadTicketArtwork();
            CreateTicketHome();
            UnityEditor.Undo.RegisterCreatedObjectUndo(ticketBoard.gameObject, undoName);
            UnityEditor.Undo.RegisterCreatedObjectUndo(sizeHint.gameObject, undoName);
            FitTicketBoard(ticketBoard);
            PositionTicketWidgets(true);
            PositionSizeHint();
            RefreshTicketSummary();
            RefreshLocks();
            authoredTicketHome = true;
            // Selectable fades are transient. Make the current state visible immediately in the editor.
            for (int i = 0; i < Mathf.Min(phone.tiles.Length, AppNames.Length); i++)
                if (phone.tiles[i] != null && phone.tiles[i].TryGetComponent<Button>(out var button))
                    phone.tiles[i].CrossFadeColor(button.colors.normalColor, 0, true, true);
            LayoutTicketPhone();
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
        }

        public void SetTicketHomePreview(bool visible)
        {
            if (Application.isPlaying || !HasAuthoredTicketHome) return;
            ticketBoard.gameObject.SetActive(visible);
            sizeHint.gameObject.SetActive(visible && sizeHint.localScale.x > 0);
        }

        public void RefreshTicketHomePreview()
        {
            if (Application.isPlaying || !HasAuthoredTicketHome) return;
            phone = GetComponent<SunShiftPhoneUI>();
            summaryStage = -1;
            RefreshTicketSummary();
            RefreshLocks();
            RefreshSizeHintBinding();
        }
#endif

        void RemoveTicketSkin()
        {
            phone.LayoutTicketSkin = null;
            if (ticketBoard == null) return;
            if (deliveryNotice != null) deliveryNotice.onClick.RemoveListener(OpenTicketOrder);
            summaryStage = shiftPeriod = -1;
            Array.Clear(displayedLock, 0, displayedLock.Length);
            if (HasAuthoredTicketHome) return;
            ticketBoard.gameObject.SetActive(false);
            Destroy(ticketBoard.gameObject);
            if (sizeHint != null)
            {
                sizeHint.gameObject.SetActive(false);
                Destroy(sizeHint.gameObject);
            }
            ticketBoard = null;
            ticketBackground = null;
            foreach (var graphic in hiddenChrome)
                if (graphic != null) graphic.enabled = true;
            hiddenChrome.Clear();
            phone.ApplyLayout();
        }

        void HideNativeChrome()
        {
            foreach (var graphic in new Graphic[] { phone.body, phone.screen, phone.notch, phone.homeBar, phone.dock, phone.readout })
                HideChromeGraphic(graphic);
            foreach (var dot in phone.dots) HideChromeGraphic(dot);
            // These two labels predate the app controller and are still present in the authored city.
            foreach (var name in new[] { "Launcher Caption", "Launcher Hint" })
            {
                var child = phone.device.Find(name);
                if (child != null) HideChromeGraphic(child.GetComponent<Graphic>());
            }
        }

        void HideChromeGraphic(Graphic graphic)
        {
            if (graphic == null || !graphic.enabled) return;
            graphic.enabled = false;
            hiddenChrome.Add(graphic);
        }

        void ApplyTicketLock(int index, bool unlocked)
        {
            if (index >= displayedLock.Length || displayedLock[index] == unlocked) return;
            displayedLock[index] = unlocked;
            Image tile = phone.tiles[index];
            if (tile == null) return;
            var button = tile.GetComponent<Button>();
            if (button != null) SetHitColors(button, unlocked ? Color.clear : new Color(1f, .96f, .86f, .48f));
            var glyph = tile.GetComponentInChildren<SunShiftPhoneIcon>(true);
            if (glyph != null)
            {
                glyph.enabled = !unlocked;
                glyph.color = TicketInk;
                glyph.SetLocked(!unlocked);
                if (!HasAuthoredTicketHome)
                {
                    glyph.rectTransform.anchorMin = new Vector2(.68f, .62f);
                    glyph.rectTransform.anchorMax = Vector2.one * .99f;
                    glyph.rectTransform.offsetMin = glyph.rectTransform.offsetMax = Vector2.zero;
                }
            }
        }

        void RefreshTicketSummary()
        {
            if (ticketBoard == null) return;
            int hour = phone.GameTime.Hours;
            int period = hour < 6 || hour >= 21 ? 3 : hour < 11 ? 0 : hour < 15 ? 1 : 2;
            if (period != shiftPeriod)
            {
                shiftPeriod = period;
                shiftCaption.text = period == 0 ? "晨间配送时段" : period == 1 ? "午间配送时段" : period == 2 ? "午后配送时段" : "夜间配送时段";
            }
            var task = (WaitingForMapUnlock || !IntroductionOrderReady) && deliveryStage == 0 ? null : ActiveDelivery;
            if (task == summaryTask && deliveryStage == summaryStage) return;
            summaryStage = deliveryStage;
            summaryTask = task;
            orderSummary.text = task == null ? "暂无订单" : HasAvailableOrder ? "有新订单" : DeliveryState;
            orderReward.text = task == null ? "" : $"+ ¥{task.reward}";
            orderDetail.text = task == null ? "暂时没有配送任务。" : deliveryStage == 0 ? $"{task.title}正在等一份热乎外卖。" :
                deliveryStage == 1 ? $"前往取餐 · {task.title}" : $"正在送达 · {task.title}";
        }

        void FitTicketBoard(RectTransform board)
        {
            var size = phone.device.rect.size;
            board.anchorMin = board.anchorMax = board.pivot = new Vector2(0, 1);
            board.anchoredPosition = Vector2.zero;
            board.sizeDelta = new Vector2(ArtWidth, ArtHeight);
            board.localScale = new Vector3(size.x / ArtWidth, size.y / ArtHeight, 1);
        }

        void LayoutTicketPhone()
        {
            if (!HasAuthoredTicketHome)
            {
                FitTicketBoard(ticketBoard);
                PositionTicketWidgets(false);
                PositionSizeHint();
            }
            LayoutSizeHint();
            bool home = phone.LauncherVisible;
            launcherOverlay.gameObject.SetActive(home);
            launcherHint.gameObject.SetActive(phone.IsEnlarged);
        }

        void PositionTicketWidgets(bool bake)
        {
            LayoutWidget(phone.statusTime, 55, 66, 85, 29, phone.showStatusBar, bake ? ticketBoard : null);
            LayoutWidget(phone.statusBattery, 340, 66, 85, 29, phone.showStatusBar, bake ? ticketBoard : null);
            bool home = phone.LauncherVisible;
            LayoutWidget(phone.launcherTime, 68, 107, 213, 97, home, bake ? launcherOverlay : null);
            for (int i = 0; i < Mathf.Min(AppNames.Length, phone.tiles.Length); i++)
            {
                int x = 55 + i % 4 * 96, y = 310 + i / 4 * 112;
                var tile = phone.tiles[i];
                if (tile == null) continue;
                LayoutWidget(tile, x, y, 80, 92, home, bake ? launcherOverlay : null);
                if (i < phone.labels.Length)
                    LayoutWidget(phone.labels[i], bake ? -5 : x - 5, bake ? 70 : y + 70, 90, 29,
                        home && phone.showLabels, bake ? tile.rectTransform : null);
            }
        }

        KeyCode? hintBinding;

        void PositionSizeHint()
        {
            var host = (RectTransform)sizeHint.parent;
            Vector2 corner = host.InverseTransformPoint(phone.device.TransformPoint(phone.device.rect.min));
            Vector2 margin = corner - host.rect.min;
            float scale = Mathf.Clamp01(Mathf.Min(phone.device.rect.width / 320f, (margin.y - 4f) / 51f));
            sizeHint.localScale = Vector3.one * scale;
            sizeHint.anchoredPosition = margin + new Vector2(2, -6) * scale;
        }

        void LayoutSizeHint()
        {
            bool visible = sizeHint.localScale.x > 0 && !phone.IsEnlarged && !SunShiftSceneTransition.IsRunning && !SunShiftPauseMenu.IsPaused &&
                !SunShiftCaughtUI.IsCaught && !SunShiftKeySettingsUI.IsOpen;
            if (sizeHint.gameObject.activeSelf != visible) sizeHint.gameObject.SetActive(visible);
            RefreshSizeHintBinding();
        }

        void RefreshSizeHintBinding()
        {
            var binding = SunShiftControls.Binding(SunShiftAction.Phone, Application.isPlaying && SunShiftControls.GamepadActive);
            if (binding == hintBinding) return;
            hintBinding = binding;
            string key = SunShiftControls.KeyLabel(binding);
            bool longKey = key.Length > 3;
            sizeKey.text = binding == KeyCode.None ? "—" : longKey ? "键" : key;
            sizeAction.text = longKey && binding != KeyCode.None ? key + "  放大手机" : "放大手机";
            launcherHint.text = binding == KeyCode.None || binding == KeyCode.Home ? "HOME  收起手机" : key + " / HOME  收起手机";
        }

        void LayoutWidget(Graphic graphic, float x, float y, float w, float h, bool visible, RectTransform authoredParent)
        {
            if (graphic == null) return;
            if (graphic.gameObject.activeSelf != visible) graphic.gameObject.SetActive(visible);
            var rect = graphic.rectTransform;
#if UNITY_EDITOR
            if (authoredParent != null)
                UnityEditor.Undo.SetTransformParent(rect, authoredParent, "保存手机桌面");
#endif
            Vector3 scale = authoredParent == null ? ticketBoard.localScale : Vector3.one;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x * scale.x, -y * scale.y);
            rect.sizeDelta = new Vector2(w, h);
            rect.localScale = scale;
        }

        Color TicketTextColor(Color color)
        {
            if (lightMode) return color;
            if (color == (Color)TicketOlive) return new Color32(212, 222, 178, 255);
            return color == (Color)TicketMuted ? new Color32(235, 210, 178, 255) : TicketCream;
        }

        TMP_Text NewTicketLabel(Transform parent, string value, float x, float y, float w, float h, int size,
            Color color, bool bold, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var label = Rect(parent, value.Length == 0 ? "实时信息" : value, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            FormatTicketText(label, size, color, bold, align);
            label.text = value;
            return label;
        }

        static void FormatTicketText(TMP_Text label, int size, Color color, bool bold, TextAnchor align)
        {
            label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            label.color = color;
            label.alignment = SunShiftPhoneTypography.Alignment(align);
            label.fontSize = size;
            label.fontSizeMin = size * .76f;
            label.fontSizeMax = size;
            label.enableAutoSizing = true;
            label.enableWordWrapping = false;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.raycastTarget = false;
        }

        Button AddTicketHit(Transform parent, string name, float x, float y, float w, float h, Action click)
        {
            var rect = Rect(parent, name, x, y, w, h);
            var image = rect.gameObject.AddComponent<Image>();
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            SetHitColors(button, Color.clear);
            if (click != null) button.onClick.AddListener(() => click());
            return button;
        }

        static void SetHitColors(Button button, Color normal)
        {
            var colors = button.colors;
            colors.normalColor = normal;
            colors.highlightedColor = new Color(1f, .84f, .41f, .23f);
            colors.selectedColor = new Color(1f, .84f, .41f, .23f);
            colors.pressedColor = new Color(.39f, .24f, .14f, .28f);
            colors.disabledColor = new Color(.66f, .56f, .46f, .24f);
            button.colors = colors;
        }
    }
}
