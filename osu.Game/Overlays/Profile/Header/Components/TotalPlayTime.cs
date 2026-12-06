// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Cursor;
using osu.Framework.Localisation;
using osu.Game.Graphics;
using osu.Game.Graphics.Sprites;
using osu.Game.Resources.Localisation.Web;

namespace osu.Game.Overlays.Profile.Header.Components
{
    public partial class TotalPlayTime : CompositeDrawable, IHasTooltip
    {
        public readonly Bindable<UserProfileData?> User = new Bindable<UserProfileData?>();

        // fork (standard-only): locally tracked play time, shown next to the official total.
        [Resolved(CanBeNull = true)]
        private LocalPlayTimeTracker? localPlayTime { get; set; }

        private OsuSpriteText officialText = null!;
        private OsuSpriteText localText = null!;

        public LocalisableString TooltipText { get; private set; }

        public TotalPlayTime()
        {
            AutoSizeAxes = Axes.Both;
        }

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider colourProvider, OsuColour colours)
        {
            // fork (standard-only): this display no longer uses ProfileValueDisplay, because the
            // locally tracked suffix needs its own colour, which a single sprite text cannot do.
            // The layout mirrors ProfileValueDisplay (title, value, 140px minimum width).
            InternalChild = new FillFlowContainer
            {
                Direction = FillDirection.Vertical,
                AutoSizeAxes = Axes.Both,
                Children = new Drawable[]
                {
                    new OsuSpriteText
                    {
                        Font = OsuFont.GetFont(size: 12),
                        Text = UsersStrings.ShowStatsPlayTime,
                        Colour = colourProvider.Content1,
                    },
                    new FillFlowContainer
                    {
                        Direction = FillDirection.Horizontal,
                        AutoSizeAxes = Axes.Both,
                        Children = new Drawable[]
                        {
                            officialText = new OsuSpriteText
                            {
                                Font = OsuFont.GetFont(size: 16, weight: FontWeight.Light),
                                Colour = colourProvider.Content2,
                            },
                            localText = new OsuSpriteText
                            {
                                Font = OsuFont.GetFont(size: 16, weight: FontWeight.Light),
                                // Official palette red (OsuColour.Red1, #ff6666).
                                Colour = colours.Red1,
                            },
                        }
                    },
                    new Container
                    {
                        Width = 140,
                    }
                }
            };

            User.BindValueChanged(updateTime, true);
        }

        private void updateTime(ValueChangedEvent<UserProfileData?> user)
        {
            var playTime = TimeSpan.FromSeconds(user.NewValue?.User.Statistics.PlayTime ?? 0);

            int totalMinutes = (int)Math.Floor(playTime.TotalMinutes);
            int totalHours = (int)Math.Round(playTime.TotalHours);

            // fork (standard-only): unified hours-only display, e.g. "111h + 222h".
            // The official total only grows through scores submitted from official builds,
            // so the time tracked locally by this client is appended in red.
            officialText.Text = $"{(int)Math.Floor(playTime.TotalHours)}h";
            localText.Text = string.Empty;

            if (localPlayTime != null && localPlayTime.TotalSeconds.Value >= 60)
            {
                var localTime = TimeSpan.FromSeconds(localPlayTime.TotalSeconds.Value);
                localText.Text = $" + {(int)Math.Floor(localTime.TotalHours)}h";
            }

            TooltipText = totalHours < 2
                ? CommonStrings.CountMinutes(totalMinutes)
                : CommonStrings.CountHours(totalHours);
        }
    }
}
