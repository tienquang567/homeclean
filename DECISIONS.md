# DECISIONS.md — Website đặt dịch vụ dọn dẹp tại nhà

> Đính kèm file này (và **bảng trạng thái mục 4 trong `Thiet_ke_v3_mo_hinh_dieu_phoi.md`**) ở **đầu mỗi phiên làm việc với AI**.
> Khi có quyết định mới hoặc thay đổi: sửa file này **trước**, rồi mới sửa code.

## 1. Bối cảnh đã chốt

- Đồ án làm **1 người**, hạn **2 tháng (8 tuần)**. Thành phố: **Hà Nội**.
- **Mô hình v3 (từ 2026-12-13): điều phối kiểu Grab/bTaskee**, đúng 3 vai trò: **Customer (Khách hàng) / Worker (Nhân viên) / Admin**. Admin định nghĩa dịch vụ + đơn giá; khách đặt đơn; nhân viên trong khu vực **tự nhận việc**, ai nhận trước được trước. Thiết kế: `Thiet_ke_v3_mo_hinh_dieu_phoi.md` (ghi đè phần tương ứng của v2).
- *(v1/v2 từng là Marketplace Customer / Provider / Admin và cấm vai trò Employee. Người dùng chủ động đổi; cần tự xác nhận với giáo viên hướng dẫn.)*
- **Cấm:** Provider là công ty có nhiều nhân viên, **Admin/công ty phân công** nhân viên (nhân viên tự nhận), 4 vai trò trở lên, Microservices/RabbitMQ/API Gateway/Docker, cổng thanh toán online, thông báo realtime/WebSocket, chat, bản đồ/định vị, tự động điều phối theo vị trí, giá theo giờ cao điểm.
- Stack: Vue 3 + Vite + Vuetify 3 + Vue Router + Pinia + Axios; ASP.NET Core Web API + EF Core + SQL Server + JWT; Swagger.
- Kiến trúc: Layered Monolith (Api / Application / Core / Infrastructure). **Không viết Repository riêng**; Service dùng thẳng `DbContext`.
- **Phiên bản công nghệ (chốt 2026-12-13):**
  - Backend: **.NET SDK 9.0.306, `net9.0`** (ghim bằng `backend/global.json`; máy còn SDK 10 nhưng chỉ là bản RC nên không dùng). EF Core: dùng **9.x** cho khớp (Giai đoạn 2). `dotnet-ef` tool trên máy là 10.0.9 (chạy được với EF Core 9). Swagger: `Swashbuckle.AspNetCore` **9.0.6** (bản 11.0.1 là gói rỗng trên net9, không dùng).
  - Cơ sở dữ liệu: SQL Server 2022 Express 16.0.1000.6, instance `.\SQLEXPRESS`, đăng nhập Windows (`Trusted_Connection`).
  - Frontend: Node v24.15.0 · npm 11.12.1 · Vite 8.4 · Vue 3.5 · **Vuetify 3.13.8** (đã ghim `vuetify@3`, vì mới nhất là 4.x, không theo đặc tả) · Vue Router 5.7 · Pinia 4.1 · Axios 1.22 · `@mdi/font` · `vite-plugin-vuetify`.
  - Cổng dev: Backend `http://localhost:5073` · Frontend `http://localhost:5173` (Vite proxy `/api` và `/uploads` sang backend).
  - Vue Router 5 và Pinia 4 là bản mới; khi nhờ AI sinh code, nhắc AI dùng API tương thích Vue Router 4 / Pinia (Composition API, `defineStore`).

## 2. Quyết định thiết kế (không tự ý đổi)

