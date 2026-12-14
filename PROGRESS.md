# PROGRESS.md — Trạng thái dự án (ĐỌC FILE NÀY ĐẦU TIÊN)

> **Mục đích:** giúp AI nắm ngữ cảnh nhanh mà không phải quét lại toàn bộ dự án.
> **Quy tắc:** đọc `PROGRESS.md` → rồi `DECISIONS.md` (quyết định không được tự đổi). Nghiệp vụ hiện hành: **`Thiet_ke_v3_mo_hinh_dieu_phoi.md`** (mô hình kiểu Grab). `Thiet_ke_chuc_nang_luong_tieu_chi_v2.md` chỉ còn dùng cho phần v3 không ghi đè (quy ước API, phi chức năng, AU-*, thang điểm, DoD).
> **Cập nhật file này sau MỖI nhiệm vụ** (checklist ở mục 9).

---

## 1. Tóm tắt dự án (3 dòng)

Website đặt dịch vụ dọn dẹp tại nhà, **mô hình điều phối kiểu Grab (v3, từ 2026-12-13)**: **Customer** đặt đơn theo dịch vụ + đơn giá do **Admin** niêm yết; **Worker (Nhân viên)** đã được duyệt xem việc mới trong khu vực mình và tự nhận (ai trước được trước). Đồ án **1 người, 8 tuần**, Hà Nội. Backend ASP.NET Core 9 + EF Core + SQL Server; Frontend Vue 3 + Vuetify 3. Cấm: phân công nhân viên, công ty nhiều nhân viên, realtime, bản đồ, Microservices, Docker, thanh toán online.

## 2. Trạng thái hiện tại

| Mục | Giá trị |
|-----|---------|
| Tuần/lát hiện tại | **Tuần 1 — S0, S1 xong; đã chuyển code + DB sang mô hình v3 (Provider → Worker)** |
| Giai đoạn v1 đã xong | 1 (Khởi tạo), 2 (Database), 3 (Xác thực) |
| Việc kế tiếp | **S2 (tuần 2):** WK-01 hồ sơ nhân viên + chọn khu vực làm việc (`WorkerAreas`) · WK-02 Admin duyệt/từ chối/tạm ngưng nhân viên · `GET /categories`, `GET /districts` · component bảng + dialog dùng chung (D21) |
| Chờ người dùng | (1) Xác nhận với giáo viên hướng dẫn việc đổi sang mô hình có vai trò Nhân viên (v1 từng cấm); (2) F5 lại backend trong VS; (3) tạo Admin bằng user-secrets; (4) thử bằng tay đăng ký Khách/Nhân viên; (5) quyết định commit |
| Git | Nhánh `master`, 1 commit ban đầu (chỉ tài liệu). **Toàn bộ `backend/`, `frontend/`, `README.md`, `DECISIONS.md`, `PROGRESS.md` chưa commit.** Không tự commit khi người dùng chưa yêu cầu. Nên commit mốc "S0 + S1 + chuyển v3" |
| Test tự động | `backend/HomeCleaning.Tests` (xUnit, integration): **33 test đạt** (AU-1, 2, 3, 4, 6 với vai trò `Worker`; `Provider` cũ bị từ chối; đăng nhập, hồ sơ, đổi mật khẩu, rate limit). Chưa có test cho frontend |

## 3. Tiến độ theo lát (mã chức năng ở mục 3 file thiết kế v3)

Ký hiệu: ✅ xong và đã kiểm tra · 🔄 đang làm · ⬜ chưa làm · ➖ cắt khỏi phạm vi

