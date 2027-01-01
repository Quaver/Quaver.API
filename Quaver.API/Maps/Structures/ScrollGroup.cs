using System;
using System.Collections.Generic;
using System.Linq;
using MoonSharp.Interpreter;
using Quaver.API.Helpers;
using YamlDotNet.Serialization;

namespace Quaver.API.Maps.Structures
{
    /// <summary>
    ///     When a <see cref="HitObjectInfo"/> is added to this group,
    ///     it will go through the following <see cref="ScrollVelocities"/> instead of the default one
    ///     (<see cref="Qua.SliderVelocities"/>)
    /// </summary>
    [MoonSharpUserData]
    public class ScrollGroup : TimingGroup
    {
        public float InitialScrollVelocity { get; [MoonSharpHidden] set; }

        public List<SliderVelocityInfo> ScrollVelocities { get; [MoonSharpHidden] set; } =
            new List<SliderVelocityInfo>();

        /// <summary>
        ///     Scroll Speed Factor .qua data
        /// </summary>
        public List<ScrollSpeedFactorInfo> ScrollSpeedFactors { get; [MoonSharpHidden] set; } =
            new List<ScrollSpeedFactorInfo>();

        public SliderVelocityInfo GetScrollVelocityAt(double time)
        {
            return ScrollVelocities.AtTime((float)time);
        }

        public ScrollSpeedFactorInfo GetScrollSpeedFactorAt(double time)
        {
            return ScrollSpeedFactors.AtTime((float)time);
        }

        /// <summary>
        /// </summary>
        /// <param name="other"></param>
        /// <returns></returns>
        protected bool Equals(ScrollGroup other)
        {
            return base.Equals(other) && InitialScrollVelocity.Equals(other.InitialScrollVelocity) &&
                   ScrollVelocities.SequenceEqual(other.ScrollVelocities, SliderVelocityInfo.ByValueComparer) &&
                   ScrollSpeedFactors.SequenceEqual(other.ScrollSpeedFactors, ScrollSpeedFactorInfo.ByValueComparer);
        }

        /// <summary>
        /// </summary>
        /// <param name="obj"></param>
        /// <returns></returns>
        public override bool Equals(object obj)
        {
            if (obj is null) return false;
            if (ReferenceEquals(this, obj)) return true;
            if (obj.GetType() != GetType()) return false;
            return Equals((ScrollGroup)obj);
        }

        /// <summary>
        /// </summary>
        /// <returns></returns>
        public override int GetHashCode()
        {
            var hashCode = new HashCode();
            hashCode.Add(base.GetHashCode());
            hashCode.Add(InitialScrollVelocity);

            if (ScrollVelocities != null)
                foreach (var sv in ScrollVelocities)
                    hashCode.Add(sv, SliderVelocityInfo.ByValueComparer);

            if (ScrollSpeedFactors != null)
                foreach (var ssf in ScrollSpeedFactors)
                    hashCode.Add(ssf, ScrollSpeedFactorInfo.ByValueComparer);

            return hashCode.ToHashCode();
        }
    }
}