using RetirementCalculator.Models.Accounts;
using RetirementCalculator.Models.Configuration;
using RetirementCalculator.Models.Results;
using RetirementCalculator.Services.Calculators;
using RetirementCalculator.Services.Withdrawal;

namespace RetirementCalculator.Services.Projection;

public class ProjectionEngine : IProjectionEngine
{
    private readonly IRMDCalculator _rmdCalculator;
    private readonly ITaxCalculator _taxCalculator;
    private readonly IWithdrawalStrategy _withdrawalStrategy;

    public ProjectionEngine(IWithdrawalStrategy withdrawalStrategy, IRMDCalculator rmdCalculator, ITaxCalculator taxCalculator)
    {
        _withdrawalStrategy = withdrawalStrategy;
        _rmdCalculator = rmdCalculator;
        _taxCalculator = taxCalculator;
    }

    public List<AnnualProjection> ProjectRetirement(
        RetirementConfiguration config,
        int startAge,
        int endAge,
        decimal starting401kBalance,
        decimal startingRothBalance,
        decimal startingTaxableBalance)
    {
        var projections = new List<AnnualProjection>();

        // Initialize accounts
        var account401k = new Account401k {
            Balance = starting401kBalance,
        };
        var rothAccount = new RothIRAAccount {
            Balance = startingRothBalance,
            ContributionBasis = config.Accounts.RothContributionBasis,
        };
        var taxableAccount = new TaxableAccount {
            Balance = startingTaxableBalance,
            CostBasis = config.Accounts.TaxableCostBasis,
        };

        var currentYear = DateTime.Now.Year + (startAge - config.Personal.CurrentAge);

        for (var age = startAge; age <= endAge; age++) {
            // Calculate inflation-adjusted spending need
            // Inflate from current year to this year to maintain purchasing power
            var yearsFromNow = age - config.Personal.CurrentAge;
            var inflationMultiplier = (decimal)Math.Pow(
                (double)(1 + config.Financial.InflationRate),
                yearsFromNow
            );
            var inflationAdjustedSpending = config.Financial.TargetAnnualSpending * inflationMultiplier;

            // Inflate tax brackets to match the IRS's annual inflation adjustments
            var inflatedFederalBrackets = _taxCalculator.InflateTaxBrackets(config.TaxBrackets!, inflationMultiplier);
            var inflatedStateBrackets = _taxCalculator.InflateStateTaxBrackets(config.StateTaxBrackets, inflationMultiplier);

            // Check for RMD
            var rmdAmount = _rmdCalculator.CalculateRMD(account401k.Balance, age);
            var isRMDYear = rmdAmount > 0;

            // Create withdrawal plan
            var plan = _withdrawalStrategy.CreateWithdrawalPlan(
                account401k,
                rothAccount,
                taxableAccount,
                inflationAdjustedSpending,
                age,
                currentYear,
                inflatedFederalBrackets,
                inflatedStateBrackets
            );

            // Execute withdrawals
            if (plan.FromTaxable > 0)
                taxableAccount.Withdraw(plan.FromTaxable);

            if (plan.FromRothContributions > 0)
                rothAccount.WithdrawContributions(plan.FromRothContributions);

            if (plan.FromRothConversions > 0)
                rothAccount.WithdrawConversions(plan.FromRothConversions, age, currentYear);

            if (plan.FromRothEarnings > 0 && age >= 59.5m)
                rothAccount.WithdrawEarnings(plan.FromRothEarnings, age);

            if (plan.From401k > 0)
                account401k.Withdraw(plan.From401k, age);

            // Record projection for this year
            var projection = new AnnualProjection {
                Year = currentYear,
                Age = age,
                Balance401k = account401k.Balance,
                BalanceRoth = rothAccount.Balance,
                BalanceTaxable = taxableAccount.Balance,
                TotalBalance = account401k.Balance + rothAccount.Balance + taxableAccount.Balance,
                Withdrawal = plan.TotalWithdrawal,
                Tax = plan.TotalTax,
                InflationAdjustedSpending = inflationAdjustedSpending,
                IsRMDYear = isRMDYear,
                RMDAmount = rmdAmount,
            };

            projections.Add(projection);

            // Apply growth to remaining balances
            if (age < endAge) {
                account401k.ApplyGrowth(config.Financial.ExpectedGrowthRate);
                rothAccount.ApplyGrowth(config.Financial.ExpectedGrowthRate);
                taxableAccount.ApplyGrowth(config.Financial.ExpectedGrowthRate);
            }

            currentYear++;

            // Check if portfolio is depleted
            if (projection.TotalBalance <= 0)
                break;
        }

        return projections;
    }

    public decimal CalculateRequiredBalance(
        int yearsToRetirement,
        decimal growthRate,
        decimal targetBalance)
    {
        if (yearsToRetirement <= 0)
            return targetBalance;

        return targetBalance / (decimal)Math.Pow((double)(1 + growthRate), yearsToRetirement);
    }
}