| ID | Quyết định |
|----|-----------|
| D01 | Service có `PricingType` ∈ {Fixed, PerHour, PerSqm}. Booking có `Quantity`. `TotalPrice = UnitPrice × Quantity` do **server** tính và chốt (snapshot) |
| D02 | `Services.DurationMinutes`: Fixed = tổng; PerHour/PerSqm = phút mỗi đơn vị. `ScheduledEnd = ScheduledStart + thời lượng` |
| D03 | *(v3: `Provider` → `Worker`)* `register` chỉ nhận `accountType ∈ {Customer, Provider}`. Admin chỉ tạo bằng seed. Bỏ qua mọi `role/roleId` trong body |
| D04 | *(v3: Worker/WorkerProfile)* Đăng ký Provider tạo `User + ProviderProfile(Pending)` trong 1 transaction. Provider bị Rejected sửa và gửi lại → Pending |
| D05 | ~~Thay bằng D29~~ `ProviderProfiles.UserId` là khoá chính (1–1 với Users). `Services.ProviderId`, `Bookings.ProviderId` là FK tới `ProviderProfiles.UserId` |
| D06 | `Reviews` chỉ có `BookingId` (duy nhất), `Rating`, `Comment`, `IsVisible` và mốc thời gian |
| D07 | ~~Thay bằng D30~~ Bảng `Districts` + `ServiceAreas(ServiceId, DistrictId)`. Booking có `DistrictId` thuộc khu vực phục vụ của dịch vụ |
| D08 | ~~Thay bằng D31~~ Máy trạng thái đơn theo bảng 5.1 (có `Expired`, `CancelledBy`, `CancelReason`, `RejectReason`) |
| D09 | ~~Thay bằng D32~~ Chống trùng lịch khi tạo đơn và khi Confirm: đơn `Confirmed`/`InProgress` chiếm lịch, đệm 30 phút. `Pending` không chiếm lịch |
| D10 | **Không có bảng `Payments`.** Booking có `PaymentMethod (Cash/BankTransfer)`, `PaymentStatus (Unpaid/Paid)`, `PaidAt`. *(v3: Nhân viên)* Provider đánh dấu đã thu tiền; Admin chỉ xem |
| D11 | ~~Bỏ ở v3 (Admin tự quản lý dịch vụ, không có duyệt dịch vụ)~~ Sửa `Name`, `Description`, `CategoryId`, `ServiceAreas`, ảnh → về `Pending` và ẩn. Sửa giá, thời lượng, `IsVisible` → không cần duyệt lại |
| D12 | ~~Thay bằng D33~~ (Thu gọn) Provider `Suspended`: ẩn dịch vụ và chặn đặt đơn mới. Đơn `Pending` tự hết hạn/Provider từ chối; đơn `Confirmed` giữ nguyên |
| D13 | Mỗi request xác thực kiểm tra `IsActive` (cache 60 giây; trạng thái duyệt nhân viên kiểm tra trong service khi gọi API việc). JWT sống 60 phút |
| D14 | *(v3)* Danh sách việc mới: nhân viên chỉ thấy dịch vụ, khu vực, giờ, số lượng, tổng tiền, ghi chú; **không** thấy địa chỉ chi tiết, tên, SĐT người liên hệ cho đến khi chính mình đã nhận |
| D15 | *(v3: chỉ Admin tải **1 ảnh**/dịch vụ, cột `Services.ImageUrl`; bỏ bảng `ServiceImages`)* Upload ảnh: tối đa 5 ảnh/dịch vụ, ≤ 2 MB, jpg/png/webp, kiểm tra nội dung file, đổi tên GUID, lưu `wwwroot/uploads/` |
| D16 | `Users.Role` là enum, không có bảng `Roles` |
| D17 | Không Repository riêng (xem mục 1). Service dùng `IAppDbContext` (định nghĩa ở Application, `AppDbContext` hiện thực ở Infrastructure) để Application không phụ thuộc Infrastructure |
| D18 | *(v3: chuyển sang `WorkerProfiles.AvgRating/ReviewCount`)* `Services.AvgRating`, `ReviewCount` cập nhật trong cùng transaction khi tạo/ẩn/hiện đánh giá |
| D19 | `ExpiresAt = min(CreatedAt + 24h, ScheduledStart − 1h)`. Job nền (HostedService, 5 phút) chuyển `Pending` quá hạn → `Expired` |
| D20 | **Phạm vi 8 tuần:** theo mục 12 của file thiết kế v2. Không thông báo (NT-01), không avatar, thống kê chỉ làm nếu dư thời gian |
| D21 | Frontend dùng **một** component bảng dữ liệu + **một** dialog form chung cho màn hình Provider/Admin |
| D22 | **Xác thực (S1):** JWT Bearer, claim ngắn `sub` (userId) và `role`, không lưu token ở server. `MapInboundClaims=false`. Mỗi request kiểm tra `IsActive` qua cache 60 giây (D13). Đổi mật khẩu **không** thu hồi token cũ (hết hạn sau 60 phút) |
| D23 | **Lỗi chuẩn (S1):** ProblemDetails + trường `code`. Thêm mã ngoài danh sách v2: `AUTH_REQUIRED` (401), `AUTH_FORBIDDEN` (403 sai vai trò), `AUTH_ACCOUNT_DISABLED` (403, chỉ báo khi mật khẩu đúng nhưng tài khoản bị khoá), `AUTH_WRONG_PASSWORD` (400, đổi mật khẩu sai mật khẩu hiện tại — không dùng 401 để frontend không tự đăng xuất), `RATE_LIMITED` (429), `INTERNAL_ERROR` (500) |
| D24 | **Đăng ký (S1):** `accountType` là enum chỉ nhận `Customer`/`Worker` (v3); giá trị khác (kể cả `Admin`) → 400 `VALIDATION_FAILED`; trường lạ như `role` bị bỏ qua. Mật khẩu 8–100 ký tự, có chữ và số. SĐT Việt Nam `0xxxxxxxxx` hoặc `+84xxxxxxxxx` (9–10 số sau tiền tố). `POST /auth/register` trả 201 + thông tin user (không cấp token; frontend tự gọi login sau đó) |
| D25 | **Khoá tài khoản (AU-04):** v2.1 chỉ dùng RateLimiter (mặc định 10 request/phút/IP, cấu hình `RateLimit:AuthPerMinute`), áp cho `register`, `login`, `change-password`; **không** áp cho `GET /auth/me` (frontend gọi mỗi lần tải trang). Cột `FailedLoginCount`/`LockoutEnd` đã có nhưng **chưa dùng**; AU-5 = N/A |
| D26 | **Kiểm thử tự động:** project `backend/HomeCleaning.Tests` (xUnit, integration qua `WebApplicationFactory`) chạy trên DB SQL Server riêng `HomeCleaning_Test_<8 ký tự ngẫu nhiên>` (mỗi lần chạy một DB, tự tạo bằng migration và tự xoá khi xong). Môi trường chạy test là `Testing` (không seed Admin, không Swagger) |
| D27 | **Frontend S1:** 2 layout thay vì 4: `PublicLayout` (trang công khai) + **một** `RoleLayout` dùng chung cho Customer/Provider/Admin, menu lấy theo vai trò từ `utils/roles.js` (giảm code, cùng tinh thần D21). Token + user lưu `localStorage` (F1). Router guard dùng `meta.requiresAuth / roles / guestOnly`; sai vai trò → về trang của vai trò mình. API trả 401 cho request có token → tự đăng xuất, về `/login?expired=1`. Mọi thông báo lỗi lấy từ một chỗ `utils/apiError.js` theo `code` |
| D28 | **Mô hình v3 (kiểu Grab):** vai trò `Provider` đổi thành **`Worker`** (hiển thị "Nhân viên"). Không có duyệt dịch vụ; Admin tạo dịch vụ + đơn giá. Nhân viên tự nhận việc |
| D29 | Bảng **`WorkerProfiles`** (PK = `UserId`, 1–1 với Users): hồ sơ, `ApprovalStatus` (Pending/Approved/Rejected/Suspended), `CompletedCount`, `CancelledByWorkerCount`, `AvgRating`, `ReviewCount`. `Bookings.WorkerId` (nullable) FK tới `WorkerProfiles.UserId` |
| D30 | Bảng **`WorkerAreas(WorkerId, DistrictId)`**: khu vực nhân viên nhận việc. Dịch vụ áp dụng cho mọi khu vực trong `Districts`; xoá `ServiceAreas`, `ServiceImages`. `Services` bỏ `ProviderId`, duyệt, điểm; `IsVisible` → `IsActive`; thêm `ImageUrl` |
| D31 | Máy trạng thái đơn v3 (mục 4 file v3): `Pending → Confirmed` (nhân viên nhận) `→ InProgress → Completed`; `Pending → Cancelled/Expired`; `Confirmed → Pending` (bỏ nhận ≥ 4h); `Confirmed → Cancelled` (khách ≥ 4h, Admin). **Bỏ `Rejected`**. `CancelledBy` ∈ {Customer, Worker, Admin, System} |
| D32 | **Nhận việc chống trùng:** cập nhật có điều kiện `WHERE Status='Pending' AND WorkerId IS NULL` (kết hợp RowVersion); người thua → 409 `BOOKING_ALREADY_TAKEN`. Chống trùng lịch chỉ xét lịch của **chính nhân viên** khi nhận việc (đơn `Confirmed`/`InProgress`, đệm 30 phút). Khách tạo đơn không bị kiểm tra trùng lịch |
| D33 | Nhân viên chưa `Approved` (Pending/Rejected/Suspended) gọi API việc → 403 `WORKER_NOT_APPROVED`. Suspended: không thấy và không nhận việc mới; việc đã nhận giữ nguyên (Admin có thể huỷ). Bỏ nhận (≥ 4h) trả đơn về `Pending`, tính lại `ExpiresAt` |
| D34 | Danh sách việc mới **không realtime**: frontend tự gọi lại mỗi 20 giây (`JobBoardRefreshSeconds = 20`) |
| D35 | **Duyệt nhân viên (S2):** `Pending → Approved \| Rejected`; `Rejected → Pending` (nhân viên sửa hồ sơ là tự gửi lại); `Approved → Suspended`; `Suspended → Approved`. Chuyển sai → 409 `WORKER_INVALID_TRANSITION`. Từ chối / tạm ngưng **bắt buộc lý do** (lưu `AdminNote`, nhân viên xem được). Chỉ duyệt được hồ sơ **đã hoàn thiện** (có giới thiệu + ≥ 1 khu vực), nếu không → 409 `WORKER_PROFILE_INCOMPLETE`. Nhân viên đã `Approved` sửa hồ sơ/khu vực **không** cần duyệt lại |
| D36 | **Danh sách có phân trang** dùng chung `PagedResult<T>` `{ items, total, page, pageSize }`, `page` mặc định 1, `pageSize` mặc định 20, tối đa 50. API Admin nằm dưới `/api/v1/admin/...` với `[Authorize(Roles = Admin)]` ở cấp controller |
| D37 | **Danh mục + dịch vụ (S3):** **không xoá** danh mục/dịch vụ (đơn cũ tham chiếu), chỉ bật/tắt `IsActive` trong `PUT`. Tên danh mục duy nhất → trùng 409 `CATEGORY_NAME_EXISTS`. Dịch vụ: giá là số nguyên VND, 1 000 – 100 000 000; `DurationMinutes` 15–1440 (Fixed: tổng thời gian; PerHour/PerSqm: phút cho mỗi đơn vị, D02). `Fixed` → **không** gửi Min/Max (số lượng luôn 1); `PerHour`/`PerSqm` → **bắt buộc** Min, Max (> 0, ≤ 1000, Max ≥ Min). Sai → 400 `VALIDATION_FAILED` theo trường. Sửa giá chỉ áp dụng cho đơn mới (đơn đã đặt giữ giá snapshot, D01) |
| D38 | **Công khai (S3):** `GET /services` chỉ trả dịch vụ `IsActive` **và** danh mục `IsActive`; lọc `q` (tên chứa), `categoryId`; phân trang D36; sắp theo danh mục rồi tên. `GET /services/{id}` của dịch vụ/danh mục đang tắt → 404. Admin dùng `/admin/services` để thấy tất cả |
| D39 | **Ảnh dịch vụ (S3, thay D15):** `POST /admin/services/{id}/image` (multipart, trường `file`), 1 ảnh/dịch vụ, ≤ 2 MB, jpg/png/webp nhận diện bằng **byte đầu file** (không tin phần mở rộng/Content-Type) → sai 400 `FILE_INVALID`. Lưu tên GUID tại thư mục `Uploads:RootPath` (mặc định `HomeCleaning.Api/wwwroot/uploads`, **không commit**), phục vụ qua `/uploads/...`. Tải ảnh mới thì xoá file cũ; `DELETE /admin/services/{id}/image` gỡ ảnh. Ảnh danh mục: không làm |
| D40 | **Đặt đơn (S4, BK-01):** khách **không chọn nhân viên** (D28); mọi `workerId`/giá/`customerId` trong body bị bỏ qua. `scheduledStart` gửi kèm múi giờ (frontend luôn gửi `+07:00`), server đổi sang UTC. Giờ bắt đầu phải rơi vào mốc **30 phút** (:00/:30); ≥ now + 3h; ≤ now + 30 ngày; giờ VN bắt đầu ≥ 06:00 và kết thúc ≤ 21:00 cùng ngày → sai 400 `BOOKING_TIME_INVALID` (câu báo cụ thể). Số lượng: `Fixed` = 1 (bỏ trống coi là 1); `PerHour` bội số 0,5; `PerSqm` số nguyên; trong [Min, Max] → sai 400 `BOOKING_QUANTITY_INVALID`. Thời lượng = `DurationMinutes × Quantity` (làm tròn lên phút). Dịch vụ không tồn tại → 404; dịch vụ/danh mục đang tắt → 409 `SERVICE_NOT_AVAILABLE`; khu vực không tồn tại → 400 `VALIDATION_FAILED`; đã có 5 đơn `Pending` → 409 `BOOKING_LIMIT_REACHED`. `BookingCode` = `HC` + `yyMMdd` (giờ VN) + `-` + 4 ký tự ngẫu nhiên (bỏ ký tự dễ nhầm 0/O/1/I), trùng thì sinh lại. `POST /bookings/quote` dùng **cùng** hàm kiểm tra (trừ thông tin liên hệ), không lưu; chỉ khách đã đăng nhập gọi được |
| D41 | **Khách xem đơn (S4, BK-02):** chỉ thấy đơn của mình; đơn người khác → 404. Danh sách lọc `status`, phân trang D36, mới nhất trước. Chi tiết kèm lịch sử trạng thái (cũng có `GET /bookings/{id}/history`) và cờ `canCancel` do server tính. Tên + SĐT nhân viên chỉ trả khi đơn đã có người nhận (`Confirmed`/`InProgress`/`Completed`); `BankInfo` của nhân viên chỉ trả thêm khi khách chọn `BankTransfer` |
| D42 | **Khách huỷ (S4, BK-03):** `PATCH /bookings/{id}/cancel` với `reason` không bắt buộc (≤ 500). `Pending` → huỷ được khi chưa tới giờ hẹn; `Confirmed` → chỉ khi còn ≥ 4h (`CancelCutoffHours`), nếu không 409 `BOOKING_CANCEL_TOO_LATE`; trạng thái khác → 409 `BOOKING_INVALID_TRANSITION`. Mọi đổi trạng thái đi qua **một** lớp `BookingStateMachine` (bảng chuyển hợp lệ + ghi `BookingStatusHistories`), lưu bằng RowVersion; bị thao tác khác chen ngang → 409 `BOOKING_INVALID_TRANSITION` (tải lại). Tham số đặt đơn đọc từ cấu hình `Booking:*` (mục 3) |

