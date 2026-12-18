using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using FingerTouch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace NightShift
{
    internal readonly struct ShiftPointer
    {
        internal readonly Vector2 Position, Delta;
        internal readonly bool Valid, Pressed, Held, Released, Canceled;

        internal ShiftPointer(Vector2 position, Vector2 delta, bool pressed, bool held, bool released, bool canceled = false)
        {
            Position = position;
            Delta = delta;
            Valid = true;
            Pressed = pressed;
            Held = held;
            Released = released;
            Canceled = canceled;
        }

        internal static ShiftPointer Mouse()
        {
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse == null) return default;
            return new ShiftPointer(mouse.position.ReadValue(), mouse.delta.ReadValue(), mouse.leftButton.wasPressedThisFrame,
                mouse.leftButton.isPressed, mouse.leftButton.wasReleasedThisFrame);
        }
    }

    internal sealed class ShiftTouch
    {
        internal const int Throw = -1;
        private const int NoFinger = -1;
        private enum Role { Menu, Move, Aim, Action }
        private struct Contact
        {
            internal int Id, Command;
            internal Role Role;
            internal Vector2 Anchor, InitialAim;
        }

        internal static readonly int[] Commands = {
            (int)ShiftControl.Pulse, (int)ShiftControl.Reel, (int)ShiftControl.Crane,
            (int)ShiftControl.Vent, Throw, (int)ShiftControl.Melee,
            (int)ShiftControl.Dash, (int)ShiftControl.Interact, (int)ShiftControl.Salvage, (int)ShiftControl.Summon
        };

        private readonly Contact[] contacts = new Contact[10];
        private readonly bool[] held = new bool[Commands.Length];
        private readonly bool[] pressed = new bool[Commands.Length];
        private readonly bool[] released = new bool[Commands.Length];
        private int used, frame = -1, moving = NoFinger, aiming = NoFinger, menu = NoFinger;
        private bool gameplay, primaryHeld, menuHeld;
        private bool mountedSkills, summonReady, warMachine;
#if ENABLE_LEGACY_INPUT_MANAGER
        private bool usingLegacy;
#endif
        private string screen;
        private Vector2 aim, menuPoint, stick, stickOrigin, dragAim;
        private bool draggingCrane;
        internal bool CraneCancelHover { get; private set; }
        internal Vector2 CraneCancelCenter => Place(-442f, 235f);

        internal static bool Platform
        {
            get
            {
#if UNITY_WEIXINMINIGAME || UNITY_MINIGAME || NIGHTSHIFT_MINIGAME
                return true;
#else
                return Application.isMobilePlatform;
#endif
            }
        }

        internal bool Active { get; private set; } = Platform;
        internal ShiftPointer Pointer { get; private set; }
        internal ShiftPointer MenuPointer { get; private set; }
        internal Vector2 Move => stick;
        internal bool AcceptedAim { get; private set; }
        internal Rect Safe { get; private set; }
        internal float Unit { get; private set; }
        internal Vector2 MoveBase => moving == NoFinger ? Place(141f, 200f) : stickOrigin;
        internal Vector2 MoveThumb => MoveBase + stick * (48f * Unit);
        internal Vector2 Pause => Place(-98f, -112f);
        internal float Radius => 47f * Unit;
        internal bool Pressed(int command) => ReadFlag(pressed, command);
        internal bool Held(int command) => ReadFlag(held, command);
        internal bool Released(int command) => ReadFlag(released, command);

        internal void Read(string screenName, bool driving, bool armed, bool allowMountedSkills, bool ready = false, bool armedLoader = false)
        {
            if (frame == Time.frameCount) return;
            frame = Time.frameCount;
            mountedSkills = allowMountedSkills;
            summonReady = ready;
            warMachine = armedLoader;
            Safe = Screen.safeArea;
            if (Safe.width < 1f || Safe.height < 1f) Safe = new Rect(0, 0, Screen.width, Screen.height);
            Unit = Mathf.Min(Safe.width / 1440f, Safe.height / 900f);
            if (screen == null) aim = Safe.center;
            if (screen != screenName)
            {
                Reset();
                screen = screenName;
                gameplay = screen == "hud";
            }

            System.Array.Clear(pressed, 0, pressed.Length);
            System.Array.Clear(released, 0, released.Length);
            Vector2 previousAim = aim, previousMenu = menuPoint;
            bool craneWasHeld = draggingCrane;
            if (!draggingCrane) CraneCancelHover = false;
            Pointer = MenuPointer = default;
            if (!EnhancedTouchSupport.enabled) EnhancedTouchSupport.Enable();
            var touches = FingerTouch.activeTouches;
#if ENABLE_LEGACY_INPUT_MANAGER
            if (used == 0) usingLegacy = touches.Count == 0 && Input.touchCount != 0;
            if (usingLegacy)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    var touch = Input.GetTouch(i);
                    Sample(touch.fingerId, touch.position, touch.phase == UnityEngine.TouchPhase.Began,
                        touch.phase == UnityEngine.TouchPhase.Ended, touch.phase == UnityEngine.TouchPhase.Canceled, driving, armed);
                }
            }
            else
