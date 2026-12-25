# Kết quả kiểm thử PMIMS

> Cập nhật sau báo cáo này: [kết quả sửa lỗi backend và xác minh lại Docker](BACKEND-FIX-VERIFICATION.md). Các số lỗi bên dưới là số liệu trước khi sửa.

Thời điểm ghi báo cáo 2026-12-25T02:41:46+07:00.

Nhánh chore/frontend-unused, nền mã 5e02c0c. Docker dùng MySQL 8.0 và .NET 8. Frontend được kiểm tra với Node 22.24.0. Bảng dưới lấy kết quả mới nhất của từng test sau các lượt chạy lại khâu chuẩn bị dữ liệu.

**Kết luận chưa đạt nghiệm thu toàn bộ chức năng.** Các lỗi HTTP 500 và integration test vẫn cần xử lý.

| Bộ test | Đạt | Lỗi | Bỏ qua | Tổng |
|---|---:|---:|---:|---:|
| PianoBeauty.API.IntegrationTests | 321 | 88 | 1 | 410 |
| PianoBeauty.Application.UnitTests | 848 | 0 | 0 | 848 |
| PianoBeauty.Domain.UnitTests | 57 | 0 | 0 | 57 |
| PianoBeauty.Infrastructure.IntegrationTests | 2 | 2 | 0 | 4 |
| Frontend Node | 337 | 0 | 0 | 337 |
| Socket.IO | 7 | 0 | 0 | 7 |

Một test Swagger được khai báo bỏ qua vì ApiFactory chạy môi trường Testing, còn Swagger chỉ được đăng ký trong Development. Swagger trên bản Docker Development đã trả về tài liệu API để thực hiện kiểm thử trực tiếp.

Frontend lint và production build đều thành công. Build còn các cảnh báo hiện có về xlsx, pdfjs-dist và kích thước bundle.

**Kiểm tra trực tiếp Docker**

Đã gọi 64 endpoint GET với tài khoản chủ kho. Các API cần ngày báo cáo, tọa độ và mã đàn được gọi lại bằng tham số hợp lệ. Có 55 endpoint trả 200, 8 endpoint trả 500 và một endpoint Batch/PO đã gỡ bỏ trả 410. Năm trường hợp thiếu token hoặc đăng nhập không hợp lệ trả đúng 401/400.

| Endpoint lỗi | Chi tiết trả về |
|---|---|
| /api/v1/accounting/employees | Table 'pmims.SalarySettings' doesn't exist |
| /api/v1/accounting/entries | Table 'pmims.CashEntries' doesn't exist |
| /api/v1/accounting/orders | Table 'pmims.CashEntries' doesn't exist |
| /api/v1/accounting/payroll | Table 'pmims.PayrollEntries' doesn't exist |
| /api/v1/accounting/reports?from=2026-12-01&to=2026-12-31 | Table 'pmims.CashEntries' doesn't exist |
| /api/v1/accounting/sources | Table 'pmims.MoneySources' doesn't exist |
| /api/v1/business-inventory/stocktakes | Table 'pmims.StocktakeSessions' doesn't exist |
| /api/v1/inventory/adjustments | Table 'pmims.StockAdjustments' doesn't exist |

Các bảng bị thiếu tương ứng với các thao tác xóa bảng trong chuỗi migration, trong khi controller và repository vẫn có đường gọi đến chúng. Cần đối chiếu đặc tả hiện hành để quyết định khôi phục chức năng hoặc gỡ endpoint.

**Nhóm lỗi backend cần rà soát**

| Nhóm test | Số test lỗi mới nhất |
|---|---:|
| PianoBeauty.API.IntegrationTests.BusinessOperationsTests | 49 |
| PianoBeauty.API.IntegrationTests.InventoryEndpointsTests | 33 |
| PianoBeauty.API.IntegrationTests.InventoryAuditTasksTests | 4 |
| PianoBeauty.Infrastructure.IntegrationTests.RepairOrderRepositoryTests | 2 |
| PianoBeauty.API.IntegrationTests.AddressGeocodingTests | 1 |
| PianoBeauty.API.IntegrationTests.BusinessAuthorizationTests | 1 |

