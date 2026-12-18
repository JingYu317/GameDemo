#if NIGHTSHIFT_CAMPAIGN_CHECK
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace NightShift
{
    public sealed partial class DemoGame
    {
        [DefaultExecutionOrder(250)]
        private sealed partial class CampaignCheck : MonoBehaviour
        {
            private const int Hz = 45;
            internal static bool IsRunning { get; private set; }
            private DemoGame game;
            private Keyboard keyboard;
            private Mouse mouse;
            private string folder, phase;
            private int level;
            private int initialStep;
            private FactoryRun Run => game.expansion;
            private Vector3 Where => game.Player.position;

            [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
            private static void Launch()
            {
                string destination = Environment.GetEnvironmentVariable("NIGHTSHIFT_CAMPAIGN_QA");
                if (string.IsNullOrEmpty(destination)) return;
                IsRunning = true;
                Application.runInBackground = true;
                Application.targetFrameRate = 180;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                QualitySettings.vSyncCount = 0;
                Time.captureFramerate = Hz;
                var check = new GameObject("Campaign input test").AddComponent<CampaignCheck>();
                check.folder = destination;
                Directory.CreateDirectory(destination);
                check.StartCoroutine(check.Play());
            }

            private void Report(string message)
            {
                Debug.Log("[CAMPAIGN] " + message);
                File.AppendAllText(Path.Combine(folder, "levels.txt"), message + "\n");
            }

            private void Need(bool condition, string message)
            {
                if (condition) return;
                string detail = $"L{level:D2} step {Run?.Step} F{Time.frameCount} {phase} {game.screen} at {Where:F2} " +
                    $"HP {game.Health:F1} {Run?.Objective}: {message} {game.lossSource}";
                if (Run != null)
                    foreach (var unit in game.Enemies.Where(unit => unit != null && !unit.Body.IsDead))
                        Debug.Log($"[CAMPAIGN] live {unit.Body.Role} at {unit.transform.position:F2} HP {unit.Body.Health:F1} armor {unit.Body.Armor:F1}");
                Report("FAIL " + detail);
                Application.Quit(2);
                throw new InvalidOperationException(detail);
            }

            private static T Read<T>(FactoryRun run, string member) =>
                (T)typeof(FactoryRun).GetField(member, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(run);

            private static int FromEnv(string name, int fallback) =>
                int.TryParse(Environment.GetEnvironmentVariable(name), out int number) ? number : fallback;

            private static IEnumerator Wait(int frames)
            {
                while (frames-- > 0) yield return null;
            }

            private IEnumerator Until(Func<bool> check, string reason, float seconds = 5)
            {
                int frames = Mathf.CeilToInt(Hz * seconds);
                while (!check() && frames-- > 0 && game.Playing) yield return null;
                Need(check(), reason);
            }

            private IEnumerator Play()
            {
                game = FindObjectOfType<DemoGame>();
                keyboard = InputSystem.AddDevice<Keyboard>();
                mouse = InputSystem.AddDevice<Mouse>();
                yield return Wait(24);
                Need(ShiftRoute.Stops.Length == 30 && ShiftRoute.Stops.Distinct().Count() == 30, "chapter IDs");
                int receiptCheck = FromEnv("NIGHTSHIFT_QA_RECEIPT", 0);
                if (receiptCheck > 0)
                {
                    if (receiptCheck == 1) yield return CheckReceipts();
                    else yield return CheckCampaignReceipts();
                    yield break;
                }
                if (FromEnv("NIGHTSHIFT_QA_CREW", 0) == 1)
                {
                    yield return CheckCrewRelease();
                    yield break;
                }
                if (FromEnv("NIGHTSHIFT_QA_WORKSHOP", 0) == 1)
                {
                    yield return CheckWorkshop();
                    yield break;
                }
                if (FromEnv("NIGHTSHIFT_QA_SHOWCASE", 0) == 1)
                {
                    yield return Showcase();
                    yield break;
                }
                int first = FromEnv("NIGHTSHIFT_QA_FIRST", 11);
                int last = FromEnv("NIGHTSHIFT_QA_LAST", 30);
                bool campaign = FromEnv("NIGHTSHIFT_QA_CAMPAIGN", 0) == 1;
                if (campaign)
                {
                    Need(first == 11 && last == 30, "campaign covers 11 through 30");
                    var old = new DemoSettings { ChapterReached = 10, ServiceReflowTotalBest = 320f, ExpansionMarks = 1 };
                    old.ExpansionBest[0] = 17.5f;
                    Directory.CreateDirectory(DemoSettings.DataFolder);
                    File.WriteAllText(Path.Combine(DemoSettings.DataFolder, "settings.json"), JsonUtility.ToJson(old));
                    game.settings = DemoSettings.Load();
                    Need(game.settings.Ticket?.Leg == ShiftLeg.Distribution && game.settings.Ticket.Seconds == 320,
                        "old completed ticket resumes at 11");
                    game.ResumeStop();
                }
                for (level = first; level <= last; level++)
                {
                    phase = "entry";
                    if (!campaign) game.StartPractice(ShiftRoute.Stops[level - 1]);
                    yield return Until(() => game.CanReadInput, "stage admission finished");
                    yield return Wait(5);
                    Need(game.Playing && game.shiftLeg == ShiftRoute.Stops[level - 1], "normal entry");
                    Transform dressing = game.RunWorld.Find("Foundry scenery");
                    Need(dressing != null && dressing.childCount == 3, "three authored scene assemblies");
                    foreach (Transform part in dressing)
                        Need(part.GetComponentInChildren<MeshRenderer>() != null, "decor assembly has a runtime mesh");
                    if (level <= 10)
                    {
                        if (game.reflow != null) yield return CheckWarden();
                        Report($"PASS L{level:D2} stage entry and prop meshes" + (game.reflow == null ? "" : ", boss phase and exit"));
                        continue;
                    }
                    Report($"START L{level:D2} {Run.Plan.Name}");
                    while (!Run.Ready)
                    {
                        phase = Run.Current.Job.ToString();
                        initialStep = Run.Step;
                        yield return DoStep(Run.Current);
                        Need(Run.Step == initialStep + 1, "objective advanced exactly once");
                    }
                    phase = "exit";
                    yield return Interact(Run.Plan.At('X'));
                    Need(game.screen == "result", "exit opens the results screen");
                    DemoSettings result = DemoSettings.Load();
                    Need(result.ExpansionChallengeBest[level - 11] > 0, "new record saved");
                    if (campaign)
                    {
                        Need(result.ExpansionBest[0] == 17.5f && result.ExpansionMarks == 1, "old best and mastery preserved");
                        if (level < 30) Need(result.Ticket?.Leg == ShiftRoute.Stops[level], "next level persisted");
                        else Need(result.CampaignCleared && result.CampaignBest > 0 && result.Ticket == null, "completion persisted");
                    }
                    Report($"PASS L{level:D2} {Run.Plan.Name} {game.elapsed:F2}s HP {game.Health:F1}, " +
                        $"{Read<int>(Run, "slips")} mistakes, {Run.Plan.Steps.Length} objectives");
                    if (campaign && level < 30)
                    {
                        while (Time.unscaledTime < game.navigationUntil) yield return null;
                        game.OnAction("next_level");
                    }
                }
                File.WriteAllText(Path.Combine(folder, "pass.txt"), "All requested levels passed.");
                Application.Quit(0);
            }

            private IEnumerator DoStep(FactoryStep step)
            {
                Vector3 Site(int index) => Run.Plan.At(step.Sites[index]);
                switch (step.Job)
                {
                    case FactoryJob.Breakers:
                        yield return Interact(Site(FromEnv("NIGHTSHIFT_QA_ALT", 0)));
                        break;
                    case FactoryJob.Panel:
                        yield return Interact(Site(0));
                        break;
                    case FactoryJob.Sync:
                        yield return Sync(step);
                        break;
                    case FactoryJob.Carry:
                        yield return Carry(step);
                        break;
                    case FactoryJob.Fight:
                        yield return Walk(Site(0), 2.5f);
                        yield return Until(() => Read<bool>(Run, "engaged"), "fight triggers near the floor marker");
                        yield return Fight(() => Run.Step != initialStep, keepNear: Site(0));
                        break;
                    case FactoryJob.Hold:
                        yield return Hold(Site(0), step);
                        break;
                    case FactoryJob.Escort:
                        if (step.Switches.Length != 0) yield return Interact(Run.Plan.At(step.Switches[FromEnv("NIGHTSHIFT_QA_ALT", 0)]));
                        yield return Escort();
                        break;
                    case FactoryJob.Press:
                        yield return Press(Site(0), Site(1), Site(2));
                        break;
                    case FactoryJob.Fork:
                        if (step.Contact == FactoryContact.Ram) yield return Ram();
                        else yield return Throw(step.Contact);
                        break;
                    case FactoryJob.Tow:
                        yield return Tow(step);
                        break;
                }
            }

            private void Aim(Vector3 ground, bool fire = false, float height = .85f)
            {
                Vector3 pixel = game.GameCamera.WorldToScreenPoint(new Vector3(ground.x, height, ground.z));
                mouse.MakeCurrent();
                InputSystem.QueueStateEvent(mouse, new MouseState { position = pixel, buttons = (ushort)(fire ? 1 : 0) });
            }

            private void Input(Vector3 direction, ShiftControl? action = null)
            {
                var commands = new List<Key>(3);
                Vector3 right = game.GameCamera.transform.right;
                right.y = 0f;
                right.Normalize();
                Vector3 forward = Vector3.Cross(right, Vector3.up);
                direction.Normalize();
                float x = Vector3.Dot(direction, right), z = Vector3.Dot(direction, forward);
                if (Mathf.Abs(x) > .38f) commands.Add(game.settings.Bindings[x > 0 ? ShiftControl.Right : ShiftControl.Left]);
                if (Mathf.Abs(z) > .38f) commands.Add(game.settings.Bindings[z > 0 ? ShiftControl.Up : ShiftControl.Down]);
                if (action.HasValue) commands.Add(game.settings.Bindings[action.Value]);
                keyboard.MakeCurrent();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(commands.ToArray()));
            }

            private IEnumerator KeyInput(ShiftControl action)
            {
                yield return Until(() => game.CanReadInput, "gameplay is accepting input");
                Input(Vector3.zero, action);
                yield return Wait(2);
                Input(Vector3.zero);
                yield return Wait(3);
            }

            private bool Line(Vector3 from, Vector3 to) =>
                !Physics.Linecast(from + Vector3.up * .8f, to + Vector3.up * .8f, ~0, QueryTriggerInteraction.Ignore);

            private float Radius => game.DrivingLoader ? .84f : .36f;

            private bool Clear(Vector3 from, Vector3 to) =>
                (game.MoveBody(from, to - from, Radius) - to).sqrMagnitude < .0016f;

            // Use production collision to guide actual keyboard movement around closed shutters and props.
            private Vector3 Route(Vector3 goal, float reach)
            {
                Vector3 current = Where;
                if (Clear(current, goal)) return goal;
                const float stride = .525f;
                Vector2Int Index(Vector3 point) => new Vector2Int(Mathf.RoundToInt(point.x / stride), Mathf.RoundToInt(point.z / stride));
                Vector3 Point(Vector2Int key) => new Vector3(key.x * stride, 0, key.y * stride);
                var start = Index(current);
                var cameFrom = new Dictionary<Vector2Int, Vector2Int> { [start] = start };
                var open = new Queue<Vector2Int>();
                open.Enqueue(start);
                while (open.Count > 0)
                {
                    var cell = open.Dequeue();
                    Vector3 here = cell == start ? current : Point(cell);
                    if (Clear(here, goal) || (here - goal).sqrMagnitude <= reach * reach && Line(here, goal))
                    {
                        var path = new List<Vector3> { goal };
                        while (cell != start)
                        {
                            path.Add(Point(cell));
                            cell = cameFrom[cell];
                        }
                        for (int i = 0; i < path.Count; i++)
                            if (Clear(current, path[i])) return path[i];
                        break;
                    }
                    for (int dx = -1; dx <= 1; dx++)
                    for (int dz = -1; dz <= 1; dz++)
                    {
                        var next = cell + new Vector2Int(dx, dz);
                        if (Mathf.Abs(next.x) > 25 || Mathf.Abs(next.y) > 17 || cameFrom.ContainsKey(next)) continue;
                        Vector3 point = Point(next);
                        if (Physics.CheckSphere(point + Vector3.up * .7f, Radius + .035f, ~0, QueryTriggerInteraction.Ignore) ||
                            !Clear(here, point)) continue;
                        cameFrom[next] = cell;
                        open.Enqueue(next);
                    }
                }
                return current;
            }

            // Follow the same eight-direction movement a player uses. Probe slightly ahead
            // to avoid alternating into the lip of a wall when leaving a narrow gap.
            private Vector3 Steer(Vector3 point)
            {
                Vector3 ideal = (point - Where).normalized;
                float distance = Mathf.Min(.52f, (point - Where).magnitude);
                if (distance < .06f) return Vector3.zero;
                Vector3 best = Vector3.zero;
                float score = 0f;
                for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                {
                    if (x == 0 && y == 0) continue;
                    Vector3 direction = game.CameraMovement(Vector2.ClampMagnitude(new Vector2(x, y), 1f));
                    if (Vector3.Dot(ideal, direction) < .22f) continue;
                    Vector3 end = game.MoveBody(Where, direction * distance, Radius);
                    float gain = (Where - point).sqrMagnitude - (end - point).sqrMagnitude;
                    if (gain <= score) continue;
                    score = gain;
                    best = direction;
                }
                return best;
            }

            private IEnumerator Walk(Vector3 goal, float tolerance = .52f, bool waitForGrates = false, Func<bool> stop = null)
            {
                Vector3 next = Where;
                var hazard = waitForGrates ? Read<FactoryHazards>(Run, "hazards") : null;
                for (int frame = 0; frame < Hz * 22 && game.Playing; frame++)
                {
                    if (stop?.Invoke() == true ||
                        (Where - goal).sqrMagnitude <= tolerance * tolerance && Line(Where, goal)) break;
                    if (frame % 11 == 0 || (next - Where).sqrMagnitude < .076f) next = Route(goal, tolerance);
                    Vector3 direction = Steer(next);
                    bool unsafeStep = waitForGrates && !hazard.LiveAt(Where) &&
                        hazard.LiveAt(Where + direction * .86f);
                    Input(unsafeStep ? Vector3.zero : AvoidIncomingGrenade(direction));
                    yield return null;
                }
                Input(Vector3.zero);
                Need(stop?.Invoke() == true || (Where - goal).sqrMagnitude <= tolerance * tolerance && Line(Where, goal),
                    $"reached {goal:F2} with tolerance {tolerance:F2}");
                yield return Wait(2);
            }

            private IEnumerator Interact(Vector3 goal)
            {
                yield return Walk(goal, 1.48f, true);
                Need(Run.Prompt() != null, $"device at {goal:F2} offers an action");
                yield return KeyInput(ShiftControl.Interact);
            }
        }
    }
}
#endif
