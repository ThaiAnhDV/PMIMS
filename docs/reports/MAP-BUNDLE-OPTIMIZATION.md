# Tối ưu bundle và tải bản đồ giao hàng

Thời điểm 2026-12-25T12:56:47.740554+07:00. Nhánh chore/frontend-unused. Đây là lượt tiếp theo của BUILD-WARNINGS-VERIFICATION.md.

**Kết quả**

- Không còn cảnh báo bundle MapLibre hoặc JS chunk lớn trong Vite build.
- Mọi JS chunk dưới 500.000 byte; lớn nhất là PDF.js, 483.747 byte. Các worker/tệp dữ liệu PDF và OCR là asset riêng, không phải JS chunk được tính trong phép kiểm tra này.
- Backend Release build từ đầu có 0 warning, 0 error. Frontend test, lint, production build và Docker web build đều thành công.

| Hạng mục | Trước | Sau |
|---|---:|---:|
| Chunk MapLibre | 1.067,48 KB | Đã loại bỏ |
| Renderer Leaflet tải khi mở bản đồ | khoảng 150 KB | khoảng 150 KB |
| JS chunk lớn nhất | 1.067,48 KB | 483,75 KB |
| Entry ứng dụng | khoảng 277 KB | khoảng 277 KB |

Rollup graph xác nhận không còn module MapLibre và phần phụ thuộc tĩnh ban đầu không bao gồm renderer bản đồ. Ngưỡng cảnh báo Vite vẫn là 500 KB.

**Thay đổi triển khai**

MapLibre trước đây chỉ cung cấp nền 2D. Các thao tác chọn điểm, kéo ghim, tìm địa chỉ và xác nhận tọa độ vốn đã dùng Leaflet. Nền bản đồ được chuyển từ OpenFreeMap vector sang OpenStreetMap raster, sử dụng lớp nền Leaflet đã có trong luồng dự phòng. Kiểu hiển thị bản đồ thay đổi theo renderer/nền mới.

- Gỡ maplibre-gl và @maplibre/maplibre-gl-leaflet; tổng cộng 27 package bị loại khỏi lockfile. Renderer, worker và CSS của MapLibre không còn trong graph/output build.
- Leaflet JavaScript và CSS được tải song song khi mở hộp chọn vị trí.
- Lớp tile chờ dừng kéo/zoom để cập nhật, giữ buffer 1 ô. Trình duyệt sử dụng HTTP cache bình thường.
- Giữ thông báo khi nền bản đồ không tải được và cơ chế xác nhận tọa độ/địa chỉ thủ công. Dọn timer, listener và lớp tile khi đóng; bỏ qua callback đến muộn.
- Thêm 6 regression test cho cấu hình provider, attribution, tải chậm rồi phục hồi, tải thất bại, đóng hộp khi đang tải và lỗi gắn lớp nền.
- VITE_MAP_TILE_URL và VITE_MAP_ATTRIBUTION được chuyển qua Compose/Dockerfile. Có thể cấu hình provider raster khác khi build web; README và .env.example đã mô tả.

Attribution OpenStreetMap được giữ hiển thị trên bản đồ. Cách dùng tile tuân theo [OSM tile usage policy](https://operations.osmfoundation.org/policies/tiles/): xem tương tác thông thường và cache trình duyệt, không thêm tải hàng loạt/offline. Dịch vụ công cộng không có SLA; có thể thay provider qua hai biến cấu hình trên.

**Toàn bộ test**

| Bộ test | Đạt | Lỗi | Bỏ qua |
|---|---:|---:|---:|
| PianoBeauty.Domain.UnitTests | 57 | 0 | 0 |
| PianoBeauty.Application.UnitTests | 850 | 0 | 0 |
| PianoBeauty.Infrastructure.IntegrationTests | 5 | 0 | 0 |
| PianoBeauty.API.IntegrationTests | 409 | 0 | 1 |
| Frontend Node 22 | 343 | 0 | 0 |
| Realtime Node 22 | 7 | 0 | 0 |

Tổng **1.671 test đạt, 0 lỗi, 1 bỏ qua**. Backend integration test dùng MySQL 8/Testcontainers thật; 4 TRX không có thông báo fixture không khởi động được Docker. Test Swagger được khai báo bỏ qua trong môi trường Testing; Swagger Docker đã trả HTTP 200.

Node 22.24.0 được gọi trực tiếp cho các lượt test, lint, build frontend và realtime để tránh npm.cmd của Node hệ thống 20. Backend dùng đúng binary Release vừa build với --no-incremental. Không thêm cơ chế bỏ qua warning.

**Kiểm tra giao diện và Docker**

Component production đã được build trên trang fixture tách biệt. Quan sát được nền OSM raster thật, chọn tâm bản đồ, kéo ghim làm thay đổi tọa độ, nhập hướng dẫn giao hàng và xác nhận dữ liệu trả về. Console không ghi nhận lỗi JavaScript. Hộp bản đồ đóng sau xác nhận và biểu mẫu nhận đủ địa chỉ, tọa độ, geocodedAddress, addressDetails.

Geocoding trong fixture được giả lập. Form tạo đơn chỉ hiển thị cho Sale; tài khoản Docker hiện có là Owner, nên lượt này không kiểm tra lại thao tác lưu đơn qua form Sale thực tế. Không tạo tài khoản hoặc ghi dữ liệu nghiệp vụ. Preview đã dừng, hai file fixture tạm trong frontend đã được xóa.

Docker web đã rebuild và chạy lại. Lượt gọi lại 64 GET có 63 HTTP 200 và 1 HTTP 410 cho Batch/PO đã ngừng sử dụng. Thiếu token trả 401; Swagger và web trả 200.

Docker npm ci vẫn có thông báo deprecation của toolchain ESLint 8 hiện có. Đây là thông báo cài dependency; các lượt biên dịch .NET/Vite và lint nêu trên đều sạch. Không nâng toolchain trong thay đổi bản đồ này.

**Lệnh kiểm tra**

Tại PMIMS.

    dotnet build backend/PianoBeauty.sln --no-restore --configuration Release --no-incremental -m:1
    $env:DOCKER_HOST='npipe://./pipe/dockerDesktopLinuxEngine'
    dotnet test backend/PianoBeauty.sln --no-restore --no-build --configuration Release -m:1
    docker compose config --quiet
    docker compose up -d --no-deps --build web

Tại frontend/pianobeauty-web, dùng Node 22.

    node --test
    npm run lint
    npm run build

Tại backend/PianoBeauty.Realtime, dùng Node 22.

    npm test

**Bằng chứng cục bộ**

Các file trong tmp được gitignore và không có trong bản clone mới.

- [Tóm tắt JSON](../../tmp/map-bundle/summary.json)
- [Rollup chunk graph](../../tmp/map-bundle/chunk-report.json)
- [Frontend test](../../tmp/map-bundle/frontend-tests.log)
- [Frontend lint](../../tmp/map-bundle/frontend-lint.log)
- [Frontend build](../../tmp/map-bundle/frontend-build.log)
- [Build kiểm tra graph](../../tmp/map-bundle/frontend-build-check.log)
- [Backend build](../../tmp/map-bundle/backend-build.log)
- [Backend test](../../tmp/map-bundle/backend-tests.log)
- [TRX backend](../../tmp/map-bundle/backend-tests)
- [Realtime test](../../tmp/map-bundle/realtime-tests.log)
- [Docker web build](../../tmp/map-bundle/docker-web-build.log)
- [Docker API kiểm tra lại](../../tmp/map-bundle/docker-smoke.json)
- [Build component fixture](../../tmp/map-bundle/map-preview.log)
