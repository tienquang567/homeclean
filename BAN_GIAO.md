# Bàn giao dự án HomeClean

Cập nhật: **2026-12-16**. File này dành cho người (hoặc AI) nhận làm tiếp dự án và chưa biết gì về nó. Đọc hết file này là đủ để bắt đầu; mục 9 chỉ chỗ xem chi tiết.

## 1. Tóm tắt

- **Dự án:** đồ án tốt nghiệp, một người làm. Website đặt dịch vụ dọn dẹp tại nhà ở Hà Nội, hoạt động kiểu Grab.
- **Cách hoạt động:** khách đặt lịch theo giá niêm yết → nhân viên đã được duyệt tự nhận việc, ai nhận trước được trước → làm xong, HomeClean thu 5% hoa hồng.
- **Công nghệ:** ASP.NET Core 9, EF Core 9, SQL Server Express, Vue 3, Vite, Vuetify 3.
- **Đang ở đâu:** phần mềm đã đủ chức năng. Còn lại chủ yếu là thử bằng tay, báo cáo và tập demo.
- **Kiểm tra gần nhất (2026-12-16):** 235/235 test backend đạt, giao diện build được.

## 2. Cảnh báo trước khi nhận

1. **Toàn bộ code đã commit trên nhánh `main` (2026-12-16).** Chạy `git remote -v`: có địa chỉ GitHub thì lấy code bằng `git clone`; trống nghĩa là code mới chỉ nằm trên máy chủ dự án, phải chép cả thư mục kèm `.git`.
2. **Mật khẩu và khoá không nằm trong thư mục dự án.** Chúng ở user-secrets trên máy cũ. Máy mới tự đặt lại theo `README.md`, bước 1.
3. **Dữ liệu không nằm trong thư mục dự án.** Database `HomeCleaning` ở SQL Server của máy cũ. Máy mới tạo database trống rồi nạp dữ liệu demo bằng `--seed-demo`.

Chép dự án ra một thư mục gọn để gửi đi (chạy trong PowerShell, bỏ các thư mục tự sinh ra lại được):

```powershell
robocopy D:\Do_An D:\HomeClean_ban_giao /E /XD node_modules bin obj dist .vs /XF appsettings.Development.json
```

## 3. Chạy thử trên máy mới

Cần .NET SDK 9 (từ 9.0.306), Node.js 20.19 trở lên và SQL Server với instance `.\SQLEXPRESS`. Làm đúng thứ tự trong `README.md`, mục "Cài đặt lần đầu": đặt khoá → tạo database → nạp dữ liệu demo → `npm install`.

Chạy xong:

| Địa chỉ | Là gì |
|---|---|
| http://localhost:5173 | Website |
| http://localhost:5073/swagger | Danh sách API |

Tài khoản demo: `khach1` đến `khach3`, `nhanvien1` đến `nhanvien4`, đuôi `@demo.local`, chung mật khẩu `Seed:DemoPassword` do bạn tự đặt. Mỗi tài khoản dùng để thử gì: xem `README.md`.

## 4. Đã làm được gì

| Nhóm | Chức năng |
|---|---|
| Tài khoản | Đăng ký (khách hoặc nhân viên), đăng nhập, sửa hồ sơ, đổi mật khẩu |
| Khách | Xem và tìm dịch vụ; đặt lịch, tính tiền trước; ghim nhà trên bản đồ; theo dõi, huỷ đơn; đánh giá nhân viên |
| Nhân viên | Khai hồ sơ, khu vực, nơi xuất phát; xem việc mới (gần trước, dạng danh sách hoặc bản đồ); nhận, bỏ nhận, bắt đầu, hoàn thành, thu tiền; xem ví, xin nạp/rút; xem đánh giá |
| Admin | Duyệt, tạm ngưng nhân viên; quản lý danh mục, dịch vụ, người dùng; xem, huỷ đơn; ẩn đánh giá; xác nhận chuyển khoản; duyệt nạp/rút; xem hoa hồng; xem nhân viên gần nhất của đơn chưa ai nhận |
| Hệ thống | Đơn không ai nhận tự hết hạn; hai người nhận cùng lúc chỉ một người được; mỗi vai trò chỉ dùng được phần của mình |

