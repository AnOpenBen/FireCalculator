# State Tax Configurations

This directory contains state tax bracket configurations for different states.

## Available States

- **california.json** - California (high tax: up to 12.3%)
- **newyork.json** - New York (high tax: up to 10.9%)
- **washington.json** - Washington (no income tax, but 7% capital gains tax on income >$250k)
- **texas.json** - Texas (no state income tax)
- **florida.json** - Florida (no state income tax)

## How to Use

### Option 1: Inline in config.json

Add the `stateTaxBrackets` section directly to your `config.json`:

```json
{
  "accounts": { ... },
  "personal": { ... },
  "financial": { ... },
  "taxBrackets": { ... },
  "stateTaxBrackets": {
    "stateName": "California",
    "standardDeduction": 5363,
    "ordinaryIncome": [
      { "floor": 0, "ceiling": 10412, "rate": 0.01 },
      ...
    ],
    "capitalGains": [
      { "floor": 0, "ceiling": 999999999, "rate": 0.123 }
    ]
  }
}
```

### Option 2: Copy from State Files

1. Open the state file you want (e.g., `states/california.json`)
2. Copy the entire contents
3. Paste it into the `stateTaxBrackets` section of your `config.json`

### Option 3: No State Tax

For states with no income tax (TX, FL, WA*, etc.) or if you want to exclude state taxes:

1. **Omit** the `stateTaxBrackets` field entirely, OR
2. Set it to `null`

```json
{
  ...
  "stateTaxBrackets": null
}
```

## Comparing States

To see the impact of living in different states:

1. Run calculator with California taxes
2. Note the total lifetime taxes
3. Switch to Texas (no state tax)
4. Compare the difference

Example difference on $120k/year spending over 30 years:

- California: ~$4.5M total taxes
- Texas: ~$4.0M total taxes
- **Savings: ~$500k** by living in Texas

## Tax Brackets

All brackets are for **single filers** and based on 2024 tax year data.

**Note**: Tax laws change frequently. Update these files with current year rates for accurate projections.

## Adding Your Own State

Create a new JSON file with this structure:

```json
{
  "stateName": "YourState",
  "standardDeduction": 0,
  "ordinaryIncome": [
    { "floor": 0, "ceiling": 50000, "rate": 0.05 },
    { "floor": 50000, "ceiling": 999999999, "rate": 0.07 }
  ],
  "capitalGains": [
    { "floor": 0, "ceiling": 999999999, "rate": 0.05 }
  ]
}
```

**Capital Gains Notes**:

- Most states tax capital gains as ordinary income (same brackets)
- Some states (CA, NY) tax all capital gains at top marginal rate
- Some states (TX, FL, NV, WY, SD) have no capital gains tax
- Washington has a special 7% capital gains tax on gains >$250k
