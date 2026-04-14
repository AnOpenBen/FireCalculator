using RetirementCalculator.Models.Configuration;

namespace RetirementCalculator.Services.Configuration;

public interface IConfigurationLoader
{
    RetirementConfiguration LoadConfiguration(string filePath);
}