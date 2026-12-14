# THIẾT KẾ LẠI: CHỨC NĂNG, LUỒNG NGHIỆP VỤ VÀ TIÊU CHÍ ĐÁNH GIÁ

## Website đặt dịch vụ dọn dẹp tại nhà (Marketplace) — Phiên bản 2.1

> ⚠️ **Đã thay bằng v3 (2026-12-13):** chuyển sang mô hình điều phối kiểu Grab — Khách hàng / **Nhân viên** / Admin. Đọc `Thiet_ke_v3_mo_hinh_dieu_phoi.md` trước; file v3 ghi đè các mục 1, 3, 4, 5, 6, endpoint mục 7, 8, AC liên quan ở 9.1, 10, 12 của file này. Phần còn lại vẫn dùng.

**Đã chốt (v2.1):** làm **1 người**, hạn **2 tháng (8 tuần)**, thành phố **Hà Nội**, bỏ bảng `Payments`. Phạm vi cuối cùng và kế hoạch tuần nằm ở **mục 12**; nếu mục 12 mâu thuẫn với mục 4 thì **mục 12 thắng**.

**Mục đích:** Thay thế/bổ sung phần nghiệp vụ của tài liệu v1. Lấp các khoảng trống đã phát hiện (giá, trạng thái đơn, trùng lịch, bảo mật, upload, thanh toán…) và đưa ra **tiêu chí nghiệm thu đo được**.

**Giữ nguyên từ v1 (không đổi):** đúng 3 vai trò Customer / Provider / Admin; mô hình Marketplace; không có Employee, không phân công nhân viên; stack Vue 3 + ASP.NET Core + SQL Server; Layered Monolith; không Docker/RabbitMQ/Microservices; không cổng thanh toán online.

---

## 1. Ý tưởng cốt lõi

**Vấn đề:** Người cần dọn dẹp khó tìm người đáng tin, khó so sánh giá, khó hẹn lịch. Người làm dịch vụ tự do thiếu kênh tiếp cận khách và công cụ quản lý đơn.

**Giải pháp:** Nền tảng cho khách **chọn đúng nhà cung cấp** theo khu vực, giá, đánh giá; **đặt lịch có kiểm tra trùng giờ**; nhà cung cấp tự nhận và xử lý đơn; Admin kiểm duyệt hai lớp (hồ sơ + dịch vụ).

**4 điểm tạo giá trị (và là điểm nhấn khi demo):**

| # | Điểm nhấn | Chức năng hiện thực |
|---|-----------|---------------------|
| 1 | So sánh nhiều Provider cho cùng loại dịch vụ | Lọc theo quận, giá, đánh giá; trang hồ sơ công khai Provider |
| 2 | Đặt lịch tin cậy | Giá tính tự động, kiểm tra trùng lịch, hạn phản hồi, tự hết hạn đơn |
| 3 | Minh bạch | Giá/tên dịch vụ chốt tại lúc đặt (snapshot), lịch sử trạng thái, đánh giá thật từ đơn hoàn thành |
| 4 | An toàn | Kiểm duyệt Provider + dịch vụ, khoá tài khoản có hiệu lực ngay, che thông tin cá nhân khi đơn chưa được xác nhận |

**Chỉ số thành công của đồ án (đo khi nghiệm thu):**
- Hoàn thành trọn luồng "Customer đặt → Provider xử lý → Customer đánh giá" mà không lỗi 500.
- Mọi bài kiểm tra phân quyền (mục 9.3) đạt 100%.
- Customer đặt lịch xong trong ≤ 4 bước màn hình, ≤ 2 phút (người dùng thử lần đầu).

---

## 2. Nhật ký quyết định thiết kế (đã chốt — AI không tự đổi)

| ID | Vấn đề ở v1 | Quyết định v2 | Lý do |
|----|-------------|---------------|-------|
| D01 | `PriceUnit` là chuỗi tự do; đơn không có số lượng nên không tính được tổng tiền | Service có `PricingType` enum: `Fixed` (trọn gói), `PerHour`, `PerSqm`. Booking có `Quantity`; `TotalPrice = UnitPrice × Quantity` do **server** tính và chốt | Tính được tiền, có cơ sở cho thanh toán/thống kê |
| D02 | Không biết thời lượng → không kiểm tra trùng lịch | Service có `DurationMinutes` (Fixed: tổng; PerHour/PerSqm: phút trên mỗi đơn vị). `ScheduledEnd = ScheduledStart + thời lượng` | Cần để chống trùng lịch |
| D03 | Chọn vai trò khi đăng ký chưa rõ → lỗ hổng tự tạo Admin | `register` nhận `accountType ∈ {Customer, Provider}`; **không bao giờ** nhận Admin. Admin tạo bằng seed từ cấu hình | Bảo mật |
| D04 | Provider chưa có hồ sơ không có trạng thái | Đăng ký Provider tạo luôn `User + ProviderProfile(Pending)` trong 1 transaction. Hồ sơ bị Rejected được sửa và gửi lại (→ Pending) | Không có trạng thái "lơ lửng" |
| D05 | `ProviderId` trỏ `Users.Id`, DB không đảm bảo là Provider | `ProviderProfiles.UserId` làm khoá chính (quan hệ 1–1 với Users). `Services.ProviderId` và `Bookings.ProviderId` là FK tới `ProviderProfiles.UserId` | DB tự bảo vệ ràng buộc |
| D06 | Dữ liệu lặp trong Reviews | Reviews chỉ giữ `BookingId` (duy nhất), `Rating`, `Comment`, `IsVisible`. Customer/Provider/Service suy ra qua Booking | Tránh lệch dữ liệu |
| D07 | `WorkingArea` là chuỗi tự do → không lọc được | Bảng `Districts` (seed 1 thành phố). `ServiceAreas(ServiceId, DistrictId)`. Booking có `DistrictId` và phải nằm trong khu vực phục vụ của dịch vụ | Tìm kiếm/khớp khu vực đáng tin cậy |
| D08 | Không có máy trạng thái đơn | Mục 5 định nghĩa đầy đủ, thêm trạng thái `Expired`, lưu `CancelledBy` và lý do | Chống lỗi logic |
| D09 | Trùng lịch Provider | Chặn khi tạo đơn và kiểm tra lại khi Confirm. Đơn `Confirmed`/`InProgress` chiếm lịch, cộng đệm di chuyển 30 phút | Đơn giản, không cần bảng lịch riêng |
| D10 | Thanh toán chưa rõ ai xác nhận | **Bỏ bảng `Payments` khỏi MVP.** Booking có `PaymentMethod (Cash/BankTransfer)`, `PaymentStatus (Unpaid/Paid)`, `PaidAt`. **Provider** đánh dấu đã nhận tiền; Admin chỉ xem | Provider là bên nhận tiền; giảm 1 bảng và 2 API |
| D11 | Sửa dịch vụ "có thể" duyệt lại | Sửa `Name`, `Description`, `CategoryId`, `ServiceAreas`, ảnh → về `Pending` và ẩn khỏi danh sách công khai. Sửa giá, thời lượng, `IsVisible` → **không** cần duyệt lại. Đơn đã đặt không bị ảnh hưởng (snapshot) | Rõ ràng, nhất quán |
| D12 | Provider bị khoá thì sao | `Suspended`: dịch vụ ẩn ngay; đơn `Pending` bị hệ thống huỷ; đơn `Confirmed` giữ nguyên để Admin xử lý | Không bỏ rơi khách |
| D13 | Token vẫn dùng được sau khi bị khoá | Mỗi request xác thực kiểm tra `IsActive` (và trạng thái Provider) bằng cache 60 giây. JWT sống 60 phút | Khoá có hiệu lực nhanh, chi phí thấp |
| D14 | Lộ thông tin cá nhân | Khi đơn `Pending`, Provider chỉ thấy quận + SĐT che (09xx xxx 123). Sau `Confirmed` mới thấy đầy đủ | Quyền riêng tư |
| D15 | Upload ảnh có bảng nhưng không có API | `POST` upload: tối đa 5 ảnh/dịch vụ, ≤ 2 MB, jpg/png/webp, kiểm tra nội dung file (không chỉ phần mở rộng), đổi tên GUID, lưu `wwwroot/uploads/` | Đầy đủ và an toàn |
| D16 | Bảng `Roles` thừa cho 3 vai trò cố định | Dùng cột `Role` kiểu enum trong `Users`. (Nếu muốn giữ `Roles` như v1 cũng được, nhưng phải ghi rõ trong DECISIONS.md) | Giảm join và code |
| D17 | Bỏ Repository tự viết | Service dùng thẳng `DbContext` (EF Core đã là Unit of Work). Vẫn giữ 4 lớp Api/Application/Core/Infrastructure | Ít boilerplate cho người mới |
| D18 | Đánh giá điểm trung bình | `Services.AvgRating`, `Services.ReviewCount` được cập nhật trong cùng transaction khi tạo hoặc ẩn/hiện đánh giá | Danh sách nhanh, đơn giản |
| D19 | Đơn không ai phản hồi | `ExpiresAt = min(CreatedAt + 24h, ScheduledStart − 1h)`. Job nền (HostedService, 5 phút/lần) chuyển `Pending` quá hạn → `Expired` | Khách không chờ vô hạn |

