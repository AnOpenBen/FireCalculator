using RetirementCalculator.Models.Configuration;
using RetirementCalculator.Models.Results;
using RetirementCalculator.Services.Projection;

namespace RetirementCalculator.Services.Calculators;

public class FireCalculator : IFireCalculator
{
    private readonly IProjectionEngine _projectionEngine;
    private readonly ITaxCalculator _taxCalculator;

    public FireCalculator(IProjectionEngine projectionEngine, ITaxCalculator taxCalculator)
    {
        _projectionEngine = projectionEngine;
        _taxCalculator = taxCalculator;
    }

    public FireResult Calculate(RetirementConfiguration config)
    {
        var result = new FireResult();

        // Calculate current total balance
        result.CurrentTotalBalance = config.Accounts.Balance401k +
                                     config.Accounts.BalanceRothIRA +
                                     config.Accounts.BalanceTaxable;

        // Calculate current portfolio ratios for Full FIRE calculation
        var currentTotal = result.CurrentTotalBalance;
        var current401kRatio = currentTotal > 0 ? config.Accounts.Balance401k / currentTotal : 0.33m;
        var currentRothRatio = currentTotal > 0 ? config.Accounts.BalanceRothIRA / currentTotal : 0.33m;
        var currentTaxableRatio = currentTotal > 0 ? config.Accounts.BalanceTaxable / currentTotal : 0.34m;

        // ===== CALCULATE FULL FIRE =====
        // Full FIRE: Need enough to retire NOW (in today's dollars)
        // Use simulation-based binary search to find minimum required balance
        var targetBalanceToday = FindMinimumRequiredBalance(
            config,
            config.Personal.CurrentAge, // Full FIRE retires immediately
            currentTotal,
            current401kRatio,
            currentRothRatio,
            currentTaxableRatio
        );

        result.RequiredBalanceForFullFire = targetBalanceToday;
        result.HasReachedFullFire = result.CurrentTotalBalance >= targetBalanceToday;

        if (result.HasReachedFullFire) {
            result.FullFireAge = config.Personal.CurrentAge;
            result.FullFireSurplus = result.CurrentTotalBalance - targetBalanceToday;
        } else {
            // Calculate when Full FIRE will be reached with contributions
            result.FullFireAge = CalculateFullFireAge(config, targetBalanceToday);
            result.FullFireSurplus = 0;
        }

        // ===== CALCULATE COAST FIRE =====
        // Coast FIRE: Need enough to coast to retirement target
        var yearsToRetirement = config.Personal.TargetRetirementAge - config.Personal.CurrentAge;

        // Calculate required balance at retirement age (accounting for inflated spending and taxes)
        var inflationToRetirement = (decimal)Math.Pow((double)(1 + config.Financial.InflationRate), yearsToRetirement);

        // Create a temporary config with inflated spending to calculate retirement balance needed
        // For Coast FIRE, assume NO future contributions (that's the definition of Coast FIRE)
        var retirementConfig = new RetirementConfiguration {
            Accounts = config.Accounts,
            Personal = new PersonalInfo {
                CurrentAge = config.Personal.TargetRetirementAge,
                TargetRetirementAge = config.Personal.TargetRetirementAge,
            },
            Financial = new FinancialAssumptions {
                TargetAnnualSpending = config.Financial.TargetAnnualSpending * inflationToRetirement,
                ExpectedGrowthRate = config.Financial.ExpectedGrowthRate,
                InflationRate = config.Financial.InflationRate,
                AnnualContribution401k = 0,    // Coast FIRE = no future contributions
                AnnualContributionRothIRA = 0, // Coast FIRE = no future contributions
                AnnualContributionTaxable = 0, // Coast FIRE = no future contributions
                MaxProjectionAge = config.Financial.MaxProjectionAge,
            },
            TaxBrackets = config.TaxBrackets,
            StateTaxBrackets = config.StateTaxBrackets,
            FederalTaxFile = config.FederalTaxFile,
            StateTaxFile = config.StateTaxFile,
        };

        // We'll calculate Coast FIRE status AFTER running the retirement projection

        // Project retirement balance using nominal growth
        result.ProjectedRetirementBalance = result.CurrentTotalBalance *
                                            (decimal)Math.Pow((double)(1 + config.Financial.ExpectedGrowthRate), yearsToRetirement);

        // ===== RUN RETIREMENT PROJECTION =====
        // Run retirement simulation starting from retirement age
        // Project each account balance to retirement WITH contributions, where
        // each year's contribution grows by the configured increase amount.
        var projected401k = ProjectBalanceWithGrowingContributions(
            config.Accounts.Balance401k,
            config.Financial.ExpectedGrowthRate,
            config.Financial.AnnualContribution401k,
            config.Financial.AnnualContribution401kIncrease,
            yearsToRetirement);
        var projectedRoth = ProjectBalanceWithGrowingContributions(
            config.Accounts.BalanceRothIRA,
            config.Financial.ExpectedGrowthRate,
            config.Financial.AnnualContributionRothIRA,
            config.Financial.AnnualContributionRothIRAIncrease,
            yearsToRetirement);
        var projectedTaxable = ProjectBalanceWithGrowingContributions(
            config.Accounts.BalanceTaxable,
            config.Financial.ExpectedGrowthRate,
            config.Financial.AnnualContributionTaxable,
            config.Financial.AnnualContributionTaxableIncrease,
            yearsToRetirement);

        result.YearByYearProjection = _projectionEngine.ProjectRetirement(
            config,
            config.Personal.TargetRetirementAge,
            config.Financial.MaxProjectionAge,
            projected401k,
            projectedRoth,
            projectedTaxable
        );

        // Calculate summary statistics
        result.TotalLifetimeTaxes = result.YearByYearProjection.Sum(p => p.Tax);
        var totalWithdrawals = result.YearByYearProjection.Sum(p => p.Withdrawal);
        result.AverageEffectiveTaxRate = totalWithdrawals > 0 ? result.TotalLifetimeTaxes / totalWithdrawals : 0;

        // Find portfolio depletion age
        var depletedYear = result.YearByYearProjection.FirstOrDefault(p => p.TotalBalance <= 0);
        result.PortfolioDepletionAge = depletedYear?.Age;

        // Calculate the ACTUAL minimum required balance at retirement by simulating
        // different starting balances until we find the minimum that survives
        var projectedBalanceAtRetirement = projected401k + projectedRoth + projectedTaxable;

        // Binary search to find minimum required balance at retirement
        var minRequired = FindMinimumRequiredBalance(
            config,
            config.Personal.TargetRetirementAge, // Coast FIRE retires at target age
            projectedBalanceAtRetirement,
            projected401k / projectedBalanceAtRetirement,   // 401k ratio
            projectedRoth / projectedBalanceAtRetirement,   // Roth ratio
            projectedTaxable / projectedBalanceAtRetirement // Taxable ratio
        );

        result.RequiredRetirementBalanceForCoastFire = minRequired;

        // Work backwards to calculate required balance today for Coast FIRE
        result.RequiredBalanceForCoastFire = _projectionEngine.CalculateRequiredBalance(
            yearsToRetirement,
            config.Financial.ExpectedGrowthRate,
            result.RequiredRetirementBalanceForCoastFire
        );

        // Update Coast FIRE status based on actual required balance
        result.HasReachedCoastFire = result.CurrentTotalBalance >= result.RequiredBalanceForCoastFire;

        if (result.HasReachedCoastFire) {
            result.CoastFireAge = config.Personal.CurrentAge;
            result.CoastFireSurplus = result.CurrentTotalBalance - result.RequiredBalanceForCoastFire;
        } else {
            // Calculate when Coast FIRE will be reached with contributions
            result.CoastFireAge =
                CalculateCoastFireAge(config, result.RequiredRetirementBalanceForCoastFire, config.Financial.ExpectedGrowthRate);
            result.CoastFireSurplus = 0;
        }

        return result;
    }

