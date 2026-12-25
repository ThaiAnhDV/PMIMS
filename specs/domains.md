# Mô hình miền hiện hành

Đối chiếu code tại `d7c948a`. Tên trong bảng là entity C#; tên bảng SQL theo EF configuration và migrations. Các trạng thái lưu dưới dạng chuỗi cần giữ nguyên chữ hoa/thường mà từng workflow sử dụng.

## Các nhóm dữ liệu

| Miền | Entity chính | Vai trò |
|---|---|---|
| Tài khoản | User, Role, Permission, RolePermission, PermissionGroup, PasswordResetRequest | Danh tính và phân quyền |
| Danh mục | Brand, InstrumentType, InstrumentModel, Supplier, Warehouse, WarehouseLocation, WarehouseFloorPlan | Định danh model và vị trí vật lý |
| Chứng từ nhập | SalesContract, CommercialInvoice, SalesContractOriginalPdf, CommercialInvoiceOriginalFile | Hợp đồng, hóa đơn, nội dung dòng nhập và file gốc |
| Tiếp nhận | ReceivingRecord, ReceivingQuantityEntry, ReceivingInstrument, ReceivingInspection, InspectionItem | Hàng thực nhận, vị trí đích, kiểm tra và liên kết đàn đã ghi tồn |
| Tồn kho | Instrument, InventoryTransaction, StockAdjustment | Đàn vật lý, sổ giao dịch và phiếu điều chỉnh |
| Bán/giao hàng | OutboundOrder, OrderHandover, DispatchOrder, OutboundOrderPaymentDetails | Đơn xuất, bàn giao, giao hàng và thanh toán |
| Sửa chữa | RepairOrder, RepairAssignment, RepairDetail, RepairPart, Inspection, InstrumentAssessment | Phân công, chẩn đoán, vật tư, kết quả và xét duyệt |
| Linh kiện/phụ kiện | SparePart, SparePartLot, SparePartNote, SparePartNoteItem, SparePartIssue, SparePartIssueAllocation, RepairMaterialAllocation, SparePartPurchaseReceipt, Accessory | Danh mục, lô, cấp phát, sử dụng/trả và mua linh kiện |
| Kiểm kê | InventoryAuditTask, InventoryAuditStockApplication, StocktakeSession, StocktakeLine | Nhiệm vụ và dữ liệu kiểm đếm, dấu vết áp dụng cập nhật kho |
| Thu chi | MoneySource, SalarySetting, PayrollEntry, CashEntry | Nguồn tiền, cấu hình lương, bảng lương và bút toán thu/chi nội bộ |
| Dữ liệu workflow | OperationalState, BusinessAuditEntry và các trường JSON như OutboundOrder.WorkflowData | Trạng thái bổ sung, hậu mãi và dấu vết thao tác |

Danh sách trên bao gồm nhiều entity khai báo chung trong [BusinessOperations.cs](../backend/PianoBeauty.Domain/Entities/BusinessOperations.cs). [Toàn bộ entity](../backend/PianoBeauty.Domain/Entities) · [DbContext và cấu hình](../backend/PianoBeauty.Infrastructure/Persistence)

## Đàn, vị trí và giao dịch

`Instrument` là một cây đàn có `InventoryNumber`, serial khi có, model, condition, status và `LocationId` có thể rỗng. Brand được liên kết qua model. `InventoryNumber` có unique index; `SerialNumber` có index thường, còn kiểm tra trùng thuộc các luồng nhập/đối chiếu. Không suy ra unique constraint SQL cho serial từ kiểm tra nghiệp vụ.

Các giá trị condition được chuẩn hóa gồm `New`, `Used`, `Repaired`, `Unrepairable`. Các workflow có thể dùng status `Available`, `Reserved`, `Dispatching`, `Sold`, `Out-for-repair`, `Under-repair`, `PendingInspection`, `AwaitingRestock`, `PendingDisposal`, `Lost`, `Scrapped` và một số giá trị tiếng Việt cũ. Condition và status là hai thông tin riêng.

Điều kiện xuất cần vị trí kho và được kiểm tra theo `InventoryLifecycle.CanIssue`. FIFO so theo model và condition đã chuẩn hóa, sắp `ReceivedAt ?? CreatedAt` rồi `InstrumentId`. Hàng thanh lý áp dụng nhánh liquidation riêng. Trạng thái đàn là concurrency token để phát hiện thay đổi khi ghi.

