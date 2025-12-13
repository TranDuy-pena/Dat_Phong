namespace WebApplication4.Models.ViewModels
{
    public class RevenuePoint { public string Label { get; set; } = ""; public decimal Sum { get; set; } }
    public class CustomerBrief
    {
        public string Id { get; set; } = "";
        public string Email { get; set; } = "";
        public string? Name { get; set; }
        public int Orders { get; set; }
        public decimal Spent { get; set; }
        public string Rank => Spent switch { >= 50_000_000 => "VIP", >= 10_000_000 => "Gold", >= 3_000_000 => "Silver", _ => "Member" };
    }
}