## 3. Cấu hình (appsettings, không hard-code)

`JobBoardRefreshSeconds=20` (frontend) · `StartEarlyMinutes=30` · `MinLeadTimeHours=3` · `MaxAdvanceDays=30` · `WorkHourStart=06:00` · `WorkHourEnd=21:00` (giờ địa phương UTC+7) · `TravelBufferMinutes=30` · `CancelCutoffHours=4` · `PendingResponseHours=24` · `ReviewWindowDays=14` · `MaxImagesPerService=5` · `MaxImageMB=2` · `JwtMinutes=60` · `MaxPendingBookingsPerCustomer=5` · `SlotMinutes=30` · `TimeZoneOffsetHours=7` (Việt Nam, không có giờ mùa hè). Các giá trị đặt đơn nằm trong `appsettings.json` mục `Booking`

Bí mật (chuỗi kết nối, khoá JWT, mật khẩu Admin seed) để trong `dotnet user-secrets` hoặc biến môi trường, **không commit**.

## 4. Dữ liệu seed

**Admin:** email và mật khẩu lấy từ cấu hình/secret (không ghi trong repo).

**Danh mục (≥ 5):** Dọn dẹp nhà theo giờ · Tổng vệ sinh nhà cửa · Vệ sinh máy lạnh/điều hoà · Giặt sofa – nệm – thảm · Vệ sinh sau xây dựng.

