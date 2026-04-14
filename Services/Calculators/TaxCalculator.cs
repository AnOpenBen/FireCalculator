using RetirementCalculator.Models.Configuration;

namespace RetirementCalculator.Services.Calculators;

public class TaxCalculator : ITaxCalculator
{
    public decimal CalculateOrdinaryIncomeTax(decimal income, TaxBrackets brackets)
    {
        // Apply standard deduction
        var taxableIncome = Math.Max(0, income - brackets.StandardDeduction);

        if (taxableIncome <= 0)
            return 0;

        decimal tax = 0;
        var remainingIncome = taxableIncome;

        foreach (var bracket in brackets.OrdinaryIncome.OrderBy(b => b.Floor)) {
            if (remainingIncome <= 0)
                break;

            // Calculate the amount of income in this bracket
            var bracketWidth = bracket.Ceiling - bracket.Floor;
            var incomeInBracket = Math.Min(remainingIncome, bracketWidth);

            // Only tax income that falls within this bracket's range
            if (taxableIncome > bracket.Floor) {
                var taxableInBracket = Math.Min(
                    incomeInBracket,
                    Math.Max(0, taxableIncome - bracket.Floor)
                );

                tax += taxableInBracket * bracket.Rate;
                remainingIncome -= taxableInBracket;
            }
        }

        return tax;
    }

    public decimal CalculateCapitalGainsTax(decimal gains, decimal ordinaryIncome, TaxBrackets brackets)
    {
        if (gains <= 0)
            return 0;

        // Capital gains tax depends on total income
        // Standard deduction already applied to ordinary income
        var taxableOrdinaryIncome = Math.Max(0, ordinaryIncome - brackets.StandardDeduction);

        decimal tax = 0;
        var remainingGains = gains;

        foreach (var bracket in brackets.CapitalGains.OrderBy(b => b.Floor)) {
            if (remainingGains <= 0)
                break;

            // Determine how much of the capital gains fall into this bracket
            // Capital gains "stack" on top of ordinary income
            var totalIncomeFloor = Math.Max(bracket.Floor, taxableOrdinaryIncome);
            var totalIncomeCeiling = bracket.Ceiling;

            if (totalIncomeFloor >= totalIncomeCeiling)
                continue;

            var gainsInBracket = Math.Min(
                remainingGains,
                totalIncomeCeiling - totalIncomeFloor
            );

            if (gainsInBracket > 0) {
                tax += gainsInBracket * bracket.Rate;
                remainingGains -= gainsInBracket;
            }
        }

        return tax;
    }

    public decimal CalculateTotalTax(decimal ordinaryIncome, decimal capitalGains, TaxBrackets brackets)
    {
        var ordinaryTax = CalculateOrdinaryIncomeTax(ordinaryIncome, brackets);
        var capitalGainsTax = CalculateCapitalGainsTax(capitalGains, ordinaryIncome, brackets);

        return ordinaryTax + capitalGainsTax;
    }

    public decimal CalculateTotalTax(decimal ordinaryIncome, decimal capitalGains, TaxBrackets federalBrackets,
        StateTaxBrackets? stateBrackets, out decimal federalTax, out decimal stateTax)
    {
        // Calculate federal taxes
        federalTax = CalculateTotalTax(ordinaryIncome, capitalGains, federalBrackets);

        // Calculate state taxes if state brackets provided
        stateTax = 0;
        if (stateBrackets != null) {
            // Convert StateTaxBrackets to TaxBrackets for reuse
            var stateBracketsAsTaxBrackets = new TaxBrackets {
                StandardDeduction = stateBrackets.StandardDeduction,
                OrdinaryIncome = stateBrackets.OrdinaryIncome,
                CapitalGains = stateBrackets.CapitalGains,
            };

            stateTax = CalculateTotalTax(ordinaryIncome, capitalGains, stateBracketsAsTaxBrackets);
        }

        return federalTax + stateTax;
    }

