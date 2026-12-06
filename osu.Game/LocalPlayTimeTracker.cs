// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.IO;
using System.Text.Json;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Platform;
using osu.Game.Screens.Play;

namespace osu.Game
{
    /// <summary>
    /// fork (standard-only): accumulates the time the local user spends in active gameplay
    /// (<see cref="LocalUserPlayingState.Playing"/> only - breaks, pauses and replay watching don't count)
    /// and persists it to a standalone file in the game storage.
    /// This is intentionally kept out of the realm database and the game config, so the official
    /// client sharing the same data directory is completely unaffected by it.
    /// </summary>
    public partial class LocalPlayTimeTracker : Component
    {
        private const string filename = "local_playtime.json";
        private const double save_interval_seconds = 30;

        /// <summary>
        /// Total locally tracked play time, in seconds.
        /// </summary>
        public readonly Bindable<double> TotalSeconds = new Bindable<double>();

        [Resolved]
        private Storage storage { get; set; } = null!;

        // Can be null when running under a bare OsuGameBase host (tests), which provides no local user play info.
        [Resolved(CanBeNull = true)]
        private ILocalUserPlayInfo? playInfo { get; set; }

        private double unsavedSeconds;

        [BackgroundDependencyLoader]
        private void load()
        {
            TotalSeconds.Value = readTotal();

            if (playInfo != null)
            {
                playInfo.PlayingState.BindValueChanged(e =>
                {
                    if (e.NewValue != LocalUserPlayingState.Playing)
                        save();
                });
            }
        }

        protected override void Update()
        {
            base.Update();

            if (playInfo?.PlayingState.Value != LocalUserPlayingState.Playing)
                return;

            double elapsed = Time.Elapsed / 1000;

            TotalSeconds.Value += elapsed;
            unsavedSeconds += elapsed;

            if (unsavedSeconds >= save_interval_seconds)
                save();
        }

        private double readTotal()
        {
            try
            {
                if (!storage.Exists(filename))
                    return 0;

                using (var stream = storage.GetStream(filename, FileAccess.Read))
                using (var document = JsonDocument.Parse(stream))
                {
                    if (document.RootElement.TryGetProperty("total_seconds", out var total))
                        return total.GetDouble();
                }
            }
            catch (Exception)
            {
                // A corrupt or unreadable file must never break startup; tracking restarts from zero.
            }

            return 0;
        }

        private void save()
        {
            unsavedSeconds = 0;

            try
            {
                using (var stream = storage.GetStream(filename, FileAccess.Write, FileMode.Create))
                using (var writer = new Utf8JsonWriter(stream))
                {
                    writer.WriteStartObject();
                    writer.WriteNumber("total_seconds", TotalSeconds.Value);
                    writer.WriteEndObject();
                }
            }
            catch (Exception)
            {
                // Losing a save is acceptable; crashing the game over it is not.
            }
        }

        protected override void Dispose(bool isDisposing)
        {
            save();
            base.Dispose(isDisposing);
        }
    }
}
