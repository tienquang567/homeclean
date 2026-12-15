# TIEP_TUC.md — Mở chat mới thì đọc file này trước

> File ngắn, chỉ ghi **đang ở đâu** và **làm gì tiếp**. Chi tiết nằm ở `PROGRESS.md`.
> Cập nhật lần cuối: **2026-12-16**, sau khi làm xong **bản đồ, gợi ý gần nhất và giới hạn nợ ví** (D57). Tên website: **HomeClean**.

## Câu dán vào chat mới

```text
Đọc d:\Do_An\TIEP_TUC.md rồi làm tiếp theo mục "Việc kế tiếp". Xong mỗi phần thì cập nhật lại file đó.
```

## 1. Đang ở đâu

- Đồ án: website đặt dịch vụ dọn dẹp tại nhà ở Hà Nội. Khách đặt đơn, nhân viên đã duyệt tự nhận việc, Admin quản lý.
- **Đã xong S0 → S7** trong kế hoạch 8 tuần. Đang làm **S8**: việc 1, 2 xong; việc 3 xong README và file thiết kế, còn báo cáo chờ mẫu của trường; kế tiếp là việc 4.
- Dữ liệu demo tạo bằng lệnh `--seed-demo` (D53, cách dùng và danh sách tài khoản trong `README.md`). Đã chạy trên database `HomeCleaning` ngày 2026-12-15 theo yêu cầu người dùng (mật khẩu nằm trong user-secrets).
- **Đã khoá chức năng (feature freeze, D52):** chỉ sửa lỗi, giao diện, dữ liệu demo và tài liệu. Ngoại lệ: ví + hoa hồng (D56), bản đồ + giới hạn nợ (D57), đều do người dùng yêu cầu và **đã xong**; và trang thống kê AD-02 nếu dư thời gian.
- **Ví (D56):** tiền mặt → hoàn thành thì ví bị trừ 5%; chuyển khoản → khách trả HomeClean, Admin xác nhận thì ví được cộng 95%; nạp/rút do Admin duyệt. Trang `/worker/wallet`, `/admin/wallet`. Database thật `HomeCleaning` **đã có** 2 bảng ví (migration `AddWallet`, 2026-12-15); ví của dữ liệu demo cũ đang trống vì không tính hồi tố.
- **Nợ ví và bản đồ (D57):** nợ từ 1.000.000 đ (`Wallet:MaxDebt`) thì không nhận việc mới. Khách ghim nhà, nhân viên ghim nơi xuất phát; việc mới xếp gần trước; Admin thấy 5 nhân viên gần nhất của đơn chưa ai nhận. Code: `GeoRules`, `NearbyWorkerService`, `components/map/`. Migration `AddLocations` **đã áp** vào database thật (2026-12-16); đơn và nhân viên cũ ở đó chưa có vị trí.
- Kiểm tra gần nhất: 235/235 test backend đạt (2026-12-16, sau D57); frontend build được, chạy thử giao diện S4–S7 không lỗi (2026-12-14). Giao diện mới: 27 trang × 5 cỡ màn hình (360, 390, 768, 1024, 1440px) không lỗi console, không tràn ngang (2026-12-15).
- Không có việc nào đang làm dở.

## 2. Việc kế tiếp (S8, làm từng việc một)

- [x] 1. Dữ liệu demo: ít nhất 3 nhân viên đã duyệt, vài dịch vụ, đơn ở đủ các trạng thái, có đánh giá
- [x] 2. Áp giao diện mới (D54), tên hiển thị HomeClean. Giữ Vue + Vuetify, chỉ chuyển phần nhìn. Thiết kế gốc: `C:\Users\Windows\Downloads\sạchnhà-—-đặt-lịch-dọn-dẹp-tại-nhà-hà-nội` (ảnh chụp trong `.aistudio/.../.tempmediaStorage`)
  - [x] Bước 1: màu, font, thanh trên, menu trái, thông báo
  - [x] Bước 2: trang công khai (trang chủ, dịch vụ, chi tiết, đăng nhập, đăng ký) + ảnh
  - [x] Bước 3: trang của khách (trang của tôi, đặt lịch, đơn của tôi, chi tiết đơn)
  - [x] Bước 4: trang nhân viên
  - [x] Bước 5: trang Admin (bảng tự thành thẻ ở màn hình < 960px)
  - [x] Bước 6: rà ở cỡ điện thoại và máy tính bảng (giả lập trong trình duyệt, **chưa thử trên điện thoại thật**)
- [ ] 3. Cập nhật README và tài liệu/báo cáo
  - [x] README: viết lại, đúng thứ tự cài trên máy mới (phải đặt `Jwt:Key` trước khi tạo database)
  - [x] File thiết kế v3: ví (VI-1…VI-9), bảng API khớp backend, kịch bản demo 12 bước
  - [ ] Báo cáo: chờ người dùng gửi mẫu của trường
