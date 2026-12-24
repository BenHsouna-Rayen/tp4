namespace MovieRental.Models;

public class MembershipType
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal SignUpFee { get; set; }
    public int DurationInMonths { get; set; }
    public decimal DiscountRate { get; set; }
    public ICollection<Customer> Customers { get; set; } = new List<Customer>();
}
