namespace RetirementCalculator.Models.Configuration;

public class TaxBracket
{
    public decimal Floor { get; set; }
    public decimal Ceiling { get; set; }
    public decimal Rate { get; set; }
}