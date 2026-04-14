# Federal Tax Configurations

This directory contains federal tax bracket configurations for different filing statuses (2024 tax year).

## Available Filing Statuses

- **single.json** - Single filers
- **married-joint.json** - Married filing jointly
- **married-separate.json** - Married filing separately
- **head-of-household.json** - Head of household

## How to Use

In your `config.json`, specify which federal tax file to use:

```json
{
  "accounts": { ... },
  "personal": { ... },
  "financial": { ... },
  "federalTaxFile": "federal/single.json",
  "stateTaxFile": "states/california.json"
}
```

## Filing Status Comparison

### Standard Deduction (2024)

| Filing Status             | Standard Deduction |
|---------------------------|--------------------|
| Single                    | $14,600            |
| Married Filing Jointly    | $29,200            |
| Married Filing Separately | $14,600            |
| Head of Household         | $21,900            |

### Income Tax Brackets (2024)

#### Single

- 10%: $0 - $11,600
- 12%: $11,600 - $47,150
- 22%: $47,150 - $100,525
- 24%: $100,525 - $191,950
- 32%: $191,950 - $243,725
- 35%: $243,725 - $609,350
- 37%: $609,350+

#### Married Filing Jointly

- 10%: $0 - $23,200
- 12%: $23,200 - $94,300
- 22%: $94,300 - $201,050
- 24%: $201,050 - $383,900
- 32%: $383,900 - $487,450
- 35%: $487,450 - $731,200
- 37%: $731,200+

### Capital Gains Tax Brackets (2024)

| Filing Status     | 0%           | 15%                | 20%       |
|-------------------|--------------|--------------------|-----------|
| Single            | $0 - $47,025 | $47,025 - $518,900 | $518,900+ |
| Married Joint     | $0 - $94,050 | $94,050 - $583,750 | $583,750+ |
| Married Separate  | $0 - $47,025 | $47,025 - $291,850 | $291,850+ |
| Head of Household | $0 - $63,000 | $63,000 - $551,350 | $551,350+ |

## Comparing Filing Statuses

### Example: $120k/year retirement spending

**Single:**

- Standard deduction: $14,600
- Typical effective tax rate: ~15-20%

**Married Filing Jointly:**

- Standard deduction: $29,200 (double!)
- 0% capital gains threshold: $94,050 (double!)
- Typical effective tax rate: ~10-15%
- **Saves ~5% in taxes vs single**

### When to Use Each

**Single:**

- You're unmarried
- You're married but filing separately for strategic reasons

**Married Filing Jointly:**

- You're married (almost always better than filing separately)
- Provides the best tax benefits for married couples
- Doubles most brackets and deductions

**Married Filing Separately:**

- Rarely beneficial
- Use only in specific situations (income-based loan repayment, liability protection, etc.)

**Head of Household:**

- You're unmarried
- You pay more than half the cost of maintaining a home
- You have a qualifying dependent
- Better standard deduction and brackets than single

## Tax Savings Example

Withdrawing $150k/year in retirement:

| Filing Status | Annual Tax    | Lifetime (30yr) |
|---------------|---------------|-----------------|
| Single        | ~$22,000      | ~$660,000       |
| Married Joint | ~$15,000      | ~$450,000       |
| **Savings**   | **$7,000/yr** | **$210,000**    |

**Getting married saves you $210k in retirement taxes over 30 years!**

## Updating for New Tax Years

Tax brackets change each year for inflation. To update:

1. Visit [IRS.gov](https://www.irs.gov) for current year brackets
2. Edit the appropriate JSON file
3. Update the rate, floor, and ceiling values
4. Update the standard deduction amount
