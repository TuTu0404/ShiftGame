using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SunShift
{
    [DefaultExecutionOrder(-600)]
    public sealed class SunShiftPhoneGamepadNavigation : MonoBehaviour
    {
        SunShiftPhoneUI phone;
        SunShiftPhoneApps apps;
        EventSystem ownedEvents;
        bool previousNavigation;
        float nextMove;
        Vector2 lastDirection;
        Selectable highlighted;
        Outline highlight;

        void Awake()
        {
            phone = GetComponent<SunShiftPhoneUI>();
            apps = GetComponent<SunShiftPhoneApps>();
        }

        void Update()
        {
            if (SunShiftSceneTransition.IsRunning || SunShiftPauseMenu.IsPaused || SunShiftKeySettingsUI.IsOpen || SunShiftCaughtUI.IsCaught)
            {
                ReleaseFocus();
                return;
            }
            bool toggling = SunShiftControls.Down(SunShiftAction.Phone) || Input.GetKeyDown(KeyCode.Home);
            bool enlarged = toggling ? !phone.IsEnlarged : phone.IsEnlarged;
            bool focus = SunShiftControls.GamepadActive && enlarged;
            SunShiftControls.PhoneGamepadFocus = focus;
            if (!focus)
            {
                ReleaseFocus();
                var inactiveEvents = EventSystem.current;
                if (SunShiftControls.GamepadActive && !enlarged && inactiveEvents != null &&
                    inactiveEvents.currentSelectedGameObject != null &&
                    inactiveEvents.currentSelectedGameObject.transform.IsChildOf(phone.device))
                    inactiveEvents.SetSelectedGameObject(null);
                return;
            }
            var events = EventSystem.current;
            if (events == null) return;
            if (ownedEvents != events)
            {
                ReleaseFocus();
                ownedEvents = events;
                previousNavigation = events.sendNavigationEvents;
            }
            SunShiftControls.PhoneGamepadFocus = true;
            events.sendNavigationEvents = false;
            Transform area = apps != null && apps.NavigationArea != null ? apps.NavigationArea : phone.device;
            var current = events.currentSelectedGameObject != null
                ? events.currentSelectedGameObject.GetComponent<Selectable>() : null;
            if (current == null || !current.IsActive() || !current.IsInteractable() || !current.transform.IsChildOf(area))
            {
                current = null;
                foreach (var candidate in area.GetComponentsInChildren<Selectable>())
                    if (candidate.IsActive() && candidate.IsInteractable()) { current = candidate; break; }
                if (current != null) events.SetSelectedGameObject(current.gameObject);
            }
            if (current == null) return;
            Vector2 direction = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            var dpad = new Vector2(Input.GetAxisRaw("GamepadDpadHorizontal"), Input.GetAxisRaw("GamepadDpadVertical"));
            if (dpad.sqrMagnitude > .25f) direction = dpad;
            if (direction.sqrMagnitude > .25f)
            {
                direction = Mathf.Abs(direction.x) > Mathf.Abs(direction.y)
                    ? new Vector2(Mathf.Sign(direction.x), 0) : new Vector2(0, Mathf.Sign(direction.y));
                if (direction != lastDirection || Time.unscaledTime >= nextMove)
                {
                    var move = new AxisEventData(events) { moveVector = direction,
                        moveDir = direction.x > 0 ? MoveDirection.Right : direction.x < 0 ? MoveDirection.Left :
                            direction.y > 0 ? MoveDirection.Up : MoveDirection.Down };
                    ExecuteEvents.Execute(current.gameObject, move, ExecuteEvents.moveHandler);
                    nextMove = Time.unscaledTime + (direction != lastDirection ? .35f : .13f);
                    lastDirection = direction;
                }
            }
            else lastDirection = Vector2.zero;
            if (!SunShiftControls.Suppressed && Input.GetKeyDown(KeyCode.JoystickButton0))
            {
                var selected = events.currentSelectedGameObject;
                if (selected != null) ExecuteEvents.Execute(selected, new BaseEventData(events), ExecuteEvents.submitHandler);
            }
            var active = events.currentSelectedGameObject != null
                ? events.currentSelectedGameObject.GetComponent<Selectable>() : null;
            if (active != highlighted)
            {
                if (highlight != null) Destroy(highlight);
                highlighted = active;
                if (active != null && active.targetGraphic != null)
                {
                    highlight = active.targetGraphic.gameObject.AddComponent<Outline>();
                    highlight.effectColor = new Color(.2f, .9f, 1);
                    highlight.effectDistance = new Vector2(3, 3);
                    highlight.useGraphicAlpha = false;
                }
            }
        }

        void ReleaseFocus()
        {
            SunShiftControls.PhoneGamepadFocus = false;
            if (ownedEvents != null) ownedEvents.sendNavigationEvents = previousNavigation;
            ownedEvents = null;
            if (highlight != null) Destroy(highlight);
            highlight = null;
            highlighted = null;
            lastDirection = Vector2.zero;
        }

        void OnDisable() { ReleaseFocus(); }
    }
}
