namespace PawnCloud.PawnTickets.Dto;

public class CustomerPawnItemDto
{
    public int Id { get; set; }
    public string PawnItemNumber { get; set; }
    public int Quantity { get; set; }
    public int? ItemListing { get; set; }
    public string ItemListingDescription { get; set; }
    public int? ItemStatus { get; set; }
    public string ItemStatusDescription { get; set; }
    public string Description { get; set; }
    public int? GoldType { get; set; }
    public string GoldTypePurity { get; set; }
    public decimal Weight { get; set; }
    public decimal Length { get; set; }
    public string Brand { get; set; }
}