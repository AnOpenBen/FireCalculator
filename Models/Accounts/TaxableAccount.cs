namespace RetirementCalculator.Models.Accounts;

public class TaxableAccount : InvestmentAccount
{
    public decimal CostBasis { get; set; }

    public decimal UnrealizedGains => Balance - CostBasis;

    public decimal GainRatio => Balance > 0 ? UnrealizedGains / Balance : 0;

    public override decimal CalculateTaxOnWithdrawal(decimal amount, int age, int year)
    {
        // Tax is calculated externally by TaxCalculator
        // This returns the capital gains portion that will be taxed
        return amount * GainRatio;
    }

    public override bool CanWithdraw(decimal amount, int age)
    {
        return Balance >= amount;
    }

    public void Withdraw(decimal amount)
    {
        if (amount > Balance)
            throw new InvalidOperationException("Insufficient balance in taxable account");

        // Proportionally reduce cost basis
        var proportionalBasis = amount / Balance * CostBasis;

        Balance -= amount;
        CostBasis -= proportionalBasis;
    }

    public override void ApplyGrowth(decimal growthRate)
    {
        // Cost basis stays the same, only balance grows
        base.ApplyGrowth(growthRate);
    }
}