    /// <summary>
    ///     Uses binary search to find the minimum portfolio balance at a given retirement start age
    ///     that will survive the full retirement period without depleting.
    /// </summary>
    private decimal FindMinimumRequiredBalance(
        RetirementConfiguration config,
        int retirementStartAge,
        decimal projectedBalance,
        decimal ratio401k,
        decimal ratioRoth,
        decimal ratioTaxable)
    {
        var yearsToRetirement = retirementStartAge - config.Personal.CurrentAge;

        // Inflate spending to retirement age
        var inflationToRetirement = yearsToRetirement > 0 ?
            (decimal)Math.Pow((double)(1 + config.Financial.InflationRate), yearsToRetirement) :
            1.0m;
        var retirementSpending = config.Financial.TargetAnnualSpending * inflationToRetirement;

        // Theoretical minimum: spending / growth rate (perpetuity that never depletes)
        // This is the floor - portfolio must be at least this large
        var theoreticalMin = retirementSpending / config.Financial.ExpectedGrowthRate;

        // Start search between theoretical minimum and projected balance
        var lowBound = theoreticalMin * 0.5m; // A bit below theoretical min
        var highBound = Math.Max(projectedBalance, theoreticalMin * 2m);

        // Calculate projected cost bases at retirement
        var yearsContributing = Math.Max(0, yearsToRetirement);
        var projectedTaxableCostBasis = config.Accounts.TaxableCostBasis +
                                        CumulativeContributions(
                                            config.Financial.AnnualContributionTaxable,
                                            config.Financial.AnnualContributionTaxableIncrease,
                                            yearsContributing);
        var projectedRothContributionBasis = config.Accounts.RothContributionBasis +
                                             CumulativeContributions(
                                                 config.Financial.AnnualContributionRothIRA,
                                                 config.Financial.AnnualContributionRothIRAIncrease,
                                                 yearsContributing);

        // Inflate tax brackets to retirement age
        var inflationMultiplier = yearsToRetirement > 0 ?
            (decimal)Math.Pow((double)(1 + config.Financial.InflationRate), yearsToRetirement) :
            1.0m;
        var inflatedFederalBrackets =
            config.TaxBrackets != null ? _taxCalculator.InflateTaxBrackets(config.TaxBrackets, inflationMultiplier) : null;
        var inflatedStateBrackets = config.StateTaxBrackets != null ?
            _taxCalculator.InflateStateTaxBrackets(config.StateTaxBrackets, inflationMultiplier) :
            null;

        // Binary search for minimum balance
        var minRequiredBalance = highBound;

        for (var iteration = 0; iteration < 30; iteration++) {
            var testBalance = (lowBound + highBound) / 2;

            // Create test portfolio with same ratios
            var test401k = testBalance * ratio401k;
            var testRoth = testBalance * ratioRoth;
            var testTaxable = testBalance * ratioTaxable;

            // Create config for retirement simulation
            var testConfig = new RetirementConfiguration {
                Accounts = new AccountBalances {
                    Balance401k = test401k,
                    BalanceRothIRA = testRoth,
                    RothContributionBasis = projectedRothContributionBasis,
                    BalanceTaxable = testTaxable,
                    TaxableCostBasis = projectedTaxableCostBasis,
                },
                Personal = new PersonalInfo {
                    CurrentAge = retirementStartAge,
                    TargetRetirementAge = retirementStartAge,
                },
                Financial = new FinancialAssumptions {
                    TargetAnnualSpending = retirementSpending,
                    ExpectedGrowthRate = config.Financial.ExpectedGrowthRate,
                    InflationRate = config.Financial.InflationRate,
                    AnnualContribution401k = 0,
                    AnnualContributionRothIRA = 0,
                    AnnualContributionTaxable = 0,
                    MaxProjectionAge = config.Financial.MaxProjectionAge,
                },
                TaxBrackets = inflatedFederalBrackets,
                StateTaxBrackets = inflatedStateBrackets,
            };

            // Simulate full retirement period
            var projection = _projectionEngine.ProjectRetirement(
                testConfig,
                retirementStartAge,
                config.Financial.MaxProjectionAge,
                test401k,
                testRoth,
                testTaxable
            );

            if (projection.Count == 0) {
                // Simulation failed, need more balance
                lowBound = testBalance;
                continue;
            }

            // Check if portfolio survives the full period AND after-tax withdrawals meet spending needs
            var portfolioSurvives = true;
            var meetsSpendingNeeds = true;

            foreach (var year in projection) {
                if (year.TotalBalance <= 0) {
                    portfolioSurvives = false;
                    break;
                }

                // Check if after-tax withdrawal meets inflation-adjusted spending need
                var afterTaxWithdrawal = year.Withdrawal - year.Tax;
                if (afterTaxWithdrawal < year.InflationAdjustedSpending * 0.95m) // Allow 5% tolerance
                {
                    meetsSpendingNeeds = false;
                    break;
                }
            }

            if (portfolioSurvives && meetsSpendingNeeds) {
                // This balance works, try lower
                minRequiredBalance = testBalance;
                highBound = testBalance;
            } else {
                // This balance fails, try higher
                lowBound = testBalance;
            }

            // Stop when we're within 1% precision
            if ((highBound - lowBound) / highBound < 0.01m) {
                break;
            }
        }

        return minRequiredBalance;
    }

