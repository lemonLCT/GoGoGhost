using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using MCPForUnity.Editor.Helpers;
using MCPForUnity.Editor.Tools;
using Newtonsoft.Json.Linq;
using Unity.Profiling;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Session = GoGoGhostPlaySession;

[McpForUnityTool("gogoghost_performance")]
public static class PerformanceProbe
{
    private static Window window;
    public static bool Running => window != null && window.running;

    public static void Release()
    {
        window?.Finish("Session ended");
        window = null;
    }

    public static object HandleCommand(JObject request)
    {
        if (!Session.Controls(request) || Session.Phase != "active")
            return new ErrorResponse("An active owned playtest is required");
        int sequence = request.Value<int>("sequence");
        string action = request.Value<string>("action");
        if (action == "read")
        {
            if (window == null || window.sequence != sequence || window.session != GoGoGhostInput.Session)
                return new ErrorResponse("Unknown sample sequence");
            return new SuccessResponse("GoGoGhost performance window", window.Result());
        }
        if (action != "start" || Session.NextSequence != sequence || GoGoGhostCommands.Busy || CombatTelemetry.Observer != null ||
            EditorApplication.isPaused || EditorApplication.isCompiling || EditorApplication.isUpdating ||
            Session.Errors.Count != 0 || SceneManager.GetActiveScene().name != "Scene_Demo")
            return new ErrorResponse("Expected a clean owned Scene_Demo and the next input sequence");
        int frames = request.Value<int>("frames");
        int warmup = request.Value<int>("warmup");
        string workload = request.Value<string>("workload");
        if (frames < 30 || frames > 300 || warmup < 5 || warmup > 120 || workload is not ("idle" or "fire"))
            return new ErrorResponse("Expected idle or fire, 30-300 frames and 5-120 warmup frames");

        var player = Object.FindAnyObjectByType<PlayerController>();
        var weapons = Object.FindAnyObjectByType<PlayerWeaponController>();
        var game = Object.FindAnyObjectByType<GameManager>();
        var spawner = Object.FindAnyObjectByType<EnemySpawner>();
        if (!player || !player.IsAlive || !game || game.CurrentState != GameState.Playing || Time.timeScale != 1f ||
            !spawner || !weapons || !weapons.CurrentWeapon || (workload == "fire" && weapons.CurrentWeapon.HasInfiniteAmmo))
            return new ErrorResponse("Need a live, normal speed wave and a measurable equipped weapon");
        window = new Window(sequence, workload, frames, warmup, player, weapons, game, spawner);
        try
        {
            window.Begin();
            Session.AcceptInput();
            return new SuccessResponse("Sampling GoGoGhost", window.Result());
        }
        catch (Exception error)
        {
            Release();
            return new ErrorResponse(error.Message);
        }
    }

    private static object Distribution(double[] values)
    {
        double[] sorted = (double[])values.Clone();
        Array.Sort(sorted);
        double Rank(int p) => sorted[(p * sorted.Length + 99) / 100 - 1];
        return new { mean = values.Average(), p50 = Rank(50), p95 = Rank(95), p99 = Rank(99),
            peak = sorted[^1], peakIndex = Array.IndexOf(values, sorted[^1]), values };
    }

    private sealed class Counter
    {
        public readonly string name;
        private readonly ProfilerCategory category;
        private readonly Func<int> editorValue;
        private readonly string source;
        private ProfilerRecorder recorder;
        private int previous, collected;
        private string unit;
        private double[] values;

        public Counter(string name, ProfilerCategory category)
        {
            this.name = name;
            this.category = category;
            source = "ProfilerRecorder";
        }

        public Counter(string name, string source, Func<int> editorValue)
        {
            this.name = name;
            this.source = source;
            this.editorValue = editorValue;
            unit = "Count";
        }

        public void Begin(int frames, int warmup)
        {
            values = new double[frames];
            if (editorValue != null) return;
            recorder = ProfilerRecorder.StartNew(category, name, frames + warmup + 16);
            if (recorder.Valid) unit = recorder.UnitType.ToString();
        }

