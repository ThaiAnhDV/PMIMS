# Xác minh xử lý cảnh báo build

> Lượt tiếp theo: [tối ưu bundle bản đồ và xác minh lại](MAP-BUNDLE-OPTIMIZATION.md). Cảnh báo MapLibre mô tả bên dưới đã được xử lý ở lượt này.

Thời điểm 2026-12-25T12:34:10.931913+07:00. Nhánh chore/frontend-unused. Đây là lượt tiếp theo của BACKEND-FIX-VERIFICATION.md; kết quả dưới lấy từ log và TRX riêng trong tmp/build-warnings.

**Backend**

Build Release toàn solution từ đầu bằng --no-incremental thành công với **0 warning, 0 error**.

- Ghim Microsoft.EntityFrameworkCore.Relational 8.0.10 trong Directory.Packages.props và tham chiếu trực tiếp từ Infrastructure. Trước đó API lấy 8.0.10 qua EF Design, còn Infrastructure và integration test lấy 8.0.2 qua Pomelo. Graph restore hiện xác nhận cả 4 project dùng Relational đều lấy 8.0.10. Pomelo giữ phiên bản 8.0.2; dependency range trong package hiện cài chấp nhận Relational 8.0.10.
- Khi người tạo đơn bán hàng không còn tồn tại, handler trả 401 trước transaction. Regression mới kiểm tra không tạo đơn, không giữ hàng và không bắt đầu transaction.
- Chuẩn hóa ContainerName null thành chuỗi rỗng khi xuất DTO tồn kho linh kiện. Thêm điều kiện null cho Zone và LocationName trong truy vấn tìm vị trí thanh lý.
- Bỏ using MediatR trùng. Hai fixture cố ý thử FullName null được đánh dấu rõ là dữ liệu legacy, giữ nguyên test fallback về username và không thay đổi nullability của model/database.

**Frontend**

- Tải màn hình theo route bằng React.lazy/Suspense; Sales Contract và Commercial Invoice được tải theo tab.
- Dùng chung bộ tải PDF runtime cho parser, viewer và OCR, giữ PDF.js/worker sau cùng một ranh giới import động.
- Dùng import tĩnh cho master data đã có trong các màn hình khác.
- Dùng entry ESM của SheetJS, loại cảnh báo truy cập export default không tồn tại. Tách xlsx, jspdf và html2canvas ra khỏi chunk giao diện chung.

| Chunk | Trước | Sau |
|---|---:|---:|
| Entry | 4.007,96 KB | 276,99 KB |
| Header sau bước tách route | 600,36 KB | 175,50 KB |
| SupplierBatchManagement sau bước tách route | 1.106,14 KB | 239,62 KB |

Các số này là kích thước JS đã minify, chưa gzip, lấy từ log Vite. Đây là giảm lượng JS tải ban đầu, không phải giảm tương ứng tổng dung lượng tất cả route.

**Cảnh báo còn lại**

Frontend còn cảnh báo chunk lớn của bản đồ MapLibre, **1.067,48 KB**, gzip **297,49 KB**. Package đang cài phân phối renderer trong một module minify khoảng 1,1 MB; module này được tải riêng khi mở bản đồ. Các chunk ứng dụng, PDF.js, xlsx, jspdf và html2canvas đều dưới 500 KB sau lượt này. Ngưỡng cảnh báo Vite vẫn là 500 KB.

Giảm tiếp chunk MapLibre cần thay đổi cách phân phối hoặc renderer bản đồ. Lượt này giữ nguyên chức năng bản đồ và ghi rõ cảnh báo còn lại; không kết luận frontend đã sạch toàn bộ warning.

**Kết quả toàn bộ test**

| Bộ test | Đạt | Lỗi | Bỏ qua |
|---|---:|---:|---:|
| PianoBeauty.Domain.UnitTests | 57 | 0 | 0 |
| PianoBeauty.Application.UnitTests | 850 | 0 | 0 |
| PianoBeauty.Infrastructure.IntegrationTests | 5 | 0 | 0 |
| PianoBeauty.API.IntegrationTests | 409 | 0 | 1 |
| Frontend | 337 | 0 | 0 |
| Realtime | 7 | 0 | 0 |

Tổng **1.665 đạt, 0 lỗi, 1 bỏ qua**. Test backend chạy trên đúng binary Release đã build, dùng MySQL 8/Testcontainers với Docker Desktop. Không ghi nhận fixture báo không khởi động được Docker trong 4 TRX cuối. Test Swagger được khai báo bỏ qua trong môi trường Testing; Swagger Docker Development đã trả HTTP 200.

Frontend lint thành công với --max-warnings 0. Backend build, frontend production build và Docker build api/web đều thành công.

**Kiểm tra Docker và giao diện**

- Sau rebuild api/web, 64 GET có 63 HTTP 200, 1 HTTP 410 cho Batch/PO đã ngừng sử dụng, không có HTTP 500. Thiếu token trả 401; Swagger và web trả 200.
- Đã reload trình duyệt để tải bundle mới, đăng nhập tài khoản kiểm thử cục bộ và quan sát Dashboard, Danh mục, Sales Contract, Commercial Invoice và RCV-0001. Các màn hình tải dữ liệu; console không ghi nhận lỗi JavaScript trong lượt kiểm tra.
- Phiếu RCV-0001 vẫn hiển thị 10 đàn. Không tạo hoặc sửa dữ liệu nghiệp vụ trong lượt kiểm tra UI.

Lượt này không xác minh lại mọi thao tác UI, SMTP thật hoặc tải hệ thống. PDF/Excel parser chạy qua test tự động; chưa kiểm tra lại tải file xuất từ trình duyệt.

**Lệnh xác minh**

Tại thư mục PMIMS.

    dotnet restore backend/PianoBeauty.sln
    dotnet build backend/PianoBeauty.sln --no-restore --configuration Release --no-incremental -m:1
    $env:DOCKER_HOST='npipe://./pipe/dockerDesktopLinuxEngine'
    dotnet test backend/PianoBeauty.sln --no-restore --no-build --configuration Release -m:1

Tại frontend/pianobeauty-web, dùng Node 22.

    node --test
    npm run lint
    npm run build

Tại backend/PianoBeauty.Realtime.

    npm test

**Bằng chứng cục bộ**

Log, TRX và JSON trong tmp được gitignore, không có trong bản clone mới.

- [Tóm tắt và dependency graph](../../tmp/build-warnings/summary.json)
- [Restore](../../tmp/build-warnings/restore.log)
- [Backend build từ đầu](../../tmp/build-warnings/backend-build.log)
- [Toàn bộ test backend](../../tmp/build-warnings/backend-tests.log)
- [TRX](../../tmp/build-warnings/backend-tests)
- [Frontend test](../../tmp/build-warnings/frontend-tests.log)
- [Realtime test](../../tmp/build-warnings/realtime-tests.log)
- [Lint](../../tmp/build-warnings/frontend-lint.log)
- [Frontend build và kích thước chunk](../../tmp/build-warnings/frontend-build.log)
- [Docker build](../../tmp/build-warnings/docker-build.log)
- [API Docker](../../tmp/build-warnings/docker-smoke.json)