    private int? CalculateCoastFireAge(
        RetirementConfiguration config,
        decimal targetRetirementBalance,
        decimal growthRate)
    {
        // Track each account separately (balances and bases)
        var balance401k = config.Accounts.Balance401k;
        var balanceRoth = config.Accounts.BalanceRothIRA;
        var balanceTaxable = config.Accounts.BalanceTaxable;
        var taxableCostBasis = config.Accounts.TaxableCostBasis;
        var rothContributionBasis = config.Accounts.RothContributionBasis;

        // Track each contribution separately so it can grow each year
        var contribution401k = config.Financial.AnnualContribution401k;
        var contributionRoth = config.Financial.AnnualContributionRothIRA;
        var contributionTaxable = config.Financial.AnnualContributionTaxable;

        // Simulate year by year with contributions
        for (var age = config.Personal.CurrentAge; age <= config.Personal.TargetRetirementAge; age++) {
            var yearsToRetirement = config.Personal.TargetRetirementAge - age;
            var currentTotalBalance = balance401k + balanceRoth + balanceTaxable;

            // Project what the portfolio will look like at retirement if we stop contributing NOW
            var futureGrowth = (decimal)Math.Pow((double)(1 + growthRate), yearsToRetirement);
            var future401k = balance401k * futureGrowth;
            var futureRoth = balanceRoth * futureGrowth;
            var futureTaxable = balanceTaxable * futureGrowth;
            // Cost basis doesn't grow
            var futureTaxableBasis = taxableCostBasis;
            var futureRothBasis = rothContributionBasis;
            var futureTotal = future401k + futureRoth + futureTaxable;

            // Check if the projected portfolio >= the target we calculated
            if (futureTotal >= targetRetirementBalance) {
                return age;
            }

            // Add contributions to each account and apply growth for next year
            if (age < config.Personal.TargetRetirementAge) {
                balance401k = (balance401k + contribution401k) * (1 + config.Financial.ExpectedGrowthRate);
                balanceRoth = (balanceRoth + contributionRoth) * (1 + config.Financial.ExpectedGrowthRate);
                balanceTaxable = (balanceTaxable + contributionTaxable) * (1 + config.Financial.ExpectedGrowthRate);

                // Update cost bases
                taxableCostBasis += contributionTaxable;
                rothContributionBasis += contributionRoth;

                // Compound next year's contributions by the configured growth rate
                contribution401k *= 1 + config.Financial.AnnualContribution401kIncrease;
                contributionRoth *= 1 + config.Financial.AnnualContributionRothIRAIncrease;
                contributionTaxable *= 1 + config.Financial.AnnualContributionTaxableIncrease;
            }
        }

        // Never reaches Coast FIRE before retirement
        return null;
    }

