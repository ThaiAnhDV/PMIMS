# Xác minh sửa lỗi backend và Docker

> Lượt tiếp theo: [xử lý cảnh báo build và xác minh lại](BUILD-WARNINGS-VERIFICATION.md). Số warning và số test phía dưới là số liệu của lượt sửa API trước đó.

Thời điểm 2026-12-25T03:28:26.616453+07:00. Nhánh chore/frontend-unused. Bảng sau lấy từ toàn bộ lượt chạy cuối trong tmp/fix-functional-tests/verified, không ghép kết quả từ các lượt chạy lỗi trước.

| Bộ test | Đạt | Lỗi | Bỏ qua | Tổng |
|---|---:|---:|---:|---:|
| PianoBeauty.Domain.UnitTests | 57 | 0 | 0 | 57 |
| PianoBeauty.Application.UnitTests | 849 | 0 | 0 | 849 |
| PianoBeauty.Infrastructure.IntegrationTests | 5 | 0 | 0 | 5 |
| PianoBeauty.API.IntegrationTests | 409 | 0 | 1 | 410 |
| Frontend Node | 337 | 0 | 0 | 337 |
| Socket.IO | 7 | 0 | 0 | 7 |

Tổng cộng 1.664 test đạt, 0 lỗi, 1 bỏ qua. Frontend lint, production build và backend Release build toàn solution đều thành công. Test backend chạy tuần tự với -m:1, integration test dùng MySQL 8 qua Testcontainers. Không ghi nhận fixture báo không khởi động được Docker trong TRX cuối.

Test Swagger được khai báo bỏ qua vì ApiFactory dùng môi trường Testing. Swagger trên Docker Development đã được gọi trực tiếp và trả HTTP 200.

**8 API lỗi 500 đã khắc phục**

Migration 20261225090000_RestoreActiveAccountingAndInventoryTables bổ sung 7 bảng mà model và API còn dùng, gồm MoneySources, SalarySettings, PayrollEntries, CashEntries, StocktakeSessions, StocktakeLines và StockAdjustments. DDL, khóa ngoại và index theo model hiện hành. Migration tạo bảng còn thiếu và giữ dữ liệu đang có.

Cả 8 đường dẫn sau trả HTTP 200 trên image Docker đã rebuild.

- /api/v1/accounting/sources
- /api/v1/accounting/employees
- /api/v1/accounting/payroll
- /api/v1/accounting/entries
- /api/v1/accounting/orders
- /api/v1/accounting/reports?from=2026-12-01&to=2026-12-31
- /api/v1/business-inventory/stocktakes
- /api/v1/inventory/adjustments

Lượt kiểm tra 64 GET có 63 HTTP 200 và 1 HTTP 410 cho Batch/PO đã ngừng sử dụng, không có HTTP 500. Thiếu token trả HTTP 401. Trang web http://localhost:8080 trả HTTP 200.

Database Docker ghi nhận migration mới, có đủ 7 bảng bổ sung và giữ 10 đàn, 1 phiếu nhập. Bản SQL backup trước migration nằm trong tmp/fix-functional-tests/before-schema.sql và được gitignore. Migration bổ sung schema, không tái tạo dữ liệu đã bị xóa bởi migration cũ.

**Nguyên nhân và sửa đổi backend**

- Chặn tạo điều chỉnh mới cho đàn đã Lost và chặn hủy luồng kho của đơn đã PendingDispatch. Giữ các kiểm tra chống thao tác lặp.
- Lọc ghi chú kỹ thuật cho Sale ở báo cáo hiện tại, hoàn hàng và lịch sử sửa tận nơi. Sale vẫn thấy tóm tắt yêu cầu, Owner vẫn thấy báo cáo kỹ thuật. Regression test kiểm tra cả lịch sử.
- Ánh xạ HTTP 422 về UnprocessableEntityResult theo contract controller.
- Hoàn thiện dữ liệu cha của fixture sửa chữa MySQL, sửa số tiền linh kiện và kỳ vọng tổng chi phí khi có cả đơn hoàn tất lẫn đơn chờ xử lý trên cùng đàn.
- Cập nhật test cũ theo nguồn OutboundOrders, giá bán theo model/tình trạng, xác nhận hoàn tiền từng serial và luồng xác nhận hàng về, phân công, sửa, cất kho. Các thao tác thanh toán tổng hợp và Batch/PO đã ngừng sử dụng tiếp tục bị từ chối.
- Kiểm tra tọa độ geocoding theo giá trị, cập nhật kỳ vọng phân quyền và người thực hiện kiểm kho theo code hiện hành.
- Thêm test migration truy vấn đủ 7 bảng và chạy nâng cấp lần hai không còn migration chờ. Thêm trường hợp Lost trong unit test tạo điều chỉnh.

Lượt chạy đồng thời test và Docker build trước đó gặp timeout DDL 30 giây, làm schema test dang dở. Đã tăng timeout migration riêng của fixture lên 3 phút và chạy lại toàn bộ trên container mới sau khi build hoàn tất. Bảng kết quả phía trên phản ánh lượt chạy lại đó.

**Lệnh kiểm tra**

Tại thư mục PMIMS, dùng Node 22 và .NET SDK đã cài.

    $env:DOCKER_HOST='npipe://./pipe/dockerDesktopLinuxEngine'
    dotnet test backend/PianoBeauty.sln --no-restore -m:1
    dotnet build backend/PianoBeauty.sln --no-restore --configuration Release -m:1

Tại frontend/pianobeauty-web.

    node --test
    npm run lint
    npm run build

Tại backend/PianoBeauty.Realtime.

    npm test

**Phạm vi và cảnh báo còn lại**

Kết quả gồm toàn bộ test tự động hiện có và 64 API đọc trên Docker. Lượt này không kiểm tra lại mọi thao tác giao diện, SMTP thật, tải hệ thống hoặc đo code coverage. Các giới hạn kiểm tra giao diện trong FUNCTIONAL-TEST-DOCKER.md vẫn áp dụng.

Build còn cảnh báo có sẵn về Microsoft.EntityFrameworkCore.Relational 8.0.2/8.0.10, nullable/using của backend và dynamic import/kích thước bundle frontend. Backend Release build có 8 warning, 0 error. Lint không có lỗi hoặc cảnh báo.

**Bằng chứng cục bộ**

Log và TRX trong tmp được gitignore, không nằm trong bản clone mới.

- [Tóm tắt JSON](../../tmp/fix-functional-tests/verified-summary.json)
- [Toàn bộ test backend](../../tmp/fix-functional-tests/verified.log)
- [TRX từng project](../../tmp/fix-functional-tests/verified)
- [Backend Release build](../../tmp/fix-functional-tests/backend-build.log)
- [Frontend test](../../tmp/fix-functional-tests/frontend.log)
- [Socket.IO test](../../tmp/fix-functional-tests/realtime.log)
- [Lint](../../tmp/fix-functional-tests/lint.log)
- [Frontend build](../../tmp/fix-functional-tests/build.log)
- [API, Swagger và web Docker](../../tmp/fix-functional-tests/docker-final-smoke.json)
- [Schema và dữ liệu Docker](../../tmp/fix-functional-tests/live-schema-verification.log)
- [Docker API build](../../tmp/fix-functional-tests/docker-final-build.log)