        public void Sync()
        {
            if (recorder.Valid) previous = recorder.Count;
        }

        public void Sample(int index)
        {
            if (editorValue != null)
            {
                values[index] = editorValue();
                collected++;
                return;
            }
            if (!recorder.Valid) return;
            int count = recorder.Count;
            if (count == previous + 1)
            {
                collected++;
                values[index] = recorder.LastValueAsDouble;
            }
            previous = count;
        }

        public void Dispose()
        {
            if (recorder.Valid) recorder.Dispose();
        }

        public object Result()
        {
            bool available = collected == values.Length && (editorValue == null || values.Any(v => v > 0));
            return new { source, unit, collected, available, stats = available ? Distribution(values) : null };
        }
    }

    private sealed class Window
    {
        public readonly int sequence;
        public readonly string session = GoGoGhostInput.Session;
        public bool running;
        private readonly int frames, warmup;
        private readonly string workload;
        private readonly PlayerController player;
        private readonly PlayerWeaponController weapons;
        private readonly WeaponBase weapon;
        private readonly GameManager game;
        private readonly EnemySpawner spawner;
        private readonly double[] milliseconds;
        private readonly Counter[] counters =
        {
            new("Main Thread", ProfilerCategory.Internal),
            new("GC Allocated In Frame", ProfilerCategory.Memory),
            new("Total Used Memory", ProfilerCategory.Memory),
            // Unity 6000.4 的合计取自编辑器统计，分项不能重复相加。
            new("Draw Calls Count", "UnityStats.drawCalls", () => UnityStats.drawCalls),
            new("SRP Batcher Draw Calls Count", ProfilerCategory.Render),
            new("SetPass Calls Count", ProfilerCategory.Render),
            new("Triangles Count", ProfilerCategory.Render),
            new("Static Batches Count", ProfilerCategory.Render),
            new("Dynamic Batches Count", ProfilerCategory.Render),
            new("Instanced Batches Count", ProfilerCategory.Render)
        };
        private readonly EnemyBase[] enemies;
        private readonly GameObject owner;
        private struct HealthStep
        {
            public int frame, shots;
            public float health;
            public bool lastDamageByPlayer;
        }

        private readonly List<HealthStep>[] healthSteps;
        private readonly float[] enemyHealth;
        private readonly bool[] died;
        private readonly int[] deathFrame, shotsAtDeath;
        private readonly double[] deathSeconds;
        private readonly string[] enemyIds, enemyNames;
        private readonly double[] shotTimes;
        private readonly int[] shotFrames;
        private double enemyNetHealthLost;
        private double startedAt;
        private double deadline;
        private int firstFrame, completed, startAmmo, lastAmmo, shots, reloads, deaths, credited, wave;
        private int width, height;
        private float initialHealth, finalHealth;
        private string error, weaponId;
        private bool measuring;

        public Window(int sequence, string workload, int frames, int warmup, PlayerController player,
            PlayerWeaponController weapons, GameManager game, EnemySpawner spawner)
        {
            this.sequence = sequence;
            this.workload = workload;
            this.frames = frames;
            this.warmup = warmup;
            this.player = player;
            this.weapons = weapons;
            this.game = game;
            this.spawner = spawner;
            weapon = weapons.CurrentWeapon;
            weaponId = weapon.WeaponInfo ? weapon.WeaponInfo.ItemID : weapon.WeaponName;
            owner = weapon.transform.root.gameObject;
            milliseconds = new double[frames];
            enemies = Object.FindObjectsByType<EnemyBase>().Where(e => e.isActiveAndEnabled && e.IsAlive).ToArray();
            enemyHealth = new float[enemies.Length];
            // 在预热前分配。采样期间只记录血量发生变化的帧。
            healthSteps = enemies.Select(_ => new List<HealthStep>(frames)).ToArray();
            died = new bool[enemies.Length];
            deathFrame = new int[enemies.Length];
            shotsAtDeath = new int[enemies.Length];
            deathSeconds = new double[enemies.Length];
            enemyIds = enemies.Select(e => e.GetEntityId().ToString()).ToArray();
            enemyNames = enemies.Select(e => e.name).ToArray();
            shotTimes = new double[frames];
            shotFrames = new int[frames];
        }

