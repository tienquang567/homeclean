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
| Tuần/lát hiện tại | **S0, S1, v3, S2, S3, S4 xong** (S2–S4 làm sớm, ngày 2026-12-14) — **đạt Checkpoint 1** về chức năng |
| Giai đoạn v1 đã xong | 1 (Khởi tạo), 2 (Database), 3 (Xác thực) |
| Việc kế tiếp | **S5 (tuần 5):** WK-03 nhân viên xem việc mới trong khu vực · WK-04 nhận việc (ai trước được trước, test đồng thời, `BOOKING_ALREADY_TAKEN`, `BOOKING_SLOT_CONFLICT`) · WK-05 việc của tôi + bắt đầu/hoàn thành/đã thu tiền. **Mọi đổi trạng thái đi qua `BookingStateMachine`** (đã có từ S4) |
| Chờ người dùng | (1) Xác nhận với giáo viên hướng dẫn việc đổi sang mô hình có vai trò Nhân viên; (2) **Shift+F5 rồi F5** lại backend trong VS (bản đang chạy là bản cũ, chưa có API S2–S4); (3) tạo Admin bằng user-secrets (`Seed:AdminEmail`, `Seed:AdminPassword`) để vào trang quản trị; (4) thử bằng tay S2 + S3 + S4 (người dùng hẹn "thử sau"); (5) quyết định commit S2 + S3 + S4 |
| Git | Nhánh **`main`**. Commit `412cb91` "S0 + S1 + chuyển sang mô hình v3". **S2, S3, S4 chưa commit**. Không tự commit khi người dùng chưa yêu cầu |
| Test tự động | `backend/HomeCleaning.Tests` (xUnit): **140 test đạt** — `AuthTests` 33 + `WorkerTests` 21 (WP-1…WP-7) + `CatalogAdminTests` 22 (SV-1…SV-8) + `BookingRulesTests` 38 (unit, không DB: số lượng, giờ, giá, hạn chờ, huỷ, mã đơn, máy trạng thái) + `BookingTests` 26 (BK-1…BK-7, BK-9…BK-12). Frontend: chưa có test tự động; có script kiểm tra giao diện bằng Edge headless (xem mục 8) |

## 3. Tiến độ theo lát (mã chức năng ở mục 3 file thiết kế v3)

Ký hiệu: ✅ xong và đã kiểm tra · 🔄 đang làm · ⬜ chưa làm · ➖ cắt khỏi phạm vi

