# HomeClean: website đặt dịch vụ dọn dẹp tại nhà ở Hà Nội

Khách chọn dịch vụ theo giá niêm yết và đặt lịch. Nhân viên đã được duyệt xem việc mới trong khu vực của mình và tự nhận, ai nhận trước được trước. Quản trị viên quản lý dịch vụ, nhân viên, đơn và thu 5% hoa hồng trên mỗi đơn hoàn thành.

| Vai trò | Làm được gì |
|---|---|
| Khách hàng | Xem dịch vụ, đặt lịch, theo dõi và huỷ đơn, đánh giá nhân viên |
| Nhân viên | Khai hồ sơ và khu vực làm việc, nhận việc, bắt đầu, hoàn thành, bỏ nhận, xem ví, gửi yêu cầu nạp/rút |
| Quản trị viên | Duyệt nhân viên, quản lý danh mục, dịch vụ, người dùng, đơn, đánh giá, hoa hồng và ví; xem nhân viên gần nhất của đơn chưa ai nhận |

Khách ghim nhà và nhân viên ghim nơi xuất phát trên bản đồ (không bắt buộc) để việc gần hiện trước. Ảnh nền bản đồ lấy từ OpenStreetMap nên **cần mạng**; mất mạng thì các phần khác vẫn chạy.

**Công nghệ:** ASP.NET Core 9, Entity Framework Core 9, SQL Server 2022 Express, Vue 3, Vite, Vuetify 3.

```text
backend/
  HomeCleaning.Core             Các bảng dữ liệu (entity) và enum
  HomeCleaning.Application      Nghiệp vụ: đặt đơn, nhận việc, ví, đánh giá
  HomeCleaning.Infrastructure   Database, migration, mật khẩu, token, dữ liệu demo
  HomeCleaning.Api              REST API và job nền
  HomeCleaning.Tests            Test tự động
frontend/home-cleaning-client   Giao diện web
```

## Cài đặt lần đầu

Cần có: .NET SDK 9 (từ 9.0.306), Node.js 20.19 trở lên, SQL Server với instance `.\SQLEXPRESS`. Nếu instance của bạn tên khác, sửa `ConnectionStrings:DefaultConnection` trong `backend/HomeCleaning.Api/appsettings.json`.

Chạy các bước sau **đúng thứ tự** trong PowerShell, bắt đầu từ thư mục gốc của dự án.

**1. Đặt khoá và mật khẩu.** Các giá trị này lưu riêng trên máy, không nằm trong Git. Hãy thay bằng giá trị của bạn:

```powershell
cd backend/HomeCleaning.Api
dotnet user-secrets set "Jwt:Key" "<chuỗi ngẫu nhiên từ 32 ký tự>"
dotnet user-secrets set "Seed:AdminEmail" "admin@example.com"
dotnet user-secrets set "Seed:AdminPassword" "<mật khẩu Admin>"
dotnet user-secrets set "Seed:DemoPassword" "<mật khẩu chung của tài khoản demo>"
```

Mật khẩu dài 8–100 ký tự, gồm cả chữ và số. Thiếu `Jwt:Key` thì bước 2 và backend đều báo lỗi.

**2. Tạo database** `HomeCleaning` cùng 5 danh mục và 12 khu vực:

```powershell
cd ..
dotnet tool restore
dotnet tool run dotnet-ef database update --project HomeCleaning.Infrastructure --startup-project HomeCleaning.Api
```

**3. Tạo tài khoản Admin và dữ liệu demo** (tuỳ chọn). Bỏ qua bước này thì Admin vẫn được tạo khi backend chạy lần đầu:

```powershell
cd HomeCleaning.Api
dotnet run --launch-profile http -- --seed-demo
```

**4. Cài thư viện giao diện:**

```powershell
cd ../../frontend/home-cleaning-client
npm install
```

## Chạy dự án

Mở hai cửa sổ PowerShell ở thư mục gốc:

```powershell
# Cửa sổ 1: backend
cd backend/HomeCleaning.Api
dotnet run --launch-profile http
```

```powershell
# Cửa sổ 2: giao diện
cd frontend/home-cleaning-client
npm run dev
```

| Địa chỉ | Là gì |
|---|---|
| http://localhost:5173 | Website |
| http://localhost:5073/swagger | Danh sách và thử API |
| http://localhost:5073/api/v1/health/db | Kiểm tra kết nối database. Chạy đúng thì có `"status":"ok"` |

Cũng có thể mở `backend/HomeCleaning.sln` bằng Visual Studio và bấm F5 thay cho cửa sổ 1.

## Tài khoản demo

Có sau khi chạy `--seed-demo`. Tất cả dùng chung mật khẩu `Seed:DemoPassword`. Admin đăng nhập bằng `Seed:AdminEmail` và `Seed:AdminPassword`.

