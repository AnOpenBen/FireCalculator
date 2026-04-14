using RetirementCalculator.Models.Configuration;

namespace RetirementCalculator.Services.Calculators;

public interface ITaxCalculator
{
    decimal CalculateOrdinaryIncomeTax(decimal income, TaxBrackets brackets);
    decimal CalculateCapitalGainsTax(decimal gains, decimal ordinaryIncome, TaxBrackets brackets);
    decimal CalculateTotalTax(decimal ordinaryIncome, decimal capitalGains, TaxBrackets brackets);
    decimal CalculateTotalTax(decimal ordinaryIncome, decimal capitalGains, TaxBrackets federalBrackets, StateTaxBrackets? stateBrackets,
        out decimal federalTax, out decimal stateTax);
    decimal GetMarginalOrdinaryRate(decimal currentIncome, TaxBrackets brackets);
    decimal GetMarginalCapitalGainsRate(decimal currentOrdinaryIncome, decimal currentCapitalGains, TaxBrackets brackets);
    decimal GetRemainingInZeroBracket(decimal currentIncome, TaxBrackets brackets, bool isCapitalGains);
    TaxBrackets InflateTaxBrackets(TaxBrackets brackets, decimal inflationMultiplier);
    StateTaxBrackets? InflateStateTaxBrackets(StateTaxBrackets? brackets, decimal inflationMultiplier);
}