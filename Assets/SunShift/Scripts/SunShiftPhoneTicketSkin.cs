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
        RectTransform ticketBoard, launcherOverlay, sizeHint;
        TMP_Text sizeKey, sizeAction, launcherHint;
        readonly List<Graphic> hiddenChrome = new List<Graphic>();
        RawImage ticketBackground;
        Texture2D homeArt, shellArt, orderArt, mapArt, storeArt;
        TMP_Text orderSummary, orderReward, orderDetail, shiftCaption, mapTargetLabel;
        bool ticketPage;
        DeliveryTask summaryTask;
        int summaryStage = -1, shiftPeriod = -1;
        readonly bool?[] displayedLock = new bool?[11];
        string DeliveryState => ActiveDelivery == null ? "待派单" : deliveryStage == 0 ? "待接单" : deliveryStage == 1 ? "待取餐" : "配送中";

        void InstallTicketSkin()
        {
            if (!Application.isPlaying || phone.device == null || ticketBoard != null) return;
            homeArt = Resources.Load<Texture2D>(ArtDirectory + "Home");
            shellArt = Resources.Load<Texture2D>(ArtDirectory + "Shell");
            orderArt = Resources.Load<Texture2D>(ArtDirectory + "Order");
            mapArt = Resources.Load<Texture2D>(ArtDirectory + "Map");
            storeArt = Resources.Load<Texture2D>(ArtDirectory + "Store");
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
            AddTicketHit(launcherOverlay, "配送提醒", 50, 682, 380, 118, () => OpenApp((int)SunShiftPhoneApp.Food));
            RefreshTicketSummary();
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
            phone.LayoutTicketSkin = LayoutTicketPhone;
            phone.ApplyLayout();
        }

        void RemoveTicketSkin()
        {
            phone.LayoutTicketSkin = null;
            if (ticketBoard == null) return;
            ticketBoard.gameObject.SetActive(false);
            Destroy(ticketBoard.gameObject);
            if (sizeHint != null)
            {
                sizeHint.gameObject.SetActive(false);
                Destroy(sizeHint.gameObject);
            }
            ticketBoard = null;
            ticketBackground = null;
            summaryStage = shiftPeriod = -1;
            Array.Clear(displayedLock, 0, displayedLock.Length);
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
                glyph.rectTransform.anchorMin = new Vector2(.68f, .62f);
                glyph.rectTransform.anchorMax = Vector2.one * .99f;
                glyph.rectTransform.offsetMin = glyph.rectTransform.offsetMax = Vector2.zero;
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
            var task = WaitingForMapUnlock && deliveryStage == 0 ? null : ActiveDelivery;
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
            FitTicketBoard(ticketBoard);
            LayoutSizeHint();
            bool home = phone.LauncherVisible;
            launcherOverlay.gameObject.SetActive(home);
            LayoutWidget(phone.statusTime, 55, 66, 85, 29, phone.showStatusBar);
            LayoutWidget(phone.statusBattery, 340, 66, 85, 29, phone.showStatusBar);
            LayoutWidget(phone.launcherTime, 68, 107, 213, 97, home);
            launcherHint.gameObject.SetActive(phone.IsEnlarged);
            for (int i = 0; i < Mathf.Min(AppNames.Length, phone.tiles.Length); i++)
            {
                int x = 55 + i % 4 * 96, y = 310 + i / 4 * 112;
                LayoutWidget(phone.tiles[i], x, y, 80, 92, home);
                if (i < phone.labels.Length) LayoutWidget(phone.labels[i], x - 5, y + 70, 90, 29, home && phone.showLabels);
            }
        }

        KeyCode? hintBinding;

        void LayoutSizeHint()
        {
            var host = (RectTransform)sizeHint.parent;
            Vector2 corner = host.InverseTransformPoint(phone.device.TransformPoint(phone.device.rect.min));
            Vector2 margin = corner - host.rect.min;
            float scale = Mathf.Clamp01(Mathf.Min(phone.device.rect.width / 320f, (margin.y - 4f) / 51f));
            sizeHint.localScale = Vector3.one * scale;
            sizeHint.anchoredPosition = margin + new Vector2(2, -6) * scale;
            bool visible = scale > 0 && !phone.IsEnlarged && !SunShiftSceneTransition.IsRunning && !SunShiftPauseMenu.IsPaused &&
                !SunShiftCaughtUI.IsCaught && !SunShiftKeySettingsUI.IsOpen;
            if (sizeHint.gameObject.activeSelf != visible) sizeHint.gameObject.SetActive(visible);

            var binding = SunShiftControls.Binding(SunShiftAction.Phone, SunShiftControls.GamepadActive);
            if (binding == hintBinding) return;
            hintBinding = binding;
            string key = SunShiftControls.KeyLabel(binding);
            bool longKey = key.Length > 3;
            sizeKey.text = binding == KeyCode.None ? "—" : longKey ? "键" : key;
            sizeAction.text = longKey && binding != KeyCode.None ? key + "  放大手机" : "放大手机";
            launcherHint.text = binding == KeyCode.None || binding == KeyCode.Home ? "HOME  收起手机" : key + " / HOME  收起手机";
        }

        void LayoutWidget(Graphic graphic, float x, float y, float w, float h, bool visible)
        {
            if (graphic == null) return;
            if (graphic.gameObject.activeSelf != visible) graphic.gameObject.SetActive(visible);
            if (!visible) return;
            var rect = graphic.rectTransform;
            Vector3 scale = ticketBoard.localScale;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x * scale.x, -y * scale.y);
            rect.sizeDelta = new Vector2(w, h);
            rect.localScale = scale;
        }

        void BeginTicketPage(Texture texture, string title)
        {
            EnterPage();
            ticketPage = true;
            if (ticketBackground != null)
            {
                ticketBackground.texture = texture;
                ticketBackground.color = lightMode ? Color.white : new Color32(86, 78, 71, 255);
            }
            FitTicketBoard(page);
            var blocker = page.gameObject.AddComponent<Image>();
            blocker.color = Color.clear;
            blocker.raycastTarget = true;
            homeButton = AddTicketHit(page, "返回手机桌面", 54, 116, 253, 58, ReturnHome);
            TicketLabel("‹", 59, 113, 34, 53, 33, TicketCream, true, TextAnchor.MiddleCenter);
            TicketLabel(title, 110, 115, 265, 56, 29, TicketInk, true);
        }

        TMP_Text TicketLabel(string value, float x, float y, float w, float h, int size, Color color,
            bool bold = false, TextAnchor align = TextAnchor.MiddleLeft) =>
            NewTicketLabel(page, value, x, y, w, h, size, TicketTextColor(color), bold, align);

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

        Button TicketButton(string value, float x, float y, float w, float h, Action click, int size = 24, Color? color = null)
        {
            var button = AddTicketHit(page, value, x, y, w, h, click);
            TicketLabel(value, x, y - 1, w, h, size, color ?? TicketInk, true, TextAnchor.MiddleCenter);
            return button;
        }

        void StorePriceTag(float y, bool owned, bool affordable, Action purchase)
        {
            // The printed tag leans slightly up to the right. Its ink and paper both follow the actual wallet state.
            var tag = Rect(page, "购买状态价签", 306.5f, y + 1.5f, 96f, 33f);
            tag.localRotation = Quaternion.Euler(0, 0, 1.2f);
            Color edge = owned || affordable ? new Color32(105, 121, 84, 255) : new Color32(164, 139, 110, 255);
            var border = tag.gameObject.AddComponent<Image>();
            border.color = edge;
            border.raycastTarget = false;
            var paper = Rect(tag, "价签纸", 1.6f, 1.6f, 92.8f, 29.8f).gameObject.AddComponent<Image>();
            paper.color = owned ? edge : affordable ? new Color32(225, 230, 199, 255) : new Color32(227, 213, 190, 255);
            paper.raycastTarget = false;

            string label = owned ? "已解锁" : affordable ? "解锁" : "不足";
            var button = AddTicketHit(page, label, 304, y - 3, 101, 40, purchase);
            var colors = button.colors;
            colors.disabledColor = Color.clear;
            button.colors = colors;
            button.interactable = affordable && !owned;
            NewTicketLabel(page, label, 307, y - 2, 94, 38, 18,
                owned ? TicketCream : affordable ? TicketOlive : TicketMuted, true, TextAnchor.MiddleCenter);
        }

        Button AddTicketHit(Transform parent, string name, float x, float y, float w, float h, Action click)
        {
            var rect = Rect(parent, name, x, y, w, h);
            var image = rect.gameObject.AddComponent<Image>();
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            SetHitColors(button, Color.clear);
            button.onClick.AddListener(() => click());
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
