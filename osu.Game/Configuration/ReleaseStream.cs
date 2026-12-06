// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.ComponentModel;

namespace osu.Game.Configuration
{
    public enum ReleaseStream
    {
        Lazer,

        [Description("Tachyon (Unstable)")]
        Tachyon,

        // fork (standard-only): custom stream served from the fork's own releases.
        [Description("Standard (fork)")]
        Standard
    }
}
