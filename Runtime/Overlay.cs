using System;
using System.IO;
using UnityEngine;

namespace Klepto
{
    public sealed class Overlay : MonoBehaviour
    {
        private const float ProfileInterval = 0.09f;
        private const float ScanInterval = 0.73f;
        private const float StatsInterval = 0.16f;
        private const float ReportInterval = 1f;
        private const float ErrorCooldown = 1f;

        private readonly Settings settings = new Settings();
        private readonly TargetColors colors = new TargetColors();
        private readonly StatusPublisher status = new StatusPublisher();
        private VisibleScene scene;
        private HudRenderer hud;
        private OutlineRenderer outlines;
        private GameMenu menu;
        private float nextRead, nextScan, nextStats, nextReport, retryAt;
        private int lastFrame = -1;
        private bool outlinesFailed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Begin()
        {
            var host = new GameObject("K.L.E.P.T.O.");
            DontDestroyOnLoad(host);
            host.AddComponent<Overlay>();
        }

        private void Awake()
        {
            Profile.Reload(settings);
            colors.Apply(settings);
            menu = new GameMenu(settings);
            scene = new VisibleScene(settings);
            hud = new HudRenderer(settings, colors);
            status.Publish("ready");
        }

        private void ApplySettings()
        {
            colors.Apply(settings);
            if (outlines != null) outlines.SetColors(colors);
            nextStats = 0;
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            if (now < retryAt) return;
            try
            {
                UpdateSettings(now);
                UpdateScene(now);
                if (now < nextReport) return;
                nextReport = now + ReportInterval;
                status.Publish(outlinesFailed ? "outline" : "ok " + scene.Targets.Count);
            }
            catch (IOException) { }
            catch (Exception error) { Recover(error); }
        }

        private void UpdateSettings(float now)
        {
            if (now >= nextRead)
            {
                nextRead = now + ProfileInterval;
                if (Profile.Reload(settings)) ApplySettings();
                menu.RefreshImage();
            }
            if (!menu.HandleInput(now)) return;
            ApplySettings();
            Profile.Save(settings);
        }

        private void UpdateScene(float now)
        {
            if (outlines == null && !outlinesFailed)
            {
                try
                {
                    outlines = new OutlineRenderer();
                    outlines.Initialize(colors);
                }
                catch (Exception error) { DisableOutlines(error); }
            }
            if (now >= nextScan)
            {
                nextScan = now + ScanInterval;
                scene.Scan();
                nextStats = 0;
            }
            if (now < nextStats) return;
            nextStats = now + StatsInterval;
            scene.RefreshStats();
        }

        private void FixedUpdate()
        {
            Survival.RefillStamina();
        }

        private void LateUpdate()
        {
            Survival.RefillStamina();
            menu.CaptureInput();
        }

        private static Camera ActiveCamera()
        {
            var camera = GameDirector.instance ? GameDirector.instance.MainCamera : null;
            if (!camera && CameraUtils.Instance) camera = CameraUtils.Instance.MainCamera;
            return camera ? camera : Camera.main;
        }

        private void DrawScene()
        {
            if (!settings.Enabled || Time.unscaledTime < retryAt || scene.Targets.Count == 0) return;
            var camera = ActiveCamera();
            if (!camera || !camera.isActiveAndEnabled) return;
            scene.Project(camera);
            if (outlines != null)
            {
                try { outlines.Draw(scene, settings.Thickness); }
                catch (Exception error) { DisableOutlines(error); }
            }
            hud.Draw(scene);
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || lastFrame == Time.frameCount) return;
            lastFrame = Time.frameCount;
            Color color = GUI.color;
            Matrix4x4 matrix = GUI.matrix;
            int depth = GUI.depth;
            try
            {
                GUI.depth = -10000;
                GUI.matrix = Matrix4x4.identity;
                GUI.color = Color.white;
                try { DrawScene(); }
                catch (Exception error) { Recover(error); }
                menu.Draw();
            }
            finally
            {
                GUI.depth = depth;
                GUI.matrix = matrix;
                GUI.color = color;
            }
        }

        private void Recover(Exception error)
        {
            retryAt = Time.unscaledTime + ErrorCooldown;
            Debug.LogException(error);
            status.Publish("error");
        }

        private void DisableOutlines(Exception error)
        {
            Debug.LogWarning(error.Message);
            outlinesFailed = true;
            if (outlines != null) outlines.Dispose();
            outlines = null;
        }

        private void OnDestroy()
        {
            if (menu != null) menu.Dispose();
            if (scene != null) scene.Dispose();
            if (hud != null) hud.Dispose();
            if (outlines != null) outlines.Dispose();
        }
    }
}
