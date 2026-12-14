using System.Text.RegularExpressions;
using HomeCleaning.Application.Interfaces;

namespace HomeCleaning.Api.Files;

/// <summary>
/// Luu file tai len o dia (D39): ten GUID, trong thu muc Uploads:RootPath, phuc vu qua duong dan /uploads/...
/// Khong bao gio dung ten file do nguoi dung gui len.
/// </summary>
public partial class LocalFileStorage : IFileStorage
{
    public const string RequestPath = "/uploads";
    private static readonly HashSet<string> AllowedExtensions = [".jpg", ".png", ".webp"];

    public string RootPath { get; }

    public LocalFileStorage(string rootPath)
    {
        RootPath = Path.GetFullPath(rootPath);
        Directory.CreateDirectory(RootPath);
    }

    public async Task<string> SaveAsync(byte[] content, string folder, string extension, CancellationToken ct)
    {
        if (!FolderName().IsMatch(folder)) throw new ArgumentException("Ten thu muc khong hop le.", nameof(folder));
        if (!AllowedExtensions.Contains(extension)) throw new ArgumentException("Phan mo rong khong hop le.", nameof(extension));

        var directory = Path.Combine(RootPath, folder);
        Directory.CreateDirectory(directory);
        var fileName = Guid.NewGuid().ToString("N") + extension;
        await File.WriteAllBytesAsync(Path.Combine(directory, fileName), content, ct);
        return $"{RequestPath}/{folder}/{fileName}";
    }

    public void Delete(string? publicUrl)
    {
        if (string.IsNullOrEmpty(publicUrl) || !publicUrl.StartsWith(RequestPath + "/", StringComparison.Ordinal)) return;

        var relative = publicUrl[(RequestPath.Length + 1)..].Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.GetFullPath(Path.Combine(RootPath, relative));
        // Chan duong dan kieu "../" thoat ra ngoai thu muc uploads
        if (!fullPath.StartsWith(RootPath + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) return;

        try
        {
            File.Delete(fullPath);
        }
        catch (IOException)
        {
            // File dang bi khoa: bo qua, chi de lai mot file thua
        }
    }

    [GeneratedRegex("^[a-z0-9-]+$")]
    private static partial Regex FolderName();
}
