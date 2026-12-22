using ArchitecturalHomework.Services;

namespace ArchitecturalHomework.Tests.Services;

public class DiscountServiceTests
{
    [Theory]
    [InlineData(1000, 900)]
    [InlineData(500, 450)]
    [InlineData(100, 90)]
    [InlineData(0, 0)]
    public void Calculation_ShouldApplyTenPercentDiscount(decimal price, decimal expected)
    {
        DiscountService service = new DiscountService();
        
        decimal result = service.Calculation(price);
        
        Assert.Equal(expected, result);
    }
    
}