| Lát | Chức năng | Trạng thái |
|-----|-----------|:--:|
| S0 | Khởi tạo, DB, seed danh mục/khu vực, README, DECISIONS | ✅ |
| S1 | AU-01 đăng ký Khách · AU-02 đăng ký Nhân viên · AU-03 đăng nhập/JWT · AU-05 hồ sơ cá nhân + đổi mật khẩu · layout theo vai trò — 33 test đạt; frontend build OK (chưa thử bằng tay trạng thái đã đăng nhập) | ✅ |
| v3 | Chuyển mô hình: entity/DB (`WorkerProfiles`, `WorkerAreas`, `Services` của Admin, `Bookings.WorkerId` nullable, bỏ `Rejected`), migration `SwitchToWorkerModel`, test + frontend đổi Provider → Worker | ✅ |
| S2 (tuần 2) | WK-01 hồ sơ + khu vực · WK-02 Admin duyệt nhân viên · API danh mục/khu vực · bảng + dialog dùng chung | ⬜ |
| S3 (tuần 3) | CT-01, SV-01 Admin quản lý danh mục/dịch vụ (1 ảnh) · SV-05, SV-06 trang dịch vụ công khai | ⬜ |
| S4 (tuần 4) | BK-01 quote + tạo đơn · BK-02 khách xem đơn · BK-03 huỷ — **Checkpoint 1** | ⬜ |
| S5 (tuần 5) | WK-03 việc mới · WK-04 nhận việc (test đồng thời) · WK-05 việc của tôi + start/complete/paid · unit test máy trạng thái | ⬜ |
| S6 (tuần 6) | WK-06 bỏ nhận · BK-07 job hết hạn · RV-01…03 đánh giá nhân viên — **Checkpoint 2** | ⬜ |
| S7 (tuần 7) | AD-01 người dùng · BK-09 Admin xem/huỷ đơn · quét IDOR · feature freeze | ⬜ |
| S8 (tuần 8) | Hoàn thiện, responsive, dữ liệu demo (≥ 3 nhân viên), báo cáo, tập demo | ⬜ |
| Tuỳ chọn | AD-02 thống kê (Could) · AU-04 khoá theo tài khoản (Should) | ⬜ |
| ➖ | NT-01 thông báo · AU-06 avatar · AU-07 quên mật khẩu · AD-03 audit log · (v3) Provider tự đăng dịch vụ, nhiều ảnh, duyệt dịch vụ, trang Provider, Provider từ chối đơn | ➖ |

Checkpoint 1 cuối tuần 4, Checkpoint 2 cuối tuần 6, feature freeze cuối tuần 7 (chi tiết mục 9 file thiết kế v3).

## 4. Môi trường (đã xác minh)

| Thành phần | Giá trị |
|-----------|---------|
| Hệ điều hành / shell | Windows 11; PowerShell 5.1 (không có `&&`); Bash cũng có |
| .NET | SDK **9.0.306**, `net9.0`, ghim bằng `backend/global.json` (máy còn SDK 10 RC, **không dùng**) |
| EF Core | 9.0.23; `dotnet-ef` **9.0.23** là local tool (`dotnet tool restore`, chạy bằng `dotnet tool run dotnet-ef ...` trong `backend/`) |
| SQL Server | 2022 Express 16.0.1000.6, instance `.\SQLEXPRESS`, Windows auth. Database: **`HomeCleaning`** |
| Node / npm | v24.15.0 / 11.12.1 |
| Frontend | Vite 8.4, Vue 3.5, **Vuetify 3.13.8** (ghim `@3`, không dùng 4.x), Vue Router 5.7, Pinia 4.1, Axios 1.22 |
| Swagger | `Swashbuckle.AspNetCore` **9.0.6** (bản 11.0.1 là gói rỗng trên net9) |
| Cổng dev | Backend `http://localhost:5073` (Swagger tại `/swagger`) · Frontend `http://localhost:5173` (Vite proxy `/api`, `/uploads` → backend) |
| IDE người dùng | **Visual Studio** cho backend (phải mở `backend/HomeCleaning.sln`, không dùng Folder View) · terminal/VS Code cho frontend |
| Admin seed | Người dùng tự đặt bằng user-secrets (`Seed:AdminEmail`, `Seed:AdminPassword`) — **mật khẩu không có trong repo**. Kiểm tra 2026-12-13: DB thật có 0 user, tức là chưa đặt |
| JWT key | `Jwt:Key` đã đặt bằng user-secrets trên máy này (khoá ngẫu nhiên 64 ký tự). **Backend không chạy nếu thiếu khoá**. Máy khác phải tự đặt (README) |

## 5. Lệnh hay dùng