    private int? CalculateFullFireAge(
        RetirementConfiguration config,
        decimal targetBalanceToday)
    {
        // Track each account separately (balances and bases)
        var balance401k = config.Accounts.Balance401k;
        var balanceRoth = config.Accounts.BalanceRothIRA;
        var balanceTaxable = config.Accounts.BalanceTaxable;
        var taxableCostBasis = config.Accounts.TaxableCostBasis;
        var rothContributionBasis = config.Accounts.RothContributionBasis;

        // Track each contribution separately so it can grow each year
        var contribution401k = config.Financial.AnnualContribution401k;
        var contributionRoth = config.Financial.AnnualContributionRothIRA;
        var contributionTaxable = config.Financial.AnnualContributionTaxable;

        // Simulate year by year with contributions until portfolio can sustain retirement
        for (var age = config.Personal.CurrentAge; age <= 100; age++) {
            var currentTotalBalance = balance401k + balanceRoth + balanceTaxable;

            // Check if this portfolio can sustain retirement starting at this age
            if (CanSurviveRetirement(config, age, balance401k, balanceRoth, balanceTaxable,
                    taxableCostBasis, rothContributionBasis)) {
                return age;
            }

            // Add contributions to each account and apply growth for next year
            balance401k = (balance401k + contribution401k) * (1 + config.Financial.ExpectedGrowthRate);
            balanceRoth = (balanceRoth + contributionRoth) * (1 + config.Financial.ExpectedGrowthRate);
            balanceTaxable = (balanceTaxable + contributionTaxable) * (1 + config.Financial.ExpectedGrowthRate);

            // Update cost bases (contributions add to basis, growth doesn't)
            taxableCostBasis += contributionTaxable;
            rothContributionBasis += contributionRoth;

            // Compound next year's contributions by the configured growth rate
            contribution401k *= 1 + config.Financial.AnnualContribution401kIncrease;
            contributionRoth *= 1 + config.Financial.AnnualContributionRothIRAIncrease;
            contributionTaxable *= 1 + config.Financial.AnnualContributionTaxableIncrease;
        }

        // Never reaches Full FIRE
        return null;
    }