#endif
            for (int i = 0; i < touches.Count; i++)
            {
                var touch = touches[i];
                Sample(touch.touchId, touch.screenPosition, touch.phase == UnityEngine.InputSystem.TouchPhase.Began,
                    touch.phase == UnityEngine.InputSystem.TouchPhase.Ended,
                    touch.phase == UnityEngine.InputSystem.TouchPhase.Canceled, driving, armed);
            }
            if (!Platform && Active && used == 0 && touches.Count == 0 &&
                (Keyboard.current?.anyKey.wasPressedThisFrame == true ||
                 Mouse.current?.leftButton.wasPressedThisFrame == true || Mouse.current?.rightButton.wasPressedThisFrame == true))
            {
                Active = false;
                Reset();
            }
            if (!Active) return;
            // Keep simultaneous right-thumb fire from stealing the X reticle on its release frame.
            bool craneFrame = draggingCrane || craneWasHeld || Released((int)ShiftControl.Crane);
            Vector2 position = craneFrame ? dragAim : aim;
            Pointer = new ShiftPointer(position, position - previousAim, Pointer.Pressed, primaryHeld, Pointer.Released,
                Pointer.Canceled || (craneFrame && !draggingCrane && CraneCancelHover));
            if (menuHeld || MenuPointer.Valid)
                MenuPointer = new ShiftPointer(menuPoint, menuPoint - previousMenu, MenuPointer.Pressed, menuHeld,
                    MenuPointer.Released, MenuPointer.Canceled);
        }

        private void Sample(int id, Vector2 point, bool began, bool ended, bool canceled, bool driving, bool armed)
        {
            Active = true;
            int index = Find(id);
            if (began && index < 0) index = Begin(id, point, driving, armed);
            if (index < 0) return;
            Contact contact = contacts[index];
            if (contact.Role == Role.Move)
            {
                Vector2 offset = (point - contact.Anchor) / Mathf.Max(1f, Unit * 62f);
                float length = offset.magnitude;
                stick = length <= .12f ? Vector2.zero : offset * (Mathf.InverseLerp(.12f, 1f, length) / length);
            }
            else if (contact.Role == Role.Aim)
            {
                if (!canceled) aim = point + Vector2.up * (25f * Unit);
                Pointer = new ShiftPointer(aim, Vector2.zero, began, !ended && !canceled, ended, canceled);
            }
            else if (contact.Role == Role.Menu)
            {
                menuPoint = point;
                MenuPointer = new ShiftPointer(point, Vector2.zero, began, !ended && !canceled, ended, canceled);
            }
            else if (!canceled && (Commands[contact.Command] == Throw || Commands[contact.Command] == (int)ShiftControl.Crane))
            {
                bool crane = Commands[contact.Command] == (int)ShiftControl.Crane;
                if (crane) CraneCancelHover = (point - CraneCancelCenter).sqrMagnitude <= Radius * Radius;
                Vector2 offset = (point - contact.Anchor) * 2.3f;
                Vector2 next = contact.InitialAim + offset;
                next = new Vector2(Mathf.Clamp(next.x, Safe.xMin, Safe.xMax), Mathf.Clamp(next.y, Safe.yMin, Safe.yMax));
                if (crane) dragAim = next;
                else if (offset.sqrMagnitude > 10f) aim = next;
            }
            if (ended || canceled) End(index, canceled);
        }

        private int Begin(int id, Vector2 point, bool driving, bool armed)
        {
            if (used == contacts.Length) return -1;
            var contact = new Contact { Id = id, Anchor = point, InitialAim = aim };
            if (!gameplay || (point - Pause).sqrMagnitude <= Radius * Radius)
            {
                if (menu != NoFinger) return -1;
                menu = id;
                menuHeld = true;
                contact.Role = Role.Menu;
            }
            else if (point.x < Safe.center.x && point.y < Safe.yMin + Safe.height * .68f && Hit(point, driving, armed) < 0)
            {
                if (moving != NoFinger) return -1;
                moving = id;
                stickOrigin = new Vector2(Mathf.Clamp(point.x, Safe.xMin + 73 * Unit, Safe.center.x - 26 * Unit),
                    Mathf.Clamp(point.y, Safe.yMin + 73 * Unit, Safe.yMax - 73 * Unit));
                contact.Role = Role.Move;
            }
            else
            {
                int command = Hit(point, driving, armed);
                if (command >= 0)
                {
                    if (held[command]) return -1;
                    contact.Role = Role.Action;
                    contact.Command = command;
                    held[command] = pressed[command] = true;
                    if (Commands[command] == (int)ShiftControl.Crane)
                    {
                        draggingCrane = true;
                        CraneCancelHover = false;
                        Vector2 initial = AcceptedAim ? Vector2.ClampMagnitude(aim - Safe.center, 238f * Unit) : Vector2.zero;
                        dragAim = contact.InitialAim = Safe.center + initial;
                    }
                }
                else
                {
                    if (aiming != NoFinger || point.x < Safe.center.x) return -1;
                    aiming = id;
                    primaryHeld = AcceptedAim = true;
                    contact.Role = Role.Aim;
                }
            }
            contacts[used] = contact;
            return used++;
        }

        private void End(int index, bool canceled)
        {
            Contact contact = contacts[index];
            switch (contact.Role)
            {
                case Role.Menu: menu = NoFinger; menuHeld = false; break;
                case Role.Move: moving = NoFinger; stick = Vector2.zero; break;
                case Role.Aim: aiming = NoFinger; primaryHeld = false; break;
                case Role.Action:
                    if (Commands[contact.Command] == (int)ShiftControl.Crane)
                    {
                        draggingCrane = false;
                        canceled |= CraneCancelHover;
                    }
                    held[contact.Command] = false;
                    if (canceled) pressed[contact.Command] = false;
                    released[contact.Command] = !canceled;
                    if (canceled) Pointer = new ShiftPointer(aim, Vector2.zero, false, primaryHeld, false, true);
                    break;
            }
            contacts[index] = contacts[--used];
        }

        internal void Reset()
        {
            moving = aiming = menu = NoFinger;
            used = 0;
            stick = Vector2.zero;
            primaryHeld = menuHeld = AcceptedAim = false;
            draggingCrane = CraneCancelHover = false;
            Pointer = MenuPointer = default;
            System.Array.Clear(held, 0, held.Length);
            System.Array.Clear(pressed, 0, pressed.Length);
            System.Array.Clear(released, 0, released.Length);
        }

        internal static bool Show(int command, bool driving, bool armed, bool allowMountedSkills, bool ready = false, bool armedLoader = false)
        {
            if(armedLoader && command==(int)ShiftControl.Interact)return false;
            if (command == (int)ShiftControl.Summon) return ready && !driving;
            if (driving && armedLoader && (command == Throw || command == (int)ShiftControl.Salvage)) return true;
            if (command == (int)ShiftControl.Dash || command == (int)ShiftControl.Interact) return true;
            if (driving) return (allowMountedSkills || armedLoader) &&
                (command == (int)ShiftControl.Pulse || command == (int)ShiftControl.Reel || command == (int)ShiftControl.Crane);
            return command != Throw || armed;
        }

        internal Vector2 Button(int command)
        {
            return command switch
            {
                (int)ShiftControl.Pulse => Place(-530f, 84f),
                (int)ShiftControl.Reel => Place(-415f, 84f),
                (int)ShiftControl.Crane => Place(-300f, 84f),
                (int)ShiftControl.Vent => Place(-194f, 84f),
                Throw => Place(-195f, 328f),
                (int)ShiftControl.Summon => Place(-319f, 212f),
                (int)ShiftControl.Melee => Place(-189f, 207f),
                (int)ShiftControl.Dash => Place(-76f, 148f),
                (int)ShiftControl.Interact => Place(-79f, 274f),
                _ => Place(-79f, 397f)
            };
        }

        private Vector2 Place(float x, float y) => new Vector2(
            (x < 0 ? Safe.xMax : Safe.xMin) + x * Unit, (y < 0 ? Safe.yMax : Safe.yMin) + y * Unit);

        private int Hit(Vector2 point, bool driving, bool armed)
        {
            for (int i = 0; i < Commands.Length; i++)
                if (Show(Commands[i], driving, armed, mountedSkills, summonReady, warMachine) && (point - Button(Commands[i])).sqrMagnitude <= Radius * Radius)
                    return i;
            return -1;
        }

        private int Find(int id)
        {
            for (int i = 0; i < used; i++)
                if (contacts[i].Id == id) return i;
            return -1;
        }

        private static bool ReadFlag(bool[] flags, int command)
        {
            int index = System.Array.IndexOf(Commands, command);
            return index >= 0 && flags[index];
        }
    }
}
