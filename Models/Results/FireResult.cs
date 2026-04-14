namespace RetirementCalculator.Models.Results;

public class FireResult
{
    // Coast FIRE metrics
    public bool HasReachedCoastFire { get; set; }
    public int? CoastFireAge { get; set; }
    public decimal RequiredBalanceForCoastFire { get; set; }
    public decimal RequiredRetirementBalanceForCoastFire { get; set; }
    public decimal CoastFireSurplus { get; set; }

    // Full FIRE metrics
    public bool HasReachedFullFire { get; set; }
    public int? FullFireAge { get; set; }
    public decimal RequiredBalanceForFullFire { get; set; }
    public decimal FullFireSurplus { get; set; }

    // Current state
    public decimal CurrentTotalBalance { get; set; }
    public decimal ProjectedRetirementBalance { get; set; }

    // Retirement projection (from retirement age to max age)
    public List<AnnualProjection> YearByYearProjection { get; set; } = new List<AnnualProjection>();
    public decimal TotalLifetimeTaxes { get; set; }
    public decimal AverageEffectiveTaxRate { get; set; }
    public int? PortfolioDepletionAge { get; set; }
}