**Khu vực Hà Nội (bảng `Districts`, 12 khu nội thành):** Ba Đình · Hoàn Kiếm · Hai Bà Trưng · Đống Đa · Tây Hồ · Cầu Giấy · Thanh Xuân · Hoàng Mai · Long Biên · Nam Từ Liêm · Bắc Từ Liêm · Hà Đông.
*Ghi chú:* theo tôi nhớ, từ 2025 cấp quận/huyện không còn là đơn vị hành chính chính thức, nhưng người dùng vẫn quen gọi theo tên này. Trên giao diện nên dùng nhãn **"Khu vực"**. Tên bảng/cột trong code vẫn là `Districts`/`DistrictId`. Nên kiểm tra lại nếu cần dùng đúng tên hành chính trong báo cáo.

## 5. Quy tắc làm việc với AI (tóm tắt, phần đầy đủ ở mục 9 tài liệu v1)

1. Mỗi lần chỉ làm **một chức năng nhỏ** theo ID (ví dụ `BK-01`), nói rõ file nào sẽ tạo/sửa.
2. Không đổi công nghệ, tên bảng/cột/API, quy tắc nghiệp vụ nếu chưa cập nhật file này.
3. Thấy thiếu hoặc mâu thuẫn → dừng và hỏi, không tự quyết.
4. Mọi hành động thay đổi trạng thái đơn phải đi qua một service duy nhất, theo bảng 5.1, ghi history, trong 1 transaction.
5. Không tin dữ liệu từ client cho: `CustomerId`, `WorkerId`, giá, tổng tiền, vai trò.
6. Sau mỗi chức năng: liệt kê các AC (mã trong mục 9.1) cần chạy, và **chỉ tuyên bố đã chạy khi thật sự chạy**.
7. Commit sau mỗi chức năng ổn định.

