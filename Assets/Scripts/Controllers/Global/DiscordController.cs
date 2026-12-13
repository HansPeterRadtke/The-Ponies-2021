using System;
using Assets.Scripts.Util;
using Discord;
using UnityEngine;

namespace Controllers.Global {

/// <summary>
/// Controller for Discord integration.
/// This is a global singleton that is created on startup by the GameController. It is accessible in every scene.
/// </summary>
public class DiscordController : SingletonMonoBehaviour<DiscordController> {
    /// <summary>
    /// The Discord application Client ID.
    /// </summary>
    private const long ClientId = 662705592351326229L;
    private Discord.Discord discord;

    /// <summary>
    /// The state that is displayed on the player's Discord profile.
    /// </summary>
    public enum DiscordState {
        None,
        Neighbourhood,
        CreateAPony,
        LiveMode,
        BuyMode,
        BuildMode,
        Settings
    }

    private void Start() {
        SetIntegrationEnabled(SettingsController.Instance.discordIntegration.Value);
    }

    public void SetIntegrationEnabled(bool enable) {
        if (!enable) {
            Disconnect();
            return;
        }
        if (discord != null || Application.platform == RuntimePlatform.LinuxEditor)
            return;

        try {
            discord = new Discord.Discord(ClientId, (ulong) CreateFlags.NoRequireDiscord);
            UpdateActivity(DiscordState.None);
        } catch (Exception ex) when (ex is ResultException || ex is DllNotFoundException ||
                                    ex is EntryPointNotFoundException || ex is BadImageFormatException) {
            Disconnect();
            Debug.LogWarning("Discord is unavailable. Continuing offline. " + ex.Message);
        }
    }

    private void Disconnect() {
        discord?.Dispose();
        discord = null;
    }

    private void OnDestroy() {
        Disconnect();
    }

    private void Update() {
        if (discord == null) return;
        try {
            discord.RunCallbacks();
        } catch (ResultException ex) {
            Disconnect();
            Debug.LogWarning("Discord disconnected. " + ex.Message);
        }
    }

    /// <summary>
    /// Update the current activity on the player's Discord profile.
    /// </summary>
    /// <param name="state">The current activity that the player is doing.</param>
    /// <param name="details">Details on the player's activity (such as a household name).</param>
    public void UpdateActivity(DiscordState state, string details = "") {
        // Ignore activity updates if Discord was not started or if Discord integration has been disabled.
        if (discord == null || !SettingsController.Instance.discordIntegration.Value)
            return;
        
        Activity activity = new Activity {
            State = GetStateString(state),
            Details = details,
            Assets = new ActivityAssets {
                LargeImage = "textlogo",
                LargeText = "The Ponies"
            }
        };
        discord.GetActivityManager().UpdateActivity(activity, result => {
            if (result != Result.Ok) {
                Debug.LogWarning("Failed to update Discord activity: " + result);
            }
        });
    }

    /// <summary>
    /// Translate a DiscordState to the string that should be displayed on Discord.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">If an invalid value was passed.</exception>
    private string GetStateString(DiscordState state) {
        switch (state) {
            case DiscordState.None:
                return "";
            case DiscordState.Neighbourhood:
                return "Neighbourhood";
            case DiscordState.CreateAPony:
                return "Create a Pony";
            case DiscordState.LiveMode:
                return "Live mode";
            case DiscordState.BuyMode:
                return "Buy mode";
            case DiscordState.BuildMode:
                return "Build mode";
            case DiscordState.Settings:
                return "Settings";
            default:
                throw new ArgumentOutOfRangeException(nameof(state), state, null);
        }
    }
}

}