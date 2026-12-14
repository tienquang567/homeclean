namespace HomeCleaning.Application.Common;

/// <summary>Kiem tra anh tai len theo noi dung file (D39), khong tin phan mo rong hay Content-Type.</summary>
public static class ImageFiles
{
    public const long MaxBytes = 2 * 1024 * 1024;

    /// <summary>Tra ve phan mo rong (".jpg", ".png", ".webp") neu byte dau file dung dinh dang, nguoc lai null.</summary>
    public static string? DetectExtension(ReadOnlySpan<byte> data)
    {
        if (data.Length >= 3 && data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF)
            return ".jpg";

        ReadOnlySpan<byte> png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        if (data.Length >= 8 && data[..8].SequenceEqual(png))
            return ".png";

        // RIFF....WEBP
        if (data.Length >= 12 && data[..4].SequenceEqual("RIFF"u8) && data.Slice(8, 4).SequenceEqual("WEBP"u8))
            return ".webp";

        return null;
    }
}
