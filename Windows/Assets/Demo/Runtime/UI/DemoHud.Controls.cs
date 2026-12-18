using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NightShift
{
    public sealed partial class DemoHud
    {
        private struct Control
        {
            internal string Id, Command;
            internal Rect Bounds, Layout;
            internal SurfaceProjection Surface;
            internal float Value;
            internal bool IsFader;
        }

        private string focusedId;
        private string hoveredId;
        private string pressedId;
        private string easedId;
        private float easedAt;
        private bool pointerMode;
        private bool controllerNavigation;
        private Vector2 repeatDirection;
        private float nextRepeat;
        private float lastFaderAt;
        private int capturing = -1;
        private int captureFrame;
        private string captureStatus = "";
        private bool inspectingWithPointer;
        private float inspectionYaw;
        private float lastInspectionX;

        private string PreferredFocus()
        {
            switch (CurrentScreen)
            {
                case "workshop": return "start";
                case "contract": return "deploy";
                case "recovery": return "recovery-deploy";
                case "breaker": return "breaker-start";
                case "challenges": return "challenge-defend";
                case "chapters": return "chapter-" + state.ChapterPick;
                case "upgrade": return "choice-0";
                case "mod_draft": return "mod:pick:0";
                case "gate_choice": return "gate:safe";
                case "pause": return "resume";
                case "settings": return "master";
                case "controls": return "binding-0";
                case "result":
                case "defeat": return "outcome-primary";
                default: return null;
            }
        }

        private void Register(string id, Rect bounds, string command, bool enabled = true)
        {
            if (enabled) RegisterControl(id, command, bounds, false, 0);
        }

        private void RegisterFader(string id, Rect bounds, float value)
        {
            RegisterControl(id, id, bounds, true, value);
        }

        private void RegisterControl(string id, string command, Rect layout, bool fader, float value)
        {
            if (ReceiptOpen && draw.Opacity < .55f) return;
            SurfaceProjection surface = draw.Surface;
            controls.Add(new Control { Id = id, Command = command, Bounds = surface.Bounds(layout, view),
                Surface = surface, Layout = layout, IsFader = fader, Value = value });
        }

        private void ResetNavigation(string id)
        {
            focusedId = id;
            easedId = id;
            hoveredId = pressedId = null;
            pointerMode = false;
            easedAt = Time.unscaledTime;
            repeatDirection = Vector2.zero;
            controls.Clear();
        }

        private void EnsureFocus()
        {
            if (CurrentScreen == "hud" || controls.Count == 0 || Index(focusedId) >= 0) return;
            int preferred = Index(PreferredFocus());
            SetFocus(controls[preferred < 0 ? 0 : preferred].Id);
        }

        private int Index(string id)
        {
            if (id == null) return -1;
            for (int i = 0; i < controls.Count; i++)
                if (controls[i].Id == id) return i;
            return -1;
        }

        private int Hit(Vector2 p)
        {
            for (int i = controls.Count - 1; i >= 0; i--)
                if (controls[i].Layout.Contains(controls[i].Surface.LayoutPoint(p, view))) return i;
            return -1;
        }

        private void SetFocus(string id)
        {
            if (focusedId == id) return;
            focusedId = id;
            easedId = id;
            easedAt = Time.unscaledTime;
            if (CurrentScreen != "hud" && !pointerMode) MenuCue("dispatch_tick", .35f);
        }

        private float FocusAmount(string id)
        {
            bool lit = pointerMode ? hoveredId == id : focusedId == id;
            if (!lit) return 0f;
            if (pressedId == id) return .68f;
            return easedId == id ? Mathf.SmoothStep(.28f, 1f, Mathf.Clamp01((Time.unscaledTime - easedAt) / .14f)) : 1f;
        }

        private void Update()
        {
            if (draw == null || Time.frameCount == openedFrame) return;
            var keyboard = Keyboard.current;
            var pad = Gamepad.current;
            if(CurrentScreen=="workshop" && !cabinet && dispatch.Elapsed<3){
                var m=Mouse.current;
                if(keyboard?.anyKey.wasPressedThisFrame==true || pad?.buttonSouth.wasPressedThisFrame==true ||
                   (m!=null && (m.leftButton.wasPressedThisFrame || m.rightButton.wasPressedThisFrame || m.middleButton.wasPressedThisFrame)) ||
                   Touchscreen.current?.primaryTouch.press.wasPressedThisFrame==true) dispatch.FinishArrival();
                return;
            }
            if (capturing >= 0)
            {
                TickCapture(keyboard, pad);
                return;
            }

            if ((CurrentScreen == "workshop" && !cabinet || CurrentScreen == "contract" || CurrentScreen == "pause" && pendingPause == null) &&
                keyboard != null && keyboard.f6Key.wasPressedThisFrame)
            {
                CycleLook();
                return;
            }

            bool escape = keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
            bool controllerBack = pad != null && pad.buttonEast.wasPressedThisFrame;
            if (escape || controllerBack)
            {
                controllerNavigation = !escape;
                Back();
                return;
            }
            if (CurrentScreen == "hud")
            {
                if (state.Breakout != null && keyboard != null && keyboard.f6Key.wasPressedThisFrame)
                    ToggleBreakoutHud();
                TickPointer();
                return;
            }
            if (CurrentScreen == "upgrade" && keyboard != null)
            {
                if (keyboard.digit1Key.wasPressedThisFrame) { SelectChoice(0); return; }
                if (keyboard.digit2Key.wasPressedThisFrame) { SelectChoice(1); return; }
                if (keyboard.digit3Key.wasPressedThisFrame) { SelectChoice(2); return; }
            }

            if ((cabinet || CurrentScreen == "breaker") && keyboard != null && !inspectingWithPointer)
            {
                int turn = (keyboard.eKey.isPressed ? 1 : 0) - (keyboard.qKey.isPressed ? 1 : 0);
                if (turn != 0) TurnInspection(turn * 112f * Time.unscaledDeltaTime);
            }

            if (TickKeyboardNavigation(keyboard, pad)) return;
            TickPointer();
        }

        private void Back()
        {
            if (cabinet)
            {
                if (!BackFromWorkshopPage()) ToggleCabinet(false);
            }
            else if (pendingPause != null) ConfirmPause(null);
            else if (CurrentScreen == "hud") Send("pause");
            else if (CurrentScreen == "pause") Send("resume");
            else if ((CurrentScreen == "result" || CurrentScreen == "defeat") && state.Breakers != null) Send("breaker:board");
            else if ((CurrentScreen == "result" || CurrentScreen == "defeat") && state.Recovery != null) Send("recovery:setup");
            else if ((CurrentScreen == "result" || CurrentScreen == "defeat") && state.Defense != null) Send("challenge:open");
            else if (CurrentScreen == "settings" || CurrentScreen == "controls" ||
                CurrentScreen == "challenges" || CurrentScreen == "contract" || CurrentScreen == "recovery" || CurrentScreen == "breaker" || CurrentScreen == "chapters") Send("back");
        }

        private bool TickKeyboardNavigation(Keyboard keyboard, Gamepad pad)
        {
            if (controls.Count == 0) return false;

            int index = Index(focusedId);
            if (keyboard != null && keyboard.tabKey.wasPressedThisFrame)
            {
                pointerMode = false;
                controllerNavigation = false;
                int step = keyboard.shiftKey.isPressed ? -1 : 1;
                int next = (Mathf.Max(index, 0) + step + controls.Count) % controls.Count;
                SetFocus(controls[next].Id);
                return true;
            }
            bool confirmKey = keyboard != null && (keyboard.enterKey.wasPressedThisFrame ||
                keyboard.numpadEnterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame);
            bool controllerConfirm = pad != null && pad.buttonSouth.wasPressedThisFrame;
            if (confirmKey || controllerConfirm)
            {
                pointerMode = false;
                controllerNavigation = !confirmKey;
                if (index >= 0 && !controls[index].IsFader) Activate(controls[index].Command);
                return true;
            }

            Vector2 direction = Vector2.zero;
            if (keyboard != null)
            {
                if (keyboard.leftArrowKey.isPressed) direction = Vector2.left;
                else if (keyboard.rightArrowKey.isPressed) direction = Vector2.right;
                else if (keyboard.upArrowKey.isPressed) direction = Vector2.down;
                else if (keyboard.downArrowKey.isPressed) direction = Vector2.up;
            }
            bool fromController = direction == Vector2.zero && pad != null;
            if (fromController)
            {
                Vector2 stick = pad.dpad.ReadValue();
                if (stick.sqrMagnitude < .2f) stick = pad.leftStick.ReadValue();
                if (stick.sqrMagnitude > .42f)
                    direction = Mathf.Abs(stick.x) > Mathf.Abs(stick.y)
                        ? new Vector2(Mathf.Sign(stick.x), 0) : new Vector2(0, -Mathf.Sign(stick.y));
            }
            if (direction == Vector2.zero)
            {
                repeatDirection = Vector2.zero;
                return false;
            }

            float now = Time.unscaledTime;
            if (direction == repeatDirection && now < nextRepeat) return false;
            nextRepeat = now + (direction == repeatDirection ? .095f : .32f);
            repeatDirection = direction;
            pointerMode = false;
            controllerNavigation = fromController;
            if (index >= 0 && controls[index].IsFader && direction.x != 0)
            {
                Control fader = controls[index];
                SetFader(fader, fader.Value + direction.x * .05f);
            }
            else MoveFocus(index, direction);
            return true;
        }

        private void MoveFocus(int index, Vector2 direction)
        {
            if (index < 0) { SetFocus(controls[0].Id); return; }
            if (CurrentScreen == "contract")
            {
                bool entrance = focusedId == "safe" || focusedId == "risk";
                bool job = focusedId == "job-furnace" || focusedId == "job-recovery";
                if (entrance && direction.y < -.5f)
                {
                    SetFocus(state.FullContract ? "job-recovery" : "job-furnace");
                    return;
                }
                if (job && direction.y > .5f)
                {
                    SetFocus(state.SelectedRoute == "risk" ? "risk" : "safe");
                    return;
                }
            }
            float best = float.MaxValue;
            int target = -1;
            for (int i = 0; i < controls.Count; i++)
            {
                Vector2 offset = controls[i].Bounds.center - controls[index].Bounds.center;
                float along = Vector2.Dot(offset, direction);
                if (along < 4f) continue;
                float across = Mathf.Abs(offset.x * direction.y - offset.y * direction.x);
                float score = along + across * 2.8f + across * across / along;
                if (score < best) { best = score; target = i; }
            }
            if (target >= 0) SetFocus(controls[target].Id);
        }

        private bool TickPointer()
        {
            ShiftPointer pointer = UiPointer;
            if (!pointer.Valid) return false;
            if (pointer.Canceled)
            {
                pressedId = null;
                inspectingWithPointer = false;
                return false;
            }
            Vector2 point = ToLocal(pointer.Position);
            if ((cabinet || CurrentScreen == "breaker") && InspectWithPointer(pointer, point)) return true;
            int index = Hit(point);
            string id = index < 0 ? null : controls[index].Id;
            if (pointer.Delta.sqrMagnitude > 0 || pointer.Pressed)
            {
                pointerMode = true;
                controllerNavigation = false;
                if (hoveredId != id) { easedId = id; easedAt = Time.unscaledTime; }
                hoveredId = id;
            }
            if (pointer.Pressed)
            {
                pressedId = id;
                if (id != null)
                {
                    SetFocus(id);
                    if (controls[index].IsFader) DragFader(controls[index], point, true);
                }
            }
            int grabbed = Index(pressedId);
            if (grabbed >= 0 && pointer.Held && controls[grabbed].IsFader)
                DragFader(controls[grabbed], point, false);

            if (!pointer.Released) return false;
            pressedId = null;
            if (grabbed < 0) return false;
            Control control = controls[grabbed];
            if (control.IsFader) DragFader(control, point, true);
            else if (control.Id == id) Activate(control.Command);
            return true;
        }

        private bool InspectWithPointer(ShiftPointer pointer, Vector2 point)
        {
            if (pointer.Pressed && Hit(point) < 0 &&
                new Rect(left + 610, top + 153, 898, 474).Contains(point))
            {
                inspectingWithPointer = true;
                lastInspectionX = point.x;
                pointerMode = true;
                controllerNavigation = false;
                pressedId = hoveredId = null;
            }
            if (!inspectingWithPointer) return false;
            if (!pointer.Held)
            {
                inspectingWithPointer = false;
                return true;
            }
            TurnInspection((point.x - lastInspectionX) * .31f);
            lastInspectionX = point.x;
            return true;
        }

        private void ResetInspection()
        {
            inspectingWithPointer = false;
            inspectionYaw = 0;
        }

        private void TurnInspection(float amount)
        {
            inspectionYaw = Mathf.Repeat(inspectionYaw + amount + 180f, 360f) - 180f;
        }

        private void DragFader(Control fader, Vector2 pointer, bool force)
        {
            float now = Time.unscaledTime;
            if (!force && now - lastFaderAt < .05f) return;
            lastFaderAt = now;
            float x = fader.Surface.LayoutPoint(pointer, view).x;
            SetFader(fader, (x - fader.Layout.xMin - 7f) / (fader.Layout.width - 14f));
        }

        private void SetFader(Control fader, float value)
        {
            value = Mathf.Clamp01(value);
            if (Mathf.Abs(value - fader.Value) < .0005f) return;
            onAction?.Invoke(fader.Command + ":" + value.ToString("0.###", CultureInfo.InvariantCulture));
        }

        private void Activate(string command)
        {
            if (string.IsNullOrEmpty(command)) return;
            switch (command)
            {
                case "@look": CycleLook(); return;
                case "@equipment": ToggleCabinet(true); return;
                case "@close": ToggleCabinet(false); return;
                case "@weapon-compare": OpenUpgradeBench(); return;
                case "@parts-wallet": OpenMaterialsWallet(); return;
                case "@bench-back": BackFromWorkshopPage(); return;
                case "@res-prev": CycleResolution(-1); return;
                case "@res-next": CycleResolution(1); return;
                case "@fullscreen": Send(state.IsFullscreen ? "fullscreen:0" : "fullscreen:1"); return;
                case "@retry": ConfirmPause("retry"); return;
                case "@workshop": ConfirmPause("workshop"); return;
                case "@cancel": ConfirmPause(null); return;
                case "@confirm":
                    string action = pendingPause;
                    ConfirmPause(null);
                    if (action != null) Send(action);
                    return;
                case "default_keys":
                    Send(command);
                    captureStatus = "已恢复默认键位";
                    return;
            }
            int separator = command.IndexOf(':');
            if (command[0] == '@' && separator > 0 && int.TryParse(command.Substring(separator + 1), out int index))
            {
                if (command.StartsWith("@tool:", StringComparison.Ordinal) && benchPage == BenchPage.Inspect &&
                    tool != index && index >= 0 && index < BenchNames.Length)
                {
                    ResetInspection();
                    tool = index;
                    MenuCue("dispatch_switch", .57f);
                }
                else if (command.StartsWith("@choice:", StringComparison.Ordinal)) SelectChoice(index);
                else if (command.StartsWith("@bind:", StringComparison.Ordinal)) BeginCapture(index);
                return;
            }
            Send(command);
        }

        private void BeginCapture(int index)
        {
            capturing = index;
            captureFrame = Time.frameCount;
            captureStatus = "按新键。Esc 取消。";
            pressedId = null;
        }

        private void TickCapture(Keyboard keyboard, Gamepad pad)
        {
            if (Time.frameCount == captureFrame) return;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame || pad != null && pad.buttonEast.wasPressedThisFrame)
            {
                FinishCapture("已取消改键");
                return;
            }
            if (keyboard == null) return;
            foreach (var control in keyboard.allKeys)
            {
                if (!control.wasPressedThisFrame) continue;
                var key = control.keyCode;
                string problem = state.Bindings.Problem(capturing, key);
                if (problem.Length > 0) { captureStatus = problem; return; }
                onAction?.Invoke("bind:" + capturing + ":" + key);
                FinishCapture(ShiftBindings.Names[capturing] + "　" + ShiftBindings.Label(key) + "　已保存");
                return;
            }
        }

        private void FinishCapture(string message)
        {
            ResetNavigation("binding-" + capturing);
            capturing = -1;
            captureStatus = message;
        }
    }
}
