namespace RetirementCalculator.Models.Configuration;

public class RetirementConfiguration
{
    public AccountBalances Accounts { get; set; } = new AccountBalances();
    public PersonalInfo Personal { get; set; } = new PersonalInfo();
    public FinancialAssumptions Financial { get; set; } = new FinancialAssumptions();

    // Option 1: Reference tax files (recommended)
    public string? FederalTaxFile { get; set; }
    public string? StateTaxFile { get; set; }

    // Option 2: Inline tax brackets (backward compatibility)
    public TaxBrackets? TaxBrackets { get; set; }
    public StateTaxBrackets? StateTaxBrackets { get; set; }
}

public class AccountBalances
{
    public decimal Balance401k { get; set; }
    public decimal BalanceRothIRA { get; set; }
    public decimal RothContributionBasis { get; set; }
    public decimal BalanceTaxable { get; set; }
    public decimal TaxableCostBasis { get; set; }
}

public class PersonalInfo
{
    public int CurrentAge { get; set; }
    public int TargetRetirementAge { get; set; }
}

public class FinancialAssumptions
{
    public decimal TargetAnnualSpending { get; set; }
    public decimal ExpectedGrowthRate { get; set; }
    public decimal InflationRate { get; set; }
    public decimal AnnualContribution401k { get; set; }
    public decimal AnnualContributionRothIRA { get; set; }
    public decimal AnnualContributionTaxable { get; set; }

    // Yearly compounding growth rate applied to each contribution (e.g. 0.03 = +3%/yr)
    // to model paycheck and IRS contribution limit increases.
    public decimal AnnualContribution401kIncrease { get; set; }
    public decimal AnnualContributionRothIRAIncrease { get; set; }
    public decimal AnnualContributionTaxableIncrease { get; set; }

    public int MaxProjectionAge { get; set; }
}