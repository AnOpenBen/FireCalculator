using RetirementCalculator.Models.Configuration;
using RetirementCalculator.Models.Results;

namespace RetirementCalculator.Services.Projection;

public interface IProjectionEngine
{
    List<AnnualProjection> ProjectRetirement(
        RetirementConfiguration config,
        int startAge,
        int endAge,
        decimal starting401kBalance,
        decimal startingRothBalance,
        decimal startingTaxableBalance);

    decimal CalculateRequiredBalance(
        int yearsToRetirement,
        decimal growthRate,
        decimal targetBalance);
}