using System;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Lifts.Tow;
using Unity.Mathematics;

namespace Mogul.Simulation.Maintenance
{
    /// <summary>
    /// One built lift of any kind as maintenance sees it (design §1): its id, kind, label, stations and cable, with
    /// the lift's own <c>Start()</c> and <c>Stop()</c>, so the three lift classes stay untouched.
    /// </summary>
    public sealed class MaintainedLift
    {
        /// <summary>How far beside the top station a mechanic stands and parks (m).</summary>
        public const float StandingOffset = 6f;

        private readonly TowLift _tow;
        private readonly ChairLift _chair;
        private readonly DetachableLift _detachable;
        private readonly Mogul.Simulation.Lifts.Gondola.GondolaLift _gondola;
        private readonly Mogul.Simulation.Lifts.CableCar.CableCar _cableCar;

        public MaintainedLift(TowLift lift)
        {
            _tow = lift ?? throw new ArgumentNullException(nameof(lift));
            Id = lift.Id;
            Kind = lift.Type.Id == TowLiftCatalogue.ButtonId ? LiftKind.ButtonLift : LiftKind.TBar;
            TypeName = lift.Type.DisplayName;
            Base = lift.Plan.Request.Base;
            Top = lift.Plan.Request.Top;
        }

        public MaintainedLift(ChairLift lift)
        {
            _chair = lift ?? throw new ArgumentNullException(nameof(lift));
            Id = lift.Id;
            Kind = LiftKind.FixedGripChair;
            TypeName = lift.Type.DisplayName;
            Base = lift.Line.BaseGround;
            Top = lift.Line.TopGround;
        }

        public MaintainedLift(DetachableLift lift)
        {
            _detachable = lift ?? throw new ArgumentNullException(nameof(lift));
            Id = lift.Id;
            Kind = LiftKind.Detachable;
            TypeName = lift.Type.DisplayName;
            Base = lift.Line.BaseGround;
            Top = lift.Line.TopGround;
        }

        public MaintainedLift(Mogul.Simulation.Lifts.Gondola.GondolaLift lift)
        {
            _gondola = lift ?? throw new ArgumentNullException(nameof(lift));
            Id = lift.Id;
            Kind = LiftKind.Gondola;
            TypeName = lift.Type.DisplayName;
            Base = lift.Line.BaseGround;
            Top = lift.Line.TopGround;
        }

        public MaintainedLift(Mogul.Simulation.Lifts.CableCar.CableCar lift)
        {
            _cableCar = lift ?? throw new ArgumentNullException(nameof(lift));
            Id = lift.Id;
            Kind = LiftKind.CableCar;
            TypeName = lift.Type.DisplayName;
            Base = lift.Line.Base;
            Top = lift.Line.Top;
        }

        public int Id { get; }

        public LiftKind Kind { get; }

        /// <summary>The lift type's player-facing name, e.g. "T-bar".</summary>
        public string TypeName { get; }

        /// <summary>The lift's label until lifts get names: "&lt;Type&gt; &lt;id&gt;" (design §5), e.g. "T-bar 3".</summary>
        public string Label => Name ?? TypeName + " " + Id;

        /// <summary>The name a replaced lift kept (game-play-lift-upgrades); null: the label comes from the type and id.</summary>
        [Mogul.Simulation.Saving.NotSaved("Read from the session's LiftUpgrades names, which are saved there.")]
        public string Name { get; internal set; }

        /// <summary>The base station on the map (x, z).</summary>
        public float2 Base { get; }

        /// <summary>The top station on the map (x, z): the end station of a tow lift, the top terminal of a chair.</summary>
        public float2 Top { get; }

        /// <summary>
        /// Where a mechanic stands and parks: <see cref="StandingOffset"/> m beside the top station, on the left of
        /// the line looking uphill (design §3).
        /// </summary>
        public float2 StandingPoint
        {
            get
            {
                var up = Top - Base;
                var dir = math.lengthsq(up) > 1e-6f ? math.normalize(up) : new float2(0f, 1f);
                return Top + new float2(-dir.y, dir.x) * StandingOffset;
            }
        }

        /// <summary>The cable is driven or still coasting to a stop: the lift wears and can break down.</summary>
        public bool IsCableMoving
        {
            get
            {
                if (_tow != null)
                {
                    return _tow.State.Running || _tow.State.Speed > 0f;
                }

                if (_cableCar != null)
                {
                    return _cableCar.State.Running || _cableCar.State.Speed > 0.0;
                }

                if (_gondola != null)
                {
                    return _gondola.State.Running || _gondola.State.Speed > 0f;
                }

                return _chair != null
                    ? _chair.State.Running || _chair.State.Speed > 0f
                    : _detachable.State.Running || _detachable.State.Speed > 0f;
            }
        }

        /// <summary>Whether the drive is switched on.</summary>
        public bool IsDriveOn => _cableCar != null ? _cableCar.State.Running : _tow != null ? _tow.State.Running : _chair != null ? _chair.State.Running : _gondola != null ? _gondola.State.Running : _detachable.State.Running;

        /// <summary>
        /// This lift's wear multiplier: a detachable lift's set line speed factor (lift-speed-control spec "Speed sets
        /// wear"), 1 for every other lift.
        /// </summary>
        public double WearFactor => (_detachable != null ? Mogul.Simulation.Lifts.Detachable.LiftSpeedFactors.Wear(_detachable)
            : _gondola != null ? Mogul.Simulation.Lifts.Detachable.LiftSpeedFactors.Wear(_gondola)
            : _cableCar != null ? Mogul.Simulation.Lifts.Detachable.LiftSpeedFactors.Wear(_cableCar) : 1.0) * Modifiers.WearFactor;

        /// <summary>The lift's fitted upgrades' figures (game-play-lift-upgrades): Heavy-duty sheaves lower the wear.</summary>
        public Mogul.Simulation.Lifts.LiftModifiers Modifiers =>
            _tow?.Modifiers ?? _chair?.Modifiers ?? _detachable?.Modifiers ?? _gondola?.Modifiers ?? _cableCar?.Modifiers
            ?? Mogul.Simulation.Lifts.LiftModifiers.None;

        /// <summary>The lift's own smooth start.</summary>
        public void Start()
        {
            _tow?.Start();
            _chair?.Start();
            _detachable?.Start();
            _gondola?.Start();
            _cableCar?.SetRunning(true);
        }

        /// <summary>The lift's own smooth stop.</summary>
        public void Stop()
        {
            _tow?.Stop();
            _chair?.Stop();
            _detachable?.Stop();
            _gondola?.Stop();
            _cableCar?.SetRunning(false);
        }
    }
}
