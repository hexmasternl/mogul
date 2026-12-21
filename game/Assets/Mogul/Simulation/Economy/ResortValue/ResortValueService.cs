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

        /// <summary>The reputation, its label and trend.</summary>
        IReputationView Reputation { get; }

        /// <summary>Raised after the value was recomputed or the reputation changed.</summary>
        event Action Changed;
    }

    /// <summary>
    /// Owns the resort value of one game (resort-value.md §8). It registers the providers of everything the player can
    /// build (Terrain and Value for money over the slopes, Lift service, Food &amp; drink over the venues, Accommodation
    /// over apartments, lodging and hotels, Services), each following the game's available features, and recomputes
    /// after a resort change, debounced to once per simulation step. A change is <see cref="MarkResortChanged"/> (also
    /// raised when a feature becomes available) or a different resort signature (lifts and whether they run, beds, ski
    /// schools and instructors, service buildings, the day-pass price, slopes, hotel rooms and venue seats), checked
    /// every step, so every build path counts without each raising its own event.
    /// </summary>
    public sealed class ResortValueService : IResortValueView, INightTick
    {
[Mogul.Simulation.Saving.NotSaved("The session that owns this service.")]
        private readonly GameSession _session;

        [Mogul.Simulation.Saving.NotSaved("No visitor simulation records daily peaks yet; save the window once one does.")]
        private readonly PeakDemand _peak;

        [Mogul.Simulation.Saving.NotSaved("Built from the tuning and the session's registries.")]
        private ResortValueCalculator _calculator;

        [Mogul.Simulation.Saving.NotSaved("Derived from the resort state; recomputed after a load.")]
        private ResortValueResult _result;

        private Reputation _reputation;
        private EarlyLeaveRule _earlyLeave;

        /// <summary>The day ratings recorded since the last night (saved from format 28, game-play-guest-reviews).</summary>
        private double _ratingSum;

        private int _ratedVisitors;

        [Mogul.Simulation.Saving.NotSaved("Recalculation bookkeeping; a loaded game recomputes on its first step.")]
        private bool _dirty = true;

        [Mogul.Simulation.Saving.NotSaved("Recalculation bookkeeping, derived from the resort state.")]
        private long _signature = long.MinValue;

        public ResortValueService(GameSession session)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _peak = new PeakDemand(Tuning.PeakHistoryDays);
            _reputation = new Reputation(Tuning);
            _earlyLeave = new EarlyLeaveRule(Tuning);
        }

        /// <summary>The reputation (saved).</summary>
        public Reputation Reputation => _reputation;

        IReputationView IResortValueView.Reputation => _reputation;

        /// <summary>The early-leave rule and its per-segment low-appeal counters (saved).</summary>
        public EarlyLeaveRule EarlyLeave => _earlyLeave;

        /// <summary>Nights run so far in this session (by the calendar or Advance night).</summary>
        [Mogul.Simulation.Saving.NotSaved("A per-session statistic for tests and debugging.")]
        public int NightsRun { get; private set; }

        public ResortValueTuning Tuning => _session.ResortValueTuning;

        /// <summary>The calculator with this game's providers (rebuilt when the tuning object is replaced).</summary>
        public ResortValueCalculator Calculator
        {
            get
            {
                if (_calculator == null || _calculator.Tuning != Tuning)
                {
                    _calculator = new ResortValueCalculator(Tuning);
                    var features = _session.Features;
                    var pistes = new SessionPisteSource(_session.SlopeNetwork);
                    var lifts = new LiftRegistrySupply(_session.Lifts, ClosedForHours);
                    _calculator.Register(new LiftServiceProvider(lifts, () => _session.Visitors?.QueueStats.AverageWaitYesterday, features));
                    _calculator.Register(new AccommodationProvider(Beds(), features));
                    _calculator.Register(new TerrainProvider(pistes, features));
                    _calculator.Register(new ValueForMoneyProvider(pistes, lifts, new PassPriceSource(_session.PassPrices), features));
                    _calculator.Register(new FoodAndDrinkProvider(new SessionSeatSource(_session.Venues), features, _session.Research.IsUnlocked));
                    _calculator.Register(new ServicesProvider(new SessionServiceSource(_session.SkiSchools, _session.ServiceBuildings, _session.SkiGardens, _session.Retail, _session.ParkingLots,
                        _session.AmenityChecklist) { LiftAccess = _session.LiftAccessPercent }, features));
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

        /// <summary>
        /// The last computed result without computing one; null before the first computation. For readers that run
        /// mid-build or while paused (the achievement checks), where a computation would cache a result until the next step.
        /// </summary>
        public ResortValueResult LastResult => _result;

        public event Action Changed;

        /// <summary>The reputation D is estimated with (the previous night's).</summary>
        public float ReputationForDemand => (float)_reputation.Value;

        /// <summary>The day ratings recorded since the last night: their sum and number (saved, so a mid-day load changes no night).</summary>
        public double PendingRatingSum => _ratingSum;

        public int PendingRatedVisitors => _ratedVisitors;

        /// <summary>The target tonight's update would move the reputation towards, with the ratings recorded so far.</summary>
        public double TonightsTarget => _reputation.Target(Result.Value, _ratedVisitors > 0 ? _ratingSum / _ratedVisitors : 0.0, _ratedVisitors);

        /// <summary>The visitor simulation's day ratings (0–100) for tonight's update; cleared after each night.</summary>
        public void RecordDayRating(double rating)
        {
            _ratingSum += rating;
            _ratedVisitors++;
        }

        /// <summary>
        /// The night (resort-value.md §6): recomputes everything, updates the reputation from the value and the day's
        /// ratings, counts the low-appeal nights, then raises <see cref="Changed"/>.
        /// </summary>
        /// <summary>The reputation points to take off after each night's move (the ski patrol's slow rescues); none when null.</summary>
        [field: Mogul.Simulation.Saving.NotSaved("Wired by the session; the pending rescues are saved with the rescue system.")]
        public Func<double> NightPenalty { get; set; }

        public void Night()
        {
            var result = Recompute(false);
            var mean = _ratedVisitors > 0 ? _ratingSum / _ratedVisitors : 0.0;
            _reputation.Night(result.Value, mean, _ratedVisitors);
            if (NightPenalty != null)
            {
                _reputation.ApplyPenalty(NightPenalty()); // slow rescues, after the nightly move (game-play-ski-patrol-rescue design §6)
            }

            _earlyLeave.RecordNight(result);
            _ratingSum = 0;
            _ratedVisitors = 0;
            NightsRun++;
            _dirty = true; // D follows the new reputation from the next step
            Changed?.Invoke();
        }

        /// <summary>Restores the saved reputation, its ring and the low-appeal counters (save format 7).</summary>
        public void Restore(double reputation, double[] history, int[] lowAppealNights)
        {
            _reputation.Restore(reputation, history);
            _earlyLeave.Restore(lowAppealNights);
            _dirty = true;
        }

        /// <summary>Restores the day ratings recorded since the last night (format 28; an older save has none).</summary>
        public void RestoreDayRatings(double sum, int count)
        {
            _ratedVisitors = Math.Max(0, count);
            _ratingSum = _ratedVisitors > 0 ? sum : 0.0;
        }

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
            var nights = Mogul.Simulation.Time.GameCalendar.DayIndexAt(toGameSeconds) - Mogul.Simulation.Time.GameCalendar.DayIndexAt(fromGameSeconds);
            for (var i = 0; i < nights && i < 7; i++)
            {
                Night();
            }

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
        public ResortValueResult Recompute() => Recompute(true);

        private ResortValueResult Recompute(bool raise)
        {
            var calculator = Calculator;
            var beds = Beds().Beds().Total;
            _result = calculator.Compute(_peak.Compute(Tuning, ReputationForDemand, beds));
            _dirty = false;
            if (raise)
            {
                Changed?.Invoke();
            }

            return _result;
        }

        /// <summary>The beds Accommodation and the peak demand read: apartments, lodging and hotels.</summary>
        private SessionBedSource Beds() => new SessionBedSource(_session.Apartments, _session.Lodging, _session.Hotels);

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

        /// <summary>A lift that only stands still outside the lift hours still counts for Lift service.</summary>
        private bool ClosedForHours(int liftId) =>
            _session.OperatingStateOf(liftId) == Mogul.Simulation.Visitors.LiftOperatingState.ClosedForHours;

        private long Signature()
        {
            unchecked
            {
                long h = 17;
                var lifts = _session.Lifts;
                foreach (var l in lifts.TowLifts)
                {
                    h = h * 31 + l.Id * 2 + (l.State.Running || ClosedForHours(l.Id) ? 1 : 0);
                    h = h * 31 + (long)(l.Capacity * 10f);
                }

                foreach (var l in lifts.ChairLifts)
                {
                    h = h * 31 + 1000 + l.Id * 2 + (l.State.Running || ClosedForHours(l.Id) ? 1 : 0);
                    h = h * 31 + (long)(l.Capacity * 10f);
                }

                foreach (var l in lifts.DetachableLifts)
                {
                    h = h * 31 + 2000 + l.Id * 2 + (l.State.Running || ClosedForHours(l.Id) ? 1 : 0);
                    h = h * 31 + (long)(l.Capacity * 10f);
                }

                h = h * 31 + _session.Apartments.Count;
                h = h * 31 + _session.Lodging.Count;
                h = h * 31 + _session.Amenities.Count;
                h = h * 31 + _session.ServiceBuildings.All.Count;
                h = h * 31 + _session.ParkingLots.Count;
                h = h * 31 + _session.Shuttle.Stops.Count; // Lift access (game-play-parking-roads-shuttle)
                h = h * 31 + _session.Shuttle.Lines.Count;
                h = h * 31 + _session.Hotels.All.Count;
                h = h * 31 + _session.SkiSchools.Count;
                foreach (var school in _session.SkiSchools.All)
                {
                    h = h * 31 + school.Instructors;
                }

                h = h * 31 + _session.PassPrices.Get(PassPrices.OneDayId);
                h = h * 31 + _session.SlopeNetwork.Slopes.Count;
                foreach (var slope in _session.SlopeNetwork.Slopes)
                {
                    h = h * 31 + (long)(slope.Length * 10f);
                    h = h * 31 + (int)slope.Colour;
                }

                h = h * 31 + _session.Hotels.Count;
                foreach (var hotel in _session.Hotels.All)
                {
                    h = h * 31 + hotel.Rooms;
                }

                h = h * 31 + _session.Venues.Count;
                foreach (var venue in _session.Venues.All)
                {
                    h = h * 31 + venue.Seats;
                }

                return h;
            }
        }
    }
}