Giao diện đã rà ở cỡ điện thoại, máy tính bảng và máy tính bằng trình duyệt giả lập.

## 5. Quy tắc nghiệp vụ phải nhớ

- **Trạng thái đơn:** `Pending` (đang tìm người) → `Confirmed` (đã có người nhận) → `InProgress` → `Completed`. Nhánh khác: `Cancelled`, `Expired`.
- **Đặt lịch:** từ 06:00 đến 21:00, trước ít nhất 3 giờ, tối đa 30 ngày, mỗi khách tối đa 5 đơn đang chờ.
- **Huỷ hoặc bỏ nhận:** đơn đã có người nhận thì khách huỷ hoặc nhân viên bỏ nhận phải trước giờ hẹn ít nhất 4 giờ.
- **Tiền, ví dụ đơn 200.000 đ:**
  - Tiền mặt: nhân viên cầm đủ 200.000 đ, ví bị trừ 10.000 đ khi hoàn thành.
  - Chuyển khoản: khách trả cho HomeClean; Admin xác nhận đã nhận tiền thì ví nhân viên được cộng 190.000 đ.
- **Nợ ví:** nhân viên nợ từ 1.000.000 đ thì không nhận được việc mới. Việc đã nhận vẫn làm tiếp.
- **Riêng tư:** chưa nhận việc thì nhân viên không thấy địa chỉ, số điện thoại của khách, chỉ thấy vùng gần đúng (lệch tối đa khoảng 400 m).
- **Gợi ý gần nhất chỉ là gợi ý.** Hệ thống không tự giao việc, Admin không phân công.

## 6. Việc còn lại

Làm theo thứ tự này:

- [ ] **Thử bằng tay toàn bộ luồng.** Đến nay chủ yếu mới thử bằng test tự động và trình duyệt giả lập.
- [ ] **Thử trên điện thoại thật.**
- [ ] **Thử nút "Dùng vị trí hiện tại"** ở bản đồ. Nút này chỉ chạy trên `localhost` hoặc trang có https.
- [ ] **Đưa code lên GitHub** nếu `git remote -v` còn trống (nên để kho riêng tư). Code đã commit trên máy ngày 2026-12-16.
- [ ] **Viết báo cáo.** Đang chờ mẫu của trường.
- [ ] **Viết kịch bản demo chi tiết và tập demo.** Đã có khung 12 bước ở `Thiet_ke_v3_mo_hinh_dieu_phoi.md`, mục 10; khung này chưa có bước bản đồ. Nạp lại dữ liệu ngay trước buổi demo vì đơn đang chờ hết hạn sau tối đa 24 giờ.
- [ ] Thay số tài khoản mẫu ở `Wallet:PlatformBankInfo` trong `backend/HomeCleaning.Api/appsettings.json`.

Ý tưởng thêm nếu dư thời gian, chưa được chốt làm: trang thống kê cho Admin, mã VietQR khi chuyển khoản, thông báo trong web, quên mật khẩu.

## 7. Chờ chủ dự án trả lời

- Giáo viên hướng dẫn đã đồng ý mô hình có vai trò Nhân viên chưa?
- Hạn nộp là ngày nào?
- Có nộp kèm file database (`.bak` hoặc `.sql`) không?
- Trên máy cũ, có nạp lại dữ liệu demo bằng `--seed-demo --reset` không? Dữ liệu demo hiện tại chưa có vị trí trên bản đồ và ví đang trống. Lệnh này **xoá mọi đơn của `khach1`, `khach2`, `khach3`**, nên phải hỏi trước.
- Hai điểm đang làm theo cách tạm chọn: không có trang đánh giá công khai, và khách nhìn thấy lý do nhân viên bỏ nhận. Có giữ không?

Trên máy cũ, database đã cập nhật đủ. Backend đang chạy ở đó vẫn là bản cũ: cần Shift+F5 rồi F5 trong Visual Studio mới có phần bản đồ và giới hạn nợ.

## 8. Muốn sửa code thì vào đâu

