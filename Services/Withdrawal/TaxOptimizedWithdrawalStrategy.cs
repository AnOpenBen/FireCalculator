using RetirementCalculator.Models.Accounts;
using RetirementCalculator.Models.Configuration;
using RetirementCalculator.Models.Results;
using RetirementCalculator.Services.Calculators;

namespace RetirementCalculator.Services.Withdrawal;

public class TaxOptimizedWithdrawalStrategy : IWithdrawalStrategy
{
    private readonly IRMDCalculator _rmdCalculator;
    private readonly ITaxCalculator _taxCalculator;

    public TaxOptimizedWithdrawalStrategy(IRMDCalculator rmdCalculator, ITaxCalculator taxCalculator)
    {
        _rmdCalculator = rmdCalculator;
        _taxCalculator = taxCalculator;
    }

    public WithdrawalPlan CreateWithdrawalPlan(
        Account401k account401k,
        RothIRAAccount rothAccount,
        TaxableAccount taxableAccount,
        decimal annualNeed,
        int age,
        int year,
        TaxBrackets taxBrackets,
        StateTaxBrackets? stateTaxBrackets)
    {
        var plan = new WithdrawalPlan();
        var remaining = annualNeed;
        decimal currentOrdinaryIncome = 0;
        decimal currentCapitalGains = 0;

        // Step 1: Handle RMD requirement (forced withdrawal)
        var rmd = _rmdCalculator.CalculateRMD(account401k.Balance, age);
        if (rmd > 0) {
            plan.From401k = Math.Min(rmd, account401k.Balance);
            currentOrdinaryIncome += plan.From401k;
            remaining -= plan.From401k;
        }

        // Step 2: Fill standard deduction with 401k (0% tax) if age allows
        if (age >= 59.5m) {
            var remainingInStdDeduction = _taxCalculator.GetRemainingInZeroBracket(
                currentOrdinaryIncome,
                taxBrackets,
                false
            );

            if (remainingInStdDeduction > 0 && remaining > 0) {
                var additional401k = Math.Min(
                    Math.Min(remaining, remainingInStdDeduction),
                    account401k.Balance - plan.From401k
                );

                if (additional401k > 0) {
                    plan.From401k += additional401k;
                    currentOrdinaryIncome += additional401k;
                    remaining -= additional401k;
                }
            }
        }

        // Step 3: For remaining needs, compare marginal rates and choose optimal source
        // Note: Using flat 15% LTCG rate for taxable withdrawals
        while (remaining > 0.01m) {
            var marginalOrdinaryRate =
                age >= 59.5m ?
                    _taxCalculator.GetMarginalOrdinaryRate(currentOrdinaryIncome, taxBrackets) :
                    999; // Very high rate if we can't withdraw from 401k yet

            var marginalCapitalGainsRate = taxableAccount.Balance > plan.FromTaxable ?
                0.15m // Flat 15% LTCG assumption
                :
                999; // Very high rate if no taxable balance

            // Determine the best source based on marginal rates
            var use401k = marginalOrdinaryRate < marginalCapitalGainsRate
                          && age >= 59.5m
                          && account401k.Balance - plan.From401k > 0;

            var useTaxable = (marginalCapitalGainsRate <= marginalOrdinaryRate
                              || account401k.Balance - plan.From401k <= 0) // Fall back to taxable if 401k exhausted
                             && taxableAccount.Balance > plan.FromTaxable;

            if (use401k) {
                // Take a chunk from 401k (use $1000 increments for efficiency)
                var chunk = Math.Min(
                    Math.Min(remaining, 1000m),
                    account401k.Balance - plan.From401k
                );

                if (chunk > 0) {
                    plan.From401k += chunk;
                    currentOrdinaryIncome += chunk;
                    remaining -= chunk;
                    continue;
                }
            }

            if (useTaxable) {
                // Take a chunk from taxable
                var chunk = Math.Min(
                    Math.Min(remaining, 1000m),
                    taxableAccount.Balance - plan.FromTaxable
                );

                if (chunk > 0) {
                    plan.FromTaxable += chunk;
                    var gains = taxableAccount.CalculateTaxOnWithdrawal(chunk, age, year);
                    currentCapitalGains += gains;
                    remaining -= chunk;
                    continue;
                }
            }

            // If neither 401k nor taxable worked, fall back to Roth
            break;
        }

        // Step 5: Use Roth if still need more (contributions first, then conversions, then earnings)
        if (remaining > 0 && rothAccount.GetAvailableContributions() > 0) {
            plan.FromRothContributions = Math.Min(remaining, rothAccount.GetAvailableContributions());
            remaining -= plan.FromRothContributions;
        }

        if (remaining > 0) {
            var availableConversions = rothAccount.GetAvailableConversions(age, year);
            if (availableConversions > 0) {
                plan.FromRothConversions = Math.Min(remaining, availableConversions);
                remaining -= plan.FromRothConversions;
            }
        }

        if (remaining > 0 && age >= 59.5m) {
            var availableEarnings = Math.Max(0, rothAccount.Earnings);
            if (availableEarnings > 0) {
                plan.FromRothEarnings = Math.Min(remaining, availableEarnings);
                remaining -= plan.FromRothEarnings;
            }
        }

        // Calculate totals
        plan.TotalWithdrawal = plan.FromTaxable + plan.FromRothContributions +
                               plan.FromRothConversions + plan.FromRothEarnings + plan.From401k;

        plan.OrdinaryIncome = currentOrdinaryIncome;
        plan.CapitalGains = currentCapitalGains;

        // Calculate federal and state taxes
        plan.TotalTax = _taxCalculator.CalculateTotalTax(
            currentOrdinaryIncome,
            currentCapitalGains,
            taxBrackets,
            stateTaxBrackets,
            out var federalTax,
            out var stateTax);

        plan.FederalTax = federalTax;
        plan.StateTax = stateTax;

        // Gross up withdrawals to ensure after-tax amount meets the spending need
        // Iterate to account for taxes on additional withdrawals
        var afterTax = plan.TotalWithdrawal - plan.TotalTax;
        var iterations = 0;
        while (afterTax < annualNeed * 0.99m && iterations < 5) // Allow 1% tolerance
        {
            var shortfall = annualNeed - afterTax;

            // Estimate marginal tax rate for additional withdrawal
            var marginalRate = _taxCalculator.GetMarginalOrdinaryRate(currentOrdinaryIncome, taxBrackets);

            // Add state marginal rate if applicable
            if (stateTaxBrackets != null && stateTaxBrackets.OrdinaryIncome.Count > 0) {
                var stateBracketsAsTax = new TaxBrackets {
                    StandardDeduction = stateTaxBrackets.StandardDeduction,
                    OrdinaryIncome = stateTaxBrackets.OrdinaryIncome,
                    CapitalGains = stateTaxBrackets.CapitalGains,
                };
                marginalRate += _taxCalculator.GetMarginalOrdinaryRate(currentOrdinaryIncome, stateBracketsAsTax);
            }

            // Calculate additional gross withdrawal needed
            // shortfall = additionalGross * (1 - marginalRate), so additionalGross = shortfall / (1 - marginalRate)
            var additionalGross = marginalRate < 0.99m ? shortfall / (1 - marginalRate) : shortfall;

            // Try to withdraw additional from best available source
            decimal additionalWithdrawn = 0;

            // Prefer taxable (capital gains usually lower rate)
            if (taxableAccount.Balance > plan.FromTaxable) {
                var fromTaxable = Math.Min(additionalGross, taxableAccount.Balance - plan.FromTaxable);
                plan.FromTaxable += fromTaxable;
                currentCapitalGains += taxableAccount.CalculateTaxOnWithdrawal(fromTaxable, age, year);
                additionalWithdrawn += fromTaxable;
                additionalGross -= fromTaxable;
            }

            // Then 401k if age allows
            if (additionalGross > 0 && age >= 59.5m && account401k.Balance > plan.From401k) {
                var from401k = Math.Min(additionalGross, account401k.Balance - plan.From401k);
                plan.From401k += from401k;
                currentOrdinaryIncome += from401k;
                additionalWithdrawn += from401k;
                additionalGross -= from401k;
            }

            // Then Roth earnings if age allows
            if (additionalGross > 0 && age >= 59.5m && rothAccount.Earnings > plan.FromRothEarnings) {
                var fromRoth = Math.Min(additionalGross, rothAccount.Earnings - plan.FromRothEarnings);
                plan.FromRothEarnings += fromRoth;
                additionalWithdrawn += fromRoth;
            }

            if (additionalWithdrawn == 0)
                break; // No more sources available

            // Recalculate totals and taxes
            plan.TotalWithdrawal = plan.FromTaxable + plan.FromRothContributions +
                                   plan.FromRothConversions + plan.FromRothEarnings + plan.From401k;
            plan.OrdinaryIncome = currentOrdinaryIncome;
            plan.CapitalGains = currentCapitalGains;

            plan.TotalTax = _taxCalculator.CalculateTotalTax(
                currentOrdinaryIncome,
                currentCapitalGains,
                taxBrackets,
                stateTaxBrackets,
                out federalTax,
                out stateTax);

            plan.FederalTax = federalTax;
            plan.StateTax = stateTax;

            afterTax = plan.TotalWithdrawal - plan.TotalTax;
            iterations++;
        }

        return plan;
    }
}