| Tài khoản | Vai trò | Dùng để thử |
|---|---|---|
| `khach1@demo.local` | Khách | Đơn hoàn thành **chưa đánh giá**, đơn đã có nhân viên, đơn đang chờ |
| `khach2@demo.local` | Khách | Đơn sắp bắt đầu, đơn bị Admin huỷ, đơn bị nhân viên bỏ nhận |
| `khach3@demo.local` | Khách | Đơn đang làm, đơn hết hạn, đánh giá bị ẩn |
| `nhanvien1@demo.local` | Nhân viên (Cầu Giấy, Đống Đa, Ba Đình) | Việc bấm **Bắt đầu** được ngay; ví âm, đang chờ nạp tiền |
| `nhanvien2@demo.local` | Nhân viên (Cầu Giấy, Thanh Xuân, Hà Đông) | Việc đang làm; cùng thấy việc ở Cầu Giấy với `nhanvien1` |
| `nhanvien3@demo.local` | Nhân viên (Hoàn Kiếm, Hai Bà Trưng, Đống Đa) | Đơn chờ Admin **xác nhận chuyển khoản**, đang chờ rút tiền |
| `nhanvien4@demo.local` | Nhân viên **chờ duyệt** (Hoàng Mai, Long Biên) | Để Admin bấm duyệt |

Đơn chờ nhận tự hết hạn sau tối đa 24 giờ, nên hãy làm mới dữ liệu ngay trước buổi demo (dừng backend trước):

```powershell
cd backend/HomeCleaning.Api
dotnet run --launch-profile http -- --seed-demo --reset
```

> `--reset` **xoá mọi đơn của 3 khách demo** rồi tạo lại, đưa tài khoản, ví và 7 dịch vụ demo về như ban đầu. Tài khoản, dịch vụ khác và đơn của khách khác giữ nguyên.

## Cấu hình

Nằm trong `backend/HomeCleaning.Api/appsettings.json`. Sửa xong phải chạy lại backend.

| Khoá | Ý nghĩa |
|---|---|
| `Wallet:PlatformBankInfo` | Số tài khoản HomeClean hiện cho khách và nhân viên. Đang là **tài khoản mẫu**, cần thay trước khi dùng thật |
| `Wallet:CommissionRate` | Tỉ lệ hoa hồng, `0.05` là 5%. Đổi chỉ ảnh hưởng đơn tính sau đó |
| `Wallet:MinRequestAmount` | Số tiền nạp/rút tối thiểu (đồng) |
| `Wallet:MaxDebt` | Nhân viên nợ ví từ mức này thì không nhận được việc mới, mặc định 1.000.000 đồng |
| `Booking:*` | Quy tắc đặt đơn: giờ làm việc, đặt trước tối thiểu, hạn huỷ, hạn chờ nhận |
| `Uploads:RootPath` | Nơi lưu ảnh dịch vụ, mặc định `wwwroot/uploads`. Ảnh không nằm trong Git |

## Test tự động

```powershell
cd backend
dotnet test HomeCleaning.Tests
```

Test chạy trên database riêng `HomeCleaning_Test_…`, tự tạo và tự xoá, **không đụng** database `HomeCleaning`.

## Lỗi hay gặp

| Hiện tượng | Cách xử lý |
|---|---|
| `Thieu hoac qua ngan Jwt:Key` | Đặt `Jwt:Key` như bước 1 |
| Build hoặc test báo file bị khoá (`being used by another process`) | Backend đang chạy. Dừng nó trước (Visual Studio: Shift+F5) |
| Trang web báo không kết nối được máy chủ | Backend chưa chạy ở cổng 5073 |
| `Port 5173 is in use` hoặc `npm run dev` không lên | Giao diện đang chạy ở cửa sổ khác. Dùng luôn cửa sổ đó, hoặc nhấn Ctrl+C ở đó rồi chạy lại |
| `database-unreachable` ở trang health | SQL Server chưa chạy, hoặc sai tên instance |

## Tài liệu

- [BAN_GIAO.md](BAN_GIAO.md): đã làm tới đâu, còn việc gì, dành cho người nhận làm tiếp.
- [Thiet_ke_v3_mo_hinh_dieu_phoi.md](Thiet_ke_v3_mo_hinh_dieu_phoi.md): chức năng, luồng nghiệp vụ, dữ liệu, API, tiêu chí nghiệm thu, kịch bản demo.
- [DECISIONS.md](DECISIONS.md): các quyết định đã chốt và lý do.
- [PROGRESS.md](PROGRESS.md): nhật ký công việc và bản đồ mã nguồn.
- [Thiet_ke_chuc_nang_luong_tieu_chi_v2.md](Thiet_ke_chuc_nang_luong_tieu_chi_v2.md): thiết kế cũ. Chỗ nào khác với v3 thì theo v3.
