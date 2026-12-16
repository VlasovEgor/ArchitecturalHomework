namespace ArchitecturalHomework.Services;

public class DiscountService
{   
    private const float DISCOUNT = 0.1f;
    
    public decimal Calculation(decimal purePrice)
    {
        return purePrice * (decimal)(1-DISCOUNT);
    }
}