# Website đặt dịch vụ dọn dẹp tại nhà

Đồ án: nền tảng đặt dịch vụ dọn dẹp theo mô hình điều phối kiểu Grab — khách đặt đơn theo giá niêm yết, nhân viên trong khu vực tự nhận việc (Customer / Worker "Nhân viên" / Admin). Thiết kế: `Thiet_ke_v3_mo_hinh_dieu_phoi.md`.

- Thiết kế và tiêu chí đánh giá: [Thiet_ke_chuc_nang_luong_tieu_chi_v2.md](Thiet_ke_chuc_nang_luong_tieu_chi_v2.md)
- Quyết định đã chốt (đính kèm khi làm việc với AI): [DECISIONS.md](DECISIONS.md)
- Trạng thái và ngữ cảnh hiện tại (AI đọc đầu tiên, cập nhật sau mỗi nhiệm vụ): [PROGRESS.md](PROGRESS.md)

## Cấu trúc

```text
backend/    ASP.NET Core Web API (.NET 9) — Api / Application / Core / Infrastructure
frontend/   Vue 3 + Vite + Vuetify 3 (home-cleaning-client)
```

## Yêu cầu máy

- .NET SDK 9 (repo ghim bằng `backend/global.json`)
- Node.js 20+ và npm
- SQL Server (máy đang dùng instance `.\SQLEXPRESS`) — cần từ Giai đoạn 2

## Chạy dự án (2 cửa sổ terminal)

**Backend** — http://localhost:5073

```powershell
cd backend/HomeCleaning.Api
dotnet run --launch-profile http
```

- Swagger: http://localhost:5073/swagger
- Kiểm tra sống: http://localhost:5073/api/v1/health

**Frontend** — http://localhost:5173

```powershell
cd frontend/home-cleaning-client
npm install        # chỉ lần đầu
npm run dev
```

Frontend gọi API qua proxy của Vite (`/api` → `http://localhost:5073`), nên không cần cấu hình CORS khi phát triển.

## Kiểm tra nhanh Giai đoạn 1

1. Mở http://localhost:5173 → thấy thẻ **"Backend hoạt động: HomeCleaning.Api (ok)"** màu xanh.
2. Tắt backend rồi bấm **Kiểm tra lại** → thấy thông báo lỗi màu đỏ.
3. `cd backend; dotnet build` → 0 lỗi, 0 cảnh báo. `cd frontend/home-cleaning-client; npm run build` → thành công.

## Cơ sở dữ liệu (Giai đoạn 2)

Chuỗi kết nối mặc định (trong `appsettings.json`): `Server=.\SQLEXPRESS;Database=HomeCleaning;Trusted_Connection=True`. Đổi nếu máy bạn dùng instance khác.

```powershell
cd backend
dotnet tool restore                       # chỉ lần đầu: cài dotnet-ef 9.0.23 theo manifest
dotnet tool run dotnet-ef database update --project HomeCleaning.Infrastructure --startup-project HomeCleaning.Api
```

Lệnh trên tạo database `HomeCleaning` và các bảng, kèm dữ liệu seed: 5 danh mục và 12 khu vực Hà Nội.

**Tạo tài khoản Admin** (chạy một lần, thay email và mật khẩu của bạn; mật khẩu không được lưu trong Git):

```powershell
cd backend/HomeCleaning.Api
dotnet user-secrets set "Seed:AdminEmail" "admin@example.com"
dotnet user-secrets set "Seed:AdminPassword" "MatKhauCuaBan-123"
```

Lần kế tiếp bạn chạy backend ở chế độ Development, Admin được tạo tự động nếu chưa có.

**Thêm migration mới** khi sửa entity:

```powershell
cd backend
dotnet tool run dotnet-ef migrations add TenMigration --project HomeCleaning.Infrastructure --startup-project HomeCleaning.Api --output-dir Data/Migrations
```

**Kiểm tra:** http://localhost:5073/api/v1/health/db → `{"status":"ok","categories":5,"districts":12,"users":0}` (`users` là 1 sau khi seed Admin).

## Đăng nhập / JWT (Giai đoạn 3)

Backend **không chạy** nếu thiếu khoá JWT (`Jwt:Key`, từ 32 ký tự). Đặt một lần trên mỗi máy (khoá không nằm trong Git):

```powershell
cd backend/HomeCleaning.Api
dotnet user-secrets set "Jwt:Key" "<chuỗi-ngẫu-nhiên-dài-ít-nhất-32-ký-tự>"
```

Thử trên Swagger: `POST /api/v1/auth/register` → `POST /api/v1/auth/login` → bấm nút **Authorize** ở góc phải Swagger, dán `accessToken` → thử `GET /api/v1/auth/me`.

## Chạy test tự động

```powershell
cd backend
dotnet test HomeCleaning.Tests
```

Test chạy API thật trong bộ nhớ trên database riêng `HomeCleaning_Test_xxxxxxxx` (tự tạo và tự xoá), **không đụng** database `HomeCleaning`. Cần SQL Server `.\SQLEXPRESS` đang chạy. Nếu Visual Studio đang chạy (F5) backend, hãy dừng nó (Shift+F5) trước, nếu không build sẽ báo file bị khoá.

## Bí mật (không commit)

Chuỗi kết nối riêng, khoá JWT và mật khẩu Admin seed dùng `dotnet user-secrets` hoặc biến môi trường. File `appsettings.Development.json` đã nằm trong `.gitignore`.

## Ảnh tải lên

Ảnh dịch vụ do Admin tải lên được lưu ở `backend/HomeCleaning.Api/wwwroot/uploads/` (tự tạo khi chạy, **không commit**) và mở qua đường dẫn `/uploads/...`. Đổi thư mục bằng cấu hình `Uploads:RootPath`. Chỉ nhận JPG/PNG/WEBP, tối đa 2 MB.
