using System.Text.Json;
using RetirementCalculator.Models.Configuration;

namespace RetirementCalculator.Services.Configuration;

public class JsonConfigurationLoader : IConfigurationLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public RetirementConfiguration LoadConfiguration(string filePath)
    {
        if (!File.Exists(filePath)) {
            throw new FileNotFoundException($"Configuration file not found: {filePath}");
        }

        var json = File.ReadAllText(filePath);
        var config = JsonSerializer.Deserialize<RetirementConfiguration>(json, JsonOptions);

        if (config == null) {
            throw new InvalidOperationException("Failed to deserialize configuration file");
        }

        // Load federal tax brackets from file if specified
        if (!string.IsNullOrWhiteSpace(config.FederalTaxFile)) {
            config.TaxBrackets = LoadTaxBrackets(config.FederalTaxFile);
        }

        // Load state tax brackets from file if specified
        if (!string.IsNullOrWhiteSpace(config.StateTaxFile)) {
            config.StateTaxBrackets = LoadStateTaxBrackets(config.StateTaxFile);
        }

        // Validate that we have tax brackets from somewhere
        if (config.TaxBrackets == null) {
            throw new InvalidOperationException(
                "No federal tax brackets provided. Either specify 'federalTaxFile' or provide inline 'taxBrackets'.");
        }

        ValidateConfiguration(config);
        return config;
    }

    private TaxBrackets LoadTaxBrackets(string filePath)
    {
        if (!File.Exists(filePath)) {
            throw new FileNotFoundException($"Federal tax file not found: {filePath}");
        }

        var json = File.ReadAllText(filePath);
        var brackets = JsonSerializer.Deserialize<TaxBrackets>(json, JsonOptions);

        if (brackets == null) {
            throw new InvalidOperationException($"Failed to deserialize federal tax file: {filePath}");
        }

        return brackets;
    }

    private StateTaxBrackets LoadStateTaxBrackets(string filePath)
    {
        if (!File.Exists(filePath)) {
            throw new FileNotFoundException($"State tax file not found: {filePath}");
        }

        var json = File.ReadAllText(filePath);
        var brackets = JsonSerializer.Deserialize<StateTaxBrackets>(json, JsonOptions);

        if (brackets == null) {
            throw new InvalidOperationException($"Failed to deserialize state tax file: {filePath}");
        }

        return brackets;
    }

    private void ValidateConfiguration(RetirementConfiguration config)
    {
        if (config.Personal.CurrentAge < 0 || config.Personal.CurrentAge > 100)
            throw new ArgumentException("Current age must be between 0 and 100");

        if (config.Personal.TargetRetirementAge <= config.Personal.CurrentAge)
            throw new ArgumentException("Target retirement age must be greater than current age");

        if (config.Financial.TargetAnnualSpending <= 0)
            throw new ArgumentException("Target annual spending must be positive");

        if (config.Financial.ExpectedGrowthRate < 0 || config.Financial.ExpectedGrowthRate > 1)
            throw new ArgumentException("Expected growth rate must be between 0 and 1");

        if (config.Financial.InflationRate < 0 || config.Financial.InflationRate > 1)
            throw new ArgumentException("Inflation rate must be between 0 and 1");

        if (config.Accounts.Balance401k < 0 || config.Accounts.BalanceRothIRA < 0 || config.Accounts.BalanceTaxable < 0)
            throw new ArgumentException("Account balances cannot be negative");

        if (config.Accounts.RothContributionBasis > config.Accounts.BalanceRothIRA)
            throw new ArgumentException("Roth contribution basis cannot exceed total Roth IRA balance");

        if (config.Accounts.TaxableCostBasis > config.Accounts.BalanceTaxable)
            throw new ArgumentException("Taxable cost basis cannot exceed total taxable balance");
    }
}