---

## 3. Vai trò và ma trận quyền

| Chức năng | Khách (chưa đăng nhập) | Customer | Provider | Admin |
|-----------|:--:|:--:|:--:|:--:|
| Xem danh mục, tìm/lọc dịch vụ, xem chi tiết, hồ sơ công khai Provider, đánh giá | ✔ | ✔ | ✔ | ✔ |
| Đăng ký / đăng nhập / đổi mật khẩu / sửa hồ sơ cá nhân | ✔ (đăng ký, đăng nhập) | ✔ | ✔ | ✔ |
| Đặt dịch vụ, xem/huỷ đơn của mình | ✘ | ✔ | ✘ | ✘ |
| Đánh giá đơn đã hoàn thành của mình | ✘ | ✔ | ✘ | ✘ |
| Tạo/sửa hồ sơ Provider, xem trạng thái duyệt | ✘ | ✘ | ✔ (của mình) | ✘ |
| Tạo/sửa/ẩn dịch vụ, upload ảnh | ✘ | ✘ | ✔ (chỉ khi `Approved`, của mình) | ✘ |
| Xác nhận/từ chối/bắt đầu/hoàn thành đơn, đánh dấu đã thu tiền | ✘ | ✘ | ✔ (đơn của mình) | ✘ |
| Duyệt/từ chối/khoá Provider | ✘ | ✘ | ✘ | ✔ |
| Duyệt/từ chối dịch vụ | ✘ | ✘ | ✘ | ✔ |
| Quản lý danh mục | ✘ | ✘ | ✘ | ✔ |
| Khoá/mở tài khoản | ✘ | ✘ | ✘ | ✔ |
| Xem mọi đơn; huỷ cưỡng chế đơn chưa kết thúc (có lý do) | ✘ | ✘ | ✘ | ✔ |
| Ẩn/hiện đánh giá | ✘ | ✘ | ✘ | ✔ |
| Xem thống kê | ✘ | ✘ | ✘ | ✔ |

Lưu ý: "Huỷ cưỡng chế" là quyền kiểm duyệt, **không** phải phân công nhân viên. Admin không chọn người làm.

---

## 4. Danh mục chức năng (ưu tiên MoSCoW)

Kích thước: S ≈ 0.5–1 ngày, M ≈ 2–3 ngày, L ≈ 4–5 ngày (người mới, gồm cả backend, frontend và test).

### 4.1 Tài khoản & xác thực
| ID | Chức năng | Vai trò | Ưu tiên | Cỡ |
|----|-----------|---------|:--:|:--:|
| AU-01 | Đăng ký Customer | Khách | Must | M |
| AU-02 | Đăng ký Provider (tạo luôn hồ sơ `Pending`) | Khách | Must | M |
| AU-03 | Đăng nhập, cấp JWT | Tất cả | Must | M |
| AU-04 | Khoá tạm sau 5 lần sai mật khẩu liên tiếp (15 phút). *v2.1: chỉ dùng RateLimiter cho `auth/*`; khoá theo tài khoản làm sau nếu dư thời gian* | Tất cả | Should | S |
| AU-05 | Xem/sửa hồ sơ cá nhân; đổi mật khẩu | Tất cả | Must | S |
| AU-06 | Upload avatar | Tất cả | Could | S |
| AU-07 | Quên mật khẩu qua email | Tất cả | Won't (v2) | – |

### 4.2 Provider và dịch vụ
| ID | Chức năng | Vai trò | Ưu tiên | Cỡ |
|----|-----------|---------|:--:|:--:|
| PR-01 | Xem/sửa hồ sơ Provider, gửi lại khi bị từ chối (kèm thông tin nhận chuyển khoản `BankInfo`) | Provider | Must | S |
| PR-02 | Admin xem/duyệt/từ chối/khoá Provider (có ghi chú) | Admin | Must | M |
| PR-03 | Hồ sơ công khai Provider. *v2.1 rút gọn:* thẻ Provider ngay trong trang chi tiết dịch vụ (tên, avatar, giới thiệu, kinh nghiệm, điểm TB, số đơn hoàn thành). Trang riêng + tỷ lệ hoàn thành để sau | Tất cả | Must | S |
| SV-01 | CRUD dịch vụ (PricingType, giá, thời lượng, khu vực phục vụ) | Provider | Must | L |
| SV-02 | Upload ảnh dịch vụ (đặt ảnh chính, xoá ảnh) | Provider | Must | M |
| SV-03 | Ẩn/hiện dịch vụ | Provider | Must | S |
| SV-04 | Admin duyệt/từ chối dịch vụ (có ghi chú) | Admin | Must | M |
| SV-05 | Danh sách công khai. *v2.1 rút gọn:* từ khoá `q`, lọc `categoryId`, `districtId`, `minPrice`, `maxPrice`; sắp xếp `rating`/`price_asc`/`price_desc`/`newest`; phân trang. Bỏ lọc `pricingType`, `minRating` | Tất cả | Must | M |
| SV-06 | Chi tiết dịch vụ + đánh giá + nút đặt lịch | Tất cả | Must | M |
| CT-01 | Admin CRUD danh mục, bật/tắt | Admin | Must | S |

### 4.3 Đặt lịch
| ID | Chức năng | Vai trò | Ưu tiên | Cỡ |
|----|-----------|---------|:--:|:--:|
| BK-01 | Tạo đơn: server tính giá, kiểm tra khu vực/giờ/trùng lịch | Customer | Must | L |
| BK-02 | Danh sách đơn của tôi (lọc theo trạng thái, phân trang), chi tiết, lịch sử trạng thái | Customer | Must | M |
| BK-03 | Customer huỷ đơn (theo luật huỷ) | Customer | Must | S |
| BK-04 | Provider: danh sách đơn, chi tiết (thông tin che/hiện theo D14) | Provider | Must | M |
| BK-05 | Provider xác nhận / từ chối (bắt buộc lý do) / bắt đầu / hoàn thành / huỷ đơn đã xác nhận (bắt buộc lý do) | Provider | Must | L |
| BK-06 | Lưu lịch sử chuyển trạng thái | Hệ thống | Must | S |
| BK-07 | Job nền. *v2.1 rút gọn:* chỉ chuyển `Pending` quá hạn → `Expired`. Bỏ quy tắc huỷ `Confirmed` quá 24h | Hệ thống | Must | S |
| BK-08 | Provider đánh dấu "đã thu tiền" | Provider | Must | S |
| BK-09 | Admin xem mọi đơn (lọc theo trạng thái). *v2.1:* huỷ cưỡng chế có lý do chuyển sang **Could** | Admin | Must | S |

### 4.4 Đánh giá, thông báo, quản trị
| ID | Chức năng | Vai trò | Ưu tiên | Cỡ |
|----|-----------|---------|:--:|:--:|
| RV-01 | Customer đánh giá đơn `Completed` (1–5 sao + bình luận), trong 14 ngày | Customer | Must | M |
| RV-02 | Xem đánh giá theo dịch vụ/Provider, điểm TB | Tất cả | Must | S |
| RV-03 | Admin ẩn/hiện đánh giá | Admin | Must | S |
| RV-04 | Provider phản hồi đánh giá | Provider | Could | S |
| NT-01 | Thông báo trong ứng dụng (chuông, polling 60 giây). **v2.1: Won't** — thay bằng việc hiển thị trạng thái rõ ràng trong các danh sách (đơn, hồ sơ, dịch vụ) | Tất cả | Won't | – |
| AD-01 | Quản lý user: tìm, xem, khoá/mở | Admin | Must | M |
| AD-02 | Thống kê (mục 8.9). *v2.1:* chỉ làm bản `overview` (4–6 con số + 1 biểu đồ cột đơn theo trạng thái), và chỉ khi còn thời gian | Admin | Could | S |
| AD-03 | Nhật ký thao tác Admin (AuditLogs) | Admin | Could | S |
| X-01 | Email thông báo, chat, bản đồ, cổng thanh toán, app mobile | – | Won't | – |

**Nếu thiếu thời gian, cắt theo thứ tự:** AU-06 → AD-03 → RV-04 → NT-01 → AD-02. Phần "Must" là lõi để đồ án chạy trọn vẹn.

---

## 5. Máy trạng thái

### 5.1 Booking

```mermaid
stateDiagram-v2
    [*] --> Pending: Customer tạo đơn
    Pending --> Confirmed: Provider xác nhận
    Pending --> Rejected: Provider từ chối (lý do)
    Pending --> Cancelled: Customer huỷ / Admin huỷ / Hệ thống huỷ (Provider bị khoá)
    Pending --> Expired: Job nền (quá ExpiresAt)
    Confirmed --> InProgress: Provider bắt đầu (từ Start−30 phút)
    Confirmed --> Cancelled: Customer (≥4h trước giờ hẹn) / Provider (lý do) / Admin / Hệ thống (quá hạn 24h)
    InProgress --> Completed: Provider hoàn thành
    InProgress --> Cancelled: Admin huỷ cưỡng chế (lý do)
    Rejected --> [*]
    Expired --> [*]
    Cancelled --> [*]
    Completed --> [*]
```

