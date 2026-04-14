using RetirementCalculator.Models.Configuration;
using RetirementCalculator.Models.Results;

namespace RetirementCalculator.Services.Calculators;

public interface IFireCalculator
{
    FireResult Calculate(RetirementConfiguration config);
}