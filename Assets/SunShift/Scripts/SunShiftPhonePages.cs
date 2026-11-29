using System;
using UnityEngine;

namespace SunShift
{
    public sealed partial class SunShiftPhoneApps
    {
        SunShiftPhonePageView openTicketView;
        internal Transform NavigationArea => page;

        public static string TicketPageResource(SunShiftPhoneApp app)
        {
            switch (app)
            {
                case SunShiftPhoneApp.Food: return ArtDirectory + "OrderPage";
                case SunShiftPhoneApp.Browser: return ArtDirectory + "MapPage";
                case SunShiftPhoneApp.Store: return ArtDirectory + "StorePage";
                case SunShiftPhoneApp.Clock:
                case SunShiftPhoneApp.Settings:
                case SunShiftPhoneApp.Weather:
                case SunShiftPhoneApp.Chat:
                case SunShiftPhoneApp.Camera:
                case SunShiftPhoneApp.Photos:
                case SunShiftPhoneApp.Fitness:
                case SunShiftPhoneApp.Satellite:
                    return ArtDirectory + app + "Page";
                default: throw new ArgumentOutOfRangeException(nameof(app));
            }
        }

        public SunShiftPhonePageView FindTicketPage(SunShiftPhoneApp app)
        {
            var ui = phone != null ? phone : GetComponent<SunShiftPhoneUI>();
            if (ui.device == null) return null;
            foreach (Transform child in ui.device)
                if (child.TryGetComponent<SunShiftPhonePageView>(out var view) && view.app == app) return view;
            return null;
        }

        public bool HasAuthoredTicketPages
        {
            get
            {
                for (int i = 0; i < LauncherLabels.Length; i++)
                    if (FindTicketPage((SunShiftPhoneApp)i) == null) return false;
                return true;
            }
        }

        void HideTicketPages()
        {
            if (phone.device == null) return;
            foreach (Transform child in phone.device)
                if (child.TryGetComponent<SunShiftPhonePageView>(out _)) child.gameObject.SetActive(false);
        }

        SunShiftPhonePageView OpenTicketPage(SunShiftPhoneApp app)
        {
            var view = FindTicketPage(app);
            if (view == null)
            {
                // Older scenes reuse the same authored asset as the migrated Canvas instances.
                var prefab = Resources.Load<GameObject>(TicketPageResource(app));
                if (prefab == null) throw new InvalidOperationException("缺少手机页面预制体：" + app);
                view = Instantiate(prefab,phone.device,false).GetComponent<SunShiftPhonePageView>();
                FitNewTicketPage(view);
            }
            EnterPage(null, (RectTransform)view.transform);
            openTicketView = view;
            if (ticketBoard != null) ticketBoard.gameObject.SetActive(false);
            view.gameObject.SetActive(true);
            if (view.GetComponent<SunShiftPhoneAppLayout>() != null) return view;
            view.SetPaperTheme(lightMode,TicketTextColor);
            SyncPageStatus(view);
            homeButton = view.home;
            view.Bind(view.home,ReturnHome);
            return view;
        }

        SunShiftPhoneAppLayout OpenDesignedState(SunShiftPhoneApp app, string key, Action backAction = null)
        {
            var view = OpenTicketPage(app);
            var layout = view.GetComponent<SunShiftPhoneAppLayout>();
            layout.Show(key);
            if (app != SunShiftPhoneApp.Settings) layout.SetNightPaper(!lightMode);
            view.time = layout.Text("时间");
            view.battery = layout.Text("电量");
            homeButton = view.home = layout.Button("桌面");
            back = backAction ?? ReturnHome;
            layout.Bind("返回", () => back?.Invoke());
            layout.Bind("桌面", ReturnHome);
            SyncPageStatus(view);
            return layout;
        }

        void FitNewTicketPage(SunShiftPhonePageView view)
        {
            var rect = (RectTransform)view.transform;
            rect.localScale = new Vector3(phone.device.rect.width / rect.rect.width,
                phone.device.rect.height / rect.rect.height,1);
        }

        void SyncPageStatus(SunShiftPhonePageView view)
        {
            if (view.time == null || view.battery == null) return;
            if (phone.statusTime != null && view.time.text != phone.statusTime.text) view.time.text = phone.statusTime.text;
            if (phone.statusBattery != null && view.battery.text != phone.statusBattery.text) view.battery.text = phone.statusBattery.text;
            if (view.time.gameObject.activeSelf != phone.showStatusBar) view.time.gameObject.SetActive(phone.showStatusBar);
            if (view.battery.gameObject.activeSelf != phone.showStatusBar) view.battery.gameObject.SetActive(phone.showStatusBar);
        }

        void ShowStore()
        {
            var view = OpenTicketPage(SunShiftPhoneApp.Store);
            var s = view.store;
            s.balance.text = $"¥ {Balance}";
            s.earnings.text = $"累计收入 ¥{DeliveryEarnings}  ·  已完成 {CompletedOrders} 单";
            foreach (var product in s.products)
            {
                SetStoreProduct(product);
                view.Bind(product.buy,() => { if (PurchaseApp(product.app)) OpenApp((int)product.app); else ShowStore(); });
            }
        }

        void SetStoreProduct(SunShiftPhonePageView.ProductFields p)
        {
            int price = UnlockPrice(p.app);
            bool owned = IsAppUnlocked(p.app);
            bool affordable = Balance >= price;
            p.price.text = $"¥{price}";
            if (p.state != null) p.state.text = owned ? "已拥有" : affordable ? "可解锁" : "余额不足";
            p.tagBorder.color = owned || affordable ? new Color32(105,121,84,255) : new Color32(164,139,110,255);
            p.tagPaper.color = owned ? p.tagBorder.color : affordable ? new Color32(225,230,199,255) : new Color32(227,213,190,255);
            p.tagText.text = owned ? "已解锁" : affordable ? "解锁" : "不足";
            p.tagText.color = owned ? TicketCream : affordable ? TicketOlive : TicketMuted;
            p.buy.gameObject.name = p.tagText.text;
            p.buy.interactable = !owned && affordable;
        }

