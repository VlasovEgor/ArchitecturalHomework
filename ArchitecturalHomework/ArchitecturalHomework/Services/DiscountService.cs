namespace ArchitecturalHomework.Services;

public class DiscountService
{   
    private const decimal DISCOUNT = 0.1m;
    
    public decimal Calculation(decimal purePrice)
    {
        return purePrice * (1-DISCOUNT);
    }
}