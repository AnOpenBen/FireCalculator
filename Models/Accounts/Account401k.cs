namespace RetirementCalculator.Models.Accounts;

public class Account401k : InvestmentAccount
{
    public override decimal CalculateTaxOnWithdrawal(decimal amount, int age, int year)
    {
        // All 401k withdrawals are taxed as ordinary income
        // This returns the amount that will be taxed (the full withdrawal)
        // Actual tax calculation happens in TaxCalculator
        return amount;
    }

    public override bool CanWithdraw(decimal amount, int age)
    {
        // Can withdraw at 59.5+ without penalty
        // Before 59.5, there's typically a 10% penalty (not modeled in this simple version)
        return Balance >= amount;
    }

    public bool ShouldWithdraw(int age)
    {
        // Generally should only withdraw at 59.5+ unless forced by RMD
        return age >= 59.5m;
    }

    public void Withdraw(decimal amount, int age)
    {
        if (amount > Balance)
            throw new InvalidOperationException("Insufficient balance in 401k account");

        if (age < 59.5m) {
            // Warning: early withdrawal penalty may apply
            // In a real implementation, might want to track penalties
        }

        Balance -= amount;
    }
}