**Bảng chuyển trạng thái (nguồn sự thật; code và test phải khớp bảng này):**

| Từ | Sang | Ai | Điều kiện | Bắt buộc |
|----|------|----|-----------|----------|
| Pending | Confirmed | Provider chủ đơn | Chưa quá `ExpiresAt`; không trùng lịch (kiểm tra lại) | – |
| Pending | Rejected | Provider chủ đơn | – | Lý do |
| Pending | Cancelled | Customer chủ đơn | Bất cứ lúc nào | – |
| Pending | Cancelled | Admin / Hệ thống | Admin cần lý do; Hệ thống khi Provider bị khoá | Lý do |
| Pending | Expired | Hệ thống | Quá `ExpiresAt` | – |
| Confirmed | InProgress | Provider chủ đơn | `now ≥ ScheduledStart − 30 phút` | – |
| Confirmed | Cancelled | Customer chủ đơn | `now ≤ ScheduledStart − 4 giờ` (`CancelCutoffHours`, cấu hình được) | Lý do (tuỳ chọn) |
| Confirmed | Cancelled | Provider chủ đơn | Trước `ScheduledStart + 2 giờ` | Lý do |
| Confirmed | Cancelled | Admin | – | Lý do |
| Confirmed | Cancelled | Hệ thống | `now > ScheduledStart + 24 giờ` mà chưa bắt đầu | Tự ghi lý do |
| InProgress | Completed | Provider chủ đơn | – | – |
| InProgress | Cancelled | Admin | – | Lý do |
| Rejected, Expired, Cancelled, Completed | (bất kỳ) | – | **Cấm** (trạng thái cuối) | – |

Mọi chuyển trạng thái phải: kiểm tra quyền sở hữu, kiểm tra trạng thái hiện tại, ghi `BookingStatusHistories`, cập nhật `UpdatedAt`, tạo thông báo (nếu có NT-01), và chạy trong 1 transaction. Chuyển sai trả `409 BOOKING_INVALID_TRANSITION`.

### 5.2 Provider
`Pending → Approved | Rejected`; `Rejected → Pending` (Provider sửa và gửi lại); `Approved → Suspended`; `Suspended → Approved` (Admin mở lại).

### 5.3 Service
`Pending → Approved | Rejected`; `Rejected → Pending` (Provider sửa và gửi lại); `Approved → Pending` (khi sửa trường nhạy cảm theo D11).
Hiển thị công khai khi và chỉ khi: `Service.Approved` **và** `IsVisible` **và** `Provider.Approved` **và** `User.IsActive` **và** `Category.IsActive`.

---

## 6. Mô hình dữ liệu điều chỉnh

Chỉ nêu phần thay đổi so với v1. Các bảng và cột không nhắc đến giữ nguyên.

| Bảng | Thay đổi |
|------|----------|
| **Users** | `RoleId` → cột `Role` (enum). Thêm `FailedLoginCount`, `LockoutEnd` (nullable). `Phone`: không bắt buộc duy nhất |
| **ProviderProfiles** | Khoá chính = `UserId` (FK → Users). Bỏ `WorkingArea` (chuyển sang `ServiceAreas`). Thêm `BankInfo` (nullable, text), `CompletedCount`, `CancelledByProviderCount` |
| **Districts** (mới) | `Id`, `Name`, `City`. Seed 1 thành phố |
| **Categories** | Giữ nguyên. Seed ≥ 5 danh mục |
| **Services** | `ProviderId` → FK `ProviderProfiles.UserId`. Bỏ `PriceUnit`, `WorkingArea`, `EstimatedDuration`. Thêm `PricingType` (enum), `DurationMinutes`, `MinQuantity`, `MaxQuantity` (cho PerHour/PerSqm), `AvgRating` (decimal 3,2), `ReviewCount` |
| **ServiceAreas** (mới) | `ServiceId`, `DistrictId` (khoá chính ghép) |
| **ServiceImages** | Giữ nguyên. Ràng buộc tối đa 5 ảnh, đúng 1 ảnh `IsPrimary` |
| **Bookings** | `ProviderId` → FK `ProviderProfiles.UserId` (chỉ server gán lúc tạo, lấy từ Service). Thêm: `PricingType`, `UnitPrice`, `Quantity`, `TotalPrice` (snapshot), `ScheduledStart`, `ScheduledEnd` (thay cho `ScheduledAt`), `DistrictId`, `AddressDetail` (thay `Address`), `ContactName`, `ExpiresAt`, `CancelReason`, `RejectReason`, `CancelledBy` (Customer/Provider/Admin/System), `PaymentMethod`, `PaymentStatus` (Unpaid/Paid), `PaidAt`, `RowVersion`. Bỏ `PriceAtBooking` (thay bằng `UnitPrice` + `TotalPrice`) |
| **BookingStatusHistories** | Giữ nguyên; `ChangedByUserId` cho phép null khi do Hệ thống |
| **Payments** | **Bỏ khỏi MVP** (D10) |
| **Reviews** | Chỉ giữ: `Id`, `BookingId` (duy nhất), `Rating` (CHECK 1–5), `Comment` (≤ 1000 ký tự), `IsVisible`, `CreatedAt`, `UpdatedAt` |
| **Notifications** (mới, Should) | `Id`, `UserId`, `Type`, `Title`, `Message`, `BookingId` (nullable), `IsRead`, `CreatedAt` |
| **AuditLogs** (mới, Could) | `Id`, `AdminUserId`, `Action`, `TargetType`, `TargetId`, `Note`, `CreatedAt` |

**Chỉ mục và ràng buộc bắt buộc:**
- Unique: `Users.Email` (đã chuẩn hoá chữ thường), `Bookings.BookingCode`, `Reviews.BookingId`.
- Index: `Bookings(ProviderId, ScheduledStart, Status)`; `Bookings(CustomerId, CreatedAt)`; `Bookings(Status, ExpiresAt)`; `Services(ApprovalStatus, IsVisible, CategoryId)`.
- CHECK: `Rating BETWEEN 1 AND 5`; `Price > 0`; `Quantity > 0`; `ScheduledEnd > ScheduledStart`.
- Tiền: `decimal(18,2)`. Giờ: lưu UTC.
- Không xoá cứng User/Service/Category đã được đơn tham chiếu (ẩn hoặc khoá).

**Cấu hình hệ thống (appsettings, không hard-code):** `MinLeadTimeHours=3`, `MaxAdvanceDays=30`, `WorkHourStart=06:00`, `WorkHourEnd=21:00` (giờ địa phương), `TravelBufferMinutes=30`, `CancelCutoffHours=4`, `PendingResponseHours=24`, `ReviewWindowDays=14`, `MaxImagesPerService=5`, `MaxImageMB=2`, `MaxLoginFailures=5`, `LockoutMinutes=15`, `JwtMinutes=60`.

---

## 7. Quy ước API

- Tiền tố `/api/v1`, danh từ số nhiều, kebab-case. Thời gian ISO 8601 UTC.
- **Danh sách:** tham số `page` (mặc định 1), `pageSize` (mặc định 20, tối đa 50), `sort`. Trả về `{ items, total, page, pageSize }`.
- **Lỗi:** dùng ProblemDetails, kèm trường `code`. Mã HTTP: 400 dữ liệu sai; 401 chưa đăng nhập; 403 sai vai trò; **404 khi tài nguyên không thuộc về người gọi** (không tiết lộ sự tồn tại); 409 xung đột trạng thái hoặc lịch; 429 quá giới hạn.
- **Mã lỗi nghiệp vụ:** `AUTH_INVALID_CREDENTIALS`, `AUTH_ACCOUNT_LOCKED`, `AUTH_EMAIL_EXISTS`, `PROVIDER_NOT_APPROVED`, `SERVICE_NOT_AVAILABLE`, `BOOKING_OUTSIDE_AREA`, `BOOKING_TIME_INVALID`, `BOOKING_QUANTITY_INVALID`, `BOOKING_SLOT_CONFLICT`, `BOOKING_INVALID_TRANSITION`, `BOOKING_CANCEL_TOO_LATE`, `REVIEW_NOT_ALLOWED`, `REVIEW_DUPLICATE`, `FILE_INVALID`, `VALIDATION_FAILED`.
- Giới hạn tốc độ (RateLimiter có sẵn của .NET): `auth/*` ≤ 10 request/phút/IP.

**Thay đổi/bổ sung endpoint so với v1:**