- 33 test InventoryEndpointsTests bị chặn ở bước chuẩn bị vì bảng StockAdjustments đã bị xóa. Điều này khớp với HTTP 500 quan sát trực tiếp trên Docker. Các test đó chưa đi đến phần kiểm tra hành vi nghiệp vụ.
- Hai test repository sửa chữa thiếu dữ liệu cha theo ràng buộc khóa ngoại của MySQL. Cần hoàn thiện dữ liệu chuẩn bị trước khi dùng kết quả đó để đánh giá phép tính chi phí.
- Các test hoàn hàng, hoàn tiền, xác nhận xuất và quyền thao tác có khác biệt 400/403/409 so với kết quả mong đợi. Cần đối chiếu từng assertion với luồng nghiệp vụ hiện hành.
- Có test vẫn gọi luồng Batch/PO đã bị gỡ bỏ. Assertion geocoding còn yêu cầu đúng số chữ số thập phân của URL dù tọa độ tương đương về giá trị. Những trường hợp này cần phân biệt test cũ với lỗi sản phẩm.

[Danh sách đầy đủ test lỗi và stack trace](../../tmp/functional-tests/failed-tests.csv) lưu thông báo, vị trí mã nguồn và tệp TRX của từng lỗi.

**Kiểm tra giao diện**

Đã mở và quan sát 18 màn hình hoặc trạng thái điều hướng bằng tài khoản chủ kho. Các màn hình tải được dữ liệu hoặc trạng thái rỗng hợp lệ, không ghi nhận lỗi JavaScript trong các lần quan sát.

- Dashboard và báo cáo.
- Danh mục và nhà cung cấp.
- Sales Contract, Commercial Invoice, danh sách phiếu nhập và chi tiết phiếu RCV-0001.
- Đàn, phụ kiện, linh kiện và sơ đồ kho.
- Sửa chữa, phân công kiểm kê và nhập lại hàng hoàn.
- Đơn xuất kho, xuất linh kiện sửa chữa và xử lý sau xuất hàng.

Form tạo loại nhạc cụ từ chối tên rỗng bằng thông báo “Vui lòng nhập tên dữ liệu.”. Form được đóng bằng Hủy bỏ. Việc khảo sát giao diện và API đọc không tạo thêm hàng hóa trong database Docker đang sử dụng.

**Giới hạn và các bước chưa xác minh**

- Xuất Excel từ giao diện chưa xác nhận tải file thành công vì công cụ trình duyệt bị treo ở thao tác chờ download. Các unit test xử lý Excel của frontend đã chạy.
- SMTP chưa được cấu hình nên chưa xác minh gửi email thật.
- Các thao tác ghi dữ liệu và quyền theo vai trò chạy qua test tự động trong InMemory hoặc MySQL riêng. Chưa xác minh mọi luồng tạo, sửa, xóa cho từng vai trò trên giao diện.
- Swagger còn 38 GET route cần ID hoặc dữ liệu truy vấn riêng. Một phần được test và màn hình chi tiết gọi đến. Chưa thử mọi tổ hợp tham số của các route này.
- Chưa thử tải hoặc đo tỷ lệ code coverage trong lượt này.

**Thay đổi trong lúc kiểm thử**

- MySqlContainerFixture sử dụng Testcontainers để kiểm tra Docker thay cho việc dò hai cổng TCP không được mở trên Docker Desktop.
- MySqlApiFactory chuẩn bị schema trước khi ứng dụng khởi động và seed từng quyền còn thiếu. Cấu hình test dùng DOCKER_HOST=npipe://./pipe/dockerDesktopLinuxEngine.
- Đã bỏ ký tự BOM bị mã hóa sai ở đầu index.html và build lại container web. HTTP và DOM sau reload xác nhận chuỗi ï»¿ đã hết. Trang chi tiết phiếu nhập vẫn mở được.

Build test .NET có warning MSB3277 về Microsoft.EntityFrameworkCore.Relational 8.0.2 và 8.0.10. Đây là cảnh báo môi trường cần rà soát cùng các lỗi test.

**Bằng chứng cục bộ**

Các log, TRX, JSON và CSV được lưu tại tmp/functional-tests trên máy và được gitignore. Các liên kết bên dưới dùng để đọc tại workspace hiện tại.

- [Frontend](../../tmp/functional-tests/frontend.log)
- [Socket.IO](../../tmp/functional-tests/realtime.log)
- [Lượt toàn bộ backend với Docker thật](../../tmp/functional-tests/backend-verified.log)
- [Lượt toàn bộ API sau khi chuẩn bị schema](../../tmp/functional-tests/backend-final-api.log)
- [Lượt chạy lại kiểm kho](../../tmp/functional-tests/inventory-scenarios.log)
- [Lượt chạy lại CRUD linh kiện](../../tmp/functional-tests/spareparts-scenarios.log)
- [GET API trên Docker](../../tmp/functional-tests/docker-api-smoke.json)
- [API gọi lại bằng tham số hợp lệ](../../tmp/functional-tests/docker-api-query-scenarios.json)
- [Lint](../../tmp/functional-tests/frontend-lint.log)
- [Build](../../tmp/functional-tests/frontend-build.log)
