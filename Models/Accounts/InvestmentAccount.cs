namespace RetirementCalculator.Models.Accounts;

public abstract class InvestmentAccount
{
    public decimal Balance { get; set; }

    public abstract decimal CalculateTaxOnWithdrawal(decimal amount, int age, int year);

    public abstract bool CanWithdraw(decimal amount, int age);

    public virtual void ApplyGrowth(decimal growthRate)
    {
        Balance *= 1 + growthRate;
    }

    public decimal ProjectGrowth(int years, decimal growthRate)
    {
        return Balance * (decimal)Math.Pow((double)(1 + growthRate), years);
    }
}