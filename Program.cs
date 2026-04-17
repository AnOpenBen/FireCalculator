using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using RetirementCalculator.Models.Configuration;
using RetirementCalculator.Services.Calculators;
using RetirementCalculator.Services.Configuration;
using RetirementCalculator.Services.Projection;
using RetirementCalculator.Services.Withdrawal;

// Set up dependency injection
var services = new ServiceCollection();

services.AddSingleton<IConfigurationLoader, JsonConfigurationLoader>();
services.AddSingleton<ITaxCalculator, TaxCalculator>();
services.AddSingleton<IRMDCalculator, RMDCalculator>();
services.AddSingleton<IWithdrawalStrategy, TaxOptimizedWithdrawalStrategy>();
services.AddSingleton<IProjectionEngine, ProjectionEngine>();
services.AddSingleton<IFireCalculator, FireCalculator>();

var serviceProvider = services.BuildServiceProvider();

// Parse command line arguments
var configPath = args.Length > 0 ? args[0] : "config.json";
var stateTaxPath = args.Length > 1 ? args[1] : null;

try {
    var configLoader = serviceProvider.GetRequiredService<IConfigurationLoader>();
    var config = configLoader.LoadConfiguration(configPath);

    // Load state tax file if provided
    if (stateTaxPath != null) {
        if (!File.Exists(stateTaxPath)) {
            Console.WriteLine($"Error: State tax file not found: {stateTaxPath}");
            Console.WriteLine();
            Console.WriteLine("Usage: dotnet run [config-file] [state-tax-file]");
            Console.WriteLine("Example: dotnet run config.json states/california.json");
            return 1;
        }

        var stateJson = File.ReadAllText(stateTaxPath);
        var stateTaxBrackets = JsonSerializer.Deserialize<StateTaxBrackets>(
            stateJson,
            new JsonSerializerOptions {
                PropertyNameCaseInsensitive = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            });

        if (stateTaxBrackets != null) {
            config.StateTaxBrackets = stateTaxBrackets;
        }
    }

    var calculator = serviceProvider.GetRequiredService<IFireCalculator>();
    var result = calculator.Calculate(config);

    // Display results
    Console.WriteLine("=================================================================");
    Console.WriteLine("           FIRE RETIREMENT CALCULATOR");
    Console.WriteLine("=================================================================");
    Console.WriteLine();

    // Configuration Summary
    Console.WriteLine("CONFIGURATION SUMMARY");
    Console.WriteLine("-----------------------------------------------------------------");
    Console.WriteLine($"Current Age:              {config.Personal.CurrentAge}");
    Console.WriteLine(
        $"Target Retirement Age:    {config.Personal.TargetRetirementAge} ({config.Personal.TargetRetirementAge - config.Personal.CurrentAge} years)");
    Console.WriteLine();
    Console.WriteLine("Annual Contributions:");
    Console.WriteLine(
        $"  401(k):     ${config.Financial.AnnualContribution401k:N0}{FormatIncrease(config.Financial.AnnualContribution401kIncrease)}");
    Console.WriteLine(
        $"  Roth IRA:   ${config.Financial.AnnualContributionRothIRA:N0}{FormatIncrease(config.Financial.AnnualContributionRothIRAIncrease)}");
    Console.WriteLine(
        $"  Taxable:    ${config.Financial.AnnualContributionTaxable:N0}{FormatIncrease(config.Financial.AnnualContributionTaxableIncrease)}");
    var totalContribution = config.Financial.AnnualContribution401k +
                            config.Financial.AnnualContributionRothIRA +
                            config.Financial.AnnualContributionTaxable;
    Console.WriteLine($"  TOTAL:      ${totalContribution:N0}");
    Console.WriteLine();
    Console.WriteLine($"Target Spending:          ${config.Financial.TargetAnnualSpending:N0} (today's dollars)");

    // Calculate what this will be at retirement due to inflation
    var yearsToRetirement = config.Personal.TargetRetirementAge - config.Personal.CurrentAge;
    var inflationMultiplier = (decimal)Math.Pow((double)(1 + config.Financial.InflationRate), yearsToRetirement);
    var inflatedSpending = config.Financial.TargetAnnualSpending * inflationMultiplier;
    Console.WriteLine(
        $"                          ${inflatedSpending:N0} (at retirement in {config.Personal.TargetRetirementAge - config.Personal.CurrentAge} years)");

    Console.WriteLine($"Growth Rate:              {config.Financial.ExpectedGrowthRate:P1}");
    Console.WriteLine($"Inflation Rate:           {config.Financial.InflationRate:P1}");
    var realGrowth = (1 + config.Financial.ExpectedGrowthRate) / (1 + config.Financial.InflationRate) - 1;
    Console.WriteLine($"Real Growth Rate:         {realGrowth:P2}");
    Console.WriteLine();

    Console.WriteLine("Tax Filing:");
    if (config.TaxBrackets != null && !string.IsNullOrWhiteSpace(config.TaxBrackets.FilingStatus)) {
        Console.WriteLine($"  Federal Status:         {config.TaxBrackets.FilingStatus}");
    } else {
        Console.WriteLine("  Federal Status:         Not specified");
    }

    if (config.StateTaxBrackets != null && !string.IsNullOrWhiteSpace(config.StateTaxBrackets.StateName)) {
        Console.WriteLine($"  State:                  {config.StateTaxBrackets.StateName}");
    } else {
        Console.WriteLine("  State:                  No state income tax");
    }
    Console.WriteLine();

    Console.WriteLine("Current Balances:");
    Console.WriteLine($"  401(k):     ${config.Accounts.Balance401k:N0}");
    Console.WriteLine($"  Roth IRA:   ${config.Accounts.BalanceRothIRA:N0} (Contributions: ${config.Accounts.RothContributionBasis:N0})");
    var taxableGains = config.Accounts.BalanceTaxable - config.Accounts.TaxableCostBasis;
    Console.WriteLine(
        $"  Taxable:    ${config.Accounts.BalanceTaxable:N0} (Cost Basis: ${config.Accounts.TaxableCostBasis:N0}, Gains: ${taxableGains:N0})");
    Console.WriteLine($"  TOTAL:      ${result.CurrentTotalBalance:N0}");
    Console.WriteLine();

    // FIRE Analysis
    Console.WriteLine("FIRE ANALYSIS");
    Console.WriteLine("-----------------------------------------------------------------");

    // Full FIRE Status
    Console.WriteLine("FULL FIRE (Retire Immediately)");
    if (result.HasReachedFullFire) {
        Console.WriteLine("  Status:   ✓ REACHED");
        Console.WriteLine($"  Age:      {result.FullFireAge} (current age)");
        Console.WriteLine($"  Surplus:  ${result.FullFireSurplus:N0}");
        Console.WriteLine();
        Console.WriteLine("  You can retire NOW and sustain your target spending!");
        Console.WriteLine(
            $"  Your ${result.CurrentTotalBalance:N0} portfolio supports ${config.Financial.TargetAnnualSpending:N0}/year withdrawals.");
    } else if (result.FullFireAge.HasValue) {
        Console.WriteLine("  Status:   ✗ NOT YET");
        Console.WriteLine($"  Age:      {result.FullFireAge} ({result.FullFireAge - config.Personal.CurrentAge} years away)");
        var totalContrib = config.Financial.AnnualContribution401k +
                           config.Financial.AnnualContributionRothIRA +
                           config.Financial.AnnualContributionTaxable;
        Console.WriteLine($"  With ${totalContrib:N0}/year contributions, you'll reach Full FIRE at age {result.FullFireAge}.");
    } else {
        Console.WriteLine("  Status:   ✗ Will NOT reach Full FIRE");
    }
    Console.WriteLine();
    Console.WriteLine($"  Required Balance (today): ${result.RequiredBalanceForFullFire:N0}");
    Console.WriteLine($"  Current Balance:          ${result.CurrentTotalBalance:N0}");
    Console.WriteLine();

    // Coast FIRE Status
    Console.WriteLine("COAST FIRE (Stop Contributing, Retire at Target Age)");
    if (result.HasReachedCoastFire) {
        Console.WriteLine("  Status:   ✓ REACHED");
        Console.WriteLine($"  Age:      {result.CoastFireAge} (current age)");
        Console.WriteLine($"  Surplus:  ${result.CoastFireSurplus:N0}");
        Console.WriteLine();
        Console.WriteLine("  You can stop contributing now. With 0% contributions,");
        Console.WriteLine(
            $"  your portfolio will grow to ${result.ProjectedRetirementBalance:N0} by age {config.Personal.TargetRetirementAge}.");
    } else if (result.CoastFireAge.HasValue) {
        Console.WriteLine("  Status:   ✗ NOT YET");
        Console.WriteLine($"  Age:      {result.CoastFireAge} ({result.CoastFireAge - config.Personal.CurrentAge} years away)");
        var totalContrib = config.Financial.AnnualContribution401k +
                           config.Financial.AnnualContributionRothIRA +
                           config.Financial.AnnualContributionTaxable;
        Console.WriteLine($"  With ${totalContrib:N0}/year contributions, you'll reach Coast FIRE at age {result.CoastFireAge}.");
    } else {
        Console.WriteLine("  Status:   ✗ Will NOT reach Coast FIRE before retirement");
    }
    Console.WriteLine();
    Console.WriteLine($"  Required Balance (at retirement): ${result.RequiredRetirementBalanceForCoastFire:N0}");
    Console.WriteLine($"  Required Balance (today):         ${result.RequiredBalanceForCoastFire:N0}");
    Console.WriteLine($"  Current Balance:                  ${result.CurrentTotalBalance:N0}");
    Console.WriteLine();

    // Retirement Projection (sample years)
    Console.WriteLine($"RETIREMENT PROJECTION (Ages {config.Personal.TargetRetirementAge}-{config.Financial.MaxProjectionAge})");
    Console.WriteLine("-----------------------------------------------------------------");
    Console.WriteLine("Year  Age  Total Balance  Withdrawal   Tax      401k     Roth    Taxable");

    var projectionCount = result.YearByYearProjection.Count;
    var displayCount = Math.Min(10, projectionCount);

    for (var i = 0; i < displayCount; i++) {
        var proj = result.YearByYearProjection[i];
        Console.Write($"{proj.Year}  {proj.Age}   ");
        Console.Write($"${FormatLarge(proj.TotalBalance),11}  ");
        Console.Write($"${proj.Withdrawal,8:N0}  ");
        Console.Write($"${proj.Tax,6:N0}  ");
        Console.Write($"${FormatLarge(proj.Balance401k),7}  ");
        Console.Write($"${FormatLarge(proj.BalanceRoth),6}  ");
        Console.Write($"${FormatLarge(proj.BalanceTaxable),7}");

        if (proj.IsRMDYear && i == 0)
            Console.Write(" (RMD starts)");

        Console.WriteLine();
    }

    if (projectionCount > displayCount) {
        Console.WriteLine($"... ({projectionCount - displayCount} more years)");

        var lastProj = result.YearByYearProjection[projectionCount - 1];
        Console.Write($"{lastProj.Year}  {lastProj.Age}   ");
        Console.Write($"${FormatLarge(lastProj.TotalBalance),11}  ");
        Console.Write($"${lastProj.Withdrawal,8:N0}  ");
        Console.Write($"${lastProj.Tax,6:N0}  ");
        Console.Write($"${FormatLarge(lastProj.Balance401k),7}  ");
        Console.Write($"${FormatLarge(lastProj.BalanceRoth),6}  ");
        Console.Write($"${FormatLarge(lastProj.BalanceTaxable),7}");
        Console.WriteLine();
    }

    Console.WriteLine();

    // Summary
    Console.WriteLine("SUMMARY");
    Console.WriteLine("-----------------------------------------------------------------");
    Console.WriteLine($"Total lifetime taxes: ${result.TotalLifetimeTaxes:N0}");

    if (config.StateTaxBrackets != null && !string.IsNullOrWhiteSpace(config.StateTaxBrackets.StateName)) {
        // Calculate federal and state tax totals from projections
        // Note: This is a simplified calculation - ideally we'd track this in the result
        var totalWithdrawals = result.YearByYearProjection.Sum(p => p.Withdrawal);
        Console.WriteLine("  Federal taxes:      (calculated in projection)");
        Console.WriteLine($"  State taxes ({config.StateTaxBrackets.StateName}): (calculated in projection)");
    }

    Console.WriteLine($"Average tax rate: {result.AverageEffectiveTaxRate:P1}");

    if (result.PortfolioDepletionAge.HasValue) {
        Console.WriteLine($"Portfolio depletes: Age {result.PortfolioDepletionAge}");
    } else {
        Console.WriteLine($"Portfolio depletes: Age {config.Financial.MaxProjectionAge}+ (or never)");
    }

    Console.WriteLine();
    Console.WriteLine("=================================================================");
} catch (Exception ex) {
    Console.WriteLine($"Error: {ex.Message}");
    Console.WriteLine();
    Console.WriteLine("Usage: dotnet run [config-file]");
    Console.WriteLine();
    Console.WriteLine("In your config.json, specify tax files:");
    Console.WriteLine();
    Console.WriteLine("  {");
    Console.WriteLine("    \"federalTaxFile\": \"federal/single.json\",");
    Console.WriteLine("    \"stateTaxFile\": \"states/california.json\"");
    Console.WriteLine("  }");
    Console.WriteLine();
    Console.WriteLine("Available federal tax files:");
    Console.WriteLine("  federal/single.json          - Single filers");
    Console.WriteLine("  federal/married-joint.json   - Married filing jointly");
    Console.WriteLine("  federal/married-separate.json - Married filing separately");
    Console.WriteLine("  federal/head-of-household.json - Head of household");
    Console.WriteLine();
    Console.WriteLine("Available state tax files:");
    Console.WriteLine("  states/california.json   - California (high tax)");
    Console.WriteLine("  states/newyork.json      - New York (high tax)");
    Console.WriteLine("  states/washington.json   - Washington (capital gains only)");
    Console.WriteLine("  states/texas.json        - Texas (no income tax)");
    Console.WriteLine("  states/florida.json      - Florida (no income tax)");
    Console.WriteLine();
    Console.WriteLine("Set stateTaxFile to null for no state tax:");
    Console.WriteLine("  \"stateTaxFile\": null");
    return 1;
}

return 0;

static string FormatLarge(decimal value)
{
    if (value >= 1_000_000)
        return $"{value / 1_000_000:F1}M";
    if (value >= 1_000)
        return $"{value / 1_000:F0}k";

    return value.ToString("N0");
}

static string FormatIncrease(decimal growthRate)
{
    return growthRate > 0 ? $" (+{growthRate:P1}/yr)" : "";
}