using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections.Generic;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Honk
{
    /// <summary>
    /// 터치 스와이프와 키보드를 게임 입력 이벤트로 바꾼다.
    /// 새 Input System이 켜져 있으면 그것을, 아니면 기존 Input Manager를 쓴다.
    /// </summary>
    public class SwipeInput : MonoBehaviour
    {
        [Tooltip("스와이프로 인정하는 최소 거리(화면 높이 대비 비율)")]
        public float swipeThreshold = 0.035f;

        public event Action<int> OnHorizontal;
        public event Action OnJump;
        public event Action<int> OnSelectSlot;

        GameManager game;
        public void Bind(GameManager owner) => game = owner;

        readonly List<RaycastResult> hits = new List<RaycastResult>();
        bool OverButton(Vector2 position)
        {
            var events = EventSystem.current;
            if (!events) return false;
            events.RaycastAll(new PointerEventData(events) { position = position }, hits);
            foreach (var hit in hits)
                if (hit.gameObject.GetComponentInParent<Button>()) return true;
            return false;
        }

        Vector2 startPos;
        bool tracking;
        bool consumed;

        void Update()
        {
            if (!game) return;
#if ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            bool any = keyboard != null && keyboard.anyKey.wasPressedThisFrame;
            bool escape = keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
#else
            bool any = Input.anyKeyDown && !Input.GetMouseButtonDown(0);
            bool escape = Input.GetKeyDown(KeyCode.Escape);
#endif
            if (game.State == GameState.Ready)
            {
                tracking = false;
                if (escape) game.ToggleTitleSettings();
                else if (any && !game.TitleSettingsOpen) game.BeginIntro();
                return;
            }
            if (escape) game.ToggleMenu();
            if (!game.IsPlaying || escape)
            {
                tracking = false;
                return;
            }
            ReadKeyboard();
            ReadPointer();
        }

        void ReadKeyboard()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) OnHorizontal?.Invoke(-1);
            if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) OnHorizontal?.Invoke(1);
            if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) OnJump?.Invoke();
            if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) OnSelectSlot?.Invoke(0);
            if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) OnSelectSlot?.Invoke(1);
            if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) OnSelectSlot?.Invoke(2);
#else
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) OnHorizontal?.Invoke(-1);
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) OnHorizontal?.Invoke(1);
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.Space)) OnJump?.Invoke();
            if (Input.GetKeyDown(KeyCode.Alpha1)) OnSelectSlot?.Invoke(0);
            if (Input.GetKeyDown(KeyCode.Alpha2)) OnSelectSlot?.Invoke(1);
            if (Input.GetKeyDown(KeyCode.Alpha3)) OnSelectSlot?.Invoke(2);
#endif
        }

        void ReadPointer()
        {
            if (!TryGetPointer(out bool pressedThisFrame, out bool isPressed, out Vector2 pos))
            {
                tracking = false;
                return;
            }

            if (pressedThisFrame)
            {
                startPos = pos;
                tracking = !OverButton(pos);
                consumed = false;
                if (isPressed) return;
            }

            if (!tracking || consumed) return;
            Vector2 delta = pos - startPos;
            float threshold = Mathf.Max(30f, Screen.height * swipeThreshold);
            if (delta.sqrMagnitude >= threshold * threshold)
            {
                consumed = true;
                if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                    OnHorizontal?.Invoke(delta.x > 0f ? 1 : -1);
                else if (delta.y > 0f)
                    OnJump?.Invoke();
            }
            else if (!isPressed)
            {
                // Wait for release so the beginning of an upward swipe cannot change lanes.
                tracking = false;
                OnHorizontal?.Invoke(startPos.x < Screen.width * 0.5f ? -1 : 1);
            }
        }

        static bool TryGetPointer(out bool pressedThisFrame, out bool isPressed, out Vector2 pos)
        {
#if ENABLE_INPUT_SYSTEM
            var pointer = Pointer.current;
            if (pointer == null)
            {
                pressedThisFrame = false;
                isPressed = false;
                pos = default;
                return false;
            }
            pressedThisFrame = pointer.press.wasPressedThisFrame;
            isPressed = pointer.press.isPressed;
            pos = pointer.position.ReadValue();
            return true;
#else
            pressedThisFrame = Input.GetMouseButtonDown(0);
            isPressed = Input.GetMouseButton(0);
            pos = Input.mousePosition;
            return true;
#endif
        }
    }
}
