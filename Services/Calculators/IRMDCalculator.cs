namespace RetirementCalculator.Services.Calculators;

public interface IRMDCalculator
{
    decimal CalculateRMD(decimal balance401k, int age);
}