## 6. Nhật ký thay đổi

| Ngày | Thay đổi | Lý do |
|------|----------|-------|
| 2026-12-13 | Khởi tạo từ thiết kế v2.1: 1 người, 8 tuần, Hà Nội, bỏ Payments | Người dùng xác nhận |
| 2026-12-13 | Giai đoạn 2: tạo DB `HomeCleaning` (SQLEXPRESS), migration `InitialCreate` (10 bảng nghiệp vụ). Enum lưu dạng chuỗi trong DB. Seed trong migration: 5 danh mục + 12 khu vực. Seed Admin bằng `DbSeeder` (chỉ khi cấu hình `Seed:AdminEmail`/`Seed:AdminPassword`). Mật khẩu băm bằng `PasswordHasher` của ASP.NET Identity (`IPasswordService`). Không có bảng Notifications/AuditLogs (đã loại khỏi phạm vi) | Hoàn thành Giai đoạn 2 |
| 2026-12-13 | **S1 backend:** thêm D22–D26. Thêm gói `Microsoft.AspNetCore.Authentication.JwtBearer` 9.0.23 (Api), `Microsoft.IdentityModel.JsonWebTokens` 8.25.0 (Infrastructure), `Microsoft.AspNetCore.Mvc.Testing` 9.0.23 + xUnit 2.9.2 (Tests). Khoá JWT dev đặt bằng user-secrets `Jwt:Key` | Làm AU-01, 02, 03, 05 |
| 2026-12-13 | **Chuyển sang mô hình v3 (kiểu Grab):** thêm D28–D34, đánh dấu D03–D05, D07–D12, D14, D15, D18 bị thay/sửa. Tạo `Thiet_ke_v3_mo_hinh_dieu_phoi.md` | Người dùng chọn "theo kiểu Grab"; DB chưa có user thật nên đổi lúc này rẻ nhất |
| 2026-12-13 | `dotnet-ef` ghim phiên bản 9.0.23 bằng tool manifest `backend/.config/dotnet-tools.json` (chạy `dotnet tool restore`) | Khớp EF Core 9, tái lập được trên máy khác |
| 2026-12-14 | **S2:** thêm D35 (máy trạng thái duyệt nhân viên, lý do bắt buộc khi từ chối/tạm ngưng, chỉ duyệt khi hồ sơ đủ) và D36 (phân trang `PagedResult`, API Admin dưới `/api/v1/admin/...`). Giao diện dùng locale tiếng Việt của Vuetify (`vuetify/locale` → `vi`) | Làm WK-01, WK-02 |
| 2026-12-14 | **S3:** thêm D37 (quản lý danh mục/dịch vụ, quy tắc giá & số lượng), D38 (danh sách công khai), D39 (1 ảnh/dịch vụ, thay D15). Mã lỗi mới `CATEGORY_NAME_EXISTS` | Làm CT-01, SV-01, SV-05, SV-06 |
| 2026-12-14 | **S4:** thêm D40 (đặt đơn: giờ +07:00 mốc 30 phút, quy tắc số lượng, mã đơn, quote), D41 (khách xem đơn, khi nào lộ thông tin nhân viên), D42 (khách huỷ + `BookingStateMachine` dùng chung). Thêm `SlotMinutes`, `TimeZoneOffsetHours` vào cấu hình | Làm BK-01, BK-02, BK-03 |