        public void Begin()
        {
            running = true;
            deadline = EditorApplication.timeSinceStartup + 60;
            wave = spawner.CurrentWave;
            foreach (var counter in counters) counter.Begin(frames, warmup);
            weapon.AmmoChanged += AmmoChanged;
            foreach (var enemy in enemies) enemy.Died += EnemyDied;
            EditorApplication.update += Watch;
            AssemblyReloadEvents.beforeAssemblyReload += Release;
            player.StartCoroutine(Sample());
        }

        private void Watch()
        {
            if (EditorApplication.isPaused || EditorApplication.timeSinceStartup > deadline || !player ||
                !player.isActiveAndEnabled || EditorApplication.isCompiling)
                Finish("Sampling interrupted or timed out");
        }

        private void AmmoChanged(WeaponBase current)
        {
            if (!measuring) return;
            if (current.CurrentAmmoCount < lastAmmo)
            {
                if (shots >= frames)
                {
                    Finish("Unexpected extra ammunition events");
                    return;
                }
                shotTimes[shots] = Time.timeAsDouble - startedAt;
                shotFrames[shots++] = Time.frameCount;
            }
            if (current.CurrentAmmoCount > lastAmmo) reloads++;
            lastAmmo = current.CurrentAmmoCount;
        }

        private void RecordHealth(int index, float health)
        {
            var steps = healthSteps[index];
            float previous = steps.Count == 0 ? enemyHealth[index] : steps[^1].health;
            if (previous == health) return;
            enemyNetHealthLost += (double)previous - health;
            steps.Add(new HealthStep
            {
                frame = Time.frameCount, shots = shots, health = health,
                lastDamageByPlayer = enemies[index].LastDamageInstigator == owner
            });
        }

        private void EnemyDied(EnemyBase enemy)
        {
            if (!measuring) return;
            int index = Array.IndexOf(enemies, enemy);
            if (index < 0 || died[index]) return;
            // 死亡回调后对象可能立即回池，必须在此刻记录伤害归属。
            RecordHealth(index, 0);
            died[index] = true;
            deathFrame[index] = Time.frameCount;
            shotsAtDeath[index] = shots;
            deathSeconds[index] = Time.timeAsDouble - startedAt;
            deaths++;
            if (healthSteps[index][^1].lastDamageByPlayer) credited++;
        }

        private bool Stable() => player && player.IsAlive && game && game.CurrentState == GameState.Playing &&
            weapons && weapon && weapons.CurrentWeapon == weapon && spawner && spawner.CurrentWave == wave &&
            Time.timeScale == 1f && Session.Errors.Count == 0;

