namespace RetirementCalculator.Models.Results;

public class AnnualProjection
{
    public int Year { get; set; }
    public int Age { get; set; }
    public decimal Balance401k { get; set; }
    public decimal BalanceRoth { get; set; }
    public decimal BalanceTaxable { get; set; }
    public decimal TotalBalance { get; set; }
    public decimal Withdrawal { get; set; }
    public decimal Tax { get; set; }
    public decimal InflationAdjustedSpending { get; set; }
    public bool IsRMDYear { get; set; }
    public decimal RMDAmount { get; set; }
}