    /// <summary>
    ///     Checks if a portfolio can survive retirement starting at a given age.
    ///     Simulates the full retirement period and checks for depletion.
    /// </summary>
    private bool CanSurviveRetirement(
        RetirementConfiguration config,
        int startAge,
        decimal balance401k,
        decimal balanceRoth,
        decimal balanceTaxable,
        decimal taxableCostBasis,
        decimal rothContributionBasis)
    {
        var yearsToAge = startAge - config.Personal.CurrentAge;

        // Inflate spending to the start age
        var inflationMultiplier = yearsToAge > 0 ? (decimal)Math.Pow((double)(1 + config.Financial.InflationRate), yearsToAge) : 1.0m;
        var retirementSpending = config.Financial.TargetAnnualSpending * inflationMultiplier;

        // Inflate tax brackets
        var inflatedFederalBrackets =
            config.TaxBrackets != null ? _taxCalculator.InflateTaxBrackets(config.TaxBrackets, inflationMultiplier) : null;
        var inflatedStateBrackets = config.StateTaxBrackets != null ?
            _taxCalculator.InflateStateTaxBrackets(config.StateTaxBrackets, inflationMultiplier) :
            null;

        // Create config for retirement simulation
        var testConfig = new RetirementConfiguration {
            Accounts = new AccountBalances {
                Balance401k = balance401k,
                BalanceRothIRA = balanceRoth,
                RothContributionBasis = rothContributionBasis,
                BalanceTaxable = balanceTaxable,
                TaxableCostBasis = taxableCostBasis,
            },
            Personal = new PersonalInfo {
                CurrentAge = startAge,
                TargetRetirementAge = startAge,
            },
            Financial = new FinancialAssumptions {
                TargetAnnualSpending = retirementSpending,
                ExpectedGrowthRate = config.Financial.ExpectedGrowthRate,
                InflationRate = config.Financial.InflationRate,
                AnnualContribution401k = 0,
                AnnualContributionRothIRA = 0,
                AnnualContributionTaxable = 0,
                MaxProjectionAge = config.Financial.MaxProjectionAge,
            },
            TaxBrackets = inflatedFederalBrackets,
            StateTaxBrackets = inflatedStateBrackets,
        };

        // Simulate full retirement period
        var projection = _projectionEngine.ProjectRetirement(
            testConfig,
            startAge,
            config.Financial.MaxProjectionAge,
            balance401k,
            balanceRoth,
            balanceTaxable
        );

        if (projection.Count == 0)
            return false;

        // Check if portfolio survives AND meets spending needs
        foreach (var year in projection) {
            if (year.TotalBalance <= 0)
                return false;

            // Check if after-tax withdrawal meets spending need
            var afterTaxWithdrawal = year.Withdrawal - year.Tax;
            if (afterTaxWithdrawal < year.InflationAdjustedSpending * 0.95m)
                return false;
        }

        return true;
    }

    /// <summary>
    ///     Projects the future value of a balance with an annual contribution that compounds
    ///     at `contributionGrowthRate` each year. Uses end-of-year contribution timing,
    ///     equivalent to the future value of a geometrically increasing annuity-immediate.
    /// </summary>
    private static decimal ProjectBalanceWithGrowingContributions(
        decimal startingBalance,
        decimal growthRate,
        decimal baseContribution,
        decimal contributionGrowthRate,
        int years)
    {
        if (years <= 0)
            return startingBalance;

        var balance = startingBalance;
        var contribution = baseContribution;
        for (var y = 0; y < years; y++) {
            balance = balance * (1 + growthRate) + contribution;
            contribution *= 1 + contributionGrowthRate;
        }

        return balance;
    }

    /// <summary>
    ///     Sum of contributions over `years` where the contribution compounds at
    ///     `contributionGrowthRate` each year: C + C*(1+r) + C*(1+r)^2 + ... + C*(1+r)^(n-1).
    /// </summary>
    private static decimal CumulativeContributions(
        decimal baseContribution,
        decimal contributionGrowthRate,
        int years)
    {
        if (years <= 0)
            return 0;
        if (contributionGrowthRate == 0)
            return years * baseContribution;

        var multiplier = (decimal)Math.Pow((double)(1 + contributionGrowthRate), years);
        return baseContribution * (multiplier - 1) / contributionGrowthRate;
    }
}