| Nhóm | Endpoint | Ghi chú |
|------|----------|---------|
| Auth | `POST /auth/register` (`accountType`), `POST /auth/login`, `GET /auth/me`, `POST /auth/change-password` | Bỏ `GET /users/me` trùng với `/auth/me` (giữ `PUT /users/me`) |
| Provider công khai | `GET /providers/{id}` | **Mới** (PR-03) |
| Dịch vụ | `GET /services?q=&categoryId=&districtId=&minPrice=&maxPrice=&pricingType=&minRating=&sort=&page=&pageSize=` | Sort: `rating`, `price_asc`, `price_desc`, `newest` |
| Ảnh | `POST /providers/me/services/{id}/images`, `PATCH .../images/{imageId}/primary`, `DELETE .../images/{imageId}` | **Mới** |
| Khu vực | `GET /districts` | **Mới** |
| Booking | `POST /bookings/quote` (tính thử giá và kiểm tra khung giờ, không lưu) | **Mới**, giúp UI hiển thị tổng tiền trước khi đặt |
| Booking | `GET /bookings/{id}/history` | **Mới** |
| Booking Provider | `PATCH /providers/me/bookings/{id}/cancel`, `PATCH .../paid` | **Mới** |
| Booking Admin | `PATCH /admin/bookings/{id}/cancel` | **Mới** |
| Admin | `GET /admin/stats/overview`, `GET /admin/stats/bookings?from=&to=` | **Mới** |
| Thông báo | `GET /notifications`, `PATCH /notifications/{id}/read`, `PATCH /notifications/read-all` | **Mới** (Should) |
| Admin | `PATCH /admin/providers/{id}/suspend`, `.../reactivate` | **Mới** |
| Bỏ | `GET /bookings/{id}/payment`, `PATCH /admin/payments/{id}/status` | Bỏ theo D10 |

Các endpoint còn lại giữ như v1.

---

## 8. Luồng nghiệp vụ chi tiết

Quy ước mỗi luồng: **Tác nhân → Điều kiện đầu → Luồng chính → Luồng thay thế/lỗi → Kết quả → Tiêu chí (AC) tham chiếu mục 9.1.**

### F1. Đăng ký và đăng nhập
- **Điều kiện đầu:** Chưa đăng nhập.
- **Luồng chính:**
  1. Người dùng chọn loại tài khoản (Customer/Provider), nhập họ tên, email, SĐT, mật khẩu (≥ 8 ký tự, có chữ và số).
  2. Server chuẩn hoá email (trim + chữ thường), kiểm tra hợp lệ và trùng.
  3. Server băm mật khẩu, tạo User. Nếu là Provider: tạo kèm `ProviderProfile(Pending)` trong cùng transaction.
  4. Người dùng đăng nhập. Server xác thực, đặt lại `FailedLoginCount`, cấp JWT (claim: userId, role).
  5. Frontend lưu token (Pinia, có lưu `localStorage`) và chuyển đến trang theo vai trò.
- **Thay thế/lỗi:** Email trùng → 409 `AUTH_EMAIL_EXISTS`. Sai mật khẩu → tăng `FailedLoginCount`; đến 5 lần thì khoá 15 phút → 423/429 `AUTH_ACCOUNT_LOCKED`. Thông báo sai chung chung ("Email hoặc mật khẩu không đúng"), không lộ email có tồn tại hay không. Tài khoản `IsActive=false` → không đăng nhập được.
- **Kết quả:** Provider mới đăng nhập được nhưng chỉ thấy trang "Hồ sơ đang chờ duyệt".
- **AC:** AU-1…AU-6.

### F2. Provider được duyệt
1. Provider đăng nhập, hoàn thiện hồ sơ (giới thiệu, kinh nghiệm, `BankInfo`), trạng thái `Pending`.
2. Admin mở danh sách hồ sơ `Pending`, xem chi tiết, chọn **Duyệt** hoặc **Từ chối** (bắt buộc ghi chú khi từ chối).
3. Duyệt: `Approved`, `ApprovedAt = now`, gửi thông báo. Từ chối: `Rejected` + `AdminNote`.
4. Provider bị từ chối sửa hồ sơ và gửi lại → `Pending`.
5. Khoá/mở lại (Admin): theo D12.
- **Lỗi:** Provider `Pending/Rejected/Suspended` gọi API tạo dịch vụ → 403 `PROVIDER_NOT_APPROVED`.
- **AC:** PR-1…PR-5.

### F3. Đăng và kiểm duyệt dịch vụ
1. Provider (đã `Approved`) tạo dịch vụ: tên, mô tả, danh mục, `PricingType`, giá, thời lượng, min/max số lượng, chọn các quận phục vụ.
2. Lưu `Pending`. Provider upload 1–5 ảnh (kiểm tra theo D15). Dịch vụ không có ảnh và không có khu vực thì không thể gửi duyệt.
3. Admin xem hàng đợi `Pending`, duyệt hoặc từ chối (ghi chú bắt buộc khi từ chối).
4. Duyệt: `Approved` → xuất hiện công khai nếu thoả điều kiện hiển thị (mục 5.3).
5. Provider ẩn/hiện dịch vụ. Sửa theo D11.
- **Lỗi:** Provider sửa dịch vụ của người khác → 404. File ảnh sai định dạng/quá lớn → 400 `FILE_INVALID`.
- **AC:** SV-1…SV-8.

### F4. Tìm kiếm và xem dịch vụ
1. Customer (hoặc khách) chọn danh mục hoặc nhập từ khoá; lọc theo quận, giá, điểm; sắp xếp.
2. Danh sách trả về chỉ dịch vụ đủ điều kiện hiển thị, phân trang, kèm ảnh chính, giá/đơn vị, điểm TB, tên Provider.
3. Mở chi tiết: mô tả, ảnh, khu vực phục vụ, đánh giá, hồ sơ Provider, nút **Đặt lịch**.
4. Khách chưa đăng nhập bấm Đặt lịch → chuyển sang đăng nhập → quay lại đúng trang.
- **Lỗi:** Dịch vụ không còn hiển thị → 404 `SERVICE_NOT_AVAILABLE`.
- **AC:** SE-1…SE-6.

### F5. Tạo đơn (luồng quan trọng nhất)
1. Customer nhập: ngày giờ bắt đầu, số lượng (nếu PerHour/PerSqm), quận, địa chỉ chi tiết, họ tên liên hệ, SĐT, ghi chú, phương thức thanh toán (Cash/BankTransfer).
2. UI gọi `POST /bookings/quote` để hiện tổng tiền và báo ngay nếu khung giờ không hợp lệ.
3. Customer bấm Đặt. Server (trong 1 transaction):
   1. Lấy `CustomerId` từ JWT (bỏ qua mọi `customerId` trong body).
   2. Nạp Service từ DB; kiểm tra điều kiện hiển thị công khai.
   3. `DistrictId` ∈ `ServiceAreas`, nếu không → `BOOKING_OUTSIDE_AREA`.
   4. Kiểm tra giờ: `ScheduledStart ≥ now + MinLeadTimeHours`, `≤ now + MaxAdvanceDays`, nằm trong khung `WorkHourStart–WorkHourEnd`; `ScheduledEnd` cũng trong khung → nếu không `BOOKING_TIME_INVALID`.
   5. Kiểm tra `Quantity` trong [Min, Max] (Fixed thì bằng 1) → `BOOKING_QUANTITY_INVALID`.
   6. Tính `UnitPrice`, `TotalPrice`, `ScheduledEnd`, `ExpiresAt` từ dữ liệu DB.
   7. Kiểm tra trùng lịch với đơn `Confirmed/InProgress` của Provider (có đệm 30 phút) → `BOOKING_SLOT_CONFLICT`.
   8. Tạo Booking `Pending`, sinh `BookingCode`, ghi history, tạo thông báo cho Provider.
4. Customer thấy trang đơn vừa tạo (trạng thái `Pending`, hạn phản hồi).
- **Chống lạm dụng:** Customer chỉ được có tối đa 5 đơn `Pending` cùng lúc.
- **AC:** BK-1…BK-12.

### F6. Provider xử lý đơn
1. Provider mở danh sách đơn `Pending` (thấy quận, SĐT che, ghi chú, tổng tiền).
2. **Xác nhận:** kiểm tra lại trùng lịch (transaction mức Serializable hoặc khoá `UPDLOCK`) → `Confirmed`; Provider và Customer thấy thông tin liên hệ đầy đủ; Customer thấy thông tin chuyển khoản nếu chọn BankTransfer.
3. **Từ chối:** nhập lý do → `Rejected`.
4. **Bắt đầu:** từ 30 phút trước giờ hẹn → `InProgress`.
5. **Hoàn thành** → `Completed`, `CompletedAt = now`, tăng `CompletedCount`, mở quyền đánh giá cho Customer.
6. **Đánh dấu đã thu tiền** (sau `Completed`, hoặc khi khách đã chuyển khoản) → `PaymentStatus = Paid`.
- **Lỗi/đồng thời:** Hai thao tác cùng lúc trên một đơn → thao tác sau nhận 409 (RowVersion).
- **AC:** PV-1…PV-9.