- [ ] 4. Viết kịch bản demo và tập demo
- [ ] 5. (Nếu dư thời gian) AD-02 thống kê

**Bắt đầu từ việc 4** (kịch bản demo chi tiết, dựa trên mục 10 file thiết kế v3). Cách chạy thử giao diện trên database tạm: `PROGRESS.md` mục 8. Quyết định mới tiếp theo là D58.

## 3. Chờ người dùng

- [x] Commit S5 → S8 (tới D57) ngày 2026-12-16 theo yêu cầu người dùng. Lần sau vẫn phải hỏi trước khi commit, push.
- [x] Quyết định về thời lượng dịch vụ theo m²: tính theo m², cho 1–1440 phút/m² (D55)
- [ ] Gửi mẫu báo cáo của trường (nếu có)
- [ ] Có muốn xuất database ra `.bak` và `.sql` để nộp không
- [ ] Xác nhận với giáo viên việc đổi sang mô hình có vai trò Nhân viên
- [ ] Trong Visual Studio: Shift+F5 rồi F5 để chạy backend có D57
- [ ] Đồng ý chạy `--seed-demo --reset` trên database thật để dữ liệu demo có ví và vị trí trên bản đồ (lệnh này **xoá và tạo lại** đơn của khách demo)
- [ ] Thay `Wallet:PlatformBankInfo` trong `appsettings.json` (đang là tài khoản mẫu)
- [x] Chặn nhận việc mới khi nợ ví từ 1.000.000 đ (D57)
- [ ] Thử nút "Dùng vị trí hiện tại" bằng tay (chưa thử được trong trình duyệt tự động)
- [x] Tạo tài khoản Admin bằng user-secrets (`Seed:AdminEmail`, `Seed:AdminPassword`, cách làm trong `README.md`)
- [x] Đặt `Seed:DemoPassword` rồi chạy `--seed-demo` (lệnh trong `README.md`)
- [ ] Thử bằng tay các trang S2 → S7
- [ ] Xác nhận 2 điểm của S6: không có trang đánh giá công khai; khách thấy lý do nhân viên bỏ nhận
- [x] Gửi thiết kế giao diện từ AI Studio
- [x] Chốt tên hiển thị: HomeClean
- [x] Dọn ổ C: (còn khoảng 5 GB ngày 2026-12-15)

## 4. Quy tắc cho AI

- Trả lời bằng tiếng Việt đơn giản, mỗi lần một việc nhỏ, kèm cách kiểm tra. Chỉ nói "đã chạy" khi thật sự đã chạy.
- **Không commit, không push** khi người dùng chưa yêu cầu.
- Không tự đổi các quyết định trong `DECISIONS.md`. Quyết định mới phải ghi vào đó **trước** khi viết code. Thấy mâu thuẫn thì dừng lại hỏi.
- Không đưa mật khẩu, khoá JWT vào Git.
- Không tắt Visual Studio hoặc Vite cổng 5173 của người dùng. Visual Studio đang chạy thì build/test ra thư mục tạm bằng `-p:OutDir=...`.
- Trên `.\SQLEXPRESS` chỉ dùng database `HomeCleaning` và database tạm tự tạo. Không đụng database khác, không xoá dữ liệu khi chưa hỏi.

## 5. Đọc thêm khi cần (không quét lại cả dự án)

| Cần gì | Mở file |
|---|---|
| Lệnh chạy, bản đồ mã nguồn, quy ước, lỗi đã gặp | `PROGRESS.md` mục 5, 6, 7, 8 |
| Các quyết định đã chốt (D01–D57) | `DECISIONS.md` |
| Nghiệp vụ, luồng, tiêu chí chấp nhận | `Thiet_ke_v3_mo_hinh_dieu_phoi.md` |
| Cài đặt và chạy dự án | `README.md` |
| Bàn giao cho người khác (cập nhật khi xong một phần lớn) | `BAN_GIAO.md` |

## 6. Cách cập nhật file này sau mỗi phần việc

1. Sửa dòng "Cập nhật lần cuối" và mục 1. Nếu dừng giữa chừng, ghi rõ: đang làm gì, đã sửa file nào, còn thiếu gì, đã test chưa.
2. Đánh dấu `[x]` việc đã xong ở mục 2 và ghi lại "Bắt đầu từ việc …".
3. Cập nhật mục 3 (việc người dùng đã làm, tình trạng commit).
4. Ghi chi tiết và nhật ký vào `PROGRESS.md`. File này luôn giữ ngắn: **sửa đè, không viết nối thêm**.
