namespace RetirementCalculator.Models.Configuration;

public class TaxBrackets
{
    public string FilingStatus { get; set; } = "";
    public decimal StandardDeduction { get; set; }
    public List<TaxBracket> OrdinaryIncome { get; set; } = new List<TaxBracket>();
    public List<TaxBracket> CapitalGains { get; set; } = new List<TaxBracket>();
}

public class StateTaxBrackets
{
    public string StateName { get; set; } = "";
    public decimal StandardDeduction { get; set; }
    public List<TaxBracket> OrdinaryIncome { get; set; } = new List<TaxBracket>();
    public List<TaxBracket> CapitalGains { get; set; } = new List<TaxBracket>();
}