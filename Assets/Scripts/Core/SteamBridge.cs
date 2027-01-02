using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Incremental.Core
{
    /// <summary>
    /// Thin Steamworks.NET adapter:
    /// - Compiles cleanly with zero external DLL dependencies right now.
    /// - Once Steamworks.NET is installed and STEAMWORKS_NET is added to Scripting Define Symbols,
    ///   every achievement unlock and Rich Presence status automatically syncs to Steam!
    /// </summary>
    [NoAutoStaticsCleanup]
    public static class SteamBridge
    {
        public static bool IsSteamAvailable { get; private set; }

        public static void Initialize()
        {
#if STEAMWORKS_NET
            try
            {
                if (Steamworks.SteamAPI.Init())
                {
                    IsSteamAvailable = true;
                    Steamworks.SteamUserStats.RequestCurrentStats();
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[SteamBridge] SteamAPI.Init skipped: {ex.Message}");
                IsSteamAvailable = false;
            }
#else
            IsSteamAvailable = false;
#endif
        }

        public static void RunCallbacks()
        {
#if STEAMWORKS_NET
            if (IsSteamAvailable)
                Steamworks.SteamAPI.RunCallbacks();
#endif
        }

        public static void UnlockAchievement(string steamApiId)
        {
            if (string.IsNullOrEmpty(steamApiId)) return;
#if STEAMWORKS_NET
            if (!IsSteamAvailable) return;
            try
            {
                Steamworks.SteamUserStats.SetAchievement(steamApiId);
                Steamworks.SteamUserStats.StoreStats();
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[SteamBridge] SetAchievement({steamApiId}) failed: {ex.Message}");
            }
#endif
        }

        public static void Shutdown()
        {
#if STEAMWORKS_NET
            if (IsSteamAvailable)
            {
                Steamworks.SteamAPI.Shutdown();
                IsSteamAvailable = false;
            }
#endif
        }
    }
}
