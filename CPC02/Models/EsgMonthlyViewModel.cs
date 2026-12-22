using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace CPC02.Models
{
    public sealed class EsgMonthlyViewModel
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public bool HasSearched { get; set; }
        public decimal? MonthlyExtinguisherTons { get; set; }
        public decimal? MonthlyExtinguisherTonCo2e { get; set; }
        public decimal? MonthlyElectricityTonCo2e => MonthlyElectricityCarbonPeriod / 1000m;
        public decimal MonthlyTotalTonCo2e => (TotalTonCo2e ?? 0m) + (MonthlyExtinguisherTonCo2e ?? 0m)
            + (MonthlyWd40Tons ?? 0m) + (MonthlyElectricityTonCo2e ?? 0m);
        public decimal MonthlyOfficialCarLiters { get; set; }
        public decimal? MonthlyElectricityCarbonPeriod { get; set; }
        public decimal? MonthlyWd40Grams { get; set; }
        public decimal? MonthlyWd40Tons => MonthlyWd40Grams / 1000000m;
        public List<MonthlyRefrigerantRow> Rows { get; set; } = new List<MonthlyRefrigerantRow>();

        public decimal? TotalTonCo2e => Rows.Count > 0 && Rows.All(row => row.MonthlyTonCo2e.HasValue)
            ? Rows.Sum(row => row.MonthlyTonCo2e) : null;
    }

    public sealed class MonthlyRefrigerantRow
    {
        internal static readonly IReadOnlyDictionary<string, int> GwpByCode = new Dictionary<string, int>
        {
            { "R-32", 677 },
            { "R-134A", 1300 },
            { "R-410A", 1924 },
            { "R-407C", 1624 },
            { "R-404A", 394 }
        };

        public string Code { get; set; }
        public string Factory { get; set; }
        public decimal? ChargeKg { get; set; }
        public string AnnualRateText { get; set; }
        public int Gwp => GwpByCode[Code];

        public decimal? MonthlyLeakKg
        {
            get
            {
                var rateText = (AnnualRateText ?? "").Trim();
                if (rateText.EndsWith("%", System.StringComparison.Ordinal))
                    rateText = rateText.Substring(0, rateText.Length - 1).TrimEnd();

                decimal annualPercent;
                if (!ChargeKg.HasValue || ChargeKg.Value < 0m
                    || !decimal.TryParse(rateText, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out annualPercent)
                    || annualPercent > 100m)
                    return null;

                // The source has one equipment record per row and no operating-period fields.
                const decimal equipmentCount = 1m;
                const decimal annualTimeFraction = 1m;
                return ChargeKg.Value * equipmentCount * (annualPercent / 100m) * annualTimeFraction / 12m;
            }
        }

        public decimal? MonthlyTonCo2e => MonthlyLeakKg * Gwp / 1000m;
    }
}