```text
backend/
  HomeCleaning.Core             Bảng dữ liệu, enum
  HomeCleaning.Application      Nghiệp vụ, sửa nhiều nhất ở đây
  HomeCleaning.Infrastructure   Database, migration, dữ liệu demo
  HomeCleaning.Api              API (Controllers), appsettings.json
  HomeCleaning.Tests            Test tự động
frontend/home-cleaning-client/src
  views/                        Các trang, chia theo customer, worker, admin
  components/                   Thành phần dùng chung, bản đồ ở components/map
  services/                     Gọi API
  utils/                        Nhãn chữ, thông báo lỗi, menu theo vai trò
```

| Muốn sửa | Mở file (trong `HomeCleaning.Application` nếu không ghi khác) |
|---|---|
| Đổi trạng thái đơn | `Bookings/BookingStateMachine.cs`, **nơi duy nhất** được đổi trạng thái |
| Tính giá, giờ, hạn huỷ | `Bookings/BookingRules.cs` |
| Khách đặt, huỷ đơn | `Bookings/CustomerBookingService.cs` |
| Nhân viên nhận và làm việc | `Bookings/WorkerJobService.cs` |
| Nhân viên gần nhất, khoảng cách | `Bookings/NearbyWorkerService.cs`, `Common/GeoRules.cs` |
| Hoa hồng, ví | `Wallet/WalletRules.cs`, `Wallet/WalletService.cs`, `Wallet/AdminWalletService.cs` |
| Các con số cấu hình | `backend/HomeCleaning.Api/appsettings.json`, mục `Booking` và `Wallet` |
| Dữ liệu demo | `HomeCleaning.Infrastructure/Data/DemoSeeder.cs` |

Quy tắc khi làm tiếp:

1. Muốn đổi nghiệp vụ hoặc thêm chức năng: ghi quyết định vào `DECISIONS.md` **trước** khi viết code. Số tiếp theo là **D58**.
2. Không tin giá tiền, vai trò, mã khách hay mã nhân viên do trình duyệt gửi lên; server tự tính và tự lấy.
3. Đổi bảng dữ liệu thì tạo migration mới, không sửa migration cũ.
4. Thêm API cần đăng nhập thì thêm vào `HomeCleaning.Tests/Security/AuthorizationMatrixTests.cs`, nếu không test sẽ báo lỗi.
5. Sửa xong chạy `dotnet test HomeCleaning.Tests` (trong `backend`) và `npm run build` (trong thư mục giao diện). Test dùng database riêng, không đụng dữ liệu thật.
6. Chú thích trong code viết tiếng Việt không dấu; chữ hiện trên web viết có dấu.
7. Không đưa mật khẩu hay khoá vào Git.

## 9. Đọc thêm khi cần

| Cần gì | Mở file |
|---|---|
| Cài đặt, chạy, lỗi hay gặp | `README.md` |
| Chức năng, luồng, dữ liệu, API, tiêu chí nghiệm thu | `Thiet_ke_v3_mo_hinh_dieu_phoi.md` |
| Vì sao làm như vậy (D01–D57) | `DECISIONS.md` |
| Nhật ký, bản đồ code chi tiết, lỗi kỹ thuật đã gặp | `PROGRESS.md` |
| Việc đang làm dở, dùng khi mở chat mới với AI | `TIEP_TUC.md` |
| Thiết kế cũ, chỉ để tham khảo | `Thiet_ke_chuc_nang_luong_tieu_chi_v2.md`; khác với v3 thì theo v3 |

## 10. Giao cho AI làm tiếp

Mở thư mục dự án rồi dán:

```text
Đọc BAN_GIAO.md và TIEP_TUC.md rồi làm tiếp việc đầu tiên chưa xong ở mục "Việc còn lại" của BAN_GIAO.md.
Trả lời bằng tiếng Việt đơn giản, mỗi lần một việc nhỏ, kèm cách kiểm tra.
Không commit, không push, không xoá dữ liệu khi tôi chưa đồng ý.
Xong việc thì cập nhật BAN_GIAO.md và TIEP_TUC.md.
```
