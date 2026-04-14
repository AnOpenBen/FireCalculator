using RetirementCalculator.Models.Accounts;
using RetirementCalculator.Models.Configuration;
using RetirementCalculator.Models.Results;

namespace RetirementCalculator.Services.Withdrawal;

public interface IWithdrawalStrategy
{
    WithdrawalPlan CreateWithdrawalPlan(
        Account401k account401k,
        RothIRAAccount rothAccount,
        TaxableAccount taxableAccount,
        decimal annualNeed,
        int age,
        int year,
        TaxBrackets taxBrackets,
        StateTaxBrackets? stateTaxBrackets);
}