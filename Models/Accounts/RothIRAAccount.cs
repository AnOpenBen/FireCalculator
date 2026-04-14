namespace RetirementCalculator.Models.Accounts;

public class RothIRAAccount : InvestmentAccount
{
    public decimal ContributionBasis { get; set; }

    public Dictionary<int, decimal> ConversionsByYear { get; set; } = new Dictionary<int, decimal>();

    public decimal Earnings => Balance - ContributionBasis - ConversionsByYear.Values.Sum();

    public override decimal CalculateTaxOnWithdrawal(decimal amount, int age, int year)
    {
        // Roth withdrawals are generally tax-free
        // Penalty calculation would be handled separately if needed
        return 0;
    }

    public override bool CanWithdraw(decimal amount, int age)
    {
        return Balance >= amount;
    }

    public decimal GetAvailableContributions()
    {
        return ContributionBasis;
    }

    public decimal GetAvailableConversions(int currentAge, int currentYear)
    {
        decimal available = 0;

        // Can withdraw conversions after 5 years or age 59.5
        foreach (var conversion in ConversionsByYear) {
            var conversionYear = conversion.Key;
            var conversionAmount = conversion.Value;

            if (currentAge >= 59.5m || currentYear - conversionYear >= 5) {
                available += conversionAmount;
            }
        }

        return Math.Min(available, Balance - ContributionBasis);
    }

    public void WithdrawContributions(decimal amount)
    {
        if (amount > ContributionBasis)
            throw new InvalidOperationException("Insufficient contribution basis in Roth IRA");

        Balance -= amount;
        ContributionBasis -= amount;
    }

    public void WithdrawConversions(decimal amount, int currentAge, int currentYear)
    {
        var remaining = amount;

        // Withdraw from oldest conversions first (FIFO)
        var sortedConversions = ConversionsByYear.OrderBy(kvp => kvp.Key).ToList();

        foreach (var conversion in sortedConversions) {
            if (remaining <= 0) break;

            var conversionYear = conversion.Key;
            var conversionAmount = conversion.Value;

            // Check if eligible (5-year rule or age 59.5+)
            if (currentAge >= 59.5m || currentYear - conversionYear >= 5) {
                var toWithdraw = Math.Min(remaining, conversionAmount);
                ConversionsByYear[conversionYear] -= toWithdraw;

                if (ConversionsByYear[conversionYear] <= 0)
                    ConversionsByYear.Remove(conversionYear);

                Balance -= toWithdraw;
                remaining -= toWithdraw;
            }
        }

        if (remaining > 0)
            throw new InvalidOperationException("Insufficient eligible conversions in Roth IRA");
    }

    public void WithdrawEarnings(decimal amount, int age)
    {
        // Earnings can be withdrawn tax-free at 59.5+
        if (age < 59.5m)
            throw new InvalidOperationException("Cannot withdraw Roth earnings before age 59.5");

        if (amount > Earnings)
            throw new InvalidOperationException("Insufficient earnings in Roth IRA");

        Balance -= amount;
    }
}