    public decimal GetMarginalOrdinaryRate(decimal currentIncome, TaxBrackets brackets)
    {
        var taxableIncome = Math.Max(0, currentIncome - brackets.StandardDeduction);

        if (taxableIncome <= 0)
            return 0; // Still within standard deduction

        // Find the bracket this income falls into
        foreach (var bracket in brackets.OrdinaryIncome.OrderBy(b => b.Floor)) {
            if (taxableIncome >= bracket.Floor && taxableIncome < bracket.Ceiling) {
                return bracket.Rate;
            }
        }

        // If we're above all brackets, return the highest rate
        return brackets.OrdinaryIncome.OrderByDescending(b => b.Rate).First().Rate;
    }

    public decimal GetMarginalCapitalGainsRate(decimal currentOrdinaryIncome, decimal currentCapitalGains, TaxBrackets brackets)
    {
        var taxableOrdinaryIncome = Math.Max(0, currentOrdinaryIncome - brackets.StandardDeduction);
        var totalIncome = taxableOrdinaryIncome + currentCapitalGains;

        // Find the bracket this total income falls into
        foreach (var bracket in brackets.CapitalGains.OrderBy(b => b.Floor)) {
            if (totalIncome >= bracket.Floor && totalIncome < bracket.Ceiling) {
                return bracket.Rate;
            }
        }

        // If we're above all brackets, return the highest rate
        return brackets.CapitalGains.OrderByDescending(b => b.Rate).First().Rate;
    }

    public decimal GetRemainingInZeroBracket(decimal currentIncome, TaxBrackets brackets, bool isCapitalGains)
    {
        if (isCapitalGains) {
            // For capital gains, find the 0% bracket ceiling
            var zeroBracket = brackets.CapitalGains.FirstOrDefault(b => b.Rate == 0);
            if (zeroBracket == null)
                return 0;

            var taxableOrdinaryIncome = Math.Max(0, currentIncome - brackets.StandardDeduction);
            var remaining = zeroBracket.Ceiling - taxableOrdinaryIncome;
            return Math.Max(0, remaining);
        } else {
            // For ordinary income, it's just the standard deduction
            var remaining = brackets.StandardDeduction - currentIncome;
            return Math.Max(0, remaining);
        }
    }

    /// <summary>
    ///     Inflates tax bracket thresholds and standard deduction by the given multiplier.
    ///     This simulates how the IRS adjusts brackets annually for inflation.
    /// </summary>
    public TaxBrackets InflateTaxBrackets(TaxBrackets brackets, decimal inflationMultiplier)
    {
        return new TaxBrackets {
            FilingStatus = brackets.FilingStatus,
            StandardDeduction = brackets.StandardDeduction * inflationMultiplier,
            OrdinaryIncome = brackets.OrdinaryIncome.Select(b => new TaxBracket {
                Floor = b.Floor * inflationMultiplier,
                Ceiling = b.Ceiling * inflationMultiplier,
                Rate = b.Rate, // Rates don't change, only thresholds
            }).ToList(),
            CapitalGains = brackets.CapitalGains.Select(b => new TaxBracket {
                Floor = b.Floor * inflationMultiplier,
                Ceiling = b.Ceiling * inflationMultiplier,
                Rate = b.Rate, // Rates don't change, only thresholds
            }).ToList(),
        };
    }

    /// <summary>
    ///     Inflates state tax bracket thresholds and standard deduction by the given multiplier.
    /// </summary>
    public StateTaxBrackets? InflateStateTaxBrackets(StateTaxBrackets? brackets, decimal inflationMultiplier)
    {
        if (brackets == null)
            return null;

        return new StateTaxBrackets {
            StateName = brackets.StateName,
            StandardDeduction = brackets.StandardDeduction * inflationMultiplier,
            OrdinaryIncome = brackets.OrdinaryIncome.Select(b => new TaxBracket {
                Floor = b.Floor * inflationMultiplier,
                Ceiling = b.Ceiling * inflationMultiplier,
                Rate = b.Rate,
            }).ToList(),
            CapitalGains = brackets.CapitalGains.Select(b => new TaxBracket {
                Floor = b.Floor * inflationMultiplier,
                Ceiling = b.Ceiling * inflationMultiplier,
                Rate = b.Rate,
            }).ToList(),
        };
    }
}