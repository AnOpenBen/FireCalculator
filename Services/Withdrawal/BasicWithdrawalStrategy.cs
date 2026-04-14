using RetirementCalculator.Models.Accounts;
using RetirementCalculator.Models.Configuration;
using RetirementCalculator.Models.Results;
using RetirementCalculator.Services.Calculators;

namespace RetirementCalculator.Services.Withdrawal;

public class BasicWithdrawalStrategy : IWithdrawalStrategy
{
    private readonly IRMDCalculator _rmdCalculator;
    private readonly ITaxCalculator _taxCalculator;

    public BasicWithdrawalStrategy(IRMDCalculator rmdCalculator, ITaxCalculator taxCalculator)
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

        // Step 1: Check for RMD requirement
        var rmd = _rmdCalculator.CalculateRMD(account401k.Balance, age);
        if (rmd > 0) {
            // Must withdraw at least RMD amount from 401k
            plan.From401k = Math.Min(rmd, account401k.Balance);
            remaining -= plan.From401k;
            plan.OrdinaryIncome += plan.From401k;
        }

        // Step 2: Withdraw from taxable account (capital gains tax)
        if (remaining > 0 && taxableAccount.Balance > 0) {
            plan.FromTaxable = Math.Min(remaining, taxableAccount.Balance);
            remaining -= plan.FromTaxable;

            // Calculate capital gains
            plan.CapitalGains += taxableAccount.CalculateTaxOnWithdrawal(plan.FromTaxable, age, year);
        }

        // Step 3: Withdraw from Roth contributions (tax-free)
        if (remaining > 0 && rothAccount.GetAvailableContributions() > 0) {
            plan.FromRothContributions = Math.Min(remaining, rothAccount.GetAvailableContributions());
            remaining -= plan.FromRothContributions;
        }

        // Step 4: Withdraw from Roth conversions (tax-free if eligible)
        if (remaining > 0) {
            var availableConversions = rothAccount.GetAvailableConversions(age, year);
            if (availableConversions > 0) {
                plan.FromRothConversions = Math.Min(remaining, availableConversions);
                remaining -= plan.FromRothConversions;
            }
        }

        // Step 5: Withdraw from Roth earnings (tax-free if 59.5+)
        if (remaining > 0 && age >= 59.5m) {
            var availableEarnings = Math.Max(0, rothAccount.Earnings);
            if (availableEarnings > 0) {
                plan.FromRothEarnings = Math.Min(remaining, availableEarnings);
                remaining -= plan.FromRothEarnings;
            }
        }

        // Step 6: Withdraw from 401k if needed and eligible
        if (remaining > 0 && age >= 59.5m && account401k.Balance > plan.From401k) {
            var additional401k = Math.Min(remaining, account401k.Balance - plan.From401k);
            plan.From401k += additional401k;
            plan.OrdinaryIncome += additional401k;
            remaining -= additional401k;
        }

        // If still have remaining need and under 59.5, would need early withdrawal (not implemented)
        if (remaining > 0.01m) {
            // Portfolio is depleted or need early withdrawal penalties
            // For simplicity, we'll just note that we couldn't meet the need
        }

        // Calculate total withdrawal and taxes
        plan.TotalWithdrawal = plan.FromTaxable + plan.FromRothContributions +
                               plan.FromRothConversions + plan.FromRothEarnings + plan.From401k;

        // Calculate federal and state taxes
        plan.TotalTax = _taxCalculator.CalculateTotalTax(
            plan.OrdinaryIncome,
            plan.CapitalGains,
            taxBrackets,
            stateTaxBrackets,
            out var federalTax,
            out var stateTax);

        plan.FederalTax = federalTax;
        plan.StateTax = stateTax;

        return plan;
    }
}