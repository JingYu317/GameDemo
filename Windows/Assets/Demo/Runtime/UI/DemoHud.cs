using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace NightShift
{
    public sealed partial class DemoHud : MonoBehaviour
    {
        private static readonly Color Ink = Hex(0xF4EEE1);
        private static readonly Color Muted = Hex(0xB1BABB);
        private static readonly Color Slate = Hex(0x6C7D82);
        private static readonly Color Black = Hex(0x0B1217);
        private static readonly Color Steel = Hex(0x253137);
        private static readonly Color Hot = Hex(0xFFBA68);
        private static readonly Color Teal = Hex(0x83E5D5);
        private static readonly Color Red = Hex(0xFF7463);
        private static readonly string[] LookNames = { "炉光", "冷光" };
        private static readonly string[] Resolutions = { "1280x720", "1600x900", "1920x1080", "2560x1440", "2560x1600" };

        internal static DemoHud Active { get; private set; }
        internal Camera TargetCamera { get; private set; }
        internal bool InspectionMotion => state.Shake > .001f;
        public string CurrentScreen { get; private set; }

        private DemoHudState state = new DemoHudState();
        private readonly List<Control> controls = new List<Control>(28);
        private Action<string> onAction;
        private FoundryDraw draw;
        private FoundryType type;
        private FoundryType displayType;
        readonly Texture2D[] moduleFrames = new Texture2D[3];
        private Texture2D identitySymbols, benchIndex, consoleHardware, titleLogo;
        private ShiftDamageNumbers damageNumbers;
        private DispatchStage dispatch;
        private DemoAudio menuAudio;
        private bool settingsInHangar;
        private float lastTick;
        private Rect viewport;
        private Vector2 view = new Vector2(1600, 900);
        private float scale = 1f;
        private Rect all => new Rect(Vector2.zero, view);
        private float left => (view.x - 1600f) * .5f;
        private float top => (view.y - 900f) * .5f;
        private int look;
        private Color accent => look == 0 ? Hot : Teal;
        private float openedAt;
        private float receiptOpenedAt;
        private Vector3 receiptCameraPosition;
        private Quaternion receiptCameraRotation;
        private int openedFrame;
        private string lastCommand;
        private float lastCommandAt;
        private bool cabinet;
        private int tool;
        private string pendingPause;
        private bool choiceSubmitted;
        private float hitUntil;
        private float hitSpan;
        private Color hitColor;
        private float healthTrail;
        private float lastHealth;
        private float hazardUntil;

        public void Initialize(Action<string> actionHandler, Camera camera, DemoAudio audio)
        {
            onAction = actionHandler;
            TargetCamera = camera;
            if (draw != null) return;
            draw = new FoundryDraw();
            type = new FoundryType(draw);
            displayType = new FoundryType(draw, "MillDisplay", true, type);
            moduleFrames[0] = Resources.Load<Texture2D>("NightShift/UI/ModuleTactical");
            moduleFrames[1] = Resources.Load<Texture2D>("NightShift/UI/ModuleGold");
            moduleFrames[2] = Resources.Load<Texture2D>("NightShift/UI/ModuleRare");
            identitySymbols = Resources.Load<Texture2D>("NightShift/UI/MillSymbols");
            benchIndex = Resources.Load<Texture2D>("NightShift/UI/BenchIndex");
            consoleHardware = Resources.Load<Texture2D>("NightShift/UI/ConsoleHardware");
            titleLogo = Resources.Load<Texture2D>("NightShift/UI/TitleLogo");
            materialIcon = Resources.Load<Texture2D>("NightShift/UI/SalvageCoupling");
            dispatch = new DispatchStage(camera, transform, audio);
            menuAudio = audio;
            Active = this;
            ShowScreen("workshop");
        }

        public void SetState(DemoHudState newState)
        {
            if (newState != null) state = newState;
        }

        internal bool EquipmentOpen => cabinet && (CurrentScreen == "workshop" || CurrentScreen == "result");

        public void ShowScreen(string screen)
        {
            if (screen != "hud" && screen != "mod_draft" && screen != "gate_choice" && screen != "workshop" && screen != "contract" && screen != "recovery" && screen != "breaker" && screen != "challenges" && screen != "chapters" && screen != "upgrade" &&
                screen != "pause" && screen != "settings" && screen != "controls" && screen != "result" && screen != "defeat")
            {
                Debug.LogWarning("Unknown NightShift screen: " + screen);
                return;
            }

            if (screen == "settings" && CurrentScreen != "controls" && CurrentScreen != "settings")
                settingsInHangar = CurrentScreen == "workshop";
            string leaving = CurrentScreen;
            if (screen=="workshop" && screen!=leaving) dispatch?.RequestArrival();
            CurrentScreen = screen;
            openedFrame = Time.frameCount;
            openedAt = Time.unscaledTime;
            receiptCuePlayed = false;
            cabinet = false;
            benchPage = BenchPage.Inspect;
            pendingPause = null;
            capturing = -1;
            captureStatus = "";
            choiceSubmitted = false;
            hitUntil = 0;
            healthTrail = lastHealth = state.HealthNormalized;
            hazardUntil = 0;
            Array.Clear(abilitySignals, 0, abilitySignals.Length);
            if (DispatchShot() == DispatchView.None) dispatch?.Hide();
            string nextFocus = screen == "settings" && leaving == "controls" ? "bindings" :
                (screen == "workshop" || screen == "pause") && leaving == "settings" ? "settings" :
                screen == "contract" && leaving == "recovery" ? "recovery" : PreferredFocus();
            ResetNavigation(nextFocus);
            Cursor.visible = screen != "hud";
            Cursor.lockState = CursorLockMode.None;
        }

        internal void SetDamageNumbers(ShiftDamageNumbers numbers) => damageNumbers = numbers;

        internal void FlashContact(bool solidHit, bool heavy)
        {
            if (CurrentScreen != "hud") return;
            hitSpan = heavy ? .21f : .15f;
            hitUntil = Time.unscaledTime + hitSpan;
            hitColor = heavy ? Hot : solidHit ? Ink : Teal;
        }

        internal bool PointerBlocksPlay => CurrentScreen == "hud" && !TouchLayout && Mouse.current != null &&
            PauseHotRect.Contains(MousePoint());

        private void LateUpdate()
        {
            if (draw == null || TargetCamera == null) return;
            viewport = TargetCamera.pixelRect;
            if (viewport.width < 1 || viewport.height < 1) return;
            scale = Mathf.Min(viewport.width / 1600f, viewport.height / 900f);
            view = viewport.size / scale;

            DispatchView shot = DispatchShot();
            if (shot != DispatchView.None)
            {
                Vector2 pointer = MousePoint() / view - Vector2.one * .5f;
                int stagedTool = EquipmentOpen && benchPage == BenchPage.Material ? DispatchStage.SalvagePreviewIndex :
                    shot == DispatchView.ForkFitting ? (CurrentChoice() == 1 ? BurstTool : ReboundTool) :
                    CurrentScreen == "chapters" ? DispatchStage.SalvagePreviewIndex + 1 + state.ChapterPick :
                    CurrentScreen == "breaker" ? MachineModels.Bench.Length + (state.Specimen == 3 ? 3 + state.BreakerPairs%3 : state.Specimen) :
                    CurrentScreen == "recovery" ? ForkTool(state.RecoveryFit) : tool;
                dispatch.Tick(shot, state.SelectedRoute == "risk", state.FullContract, stagedTool, look,
                    state.Shake > .001f, CurrentScreen == "workshop" || EquipmentOpen, inspectionYaw, pointer,
                    EquipmentOpen ? BenchFlash : 0f);
            }

            draw.Begin(view);
            controls.Clear();
            switch (CurrentScreen)
            {
                case "workshop":
                    if (cabinet) PaintCabinet(); else PaintTitle();
                    break;
                case "contract": PaintContract(); break;
                case "recovery": PaintRecoveryOrder(); break;
                case "breaker": PaintBreakerBoard(); break;
                case "chapters": PaintChapters(); break;
                case "challenges": PaintChallenges(); break;
                case "hud":
                    if(inputOwner.LorePlaying){
                        draw.Fill(all,Color.black);
                        var film=inputOwner.LoreImage;
                        float width=Mathf.Min(view.x,view.y*16/9),height=width*9/16;
                        var screenRect=new Rect((view.x-width)*.5f,(view.y-height)*.5f,width,height);
                        if(film)draw.HudQuad(screenRect.min,new Vector2(screenRect.xMax,screenRect.y),screenRect.max,new Vector2(screenRect.x,screenRect.yMax),Color.white,Color.white,film,screenRect);
                        type.Label(TouchLayout?"点击跳过":"按 Space / 点击跳过",new Rect(view.x-304,view.y-46,264,40),19,GaugePaper,TextSide.Center,shadow:true);
                    }else{
                        if(inputOwner.Arrival02<0)PaintCombat(); PaintPA();
                        if(inputOwner.LoreFade>0)draw.Fill(all,Alpha(Black,inputOwner.LoreFade));
                    }
                    break;
                case "mod_draft": PaintModDraft(); break;
                case "gate_choice": PaintGateChoice(); break;
                case "upgrade": PaintUpgrade(); break;
                case "pause": PaintPause(); break;
                case "settings": PaintSettings(); break;
                case "controls": PaintBindings(); break;
                case "result":
                    if (EquipmentOpen) PaintCabinet(); else PaintReceipt(true);
                    break;
                case "defeat": PaintReceipt(false); break;
            }

            if (CurrentScreen != "hud" && !ReceiptOpen && (CurrentScreen != "workshop" || cabinet))
            {
                float fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Time.unscaledTime - openedAt) / .23f));
                if (fade > 0) draw.Fill(all, Alpha(Black, fade * .33f));
            }
            EnsureFocus();
            draw.Upload(CurrentScreen=="workshop" && !cabinet ? dispatch.MenuAlpha : 1f);
        }

        internal bool HangarActive => dispatch?.Mode==DispatchView.Hangar;
        internal float ArrivalTime => dispatch.Elapsed;
        internal void ReplayArrival() => dispatch.RequestArrival();
        internal void DrawOverlay(CommandBuffer commands) => draw?.Draw(commands);

        private Vector2 ToLocal(Vector2 pixel) =>
            new Vector2(pixel.x - viewport.xMin, viewport.yMax - pixel.y) / scale;

        private Vector2 MousePoint()
        {
            ShiftPointer pointer = CurrentScreen == "hud" && TouchLayout ? inputOwner.CombatPointer : UiPointer;
            return pointer.Valid ? ToLocal(pointer.Position) : view * .5f;
        }

        private void CycleLook()
        {
            look = 1 - look;
            MenuCue("dispatch_switch", .65f);
        }

        private void ToggleCabinet(bool open)
        {
            if (open == cabinet) return;
            if (open)
            {
                if (CurrentScreen == "result")
                {
                    receiptOpenedAt = openedAt;
                    receiptCameraPosition = TargetCamera.transform.position;
                    receiptCameraRotation = TargetCamera.transform.rotation;
                }
                tool = state.ReadyWeapon == ModuleKind.Rivet ? RivetTool : (int)state.ReadyWeapon - 1;
                openedAt = Time.unscaledTime;
            }
            else if (CurrentScreen == "result")
            {
                openedAt = receiptOpenedAt;
                dispatch.Hide();
                TargetCamera.transform.SetPositionAndRotation(receiptCameraPosition, receiptCameraRotation);
            }
            cabinet = open;
            benchPage = BenchPage.Inspect;
            ResetInspection();
            MenuCue(open ? "dispatch_latch" : "dispatch_tick", open ? .70f : .40f);
            ResetNavigation(open ? "tool-" + tool : CurrentScreen == "result" ? "outcome-equipment" : "equipment");
        }

        private void ConfirmPause(string action)
        {
            string returnFocus = pendingPause == "retry" ? "retry" : "main";
            pendingPause = action;
            ResetNavigation(action == null ? returnFocus : "cancel");
        }

        private void SelectChoice(int index)
        {
            if (choiceSubmitted || state.Choices == null || index < 0 || index >= state.Choices.Count) return;
            string id = state.Choices[index]?.Id;
            if (string.IsNullOrEmpty(id)) return;
            choiceSubmitted = true;
            MenuCue("dispatch_latch", .66f);
            onAction?.Invoke("upgrade:" + id);
        }

        private void CycleResolution(int step)
        {
            string current = (state.ResolutionLabel ?? "").Replace(" ", "").Replace("×", "x");
            int index = Array.IndexOf(Resolutions, current);
            if (index < 0) index = step > 0 ? -1 : 0;
            Send("resolution:" + Resolutions[(index + step + Resolutions.Length) % Resolutions.Length]);
        }

        private void Send(string action)
        {
            if (Time.frameCount == openedFrame) return;
            float now = Time.unscaledTime;
            if (action != "back" && action == lastCommand && now - lastCommandAt < .12f) return;
            lastCommand = action;
            lastCommandAt = now;
            bool contract = CurrentScreen == "contract";
            bool recoveryOrder = CurrentScreen == "recovery";
            bool wasFull = state.FullContract;
            string previousRoute = state.SelectedRoute;
            LoaderFit previousFit = state.RecoveryFit;
            onAction?.Invoke(action);
            if ((contract || recoveryOrder) && CurrentScreen == "hud") MenuCue("dispatch_launch", .88f);
            else if (contract && (wasFull != state.FullContract || previousRoute != state.SelectedRoute))
                MenuCue("dispatch_switch", .84f);
            else if (recoveryOrder && previousFit != state.RecoveryFit) MenuCue("dispatch_latch", .64f);
        }

        private DispatchView DispatchShot()
        {
            if (EquipmentOpen) return DispatchView.Bench;
            if (CurrentScreen == "chapters") return DispatchView.Bench;
            if (CurrentScreen == "contract") return DispatchView.Yard;
            if (CurrentScreen == "recovery" || CurrentScreen == "breaker") return DispatchView.Bench;
            if (CurrentScreen == "challenges") return DispatchView.Hangar;
            if (ForkFittingVisible) return DispatchView.ForkFitting;
            if (CurrentScreen == "workshop") return DispatchView.Hangar;
            if (settingsInHangar && (CurrentScreen == "settings" || CurrentScreen == "controls")) return DispatchView.Hangar;
            return DispatchView.None;
        }

        private void MenuCue(string id, float level)
        {
            if (id == "dispatch_tick")
            {
                float now = Time.unscaledTime;
                if (now - lastTick < .09f) return;
                lastTick = now;
            }
            menuAudio?.Play(id, level);
        }

        private static Color Hex(int rgb) =>
            new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        private static Color Alpha(Color color, float alpha) => FoundryDraw.WithAlpha(color, alpha);

        private static string TimeLabel(float value)
        {
            int total = Mathf.Max(0, Mathf.FloorToInt(value));
            return (total / 60).ToString("00", CultureInfo.InvariantCulture) + ":" +
                (total % 60).ToString("00", CultureInfo.InvariantCulture);
        }

        private void OnDestroy()
        {
            if (Active == this) Active = null;
            dispatch?.Dispose();
            displayType?.Dispose();
            type?.Dispose();
            draw?.Dispose();
        }
    }
}
