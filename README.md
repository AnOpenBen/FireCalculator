# RetirementCalculator

A .NET 8.0 console application for advanced FIRE (Financial Independence, Retire Early) retirement planning. Calculate
your Full FIRE and Coast FIRE milestones, project retirement income with tax-optimized withdrawals, and analyze
different scenarios across multiple account types.

## Features

- **Full FIRE Calculation** - Determine the portfolio balance needed to retire immediately and sustain your target
  spending
- **Coast FIRE Calculation** - Find the balance needed to stop contributing while still reaching your retirement goal
- **Year-by-Year Projections** - Simulate retirement from your target age through end of life
- **Tax-Optimized Withdrawals** - Smart sequencing across 401k, Roth IRA, and taxable accounts
- **RMD Compliance** - Required Minimum Distributions starting at age 73 (SECURE Act 2.0)
- **Federal & State Taxes** - Comprehensive tax bracket modeling with inflation adjustment
- **Multiple Filing Statuses** - Single, married filing jointly, married filing separately, head of household

## Prerequisites

- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

## Installation

```bash
git clone <repository-url>
cd RetirementCalculator
dotnet build
```

## Usage

```bash
# Basic usage with default config
dotnet run

# Specify a config file
dotnet run -- config.json
```

## Configuration

Edit `config.json` to set your financial details:

```json
{
   "accounts": {
      "balance401k": 100000,
      "balanceRothIRA": 14000,
      "rothContributionBasis": 14000,
      "balanceTaxable": 10000,
      "taxableCostBasis": 4000
   },
   "personal": {
      "currentAge": 25,
      "targetRetirementAge": 67
   },
   "financial": {
      "targetAnnualSpending": 75000,
      "expectedGrowthRate": 0.07,
      "inflationRate": 0.03,
      "annualContribution401k": 15000,
      "annualContributionRothIRA": 3000,
      "annualContributionTaxable": 0,
      "maxProjectionAge": 100
   },
   "federalTaxFile": "tax-brackets/federal/single.json",
   "stateTaxFile": "tax-brackets/state/california.json"
}
```

### Configuration Options

| Section       | Field                       | Description                                           |
|---------------|-----------------------------|-------------------------------------------------------|
| **accounts**  | `balance401k`               | Current 401k balance                                  |
|               | `balanceRothIRA`            | Current Roth IRA balance                              |
|               | `rothContributionBasis`     | Roth contributions (for tax-free withdrawal tracking) |
|               | `balanceTaxable`            | Current taxable brokerage account balance             |
|               | `taxableCostBasis`          | Cost basis for capital gains calculation              |
| **personal**  | `currentAge`                | Your current age                                      |
|               | `targetRetirementAge`       | Planned retirement age                                |
| **financial** | `targetAnnualSpending`      | Desired annual spending in retirement                 |
|               | `expectedGrowthRate`        | Expected annual investment return (e.g., 0.07 for 7%) |
|               | `inflationRate`             | Expected annual inflation (e.g., 0.03 for 3%)         |
|               | `annualContribution401k`    | Yearly 401k contributions                             |
|               | `annualContributionRothIRA` | Yearly Roth IRA contributions                         |
|               | `annualContributionTaxable` | Yearly taxable account contributions                  |
|               | `maxProjectionAge`          | End age for retirement projections                    |

## Tax Brackets

Pre-configured tax brackets are provided in the `tax-brackets/` directory:

### Federal

- `single.json`
- `married-joint.json`
- `married-separate.json`
- `head-of-household.json`

### State

- `california.json` - High income tax state
- `newyork.json` - High income tax state
- `colorado.json` - Flat tax state
- `washington.json` - Capital gains only
- `texas.json` - No state income tax
- `florida.json` - No state income tax

## Output

The calculator displays:

1. **Configuration Summary** - Your input parameters
2. **FIRE Analysis**
    - Full FIRE required balance
    - Coast FIRE required balance
3. **Retirement Projection** - Year-by-year breakdown including:
    - Total portfolio balance
    - Annual withdrawals
    - Tax liability
    - Account-specific balances
4. **Summary Statistics**
    - Total lifetime taxes
    - Average effective tax rate
    - Portfolio depletion age (if applicable)

## Project Structure

```
RetirementCalculator/
├── Models/
│   ├── Accounts/          # Account types (401k, Roth, Taxable)
│   ├── Configuration/     # Config and tax bracket models
│   └── Results/           # Output data structures
├── Services/
│   ├── Calculators/       # FIRE, tax, and RMD calculators
│   ├── Configuration/     # Config file loading
│   ├── Projection/        # Year-by-year simulation
│   └── Withdrawal/        # Tax-optimized withdrawal strategies
├── tax-brackets/          # Pre-configured tax files
├── config.json            # User configuration
└── Program.cs             # Entry point
```

## How It Works

### Withdrawal Strategy

The tax-optimized withdrawal strategy follows this priority:

1. **RMDs first** - Required minimum distributions from 401k at age 73+
2. **Fill standard deduction** - Withdraw from 401k at 0% effective rate
3. **Compare marginal rates** - Withdraw from account with lower marginal tax rate
4. **Roth last** - Tax-free withdrawals as final source

### FIRE Calculations

The calculator uses binary search to find the minimum portfolio balance that:

- Sustains your target spending through your maximum projection age
- Accounts for inflation on both spending and tax brackets
- Ensures after-tax withdrawals meet your needs

## License

MIT