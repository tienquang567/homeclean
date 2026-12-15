# THIẾT KẾ v3 — MÔ HÌNH ĐIỀU PHỐI KIỂU GRAB (Khách hàng · Nhân viên · Admin)

> **Trạng thái:** đã chốt ngày 2026-12-13 (người dùng chọn "theo kiểu Grab"). Cập nhật 2026-12-16 cho khớp với hệ thống đang chạy: tên website HomeClean (D54), dịch vụ theo m² (D55), ví và hoa hồng (D56), địa chỉ API.
> **Quan hệ với v2:** file này **ghi đè** các mục 1, 3, 4, 5, 6, phần endpoint của 7, 8, 9.1 (AC liên quan Provider/dịch vụ/đơn), 10, 12 của `Thiet_ke_chuc_nang_luong_tieu_chi_v2.md`.
> Các phần **giữ nguyên từ v2**: quy ước API (tiền tố, phân trang, ProblemDetails + `code`, rate limit), yêu cầu phi chức năng, ma trận IDOR (đổi Provider → Nhân viên), thang điểm 9.4, Definition of Done, nhóm AC AU-*.
> **Rủi ro cần người dùng tự xác nhận:** tài liệu định hướng v1 từng **cấm** vai trò Employee. Nếu tài liệu đó do giáo viên hướng dẫn đưa ra, cần xin ý kiến và có thể phải đổi tên đề tài (bỏ chữ "Marketplace").

---

## 1. Ý tưởng

**Vấn đề:** Khách cần người dọn nhà nhanh, giá rõ ràng, không phải tự đi tìm và so sánh từng người. Người lao động tự do cần nguồn việc ổn định gần nơi mình ở.

**Giải pháp (giống Grab / bTaskee):**
- **Nền tảng (Admin)** định nghĩa dịch vụ và **đơn giá thống nhất**.
- **Khách** chỉ chọn dịch vụ, khu vực, giờ, số lượng → hệ thống tính tiền → đơn vào hàng chờ.
- **Nhân viên** (người làm tự do đã được duyệt) xem **danh sách việc mới** trong khu vực mình đăng ký và **bấm Nhận**; ai nhận trước được trước.
- Không ai nhận trước hạn → đơn **hết hạn** tự động.
- **Nền tảng thu 5% hoa hồng** trên mỗi đơn hoàn thành, ghi vào **ví** của nhân viên (D56).

**Điểm nhấn khi demo / bảo vệ:**
1. **Nhận việc đồng thời an toàn**: 2 nhân viên bấm "Nhận" cùng lúc → đúng 1 người thắng (kiểm soát đồng thời bằng RowVersion + test tự động).
2. **Lọc việc thông minh**: chỉ hiện việc đúng khu vực, không trùng lịch với việc đã nhận (đệm 30 phút).
3. **Máy trạng thái chặt** + job nền tự hết hạn đơn + bỏ nhận trả việc về hàng chờ.
4. **Bảo vệ thông tin khách**: chưa nhận việc thì nhân viên không thấy địa chỉ chi tiết và SĐT.
5. **Ví minh bạch**: mọi lần cộng/trừ đều có một dòng trong sổ ví, số dư là tổng các dòng; mỗi đơn chỉ được tính một lần kể cả khi bấm hai lần cùng lúc.

**Không làm (nói rõ trong báo cáo):** theo dõi vị trí liên tục, hệ thống tự giao việc cho người gần nhất (chỉ **gợi ý**, D57), khoảng cách theo đường đi thật (dùng đường chim bay), giá theo giờ cao điểm, thông báo realtime (thay bằng trang tự làm mới 20 giây), cổng thanh toán online (tiền chuyển khoản, nạp và rút do Admin xác nhận bằng tay).

---

## 2. Vai trò và ma trận quyền (vẫn đúng 3 vai trò)

| Chức năng | Khách (`Customer`) | Nhân viên (`Worker`) | Admin |
|---|:--:|:--:|:--:|
| Xem danh mục, dịch vụ, giá (công khai) | ✅ | ✅ | ✅ |
| Đặt đơn, xem/huỷ đơn của mình, đánh giá | ✅ | – | – |
| Hồ sơ nhân viên + khu vực làm việc | – | ✅ (của mình) | xem |
| Danh sách việc mới, nhận việc | – | ✅ (khi `Approved`) | – |
| Bắt đầu / hoàn thành / đánh dấu đã thu tiền mặt / bỏ nhận | – | ✅ (việc của mình) | – |
| Xem ví, gửi yêu cầu nạp/rút | – | ✅ (của mình) | – |
| Xác nhận đã nhận chuyển khoản, duyệt nạp/rút, xem hoa hồng và mọi ví | – | – | ✅ |
| Quản lý danh mục, dịch vụ, đơn giá | – | – | ✅ |
| Duyệt / từ chối / tạm ngưng nhân viên | – | – | ✅ |
| Quản lý người dùng, xem/huỷ mọi đơn, ẩn đánh giá | – | – | ✅ |