| Lát | Chức năng | Trạng thái |
|-----|-----------|:--:|
| S0 | Khởi tạo, DB, seed danh mục/khu vực, README, DECISIONS | ✅ |
| S1 | AU-01 đăng ký Khách · AU-02 đăng ký Nhân viên · AU-03 đăng nhập/JWT · AU-05 hồ sơ cá nhân + đổi mật khẩu · layout theo vai trò — 33 test đạt; frontend build OK (chưa thử bằng tay trạng thái đã đăng nhập) | ✅ |
| v3 | Chuyển mô hình: entity/DB (`WorkerProfiles`, `WorkerAreas`, `Services` của Admin, `Bookings.WorkerId` nullable, bỏ `Rejected`), migration `SwitchToWorkerModel`, test + frontend đổi Provider → Worker | ✅ |
| S2 (tuần 2) | WK-01 hồ sơ + khu vực · WK-02 Admin duyệt nhân viên · API danh mục/khu vực · bảng + dialog dùng chung — WP-1…WP-7 đạt (test tự động) + chạy thử giao diện thật qua Edge headless | ✅ |
| S3 (tuần 3) | CT-01, SV-01 Admin quản lý danh mục/dịch vụ (1 ảnh) · SV-05, SV-06 trang dịch vụ công khai + trang chủ — SV-1…SV-8 đạt (test tự động) + chạy thử giao diện thật | ✅ |
| S4 (tuần 4) | BK-01 quote + tạo đơn · BK-02 khách xem đơn · BK-03 huỷ — **Checkpoint 1** — BK-1…BK-7, BK-9…BK-12 đạt (test tự động) + chạy thử giao diện thật (đặt → xem → huỷ; đơn có nhân viên giả lập trong DB) | ✅ |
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
    Interfaces/ IAppDbContext (DbSet + Database + SaveChangesAsync), IPasswordService, ITokenService, IFileStorage (SaveAsync, Delete)
    Common/ AppException (statusCode + code + message; factories BadRequest/Unauthorized/Forbidden/NotFound/Conflict),
            Paging (PageQuery page/pageSize ≤50, PagedResult<T>, ToPagedAsync), ImageFiles (MaxBytes 2 MB, DetectExtension theo byte đầu)
    Auth/ AccountService (register, login, me, update profile, change password), AuthDtos (Register/Login/ChangePassword/UpdateProfile
          Request, UserDto, LoginResponse, AccountType, ValidationPatterns), JwtOptions
    Catalog/ CatalogService (công khai: danh mục đang bật, khu vực, SearchServicesAsync, GetServiceAsync) + CategoryDto, DistrictDto,
             AdminCatalogService (danh mục: list/create/update, trùng tên 409; dịch vụ: list/get/create/update; ảnh: set/remove),
             CatalogDtos (SaveCategoryRequest, AdminCategoryDto, SaveServiceRequest + IValidatableObject theo D37, AdminServiceQuery,
             ServiceDto, AdminServiceDto, PublicServiceQuery), ServiceProjections (Expression dùng chung Public/Admin)
    Workers/ WorkerProfileService (nhân viên xem/sửa hồ sơ + đồng bộ khu vực; Rejected → Pending), AdminWorkerService
             (danh sách lọc/tìm/phân trang, chi tiết, approve/reject/suspend/reactivate theo D35), WorkerQueries (projection dùng chung),
             WorkerDtos (UpdateWorkerProfileRequest, ReasonRequest, AdminWorkerQuery, WorkerProfileDto, AdminWorkerListItem)
    Bookings/ BookingOptions (muc "Booking" trong appsettings: 3h, 30 ngay, 06:00–21:00, moc 30', huy truoc 4h, cho nhan 24h, 5 don Pending, UTC+7),
              BookingRules (tinh thuan, khong DB: NormalizeQuantity, CheckSchedule, Calculate, ExpiresAt, CustomerCanCancel, NewBookingCode),
              BookingStateMachine (NOI DUY NHAT doi Status + ghi BookingStatusHistories: Start, Transition, CanTransition, InvalidTransition),
              CustomerBookingService (Quote, Create, List, Get, GetHistory, Cancel — chi don cua chinh khach), BookingDtos (QuoteBookingRequest,
              CreateBookingRequest, CancelBookingRequest, CustomerBookingQuery, QuoteResponse, BookingListItem, BookingDetailDto, WorkerContactDto, BookingHistoryDto)
    DependencyInjection.cs  (AddApplication: TimeProvider, AccountService, CatalogService, AdminCatalogService, WorkerProfileService, AdminWorkerService, CustomerBookingService)
  HomeCleaning.Infrastructure/      (phụ thuộc Application + Core)
    Data/ AppDbContext, DbSeeder (seed Admin), Configurations/ (User + WorkerProfile + WorkerArea, Catalog, Service, Booking), Migrations/ (InitialCreate, SwitchToWorkerModel)
    Security/ PasswordService (ASP.NET Identity PasswordHasher), TokenService (JsonWebTokenHandler, HS256)
    DependencyInjection.cs  (AddInfrastructure(connectionString, jwtOptions))
  HomeCleaning.Api/                 (phụ thuộc Application + Infrastructure)
    Program.cs (Swagger + nút Authorize, JSON enum dạng chuỗi, lỗi validate -> ProblemDetails, RateLimiter "auth", CORS,
                exception handler, seed Admin ở Development; có `public partial class Program` cho test)
    Controllers/ HealthController · AuthController (register, login, me, change-password) · UsersController (PUT users/me)
                 · CatalogController (GET categories, districts, services, services/{id} — công khai) · WorkersController (GET/PUT workers/me/profile — Worker)
                 · AdminWorkersController (GET admin/workers, GET {id}, PATCH {id}/approve|reject|suspend|reactivate — Admin)
                 · AdminCategoriesController (GET/POST admin/categories, PUT {id}) · AdminServicesController (GET/POST admin/services,
                   GET/PUT {id}, POST {id}/image multipart, DELETE {id}/image)
                 · BookingsController (Customer: POST bookings/quote, POST bookings 201, GET bookings ?status=&page=, GET {id}, GET {id}/history,
                   PATCH {id}/cancel — body { reason } có thể bỏ trống)
    Files/ LocalFileStorage (IFileStorage: tên GUID, chặn "../", phục vụ /uploads; thư mục từ `Uploads:RootPath`, mặc định wwwroot/uploads — gitignore)
    Auth/ AuthSetup (JWT bearer + ReadJwtOptions), ActiveUserCache (IsActive cache 60s, có Invalidate), AuthRoles (Customer, Worker, Admin), ClaimsPrincipalExtensions.GetUserId()
    Errors/ ProblemResponses (ghi ProblemDetails + code), ApiExceptionHandler
    appsettings.json (ConnectionStrings, Cors, Jwt, RateLimit, Uploads, Booking, Seed) — Program.cs đăng ký BookingOptions từ mục "Booking"
  HomeCleaning.Tests/               (xUnit; tham chiếu Api + Application + Infrastructure + Core)
    Infrastructure/ TestApiFactory (DB riêng HomeCleaning_Test_xxxx, tự tạo/xoá; collection "api"), TestHelpers, RoleProbeController (endpoint chỉ-Admin để thử 403)
    Auth/ AuthTests (33 test)    Workers/ WorkerTests (21 test: catalog, WP-1…WP-7, danh sách + phân trang)
    Catalog/ CatalogAdminTests (22 test: SV-1…SV-8; ảnh lưu ở thư mục tạm `factory.UploadsRoot`, tự xoá)
    Bookings/ BookingRulesTests (38 unit test, "bây giờ" cố định) · BookingTests (26 test API: BK-1…BK-7, BK-9…BK-12; đơn "đã có
              nhân viên nhận" được giả lập bằng cách sửa thẳng DB vì S5 chưa có API nhận việc)

frontend/home-cleaning-client/
  vite.config.js (proxy /api,/uploads -> API_TARGET, mặc định http://localhost:5073)
  src/main.js (import 'vuetify/styles' + mdi; pinia, router, vuetify; handler 401 -> đăng xuất)   src/App.vue (v-app + router-view + AppSnackbar)
  src/plugins/vuetify.js (locale tiếng Việt `vi`)
  src/router/index.js  (PublicLayout: /, /services (?q=&categoryId=&page=), /services/:id, /login, /register (?type=Worker), /system-check;
                        RoleLayout: /customer, /worker [+ /work-profile], /admin [+ /categories, /services, /workers], mỗi vai trò có /profile;
                        404; guard theo meta; đặt document.title)
  src/services/ http.js (axios + gắn Bearer + interceptor 401), tokenStorage.js (localStorage hc.token/hc.user),
                authApi.js, catalogApi.js (getCategories, getDistricts, getServices, getService), workerApi.js (get/updateMyWorkerProfile),
                adminWorkerApi.js (listWorkers, getWorker, approve/reject/suspend/reactivateWorker),
                adminCatalogApi.js (list/create/updateCategory, list/create/updateService, upload/removeServiceImage, toServicePayload),
                bookingApi.js (quoteBooking, createBooking — gửi `${date}T${time}:00+07:00`; listMyBookings, getMyBooking, cancelMyBooking)
  src/stores/  auth.js (token, user, role, homeRoute, init, login, register->login, refreshMe, updateProfile,
               changePassword, logout), notify.js (snackbar; gọi liên tiếp thì đếm lại thời gian)
  src/utils/   apiError.js (code -> thông báo tiếng Việt; getFieldErrors), validators.js (rules trùng backend),
               roles.js (ROLES, ROLE_LABELS, ROLE_HOME, ROLE_MENUS, safeRedirect), labels.js (WORKER_STATUS, workerStatus, formatDateTime giờ VN,
               PRICING_TYPES, formatMoney, priceText "120.000 đ / giờ", durationText, quantityText, formatMinutes,
               BOOKING_STATUS/bookingStatus, PAYMENT_METHODS, PAYMENT_STATUS, CANCELLED_BY, actorText, quantityUnitText,
               formatTime, formatDateLong, formatSchedule "Thứ Ba, 16/12/2026 · 09:00 – 11:30", vnDateString)
  src/layouts/ PublicLayout.vue, RoleLayout.vue (menu theo vai trò, drawer responsive)
  src/components/common/ AppSnackbar.vue, UserMenu.vue, DataTable.vue (bọc v-data-table-server; v-model page/pageSize; phát "load"),
                         FormDialog.vue (dialog có v-form; validate rồi phát "submit"; prop error/loading/cancelText),
                         ServiceImage.vue (ảnh dịch vụ, không có ảnh → ô có biểu tượng), ServiceCard.vue (thẻ dịch vụ công khai)
  src/views/   HomeView (ô tìm kiếm, danh mục, 8 dịch vụ), services/ServiceListView (tìm, lọc danh mục bằng chip, phân trang, bộ lọc trên URL),
               services/ServiceDetailView (giá, cách tính tiền, thời lượng, số lượng; nút "Đặt lịch" → /customer/book/:id, khách chưa đăng nhập → login rồi quay lại trang đặt),
               customer/BookingCreateView (/customer/book/:serviceId: ngày, giờ mốc 30', số lượng, quận, địa chỉ, liên hệ điền sẵn, ghi chú,
               cách trả; khung tổng tiền gọi quote mỗi khi đổi giờ/số lượng; KHÔNG chọn nhân viên),
               customer/MyBookingsView (/customer/bookings, tab trạng thái lưu ?status=), customer/BookingDetailView (/customer/bookings/:id:
               thông báo theo trạng thái, nhân viên + SĐT + tài khoản khi đã nhận, lịch sử dạng timeline, huỷ kèm lý do),
               admin/AdminCategoriesView (bảng, thêm/sửa, bật/tắt), admin/AdminServicesView (lọc, bảng phân trang, thêm/sửa, bật/tắt, ảnh), NotFoundView, SystemCheckView, auth/LoginView, auth/RegisterView,
               common/ProfileView (dùng chung 3 vai trò), customer/CustomerHomeView (lối tắt đặt dịch vụ, số đơn đang tìm nhân viên, 5 đơn gần đây),
               worker/WorkerHomeView (trạng thái duyệt + nút tới hồ sơ nhân viên), worker/WorkerProfileView (giới thiệu, kinh nghiệm,
               khu vực nhiều lựa chọn, thông tin nhận tiền, trạng thái + lý do của Admin),
               admin/AdminHomeView, admin/AdminWorkersView (tab theo trạng thái, tìm kiếm, bảng phân trang, dialog chi tiết + duyệt/từ chối/tạm ngưng/mở lại)
```

**Chưa tồn tại:** phía nhân viên của đơn (xem việc mới, nhận, bắt đầu, hoàn thành, bỏ nhận — S5/S6), job hết hạn (S6), review, Admin xem đơn + quản lý người dùng (S7), test tự động cho frontend.

## 7. Quy ước đã áp dụng trong code

- Lớp phụ thuộc: Api → Application, Infrastructure; Infrastructure → Application, Core; Application → Core. **Không** viết Repository; Service dùng `IAppDbContext`.
- Enum lưu **chuỗi** trong DB (`HasConversion<string>()`). Thời gian lưu **UTC** (`datetime2`). Tiền `decimal(18,2)`.
- Cấu hình EF theo `IEntityTypeConfiguration<T>`, gom theo nhóm file trong `Data/Configurations/`; `ApplyConfigurationsFromAssembly`.
- Không cascade delete (trừ `WorkerAreas` theo `WorkerProfiles`).
- Email lưu đã chuẩn hoá (trim + chữ thường). `Users.Role` là enum (không có bảng Roles).
- `WorkerProfiles.UserId` là khoá chính; `Bookings.WorkerId` (nullable) và `WorkerAreas.WorkerId` tham chiếu `WorkerProfiles.UserId`. `Services` không thuộc về ai (Admin quản lý). Tên trong code `Worker`, trên giao diện "Nhân viên".
- Chuỗi người dùng nhìn thấy: tiếng Việt. Comment code hiện viết tiếng Việt không dấu.
- Frontend: Composition API (`<script setup>`), store Pinia dạng setup function. Gọi API qua `services/*Api.js` (không gọi axios trực tiếp trong view). Lỗi hiển thị bằng `getErrorMessage(e)` + `getFieldErrors(e)` từ `utils/apiError.js`. Rule form lấy từ `utils/validators.js`. Route mới của vai trò nào thì thêm vào children của layout đó + thêm mục menu vào `ROLE_MENUS`. Route lazy-load (`() => import(...)`).
- Lỗi chuẩn: ProblemDetails + `code` (mã ở mục 7 file thiết kế v2 + mã thêm ở D23). Service ném `AppException`; `ApiExceptionHandler` đổi thành response; lỗi validate DataAnnotations -> 400 `VALIDATION_FAILED` kèm `errors` theo trường.
- Controller **mỏng**: lấy `User.GetUserId()` từ token (không nhận userId từ client), gọi Service. Nghiệp vụ nằm ở `Application/<Nhóm>/…Service`.
- DTO request dùng DataAnnotations + thông báo tiếng Việt. Enum trong JSON là chuỗi, **không nhận số**.
- JWT: claim ngắn `sub`, `role`; `[Authorize(Roles = AuthRoles.Admin)]`. 401 = `AUTH_REQUIRED`, 403 = `AUTH_FORBIDDEN`.
- Danh sách có phân trang: query kế thừa `PageQuery`, trả `PagedResult<T>` bằng `.ToPagedAsync(query, ct)` (D36). API Admin ở `/api/v1/admin/<nhóm>` + `[Authorize(Roles = AuthRoles.Admin)]` ở cấp controller. Hành động đổi trạng thái dùng `PATCH {id}/<động-từ>`; sai trạng thái → 409 `<NHÓM>_INVALID_TRANSITION`.
- Không xoá dữ liệu nghiệp vụ (danh mục, dịch vụ): bật/tắt bằng `IsActive` trong `PUT` (D37). Quy tắc phụ thuộc nhiều trường đặt trong DTO bằng `IValidatableObject` để lỗi rơi đúng trường (`errors.MinQuantity`...). Lỗi cần câu riêng từ server (`VALIDATION_FAILED` không có `errors`, `FILE_INVALID`) → frontend hiện `title` của server (`apiError.js`).
- File tải lên: Application chỉ biết `IFileStorage` + `ImageFiles`; controller nhận `IFormFile` và đưa `Stream` xuống service. Không bao giờ dùng tên file của người dùng.
- Frontend bảng quản trị: dùng `components/common/DataTable.vue` (v-model `page`/`pageSize`, sự kiện `load`); khi đổi bộ lọc thì về trang 1 (nếu đã ở trang 1 thì tự gọi load). Hộp thoại nhập liệu dùng `FormDialog.vue`. Nhãn + màu trạng thái lấy từ `utils/labels.js`.
- Đơn đặt lịch: **chỉ `BookingStateMachine` được đổi `Booking.Status`** (kèm dòng lịch sử, `ChangedByUserId` = người làm, null = hệ thống); service kiểm tra điều kiện riêng (ai, mốc giờ) trước rồi gọi `Transition`, sau đó `SaveChangesAsync` một lần; bắt `DbUpdateConcurrencyException` (RowVersion) → 409 `BOOKING_INVALID_TRANSITION`. Quy tắc tính toán thuần đặt ở `BookingRules` để unit test được. Giá/giờ/thời lượng luôn do server tính; client chỉ gửi `serviceId`, `scheduledStart` (+07:00), `quantity`. Số mốc giờ đọc từ `BookingOptions` (không viết cứng trong service).
- Thông tin nhân viên chỉ trả cho khách khi đơn ở `Confirmed/InProgress/Completed`; `BankInfo` chỉ khi khách chọn `BankTransfer` (D41). Đơn của người khác → 404 (không phải 403).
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
- Kiểm tra SPA không cần trình duyệt thật: `msedge --headless=new --dump-dom --virtual-time-budget=6000 <url>` (Edge có sẵn tại `C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe`). **Dump DOM không phát hiện lỗi CSS** — phải chụp ảnh màn hình (S2 phát hiện `main.js` thiếu `import 'vuetify/styles'` từ S0, chỉ nhìn ảnh mới thấy).
- Kiểm tra giao diện có đăng nhập: Edge `--headless=new --remote-debugging-port=...` + script Node điều khiển qua Chrome DevTools Protocol (Node 24 có sẵn `WebSocket`, không cần cài Playwright): đặt `hc.token/hc.tokenExpiresAt/hc.user` vào localStorage, `Page.navigate`, `Input.insertText`, `Input.dispatchMouseEvent`, `Page.captureScreenshot`. Lưu ý: nút Vuetify viết HOA bằng CSS nên `innerText` ra "LƯU" — tìm nút bằng `textContent`; `v-autocomplete` chỉ mở menu với sự kiện chuột thật (không mở bằng `el.click()`); nhiều dialog chồng nhau thì bấm nút của dialog trên cùng.
- `PATCH` không có body → ASP.NET trả **415**, không phải 400; test "thiếu lý do" phải gửi `{}`.
- Upload vượt `RequestSizeLimit` (10 MB) → ASP.NET tự trả 400 `VALIDATION_FAILED` (không đọc được form), không phải 500. Ảnh 2–10 MB → service trả `FILE_INVALID`.
- Khi VS đang chạy API (khoá `bin`): build/test ra thư mục tạm `-p:OutDir=...`; chạy thử API bằng `dotnet <tạm>\HomeCleaning.Api.dll --contentRoot d:\Do_An\backend\HomeCleaning.Api --urls http://localhost:5099` (user-secrets vẫn đọc được); tạo DB tạm bằng `dotnet ef database update --no-build --connection "..."` (chỉ đúng khi không có migration mới). Đặt `Uploads__RootPath` sang thư mục tạm để không ghi ảnh thử vào project.
- Kiểm tra upload trên giao diện headless: CDP `DOM.getDocument` → `DOM.querySelector('input[type=file]')` → `DOM.setFileInputFiles`.
- Nhiều chỗ test dùng chung 1 DB (collection "api"): không assert số lượng tuyệt đối của dữ liệu dùng chung (ví dụ số danh mục) — tạo dữ liệu riêng rồi lọc theo nó.
- `PATCH` có body tuỳ chọn (huỷ đơn): khai báo `[FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] CancelBookingRequest? request` thì không gửi body vẫn 200 (không còn 415).
- `new DateTimeOffset(dt, +7h)` **ném lỗi nếu `dt.Kind == Utc`** (`DateTime.UtcNow.Add(...).Date` vẫn là Utc) → `DateTime.SpecifyKind(..., Unspecified)` trước.
- Build test vào cùng thư mục tạm `OutDir` với API sẽ ghi đè `HomeCleaning.Api.deps.json` → chạy API từ thư mục đó báo thiếu `Microsoft.EntityFrameworkCore`. Trước khi chạy thử API, **build lại riêng project Api** vào thư mục tạm.
- Script CDP: **không dùng `captureBeyondViewport: true`** khi chụp — sau đó vùng nhìn bị lệch, các cú bấm chuột tiếp theo rơi sai chỗ. Lần đầu Vite gặp component Vuetify mới (VRadio, VTimeline…) nó tự tải lại trang giữa chừng → chạy script lần 2 khi Vite đã "ấm". `sqlcmd -Q` không nhận câu nhiều dòng (gộp thành 1 dòng).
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
| 2026-12-13 | Commit `412cb91` "S0 + S1 + chuyển sang mô hình v3" trên nhánh `main` (người dùng yêu cầu); sửa đề cương docx theo role (bản mới, giữ bản gốc) | Không có bí mật / bin / obj / node_modules / dist trong commit |
| 2026-12-14 | **S2:** D35, D36; backend: `Paging`, `CatalogService`, `WorkerProfileService`, `AdminWorkerService`, 3 controller (catalog, workers/me/profile, admin/workers); frontend: `DataTable`, `FormDialog`, `labels.js`, 3 service API, `WorkerProfileView` (/worker/work-profile), `AdminWorkersView` (/admin/workers), menu + route, locale `vi`. **Sửa 2 lỗi cũ phát hiện khi chạy thử:** `main.js` thiếu `import 'vuetify/styles'` (giao diện mất CSS nền từ S0); snackbar gọi liên tiếp bị tắt sớm | `dotnet build` 0 cảnh báo; `dotnet test` **54/54** (21 test mới: WP-1…WP-7, catalog 5/12, phân trang 400 khi pageSize=51/page=0/status lạ); DB test tự xoá; `npm run build` OK. Chạy thật (API 5099 + Vite 5174, DB tạm `HomeCleaning_UiCheck` đã xoá) bằng Edge headless + CDP (script tại scratchpad `s2ui/`): nhân viên điền form trên giao diện (validate báo lỗi khi trống; lưu 2 khu vực + 3 năm) → Admin thấy ở tab Chờ duyệt → từ chối (bắt buộc lý do) → nhân viên thấy lý do, sửa → về Chờ duyệt → Admin duyệt → tạm ngưng (lý do) → mở lại → Approved; nhân viên vào `/admin/workers` bị đưa về `/worker`; **0 lỗi/cảnh báo console**. Chưa thử bằng tay trong VS |
| 2026-12-14 | **S3:** D37–D39 + AC SV-1…SV-8 (thiết kế v3 mục 8); backend: `AdminCatalogService` (danh mục, dịch vụ, ảnh), API công khai `GET /services`, `/services/{id}`, `IFileStorage` + `LocalFileStorage` + phục vụ `/uploads` (nosniff), `BadHttpRequestException` → 400/413 thay vì 500, `Uploads:RootPath`, gitignore `wwwroot/uploads/`; frontend: `AdminCategoriesView`, `AdminServicesView` (form giá theo kiểu tính, tải ảnh), `ServiceListView`, `ServiceDetailView`, trang chủ mới, `ServiceCard`, `ServiceImage`, menu Admin + nút "Dịch vụ" trên thanh trên | VS đang chạy API nên build/test ra thư mục tạm. `dotnet build` 0 cảnh báo; `dotnet test` **76/76** (22 mới); DB test + thư mục ảnh test tự xoá; `npm run build` OK. Chạy thật (API từ bản build tạm + Vite 5174, DB tạm `HomeCleaning_UiCheck` + thư mục ảnh tạm, đều đã xoá): Admin thêm danh mục (validate rỗng, trùng tên → "Tên danh mục đã tồn tại."), thêm dịch vụ (giá lẻ bị chặn), tải ảnh PNG qua ô chọn file, ảnh mở được qua proxy `image/png`; khách chưa đăng nhập thấy trên trang chủ, tìm theo từ khoá, lọc danh mục (vào URL), mở chi tiết (giá, "Tổng tiền = 120.000 đ × số giờ", "Đăng nhập để đặt lịch"); Admin tắt dịch vụ → trang chi tiết báo ngừng cung cấp, trang chủ không còn; khách vào `/admin/services` → trang đăng nhập; chạy lại kịch bản S2 vẫn đạt; **0 lỗi console** |
| 2026-12-14 | **S4 (Checkpoint 1):** D40–D42 + AC BK-9…BK-12; backend: `BookingOptions` (mục `Booking` trong appsettings), `BookingRules`, `BookingStateMachine`, `CustomerBookingService`, `BookingsController` (quote, tạo, danh sách, chi tiết, lịch sử, huỷ); khách không chọn nhân viên, `workerId`/giá/`customerId` trong body bị bỏ qua; frontend: `bookingApi.js`, trang đặt lịch (tổng tiền tính bởi server, hiện lại tổng tiền trên nút ở màn hình nhỏ), Đơn của tôi, chi tiết đơn + huỷ, trang của khách, nút "Đặt lịch" ở chi tiết dịch vụ, menu "Đơn của tôi", nhãn trạng thái đơn; `FormDialog` thêm `cancelText` | VS đang chạy API nên build/test ra thư mục tạm. `dotnet build` 0 cảnh báo; `dotnet test` **140/140** (64 mới: 38 unit + 26 API); DB test tự xoá (1 DB sót từ lần chạy lỗi đầu đã xoá). `npm run build` OK. Chạy thật (API 5099 + Vite 5174, DB tạm `HomeCleaning_UiCheck` đã xoá), script scratchpad `s4ui/`: khách chưa đăng nhập → link login có `redirect=/customer/book/<id>`; bấm Đặt lịch → form (liên hệ điền sẵn, ngày mặc định mai); bấm gửi khi thiếu → báo lỗi từng ô; 2 giờ = 240.000 đ, nhập 9 → "Số lượng phải từ 2 đến 8 giờ." từ server, 2,5 giờ = 300.000 đ / 09:00–11:30; đặt (chuyển khoản) → trang chi tiết "Đang tìm nhân viên", lịch sử "Khách tạo đơn"; danh sách + tab Đã huỷ; huỷ kèm lý do → "Đơn đã bị huỷ bởi Bạn"; đơn giả lập Confirmed → thấy tên, SĐT, tài khoản nhân viên; đổi giờ hẹn còn 2h → "Còn dưới 4 giờ…", mất nút huỷ; trang của khách; màn hình 390px; nhân viên vào `/customer/bookings` bị đưa đi; **0 lỗi console**. Chạy lại script S2: đạt; S3: chỉ 2 dòng do dữ liệu cũ tích luỹ (không phải lỗi). Chưa thử bằng tay trong VS |
