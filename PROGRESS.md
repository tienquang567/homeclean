# PROGRESS.md — Trạng thái chi tiết của dự án (đọc `TIEP_TUC.md` trước, rồi tới file này)

> **Mục đích:** giúp AI nắm ngữ cảnh nhanh mà không phải quét lại toàn bộ dự án.
> **Quy tắc:** đọc `PROGRESS.md` → rồi `DECISIONS.md` (quyết định không được tự đổi). Nghiệp vụ hiện hành: **`Thiet_ke_v3_mo_hinh_dieu_phoi.md`** (mô hình kiểu Grab). `Thiet_ke_chuc_nang_luong_tieu_chi_v2.md` chỉ còn dùng cho phần v3 không ghi đè (quy ước API, phi chức năng, AU-*, thang điểm, DoD).
> **Cập nhật file này sau MỖI nhiệm vụ** (checklist ở mục 9).

---

## 1. Tóm tắt dự án (3 dòng)

Website đặt dịch vụ dọn dẹp tại nhà, **mô hình điều phối kiểu Grab (v3, từ 2026-12-13)**: **Customer** đặt đơn theo dịch vụ + đơn giá do **Admin** niêm yết; **Worker (Nhân viên)** đã được duyệt xem việc mới trong khu vực mình và tự nhận (ai trước được trước). Đồ án **1 người, 8 tuần**, Hà Nội. Backend ASP.NET Core 9 + EF Core + SQL Server; Frontend Vue 3 + Vuetify 3. Cấm: phân công nhân viên, công ty nhiều nhân viên, realtime, hệ thống tự giao việc, Microservices, Docker, thanh toán online.

## 2. Trạng thái hiện tại

