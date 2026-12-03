using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace BorderCollieRanch
{
    // uGUI's InputField reads IME state through BaseInput.
    internal sealed class RanchImeInput : BaseInput
    {
        Keyboard keyboard;
        string composition = "";
        Vector2 cursor;

        public override string compositionString => composition;

        public override IMECompositionMode imeCompositionMode
        {
            get => keyboard == null ? IMECompositionMode.Auto : IMECompositionMode.On;
            set
            {
                ReleaseKeyboard();
                if (value != IMECompositionMode.On || Keyboard.current == null)
                    return;
                keyboard = Keyboard.current;
                keyboard.onIMECompositionChange += SetComposition;
                keyboard.SetIMEEnabled(true);
            }
        }

        public override Vector2 compositionCursorPos
        {
            get => cursor;
            set
            {
                cursor = value;
                keyboard?.SetIMECursorPosition(value);
            }
        }

        void SetComposition(IMECompositionString value) => composition = value.ToString();

        void ReleaseKeyboard()
        {
            composition = "";
            if (keyboard == null)
                return;
            keyboard.onIMECompositionChange -= SetComposition;
            keyboard.SetIMEEnabled(false);
            keyboard = null;
        }

        protected override void OnDisable()
        {
            ReleaseKeyboard();
            base.OnDisable();
        }
    }
}