```powershell
# Build backend
cd d:\Do_An\backend ; dotnet build HomeCleaning.sln

# Chạy backend (hoặc F5 trong Visual Studio, profile http)
cd d:\Do_An\backend\HomeCleaning.Api ; dotnet run --launch-profile http

# Chạy frontend
cd d:\Do_An\frontend\home-cleaning-client ; npm run dev

# Test backend (cần dừng backend đang chạy trong VS, nếu không file DLL bị khoá)
cd d:\Do_An\backend ; dotnet test HomeCleaning.Tests
# Nếu VS đang giữ file: build/test ra thư mục khác, KHÔNG kill tiến trình của người dùng
dotnet test HomeCleaning.Tests "-p:OutDir=<thư-mục-tạm>\"

# Migration mới
cd d:\Do_An\backend
dotnet tool run dotnet-ef migrations add TenMigration --project HomeCleaning.Infrastructure --startup-project HomeCleaning.Api --output-dir Data/Migrations
dotnet tool run dotnet-ef database update --project HomeCleaning.Infrastructure --startup-project HomeCleaning.Api

# Kiểm tra DB bằng sqlcmd (LUÔN thêm -I, nếu không filtered index báo lỗi QUOTED_IDENTIFIER; -f 65001 để hiện tiếng Việt)
sqlcmd -S ".\SQLEXPRESS" -E -C -I -d HomeCleaning -f 65001 -W -Q "SELECT ..."
```

## 6. Bản đồ mã nguồn (chỉ những gì đã có)

```text
backend/
  global.json  HomeCleaning.sln  .config/dotnet-tools.json
  HomeCleaning.Core/                (không phụ thuộc gì)
    Entities/  User, WorkerProfile, WorkerArea, District, Category, Service (của Admin, có ImageUrl, IsActive),
               Booking (WorkerId nullable, AcceptedAt), BookingStatusHistory, Review
    Enums/     UserRole (Customer, Worker, Admin), ApprovalStatuses (WorkerApprovalStatus),
               PricingType, BookingEnums (BookingStatus: Pending, Confirmed, InProgress, Completed, Cancelled, Expired;
               CancelledBy: Customer, Worker, Admin, System; PaymentMethod; PaymentStatus)
  HomeCleaning.Application/         (phụ thuộc Core + EF Core abstractions)
    Interfaces/ IAppDbContext (DbSet + Database + SaveChangesAsync), IPasswordService, ITokenService
    Common/ AppException (statusCode + code + message; factories BadRequest/Unauthorized/Forbidden/NotFound/Conflict)
    Auth/ AccountService (register, login, me, update profile, change password), AuthDtos (Register/Login/ChangePassword/UpdateProfile
          Request, UserDto, LoginResponse, AccountType, ValidationPatterns), JwtOptions
    DependencyInjection.cs  (AddApplication: TimeProvider, AccountService)
  HomeCleaning.Infrastructure/      (phụ thuộc Application + Core)
    Data/ AppDbContext, DbSeeder (seed Admin), Configurations/ (User + WorkerProfile + WorkerArea, Catalog, Service, Booking), Migrations/ (InitialCreate, SwitchToWorkerModel)
    Security/ PasswordService (ASP.NET Identity PasswordHasher), TokenService (JsonWebTokenHandler, HS256)
    DependencyInjection.cs  (AddInfrastructure(connectionString, jwtOptions))
  HomeCleaning.Api/                 (phụ thuộc Application + Infrastructure)
    Program.cs (Swagger + nút Authorize, JSON enum dạng chuỗi, lỗi validate -> ProblemDetails, RateLimiter "auth", CORS,
                exception handler, seed Admin ở Development; có `public partial class Program` cho test)
    Controllers/ HealthController · AuthController (register, login, me, change-password) · UsersController (PUT users/me)
    Auth/ AuthSetup (JWT bearer + ReadJwtOptions), ActiveUserCache (IsActive cache 60s, có Invalidate), AuthRoles (Customer, Worker, Admin), ClaimsPrincipalExtensions.GetUserId()
    Errors/ ProblemResponses (ghi ProblemDetails + code), ApiExceptionHandler
    appsettings.json (ConnectionStrings, Cors, Jwt, RateLimit, Seed)
  HomeCleaning.Tests/               (xUnit; tham chiếu Api + Application + Infrastructure + Core)
    Infrastructure/ TestApiFactory (DB riêng HomeCleaning_Test_xxxx, tự tạo/xoá; collection "api"), TestHelpers, RoleProbeController (endpoint chỉ-Admin để thử 403)
    Auth/ AuthTests (33 test)

frontend/home-cleaning-client/
  vite.config.js (proxy /api,/uploads -> API_TARGET, mặc định http://localhost:5073)
  src/main.js (pinia, router, vuetify; đăng ký handler 401 -> đăng xuất)   src/App.vue (v-app + router-view + AppSnackbar)
  src/plugins/vuetify.js
  src/router/index.js  (PublicLayout: /, /login, /register (?type=Worker), /system-check; RoleLayout: /customer, /worker, /admin
                        [+ /profile]; 404; guard theo meta requiresAuth/roles/guestOnly; đặt document.title)
  src/services/ http.js (axios + gắn Bearer + interceptor 401), tokenStorage.js (localStorage hc.token/hc.user),
                authApi.js (register, login, getMe, updateProfile, changePassword)
  src/stores/  auth.js (token, user, role, homeRoute, init, login, register->login, refreshMe, updateProfile,
               changePassword, logout), notify.js (snackbar)
  src/utils/   apiError.js (code -> thông báo tiếng Việt; getFieldErrors), validators.js (rules trùng backend),
               roles.js (ROLES, ROLE_LABELS, ROLE_HOME, ROLE_MENUS, safeRedirect)
  src/layouts/ PublicLayout.vue, RoleLayout.vue (menu theo vai trò, drawer responsive)
  src/components/common/ AppSnackbar.vue, UserMenu.vue
  src/views/   HomeView (tạm), NotFoundView, SystemCheckView, auth/LoginView, auth/RegisterView,
               common/ProfileView (dùng chung 3 vai trò), customer/CustomerHomeView, worker/WorkerHomeView
               (hiện trạng thái duyệt Pending/Approved/Rejected/Suspended theo user.workerApprovalStatus), admin/AdminHomeView
```