Tên hiển thị: **"Nhân viên"**. Tên trong code/DB: `Worker` (`UserRole.Worker`, bảng `WorkerProfiles`).

---

## 3. Danh mục chức năng (MoSCoW)

| ID | Chức năng | Vai trò | Ưu tiên |
|---|---|---|---|
| AU-01…05 | Đăng ký (Khách / Nhân viên), đăng nhập JWT, hồ sơ cá nhân, đổi mật khẩu | Tất cả | Must (✅ đã làm) |
| **WK-01** | Hồ sơ nhân viên: giới thiệu, kinh nghiệm, thông tin nhận tiền; **chọn khu vực làm việc** (≥ 1) | Nhân viên | Must |
| **WK-02** | Admin duyệt / từ chối (kèm lý do) / tạm ngưng / mở lại nhân viên | Admin | Must |
| **WK-03** | **Danh sách việc mới**: đơn `Pending` chưa hết hạn, trong khu vực của mình, không trùng lịch; tự làm mới 20 giây | Nhân viên | Must |
| **WK-04** | **Nhận việc** (ai trước được trước) | Nhân viên | Must |
| **WK-05** | **Việc của tôi**: lịch đã nhận; Bắt đầu → Hoàn thành → Đã thu tiền (đơn tiền mặt) | Nhân viên | Must |
| **WK-06** | **Bỏ nhận** (trả việc về hàng chờ, chỉ khi còn ≥ 4 giờ) | Nhân viên | Should |
| CT-01 | Admin quản lý danh mục | Admin | Must |
| **SV-01** | Admin quản lý dịch vụ: tên, mô tả, danh mục, kiểu giá, đơn giá, thời lượng, min/max số lượng, 1 ảnh, bật/tắt | Admin | Must |
| SV-05 | Danh sách dịch vụ công khai + lọc theo danh mục, từ khoá | Tất cả | Must |
| SV-06 | Chi tiết dịch vụ (giá, cách tính, thời lượng) | Tất cả | Must |
| BK-01 | Đặt đơn: `POST /bookings/quote` (tính thử) + `POST /bookings` | Khách | Must |
| BK-02 | Khách xem danh sách / chi tiết / lịch sử trạng thái đơn; thấy tên + SĐT nhân viên khi đã có người nhận | Khách | Must |
| BK-03 | Khách huỷ đơn (Pending: bất kỳ lúc nào; Confirmed: trước giờ bắt đầu ≥ 4 giờ) | Khách | Must |
| BK-07 | Job nền: `Pending` quá `ExpiresAt` → `Expired` | Hệ thống | Must |
| BK-09 | Admin xem mọi đơn; huỷ cưỡng chế (kèm lý do) | Admin | Must (xem) / Should (huỷ) |
| RV-01…03 | Khách đánh giá **nhân viên** sau khi hoàn thành (≤ 14 ngày); Admin ẩn/hiện đánh giá | Khách / Admin | Must |
| **VI-01** | Hoa hồng 5%: đơn tiền mặt trừ ví lúc hoàn thành; đơn chuyển khoản cộng 95% khi Admin xác nhận đã nhận tiền (D56) | Hệ thống / Admin | Thêm 2026-12-15 |
| **VI-02** | Ví của nhân viên: số dư, lịch sử, gửi yêu cầu nạp/rút | Nhân viên | Thêm 2026-12-15 |
| **VI-03** | Admin xem hoa hồng, ví từng nhân viên; duyệt/từ chối nạp, rút | Admin | Thêm 2026-12-15 |
| **VI-04** | Nợ ví từ 1.000.000 đ thì không nhận được việc mới (D57) | Hệ thống | Thêm 2026-12-16 |
| **VT-01** | Ghim vị trí trên bản đồ: nhà khách khi đặt lịch, nơi xuất phát của nhân viên (không bắt buộc, D57) | Khách, Nhân viên | Thêm 2026-12-16 |
| **VT-02** | Việc mới xếp gần trước, xem dạng bản đồ với vị trí làm mờ; nhận việc xong thấy vị trí đúng và nút chỉ đường | Nhân viên | Thêm 2026-12-16 |
| **VT-03** | Gợi ý nhân viên gần nhất: khách thấy số người gần nhà, Admin thấy 5 người gần nhất của đơn chưa ai nhận | Khách, Admin | Thêm 2026-12-16 |
| AD-01 | Admin quản lý người dùng (xem, khoá/mở) | Admin | Must |
| AD-02 | Thống kê tổng quan | Admin | Could |
| AU-04 | Khoá tài khoản sau 5 lần sai | Tất cả | Should (đang dùng rate limit) |