### F7. Huỷ đơn
- Customer: `Pending` huỷ bất cứ lúc nào; `Confirmed` huỷ được nếu còn ≥ 4 giờ trước giờ hẹn, nếu không → 409 `BOOKING_CANCEL_TOO_LATE` (UI hướng dẫn liên hệ Provider).
- Provider: huỷ đơn `Confirmed` với lý do bắt buộc; hệ thống tăng `CancelledByProviderCount`, ảnh hưởng "tỷ lệ hoàn thành" hiển thị công khai.
- Admin: huỷ cưỡng chế với lý do (đơn chưa kết thúc).
- Hệ thống: theo F9.
- Mọi trường hợp: ghi `CancelledBy`, `CancelReason`, history, thông báo bên còn lại.
- **AC:** CN-1…CN-6.

### F8. Đánh giá
1. Customer vào đơn `Completed`, bấm Đánh giá: chọn 1–5 sao, bình luận (≤ 1000 ký tự).
2. Server kiểm tra: đơn thuộc Customer đó, `Completed`, trong 14 ngày kể từ `CompletedAt`, chưa có Review.
3. Lưu Review (`IsVisible = true`), cập nhật `AvgRating`, `ReviewCount` của dịch vụ trong cùng transaction, thông báo Provider.
4. Admin ẩn đánh giá vi phạm → `IsVisible=false`, tính lại `AvgRating`/`ReviewCount`.
- **Lỗi:** Đơn chưa hoàn thành hoặc quá hạn → 403/409 `REVIEW_NOT_ALLOWED`; đã đánh giá → 409 `REVIEW_DUPLICATE`.
- **AC:** RV-1…RV-7.

### F9. Job nền (tự động)
Chạy mỗi 5 phút:
1. Đơn `Pending` có `ExpiresAt < now` → `Expired`; thông báo Customer.
2. Đơn `Confirmed` có `ScheduledStart + 24h < now` → `Cancelled` (`CancelledBy=System`, tăng đếm huỷ của Provider).
- Job phải **idempotent** (chạy lại không gây lỗi hay ghi trùng) và ghi history.
- **AC:** JB-1…JB-3.

### F10. Kiểm duyệt và khoá của Admin
- Khoá User: `IsActive=false`, hiệu lực trong ≤ 60 giây (cache D13). Không cho Admin tự khoá chính mình.
- Suspend Provider: theo D12. Mở lại: dịch vụ đủ điều kiện hiển thị lại.
- Tắt danh mục: dịch vụ thuộc danh mục ẩn khỏi công khai; đơn đã đặt không đổi.
- **AC:** AD-1…AD-6.

### F11. Thông báo (Should)
Sự kiện tạo thông báo: đơn mới (Provider), đơn được xác nhận/từ chối/huỷ/hết hạn/hoàn thành (Customer), hồ sơ/dịch vụ được duyệt hoặc từ chối (Provider), đánh giá mới (Provider). Frontend gọi `GET /notifications` mỗi 60 giây, hiện số chưa đọc.

### 8.9 Thống kê Admin (AD-02)
- **Tổng quan:** số user theo vai trò; Provider chờ duyệt; dịch vụ chờ duyệt; số đơn theo trạng thái; tổng doanh số (Σ `TotalPrice` đơn `Completed`); điểm đánh giá TB toàn hệ thống.
- **Theo thời gian (`from`, `to`):** số đơn tạo mới/ngày, tỷ lệ hoàn thành, tỷ lệ huỷ/hết hạn.
- **Top 5:** Provider theo số đơn hoàn thành; dịch vụ theo số đơn.
- Biểu đồ: 1 đường (đơn theo ngày) + 1 cột (đơn theo trạng thái).

---

## 9. TIÊU CHÍ ĐÁNH GIÁ

### 9.1 Tiêu chí chấp nhận theo chức năng (Given / When / Then)

Mỗi dòng phải có ít nhất **1 test** (unit/integration hoặc kịch bản Postman) và được tick khi qua.

**Tài khoản (F1)**
| ID | Kịch bản | Kết quả mong đợi |
|----|----------|------------------|
| AU-1 | Đăng ký email mới, hợp lệ | 201; mật khẩu trong DB là hash (không có plaintext) |
| AU-2 | Đăng ký email đã có (kể cả khác hoa/thường) | 409 `AUTH_EMAIL_EXISTS` |
| AU-3 | Gửi `accountType=Admin` hoặc thêm `role`/`roleId` trong body | Bị từ chối (400) hoặc bỏ qua; không tạo được Admin |
| AU-4 | Đăng ký Provider | Có User(role Provider) + ProviderProfile(`Pending`), cả hai hoặc không có gì |
| AU-5 | Sai mật khẩu 5 lần liên tiếp | Lần 6 (kể cả đúng mật khẩu) bị `AUTH_ACCOUNT_LOCKED` đến hết 15 phút |
| AU-6 | Gọi API cần đăng nhập không có token / token hết hạn / token sai vai trò | 401 / 401 / 403 |

**Provider (F2)**
| ID | Kịch bản | Kết quả |
|----|----------|---------|
| PR-1 | Provider `Pending` tạo dịch vụ | 403 `PROVIDER_NOT_APPROVED` |
| PR-2 | Admin từ chối không ghi chú | 400 |
| PR-3 | Admin duyệt | `Approved`, có `ApprovedAt`, Provider nhận thông báo |
| PR-4 | Provider `Rejected` sửa hồ sơ và gửi lại | Trạng thái → `Pending` |
| PR-5 | Customer gọi API `/admin/providers` | 403 |

**Dịch vụ (F3)**
| ID | Kịch bản | Kết quả |
|----|----------|---------|
| SV-1 | Tạo dịch vụ hợp lệ | `Pending`; chưa xuất hiện trong `GET /services` |
| SV-2 | Giá ≤ 0, thiếu khu vực, `Max < Min` | 400 `VALIDATION_FAILED` |
| SV-3 | Upload file `.exe` đổi tên thành `.jpg` | 400 `FILE_INVALID` |
| SV-4 | Upload ảnh thứ 6 hoặc > 2 MB | 400 `FILE_INVALID` |
| SV-5 | Admin duyệt rồi Provider đổi `Description` | Về `Pending`, biến mất khỏi danh sách công khai |
| SV-6 | Provider chỉ đổi giá | Vẫn `Approved`, giá mới áp dụng cho đơn mới; đơn cũ không đổi |
| SV-7 | Provider A sửa/xem dịch vụ của Provider B | 404 |
| SV-8 | Provider `Suspended` | Toàn bộ dịch vụ biến mất khỏi danh sách công khai |

**Tìm kiếm (F4)**
| ID | Kịch bản | Kết quả |
|----|----------|---------|
| SE-1 | Lọc theo quận X | Chỉ dịch vụ có X trong `ServiceAreas` |
| SE-2 | Lọc giá 100k–300k và sort `price_asc` | Đúng khoảng, đúng thứ tự |
| SE-3 | `pageSize=1000` | Bị giới hạn 50 |
| SE-4 | Dịch vụ `Pending/Rejected/ẩn/danh mục tắt` | Không xuất hiện; xem trực tiếp theo id → 404 |
| SE-5 | Tìm từ khoá có ký tự đặc biệt (`'`, `%`) | Không lỗi, không SQL injection |
| SE-6 | Danh sách 20 dịch vụ | Không phát sinh N+1 truy vấn (kiểm tra log EF: số truy vấn cố định) |

**Tạo đơn (F5)**
| ID | Kịch bản | Kết quả |
|----|----------|---------|
| BK-1 | Đặt hợp lệ, `PerHour` giá 80.000 × 3 giờ | `TotalPrice = 240.000`; `ScheduledEnd = Start + 3h`; `Pending` |
| BK-2 | Body chứa `customerId`, `providerId`, `price` khác | Bị bỏ qua; dùng giá trị từ JWT/DB |
| BK-3 | Quận ngoài khu vực dịch vụ | `BOOKING_OUTSIDE_AREA` |
| BK-4 | Giờ bắt đầu trong 1 giờ tới, hoặc 31 ngày sau, hoặc 23:00 | `BOOKING_TIME_INVALID` |
| BK-5 | Giờ kết thúc vượt 21:00 | `BOOKING_TIME_INVALID` |
| BK-6 | `Quantity` = 0, âm, vượt Max, hoặc ≠ 1 với `Fixed` | `BOOKING_QUANTITY_INVALID` |
| BK-7 | Trùng đơn `Confirmed` của cùng Provider (kể cả trong đệm 30 phút) | 409 `BOOKING_SLOT_CONFLICT` |
| BK-8 | Trùng với đơn `Pending` của người khác | Vẫn đặt được (Pending không chiếm lịch) |
| BK-9 | Đặt dịch vụ ẩn/chưa duyệt/Provider bị khoá | 404 `SERVICE_NOT_AVAILABLE` |
| BK-10 | Provider hoặc Admin gọi `POST /bookings` | 403 |
| BK-11 | Customer đã có 5 đơn `Pending` đặt thêm | 409 |
| BK-12 | Giá dịch vụ đổi sau khi đặt | Đơn cũ giữ nguyên `UnitPrice`, `TotalPrice`, `ServiceName` |

