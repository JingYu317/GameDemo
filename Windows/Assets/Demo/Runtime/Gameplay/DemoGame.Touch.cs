using UnityEngine;
using UnityEngine.InputSystem;

namespace NightShift
{
    public sealed partial class DemoGame
    {
        private readonly ShiftTouch touch = new ShiftTouch();

        internal ShiftTouch TouchControls
        {
            get
            {
                touch.Read(screen, DrivingLoader, ModuleCaption!=null || Loadout != null && Loadout.CurrentModule != ModuleKind.Rivet, reflow != null, ForkliftSummonReady, ForkliftUltActive);
                return touch;
            }
        }

        internal ShiftPointer CombatPointer => TouchControls.Active ? touch.Pointer : ShiftPointer.Mouse();

        internal bool CommandPressed(ShiftControl action)
        {
            if (TouchControls.Active) return touch.Pressed((int)action);
            Keyboard keyboard = Keyboard.current;
            return keyboard != null && keyboard[settings.Bindings[action]].wasPressedThisFrame;
        }

        private bool CommandHeld(ShiftControl action)
        {
            if (TouchControls.Active) return touch.Held((int)action);
            Keyboard keyboard = Keyboard.current;
            return keyboard != null && keyboard[settings.Bindings[action]].isPressed;
        }

        private Vector3 ReadMovement()
        {
            if (!CanReadInput) return Vector3.zero;
            return TouchControls.Active ? CameraMovement(touch.Move) : MovementDirection(Keyboard.current);
        }

        private void ReleaseTouchInput()
        {
            if (!touch.Active) return;
            touch.Reset();
            loader?.CancelTouchGrip();
            CancelThrowAim();
            CancelCraneAim();
            dodgeQueuedUntil = meleeQueuedUntil = 0f;
        }

        private string TouchHint(string caption)
        {
            if (string.IsNullOrEmpty(caption)) return caption;
            return caption.Replace("按住左键", "按住右侧场地")
                .Replace("左键按住", "按住右侧场地")
                .Replace("移鼠标选落点，松开左键", "拖动选落点，松手甩出")
                .Replace("按住右键瞄准", "按住投掷键拖动")
                .Replace("左键", "点右侧场地")
                .Replace("{Pulse}", reflow == null ? "震甲锤" : "破甲楔")
                .Replace("{Reel}", reflow == null ? "回拉索" : "磁台键")
                .Replace("{Crane}", "落锤")
                .Replace("{Dash}", "冲刺")
                .Replace("{Salvage}", "拆卸")
                .Replace("{Interact}", "交互");
        }

        private void OnApplicationPause(bool paused)
        {
            if (!paused || !touch.Active) return;
            ReleaseTouchInput();
            if (Playing && hud != null) SetScreen("pause");
        }
    }
}