**Bỏ so với v2:** Provider tự tạo/sửa dịch vụ (SV-01 cũ), ảnh nhiều tấm (SV-02), Provider ẩn/hiện dịch vụ (SV-03), Admin duyệt dịch vụ (SV-04), trang công khai của Provider (PR-03), Provider xác nhận/từ chối đơn (BK-04/05), trạng thái `Rejected` của đơn, khu vực phục vụ theo dịch vụ (`ServiceAreas`).

---

## 4. Máy trạng thái đơn (nguồn sự thật — code và test phải khớp)

```mermaid
stateDiagram-v2
    [*] --> Pending: Khách tạo đơn
    Pending --> Confirmed: Nhân viên nhận (ai trước được trước)
    Pending --> Cancelled: Khách huỷ / Admin huỷ
    Pending --> Expired: Hết hạn (job nền)
    Confirmed --> Pending: Nhân viên bỏ nhận (≥ 4h trước giờ hẹn)
    Confirmed --> Cancelled: Khách huỷ (≥ 4h) / Admin huỷ
    Confirmed --> InProgress: Nhân viên bắt đầu
    InProgress --> Completed: Nhân viên hoàn thành
    Completed --> [*]
    Cancelled --> [*]
    Expired --> [*]
```

| Từ | Hành động | Ai | Đến | Điều kiện / tác động |
|---|---|---|---|---|
| (mới) | Tạo | Khách | `Pending` | Dịch vụ `IsActive`; khu vực hợp lệ; số lượng trong [Min, Max]; giờ bắt đầu ≥ hiện tại + 3h, ≤ 30 ngày, trong 06:00–21:00 và kết thúc ≤ 21:00 (giờ VN); khách có < 5 đơn `Pending`. Server tính giá; `ExpiresAt = min(CreatedAt + 24h, ScheduledStart − 1h)` |
| `Pending` | **Nhận** | Nhân viên | `Confirmed` | Nhân viên `Approved` + tài khoản `IsActive`; đơn thuộc khu vực của nhân viên; chưa hết hạn; **không trùng lịch** với đơn `Confirmed`/`InProgress` của chính nhân viên (đệm 30 phút). Ghi `WorkerId`, `AcceptedAt`. **Chỉ 1 người thắng** nhờ RowVersion, người thua → 409 `BOOKING_ALREADY_TAKEN` |
| `Pending` | Huỷ | Khách | `Cancelled` | Bất kỳ lúc nào trước giờ hẹn. `CancelledBy=Customer` |
| `Pending` | Hết hạn | Hệ thống | `Expired` | `now ≥ ExpiresAt` (job 5 phút/lần). `CancelledBy=System` không đặt (Expired là trạng thái riêng) |
| `Confirmed` | **Bỏ nhận** | Nhân viên (người đã nhận) | `Pending` | Còn ≥ `CancelCutoffHours` (4h) trước giờ hẹn. `WorkerId = null`, `AcceptedAt = null`, `ExpiresAt = min(now + 24h, ScheduledStart − 1h)`, `CancelledByWorkerCount + 1`. Dưới 4h → 409 `BOOKING_CANCEL_TOO_LATE` (liên hệ Admin) |
| `Confirmed` | Huỷ | Khách | `Cancelled` | Còn ≥ 4h trước giờ hẹn, nếu không → 409 `BOOKING_CANCEL_TOO_LATE` |
| `Confirmed` | Bắt đầu | Nhân viên (người đã nhận) | `InProgress` | `now ≥ ScheduledStart − 30 phút` |
| `InProgress` | Hoàn thành | Nhân viên (người đã nhận) | `Completed` | Ghi `CompletedAt`; `CompletedCount + 1`. Đơn tiền mặt: trừ hoa hồng 5% vào ví trong cùng lần lưu |
| `Pending`/`Confirmed` | Huỷ cưỡng chế | Admin | `Cancelled` | Bắt buộc lý do. `CancelledBy=Admin` |
| `Completed` | Đã thu tiền | Nhân viên | (giữ `Completed`) | Chỉ đơn tiền mặt. `PaymentStatus = Paid`, `PaidAt` |
| `Completed` | Đã nhận chuyển khoản | Admin | (giữ `Completed`) | Chỉ đơn chuyển khoản chưa thanh toán. `PaymentStatus = Paid`, `PaidAt`, cộng 95% vào ví nhân viên |

Mọi chuyển trạng thái: đi qua **một** service duy nhất, ghi `BookingStatusHistories`, trong **một** transaction. Chuyển không hợp lệ → 409 `BOOKING_INVALID_TRANSITION`.

---

## 5. Mô hình dữ liệu v3