**Provider xử lý (F6)**
| ID | Kịch bản | Kết quả |
|----|----------|---------|
| PV-1 | Provider B xem/xác nhận đơn của Provider A | 404 |
| PV-2 | Xác nhận đơn `Pending` hợp lệ | `Confirmed`; có dòng history (Pending→Confirmed, người thực hiện) |
| PV-3 | Xác nhận khi vừa có đơn khác `Confirmed` trùng giờ | 409 `BOOKING_SLOT_CONFLICT` |
| PV-4 | Từ chối không lý do | 400 |
| PV-5 | Bắt đầu quá sớm (> 30 phút trước giờ hẹn) | 409 |
| PV-6 | Hoàn thành đơn chưa `InProgress` | 409 `BOOKING_INVALID_TRANSITION` |
| PV-7 | Thao tác trên đơn ở trạng thái cuối | 409 |
| PV-8 | Khi `Pending`, Provider xem đơn | SĐT che, không có địa chỉ chi tiết; sau `Confirmed` hiện đầy đủ |
| PV-9 | Hai request xác nhận cùng lúc | Đúng một request thành công, request kia 409 |

**Huỷ đơn (F7)**
| ID | Kịch bản | Kết quả |
|----|----------|---------|
| CN-1 | Customer huỷ `Pending` | `Cancelled`, `CancelledBy=Customer` |
| CN-2 | Customer huỷ `Confirmed` khi còn > 4h | Thành công |
| CN-3 | Customer huỷ `Confirmed` khi còn < 4h | 409 `BOOKING_CANCEL_TOO_LATE` |
| CN-4 | Customer huỷ đơn `InProgress`/`Completed` | 409 |
| CN-5 | Provider huỷ `Confirmed` không lý do | 400 |
| CN-6 | Customer A huỷ đơn của Customer B | 404 |

**Đánh giá (F8)**
| ID | Kịch bản | Kết quả |
|----|----------|---------|
| RV-1 | Đánh giá đơn `Completed` của mình | 201; `AvgRating`, `ReviewCount` cập nhật đúng |
| RV-2 | Đánh giá đơn chưa `Completed` | `REVIEW_NOT_ALLOWED` |
| RV-3 | Đánh giá lần 2 cùng đơn | 409 `REVIEW_DUPLICATE` |
| RV-4 | Đánh giá đơn của người khác | 404 |
| RV-5 | `Rating` = 0 hoặc 6 | 400 |
| RV-6 | Quá 14 ngày sau `CompletedAt` | `REVIEW_NOT_ALLOWED` |
| RV-7 | Admin ẩn đánh giá | Không hiện công khai; `AvgRating` tính lại đúng |

**Job nền (F9)**
| ID | Kịch bản | Kết quả |
|----|----------|---------|
| JB-1 | Đơn `Pending` quá `ExpiresAt` | → `Expired`, có history `ChangedByUserId=null` |
| JB-2 | Chạy job 2 lần liên tiếp | Kết quả không đổi, không history trùng |
| JB-3 | Đơn `Confirmed` quá 24h chưa bắt đầu | → `Cancelled` (`System`) |

**Admin (F10)**
| ID | Kịch bản | Kết quả |
|----|----------|---------|
| AD-1 | Khoá Customer đang có token hợp lệ | Request kế tiếp sau ≤ 60 giây bị 401/403 |
| AD-2 | Admin tự khoá mình | 400 |
| AD-3 | Suspend Provider có 2 đơn `Pending`, 1 đơn `Confirmed` | 2 đơn `Pending` → `Cancelled` (System), đơn `Confirmed` giữ nguyên |
| AD-4 | Tắt danh mục có dịch vụ | Dịch vụ ẩn khỏi công khai; đơn cũ không đổi |
| AD-5 | Huỷ cưỡng chế không lý do | 400 |
| AD-6 | Số liệu thống kê khớp với truy vấn SQL tay trên dữ liệu seed | Sai lệch = 0 |

### 9.2 Tiêu chí phi chức năng (đo được)

Môi trường đo: máy phát triển, dữ liệu seed gồm 50 Provider, 300 dịch vụ, 5.000 đơn, 1.000 đánh giá.

| Nhóm | Tiêu chí | Ngưỡng đạt | Cách đo |
|------|----------|-----------|---------|
| Hiệu năng | `GET /services` (có lọc, phân trang) | p95 ≤ 500 ms | Postman Runner / `curl` 50 lần |
| Hiệu năng | `POST /bookings` | p95 ≤ 800 ms | như trên |
| Hiệu năng | Trang danh sách dịch vụ tải xong (local) | ≤ 3 giây | DevTools Network |
| Độ tin cậy | Input sai (thiếu field, sai kiểu, chuỗi quá dài) | Không bao giờ trả 500 | Bộ test dữ liệu xấu cho mọi endpoint ghi |
| Toàn vẹn dữ liệu | Khoá ngoại, unique, CHECK ở mục 6 tồn tại | 100% | Kiểm tra schema trong SSMS |
| Bảo mật | Mật khẩu | Không có plaintext trong DB/log | Xem DB và log |
| Bảo mật | Endpoint ghi/riêng tư không có `[Authorize]` | 0 endpoint | Rà soát bằng danh sách controller |
| Bảo mật | Chuỗi kết nối, khoá JWT | Không nằm trong Git (dùng user-secrets/biến môi trường) | Kiểm tra repo |
| Bảo mật | CORS | Chỉ cho origin của frontend | Cấu hình |
| Bảo mật | Truy cập tài nguyên người khác | 100% test IDOR (mục 9.3) đạt | Mục 9.3 |
| Khả dụng | Đặt lịch từ trang chủ đến xong | ≤ 4 bước màn hình, ≤ 2 phút (3 người thử lần đầu) | Quan sát có bấm giờ |
| Khả dụng | Responsive | Dùng được ở 360 px và 1280 px, không vỡ bố cục/cuộn ngang | DevTools |
| Khả dụng | Mỗi thao tác gọi API | Có trạng thái loading, thông báo lỗi tiếng Việt thân thiện, chặn bấm đúp | Kiểm tra thủ công mọi form |
| Chất lượng mã | Build | 0 lỗi, 0 cảnh báo nghiêm trọng | `dotnet build`, `npm run build` |
| Chất lượng mã | Unit test cho `BookingService` (máy trạng thái, tính giá, trùng lịch) | Phủ ≥ 80% nhánh của lớp này; phủ mọi dòng của bảng 5.1 | `dotnet test` + coverage |
| Chất lượng mã | Quy ước | Controller mỏng; logic nghiệp vụ nằm ở Application | Review |
| Khả năng bảo trì | Cấu hình ở appsettings, không số "ma thuật" | Các giá trị mục 6 không hard-code | Review |
| Tài liệu | README: cách cài, chạy, tài khoản demo | Người khác chạy được trong ≤ 15 phút | Nhờ người thử |

### 9.3 Bảng kiểm thử phân quyền (IDOR) — bắt buộc đạt 100%

Với **mỗi** endpoint có `{id}`, thử bằng tài khoản thứ ba không liên quan:

| Tài nguyên | Chủ sở hữu hợp lệ | Người khác (cùng vai trò) | Vai trò khác | Khách |
|------------|-------------------|---------------------------|--------------|-------|
| Booking | Customer chủ đơn, Provider chủ đơn, Admin | 404 | 403 | 401 |
| Service (sửa/ẩn/upload) | Provider chủ dịch vụ | 404 | 403 | 401 |
| Review (tạo) | Customer chủ đơn | 404 | 403 | 401 |
| Hồ sơ Provider (sửa) | Chính Provider | – | 403 | 401 |
| Endpoint `/admin/*` | Admin | – | 403 | 401 |
| Notification | Chính chủ | 404 | – | 401 |

Mỗi hàng là một bài test tự động hoặc một request Postman đã lưu.

### 9.4 Thang điểm tự chấm (tổng 100)

