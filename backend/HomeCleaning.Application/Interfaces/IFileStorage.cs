namespace HomeCleaning.Application.Interfaces;

/// <summary>Luu file nguoi dung tai len (D39). Cai dat o Api (luu o dia, phuc vu qua /uploads).</summary>
public interface IFileStorage
{
    /// <summary>Luu noi dung voi ten GUID trong thu muc con; tra ve duong dan cong khai, vi du "/uploads/services/abc.png".</summary>
    Task<string> SaveAsync(byte[] content, string folder, string extension, CancellationToken ct);

    /// <summary>Xoa file theo duong dan cong khai da tra ve tu SaveAsync. Khong loi neu file khong ton tai.</summary>
    void Delete(string? publicUrl);
}