| Mục | Giá trị |
|-----|---------|
| Tuần/lát hiện tại | **S0 → S7 xong** (S2–S7 làm sớm, ngày 2026-12-14) — đã qua Checkpoint 2 (trọn luồng): khách đặt → nhân viên nhận (hoặc bỏ nhận) → bắt đầu → hoàn thành → đã thu tiền → khách đánh giá; đơn không ai nhận tự hết hạn; Admin quản lý người dùng và đơn. **Đang FEATURE FREEZE (D52): từ đây không thêm chức năng mới**, chỉ sửa lỗi, giao diện, dữ liệu demo, tài liệu (ngoại lệ: ví D56, bản đồ và giới hạn nợ D57 đã làm theo yêu cầu người dùng; AD-02 nếu dư thời gian) |
| Giai đoạn v1 đã xong | 1 (Khởi tạo), 2 (Database), 3 (Xác thực) |
| Việc kế tiếp | Xem `BAN_GIAO.md` mục 6 và `TIEP_TUC.md` mục 2 |
| Chờ người dùng | Xem `BAN_GIAO.md` mục 7 và `TIEP_TUC.md` mục 3 |
| Git | Nhánh **`main`**. S5–S8 (tới D57) commit ngày 2026-12-16 theo yêu cầu người dùng. Xem `git log` và `git remote -v`. Không tự commit, push khi người dùng chưa yêu cầu |
| Test tự động | `backend/HomeCleaning.Tests` (xUnit): **235 test đạt** — `LocationTests` 12 (D57) + `WalletTests` 14 (D56) + `DemoSeederTests` 10 (D53) + `AdminUserTests` 5 (AD-1, AD-2, lọc, số liệu) + `AdminBookingTests` 4 (BK-09, AD-5) + `AuthorizationMatrixTests` 4 (ma trận 401/403 cho mọi endpoint, 404 khi không sở hữu) + `AuthTests` 33 + `WorkerTests` 21 (WP-1…WP-7) + `CatalogAdminTests` 27 (SV-1…SV-8) + `BookingRulesTests` 49 (unit, không DB: số lượng, giờ, giá, hạn chờ, huỷ, mã đơn, trùng lịch, giờ bắt đầu, hạn bỏ nhận, hạn đánh giá, máy trạng thái) + `BookingTests` 26 (BK-1…BK-7, BK-9…BK-12) + `WorkerJobTests` 16 (WK-1…WK-5, WK-7…WK-10, có test 2 người nhận cùng lúc + test RowVersion) + `ReleaseAndExpiryTests` 5 (WK-6, WK-7 bỏ nhận, BK-8 job hết hạn) + `ReviewTests` 9 (RV-1…RV-7, đánh giá trùng gửi cùng lúc, 2 đánh giá cùng nhân viên cùng lúc). Frontend: chưa có test tự động; có script kiểm tra giao diện bằng Edge headless (xem mục 8) |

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
| S5 (tuần 5) | WK-03 việc mới · WK-04 nhận việc (test đồng thời) · WK-05 việc của tôi + start/complete/paid · unit test máy trạng thái — WK-1…WK-5, WK-7…WK-10 đạt (test tự động) + chạy thử giao diện thật trọn luồng 2 nhân viên + khách | ✅ |
| S6 (tuần 6) | WK-06 bỏ nhận · BK-07 job hết hạn · RV-01…03 đánh giá nhân viên — **Checkpoint 2** — WK-6, BK-8, RV-1…RV-7 đạt (test tự động) + chạy thử giao diện thật (bỏ nhận, đánh giá, Admin ẩn, job nền thật chuyển đơn sang Hết hạn) | ✅ |
| S7 (tuần 7) | AD-01 người dùng (xem, khoá/mở) · BK-09 Admin xem/huỷ đơn · quét IDOR · **feature freeze** — AD-1, AD-2, AD-5 + ma trận phân quyền đạt (test tự động) + chạy thử giao diện thật | ✅ |
| S8 (tuần 8) | Hoàn thiện, responsive, dữ liệu demo (≥ 3 nhân viên) ✅, báo cáo, tập demo | 🔄 |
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
              WorkerJobService (viec moi ListJobs, Accept (RowVersion), ListMyBookings, GetMyBooking, Start, Complete, MarkPaid; EnsureApproved),
              WorkerJobDtos (JobBoardQuery, JobListItem — khong dia chi/SDT, WorkerBookingQuery, WorkerBookingListItem, WorkerBookingDetailDto + co can*),
              BookingQueries (LoadHistoryAsync dung chung), BookingRules them Overlaps (dem di chuyen) + StartAvailableAt
              + WorkerCanRelease/ReleaseDeadline + ReviewDeadline; WorkerJobService.ReleaseAsync (bo nhan, D46),
              ReviewService (Create — khoa dong WorkerProfile roi tinh lai AvgRating/ReviewCount trong 1 transaction; GetForBooking,
              ListForWorker, ListForAdmin, SetVisibility), ReviewDtos (CreateReviewRequest, ReviewDto, WorkerReviewItem, AdminReviewQuery,
              AdminReviewItem, ReviewVisibilityRequest), BookingExpiryService (ExpireDueAsync: Pending qua han -> Expired, luu tung don,
              ChangeTracker.Clear sau moi don; IAppDbContext co them ChangeTracker),
              CustomerBookingService (Quote, Create, List, Get, GetHistory, Cancel — chi don cua chinh khach), BookingDtos (QuoteBookingRequest,
              CreateBookingRequest, CancelBookingRequest, CustomerBookingQuery, QuoteResponse, BookingListItem, BookingDetailDto, WorkerContactDto, BookingHistoryDto)
              AdminBookingService (S7: List lọc status/districtId/customerId/workerId/q, Get, Cancel — D51), AdminBookingDtos (AdminBookingQuery,
              AdminBookingListItem, AdminBookingDetailDto có canCancel, AdminCancelBookingRequest lý do 5–500 ký tự)
    Users/ AdminUserService (S7: List lọc role/isActive/q, Get kèm số liệu, Lock, Unlock — D50), AdminUserDtos
    DependencyInjection.cs  (AddApplication: TimeProvider, AccountService, CatalogService, AdminCatalogService, WorkerProfileService, AdminWorkerService,
                             CustomerBookingService, WorkerJobService, ReviewService, BookingExpiryService, AdminBookingService, AdminUserService)
  HomeCleaning.Infrastructure/      (phụ thuộc Application + Core)
    Data/ AppDbContext, DbSeeder (seed Admin), DemoSeeder (D53: du lieu demo, moc gio tinh tu luc chay, dung qua BookingRules + BookingStateMachine), Configurations/ (User + WorkerProfile + WorkerArea, Catalog, Service, Booking), Migrations/ (InitialCreate, SwitchToWorkerModel)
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
                 · JobsController (Worker: GET jobs ?districtId=&page=, POST jobs/{id}/accept)
                 · WorkerBookingsController (Worker: GET workers/me/bookings ?status=, GET {id}, PATCH {id}/start|complete|paid,
                   PATCH {id}/release 204 — body { reason } có thể bỏ trống; GET /api/v1/workers/me/reviews)
                 · BookingsController thêm POST bookings/{id}/review (201) · AdminReviewsController (GET admin/reviews ?isVisible=&rating=,
                   PATCH {id}/visibility { isVisible })
                 · AdminBookingsController (GET admin/bookings, GET {id}, PATCH {id}/cancel { reason } bắt buộc)
                 · AdminUsersController (GET admin/users, GET {id}, PATCH {id}/lock|unlock — xoá cache ActiveUserCache để có hiệu lực ngay)
    Jobs/ BookingExpiryWorker (BackgroundService: chạy ngay khi khởi động rồi mỗi `Booking:ExpiryJobMinutes` phút; không đăng ký khi môi trường Testing)
          DemoSeedCommand (lệnh `--seed-demo [--reset]`, chỉ Development, làm xong thì thoát)
    Files/ LocalFileStorage (IFileStorage: tên GUID, chặn "../", phục vụ /uploads; thư mục từ `Uploads:RootPath`, mặc định wwwroot/uploads — gitignore)
    Auth/ AuthSetup (JWT bearer + ReadJwtOptions), ActiveUserCache (IsActive cache 60s, có Invalidate), AuthRoles (Customer, Worker, Admin), ClaimsPrincipalExtensions.GetUserId()
    Errors/ ProblemResponses (ghi ProblemDetails + code), ApiExceptionHandler
    appsettings.json (ConnectionStrings, Cors, Jwt, RateLimit, Uploads, Booking, Seed) — Program.cs đăng ký BookingOptions từ mục "Booking"
  HomeCleaning.Tests/               (xUnit; tham chiếu Api + Application + Infrastructure + Core)
    Infrastructure/ TestApiFactory (DB riêng HomeCleaning_Test_xxxx, tự tạo/xoá; collection "api"), TestHelpers, RoleProbeController (endpoint chỉ-Admin để thử 403)
    Auth/ AuthTests (33 test)    Workers/ WorkerTests (21 test: catalog, WP-1…WP-7, danh sách + phân trang)
    Catalog/ CatalogAdminTests (22 test: SV-1…SV-8; ảnh lưu ở thư mục tạm `factory.UploadsRoot`, tự xoá)
    Infrastructure/BookingFlow (S6: tạo nhanh khách / nhân viên đã duyệt / dịch vụ / đơn / đơn đã hoàn thành qua API thật)
    Demo/ DemoSeederTests (10 test, database riêng, không thuộc collection "api")
    Admin/ AdminUserTests (5 test) · AdminBookingTests (4 test)
    Security/ AuthorizationMatrixTests (4 test: bảng `Endpoints` liệt kê mọi endpoint cần đăng nhập; thiếu endpoint mới thì test tự báo lỗi)
    Bookings/ ReleaseAndExpiryTests (5 test: WK-6, WK-7 bỏ nhận, BK-8 — gọi thẳng BookingExpiryService) · ReviewTests (9 test: RV-1…RV-7 + 2 test gửi cùng lúc)
    Bookings/ BookingRulesTests (49 unit test, "bây giờ" cố định) · BookingTests (26 test API: BK-1…BK-7, BK-9…BK-12; đơn "đã có
              nhân viên nhận" được giả lập bằng cách sửa thẳng DB) · WorkerJobTests (16 test: WK-1…WK-5, WK-7…WK-10; nhân viên được
              duyệt + gán khu vực thẳng trong DB; "thời gian trôi" = sửa `ScheduledStart` trong DB)