| Hạng mục | Điểm | Mức tối đa đạt khi | Mức trung bình khi |
|----------|:--:|-------------------|--------------------|
| Đầy đủ chức năng "Must" | 30 | 100% AC mục 9.1 của các chức năng Must qua | Luồng chính chạy, ≥ 70% AC qua |
| Đúng nghiệp vụ & máy trạng thái | 15 | Mọi dòng bảng 5.1 có test; không chuyển trạng thái sai được | Luồng chính đúng, còn vài ca biên sai |
| Bảo mật & phân quyền | 15 | 100% mục 9.3; mật khẩu băm; khoá JWT ngoài Git; upload an toàn | Có phân quyền vai trò nhưng chưa kiểm sở hữu đầy đủ |
| Giao diện & trải nghiệm | 15 | Đạt tiêu chí khả dụng 9.2; nhất quán Vuetify; xử lý loading/lỗi | Dùng được nhưng thiếu phản hồi lỗi/loading |
| Thiết kế kỹ thuật & chất lượng mã | 10 | Phân lớp đúng; DB có ràng buộc/chỉ mục; build sạch | Chạy được nhưng logic lẫn trong Controller |
| Kiểm thử | 5 | Test đơn vị + bộ Postman phủ 9.1 và 9.3 | Chỉ test thủ công, có ghi lại |
| Tài liệu & báo cáo | 5 | Có use case, ERD, sơ đồ trạng thái, sequence luồng đặt đơn, README | Có báo cáo nhưng thiếu sơ đồ |
| Demo | 5 | Chạy trơn tru kịch bản 9.6, dữ liệu mẫu đẹp | Chạy được nhưng phải sửa tay giữa chừng |

Quy ước nhanh: **≥ 85** = xuất sắc; **70–84** = đạt tốt; **50–69** = đạt; **< 50** = cần làm lại phần lõi.

### 9.5 Định nghĩa "Hoàn thành" (Definition of Done)

**Cho mỗi chức năng:**
- [ ] Backend chạy, có validation đầu vào, có kiểm tra quyền sở hữu.
- [ ] Các AC liên quan ở mục 9.1 đều có test và qua.
- [ ] Frontend có màn hình kèm loading, lỗi, trạng thái rỗng.
- [ ] Không còn cảnh báo build; không `console.log` thừa; không bí mật trong code.
- [ ] Đã commit Git với thông điệp rõ ràng.
- [ ] Cập nhật `DECISIONS.md` nếu có quyết định mới.

**Cho mỗi lát (slice) — mục 10:** mọi chức năng trong lát đạt DoD, và chạy được kịch bản thử tay của lát đó từ giao diện.

**Cho MVP:** 100% chức năng Must đạt DoD, 100% mục 9.3, đạt ngưỡng 9.2, chạy trơn kịch bản 9.6 hai lần liên tiếp trên dữ liệu seed sạch.

### 9.6 Kịch bản demo nghiệm thu (chạy từ DB seed sạch)

1. Đăng nhập Admin (tài khoản seed). Thấy bảng thống kê trống.
2. Đăng ký **Provider A** và **Provider B** → cả hai thấy "đang chờ duyệt"; thử tạo dịch vụ → bị chặn.
3. Admin duyệt A, từ chối B (ghi chú). B sửa hồ sơ, gửi lại, được duyệt.
4. A và B cùng đăng dịch vụ "Dọn nhà theo giờ" (giá khác nhau, khu vực khác nhau), upload ảnh. Trước khi duyệt: khách chưa thấy dịch vụ.
5. Admin duyệt cả hai → khách thấy 2 dịch vụ trong cùng danh mục; lọc theo quận chỉ còn 1.
6. Đăng ký **Customer**, so sánh hai dịch vụ, xem hồ sơ Provider, đặt dịch vụ của A (3 giờ) → thấy tổng tiền đúng.
7. Customer thử đặt giờ trùng với đơn đã `Confirmed` (chuẩn bị trước) → bị báo trùng lịch.
8. Provider A thấy đơn (SĐT che) → xác nhận → thông tin đầy đủ hiện ra; Provider B **không** thấy đơn.
9. Provider A bắt đầu rồi hoàn thành; đánh dấu đã thu tiền. Xem lịch sử trạng thái đủ các bước.
10. Customer đánh giá 5 sao → điểm của dịch vụ cập nhật; thử đánh giá lần 2 → bị chặn.
11. Admin ẩn đánh giá → điểm tính lại. Admin khoá Provider A → dịch vụ biến mất khỏi danh sách khách; token của A mất hiệu lực ≤ 60 giây.
12. Admin xem thống kê: số liệu khớp các thao tác vừa làm.

---

## 10. Lộ trình theo lát dọc (thay cho "backend xong rồi mới làm frontend")

Mỗi lát gồm **backend + frontend + test**, kết thúc bằng sản phẩm chạy được. Không sang lát sau khi lát trước chưa đạt cổng chất lượng.

| Lát | Nội dung | Chức năng | Cỡ | Cổng chất lượng (exit criteria) |
|-----|----------|-----------|:--:|--------------------------------|
| S0 | Khởi tạo, DB, seed (Admin, danh mục, quận), cấu hình, README | – | M | Backend + Swagger + frontend chạy; migration áp dụng; seed chạy; secrets ngoài Git |
| S1 | Tài khoản & xác thực | AU-01…05 | L | AU-1…AU-6; ba vai trò đăng nhập; layout theo vai trò |
| S2 | Hồ sơ Provider & duyệt | PR-01, PR-02 | M | PR-1…PR-5 |
| S3 | Danh mục, dịch vụ, ảnh, duyệt, danh sách công khai | CT-01, SV-01…06, PR-03 | L+ | SV-1…SV-8, SE-1…SE-6; demo bước 1–5 |
| S4 | **Đặt đơn và xử lý đơn (lõi)** | BK-01…06, BK-08 | L+ | BK-1…BK-12, PV-1…PV-9, CN-1…CN-6; unit test máy trạng thái đạt ngưỡng; demo bước 6–9 |
| S5 | Hết hạn đơn, thông báo, huỷ cưỡng chế | BK-07, BK-09, NT-01 | M | JB-1…JB-3, AD-3, AD-5 |
| S6 | Đánh giá | RV-01…03 | M | RV-1…RV-7; demo bước 10–11 |
| S7 | Quản trị người dùng, thống kê | AD-01, AD-02 | M | AD-1, AD-2, AD-4, AD-6; demo bước 12 |
| S8 | Hoàn thiện: IDOR toàn bộ, hiệu năng, responsive, dữ liệu demo, báo cáo | – | M | Đạt toàn bộ 9.2, 9.3; chạy kịch bản 9.6 hai lần liên tiếp |

**Thứ tự ưu tiên khi thiếu thời gian:** S0 → S1 → S2 → S3 → S4 là lõi bắt buộc (đủ để demo được luồng đặt dịch vụ). S6 gần như bắt buộc cho đồ án. S5, S7 cắt giảm theo mục 4.

---

## 11. Các điểm đã chốt và rủi ro còn lại

| # | Nội dung | Kết quả |
|---|----------|---------|
| 1 | Thanh toán | **Đã chốt:** bỏ bảng `Payments`, Provider đánh dấu đã thu tiền (D10) |
| 2 | Thành phố | **Đã chốt:** Hà Nội. Seed 12 khu vực nội thành (xem `DECISIONS.md`) |
| 3 | Nhân sự và hạn | **Đã chốt:** 1 người, 2 tháng → mục 12 |
| 4 | Phiên bản công nghệ | **Còn mở:** chốt khi làm S0, ghi vào `DECISIONS.md` (chọn bản LTS còn hỗ trợ) |
| 5 | Bảng `Roles` | **Đã chốt:** dùng enum (D16) |
| 6 | Thông báo, thống kê | **Đã chốt:** NT-01 = Won't; AD-02 = Could |

**Rủi ro vận hành chấp nhận trong phạm vi đồ án (ghi vào báo cáo, không giải quyết):** Provider giả mạo (chưa xác minh giấy tờ), đánh giá ảo, khách vắng mặt (no-show) chưa có chế tài, không có quên mật khẩu bằng email, Admin là nút thắt duyệt.

**Duy trì tính nhất quán khi làm với AI:** dùng file `DECISIONS.md` (đã tạo cùng thư mục) ghi các quyết định ở mục 2 và mọi thay đổi sau này; đính kèm file đó cùng bảng 5.1 ở đầu mỗi phiên làm việc mới.

---

## 12. Phạm vi cuối cùng và kế hoạch 8 tuần (1 người) — **ghi đè mục 4 và mục 10 khi mâu thuẫn**

### 12.1 Đánh giá khả thi (nói thẳng)

- Quỹ thời gian: 8 tuần × 5 ngày = **40 ngày**. Dành ~6 ngày cuối cho hoàn thiện, báo cáo, tập demo → còn **~34 ngày xây dựng**.
- Tổng cỡ các chức năng đã rút gọn (cộng S ≈ 0,75; M ≈ 2,5; L ≈ 4,5 ngày, tính cho người mới tự làm đủ backend + frontend + test) ≈ **53 ngày**. Nếu dùng AI sinh phần lớn code và bạn tập trung tích hợp, đọc hiểu, kiểm thử thì thực tế khoảng 60–65% → **~33 ngày**, tức là **rất sát**.
- Vì vậy kế hoạch có **2 điểm kiểm tra (checkpoint)** và một **danh sách cắt giảm có thứ tự (12.4)**. Bạn không cần phải đoán trước tốc độ; đo ngay ở tuần 1–2 rồi quyết định.

### 12.2 Phạm vi chốt