**Chưa tồn tại:** Controllers/Services nghiệp vụ ngoài Auth (provider, dịch vụ, booking, review, admin), API danh mục/khu vực, component bảng + dialog dùng chung (D21), trang danh sách dịch vụ, test tự động cho frontend.

## 7. Quy ước đã áp dụng trong code

- Lớp phụ thuộc: Api → Application, Infrastructure; Infrastructure → Application, Core; Application → Core. **Không** viết Repository; Service dùng `IAppDbContext`.
- Enum lưu **chuỗi** trong DB (`HasConversion<string>()`). Thời gian lưu **UTC** (`datetime2`). Tiền `decimal(18,2)`.
- Cấu hình EF theo `IEntityTypeConfiguration<T>`, gom theo nhóm file trong `Data/Configurations/`; `ApplyConfigurationsFromAssembly`.
- Không cascade delete (trừ `ServiceAreas`, `ServiceImages` theo Service).
- Email lưu đã chuẩn hoá (trim + chữ thường). `Users.Role` là enum (không có bảng Roles).
- `WorkerProfiles.UserId` là khoá chính; `Bookings.WorkerId` (nullable) và `WorkerAreas.WorkerId` tham chiếu `WorkerProfiles.UserId`. `Services` không thuộc về ai (Admin quản lý). Tên trong code `Worker`, trên giao diện "Nhân viên".
- Chuỗi người dùng nhìn thấy: tiếng Việt. Comment code hiện viết tiếng Việt không dấu.
- Frontend: Composition API (`<script setup>`), store Pinia dạng setup function. Gọi API qua `services/*Api.js` (không gọi axios trực tiếp trong view). Lỗi hiển thị bằng `getErrorMessage(e)` + `getFieldErrors(e)` từ `utils/apiError.js`. Rule form lấy từ `utils/validators.js`. Route mới của vai trò nào thì thêm vào children của layout đó + thêm mục menu vào `ROLE_MENUS`. Route lazy-load (`() => import(...)`).
- Lỗi chuẩn: ProblemDetails + `code` (mã ở mục 7 file thiết kế v2 + mã thêm ở D23). Service ném `AppException`; `ApiExceptionHandler` đổi thành response; lỗi validate DataAnnotations -> 400 `VALIDATION_FAILED` kèm `errors` theo trường.
- Controller **mỏng**: lấy `User.GetUserId()` từ token (không nhận userId từ client), gọi Service. Nghiệp vụ nằm ở `Application/<Nhóm>/…Service`.
- DTO request dùng DataAnnotations + thông báo tiếng Việt. Enum trong JSON là chuỗi, **không nhận số**.
- JWT: claim ngắn `sub`, `role`; `[Authorize(Roles = AuthRoles.Admin)]`. 401 = `AUTH_REQUIRED`, 403 = `AUTH_FORBIDDEN`.
- Test: mỗi nhóm chức năng một file `…Tests.cs` trong `[Collection("api")]`; email mỗi test dùng `NewEmail()` (ngẫu nhiên) nên không cần dọn dữ liệu; đặt dữ liệu đặc biệt qua `factory.WithDbAsync(...)`.

