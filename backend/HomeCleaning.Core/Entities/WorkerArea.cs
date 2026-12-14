namespace HomeCleaning.Core.Entities;

/// <summary>Khu vuc nhan vien nhan viec (D30). Khoa chinh ghep WorkerId + DistrictId.</summary>
public class WorkerArea
{
    public int WorkerId { get; set; }
    public int DistrictId { get; set; }

    public WorkerProfile Worker { get; set; } = null!;
    public District District { get; set; } = null!;
}