frontend/home-cleaning-client/
  vite.config.js (proxy /api,/uploads -> API_TARGET, mặc định http://localhost:5073)
  src/main.js (import 'vuetify/styles' + mdi; pinia, router, vuetify; handler 401 -> đăng xuất)   src/App.vue (v-app + router-view + AppSnackbar)
  src/plugins/vuetify.js (locale tiếng Việt `vi`; bảng màu + kiểu mặc định của thẻ, nút, ô nhập theo D54)
  src/styles/main.css (phần Vuetify không chỉnh được bằng theme)   src/utils/brand.js (APP_NAME, pageTitle)   src/composables/useLogout.js
  src/router/index.js  (PublicLayout: /, /services (?q=&categoryId=&page=), /services/:id, /login, /register (?type=Worker), /system-check;
                        RoleLayout: /customer, /worker [+ /work-profile], /admin [+ /bookings, /bookings/:id, /users, /categories, /services, /workers, /reviews],
                        mỗi vai trò có /profile;
                        404; guard theo meta; đặt document.title)
  src/services/ http.js (axios + gắn Bearer + interceptor 401), tokenStorage.js (localStorage hc.token/hc.user),
                authApi.js, catalogApi.js (getCategories, getDistricts, getServices, getService), workerApi.js (get/updateMyWorkerProfile),
                adminWorkerApi.js (listWorkers, getWorker, approve/reject/suspend/reactivateWorker),
                adminCatalogApi.js (list/create/updateCategory, list/create/updateService, upload/removeServiceImage, toServicePayload),
                bookingApi.js (quoteBooking, createBooking — gửi `${date}T${time}:00+07:00`; listMyBookings, getMyBooking, cancelMyBooking),
                workerJobApi.js (listJobs, acceptJob, listMyJobs, getMyJob, startJob, completeJob, markJobPaid, releaseJob, listMyReviews),
                bookingApi.js thêm reviewBooking, adminReviewApi.js (listReviews, setReviewVisibility),
                adminUserApi.js (listUsers, getUser, lockUser, unlockUser), adminBookingApi.js (listAdminBookings, getAdminBooking, cancelAdminBooking)
  src/stores/  auth.js (token, user, role, homeRoute, init, login, register->login, refreshMe, updateProfile,
               changePassword, logout), notify.js (snackbar; gọi liên tiếp thì đếm lại thời gian)
  src/utils/   apiError.js (code -> thông báo tiếng Việt; getFieldErrors), validators.js (rules trùng backend),
               roles.js (ROLES, ROLE_LABELS, ROLE_HOME, ROLE_MENUS, safeRedirect), labels.js (WORKER_STATUS, workerStatus, formatDateTime giờ VN,
               PRICING_TYPES, formatMoney, priceText "120.000 đ / giờ", durationText, quantityText, formatMinutes,
               BOOKING_STATUS/bookingStatus, PAYMENT_METHODS, PAYMENT_STATUS, CANCELLED_BY, actorText, quantityUnitText,
               formatTime, formatDateLong, formatSchedule "Thứ Ba, 16/12/2026 · 09:00 – 11:30", vnDateString,
               jobStatus — cùng trạng thái nhưng chữ theo góc nhìn nhân viên: "Chờ nhận", "Đã nhận – sắp làm", "Đã huỷ"…)
  src/assets/images/*.webp + src/utils/serviceImages.js (ảnh minh hoạ theo danh mục 1–5 khi dịch vụ chưa có ảnh; truyền `category-id` cho ServiceImage, trang Admin không truyền để thấy dịch vụ nào thiếu ảnh)
  src/layouts/ AuthLayout.vue (đăng nhập/đăng ký: ảnh trái, form phải, giữ ?redirect=), AppFooter ở PublicLayout, PublicLayout.vue, CustomerLayout.vue (cả hai dùng components/common/AppHeader.vue, link từ headerLinks() trong roles.js), RoleLayout.vue (nhân viên + Admin: menu trái theo ROLE_MENUS)
  src/components/common/ AppSnackbar.vue, UserMenu.vue, DataTable.vue (bọc v-data-table-server; v-model page/pageSize; phát "load"),
                         FormDialog.vue (dialog có v-form; validate rồi phát "submit"; prop error/loading/cancelText),
                         ServiceImage.vue (ảnh dịch vụ, không có ảnh → ô có biểu tượng), ServiceCard.vue (thẻ dịch vụ công khai),
                         BookingHistory.vue (timeline lịch sử đơn; prop viewer Customer/Worker để ghi "Bạn" đúng người, trang Admin truyền viewer="" để ghi rõ vai trò; statusText tuỳ chọn)
  src/views/   HomeView (ô tìm kiếm, danh mục, 8 dịch vụ), services/ServiceListView (tìm, lọc danh mục bằng chip, phân trang, bộ lọc trên URL),
               services/ServiceDetailView (giá, cách tính tiền, thời lượng, số lượng; nút "Đặt lịch" → /customer/book/:id, khách chưa đăng nhập → login rồi quay lại trang đặt),
               customer/BookingCreateView (/customer/book/:serviceId: ngày, giờ mốc 30', số lượng, quận, địa chỉ, liên hệ điền sẵn, ghi chú,
               cách trả; khung tổng tiền gọi quote mỗi khi đổi giờ/số lượng; KHÔNG chọn nhân viên),
               customer/MyBookingsView (/customer/bookings, tab trạng thái lưu ?status=), customer/BookingDetailView (/customer/bookings/:id:
               thông báo theo trạng thái, nhân viên + SĐT + tài khoản khi đã nhận, lịch sử dạng timeline, huỷ kèm lý do),
               admin/AdminCategoriesView (bảng, thêm/sửa, bật/tắt), admin/AdminServicesView (lọc, bảng phân trang, thêm/sửa, bật/tắt, ảnh), NotFoundView, SystemCheckView, auth/LoginView, auth/RegisterView,
               common/ProfileView (dùng chung 3 vai trò), customer/CustomerHomeView (lối tắt đặt dịch vụ, số đơn đang tìm nhân viên, 5 đơn gần đây),
               worker/WorkerHomeView (trạng thái duyệt + nút "Xem việc mới" + 5 việc đang/sắp làm),
               worker/JobBoardView (/worker/jobs: thẻ việc, lọc khu vực bằng chip, tự tải lại 20 giây — dừng khi tab ẩn, hộp xác nhận nhận việc,
               409 → báo lỗi + tải lại; chưa duyệt → cảnh báo + nút tới hồ sơ), worker/MyJobsView (/worker/my-jobs, tab Sắp làm/Đang làm/
               Hoàn thành/Đã huỷ/Tất cả, ?status=), worker/MyJobDetailView (/worker/my-jobs/:id: liên hệ khách + nút gọi, khung "bước
               tiếp theo" Bắt đầu / Hoàn thành / Đã thu tiền theo cờ server, hộp xác nhận, lịch sử, khung "Bỏ nhận" + lý do (hoặc báo quá hạn),
               đánh giá của khách), worker/WorkerReviewsView (/worker/reviews: điểm TB + danh sách đánh giá, phân trang),
               customer/BookingDetailView thêm khung "Đánh giá nhân viên" (v-rating + nhận xét, hạn 14 ngày, báo "đã bị ẩn") + nhắc đánh giá ở đầu trang,
               admin/AdminReviewsView (/admin/reviews: tab Tất cả/Đang hiện/Đã ẩn, lọc số sao, công tắc ẩn/hiện), worker/WorkerProfileView (giới thiệu, kinh nghiệm,
               khu vực nhiều lựa chọn, thông tin nhận tiền, trạng thái + lý do của Admin),
               admin/AdminHomeView, admin/AdminWorkersView (tab theo trạng thái, tìm kiếm, bảng phân trang, dialog chi tiết + duyệt/từ chối/tạm ngưng/mở lại),
               admin/AdminUsersView (/admin/users: tab vai trò, lọc tình trạng, tìm, dialog chi tiết + số liệu, khoá/mở có hỏi lại, nút "Xem đơn"),
               admin/AdminBookingsView (/admin/bookings: tab trạng thái, tìm, lọc quận, nhận ?customerId= / ?workerId= / &name= từ trang Người dùng),
               admin/AdminBookingDetailView (/admin/bookings/:id: khách, nhân viên, thanh toán, đánh giá, lịch sử, huỷ kèm lý do bắt buộc)
```

**Chưa tồn tại:** thống kê AD-02 (tuỳ chọn), test tự động cho frontend.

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
- Phía nhân viên: API việc mới / nhận việc đòi `Approved` (403 `WORKER_NOT_APPROVED`); API "việc của tôi" thì không (Suspended làm nốt việc đã nhận). Địa chỉ + SĐT khách chỉ lộ sau khi chính nhân viên đó nhận và đơn còn hiệu lực. Nút thao tác trên giao diện hiện theo cờ `canStart/canComplete/canMarkPaid` do server tính (không tự đoán ở frontend). Mốc `StartEarlyMinutes`, `TravelBufferMinutes` đọc từ `BookingOptions`.
- Đánh giá: điểm nhân viên luôn **tính lại** từ các đánh giá đang hiện (không cộng dồn), trong transaction có khoá dòng `WorkerProfiles` trước — làm vậy cho cả tạo / ẩn / hiện. Job nền không chạy trong môi trường `Testing`; muốn thử job thật thì đặt `Booking__ExpiryJobMinutes=1` cho API tạm.
- Thông tin nhân viên chỉ trả cho khách khi đơn ở `Confirmed/InProgress/Completed`; `BankInfo` chỉ khi khách chọn `BankTransfer` (D41). Đơn của người khác → 404 (không phải 403).
- Admin: không khoá được tài khoản Admin (400 `USER_LOCK_NOT_ALLOWED`); khoá tài khoản **không** tự đổi đơn đang có; Admin chỉ huỷ được đơn Pending/Confirmed, không bị giới hạn 4 giờ, lý do bắt buộc và khách + nhân viên đều thấy (D50, D51).
- Thêm endpoint cần đăng nhập → phải thêm một dòng vào bảng `Endpoints` trong `AuthorizationMatrixTests`, nếu không test `EveryProtectedEndpoint_IsInTheMatrix` sẽ báo lỗi.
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
- Test "2 người nhận cùng lúc" qua HTTP (`Task.WhenAll`) có thể không thật sự chen nhau (request chạy nối tiếp vẫn ra 1 đạt + 1 409) → thêm test mức DB: 2 `AppDbContext` cùng đọc một đơn, ghi lần 2 phải ném `DbUpdateConcurrencyException` (chứng minh RowVersion hoạt động).
- `ExecuteUpdateAsync` nằm ở gói EF **Relational**, tầng Application chỉ có `Microsoft.EntityFrameworkCore` → không dùng được; muốn khoá một dòng trong transaction thì đọc + sửa + `SaveChangesAsync` (SQL Server giữ khoá ghi tới khi commit).
- Hai request cùng ghi một dòng mà mỗi bên lại đọc bảng khác trong transaction dễ **deadlock**; khoá dòng chung (`WorkerProfiles`) **trước** rồi mới kiểm tra/ghi thì các request xếp hàng lần lượt.
- Endpoint có `[Consumes("multipart/form-data")]` (tải ảnh) trả **415 trước khi kiểm tra quyền** nếu gửi sai kiểu nội dung → test phân quyền phải gửi đúng multipart mới thấy 401/403.
- Trong template Vue, khoảng trắng xuống dòng giữa hai thẻ bị bỏ (chữ dính nhau, vd "Điểm:Chưa có") → dùng class khoảng cách như `mr-1`.
- IDE báo `vue/no-multiple-template-root`, `vue/no-v-model-argument`: luật của Vue 2, bỏ qua (dự án dùng Vue 3, `npm run build` vẫn đạt).
- Link `ai.studio/apps/...` của người dùng là app riêng, chuyển sang trang đăng nhập Google → không đọc được; cần người dùng tải zip mã nguồn hoặc gửi ảnh.
- Người dùng làm một mình, mới học: giải thích đơn giản bằng tiếng Việt, mỗi lần một nhiệm vụ nhỏ, nêu cách kiểm tra, **chỉ nói đã chạy khi thật sự chạy**.

## 9. Checklist cập nhật file này sau mỗi nhiệm vụ

- [ ] Cập nhật `TIEP_TUC.md` (file ngắn để mở chat mới làm tiếp; sửa đè, theo mục 6 của file đó).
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
| 2026-12-14 | Commit `dc7aaca` "S2 + S3 + S4" trên `main` (người dùng đồng ý; đã quét không có bí mật). Người dùng gửi link thiết kế FE trên AI Studio → không mở được (cần đăng nhập), hoãn | — |
| 2026-12-14 | **S5:** D43–D45 + AC WK-9, WK-10; backend: `WorkerJobService` (việc mới lọc khu vực/hết hạn/trùng lịch có đệm 30', nhận việc theo thứ tự kiểm tra D44 + RowVersion, việc của tôi, bắt đầu ≥ giờ hẹn − 30', hoàn thành + `CompletedCount`, đã thu tiền), `JobsController`, `WorkerBookingsController`, `BookingQueries`, `BookingRules.Overlaps/StartAvailableAt`, `StartEarlyMinutes`/`TravelBufferMinutes` trong appsettings; frontend: `workerJobApi.js`, `JobBoardView`, `MyJobsView`, `MyJobDetailView`, `BookingHistory.vue` (dùng chung, trang khách cũng chuyển sang), `WorkerHomeView` có lịch sắp tới, menu "Việc mới"/"Việc của tôi", `jobStatus` | `dotnet build` 0 cảnh báo; `dotnet test` **162/162** (22 mới), chạy lại riêng `WorkerJobTests` thêm 2 lần vẫn 16/16; DB test tự xoá. `npm run build` OK. Chạy thật (DB tạm đã xoá), script scratchpad `s5ui/`: nhân viên chưa duyệt → cảnh báo; nhân viên A thấy 3 việc trong 2 khu vực của mình, không thấy việc khu vực khác, không thấy địa chỉ/SĐT; lọc khu vực; nhận việc → trang chi tiết có địa chỉ + SĐT, "bấm Bắt đầu được từ 08:30"; việc trùng giờ biến khỏi danh sách; B nhận trước → A bấm nhận → "Việc này đã có nhân viên khác nhận." + thẻ biến mất; khách thấy tên, SĐT, tài khoản của A; tới giờ → Bắt đầu → Hoàn thành → Đã thu tiền; tab Hoàn thành; khách thấy "Hoàn thành / Đã thanh toán" + lịch sử 4 bước; khách vào `/worker/jobs` bị chặn; màn hình 390px; **0 lỗi console**. Chạy lại script S4: đạt |
| 2026-12-14 | **S6 (Checkpoint 2):** D46–D49; backend: `WorkerJobService.ReleaseAsync` + cờ `canRelease`/`releaseDeadline`, `ReviewService` (tạo đánh giá, tính lại điểm nhân viên trong transaction có khoá dòng, danh sách cho nhân viên/Admin, ẩn/hiện), `BookingExpiryService` + `BookingExpiryWorker` (BackgroundService), `AdminReviewsController`, `POST bookings/{id}/review`, `PATCH …/release`, `GET workers/me/reviews`; chi tiết đơn của khách có `review`/`canReview`/`reviewDeadline`; `ReviewWindowDays`, `ExpiryJobMinutes` trong appsettings; frontend: nút + hộp thoại "Bỏ nhận", khung đánh giá (sao + nhận xét) và nhắc đánh giá ở trang đơn của khách, trang "Đánh giá của tôi" (nhân viên), trang Admin "Đánh giá" (lọc, công tắc ẩn/hiện), menu + route | VS đang chạy API nên build/test ra thư mục tạm. `dotnet build` 0 cảnh báo; `dotnet test` **181/181** (19 mới), chạy lại riêng 2 file test mới thêm 2 lần vẫn 14/14; DB test tự xoá. `npm run build` OK. Chạy thật (API tạm với job hết hạn **mỗi 1 phút**, DB tạm đã xoá), script scratchpad `s6ui/`: A bỏ nhận kèm lý do → về "Việc của tôi", B thấy lại việc đó; khách thấy "Đang tìm nhân viên" + "Nhân viên bỏ nhận: Bận việc gia đình", không còn tên A; việc còn < 4h → "Đã quá hạn bỏ nhận", không có nút; khách gửi khi chưa chọn sao → "Vui lòng chọn số sao.", chọn 5 sao + nhận xét → "5.0 (1 đánh giá)"; A thấy đánh giá (không có tên khách); Admin ẩn → tab Đã ẩn có, Đang hiện không; A còn "0 đánh giá"; khách thấy "đã bị quản trị viên ẩn"; đơn quá hạn được **job nền thật** chuyển sang Hết hạn, lịch sử ghi "Hệ thống"; màn hình 390px; **0 lỗi console**. Chạy lại script S5 và S4: đạt |
| 2026-12-14 | **S7 (feature freeze):** D50–D52; backend: `AdminUserService` + `AdminUsersController` (xem, khoá/mở, hiệu lực ngay), `AdminBookingService` + `AdminBookingsController` (xem mọi đơn, huỷ kèm lý do), ma trận phân quyền `AuthorizationMatrixTests`; frontend: trang "Người dùng", "Đơn đặt lịch" và chi tiết đơn cho Admin, menu + route, đổi nhãn phía nhân viên "Khách đã huỷ" → "Đã huỷ" (vì Admin cũng huỷ được) | `dotnet build` 0 cảnh báo; `dotnet test` **194/194** (13 mới). Lần chạy đầu có 2 test lỗi do cách viết test (gửi sai kiểu nội dung → 415), đã sửa test, không phải sửa API; chạy lại riêng 13 test mới thêm 2 lần vẫn đạt; không phát hiện lỗ hổng phân quyền nào. `npm run build` OK. Chạy thật (API 5099 + Vite 5174, DB tạm đã xoá), script scratchpad `s7ui/`: Admin lọc/tìm đơn; huỷ đơn còn < 4h mà khách không tự huỷ được (bỏ trống lý do bị chặn), khách và nhân viên đều thấy "Quản trị viên" + lý do; đơn hoàn thành không có nút huỷ; khoá khách → token cũ bị 401 ngay, đăng nhập lại 403, đang mở trang thì bị đưa về đăng nhập; mở khoá → vào lại được; tài khoản Admin không có nút khoá; "Xem đơn" từ trang nhân viên lọc đúng; khách vào `/admin/bookings` bị chặn; **0 lỗi console**. Chạy lại script S6, S5, S4: đạt (S2, S3 không chạy lại). Chưa thử bằng tay trong VS |
| 2026-12-15 | **S8 việc 1 (dữ liệu demo):** D53; `DemoSeeder` (Infrastructure), `DemoSeedCommand` (Api), `Program.cs` nhận `--seed-demo [--reset]`; README có lệnh + bảng tài khoản demo | `dotnet test` **204/204** (10 mới: chạy ở 7 thời điểm trong ngày, chạy 2 lần không tạo thêm, `--reset` không đụng dữ liệu người khác, tài khoản demo dùng được API). Chạy lệnh thật trên DB tạm `HomeCleaning_DemoCheck` (đã xoá): 7 tài khoản, 7 dịch vụ, 20 đơn đủ 6 trạng thái, 7 đánh giá; thiếu mật khẩu / thiếu Admin / môi trường Production → báo lỗi, mã thoát 1. **Chưa chạy trên DB `HomeCleaning`** (chờ người dùng đặt mật khẩu), chưa xem dữ liệu này trên giao diện |
| 2026-12-15 | **S8 áp giao diện "SạchNhà", Bước 1:** D54; theme teal + nền xám nhạt, font Be Vietnam Pro đóng gói sẵn (`@fontsource/be-vietnam-pro`), `AppHeader`, `CustomerLayout`, `RoleLayout` mới, `AppSnackbar`, `brand.js`, `useLogout`; trạng thái "Đang tìm nhân viên" màu cam, "Đang làm" màu xanh dương; menu trái sáng đúng mục ở trang chi tiết. Không sửa API | `npm run build` OK. Chạy thật (API 5099 + Vite 5174, DB tạm có dữ liệu demo, đã xoá) bằng Edge headless: 27 trang × 1440px và 390px, 0 lỗi console, không tràn ngang; bấm thử menu điện thoại, đăng xuất, chặn sai vai trò, link trên thanh: đúng. Backend không đổi nên không chạy lại test. Nội dung từng trang chưa theo thiết kế (Bước 2–5) |
| 2026-12-15 | **S8 áp giao diện, Bước 2:** đổi tên website thành **HomeClean**; trang chủ mới (đặt nhanh dịch vụ + quận, lợi ích, 6 dịch vụ, 3 bước, chân trang), thẻ dịch vụ, danh sách, chi tiết, `AuthLayout`; 5 ảnh từ thiết kế nén sang webp (3,6 MB → 0,2 MB). Trang đặt lịch nhận `?districtId=` để chọn sẵn quận; khách đăng ký khi đang đặt dở được đưa về đúng trang đặt lịch (trước đây bị đưa về trang của tôi). Không sửa API | `npm run build` OK; DB tạm có dữ liệu demo (đã xoá), Edge headless: 27 trang × 2 cỡ màn hình 0 lỗi console, không tràn ngang; khách lạ chọn dịch vụ + quận → đăng nhập → đăng ký → trang đặt lịch có sẵn quận (1440px và 390px); quận sai bị bỏ qua; sai mật khẩu báo lỗi, đúng thì về `redirect`; nhân viên không thấy ô đặt nhanh |
| 2026-12-15 | **S8 áp giao diện, Bước 3 (trang của khách):** `BookingCard.vue`, `InfoRow.vue` (mới); "Đơn của tôi" và "Đơn gần đây" đổi từ bảng/danh sách sang thẻ, 10 đơn/trang; đặt lịch có nút − / + (0,5 giờ hoặc 5 m²), hai ô chọn cách thanh toán, nhắc địa chỉ/SĐT chỉ hiện với nhân viên đã nhận; chi tiết đơn không cắt địa chỉ dài, trên điện thoại nhân viên + thanh toán nằm trước lịch sử; bấm lại menu "Đơn của tôi" khi đang lọc thì về "Tất cả". Không sửa API | `npm run build` OK; DB tạm có dữ liệu demo, Edge headless 1440px và 390px: đặt đơn, huỷ, đánh giá, lọc, phân trang, đặt lại đơn hết hạn đều đúng; 27 trang × 2 cỡ màn hình 0 lỗi console, không tràn ngang. Backend không đổi nên không chạy lại test. Lỗi gặp khi làm: Vuetify đặt `grid-area: control` cho `v-radio` → dùng CSS grid thì các ô đè lên nhau, phải thêm `grid-area: auto` |
| 2026-12-15 | **Dữ liệu demo trên DB `HomeCleaning`** (người dùng yêu cầu): đặt user-secrets `Seed:*`, chạy `--seed-demo` | 1 Admin, 3 khách, 4 nhân viên, 7 dịch vụ, 20 đơn, 7 đánh giá; đăng nhập 3 vai trò qua cổng 5073 và 5173 đều 200 |
| 2026-12-15 | **S8 áp giao diện, Bước 4 (trang nhân viên):** tổng quan có 4 ô số liệu; "Việc của tôi" đổi từ bảng sang thẻ; "Việc mới", chi tiết việc, đánh giá, hồ sơ nhân viên làm lại phần nhìn; tách `StatusTabs.vue`, `BookingCard.vue` thêm `viewer="Worker"` (nhắc "Chưa thu tiền"). Không sửa API. **Sửa lỗi cũ:** lịch sử việc ghi "Bạn" cho cả bước của nhân viên khác đã bỏ nhận trước đó → nay ghi "Nhân viên" | `npm run build` OK; DB tạm có dữ liệu demo (đã xoá), Edge headless 1440px và 390px: nhận, bỏ nhận, bắt đầu, hoàn thành, thu tiền, nhân viên chờ duyệt, hai nhân viên nối tiếp cùng một việc: đúng; 27 trang × 2 cỡ màn hình 0 lỗi console, không tràn ngang. Backend không đổi nên không chạy lại test. Vite 8 chặn mở bản thứ hai khi cổng 5173 đang chạy → thêm `--bypass-lock` |
| 2026-12-15 | **S8 áp giao diện, Bước 5 (trang Admin):** tổng quan có 4 ô số liệu (dùng `total` của API danh sách, không phải AD-02) + 5 đơn mới; `DataTable` tự thành thẻ ở màn hình < 960px (áp cho mọi bảng), danh sách đơn trên điện thoại dùng `BookingCard` (`viewer="Admin"`); `StatusTabs`, `InfoRow` cho danh sách và chi tiết; tab ở "Đơn đặt lịch" lưu trên URL (`?status=`); số tiền không rớt chữ "đ". Không sửa API. **Phát hiện, chưa sửa (chờ người dùng):** D37 bắt thời lượng ≥ 15 phút cho cả dịch vụ theo m², dịch vụ demo "Vệ sinh sau xây dựng" là 4 phút/m² nên `PUT` trả 400 | `npm run build` OK; DB tạm có dữ liệu demo (đã xoá), Edge headless 1440px và 390px: lọc, tìm, huỷ đơn có/không lý do, khoá/mở tài khoản, duyệt, tạm ngưng, bật/tắt danh mục, sửa dịch vụ, ẩn/hiện đánh giá: đúng; 27 trang × 2 cỡ màn hình 0 lỗi console, không tràn ngang. Backend không đổi nên không chạy lại test |
| 2026-12-15 | **S8 áp giao diện, Bước 6 (rà màn hình nhỏ):** hộp thoại có form dài chỉ cuộn phần giữa, nút Lưu/Huỷ luôn thấy; bảng "Đơn đặt lịch" không còn ép cột "Dịch vụ" xuống từng chữ ở 1024–1280px; bảng Đánh giá không cuộn ngang trên điện thoại; rút gọn nhãn ô nhập bị cắt; nút tài khoản trên điện thoại thành nút vuông. Không sửa API | `npm run build` OK; DB tạm có dữ liệu demo (đã xoá), Edge headless giả lập: 27 trang × 360/390/768/1024/1440px (135 lượt) 0 lỗi console, không tràn ngang; hộp thoại và menu ở 360/768/1024/1280px đúng. Chưa thử trên điện thoại thật. Backend không đổi nên không chạy lại test |
| 2026-12-15 | **S8 sửa lỗi: dịch vụ theo m² (D55):** trước đây Admin không lưu, không bật/tắt được dịch vụ 4 phút/m² vì thời lượng tối thiểu 15 phút áp cho mọi loại. Nay `PerSqm` cho 1–1440 phút/m², `Fixed`/`PerHour` giữ 15–1440 (`SaveServiceRequest`, `AdminServicesView`); trang công khai ghi "Tuỳ theo diện tích" (`publicDurationText`). Không đổi database | 209/209 test đạt; `npm run build` OK; DB tạm có dữ liệu demo (đã xoá): lưu được cả 7 dịch vụ, sửa dịch vụ m² ở 1440 và 390px, nhập 0 bị báo lỗi, đổi sang "Theo giờ" thì đòi lại tối thiểu 15; không lỗi console |
| 2026-12-15 | **S8 chức năng mới: ví nhân viên + hoa hồng 5% (D56):** bảng `WalletTransactions`, `WalletRequests` (migration `AddWallet`); `Application/Wallet/*`, `WorkerWalletController`, `AdminWalletController`, `PATCH /admin/bookings/{id}/confirm-transfer`; trang "Ví của tôi" và "Ví và hoa hồng"; khách chuyển khoản cho HomeClean thay vì cho nhân viên; dữ liệu demo có ví. Đã áp migration vào database `HomeCleaning` (số dòng các bảng cũ không đổi) | 223/223 test đạt; `npm run build` OK; DB tạm (đã xoá): rút, nạp, duyệt, từ chối, xác nhận chuyển khoản, hoàn thành đơn tiền mặt, số dư khớp tính tay; 5 trang × 5 cỡ màn hình không tràn ngang, không lỗi console |
| 2026-12-16 | **S8 việc 3 (tài liệu):** viết lại `README.md` (tên HomeClean, cài đặt theo thứ tự, cấu hình, lỗi hay gặp); cập nhật file thiết kế v3 (VI-01…03, VI-1…VI-9, F9–F10, bảng API đúng địa chỉ thật, kịch bản demo 12 bước). Sửa lỗi README cũ: tạo database trước khi đặt `Jwt:Key` sẽ báo lỗi. Không sửa code | Chạy `database update` trên DB tạm (đã xoá): thiếu `Jwt:Key` → lỗi, có → 5 danh mục + 12 khu vực; so bảng API với swagger của backend đang chạy: không thiếu, không thừa |
| 2026-12-16 | **S8 chức năng mới: giới hạn nợ ví, bản đồ, gợi ý gần nhất (D57):** migration `AddLocations` (4 cột toạ độ, có thể trống); `GeoRules`, `NearbyWorkerService`; `GET /bookings/nearby-workers`, `GET /admin/bookings/{id}/nearest-workers`, `GET /jobs?sort=`; thư viện `leaflet` 1.9.4; `components/map/MapBox.vue`, `LocationPicker.vue`, `utils/geo.js`; dữ liệu demo có toạ độ. Đã áp migration vào database `HomeCleaning` (số dòng các bảng không đổi) | 235/235 test đạt; `vite build` OK; DB tạm (đã xoá), Edge headless: ghim và đặt đơn, xếp gần/sớm, bản đồ việc, hồ sơ, gợi ý của Admin, chặn nợ, mất ảnh nền; 6 trang × 360/390/768px không tràn ngang, 0 lỗi console. **Chưa thử:** nút "Dùng vị trí hiện tại", điện thoại thật |
