# Chức năng và luồng nghiệp vụ

Đối chiếu code tại `d7c948a`. FE1–FE9 được giữ làm mã nhóm để tra cứu với các tài liệu cũ. Phạm vi nhóm đã cập nhật theo controller, handler và màn hình hiện hành. Các UC cũ chỉ có ý nghĩa truy vết khi chức năng tương ứng vẫn tồn tại.

## Danh mục chức năng

| Nhóm | Chức năng hiện hành | Điểm vào chính |
|---|---|---|
| FE1 | Danh mục đàn, model, serial, tình trạng, giá bán và lịch sử | `/warehouse-management/instruments`, `/api/v1/instruments`, `/api/v1/instrument-selling-prices` |
| FE2 | Kho/vị trí, sơ đồ, chuyển kho, sắp xếp và lịch sử kho | `/warehouse-location`, `/api/v1/inventory`, `/api/v1/warehouse-locations` |
| FE3 | Phân công, sửa chữa, báo cáo, linh kiện và duyệt kết quả | `/repair`, `/staff/repair-tasks`, `/api/v1/repair-orders`, `/api/v1/business-inventory` |
| FE4 | Danh mục linh kiện, phiếu, lô, mua và cấp phát/trả | `/repair-materials`, `/api/v1/spare-parts`, `/api/v1/spare-part-purchases` |
| FE5 | Quản lý nhà cung cấp và chứng từ mua/nhập Contract–Invoice | `/supplier-batch-management`, `/api/v1/sales-contracts`, `/api/v1/invoices` |
| FE6 | Tiếp nhận, thiếu/giao bù, kiểm kê và điều chỉnh kho | `/inventory-audit`, `/api/v1/receiving/records`, `/api/v1/inventory-audit-tasks` |
| FE7 | Dashboard, báo cáo và thu chi nội bộ | `/owner/dashboard`, `/report`, `/accounting`, `/employee-salaries` |
| FE8 | User, role, permission và nhóm quyền | `/personnel-management`, `/role-permissions`, `/api/v1/users`, `/api/v1/roles` |
| FE9 | JWT, hồ sơ, mật khẩu, thông báo và vận hành | `/login`, `/profile-management`, `/api/v1/auth`, `/health`, Socket.IO |
| Bán/giao/hậu mãi | Tạo đơn xuất, bàn giao, giao hàng, bảo hành, hoàn hàng và hoàn tiền | `/outbound-orders`, `/dispatch-orders`, `/after-sales`, `/staff/return-storage` |

Tên route giao diện có chữ batch còn được giữ để tương thích điều hướng. Nội dung nghiệp vụ hiện dựa trên Sales Contract và Commercial Invoice. Nguồn lô Batch/PO và điều chỉnh giá bán theo phiên bản đã ngừng hoạt động, trả `410` tại các endpoint còn giữ tương thích.

## Nhập hàng từ Contract và Invoice

<a id="receiving-against-a-commercial-invoice-uc-56uc-59"></a>

1. Người dùng chọn chứng từ, mở PDF/Excel theo parser tương ứng, đối chiếu và chỉnh bản nháp. PDF được xử lý qua PDF.js; trang cần OCR dùng Tesseract và giao diện rà soát chung.
2. Contract kiểm tra serial trước khi lưu. Backend kiểm tra lại để phát hiện trùng với kho hoặc lặp trong hợp đồng. Nhận diện giao bù theo model trong phạm vi nhà cung cấp là một bước riêng với kiểm tra serial.
3. Invoice có thể nhập trực tiếp hoặc gắn Contract. Người dùng khai báo hàng thực nhận, kết quả kiểm tra, vị trí và cách xử lý `full`, `deduct`, `compensation`.
4. `POST /api/v1/receiving/records/finalize-invoice` kiểm tra chứng từ và ô đích, ghi đàn thực nhận cùng giao dịch Receipt, cập nhật phụ kiện/linh kiện liên quan và trạng thái chứng từ trong transaction.
5. Khi đủ điều kiện khôi phục phiếu đã lưu khấu trừ nhưng chưa ghi tồn, dùng `POST /api/v1/receiving/records/finalize-invoice/{recordId}/recover-deduction`. Cờ `canRecoverInvoiceDeduction` được tính ở truy vấn chi tiết.
6. Bản gốc có API upload riêng sau khi lưu chứng từ. File Contract là PDF; Invoice hỗ trợ PDF, Excel, CSV, TXT theo kiểm tra của handler. Không coi thao tác xem trước/OCR là thao tác lưu server.

