using System;
using Mogul.Simulation.Session;

namespace Mogul.Simulation.Economy.ResortValue
{
    /// <summary>What the UI reads of the resort value (game-resort-value design §8).</summary>
    public interface IResortValueView
    {
        /// <summary>The latest calculation; never null.</summary>
        ResortValueResult Result { get; }

        /// <summary>What drives a factor's score now, for the panel's explanation; null when the factor is not available.</summary>
        string Describe(ResortFactor factor);

        /// <summary>Raised after the value was recomputed.</summary>
        event Action Changed;
    }

    /// <summary>
    /// Owns the resort value of one game (resort-value.md §8). It registers the providers whose systems exist (lifts,
    /// apartments, services) and recomputes after a resort change, debounced to once per simulation step. A change
    /// is <see cref="MarkResortChanged"/> or a different resort signature (lifts and whether they run, beds, ski schools
    /// and instructors, service buildings, the day-pass price), checked every step, so every build path counts
    /// without each raising its own event.
    /// </summary>
    public sealed class ResortValueService : IResortValueView
    {
        private readonly GameSession _session;
        private readonly PeakDemand _peak;
        private ResortValueCalculator _calculator;
        private ResortValueResult _result;
        private bool _dirty = true;
        private long _signature = long.MinValue;

        public ResortValueService(GameSession session)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _peak = new PeakDemand(Tuning.PeakHistoryDays);
        }

        public ResortValueTuning Tuning => _session.ResortValueTuning;

        /// <summary>The calculator with this game's providers (rebuilt when the tuning object is replaced).</summary>
        public ResortValueCalculator Calculator
        {
            get
            {
                if (_calculator == null || _calculator.Tuning != Tuning)
                {
                    _calculator = new ResortValueCalculator(Tuning);
                    _calculator.Register(new LiftServiceProvider(new LiftRegistrySupply(_session.Lifts)));
                    _calculator.Register(new AccommodationProvider(new ApartmentBedSource(_session.Apartments)));
                    _calculator.Register(new ServicesProvider(new SessionServiceSource(_session.SkiSchools, _session.ServiceBuildings)));
                    _dirty = true;
                }

                return _calculator;
            }
        }

        /// <summary>The observed daily peaks the visitor simulation will record (none yet).</summary>
        public PeakDemand Peak => _peak;

        public ResortValueResult Result
        {
            get
            {
                if (_result == null)
                {
                    Recompute();
                }

                return _result;
            }
        }

        public event Action Changed;

        /// <summary>The reputation D is estimated with (the previous night's).</summary>
        public float ReputationForDemand => Tuning.StartReputation;

        /// <summary>Registers a provider for a factor whose system now exists (or a test double); recomputes on the next step.</summary>
        public void Register(IResortFactorProvider provider)
        {
            Calculator.Register(provider);
            _dirty = true;
        }

        /// <summary>The resort changed in a way the signature may not see; recomputed on the next step.</summary>
        public void MarkResortChanged() => _dirty = true;

        /// <summary>One simulation step: recomputes when the resort changed since the last step.</summary>
        public void Step(long fromGameSeconds, long toGameSeconds)
        {
            var signature = Signature();
            if (signature != _signature)
            {
                _signature = signature;
                _dirty = true;
            }

            if (_dirty)
            {
                Recompute();
            }
        }

        /// <summary>Recomputes now and raises <see cref="Changed"/>.</summary>
        public ResortValueResult Recompute()
        {
            var calculator = Calculator;
            var beds = new ApartmentBedSource(_session.Apartments).Beds().Total;
            _result = calculator.Compute(_peak.Compute(Tuning, ReputationForDemand, beds));
            _dirty = false;
            Changed?.Invoke();
            return _result;
        }

        public string Describe(ResortFactor factor)
        {
            var provider = Calculator.Provider(factor);
            if (provider == null || !provider.IsAvailable)
            {
                return null;
            }

            if (_result == null)
            {
                Recompute();
            }

            return provider.Describe();
        }

        private long Signature()
        {
            unchecked
            {
                long h = 17;
                var lifts = _session.Lifts;
                foreach (var l in lifts.TowLifts)
                {
                    h = h * 31 + l.Id * 2 + (l.State.Running ? 1 : 0);
                    h = h * 31 + (long)(l.Capacity * 10f);
                }

                foreach (var l in lifts.ChairLifts)
                {
                    h = h * 31 + 1000 + l.Id * 2 + (l.State.Running ? 1 : 0);
                    h = h * 31 + (long)(l.Capacity * 10f);
                }

                foreach (var l in lifts.DetachableLifts)
                {
                    h = h * 31 + 2000 + l.Id * 2 + (l.State.Running ? 1 : 0);
                    h = h * 31 + (long)(l.Capacity * 10f);
                }

                h = h * 31 + _session.Apartments.Count;
                h = h * 31 + _session.ServiceBuildings.All.Count;
                h = h * 31 + _session.SkiSchools.Count;
                foreach (var school in _session.SkiSchools.All)
                {
                    h = h * 31 + school.Instructors;
                }

                h = h * 31 + _session.PassPrices.Get(PassPrices.OneDayId);
                return h;
            }
        }
    }
}