| Bảng | Thay đổi so với v2 |
|---|---|
| `Users` | `Role` ∈ {`Customer`, `Worker`, `Admin`} |
| `WorkerProfiles` (thay `ProviderProfiles`) | PK = `UserId`. `Introduction`, `ExperienceYears`, `BankInfo`, `ApprovalStatus` (Pending/Approved/Rejected/Suspended), `AdminNote`, `ApprovedAt`, `CompletedCount`, `CancelledByWorkerCount`, **`AvgRating`, `ReviewCount`** (chuyển từ Service sang), `BaseLatitude`, `BaseLongitude` (có thể trống, D57) |
| **`WorkerAreas`** (mới, thay `ServiceAreas`) | PK (`WorkerId`, `DistrictId`). Khu vực nhân viên nhận việc |
| `Services` | **Bỏ** `ProviderId`, `ApprovalStatus`, `AdminNote`, `ApprovedAt`, `AvgRating`, `ReviewCount`. `IsVisible` → `IsActive`. Thêm `ImageUrl` (1 ảnh do Admin tải lên). Dịch vụ áp dụng cho mọi khu vực trong bảng `Districts` |
| `ServiceImages`, `ServiceAreas` | **Xoá** |
| `Bookings` | `ProviderId` → **`WorkerId` (nullable**, null khi chưa có người nhận). Thêm `AcceptedAt`; `Latitude`, `Longitude` (có thể trống, D57). Bỏ `RejectReason`. Index cho danh sách việc: (`Status`, `DistrictId`, `ScheduledStart`); lịch nhân viên: (`WorkerId`, `ScheduledStart`, `Status`) |
| `BookingStatus` | `Pending, Confirmed, InProgress, Completed, Cancelled, Expired` (bỏ `Rejected`) |
| `CancelledBy` | `Customer, Worker, Admin, System` |
| `WalletTransactions`, `WalletRequests` (D56) | Sổ ví nhân viên (chỉ thêm, số dư = tổng `Amount`) và yêu cầu nạp/rút chờ Admin duyệt. Hoa hồng 5% mỗi đơn |
| `Reviews`, `BookingStatusHistories`, `Districts`, `Categories` | Giữ nguyên. Đánh giá cập nhật `WorkerProfiles.AvgRating/ReviewCount` trong cùng transaction |

---

## 6. API v3 (tiền tố `/api/v1`)

| Nhóm | Endpoint | Ai |
|---|---|---|
| Tài khoản | `POST /auth/register` (`accountType`: `Customer` \| `Worker`), `POST /auth/login` | Tất cả |
| Tài khoản | `GET /auth/me`, `POST /auth/change-password`, `PUT /users/me` | Đã đăng nhập |
| Công khai | `GET /categories`, `GET /districts`, `GET /services?q=&categoryId=&page=&pageSize=`, `GET /services/{id}`, `GET /health`, `GET /health/db` | Tất cả |
| Đơn của khách | `POST /bookings/quote`, `GET /bookings/nearby-workers`, `POST /bookings`, `GET /bookings`, `GET /bookings/{id}`, `GET /bookings/{id}/history`, `PATCH /bookings/{id}/cancel`, `POST /bookings/{id}/review` | Khách |
| Việc mới | `GET /jobs?districtId=&sort=Distance\|Time`, `POST /jobs/{id}/accept` | Nhân viên |
| Việc của tôi | `GET /workers/me/bookings?status=`, `GET /workers/me/bookings/{id}`, `PATCH /workers/me/bookings/{id}/start \| complete \| paid \| release` | Nhân viên |
| Hồ sơ nhân viên | `GET`, `PUT /workers/me/profile` (kèm `districtIds`), `GET /workers/me/reviews` | Nhân viên |
| Ví | `GET /workers/me/wallet`, `GET /workers/me/wallet/transactions`, `GET`, `POST /workers/me/wallet/requests` | Nhân viên |
| Admin: danh mục, dịch vụ | `GET`, `POST /admin/categories`, `PUT /admin/categories/{id}`, `GET`, `POST /admin/services`, `GET`, `PUT /admin/services/{id}`, `POST`, `DELETE /admin/services/{id}/image` | Admin |
| Admin: nhân viên, người dùng | `GET /admin/workers?status=`, `GET /admin/workers/{id}`, `PATCH /admin/workers/{id}/approve \| reject \| suspend \| reactivate`, `GET /admin/users`, `GET /admin/users/{id}`, `PATCH /admin/users/{id}/lock \| unlock` | Admin |
| Admin: đơn, đánh giá | `GET /admin/bookings`, `GET /admin/bookings/{id}`, `GET /admin/bookings/{id}/nearest-workers`, `PATCH /admin/bookings/{id}/cancel \| confirm-transfer`, `GET /admin/reviews`, `PATCH /admin/reviews/{id}/visibility` | Admin |
| Admin: ví | `GET /admin/wallet`, `GET /admin/wallet/workers`, `GET /admin/wallet/transactions`, `GET /admin/wallet/requests?status=`, `PATCH /admin/wallet/requests/{id}/approve \| reject` | Admin |

