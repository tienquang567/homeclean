namespace HomeCleaning.Core.Entities;

/// <summary>Khu vuc phuc vu (D07). Giao dien hien nhan "Khu vuc"; ten bang giu la Districts.</summary>
public class District
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
}