        void ShowDelivery()
        {
            var view = OpenTicketPage(SunShiftPhoneApp.Food);
            RefreshFoodHomeBadge();
            UpdateOrderFields(view.order);
            view.Bind(view.order.primary,ChoosePrimaryOrderAction);
            view.Bind(view.order.secondary,ChooseSecondaryOrderAction);
        }

        bool OrderWaitingForMap => WaitingForMapUnlock && !AllDeliveriesCompleted && deliveryStage == 0;
        void UpdateOrderFields(SunShiftPhonePageView.OrderFields o)
        {
            bool waiting = OrderWaitingForMap;
            var task = waiting || (!IntroductionOrderReady && deliveryStage == 0) ? null : ActiveDelivery;
            o.state.text = task == null ? "待派单" : DeliveryState;
            o.number.text = task == null ? "—" : $"订单 #{taskIndex + 1:00}";
            o.title.text = task == null ? "暂无订单" : task.title;
            o.description.text = task != null ? "沿着街区的阴影，把外卖送到目的地。" :
                waiting ? "在应用商城解锁地图后，将收到下一张订单。" : "有新订单时，这里会收到提醒。";
            o.reward.text = task == null ? "—" : $"¥ {task.reward}";
            o.pickup.text = PlaceName(task?.pickup,"取餐点 Box","跟随街区里的取餐标记");
            o.destination.text = PlaceName(task?.destination,"送达点 Box","跟随街区里的送达标记");
            o.primaryText.text = waiting ? "去商城解锁地图" : task == null ? "等待派单" :
                deliveryStage == 0 ? "接下这单" : deliveryStage == 1 ? "前往取餐" : "前往送达";
            o.secondaryText.text = waiting ? "返回手机桌面" : mapUnlocked ? "查看地图" : "去商城查看地图";
            o.primary.gameObject.name = o.primaryText.text;
            o.secondary.gameObject.name = o.secondaryText.text;
            o.primary.interactable = waiting || (deliveryStage == 0 ? HasAvailableOrder : task != null);
        }

        static string PlaceName(Transform marker, string defaultName, string defaultText)
            => marker == null ? "待派单" : marker.name == defaultName ? defaultText : marker.name;

        void ChoosePrimaryOrderAction()
        {
            if (OrderWaitingForMap) { OpenApp((int)SunShiftPhoneApp.Store); return; }
            if (deliveryStage == 0)
            {
                if (!HasAvailableOrder) return;
                deliveryStage = 1;
                SaveProgress();
                UpdateDeliveryMarkers();
                ShowDelivery();
                ShowNotification("已接单，请前往取餐点");
            }
            else if (mapUnlocked) OpenApp((int)SunShiftPhoneApp.Browser);
            else { ReturnHome(); phone.SetEnlarged(false); }
        }

        void ChooseSecondaryOrderAction()
        {
            if (OrderWaitingForMap) ReturnHome();
            else OpenApp((int)(mapUnlocked ? SunShiftPhoneApp.Browser : SunShiftPhoneApp.Store));
        }

        void ShowMap()
        {
            var view = OpenTicketPage(SunShiftPhoneApp.Browser);
            cityMap = view.map.map;
            mapTargetLabel = view.map.target;
            mapInfo = view.map.distance;
            cityMap.ReadCity();
            RefreshMap();
            view.Bind(view.map.order,() => OpenApp((int)SunShiftPhoneApp.Food));
        }

#if UNITY_EDITOR
        public SunShiftPhoneApp? TicketPagePreview
        {
            get
            {
                var ui = GetComponent<SunShiftPhoneUI>();
                if (ui.device != null)
                    foreach (var view in ui.device.GetComponentsInChildren<SunShiftPhonePageView>(true))
                        if (view.gameObject.activeSelf) return view.app;
                return null;
            }
        }

        public void SetTicketPagePreview(SunShiftPhoneApp? app) => SetTicketStatePreview(app, null);

        public void SetTicketStatePreview(SunShiftPhoneApp? app, string stateKey)
        {
            if (Application.isPlaying) return;
            phone = GetComponent<SunShiftPhoneUI>();
            HideTicketPages();
            var view = app.HasValue ? FindTicketPage(app.Value) : null;
            SetTicketHomePreview(view == null);
            if (view == null) return;
            view.gameObject.SetActive(true);
            if (view.TryGetComponent<SunShiftPhoneAppLayout>(out var layout))
            {
                if (layout.states == null || layout.states.Length == 0) return;
                var active = Array.Find(layout.states, state => state.root != null && state.root.gameObject.activeSelf);
                layout.Show(stateKey ?? active?.key ?? layout.states[0].key);
                view.time = layout.Text("时间");
                view.battery = layout.Text("电量");
                SyncPageStatus(view);
                return;
            }
            SyncPageStatus(view);
            if (view.app == SunShiftPhoneApp.Food) UpdateOrderFields(view.order);
            if (view.app == SunShiftPhoneApp.Store)
            {
                view.store.balance.text = $"¥ {Balance}";
                view.store.earnings.text = $"累计收入 ¥{DeliveryEarnings}  ·  已完成 {CompletedOrders} 单";
                foreach (var product in view.store.products) SetStoreProduct(product);
            }
            if (view.app == SunShiftPhoneApp.Browser)
            {
                view.RefreshEditorMap();
                view.map.target.text = "我的位置";
                view.map.distance.text = "接单后显示目标方向";
            }
        }
#endif
    }
}