[Serial và giao bù](inbound-compensation-model-and-contract-serial.md) · [Khôi phục khấu trừ](inbound-invoice-deduction-recovery.md) · [PDF scan](inbound-scanned-pdf.md)

## Bán, xuất và giao hàng

Đơn xuất kiểm tra người tạo, dữ liệu đàn, vị trí, tình trạng và FIFO trước khi giữ hàng. Các bước lựa chọn, lấy hàng, sửa chữa trước xuất, xác nhận bàn giao và finalize có điều kiện vai trò/trạng thái riêng. Chốt xuất chuyển sang quản lý giao hàng bằng DispatchOrder.

Dispatch theo dõi thông tin giao, thanh toán, tình trạng giao và hậu mãi. Luồng trả hàng có xác nhận hàng về, phân công sửa/kiểm tra, xử lý kết quả và cất kho. Các thao tác hoàn tiền, phụ kiện hoàn và trả linh kiện liên kết dữ liệu từng đơn/từng serial; endpoint cũ chỉ còn NonAction không được coi là API đang mở.

Sale chỉ nhận phần nội dung kỹ thuật được backend cho phép. Từ màn hình hoặc API không được suy ra quyền xem toàn bộ báo cáo sửa chữa.

[Outbound controller](../backend/PianoBeauty.API/Controllers/OutboundOrdersController.cs) · [Dispatch controller](../backend/PianoBeauty.API/Controllers/DispatchOrdersController.cs) · [Dispatch repository](../backend/PianoBeauty.Infrastructure/Persistence/Repositories/Dispatch)

## Sửa chữa và vật tư

RepairOrder, RepairAssignment và RepairDetail lưu công việc, người thực hiện, deadline và báo cáo. Nhiệm vụ quá hạn yêu cầu lý do/xử lý theo workflow. Linh kiện được phân bổ từ lot, ghi lượng sử dụng và trả phần thừa. Kết quả hoàn thành hoặc không thể sửa ảnh hưởng condition/status của đàn và vị trí cất kho. Có luồng yêu cầu sửa lại và nghiệp vụ sửa tận nơi/bảo hành gắn đơn giao hàng.

[RepairOrder](../backend/PianoBeauty.Domain/Entities/RepairOrder.cs) · [BusinessInventory controller](../backend/PianoBeauty.API/Controllers/BusinessInventoryController.cs)

## Kiểm kê và điều chỉnh

Nhiệm vụ kiểm kê có người giao/người thực hiện, dữ liệu đếm, báo cáo và yêu cầu gia hạn. Áp dụng thay đổi kho theo luồng xét duyệt có dấu vết riêng. `inventory-audit-tasks`, `business-inventory/stocktakes` và `inventory/adjustments` là các nhóm API riêng.

Phiếu Lost/Damaged mới ở Pending, số lượng bằng 1. Tạo đồng thời cho cùng đàn được tuần tự hóa để giữ tối đa một phiếu Pending qua entry point hiện hành. Duyệt khóa theo đàn và kiểm tra lại trạng thái, chặn Sold/Scrapped/Lost/Dispatching. Lost xóa vị trí và đặt Lost; Damaged đặt Used/Out-for-repair. Từ chối yêu cầu lý do. Hạn mức duyệt theo giá trị tiền chưa được handler áp dụng.

## Sắp xếp kho

#### UC-14 instrument-cell display rules

- An occupied instrument cell displays `"<BrandName> <ModelName>"` (for example, `"Yamaha U3"`).
- `InstrumentId` and `InventoryNumber` are not used as the cell's primary label.
- If only one of `BrandName` or `ModelName` is available, the available value is displayed. If both are unavailable, the cell displays `"Đàn chưa xác định"`.
- An empty cell displays `"Còn trống"`.
- The location code and cell number remain visible because they identify the warehouse location, not the instrument.
- The location-detail view may show `InventoryNumber` and `SerialNumber` as secondary traceability information.

