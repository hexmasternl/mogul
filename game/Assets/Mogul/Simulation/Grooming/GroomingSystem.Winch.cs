namespace Mogul.Simulation.Grooming
{
    /// <summary>Why a winch groomer conversion was refused, or that it was done.</summary>
    public enum WinchConversionResult
    {
        Converted,
        NotInvented,
        NoSuchGroomer,
        AlreadyWinch,
        NotAtGarage,
        NotEnoughMoney,
    }

    /// <summary>Converting a standard groomer to a winch groomer (slope-grooming "Converting to a winch groomer").</summary>
    public sealed partial class GroomingSystem
    {
        /// <summary>Whether the winch groomer research is invented.</summary>
        public bool WinchInvented => _session.Research.IsInvented(GroomingRules.WinchResearchId);

        /// <summary>What groomer <paramref name="index"/> of garage <paramref name="garageId"/> does now, and on which slope.</summary>
        public GroomerActivity ActivityOf(int garageId, int index, out int slopeId)
        {
            slopeId = 0;
            var route = CurrentRun?.RouteOf(garageId, index);
            return route == null ? GroomerActivity.AtGarage : route.ActivityAt(_session.Calendar.GameSeconds, out slopeId);
        }

        /// <summary>Whether the conversion would be accepted now (without charging).</summary>
        public WinchConversionResult CanConvert(int garageId, int index)
        {
            if (!WinchInvented)
            {
                return WinchConversionResult.NotInvented;
            }

            var groomers = GroomersAt(garageId);
            if (index < 0 || index >= groomers.Count)
            {
                return WinchConversionResult.NoSuchGroomer;
            }

            if (groomers[index].Kind == GroomerKind.Winch)
            {
                return WinchConversionResult.AlreadyWinch;
            }

            if (ActivityOf(garageId, index, out _) != GroomerActivity.AtGarage)
            {
                return WinchConversionResult.NotAtGarage;
            }

            return _session.Ledger.SpendableTaler < GroomingRules.WinchConversionTaler
                ? WinchConversionResult.NotEnoughMoney
                : WinchConversionResult.Converted;
        }

        /// <summary>Converts the groomer for Tl 40,000 when allowed; one-way and at once. Anything else changes nothing.</summary>
        public WinchConversionResult ConvertToWinch(int garageId, int index)
        {
            var check = CanConvert(garageId, index);
            if (check != WinchConversionResult.Converted)
            {
                return check;
            }

            _session.Ledger.Book(GroomingRules.WinchConversionTaler, Mogul.Simulation.Economy.Finance.FinanceCategory.Construction,
                new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.ServiceBuilding, garageId));
            _kinds[(garageId, index)] = GroomerKind.Winch;
            return WinchConversionResult.Converted;
        }
    }
}
