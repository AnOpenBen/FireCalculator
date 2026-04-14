namespace RetirementCalculator.Models.Results;

public class AnnualTaxLiability
{
    public int Year { get; set; }
    public int Age { get; set; }
    public decimal OrdinaryIncome { get; set; }
    public decimal CapitalGains { get; set; }
    public decimal TotalTax { get; set; }
    public Dictionary<string, decimal> WithdrawalsByAccount { get; set; } = new Dictionary<string, decimal>();
}