## 8. Bài học và lưu ý khi làm việc (tránh lặp lại lỗi)

- **Ổ C: từng đầy 0 MB** (đã được người dùng dọn, còn khoảng 9 GB). Nếu npm/NuGet lỗi `ENOSPC`, kiểm tra dung lượng; có thể trỏ cache sang D: bằng `$env:npm_config_cache`, `$env:TEMP` trong lệnh. Không xoá dữ liệu người dùng khi chưa hỏi.
- Instance `.\SQLEXPRESS` còn **nhiều database khác của người dùng** (StudentManagement, QLBanHang…). Chỉ thao tác trên `HomeCleaning`; DB tạm do mình tạo thì được xoá, DB khác thì không đụng.
- Khi chạy API/Vite ở nền để thử: chỉ dừng tiến trình mình đã khởi chạy (theo cây tiến trình), kiểm tra cổng 5073/5173 đã nhả.
- `appsettings.Development.json` nằm trong `.gitignore`. Chuỗi kết nối mặc định để trong `appsettings.json` (không chứa bí mật).
- Swashbuckle 10+/11 đổi sang Microsoft.OpenApi 2.x (API khác). Đang dùng 9.0.6; khi thêm cấu hình JWT cho Swagger dùng API của 9.x (`Microsoft.OpenApi.Models`).
- Vue Router 5 / Pinia 4 là bản mới; viết code theo cú pháp tương thích Vue Router 4 / Pinia (Composition API).
- **Visual Studio của người dùng giữ file DLL khi đang F5**: `dotnet build` vào thư mục mặc định sẽ lỗi MSB3027/MSB3021. Không kill tiến trình của họ; build/test ra thư mục khác bằng `-p:OutDir=...` hoặc nhờ họ Shift+F5.
- PowerShell 5.1: không có `RandomNumberGenerator.Fill` (dùng `Create()` + `GetBytes`); truyền JSON cho `curl.exe` bằng file (`--data-binary "@file.json"`) vì dấu `"` bị mất khi truyền thẳng.
- `WebApplicationFactory`: collection fixture chỉ được có **một** constructor public; dùng `UseSetting(...)` để ghi đè cấu hình mà `Program.cs` đọc sớm; đặt môi trường `Testing` để không seed Admin/Swagger.
- Đọc body response trong test: dùng `ReadAsStringAsync` (đọc lại được); `ReadFromJsonAsync` đóng stream sau lần đầu.
- Người dùng thường để **Vite dev (5173) chạy sẵn**: Vite 8 có khoá chống chạy 2 dev server cùng project → khi tự thử, chạy cổng khác với `--bypass-lock` và `API_TARGET=...`; không tắt Vite của họ.
- Vite lần đầu gặp component Vuetify mới sẽ "optimize dependencies ... reloading"; trong lúc đó trình duyệt có thể báo cảnh báo Vue lạ (withDirectives / Missing ref owner) — chỉ là tạm thời, tải lại trang là hết.
- Kiểm tra SPA không cần trình duyệt thật: `msedge --headless=new --dump-dom --virtual-time-budget=6000 <url>` (Edge có sẵn tại `C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe`).
- Người dùng làm một mình, mới học: giải thích đơn giản bằng tiếng Việt, mỗi lần một nhiệm vụ nhỏ, nêu cách kiểm tra, **chỉ nói đã chạy khi thật sự chạy**.

## 9. Checklist cập nhật file này sau mỗi nhiệm vụ

