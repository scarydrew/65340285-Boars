using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Networking;

namespace Incremental.Tuning
{
    /// <summary>
    /// Lightweight background HTTP/JSON live-link between 65,340,285 Boars and the local
    /// Web Slider Studio + Antigravity MCP Server (http://127.0.0.1:4820).
    /// - Polls at 20Hz while connected for instant 60fps slider response.
    /// - Gracefully backs off to 2.0s with zero console spam when the studio server is closed.
    /// </summary>
    [AutoStaticsCleanup]
    public sealed partial class TuningLiveBridge : MonoBehaviour
    {
        public static TuningLiveBridge Instance { get; private set; }

        public const string DefaultEndpoint = "http://127.0.0.1:4820";
        public bool IsConnected { get; private set; }

        private int _lastRevision = -1;
        private int _lastCommandId = 0;
        private float _heartbeatTimer;

        [Serializable]
        private sealed class StudioCommandDto
        {
            public int id;
            public string type;
            public string arg1;
            public string arg2;
            public string arg3;
            public string arg4;
        }

        [Serializable]
        private sealed class PollResponseDto
        {
            public int revision;
            public bool changed;
            public ModelAnimTuningData tuning;
            public List<StudioCommandDto> commands;
        }

        [Serializable]
        private sealed class HeartbeatDto
        {
            public bool studioActive;
            public string forcedAnim;
            public string activeWeapon;
            public string showcaseCreature;
            public float fps;
            public float timeScale;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public static bool IsLiveBridgeAllowed
        {
            get
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                return true;
#else
                try
                {
                    var args = Environment.GetCommandLineArgs();
                    for (int i = 0; i < args.Length; i++)
                    {
                        if (string.Equals(args[i], "-tuning-studio", StringComparison.OrdinalIgnoreCase))
                            return true;
                    }
                }
                catch { }
                return false;
#endif
            }
        }

        private void Start()
        {
            if (!IsLiveBridgeAllowed)
            {
                enabled = false;
                return;
            }
            StartCoroutine(PollLoop());
        }

        private IEnumerator PollLoop()
        {
            while (true)
            {
                string url = $"{DefaultEndpoint}/api/poll?rev={_lastRevision}&lastCmd={_lastCommandId}";
                using (var req = UnityWebRequest.Get(url))
                {
                    req.timeout = 2;
                    yield return req.SendWebRequest();

                    if (req.result == UnityWebRequest.Result.Success)
                    {
                        IsConnected = true;
                        ProcessPollResponse(req.downloadHandler.text);

                        _heartbeatTimer -= 0.05f;
                        if (_heartbeatTimer <= 0f)
                        {
                            _heartbeatTimer = 1.0f;
                            StartCoroutine(SendHeartbeat());
                        }
                    }
                    else
                    {
                        IsConnected = false;
                    }
                }

                // 20Hz while connected; gentle 2s retry when studio server isn't running
                yield return new WaitForSecondsRealtime(IsConnected ? 0.05f : 2.0f);
            }
        }

        private void ProcessPollResponse(string json)
        {
            if (string.IsNullOrEmpty(json)) return;
            try
            {
                var resp = JsonUtility.FromJson<PollResponseDto>(json);
                if (resp == null) return;

                if (resp.changed && resp.tuning != null)
                {
                    _lastRevision = resp.revision;
                    resp.tuning.EnsureValid();
                    ModelAnimTuningManager.Instance?.ApplyTuning(resp.tuning);
                }

                if (resp.commands != null && resp.commands.Count > 0)
                {
                    for (int i = 0; i < resp.commands.Count; i++)
                    {
                        var cmd = resp.commands[i];
                        if (cmd == null || cmd.id <= _lastCommandId) continue;
                        _lastCommandId = cmd.id;
                        ExecuteCommand(cmd);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[TuningLiveBridge] Parse error: {ex.Message}");
            }
        }

        private static void ExecuteCommand(StudioCommandDto cmd)
        {
            var stage = TuningStudioStage.Instance;
            if (stage == null) return;

            switch (cmd.type)
            {
                case "set_studio_active":
                    stage.SetStudioActive(cmd.arg1 == "1" || string.Equals(cmd.arg1, "true", StringComparison.OrdinalIgnoreCase));
                    break;
                case "toggle_studio":
                    stage.SetStudioActive(!stage.IsStudioActive);
                    break;
                case "set_hero_anim":
                    stage.SetForcedHeroAnim(cmd.arg1);
                    break;
                case "trigger_hero_action":
                    stage.TriggerHeroOneShot(cmd.arg1);
                    break;
                case "set_preview_gear":
                    stage.SetPreviewGear(cmd.arg1, cmd.arg2, cmd.arg3, cmd.arg4);
                    break;
                case "clear_preview_gear":
                    stage.ClearPreviewGear();
                    break;
                case "spawn_showcase":
                    stage.SpawnShowcaseCreature(cmd.arg1, string.IsNullOrEmpty(cmd.arg2) ? "Idle" : cmd.arg2);
                    break;
                case "set_showcase_anim":
                    stage.PlayShowcaseAnim(cmd.arg1);
                    break;
                case "refresh_rigs":
                    ModelAnimTuningManager.Instance?.RefreshHeroRigCache();
                    break;
            }
        }

        private IEnumerator SendHeartbeat()
        {
            var stage = TuningStudioStage.Instance;
            var mgr = ModelAnimTuningManager.Instance;
            var payload = new HeartbeatDto
            {
                studioActive = stage != null && stage.IsStudioActive,
                forcedAnim = stage != null ? stage.ForcedHeroAnim : "Live",
                activeWeapon = mgr != null ? mgr.GetActiveWeaponKey() : "Unarmed",
                showcaseCreature = stage != null ? stage.ShowcaseCreatureKey : "None",
                fps = Time.unscaledDeltaTime > 0.0001f ? Mathf.Round(1f / Time.unscaledDeltaTime) : 60f,
                timeScale = Time.timeScale
            };

            byte[] bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload));
            using (var req = new UnityWebRequest($"{DefaultEndpoint}/api/heartbeat", "POST"))
            {
                req.uploadHandler = new UploadHandlerRaw(bytes);
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                req.timeout = 2;
                yield return req.SendWebRequest();
            }
        }
    }
}