**Làm chắc chắn (lõi):** AU-01, 02, 03, 05 · PR-01, 02, 03 (rút gọn) · CT-01 · SV-01…06 · BK-01…06, 08 · BK-07 (rút gọn) · BK-09 (chỉ xem) · RV-01…03 · AD-01 (chỉ xem danh sách và khoá/mở).

**Làm nếu còn thời gian (theo thứ tự):** AD-02 (overview) → AU-04 (khoá theo tài khoản) → BK-09 huỷ cưỡng chế → trang riêng Provider → bộ lọc `pricingType`, `minRating` → RV-04.

**Không làm:** NT-01 (thông báo), AU-06 (avatar), AU-07, AD-03, mọi mục "Won't" ở mục 4.

**Đơn giản hoá bổ sung so với mục 8:**
- **D12 thu gọn:** khi Provider bị `Suspended`, chỉ cần ẩn dịch vụ và chặn tạo đơn mới. Đơn `Pending` đang có tự hết hạn hoặc Provider từ chối; đơn `Confirmed` giữ nguyên. Không có job huỷ hàng loạt.
- **F9:** chỉ còn quy tắc `Pending → Expired`.
- **F11 (thông báo):** bỏ. Trạng thái hiển thị trực tiếp trong danh sách; người dùng tải lại trang để thấy thay đổi.
- Ảnh dịch vụ: giữ tối đa 5 ảnh nhưng bỏ chức năng sắp xếp lại; chỉ cần thêm, xoá, chọn ảnh chính.

**Tiêu chí chấp nhận không áp dụng (đánh dấu N/A):** AU-5, JB-3, AD-5, AD-6 (nếu không làm thống kê), và phần thông báo trong PR-3. AD-3 sửa lại thành: sau khi Suspend, dịch vụ ẩn khỏi danh sách và đặt mới bị `SERVICE_NOT_AVAILABLE`; đơn `Pending` có sẵn không bị tự huỷ. Các AC còn lại giữ nguyên, và thang điểm 9.4 tính trên phạm vi này.

**Tiết kiệm công sức frontend (quan trọng nhất cho 1 người):**
- Dựng **một** component bảng dữ liệu (Vuetify `v-data-table-server`, phân trang, lọc theo trạng thái) và **một** dialog biểu mẫu dùng chung, rồi tái sử dụng cho mọi màn hình Provider/Admin.
- Giao diện Admin/Provider ưu tiên bảng + dialog đơn giản, dành công sức làm đẹp cho phần Customer (trang chủ, danh sách, chi tiết, đặt lịch) vì đó là phần gây ấn tượng khi demo.
- Một `ApiError` handler chung để hiện thông báo tiếng Việt theo `code` lỗi (mục 7), không viết xử lý lỗi riêng từng trang.

### 12.3 Kế hoạch theo tuần

| Tuần | Mục tiêu | Việc chính | Cổng chất lượng (cuối tuần) |
|------|----------|------------|-----------------------------|
| **1** | Nền tảng + đăng nhập | S0 (cài đặt, DB, migration, seed Admin/danh mục/khu vực, README) · AU-01/02/03 backend · trang đăng nhập/đăng ký | Swagger chạy; đăng ký/đăng nhập 3 vai trò; AU-1…AU-4, AU-6 qua; commit sạch; chốt phiên bản công nghệ vào `DECISIONS.md` |
| **2** | Hồ sơ Provider + layout | AU-05 · PR-01 · PR-02 · CT-01 · 4 layout theo vai trò, router guard, component bảng/dialog dùng chung | PR-1…PR-5 qua; demo bước 1–3 |
| **3** | Dịch vụ (phía Provider/Admin) | SV-01 · SV-02 · SV-03 · SV-04 (gồm `ServiceAreas`) | SV-1…SV-4, SV-7, SV-8 qua |
| **4** | Dịch vụ (phía Customer) | SV-05 · SV-06 · PR-03 (thẻ Provider) · trang chủ. **Bắt đầu báo cáo** (use case, ERD) | SE-1…SE-6, SV-5, SV-6; demo bước 4–5. **Checkpoint 1** (xem 12.4) |
| **5** | Đặt đơn | BK-01 (quote + create + trùng lịch) · BK-02 · BK-03 · hạn phản hồi | BK-1…BK-12 qua; CN-1…CN-4, CN-6 qua |
| **6** | Xử lý đơn | BK-04 · BK-05 · BK-06 · BK-08 · BK-07 (Expired) · **unit test máy trạng thái (bảng 5.1)** | PV-1…PV-9, CN-5, JB-1, JB-2 qua; demo bước 6–9. **Checkpoint 2: lõi hoàn thành** |
| **7** | Đánh giá + quản trị + bảo mật | RV-01…03 · AD-01 · BK-09 (xem) · **quét IDOR toàn bộ (9.3)** · (nếu dư: AD-02) · **Chốt phạm vi (feature freeze) cuối tuần** | RV-1…RV-7; AD-1, AD-2, AD-4; 100% bảng 9.3; demo bước 10–12 |
| **8** | Hoàn thiện, báo cáo, demo | Responsive 360 px, loading/lỗi mọi form, kiểm tra hiệu năng (9.2), dữ liệu demo đẹp (ảnh, tên thật), hoàn thành báo cáo, tập demo 2 lần | Đạt 9.2; chạy trơn kịch bản 9.6 hai lần liên tiếp; nộp. **Không thêm chức năng mới trong tuần này** |

**Báo cáo song song (mỗi tuần 1–2 giờ, đừng dồn):** T4 use case + ERD · T5 sơ đồ trạng thái (mục 5.1) · T6 sequence luồng đặt đơn · T7 chụp ảnh màn hình khi mỗi lát xong · T8 viết nốt, kiểm tra.

**Nhịp làm việc đề xuất:** Thứ 2 chốt việc tuần và đưa cho AI đúng 1 lát (đính kèm `DECISIONS.md` + bảng 5.1 + AC liên quan). Thứ 3–5 xây theo từng chức năng nhỏ, mỗi chức năng một commit. Thứ 6 chạy lại AC của tuần, tick vào checklist, sửa lỗi, commit/tag cuối tuần. Cuối mỗi ngày ghi 3 dòng "đã làm / đang kẹt / ngày mai".

### 12.4 Checkpoint và thứ tự cắt giảm

**Checkpoint 1 (cuối tuần 4):** mục tiêu là hết S3 (Customer xem được dịch vụ đã duyệt). Nếu trễ **> 3 ngày** → áp dụng cắt giảm mức 1.
**Checkpoint 2 (cuối tuần 6):** mục tiêu là luồng đặt → xử lý đơn chạy trọn vẹn. Nếu chưa → áp dụng cắt giảm mức 2 và dừng mọi chức năng không thuộc luồng đặt đơn.

| Mức | Cắt (theo thứ tự) |
|-----|-------------------|
| 1 | Bộ lọc nâng cao (giữ `q`, danh mục, khu vực) · giới hạn ảnh còn 3 · PR-03 chỉ hiện tên + điểm · bỏ `Quantity` min/max (chỉ kiểm tra > 0) |
| 2 | BK-07 (Expired) → dùng cách kiểm tra khi đọc dữ liệu (đơn quá `ExpiresAt` hiển thị là `Expired`) · BK-09 · AD-01 (chỉ khoá/mở qua Swagger) |
| 3 | RV-03 (Admin ẩn đánh giá) · `BankInfo` · `PricingType` chỉ còn `Fixed` và `PerHour` |

**Tuyệt đối không cắt** (đây là phần chấm điểm nặng và là lõi nghiệp vụ): kiểm tra quyền sở hữu/IDOR, máy trạng thái đơn, tính giá phía server và snapshot, kiểm tra trùng lịch, băm mật khẩu, duyệt Provider/dịch vụ trước khi hiển thị công khai.

### 12.5 Rủi ro tiến độ

| Rủi ro | Dấu hiệu | Cách xử lý |
|--------|----------|------------|
| Kẹt cài đặt/môi trường (SQL Server, .NET, Node) ở tuần 1 | Quá 2 ngày chưa chạy được Swagger | Dùng SQL Server LocalDB hoặc Express; ghi lại lệnh; không tối ưu sớm |
| Phình phạm vi (muốn "thêm một chút") | Xuất hiện việc không có trong mục 12.2 | Ghi vào danh sách "sau MVP", không làm trước feature freeze |
| AI sinh code lệch thiết kế | Tên bảng/cột/API khác tài liệu | Đưa `DECISIONS.md` mỗi phiên; yêu cầu AI chỉ làm một chức năng nhỏ; tự chạy AC trước khi chuyển tiếp |
| Lỗi tích hợp muộn | Frontend gọi API sai hợp đồng | Làm theo lát dọc; dùng Swagger làm hợp đồng; Provider/Admin dùng bảng chung |
| Mất thời gian vì ốm/việc khác | Trễ > 3 ngày | Áp dụng bảng cắt giảm, không kéo dài tuần 8 |
| Báo cáo dồn cuối | Tuần 7 chưa có sơ đồ nào | Thực hiện lịch báo cáo song song ở 12.3 |