- [ ] Cập nhật mục 2 (trạng thái, việc kế tiếp, chờ người dùng).
- [ ] Cập nhật bảng mục 3 (✅/🔄) và ghi kết quả kiểm tra (mã AC đã chạy, ví dụ AU-1…AU-6).
- [ ] Thêm file/thư mục mới vào bản đồ mục 6; ghi quy ước mới vào mục 7.
- [ ] Ghi quyết định mới vào `DECISIONS.md` (mục 2 hoặc nhật ký mục 6), **trước** khi sửa code.
- [ ] Thêm bài học mới vào mục 8 nếu gặp lỗi lạ.
- [ ] Thêm một dòng vào nhật ký (mục 10).

## 10. Nhật ký

| Ngày | Việc đã làm | Kiểm tra |
|------|-------------|----------|
| 2026-12-13 | Phân tích điểm yếu tài liệu v1; viết thiết kế v2.1 (chức năng, luồng, tiêu chí); chốt 1 người / 8 tuần / Hà Nội | Người dùng xác nhận |
| 2026-12-13 | **Giai đoạn 1:** solution 4 project, Swagger, `/health`; Vue 3 + Vuetify 3 + Router + Pinia + Axios, proxy | Build 0 lỗi/0 cảnh báo; health 200; proxy 5173→5073 200 |
| 2026-12-13 | **Giai đoạn 2:** 10 entity, DbContext, migration `InitialCreate`, DB `HomeCleaning`, seed 5 danh mục + 12 khu vực, `DbSeeder` Admin, `PasswordService`, `/health/db`; `launchSettings` mở Swagger khi F5 | 10 bảng, 13 FK, 10 CHECK; 11 phép thử ràng buộc đúng (rollback); seed Admin trên DB tạm OK rồi xoá; `/health/db` = categories 5, districts 12, users 0 |
| 2026-12-13 | **S1 backend (Giai đoạn 3):** `AccountService` (đăng ký/đăng nhập/me/sửa hồ sơ/đổi mật khẩu), JWT + kiểm tra `IsActive` (cache 60s), lỗi chuẩn ProblemDetails+code, RateLimiter `auth`, Swagger Authorize, project `HomeCleaning.Tests` | `dotnet build` 0 cảnh báo/0 lỗi; `dotnet test` **32/32 đạt** (AU-1…AU-4, AU-6, login, hồ sơ, đổi mật khẩu, 429); DB test tự xoá; chạy thật cổng 5099: health/db 200, me không token 401 `AUTH_REQUIRED`, login email lạ 401 `AUTH_INVALID_CREDENTIALS`, register Admin 400; DB thật vẫn 0 user. **Chưa kiểm tra bằng tay trên Swagger của Visual Studio** |
| 2026-12-13 | **S1 frontend:** auth store + localStorage, axios gắn token + 401 tự đăng xuất, router guard theo vai trò, `apiError.js`, `validators.js`, PublicLayout + RoleLayout (menu theo vai trò), trang Đăng nhập/Đăng ký (chọn Customer/Provider)/Hồ sơ + đổi mật khẩu/trang chủ tạm theo vai trò/404 | `npm run build` OK; backend thật (DB tạm `HomeCleaning_UiCheck`, đã xoá) qua proxy Vite: register Provider → Pending, login email viết hoa OK, me OK, sửa hồ sơ OK, đổi mk sai → `AUTH_WRONG_PASSWORD`; Edge headless: `/customer`, `/provider` khi chưa đăng nhập → trang Đăng nhập, 404 đúng, tiêu đề tab đúng; 0 cảnh báo Vue khi cache Vite đã ấm. **Chưa thử bằng tay giao diện sau khi đăng nhập** |
| 2026-12-13 | **Chuyển sang mô hình v3 (kiểu Grab)** theo yêu cầu người dùng: viết `Thiet_ke_v3_mo_hinh_dieu_phoi.md`, DECISIONS D28–D34; Core/Application/Infrastructure/Api/Tests/Frontend đổi Provider → Worker; Service của Admin; `WorkerProfiles`, `WorkerAreas`; migration `SwitchToWorkerModel` áp vào DB `HomeCleaning` | Trước khi áp: Users/ProviderProfiles/Services/Bookings đều 0 dòng; sau khi áp: có `WorkerProfiles`, `WorkerAreas`, không còn `ProviderProfiles/ServiceAreas/ServiceImages`; 12 khu vực + 5 danh mục còn nguyên. `dotnet build` 0 cảnh báo; `dotnet test` **33/33**; `npm run build` OK. Chưa chạy thử giao diện sau khi đổi |