#### UC-16 warehouse-arrangement modes

- The instrument warehouse-location screen provides a `"Sắp xếp kho"` button to users with `inventory.write` permission.
- Selecting the button opens two choices:
  - `"Sắp xếp thủ công"`: available in the current release.
  - `"Sắp xếp thông minh"`: opens a read-only preview. It never moves an instrument until the user selects `"Áp dụng đề xuất"`.
- Manual arrangement is available only for instrument locations in the current release. It represents a real inventory transfer, not a visual-only reorder.
- In manual mode, occupied instrument cells are draggable. Active, empty instrument cells are valid drop targets and are visually highlighted while dragging.
- Empty, inactive, archived, or non-instrument cells cannot be dragged as a source. The current source cell and an occupied, inactive, archived, or non-instrument target cell cannot accept a drop.
- Dropping an instrument on a valid target opens a confirmation dialog showing `BrandName + ModelName`, the source location code, and the target location code.
- Confirming calls the inventory-transfer operation. The UI updates the map only after the server confirms success; cancelling or receiving an error leaves the original arrangement unchanged.
- A successful move appends the normal `TransferOut` and `TransferIn` history records. Manual arrangement does not bypass inventory auditing.
- Manual mode remains active after a successful move so the user can arrange multiple instruments. The user exits with a `"Hoàn tất"` action.
- If the target becomes occupied or otherwise invalid before confirmation completes, the server rejects the transfer and the UI reloads the affected warehouse-location data.

#### UC-16B smart-arrangement rules

- Smart arrangement is deterministic and rule-based; it does not use machine learning.
- Only active `INSTRUMENT` cells and placed instruments are included. Instruments in `Sold`, `Scrapped`, or `Dispatching` status are kept in place and shown as warnings.
- `Condition = New` / `Mới` belongs to `"Khu vực Đàn Mới"`. `Used` / `Cũ` / `Secondhand` / `Refurbished` belongs to `"Khu vực Đàn Cũ"`. Unknown conditions are excluded with a warning rather than guessed.
- Inside each condition area, every Brand is assigned a separate aisle named `"Dãy <BrandName>"`. Existing active cells are reused; UC-16B does not archive or delete surplus cells.
- Within one condition-and-Brand aisle, occupied cells are compacted toward the lowest cell sequence. For example, if cells 1–10 are occupied except cell 5, the proposal moves the instrument at cell 10 to cell 5.
- A proposal only uses destinations that are empty in its preview snapshot. It never proposes a direct instrument-to-instrument swap.
- `"Xem trước"` is read-only and shows condition areas, Brand aisles, location metadata changes, instrument moves, and warnings.
- `"Áp dụng đề xuất"` sends the preview `planId`. The server locks the relevant locations, rebuilds the plan, and rejects a stale plan with `409`; the user must preview again.
- Applying a valid proposal updates location `Zone` / `Aisle` metadata and performs every instrument move in one database transaction. Each move appends the normal paired `TransferOut` and `TransferIn` history rows with reference type `SmartInventoryArrangement`.
- If any apply step fails, all location metadata, instrument locations, and movement history from that plan are rolled back.

## Thu chi và báo cáo

Nhóm `accounting` yêu cầu BUSINESS_OWNER hoặc ADMIN tại controller. Có nguồn tiền, cấu hình lương, bảng lương, thu chi, dữ liệu đơn hàng và báo cáo. Các API dashboard/report có scope riêng theo handler và người gọi; danh sách route hiện hành nằm trong [API contracts](api-contracts.md).

## Tài khoản và vận hành

Đăng nhập trả JWT access token và một role cùng permissions. Các màn hình quên mật khẩu/OTP/đặt lại mật khẩu dùng API và email queue hiện có. Socket.IO xác thực token, kiểm tra origin và phát tín hiệu thay đổi; trình duyệt tải dữ liệu nghiệp vụ lại qua API.

Compose hiện có healthcheck cho MySQL, API, web và realtime. Web chờ API/realtime healthy. Backend tạo migration bundle bằng EF tooling; cấu hình JWT được kiểm tra khi chạy API HTTP. [Product scope](product-vision.md) · [Vai trò](user-roles.md)