`InventoryTransaction` ghi loại giao dịch, đàn, vị trí đi/đến, tham chiếu chứng từ, người thực hiện và thời gian. Entity này không có trường quantity; đàn được theo dõi từng cây. Các luồng nghiệp vụ bổ sung dòng lịch sử cho Receipt, TransferOut/TransferIn, Adjustment và các thao tác xuất/hoàn tương ứng.

Vị trí loại `INSTRUMENT` được kiểm tra sức chứa và chiếm chỗ trong nghiệp vụ. Sắp xếp thông minh có preview `planId`; apply khóa vị trí, kiểm tra lại snapshot và ghi metadata cùng giao dịch chuyển trong transaction.

[Instrument configuration](../backend/PianoBeauty.Infrastructure/Persistence/Configurations/InstrumentConfiguration.cs) · [InventoryTransaction configuration](../backend/PianoBeauty.Infrastructure/Persistence/Configurations/InventoryTransactionConfiguration.cs) · [InventoryLifecycle](../backend/PianoBeauty.Domain/InventoryLifecycle.cs)

## Phiếu điều chỉnh

Phiếu có `AdjustmentType = Lost | Damaged`, `Quantity = 1`, trạng thái `Pending → Approved | Rejected`. Tạo phiếu kiểm tra đàn, lý do, loại và phiếu Pending hiện có trong transaction khóa theo đàn.

Duyệt đọc lại trạng thái trong cùng transaction và chặn đàn `Sold`, `Scrapped`, `Lost`, `Dispatching`. Lost đặt đàn `Lost` và xóa vị trí. Damaged đặt condition `Used`, status `Out-for-repair` và ghi ghi chú. Duyệt tạo giao dịch Adjustment rồi gắn `ReferenceTransactionId`; từ chối cập nhật phiếu và lý do.

[Create](../backend/PianoBeauty.Application/Features/Inventory/Commands/CreateStockAdjustmentCommand.cs) · [Approve](../backend/PianoBeauty.Application/Features/Inventory/Commands/ApproveStockAdjustmentCommand.cs) · [Repository](../backend/PianoBeauty.Infrastructure/Persistence/Repositories/StockAdjustmentRepository.cs)

## Trạng thái chứng từ và sửa chữa

- Sales Contract và Commercial Invoice lưu nội dung chứng từ và liên kết phiếu nhận. Khi chốt Invoice, phiếu và giao dịch kho quyết định đã ghi tồn hay chưa. Chứng từ có thể chứa thông tin thiếu, khấu trừ và giao bù.
- ReceivingRecordStatus còn khai báo các trạng thái cũ `PendingPlacement`, `InTransitToWarehouse`, `AwaitingWarehouseConfirmation`. Luồng Invoice hiện chốt trực tiếp qua finalize-invoice. Việc enum-like class còn hằng số không xác lập một endpoint giao việc xếp kho đang hoạt động.
- RepairOrder dùng mã trạng thái hoa như `PENDING`, `COMPLETED`, `CANCELLED`, `REJECTED`, `UNREPAIRABLE`. Phân công, hạn xử lý, báo cáo và linh kiện có điều kiện riêng. Không có entity `QualityCheck` như mô hình SRS cũ; dữ liệu kiểm tra dùng Inspection/RepairDetail và workflow xét duyệt.
- DispatchOrder khởi tạo `PendingDispatch`; các bước giao hàng dùng `Delivering`, `Delivered`, `Returning`, `Returned`. PaymentStatus khởi tạo `Unpaid`; luồng còn dùng `Deposit`, `Paid`, `Refunded`. Chuyển trạng thái bị ràng buộc bởi handler và dữ liệu từng serial.

[Receiving statuses](../backend/PianoBeauty.Domain/ReceivingRecordStatus.cs) · [RepairOrder](../backend/PianoBeauty.Domain/Entities/RepairOrder.cs) · [Dispatch operations](../backend/PianoBeauty.Infrastructure/Persistence/Repositories/Dispatch)

## Schema đang sử dụng và dữ liệu cũ

Bảy bảng `MoneySources`, `SalarySettings`, `PayrollEntries`, `CashEntries`, `StocktakeSessions`, `StocktakeLines`, `StockAdjustments` phục vụ API hiện tại và được giữ trong đường nâng cấp đã sửa. Migration RestoreActiveAccountingAndInventoryTables tạo lại các bảng thiếu trên hệ thống đã chạy bản xóa trước đó. Dữ liệu đã bị xóa cần nguồn backup để khôi phục.

Batch, BatchItem và một số entity giá/nguồn lô còn trong mã lịch sử. Nhập hàng hiện dùng Contract/Invoice; các command/query nguồn lô Batch/PO đã gỡ trả `410`.
