namespace RetirementCalculator.Models.Results;

public class WithdrawalPlan
{
    public decimal FromTaxable { get; set; }
    public decimal FromRothContributions { get; set; }
    public decimal FromRothConversions { get; set; }
    public decimal FromRothEarnings { get; set; }
    public decimal From401k { get; set; }
    public decimal TotalWithdrawal { get; set; }
    public decimal CapitalGains { get; set; }
    public decimal OrdinaryIncome { get; set; }
    public decimal FederalTax { get; set; }
    public decimal StateTax { get; set; }
    public decimal TotalTax { get; set; }
}