**Mã lỗi mới:** `WORKER_NOT_APPROVED` (403, thay `PROVIDER_NOT_APPROVED`), `BOOKING_ALREADY_TAKEN` (409), `BOOKING_LIMIT_REACHED` (409, khách đã có 5 đơn `Pending`), `WORKER_PROFILE_INCOMPLETE` (409, duyệt hồ sơ chưa đủ), `WORKER_INVALID_TRANSITION` (409, chuyển trạng thái duyệt sai), `CATEGORY_NAME_EXISTS` (409, trùng tên danh mục); ví (409): `WALLET_REQUEST_PENDING`, `WALLET_INSUFFICIENT_BALANCE`, `WALLET_BANK_INFO_REQUIRED`, `WALLET_REQUEST_PROCESSED`. **Bỏ:** `BOOKING_OUTSIDE_AREA` (khu vực không hợp lệ → 400 `VALIDATION_FAILED`). Đơn ngoài khu vực nhân viên hoặc của người khác → **404** (không tiết lộ).

**Bảo vệ thông tin (thay D14):** danh sách việc mới chỉ trả: mã đơn, dịch vụ, khu vực, giờ, số lượng, tổng tiền, ghi chú. **Không** trả `AddressDetail`, `ContactName`, `ContactPhone` cho đến khi chính nhân viên đó đã nhận.

---

## 7. Luồng nghiệp vụ chính

- **F1 Đăng ký:** như v2, nhưng loại tài khoản là Khách hoặc Nhân viên. Nhân viên mới → `WorkerProfile(Pending)`, đăng nhập được nhưng chỉ thấy trang "Hồ sơ đang chờ duyệt" + form hoàn thiện hồ sơ.
- **F2 Duyệt nhân viên:** nhân viên điền hồ sơ + chọn khu vực → Admin xem danh sách `Pending` → Duyệt (`Approved`, `ApprovedAt`) hoặc Từ chối (bắt buộc lý do; nhân viên sửa hồ sơ → tự về `Pending`).
- **F3 Admin dựng danh mục:** tạo danh mục → tạo dịch vụ (kiểu giá, đơn giá, thời lượng, min/max, ảnh) → bật `IsActive`.
- **F4 Đặt đơn:** khách xem dịch vụ → chọn khu vực, địa chỉ, ngày giờ, số lượng → `quote` hiện tổng tiền + giờ kết thúc → xác nhận → `Pending`.
- **F5 Nhận việc:** nhân viên mở "Việc mới" (tự làm mới 20 giây) → xem việc phù hợp → bấm Nhận → thắng: chuyển sang "Việc của tôi", thấy địa chỉ + SĐT; thua: thông báo "Đơn đã có người nhận" và danh sách tự làm mới.
- **F6 Thực hiện:** đến giờ → Bắt đầu → Hoàn thành. Tiền mặt: nhân viên bấm Đã thu tiền. Chuyển khoản: khách chuyển cho HomeClean với nội dung là mã đơn → Admin xác nhận đã nhận.
- **F7 Bỏ nhận / huỷ / hết hạn:** theo bảng mục 4.
- **F8 Đánh giá:** khách đánh giá 1–5 sao + nhận xét cho đơn `Completed` trong 14 ngày → điểm trung bình của nhân viên cập nhật.
- **F9 Ví (D56), ví dụ đơn 200.000 đ:** tiền mặt → nhân viên cầm 200.000, ví −10.000 (ví được âm); chuyển khoản → HomeClean nhận 200.000, ví +190.000. Hoa hồng của Admin là 10.000 ở cả hai cách.
- **F10 Nạp / rút:** nhân viên gửi yêu cầu → Admin chuyển hoặc nhận tiền thật ở ngoài → Duyệt (số dư đổi) hoặc Từ chối kèm lý do (số dư giữ nguyên).
- **F11 Gợi ý gần nhất (D57):** khách ghim nhà → đơn `Pending` hiện trước với nhân viên ở gần (chỉ thấy vùng gần đúng, lệch tối đa khoảng 400 m) → nhân viên nhận → thấy vị trí đúng, bấm chỉ đường. Chưa ai nhận thì Admin mở đơn, xem 5 nhân viên gần nhất và gọi điện nhắc.

---

## 8. Tiêu chí nghiệm thu mới / thay đổi

**Đăng ký (sửa từ v2):**

| ID | Kịch bản | Kết quả mong đợi |
|---|---|---|
| AU-3 | `accountType` = `Admin`/`Provider`/số/rỗng, hoặc thêm `role` | 400 hoặc bị bỏ qua; không tạo được Admin |
| AU-4 | Đăng ký Nhân viên | Có `User(Worker)` + `WorkerProfile(Pending)`, cả hai hoặc không có gì |

**Hồ sơ và duyệt nhân viên (S2, D35):**

