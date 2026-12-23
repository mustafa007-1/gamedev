using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MediaTools
{
    /// <summary>
    /// Records a short clip of real gameplay as PNG frames, for the README's animated GIF. It plays Level 1 in Play
    /// Mode at a fixed frame rate and an autopilot plays through the game's own InputManager: it walks towards the
    /// nearest bug (or hive), turns to aim with the same look maths as the mouse, strafes and fires. The player is made
    /// invincible for the clip so it doesn't end on a death screen. Nothing in the project is changed.
    /// Frames go to Logs/GameplayFrames; turn them into a GIF with Tools/Media/frames_to_gif.py.
    /// </summary>
    [InitializeOnLoad]
    internal static class GameplayRecorder
    {
        private const string ActiveKey = "Hivewreck.GameplayRecorder.Active";
        private const string StartedKey = "Hivewreck.GameplayRecorder.Started";
        private const string ScenePath = "Assets/_Project/Content/Scenes/Level1.unity";
        private const string FrameFolder = "Logs/GameplayFrames";
        private const int FramesPerSecond = 15;
        private const int Width = 800;
        private const int Height = 450;
        private const float RecordSeconds = 8f;
        private const float LongestWarmUp = 40f;   // game seconds to wait for a bug before recording anyway
        private const float EngageRange = 35f;     // recording starts once a bug is this close
        private const float SearchRange = 90f;
        private const double WallClockLimit = 900.0;
        private const float AimGain = 0.35f;       // share of the aiming error turned per frame
        private const float MaxYawStep = 7f;       // degrees per frame
        private const float MaxPitchStep = 4f;
        private const float FireCone = 2.5f;       // degrees off target the autopilot still fires

        private static bool started;
        private static bool recording;
        private static int lastFrame = -1;
        private static int frameIndex;
        private static int savedFrames;
        private static PlayerController player;
        private static CameraController cameraController;
        private static Camera viewCamera;
        private static InputManager input;
        private static RenderTexture target;
        private static Texture2D readback;
        // Each bug the autopilot aimed at during the clip, with its name (kept, because dead bugs are destroyed).
        private static readonly System.Collections.Generic.Dictionary<Health, string> targets = new System.Collections.Generic.Dictionary<Health, string>();

        static GameplayRecorder()
        {
            if (SessionState.GetBool(ActiveKey, false))
            {
                Hook();
            }
        }

        [MenuItem("Tools/Media/Record Gameplay Frames")]
        private static void RecordFromMenu()
        {
            Begin();
        }

        /// <summary>Unity.exe -batchmode -projectPath . -executeMethod MediaTools.GameplayRecorder.RecordFromCommandLine (no -quit)</summary>
        public static void RecordFromCommandLine()
        {
            Begin();
        }

        private static void Begin()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || SessionState.GetBool(ActiveKey, false))
            {
                Debug.LogWarning("[Gameplay Recorder] Stop Play Mode (and any recording) and let scripts compile first.");
                return;
            }
            ResetState();
            if (Directory.Exists(FrameFolder))
            {
                Directory.Delete(FrameFolder, true);
            }
            Directory.CreateDirectory(FrameFolder);
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            SessionState.SetBool(ActiveKey, true);
            SessionState.SetFloat(StartedKey, (float)EditorApplication.timeSinceStartup);
            Hook();
            EditorApplication.EnterPlaymode();
        }

        // Without a domain reload (Enter Play Mode Options) the statics would carry over to the next recording.
        private static void ResetState()
        {
            started = false;
            recording = false;
            lastFrame = -1;
            frameIndex = 0;
            savedFrames = 0;
            player = null;
            cameraController = null;
            viewCamera = null;
            input = null;
            target = null;
            readback = null;
            targets.Clear();
        }

        private static void Hook()
        {
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        private static void Tick()
        {
            double elapsed = EditorApplication.timeSinceStartup - SessionState.GetFloat(StartedKey, 0f);
            if (elapsed > WallClockLimit)
            {
                Finish(false, "timed out after " + (int)elapsed + " s");
                return;
            }
            if (!EditorApplication.isPlaying || Time.frameCount == lastFrame)
            {
                return;
            }
            lastFrame = Time.frameCount;
            try
            {
                if (!started && !Start())
                {
                    return;
                }
                Step();
            }
            catch (System.Exception exception)
            {
                Debug.LogException(exception);
                Finish(false, exception.Message);
            }
        }

        private static bool Start()
        {
            player = Object.FindFirstObjectByType<PlayerController>();
            cameraController = Object.FindFirstObjectByType<CameraController>();
            input = InputManager.instance;
            if (player == null || cameraController == null || input == null)
            {
                return false; // the scene is still waking up
            }
            viewCamera = cameraController.controledCamera != null ? cameraController.controledCamera : cameraController.GetComponent<Camera>();
            Health health = player.GetComponentInParent<Health>();
            if (health == null)
            {
                health = player.GetComponentInChildren<Health>();
            }
            if (health != null)
            {
                health.isAlwaysInvincible = true;
            }
            Time.captureFramerate = FramesPerSecond;
            input.lookIsPointerDelta = true;
            started = true;
            return true;
        }

        private static void Step()
        {
            frameIndex++;
            Enemy enemy = NearestEnemy(player.transform.position, SearchRange);
            Vector3 aimPoint = enemy != null ? AimPoint(enemy) : WanderPoint();
            Drive(aimPoint, enemy != null);

            if (!recording)
            {
                bool close = enemy != null && Vector3.Distance(enemy.transform.position, player.transform.position) < EngageRange;
                if (!close && Time.time < LongestWarmUp)
                {
                    return;
                }
                StartRecording();
            }
            Health targetHealth = enemy != null ? enemy.GetComponent<Health>() : null;
            if (targetHealth != null && !targets.ContainsKey(targetHealth))
            {
                targets.Add(targetHealth, enemy.name);
            }
            SaveFrame();
            if (savedFrames >= Mathf.RoundToInt(RecordSeconds * FramesPerSecond))
            {
                Finish(true, savedFrames + " frames in " + FrameFolder + ", " + targets.Count + " bugs aimed at, killed: " + KilledTargets());
            }
        }

        /// <summary>
        /// Aims with the same maths the mouse uses (LookMath, pointer delta): input = degrees * 60 / (speed * sensitivity).
        /// Walks in while far, backs off while close, strafes to and fro, and fires when the aim is on target.
        /// </summary>
        private static void Drive(Vector3 aimPoint, bool hasEnemy)
        {
            Transform eye = viewCamera.transform;
            Vector3 to = aimPoint - eye.position;
            float flat = new Vector2(to.x, to.z).magnitude;
            float yawError = Mathf.DeltaAngle(player.transform.eulerAngles.y, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
            float pitch = Mathf.DeltaAngle(0f, eye.eulerAngles.x);
            float pitchError = hasEnemy
                ? Mathf.DeltaAngle(pitch, -Mathf.Atan2(to.y, flat) * Mathf.Rad2Deg)
                : Mathf.DeltaAngle(pitch, 5f); // look slightly down while walking

            float sensitivity = Mathf.Max(GameSettings.Sensitivity, 0.01f);
            float yawStep = Mathf.Clamp(yawError * AimGain, -MaxYawStep, MaxYawStep);
            float pitchStep = Mathf.Clamp(pitchError * AimGain, -MaxPitchStep, MaxPitchStep);
            float pitchInput = cameraController.invert != GameSettings.InvertY ? -pitchStep : pitchStep;
            input.horizontalLookAxis = yawStep * 60f / (player.lookSpeed * sensitivity);
            input.verticalLookAxis = pitchInput * 60f / (cameraController.rotationSpeed * sensitivity);

            if (!hasEnemy)
            {
                input.verticalMoveAxis = Mathf.Abs(yawError) < 30f ? 1f : 0.2f;
                input.horizontalMoveAxis = 0f;
            }
            else
            {
                input.verticalMoveAxis = flat > 18f ? 1f : flat < 8f ? -0.6f : 0.15f;
                input.horizontalMoveAxis = Mathf.Sin(Time.time * 1.2f) * 0.7f;
            }

            bool onTarget = hasEnemy && Mathf.Abs(yawError) < FireCone && Mathf.Abs(pitchError) < FireCone + 2f;
            input.fireHeld = onTarget;
            input.firePressed = onTarget && frameIndex % 3 == 0;
        }

        // A destroyed Health counts as killed: dead enemies are removed after their death animation.
        private static string KilledTargets()
        {
            var killed = new System.Collections.Generic.List<string>();
            foreach (var target in targets)
            {
                if (target.Key == null || target.Key.currentHealth <= 0)
                {
                    killed.Add(target.Value);
                }
            }
            return killed.Count == 0 ? "none" : string.Join(", ", killed);
        }

        private static Enemy NearestEnemy(Vector3 from, float range)
        {
            Enemy best = null;
            float bestDistance = range;
            foreach (Enemy enemy in Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None))
            {
                if (!enemy.isActiveAndEnabled)
                {
                    continue;
                }
                Health health = enemy.GetComponent<Health>();
                if (health != null && health.currentHealth <= 0)
                {
                    continue;
                }
                float distance = Vector3.Distance(from, enemy.transform.position);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = enemy;
                }
            }
            return best;
        }

        // Shots stop only at a creature's hit area (its drawn mesh), so aim at that; fall back to the body.
        private static Vector3 AimPoint(Enemy enemy)
        {
            CreatureHitArea area = enemy.GetComponentInChildren<CreatureHitArea>();
            if (area != null && area.skin != null)
            {
                return area.skin.bounds.center;
            }
            Collider body = enemy.GetComponentInChildren<Collider>();
            return body != null ? body.bounds.center : enemy.transform.position;
        }

        // With no bug in range, head for the nearest hive, where the bugs come from.
        private static Vector3 WanderPoint()
        {
            Vector3 from = player.transform.position;
            Vector3 best = from + player.transform.forward * 10f;
            float bestDistance = float.MaxValue;
            foreach (EnemySpawner spawner in Object.FindObjectsByType<EnemySpawner>(FindObjectsSortMode.None))
            {
                float distance = Vector3.Distance(from, spawner.transform.position);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = spawner.transform.position;
                }
            }
            return best;
        }

        // Renders the player's camera with the HUD drawn into it (overlay canvases moved onto the camera).
        private static void StartRecording()
        {
            recording = true;
            target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            readback = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            viewCamera.targetTexture = target;
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (canvas.isRootCanvas && canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = viewCamera;
                    canvas.planeDistance = viewCamera.nearClipPlane + 0.05f;
                }
            }
        }

        private static void SaveFrame()
        {
            viewCamera.Render();
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = target;
            readback.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            readback.Apply();
            RenderTexture.active = previous;
            File.WriteAllBytes(Path.Combine(FrameFolder, string.Format("frame_{0:D4}.png", savedFrames)), readback.EncodeToPNG());
            savedFrames++;
        }

        private static void Finish(bool succeeded, string message)
        {
            EditorApplication.update -= Tick;
            SessionState.SetBool(ActiveKey, false);
            Time.captureFramerate = 0;
            if (viewCamera != null)
            {
                viewCamera.targetTexture = null;
            }
            if (target != null)
            {
                target.Release();
                Object.DestroyImmediate(target);
            }
            if (readback != null)
            {
                Object.DestroyImmediate(readback);
            }
            ResetState();
            Debug.Log("[Gameplay Recorder] " + (succeeded ? "done: " : "failed: ") + message);
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(succeeded ? 0 : 1);
            }
            else
            {
                EditorApplication.ExitPlaymode();
            }
        }
    }
}
