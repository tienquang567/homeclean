using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace HomeCleaning.Application.Common;

/// <summary>Tham so phan trang chung (D36): page mac dinh 1, pageSize mac dinh 20, toi da 50.</summary>
public class PageQuery
{
    [Range(1, int.MaxValue, ErrorMessage = "Trang phải từ 1 trở lên.")]
    public int Page { get; set; } = 1;

    [Range(1, 50, ErrorMessage = "Số dòng mỗi trang từ 1 đến 50.")]
    public int PageSize { get; set; } = 20;
}

/// <summary>Ket qua danh sach co phan trang (D36).</summary>
public class PagedResult<T>
{
    public List<T> Items { get; set; } = [];
    public int Total { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}

public static class PagingExtensions
{
    /// <summary>Dem tong + lay mot trang. Query phai da duoc sap xep truoc khi goi.</summary>
    public static async Task<PagedResult<T>> ToPagedAsync<T>(this IQueryable<T> query, PageQuery page, CancellationToken ct)
    {
        var total = await query.CountAsync(ct);
        var items = await query.Skip((page.Page - 1) * page.PageSize).Take(page.PageSize).ToListAsync(ct);
        return new PagedResult<T> { Items = items, Total = total, Page = page.Page, PageSize = page.PageSize };
    }
}
