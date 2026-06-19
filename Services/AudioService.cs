// ============================================================
// File:    Services/AudioService.cs
// Project: CyberBuddy_GUI (PROG6221 POE Part 3)
// Author:  Gomolemo Tshenye
// Purpose: Plays the CyberBuddy greeting WAV on launch.
//          Uses System.Media.SoundPlayer for a lightweight,
//          non-blocking audio playback path (Microsoft Learn, 2025a).
// ============================================================
using System;
using System.IO;
using System.Media;
using System.Runtime.Versioning;

namespace CyberBuddy_GUI.Services
{
    /// <summary>
    /// AudioService plays the CyberBuddy voice greeting on launch.
    /// Carried forward from Part 2 so the audio identity of the chatbot
    /// persists into the WPF GUI in Part 3.
    ///
    /// The <see cref="SupportedOSPlatformAttribute"/> annotation declares
    /// that this type is only safe to call on Windows, which silences
    /// platform-compatibility analyser warnings on net10.0-windows
    /// (Microsoft Learn, 2025b).
    /// </summary>
    [SupportedOSPlatform("windows")]
    public static class AudioService
    {
        // Greeting file is copied to the output directory by the .csproj.
        // Kept as a const so the filename is referenced in one place only
        // (Microsoft Learn, 2025c).
        private const string GreetingFileName = "greeting.wav";

        /// <summary>
        /// Plays the greeting.wav file if it exists in the application's
        /// working directory. Non-blocking — fails silently if the file
        /// is missing or audio is unavailable, because the greeting is
        /// supplementary and must never crash the chatbot launch path
        /// (Microsoft Learn, 2025a).
        /// </summary>
        public static void PlayVoiceGreeting()
        {
            // Defensive existence check first — File.Exists avoids throwing
            // on missing files, which is cheaper than a try/catch around a
            // forced load (Microsoft Learn, 2025d).
            if (!File.Exists(GreetingFileName)) return;

            try
            {
                // SoundPlayer.Play() runs on a background thread, so the
                // greeting does not block the WPF UI thread during startup
                // (Microsoft Learn, 2025a).
                var player = new SoundPlayer(GreetingFileName);
                player.Play();
            }
            catch
            {
                // Audio is supplementary to the cybersecurity awareness
                // experience — a silent failure is the correct UX choice
                // here. Logging would only add noise.
            }
        }
    }
}

/*
============================================================
REFERENCES  (Harvard style)
File: Services/AudioService.cs
============================================================

Microsoft Learn (2025a) 'SoundPlayer Class (System.Media)'.
    Available at: https://learn.microsoft.com/en-us/dotnet/api/system.media.soundplayer
    (Accessed: 11 June 2026).

Microsoft Learn (2025b) 'SupportedOSPlatformAttribute Class
    (System.Runtime.Versioning)'.
    Available at: https://learn.microsoft.com/en-us/dotnet/api/system.runtime.versioning.supportedosplatformattribute
    (Accessed: 11 June 2026).

Microsoft Learn (2025c) 'const (C# Reference)'.
    Available at: https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/const
    (Accessed: 11 June 2026).

Microsoft Learn (2025d) 'File.Exists(String) Method (System.IO)'.
    Available at: https://learn.microsoft.com/en-us/dotnet/api/system.io.file.exists
    (Accessed: 11 June 2026).
*/