| ID | Kịch bản | Kết quả mong đợi |
|---|---|---|
| WP-1 | Nhân viên lưu hồ sơ thiếu khu vực / khu vực không tồn tại / giới thiệu < 20 ký tự | 400 `VALIDATION_FAILED` |
| WP-2 | Admin từ chối hoặc tạm ngưng không có lý do | 400 `VALIDATION_FAILED` |
| WP-3 | Admin duyệt hồ sơ chưa hoàn thiện | 409 `WORKER_PROFILE_INCOMPLETE`; hồ sơ đủ → `Approved` + `ApprovedAt` |
| WP-4 | Nhân viên `Rejected` sửa hồ sơ | Trạng thái → `Pending`, lý do cũ vẫn xem được tới khi Admin xử lý lại |
| WP-5 | Khách hoặc nhân viên gọi `/admin/workers` | 403 |
| WP-6 | Chuyển trạng thái sai (tạm ngưng hồ sơ `Pending`, duyệt hồ sơ đã `Approved`…) | 409 `WORKER_INVALID_TRANSITION` |
| WP-7 | Khách gọi `/workers/me/profile`; Admin thao tác trên id không phải nhân viên | 403; 404 |

**Danh mục + dịch vụ (S3, D37–D39):**

| ID | Kịch bản | Kết quả mong đợi |
|---|---|---|
| SV-1 | Admin tạo dịch vụ hợp lệ trong danh mục đang bật | 201; xuất hiện trong `GET /services` và `GET /services/{id}` |
| SV-2 | Giá ≤ 0 / lẻ thập phân; `Fixed` có Min/Max; `PerHour` thiếu Min/Max; Max < Min; danh mục không tồn tại; thời lượng < 15 phút (riêng `PerSqm` được từ 1 phút/m², D55) | 400 `VALIDATION_FAILED` |
| SV-3 | Tải file không phải ảnh nhưng đổi đuôi `.jpg` | 400 `FILE_INVALID` |
| SV-4 | Ảnh > 2 MB hoặc không gửi file | 400 `FILE_INVALID`; ảnh png hợp lệ → `imageUrl` `/uploads/services/<guid>.png` mở được; tải ảnh khác → file cũ bị xoá |
| SV-5 | Dịch vụ tắt, hoặc danh mục của nó tắt | Không có trong `GET /services`; `GET /services/{id}` → 404; Admin vẫn thấy ở `/admin/services` |
| SV-6 | Lọc `q`, `categoryId`; `pageSize` = 51 | Chỉ ra dịch vụ khớp; 400 với pageSize sai |
| SV-7 | Khách/nhân viên gọi `/admin/services`, `/admin/categories`; chưa đăng nhập | 403; 401 |
| SV-8 | Tạo/sửa danh mục trùng tên | 409 `CATEGORY_NAME_EXISTS` |

**Nhân viên:**

