namespace ArchitecturalHomework.Models;

public class OrderItem
{   
    public Guid OrderId { get; set; }
    public Guid ProductId { get; set; }
    
    public Order Order { get; set; }
    public Product Product { get; set; }

    public int Quantity
    {
        get => _quantity;
        set
        {
            if (value <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "Value cannot be less than or equal to 0");
            }

            _quantity = value;
        }
    }

    public decimal Price
    {
        get => _price;
        init
        {
            if (value < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "Value cannot be less than 0");
            }

            _price = value;
        }
    }

    private int _quantity;
    private readonly decimal _price;
}