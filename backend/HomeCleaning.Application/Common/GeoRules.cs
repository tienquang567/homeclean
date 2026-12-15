using System.ComponentModel.DataAnnotations;

namespace HomeCleaning.Application.Common;

/// <summary>Moi phep tinh vi tri nam o day (D57). Khoang cach la duong chim bay, khong phai duong di that.</summary>
public static class GeoRules
{
    // Khung bao quanh Ha Noi: chan diem ghim nham
    public const double MinLatitude = 20.5, MaxLatitude = 21.4;
    public const double MinLongitude = 105.2, MaxLongitude = 106.1;

    /// <summary>Canh o luoi lam mo vi tri (do), khoang 550 m x 520 m -> lech toi da khoang 400 m.</summary>
    public const double BlurStep = 0.005;

    /// <summary>cos(21 do): 1 do kinh tuyen o Ha Noi ngan hon 1 do vi tuyen. Dung khi sap xep trong SQL.</summary>
    public const double LongitudeScale = 0.9336;

    private const double EarthRadiusKm = 6371;

    /// <summary>Du cap hoac bo trong ca hai, va nam trong vung Ha Noi.</summary>
    public static IEnumerable<ValidationResult> Validate(double? latitude, double? longitude, string latitudeName, string longitudeName)
    {
        if (latitude is null && longitude is null) yield break;
        if (latitude is null || longitude is null)
            yield return new ValidationResult("Vị trí trên bản đồ chưa đủ, vui lòng ghim lại.", [latitudeName]);
        else if (latitude is not (>= MinLatitude and <= MaxLatitude) || longitude is not (>= MinLongitude and <= MaxLongitude))
            yield return new ValidationResult("Vị trí ghim phải nằm trong Hà Nội.", [latitudeName]);
    }

    public static double Blur(double value) => Math.Round(value / BlurStep, MidpointRounding.AwayFromZero) * BlurStep;

    /// <summary>Haversine, lam tron 0,1 km. Thieu mot trong hai diem -> null.</summary>
    public static double? DistanceKm(double? lat1, double? lng1, double? lat2, double? lng2)
    {
        if (lat1 is not { } a1 || lng1 is not { } o1 || lat2 is not { } a2 || lng2 is not { } o2) return null;
        var sinLat = Math.Sin(double.DegreesToRadians(a2 - a1) / 2);
        var sinLng = Math.Sin(double.DegreesToRadians(o2 - o1) / 2);
        var h = sinLat * sinLat
                + Math.Cos(double.DegreesToRadians(a1)) * Math.Cos(double.DegreesToRadians(a2)) * sinLng * sinLng;
        return Math.Round(2 * EarthRadiusKm * Math.Asin(Math.Sqrt(Math.Min(1, h))), 1);
    }
}