| ID | Kịch bản | Kết quả mong đợi |
|---|---|---|
| WK-1 | Nhân viên `Pending`/`Rejected`/`Suspended` gọi danh sách việc hoặc nhận việc | 403 `WORKER_NOT_APPROVED` |
| WK-2 | Danh sách việc mới | Chỉ đơn `Pending`, `ExpiresAt > now`, `DistrictId` ∈ khu vực của nhân viên, không trùng lịch (đệm 30') với việc đã nhận; **không** có địa chỉ chi tiết/SĐT |
| WK-3 | 2 nhân viên nhận cùng một đơn đồng thời | Đúng 1 người 200, người còn lại 409 `BOOKING_ALREADY_TAKEN`; DB `WorkerId` = người thắng; history có đúng 1 dòng `Pending → Confirmed` |
| WK-4 | Nhận đơn ngoài khu vực / đơn không tồn tại | 404. Nhận đơn trùng lịch với việc đã nhận → 409 `BOOKING_SLOT_CONFLICT` |
| WK-5 | Sau khi nhận | Nhân viên thấy địa chỉ + SĐT khách; khách thấy tên + SĐT nhân viên |
| WK-6 | Bỏ nhận khi còn ≥ 4h | Đơn về `Pending`, `WorkerId = null`, `ExpiresAt` tính lại, `CancelledByWorkerCount + 1`; < 4h → 409 `BOOKING_CANCEL_TOO_LATE` |
| WK-7 | Nhân viên gọi start/complete/paid/release trên việc của người khác | 404 |
| WK-8 | Bắt đầu sớm hơn `ScheduledStart − 30'`; hoàn thành khi chưa bắt đầu | 409 `BOOKING_INVALID_TRANSITION` |
| WK-9 | Hoàn thành rồi đánh dấu đã thu tiền | `Completed`, `CompletedAt`, `CompletedCount + 1`; sau đó `PaymentStatus = Paid`, `PaidAt`; đánh dấu lần 2 hoặc khi chưa hoàn thành → 409 `BOOKING_INVALID_TRANSITION`. Chỉ đơn tiền mặt; hoàn thành thì ví bị trừ 5%. Đơn chuyển khoản do Admin xác nhận, ví được cộng 95% (D56) |
| WK-10 | Nhân viên bị `Suspended` | Không xem/nhận việc mới (403), nhưng vẫn xem và làm nốt việc đã nhận (bắt đầu / hoàn thành / đã thu tiền) |

**Đơn của khách:**

| ID | Kịch bản | Kết quả mong đợi |
|---|---|---|
| BK-1 | Tạo đơn hợp lệ | 201, `Pending`, `WorkerId = null`, `TotalPrice = Price × Quantity` do server tính (bỏ qua giá client gửi lên) |
| BK-2 | Giờ < now + 3h, > 30 ngày, ngoài 06:00–21:00, kết thúc sau 21:00 | 400 `BOOKING_TIME_INVALID` |
| BK-3 | Số lượng ngoài [Min, Max]; Fixed mà Quantity ≠ 1 | 400 `BOOKING_QUANTITY_INVALID` |
| BK-4 | Dịch vụ `IsActive = false` | 409 `SERVICE_NOT_AVAILABLE` |
| BK-5 | Khách đã có 5 đơn `Pending` | 409 `BOOKING_LIMIT_REACHED` |
| BK-6 | Khách xem đơn của người khác | 404 |
| BK-7 | Huỷ `Confirmed` khi còn < 4h | 409 `BOOKING_CANCEL_TOO_LATE` |
| BK-8 | Job nền | `Pending` quá `ExpiresAt` → `Expired` + ghi history (người đổi = null) |
| BK-9 | `quote` với dữ liệu hợp lệ / sai giờ | 200 + tổng tiền, giờ kết thúc, hạn chờ nhận; **không** tạo đơn. Sai → cùng mã lỗi như tạo đơn (D40) |
| BK-10 | Gửi kèm `workerId`, `totalPrice`, `customerId` khi tạo đơn | Bị bỏ qua: `WorkerId = null`, giá do server tính, `CustomerId` lấy từ token |
| BK-11 | Đơn `Pending` (chưa ai nhận) | Khách **không** thấy thông tin nhân viên; khi đã có người nhận → thấy tên + SĐT (+ tài khoản **HomeClean** nếu chọn chuyển khoản, D56) |
| BK-12 | Giờ không rơi vào mốc 30 phút (vd 08:10) | 400 `BOOKING_TIME_INVALID` |

**Ví và hoa hồng (D56):**

| ID | Kịch bản | Kết quả mong đợi |
|---|---|---|
| VI-1 | Hoàn thành đơn tiền mặt 200.000 đ | Ví −10.000; bấm lại hoặc bấm "Đã thu tiền" không trừ thêm |
| VI-2 | Đơn chuyển khoản đã hoàn thành, nhân viên gọi `paid` | 409 `BOOKING_INVALID_TRANSITION`; số dư giữ nguyên |
| VI-3 | Admin xác nhận chuyển khoản, hai lần cùng lúc | Đúng một lần 200, lần kia 409; đơn `Paid`, ví +190.000 |
| VI-4 | Xác nhận đơn tiền mặt hoặc đơn chưa hoàn thành | 409 `BOOKING_INVALID_TRANSITION` |
| VI-5 | Rút khi chưa có tài khoản ngân hàng / quá số dư / đang có yêu cầu rút chờ duyệt | 409 `WALLET_BANK_INFO_REQUIRED` / `WALLET_INSUFFICIENT_BALANCE` / `WALLET_REQUEST_PENDING` |
| VI-6 | Admin duyệt yêu cầu rút, hai lần cùng lúc | Chỉ trừ ví một lần; lần kia 409 |
| VI-7 | Duyệt rút khi ví không còn đủ | 409 `WALLET_INSUFFICIENT_BALANCE`; số dư giữ nguyên |
| VI-8 | Từ chối không có lý do / có lý do | 400; 200 và nhân viên thấy lý do, số dư giữ nguyên |
| VI-9 | Số tiền < 50.000, > 100.000.000, có phần lẻ hoặc âm | 400 `VALIDATION_FAILED` |
| VI-10 | Số dư −999.999 / −1.000.000 rồi nhận việc | Nhận được / 409 `WALLET_DEBT_LIMIT`; nạp tiền xong nhận lại được; việc đã nhận vẫn làm tiếp |

**Vị trí và gợi ý (D57):**

| # | Tình huống | Kết quả mong đợi |
|---|---|---|
| VT-1 | Ghim thiếu một toạ độ, ghim ngoài Hà Nội | 400 `VALIDATION_FAILED`; không ghim vẫn đặt được |
| VT-2 | Nhân viên đã ghim nơi xuất phát xem việc mới | Gần trước, đơn chưa ghim xếp sau; `sort=Time` xếp theo giờ hẹn |
| VT-3 | Xem việc chưa nhận | Chỉ có toạ độ đã làm mờ; nhận xong mới có toạ độ đúng, khách huỷ thì ẩn lại |
| VT-4 | Admin xem nhân viên gần nhất | Không có người sai khu vực, trùng giờ, bị tạm ngưng hoặc nợ quá mức; đơn không còn `Pending` → danh sách rỗng |
| VT-5 | Khách xem nhân viên gần nhà | Chỉ có số lượng và khoảng cách gần đúng, không có tên, SĐT, toạ độ |

**Đánh giá:** RV-1…RV-7 như v2, nhưng điểm trung bình cập nhật trên **nhân viên** (tính lại từ các đánh giá đang hiện, D48). RV-2/RV-6 trả 409 `REVIEW_NOT_ALLOWED`. Không có trang đánh giá công khai vì khách không chọn nhân viên (D49): khách thấy điểm của nhân viên đã nhận đơn mình, nhân viên xem "Đánh giá của tôi", Admin xem/ẩn ở `/admin/reviews`.

---

## 9. Kế hoạch 8 tuần (thay mục 12.3 của v2)

| Tuần | Lát | Nội dung | Kết quả kiểm tra |
|---|---|---|---|
| 1 | S0 + S1 | Nền tảng + đăng nhập ✅; **chuyển sang mô hình v3** | AU-1…AU-6 qua (với `Worker`) |
| 2 | S2 | WK-01 hồ sơ + khu vực · WK-02 Admin duyệt · `GET /categories`, `/districts` · component bảng + dialog dùng chung | WK-1; demo bước 1–3 |
| 3 | S3 | CT-01, SV-01 Admin quản lý danh mục/dịch vụ (1 ảnh) · SV-05, SV-06 trang dịch vụ công khai | Khách xem được dịch vụ + giá |
| 4 | S4 | BK-01 quote + tạo đơn · BK-02 khách xem đơn · BK-03 huỷ — **Checkpoint 1** | BK-1…BK-7 |
| 5 | S5 | WK-03 việc mới · WK-04 nhận việc (test đồng thời) · WK-05 việc của tôi + start/complete/paid · unit test máy trạng thái | WK-2…WK-5, WK-7, WK-8 |
| 6 | S6 | WK-06 bỏ nhận · BK-07 job hết hạn · RV-01…03 đánh giá — **Checkpoint 2: trọn luồng** | WK-6, BK-8, RV-* |
| 7 | S7 | AD-01 người dùng · BK-09 Admin xem/huỷ đơn · quét IDOR · **feature freeze** | Ma trận IDOR |
| 8 | S8 | Hoàn thiện, responsive, dữ liệu demo (≥ 3 nhân viên, nhiều khu vực), báo cáo, tập demo | Kịch bản demo chạy 2 lần liền không lỗi |

**Thứ tự cắt khi trễ:** AD-02 → BK-09 huỷ cưỡng chế → WK-06 bỏ nhận → ảnh dịch vụ → bộ lọc từ khoá. **Không bao giờ cắt:** đặt đơn, nhận việc chống trùng, máy trạng thái, phân quyền/IDOR, đánh giá.

---

## 10. Kịch bản demo (12 bước)

1. Admin đăng nhập → tạo dịch vụ "Dọn nhà theo giờ – 80.000đ/giờ".
2. Đăng ký nhân viên A (khu vực Cầu Giấy, Đống Đa) và B (Cầu Giấy) → thấy "Đang chờ duyệt".
3. Admin duyệt A và B.
4. Khách đăng ký → đặt 3 giờ dọn nhà ở Cầu Giấy → thấy tổng 240.000đ → đơn "Đang tìm nhân viên".
5. A và B cùng mở "Việc mới" → cùng thấy đơn, **không** thấy địa chỉ/SĐT.
6. A và B bấm Nhận gần như cùng lúc → A thành công, B nhận thông báo "Đơn đã có người nhận".
7. Khách thấy đơn "Đã có nhân viên" + tên, SĐT của A.
8. Chuyển sang việc có sẵn trong dữ liệu demo: `nhanvien1` bắt đầu → hoàn thành → đánh dấu đã thu tiền mặt (đơn 160.000 đ). Mở "Ví của tôi" → thấy bị trừ 8.000 đ hoa hồng. *(Đơn vừa đặt ở bước 4 chưa bắt đầu được: phải đặt trước ít nhất 3 giờ, còn "Bắt đầu" chỉ mở 30 phút trước giờ hẹn.)*
9. `khach2` (chủ đơn đó) đánh giá 5 sao → điểm của `nhanvien1` cập nhật.
10. Admin mở "Ví và hoa hồng" → xác nhận một đơn chuyển khoản → ví nhân viên được cộng 95%.
11. Admin duyệt một yêu cầu rút tiền → số dư của nhân viên giảm đúng số đó.
12. Xem một đơn "Hết hạn" có sẵn trong dữ liệu demo (`khach3`): không ai nhận nên hệ thống tự chuyển.
