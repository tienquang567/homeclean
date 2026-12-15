# Giao diện HomeClean

Vue 3, Vite, Vuetify 3, Pinia, Vue Router, Axios. Cách cài đặt và chạy cả dự án: xem [README ở thư mục gốc](../../README.md).

| Lệnh | Việc |
|---|---|
| `npm install` | Cài thư viện (lần đầu) |
| `npm run dev` | Chạy ở http://localhost:5173, cần backend ở cổng 5073 |
| `npm run build` | Tạo bản chính thức trong `dist/` |

Muốn dùng backend ở cổng khác thì đặt biến môi trường `API_TARGET`, ví dụ `$env:API_TARGET = "http://localhost:5099"` trước khi chạy `npm run dev`.
