namespace HomeCleaning.Application.Interfaces;

/// <summary>Bam va kiem tra mat khau. Khong bao gio luu mat khau dang van ban thuan.</summary>
public interface IPasswordService
{
    string Hash(string password);
    bool Verify(string hash, string password);
}