        private IEnumerator Sample()
        {
            try
            {
                for (int i = 0; i < warmup && running; i++) yield return null;
                if (!running) yield break;
                if (!Stable() || enemies.Length == 0 || enemies.Any(e => !e || !e.IsAlive) ||
                    (workload == "fire" && !weapon.CanFire))
                {
                    Finish("Wave or weapon not ready at end of warmup");
                    yield break;
                }
                for (int i = 0; i < enemies.Length; i++) enemyHealth[i] = enemies[i].CurrentHealth;
                firstFrame = Time.frameCount + 1;
                startedAt = Time.timeAsDouble;
                initialHealth = player.CurrentHealth;
                width = Screen.width;
                height = Screen.height;
                startAmmo = lastAmmo = weapon.CurrentAmmoCount;
                if (workload == "fire") GoGoGhostInput.Queue("fire", Vector2.zero, frames, false);
                measuring = true;
                // 上一帧的计数器与 unscaledDeltaTime 要等下一次 Update 才能读齐。
                yield return null;
                if (!running) yield break;
                foreach (var counter in counters) counter.Sync();
                for (int i = 0; i < frames; i++)
                {
                    if (!Stable() || Time.frameCount != firstFrame + i || width != Screen.width || height != Screen.height)
                    {
                        Finish("Player, wave, resolution, game speed or frame sequence changed");
                        yield break;
                    }
                    for (int j = 0; j < enemies.Length; j++)
                    {
                        if (died[j]) continue;
                        if (!enemies[j] || !enemies[j].isActiveAndEnabled)
                        {
                            Finish("Enemy left the sample without a death event");
                            yield break;
                        }
                        RecordHealth(j, enemies[j].CurrentHealth);
                    }
                    if (i == frames - 1)
                    {
                        finalHealth = player.CurrentHealth;
                        measuring = false;
                    }
                    yield return null;
                    if (!running) yield break;
                    milliseconds[i] = Time.unscaledDeltaTime * 1000d;
                    foreach (var counter in counters) counter.Sample(i);
                    completed++;
                }
                Finish(Time.frameCount == firstFrame + frames ? null : "Missing final frame");
            }
            finally
            {
                if (running) Finish("Sample coroutine ended early");
            }
        }

        public void Finish(string reason)
        {
            if (!running) return;
            running = measuring = false;
            error = reason;
            EditorApplication.update -= Watch;
            AssemblyReloadEvents.beforeAssemblyReload -= Release;
            if (weapon) weapon.AmmoChanged -= AmmoChanged;
            foreach (var enemy in enemies) if (enemy) enemy.Died -= EnemyDied;
            foreach (var counter in counters) counter.Dispose();
        }

        public object Result()
        {
            string status = running ? "running" : error != null ? "interrupted" : "complete";
            if (running || error != null) return new { session, sequence, status, workload, frames, warmup, completed, error };
            return new
            {
                session, sequence, status, workload, frames, warmup, completed, firstFrame, lastFrame = firstFrame + frames - 1,
                environment = new
                {
                    editor = Application.unityVersion, scene = "Scene_Demo", width, height,
                    quality = QualitySettings.names[QualitySettings.GetQualityLevel()], vSync = QualitySettings.vSyncCount,
                    targetFrameRate = Application.targetFrameRate, device = SystemInfo.graphicsDeviceName,
                    api = SystemInfo.graphicsDeviceType.ToString()
                },
                combat = new { wave, weaponId, startAmmo, endAmmo = lastAmmo, shots, reloads,
                    initialHealth, finalHealth, enemiesAtStart = enemies.Length, deaths, credited, enemyNetHealthLost,
                    enemyChanges = Enumerable.Range(0, enemies.Length)
                        .Where(i => healthSteps[i].Count > 0)
                        .Select(i => new { id = enemyIds[i], name = enemyNames[i], before = enemyHealth[i],
                            after = healthSteps[i][^1].health, died = died[i], healthSteps[i][^1].lastDamageByPlayer,
                            healthSteps = healthSteps[i],
                            deathFrame = died[i] ? deathFrame[i] : (int?)null,
                            shotsAtDeath = died[i] ? shotsAtDeath[i] : (int?)null,
                            secondsFromFirstShot = shotsAtDeath[i] > 0 ? deathSeconds[i] - shotTimes[0] : (double?)null
                        }).ToArray(),
                    shotFrames = shotFrames.Take(shots).ToArray(), shotSeconds = shotTimes.Take(shots).ToArray(),
                    meanShotIntervalSeconds = shots < 2 ? (double?)null : (shotTimes[shots - 1] - shotTimes[0]) / (shots - 1)
                },
                fps = 1000d / milliseconds.Average(), frameMs = Distribution(milliseconds),
                counters = counters.ToDictionary(counter => counter.name, counter => counter.Result())
            };
        }
    }
}
