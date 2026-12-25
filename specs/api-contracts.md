# Hợp đồng API hiện hành

Đối chiếu code tại `d7c948a` và OpenAPI của API local cùng bản code. Danh mục gồm **279 operation trên 188 path**. Mọi method/path đã được kiểm tra với attribute HTTP trong controller.

## Quy ước

- API nghiệp vụ dùng `/api/v1`. Docker local phục vụ HTTP tại `http://localhost:5080`; TLS và URL public phụ thuộc triển khai.
- Xác thực bằng `Authorization: Bearer <token>`. Điều kiện role và permission được kết hợp từ controller, action và handler.
- ID có thể là số, chuỗi hoặc GUID. Pagination, sorting, filter và dạng response phụ thuộc endpoint. JSON dùng camelCase; DateTime trả UTC.
- Upload dùng multipart/form-data, download trả file và có endpoint hỗ trợ range. File gốc được upload bằng API riêng sau khi lưu chứng từ.
- API hiện có nhiều dạng lỗi gồm `{ "message": "..." }`, `{ "error": { "code": "...", "message": "..." } }` và ProblemDetails khi model không hợp lệ. Exception middleware trả `statusCode`, `message`, `detailed`, `traceId`; business conflict, concurrency và duplicate key được ánh xạ 409.
- Mã trả về có thể gồm 200, 201, 204, 400, 401, 403, 404, 409, 410, 422, 429, 500 theo action. Annotation OpenAPI chưa mô tả hết các nhánh lỗi trong handler.
- Chống lặp được triển khai riêng theo transaction, trạng thái, tham chiếu chứng từ hoặc request key nghiệp vụ. Không có cơ chế Idempotency-Key và audit middleware toàn cục như tài liệu thiết kế cũ.

[Controller](../backend/PianoBeauty.API/Controllers) · [Handler](../backend/PianoBeauty.Application/Features) · [Middleware lỗi](../backend/PianoBeauty.API/Middleware/GlobalExceptionMiddleware.cs) · [OpenAPI local](http://localhost:5080/swagger/v1/swagger.json). Swagger được bật trong Development.

## Đăng nhập và hồ sơ

`POST /api/v1/auth/login` nhận `email`, `password`. Response thành công có hình dạng sau.

```json
{"accessToken":"...","expiresIn":18000,"tokenType":"Bearer","user":{"id":1,"username":"user","email":"user@example.com","fullName":"Tên người dùng","role":"SALE_STAFF","permissions":["inventory.read"]}}
```

`expiresIn` phụ thuộc cấu hình và tính theo giây. Hồ sơ dùng GET/PUT `/api/v1/auth/me`; đổi mật khẩu dùng POST `/api/v1/auth/change-password`. Controller còn cung cấp forgot-password và reset-password. Logout frontend xóa phiên. API hiện chưa khai báo auth/logout hoặc auth/refresh. [Quy tắc tài khoản](user-roles.md)

## Nhập Invoice và tương thích dữ liệu cũ

<a id="invoice-receiving-workflow"></a>

`POST /api/v1/receiving/records/finalize-invoice` chốt hàng thực nhận với `full`, `deduct`, `compensation`. `POST /api/v1/receiving/records/finalize-invoice/{recordId}/recover-deduction` khôi phục ca đã khấu trừ và chưa ghi tồn. Cả hai cần inventory.read và inventory.write; nhập linh kiện còn kiểm tra quyền master data. [Đặc tả khôi phục](inbound-invoice-deduction-recovery.md)

Các API nguồn lô Batch/PO và đổi giá theo phiên bản còn giữ route nhưng handler trả 410. Phương thức `[NonAction]` như ConfirmRefundItems không xuất hiện trong danh mục endpoint.

## Danh mục endpoint

Cột quyền ghi attribute ở controller và action. Dấu ` + ` nghĩa là cần thỏa mãn mọi điều kiện; trong cùng một tập role chỉ cần một role. `JWT` chỉ mô tả tầng xác thực. Handler còn kiểm tra phân công và trạng thái. Controller Auth có AllowAnonymous, nhưng thao tác hồ sơ/đổi mật khẩu kiểm tra người gọi trong handler. Query và body lấy từ schema OpenAPI.

### Accessories

[Controller](../backend/PianoBeauty.API/Controllers/AccessoriesController.cs)

| Method và path | Quyền attribute | Query | Body |
|---|---|---|---|
| `GET /api/v1/accessories` | inventory.read | `search`, `category`, `locationId` | `—` |
| `POST /api/v1/accessories` | inventory.read + inventory.write | — | `CreateAccessoryDto` |
| `DELETE /api/v1/accessories/{id}` | inventory.read + inventory.write | — | `—` |
| `GET /api/v1/accessories/{id}` | inventory.read | — | `—` |
| `PUT /api/v1/accessories/{id}` | inventory.read + inventory.write | — | `UpdateAccessoryDto` |

### Accounting

[Controller](../backend/PianoBeauty.API/Controllers/AccountingController.cs)

| Method và path | Quyền attribute | Query | Body |
|---|---|---|---|
| `GET /api/v1/accounting/employees` | role ∈ {BUSINESS_OWNER,ADMIN} | — | `—` |
| `GET /api/v1/accounting/entries` | role ∈ {BUSINESS_OWNER,ADMIN} | — | `—` |
| `POST /api/v1/accounting/entries` | role ∈ {BUSINESS_OWNER,ADMIN} | — | `CashInput` |
| `GET /api/v1/accounting/orders` | role ∈ {BUSINESS_OWNER,ADMIN} | — | `—` |
| `POST /api/v1/accounting/orders/{id}/completion` | role ∈ {BUSINESS_OWNER,ADMIN} | — | `DeliveryInput` |
| `POST /api/v1/accounting/orders/{id}/delivery` | role ∈ {BUSINESS_OWNER,ADMIN} | — | `—` |
| `POST /api/v1/accounting/orders/{id}/reconcile-history` | role ∈ {BUSINESS_OWNER,ADMIN} | — | `HistoricalOrderInput` |
| `GET /api/v1/accounting/payroll` | role ∈ {BUSINESS_OWNER,ADMIN} | — | `—` |
| `POST /api/v1/accounting/payroll` | role ∈ {BUSINESS_OWNER,ADMIN} | — | `PayrollInput` |
| `GET /api/v1/accounting/reports` | role ∈ {BUSINESS_OWNER,ADMIN} | `from`, `to` | `—` |
| `POST /api/v1/accounting/salaries` | role ∈ {BUSINESS_OWNER,ADMIN} | — | `SalaryInput` |
| `GET /api/v1/accounting/sources` | role ∈ {BUSINESS_OWNER,ADMIN} | — | `—` |
| `POST /api/v1/accounting/sources` | role ∈ {BUSINESS_OWNER,ADMIN} | — | `SourceInput` |

### Addresses

[Controller](../backend/PianoBeauty.API/Controllers/AddressesController.cs)

| Method và path | Quyền attribute | Query | Body |
|---|---|---|---|
| `GET /api/v1/addresses/reverse` | inventory.read | `latitude`, `longitude` | `—` |
| `GET /api/v1/addresses/search` | inventory.read | `query` | `—` |

### Auth

[Controller](../backend/PianoBeauty.API/Controllers/AuthController.cs)

| Method và path | Quyền attribute | Query | Body |
|---|---|---|---|
| `POST /api/v1/auth/change-password` | AllowAnonymous | — | `ChangeOwnPasswordDto` |
| `POST /api/v1/auth/forgot-password` | AllowAnonymous | — | `ForgotPasswordRequestDto` |
| `POST /api/v1/auth/login` | AllowAnonymous | — | `LoginRequestDto` |
| `GET /api/v1/auth/me` | AllowAnonymous | — | `—` |
| `PUT /api/v1/auth/me` | AllowAnonymous | — | `UpdateOwnProfileDto` |
| `POST /api/v1/auth/reset-password` | AllowAnonymous | — | `ResetPasswordDto` |

### Brands

[Controller](../backend/PianoBeauty.API/Controllers/BrandsController.cs)

| Method và path | Quyền attribute | Query | Body |
|---|---|---|---|
| `GET /api/v1/brands` | master-data.read | `isActive` | `—` |
| `POST /api/v1/brands` | master-data.read + master-data.write | — | `CreateBrandDto` |
| `DELETE /api/v1/brands/{id}` | master-data.read + master-data.write | — | `—` |
| `GET /api/v1/brands/{id}` | master-data.read | — | `—` |
| `PUT /api/v1/brands/{id}` | master-data.read + master-data.write | — | `UpdateBrandDto` |

### BusinessInventory

[Controller](../backend/PianoBeauty.API/Controllers/BusinessInventoryController.cs)

| Method và path | Quyền attribute | Query | Body |
|---|---|---|---|
| `GET /api/v1/business-inventory/assessments` | role ∈ {BUSINESS_OWNER,ADMIN,REPAIR_TECHNICIAN} | `repairOrderId`, `instrumentId` | `—` |
| `POST /api/v1/business-inventory/assessments` | role ∈ {REPAIR_TECHNICIAN,ADMIN,BUSINESS_OWNER} | — | `CreateInstrumentAssessmentDto` |
| `POST /api/v1/business-inventory/assessments/{id}/review` | role ∈ {BUSINESS_OWNER,ADMIN} | — | `ReviewBusinessInventoryDto` |
| `GET /api/v1/business-inventory/instrument-groups` | role ∈ {BUSINESS_OWNER,ADMIN,WAREHOUSE_STAFF,REPAIR_TECHNICIAN,SALE_STAFF} | — | `—` |
| `PUT /api/v1/business-inventory/instrument-groups/{id}/selling-price` | role ∈ {BUSINESS_OWNER,ADMIN} | — | `UpdateSellingPriceDto` |
| `GET /api/v1/business-inventory/on-site-repair-materials` | role ∈ {BUSINESS_OWNER,ADMIN,REPAIR_TECHNICIAN,WAREHOUSE_STAFF} | — | `—` |
| `POST /api/v1/business-inventory/orders/{id}/approve-incidents` | role ∈ {BUSINESS_OWNER,ADMIN} | — | `—` |
| `PUT /api/v1/business-inventory/orders/{id}/prices` | role ∈ {BUSINESS_OWNER,ADMIN} | — | `UpdateOutboundOrderPricesDto` |
| `GET /api/v1/business-inventory/part-groups` | role ∈ {BUSINESS_OWNER,ADMIN,WAREHOUSE_STAFF,REPAIR_TECHNICIAN} | — | `—` |
| `GET /api/v1/business-inventory/part-lot-sources` | role ∈ {BUSINESS_OWNER,ADMIN} | — | `—` |
| `POST /api/v1/business-inventory/part-lots/reconcile` | role ∈ {BUSINESS_OWNER,ADMIN} | — | `ReconcilePartLotDto` |
| `GET /api/v1/business-inventory/part-recommendations/{id}` | role ∈ {BUSINESS_OWNER,ADMIN,WAREHOUSE_STAFF,REPAIR_TECHNICIAN} | `quantity` | `—` |
| `GET /api/v1/business-inventory/repair-material-requests` | role ∈ {BUSINESS_OWNER,ADMIN,REPAIR_TECHNICIAN,WAREHOUSE_STAFF} | — | `—` |
| `GET /api/v1/business-inventory/repair-materials` | role ∈ {BUSINESS_OWNER,ADMIN,REPAIR_TECHNICIAN,WAREHOUSE_STAFF} | `repairOrderId` | `—` |
| `POST /api/v1/business-inventory/repair-materials/{id}/usage` | role ∈ {REPAIR_TECHNICIAN,ADMIN} | — | `UpdateMaterialUsageDto` |
| `POST /api/v1/business-inventory/repair-orders/{repairOrderId}/review-unrepairable` | role ∈ {BUSINESS_OWNER,ADMIN} | — | `ReviewBusinessInventoryDto` |
| `POST /api/v1/business-inventory/repairs/{id}/issue-materials` | role ∈ {WAREHOUSE_STAFF,ADMIN,REPAIR_TECHNICIAN,BUSINESS_OWNER} | — | `IssueRepairMaterialsDto` |
| `GET /api/v1/business-inventory/repairs/{id}/review` | role ∈ {BUSINESS_OWNER,ADMIN,REPAIR_TECHNICIAN} | — | `—` |
| `GET /api/v1/business-inventory/returns` | role ∈ {BUSINESS_OWNER,ADMIN,WAREHOUSE_STAFF,REPAIR_TECHNICIAN} | — | `—` |
| `POST /api/v1/business-inventory/returns` | role ∈ {BUSINESS_OWNER,ADMIN} | — | `CreateCustomerReturnDto` |
| `POST /api/v1/business-inventory/returns/{id}/inspect` | role ∈ {REPAIR_TECHNICIAN,ADMIN} | — | `InspectCustomerReturnDto` |
| `POST /api/v1/business-inventory/returns/{id}/receive` | role ∈ {WAREHOUSE_STAFF,ADMIN} | — | `ReceiveCustomerReturnDto` |
| `GET /api/v1/business-inventory/spare-part-issues` | role ∈ {BUSINESS_OWNER,ADMIN,REPAIR_TECHNICIAN,WAREHOUSE_STAFF} | — | `—` |
| `GET /api/v1/business-inventory/stocktakes` | role ∈ {BUSINESS_OWNER,ADMIN,WAREHOUSE_STAFF} | — | `—` |
| `POST /api/v1/business-inventory/stocktakes` | role ∈ {BUSINESS_OWNER,ADMIN} | — | `CreateStocktakeDto` |
| `POST /api/v1/business-inventory/stocktakes/{id}/review` | role ∈ {BUSINESS_OWNER,ADMIN} | — | `ReviewBusinessInventoryDto` |
| `POST /api/v1/business-inventory/stocktakes/{id}/submit` | role ∈ {WAREHOUSE_STAFF,ADMIN} | — | `StocktakeCountDto[]` |

### DispatchOrders

[Controller](../backend/PianoBeauty.API/Controllers/DispatchOrdersController.cs)

| Method và path | Quyền attribute | Query | Body |
|---|---|---|---|
| `GET /api/v1/dispatch-orders` | role ∈ {BUSINESS_OWNER,ADMIN,WAREHOUSE_STAFF,REPAIR_TECHNICIAN,SALE_STAFF} | — | `—` |
| `PUT /api/v1/dispatch-orders/{id}` | role ∈ {BUSINESS_OWNER,ADMIN,WAREHOUSE_STAFF,REPAIR_TECHNICIAN,SALE_STAFF} | — | `UpdateDispatchOrderDto` |
| `POST /api/v1/dispatch-orders/{id}/assign-return` | role ∈ {BUSINESS_OWNER,ADMIN,WAREHOUSE_STAFF,REPAIR_TECHNICIAN,SALE_STAFF} + role ∈ {BUSINESS_OWNER,ADMIN} | — | `AssignDispatchReturnDto` |
| `GET /api/v1/dispatch-orders/{id}/invoice-export` | role ∈ {BUSINESS_OWNER,ADMIN,WAREHOUSE_STAFF,REPAIR_TECHNICIAN,SALE_STAFF} | `includeSellerDetails` | `—` |
| `POST /api/v1/dispatch-orders/{id}/onsite-liquidation` | role ∈ {BUSINESS_OWNER,ADMIN,WAREHOUSE_STAFF,REPAIR_TECHNICIAN,SALE_STAFF} + role ∈ {REPAIR_TECHNICIAN} | — | `StoreOnSiteFailureDto` |
| `POST /api/v1/dispatch-orders/{id}/return-arrived` | role ∈ {BUSINESS_OWNER,ADMIN,WAREHOUSE_STAFF,REPAIR_TECHNICIAN,SALE_STAFF} + role ∈ {SALE_STAFF} | — | `ConfirmDispatchReturnArrivalDto` |
| `GET /api/v1/dispatch-orders/{id}/return-tasks` | role ∈ {BUSINESS_OWNER,ADMIN,WAREHOUSE_STAFF,REPAIR_TECHNICIAN,SALE_STAFF} + role ∈ {BUSINESS_OWNER,ADMIN,WAREHOUSE_STAFF} | — | `—` |
| `POST /api/v1/dispatch-orders/{id}/store-return` | role ∈ {BUSINESS_OWNER,ADMIN,WAREHOUSE_STAFF,REPAIR_TECHNICIAN,SALE_STAFF} + role ∈ {WAREHOUSE_STAFF} | — | `StoreDispatchReturnDto` |
| `POST /api/v1/dispatch-orders/{id}/warranty` | role ∈ {BUSINESS_OWNER,ADMIN,WAREHOUSE_STAFF,REPAIR_TECHNICIAN,SALE_STAFF} + role ∈ {SALE_STAFF} | — | `CreateDispatchWarrantyDto` |
| `POST /api/v1/dispatch-orders/{id}/warranty/{requestId}/report` | role ∈ {BUSINESS_OWNER,ADMIN,WAREHOUSE_STAFF,REPAIR_TECHNICIAN,SALE_STAFF} + role ∈ {REPAIR_TECHNICIAN} | — | `ReportDispatchWarrantyDto` |

### Health

| Method và path | Quyền attribute | Query | Body |
|---|---|---|---|
| `GET /health` | AllowAnonymous | — | `—` |

### InspectionItems

[Controller](../backend/PianoBeauty.API/Controllers/InspectionItemsController.cs)

| Method và path | Quyền attribute | Query | Body |
|---|---|---|---|
| `GET /api/v1/inspection-items` | inspection.read | `inspectionId` | `—` |
| `POST /api/v1/inspection-items` | inspection.read + inspection.write | — | `CreateInspectionItemDto` |
| `DELETE /api/v1/inspection-items/{id}` | inspection.read + inspection.write | — | `—` |
| `GET /api/v1/inspection-items/{id}` | inspection.read | — | `—` |
| `PUT /api/v1/inspection-items/{id}` | inspection.read + inspection.write | — | `UpdateInspectionItemDto` |

### Inspections

[Controller](../backend/PianoBeauty.API/Controllers/InspectionsController.cs)

| Method và path | Quyền attribute | Query | Body |
|---|---|---|---|
| `GET /api/v1/inspections` | inspection.read | `instrumentId`, `inspectorId`, `result` | `—` |
| `POST /api/v1/inspections` | inspection.read + inspection.write | — | `CreateInspectionDto` |
| `POST /api/v1/inspections/complete` | inspection.read + inspection.write | — | `CompleteInspectionDto` |
| `GET /api/v1/inspections/history` | inspection.read | `instrumentId` | `—` |
| `DELETE /api/v1/inspections/{id}` | inspection.read + inspection.write | — | `—` |
| `GET /api/v1/inspections/{id}` | inspection.read | — | `—` |
| `PUT /api/v1/inspections/{id}` | inspection.read + inspection.write | — | `UpdateInspectionDto` |

### InstrumentModels

[Controller](../backend/PianoBeauty.API/Controllers/InstrumentModelsController.cs)

| Method và path | Quyền attribute | Query | Body |
|---|---|---|---|
| `GET /api/v1/instrument-models` | master-data.read | `brandId`, `instrumentTypeId`, `isActive` | `—` |
| `POST /api/v1/instrument-models` | master-data.read + master-data.write | — | `CreateInstrumentModelDto` |
| `DELETE /api/v1/instrument-models/{id}` | master-data.read + master-data.write | — | `—` |
| `GET /api/v1/instrument-models/{id}` | master-data.read | — | `—` |
| `PUT /api/v1/instrument-models/{id}` | master-data.read + master-data.write | — | `UpdateInstrumentModelDto` |

### InstrumentSellingPrices

[Controller](../backend/PianoBeauty.API/Controllers/InstrumentSellingPricesController.cs)

| Method và path | Quyền attribute | Query | Body |
|---|---|---|---|
| `GET /api/v1/instrument-selling-prices` | role ∈ {BUSINESS_OWNER,ADMIN} | — | `—` |
| `PUT /api/v1/instrument-selling-prices` | role ∈ {BUSINESS_OWNER,ADMIN} | — | `PriceInput` |
| `DELETE /api/v1/instrument-selling-prices/instruments/{instrumentId}` | role ∈ {BUSINESS_OWNER,ADMIN} | — | `—` |
| `GET /api/v1/instrument-selling-prices/instruments/{instrumentId}` | role ∈ {BUSINESS_OWNER,ADMIN} | — | `—` |
| `PUT /api/v1/instrument-selling-prices/instruments/{instrumentId}` | role ∈ {BUSINESS_OWNER,ADMIN} | — | `InstrumentPriceInput` |

### InstrumentTypes

[Controller](../backend/PianoBeauty.API/Controllers/InstrumentTypesController.cs)

| Method và path | Quyền attribute | Query | Body |
|---|---|---|---|
| `GET /api/v1/instrument-types` | master-data.read | `isActive` | `—` |
| `POST /api/v1/instrument-types` | master-data.read + master-data.write | — | `CreateInstrumentTypeDto` |
| `DELETE /api/v1/instrument-types/{id}` | master-data.read + master-data.write | — | `—` |
| `GET /api/v1/instrument-types/{id}` | master-data.read | — | `—` |
| `PUT /api/v1/instrument-types/{id}` | master-data.read + master-data.write | — | `UpdateInstrumentTypeDto` |

### Instruments

[Controller](../backend/PianoBeauty.API/Controllers/InstrumentsController.cs)

| Method và path | Quyền attribute | Query | Body |
|---|---|---|---|
| `GET /api/v1/instruments` | inventory.read | `typeId`, `brandId`, `modelId`, `status`, `condition`, `locationId`, `locationZone`, `locationAisle`, `search`, `age`, `sortBy`, `sortOrder`, `page`, `pageSize` | `—` |
| `POST /api/v1/instruments` | inventory.read + inventory.write | — | `CreateInstrumentDto` |
| `GET /api/v1/instruments/age-options` | inventory.read | — | `—` |
| `GET /api/v1/instruments/summary` | inventory.read | `typeId`, `brandId`, `modelId`, `locationId`, `search` | `—` |
| `DELETE /api/v1/instruments/{id}` | inventory.read + inventory.write | — | `—` |
| `GET /api/v1/instruments/{id}` | inventory.read | — | `—` |
| `PUT /api/v1/instruments/{id}` | inventory.read + inventory.write | — | `UpdateInstrumentDto` |
| `GET /api/v1/instruments/{id}/history` | inventory.read | — | `—` |
| `PATCH /api/v1/instruments/{id}/notes` | inventory.read + inventory.write | — | `UpdateInstrumentNotesDto` |
| `PATCH /api/v1/instruments/{id}/status` | inventory.read + inventory.write | — | `UpdateInstrumentStatusDto` |

### Inventory

[Controller](../backend/PianoBeauty.API/Controllers/InventoryController.cs)

| Method và path | Quyền attribute | Query | Body |
|---|---|---|---|
| `GET /api/v1/inventory/adjustments` | inventory.read | `instrumentId`, `adjustmentType`, `status`, `from`, `to`, `page`, `pageSize` | `—` |
| `POST /api/v1/inventory/adjustments` | inventory.read + inventory.write | — | `CreateStockAdjustmentDto` |
| `GET /api/v1/inventory/adjustments/{id}` | inventory.read | — | `—` |
| `POST /api/v1/inventory/adjustments/{id}/approve` | inventory.read + inventory.adjustment.approve | — | `—` |
| `POST /api/v1/inventory/adjustments/{id}/reject` | inventory.read + inventory.adjustment.approve | — | `RejectStockAdjustmentDto` |
| `POST /api/v1/inventory/outbound` | inventory.read + inventory.write | — | `CreateOutboundTransactionDto` |
| `POST /api/v1/inventory/smart-arrangement/apply` | inventory.read + inventory.write | — | `ApplySmartArrangementDto` |
| `GET /api/v1/inventory/smart-arrangement/preview` | inventory.read | — | `—` |
| `GET /api/v1/inventory/transactions` | inventory.read | `instrumentId`, `type`, `from`, `to`, `performedBy`, `page`, `pageSize` | `—` |
| `POST /api/v1/inventory/transfer` | inventory.read + inventory.write | — | `TransferInventoryDto` |

### InventoryAuditTasks

[Controller](../backend/PianoBeauty.API/Controllers/InventoryAuditTasksController.cs)

| Method và path | Quyền attribute | Query | Body |
|---|---|---|---|
| `GET /api/v1/inventory-audit-tasks` | JWT | — | `—` |
| `POST /api/v1/inventory-audit-tasks` | JWT | — | `object` |
| `POST /api/v1/inventory-audit-tasks/import` | JWT | — | `InventoryAuditLegacyDataDto` |
| `DELETE /api/v1/inventory-audit-tasks/{taskId}` | JWT | — | `—` |
| `PATCH /api/v1/inventory-audit-tasks/{taskId}` | JWT | — | `object` |
| `POST /api/v1/inventory-audit-tasks/{taskId}/extension-request` | JWT | — | `object` |
| `POST /api/v1/inventory-audit-tasks/{taskId}/extension-request/reject` | JWT | — | `—` |
| `GET /api/v1/inventory-audit-tasks/{taskId}/items/{itemKey}/history` | JWT | — | `—` |
| `POST /api/v1/inventory-audit-tasks/{taskId}/report` | JWT | — | `object` |

### InvoiceReceiving

[Controller](../backend/PianoBeauty.API/Controllers/InvoiceReceivingController.cs)

| Method và path | Quyền attribute | Query | Body |
|---|---|---|---|
| `POST /api/v1/receiving/records/finalize-invoice` | inventory.read + inventory.write | — | `FinalizeInvoiceDto` |
| `POST /api/v1/receiving/records/finalize-invoice/{recordId}/recover-deduction` | inventory.read + inventory.write | — | `—` |

### Invoices

[Controller](../backend/PianoBeauty.API/Controllers/InvoicesController.cs)

| Method và path | Quyền attribute | Query | Body |
|---|---|---|---|
| `GET /api/v1/invoices` | JWT | `contractNo` | `—` |
| `POST /api/v1/invoices` | JWT | — | `CommercialInvoiceDto` |
| `GET /api/v1/invoices/by-contract/{contractNo}` | JWT | — | `—` |
| `GET /api/v1/invoices/exchange-rate` | JWT | `baseCur`, `targetCur`, `date` | `—` |
| `DELETE /api/v1/invoices/{id}` | JWT | — | `—` |
| `GET /api/v1/invoices/{id}` | JWT | — | `—` |
| `PUT /api/v1/invoices/{id}` | JWT | — | `UpdateInvoiceDto` |
| `GET /api/v1/invoices/{id}/original-file` | JWT | — | `—` |
| `POST /api/v1/invoices/{id}/original-file` | JWT | — | `multipart object` |
| `PUT /api/v1/invoices/{id}/payment-note` | JWT | — | `UpdatePaymentNoteDto` |
| `PUT /api/v1/invoices/{id}/status` | JWT | — | `UpdateInvoiceStatusDto` |

### OrderHandovers

[Controller](../backend/PianoBeauty.API/Controllers/OrderHandoversController.cs)

| Method và path | Quyền attribute | Query | Body |
|---|---|---|---|
| `GET /api/v1/order-handovers` | inventory.read | `status`, `search` | `—` |
| `POST /api/v1/order-handovers` | inventory.read | `selectionSession` | `CreateOrderHandoverDto` |
| `DELETE /api/v1/order-handovers/selection/{session}` | inventory.read | — | `—` |
| `POST /api/v1/order-handovers/selection/{session}` | inventory.read | — | `—` |
| `DELETE /api/v1/order-handovers/selection/{session}/{instrumentId}` | inventory.read | — | `—` |
| `PUT /api/v1/order-handovers/selection/{session}/{instrumentId}` | inventory.read | — | `—` |
| `GET /api/v1/order-handovers/{id}` | inventory.read | — | `—` |
| `PUT /api/v1/order-handovers/{id}` | inventory.read | — | `UpdateOrderHandoverDto` |
| `POST /api/v1/order-handovers/{id}/cancel` | inventory.read | — | `CancelHandoverRequest` |
| `POST /api/v1/order-handovers/{id}/finalize` | inventory.read + role ∈ {SALE_STAFF} | — | `—` |

### OutboundOrders

[Controller](../backend/PianoBeauty.API/Controllers/OutboundOrdersController.cs)

| Method và path | Quyền attribute | Query | Body |
|---|---|---|---|
| `GET /api/v1/outbound-orders` | inventory.read | — | `—` |
| `POST /api/v1/outbound-orders` | inventory.read + role ∈ {SALE_STAFF,BUSINESS_OWNER,ADMIN,WAREHOUSE_STAFF} | `selectionSession` | `CreateOutboundOrderDto` |
| `DELETE /api/v1/outbound-orders/selection/{session}` | inventory.read | — | `—` |
| `POST /api/v1/outbound-orders/selection/{session}` | inventory.read | — | `—` |
| `DELETE /api/v1/outbound-orders/selection/{session}/{instrumentId}` | inventory.read | — | `—` |
| `PUT /api/v1/outbound-orders/selection/{session}/{instrumentId}` | inventory.read | — | `—` |
| `DELETE /api/v1/outbound-orders/{id}` | inventory.read + role ∈ {BUSINESS_OWNER,ADMIN} + inventory.write | — | `—` |
| `GET /api/v1/outbound-orders/{id}` | inventory.read | — | `—` |
| `PUT /api/v1/outbound-orders/{id}` | inventory.read + role ∈ {BUSINESS_OWNER,ADMIN,WAREHOUSE_STAFF,REPAIR_TECHNICIAN,SALE_STAFF} | — | `UpdateOutboundOrderDto` |
| `POST /api/v1/outbound-orders/{id}/cancel-missing` | inventory.read + role ∈ {SALE_STAFF} | — | `CancelMissingRequest` |
| `POST /api/v1/outbound-orders/{id}/confirm-restock` | inventory.read + role ∈ {WAREHOUSE_STAFF} + inventory.write | — | `—` |
| `POST /api/v1/outbound-orders/{id}/finalize` | inventory.read + role ∈ {SALE_STAFF} | — | `—` |
| `POST /api/v1/outbound-orders/{id}/swap` | inventory.read + role ∈ {BUSINESS_OWNER,ADMIN} + inventory.write | — | `SwapOutboundOrderItemDto` |

### PermissionGroups

[Controller](../backend/PianoBeauty.API/Controllers/PermissionGroupsController.cs)

| Method và path | Quyền attribute | Query | Body |
|---|---|---|---|
| `GET /api/v1/permission-groups` | permission.manage | — | `—` |
| `POST /api/v1/permission-groups` | permission.manage | — | `PermissionGroupRequest` |
| `DELETE /api/v1/permission-groups/{id}` | permission.manage | — | `—` |
| `PUT /api/v1/permission-groups/{id}` | permission.manage | — | `PermissionGroupRequest` |

### Permissions

[Controller](../backend/PianoBeauty.API/Controllers/PermissionsController.cs)

| Method và path | Quyền attribute | Query | Body |
|---|---|---|---|
| `GET /api/v1/permissions` | permission.manage | — | `—` |
| `POST /api/v1/permissions` | permission.manage | — | `CreatePermissionDto` |
| `PATCH /api/v1/permissions/groups/{groupCode}` | permission.manage | — | `AssignPermissionGroupDto` |
| `DELETE /api/v1/permissions/{id}` | permission.manage | — | `—` |
| `GET /api/v1/permissions/{id}` | permission.manage | — | `—` |
| `PUT /api/v1/permissions/{id}` | permission.manage | — | `UpdatePermissionDto` |

### Receiving

[Controller](../backend/PianoBeauty.API/Controllers/ReceivingController.cs)

| Method và path | Quyền attribute | Query | Body |
|---|---|---|---|
| `GET /api/v1/receiving/records` | inventory.read | `supplierId`, `status`, `search`, `page`, `pageSize` | `—` |
| `POST /api/v1/receiving/records` | inventory.read + inventory.write | — | `CreateReceivingRecordDto` |
| `GET /api/v1/receiving/records/details` | inventory.read | `ids` | `—` |
| `DELETE /api/v1/receiving/records/{id}` | inventory.read + inventory.write | — | `—` |
| `GET /api/v1/receiving/records/{id}` | inventory.read | — | `—` |
| `POST /api/v1/receiving/records/{id}/complete` | inventory.read + inventory.write | — | `—` |
| `POST /api/v1/receiving/records/{id}/confirm-spare-parts` | inventory.read + inventory.write | — | `—` |
| `POST /api/v1/receiving/records/{id}/discrepancy` | inventory.read + inventory.write | — | `ReportReceivingDiscrepancyDto` |
| `POST /api/v1/receiving/records/{id}/inspect` | inventory.read + inventory.write | — | `InspectReceivingRecordDto` |
| `POST /api/v1/receiving/records/{id}/instruments` | inventory.read + inventory.write | — | `AddReceivingInstrumentDto` |
| `POST /api/v1/receiving/records/{id}/quantity-discrepancy` | inventory.read + inventory.write | — | `CreateQuantityDiscrepancyDto` |
| `POST /api/v1/receiving/records/{id}/quantity-entries` | inventory.read + inventory.write | — | `AddReceivingQuantityEntryDto` |
| `DELETE /api/v1/receiving/records/{id}/quantity-entries/{entryId}` | inventory.read + inventory.write | — | `—` |
| `PUT /api/v1/receiving/records/{id}/quantity-entries/{entryId}` | inventory.read + inventory.write | — | `UpdateReceivingQuantityEntryDto` |
| `PATCH /api/v1/receiving/records/{id}/technician` | inventory.read + inventory.write | — | `AssignReceivingTechnicianDto` |
| `POST /api/v1/receiving/records/{id}/validate-serials` | inventory.read | — | `ValidateReceivingSerialsDto` |

### RepairCosts

[Controller](../backend/PianoBeauty.API/Controllers/RepairCostsController.cs)

| Method và path | Quyền attribute | Query | Body |
|---|---|---|---|
| `GET /api/v1/repair-costs/instruments/{instrumentId}` | repair.read | — | `—` |
| `GET /api/v1/repair-costs/repair-orders/{repairOrderId}` | repair.read | — | `—` |

### RepairDetails

[Controller](../backend/PianoBeauty.API/Controllers/RepairDetailsController.cs)

| Method và path | Quyền attribute | Query | Body |
|---|---|---|---|
| `GET /api/v1/repair-details` | repair.read | `repairOrderId`, `status` | `—` |
| `POST /api/v1/repair-details` | repair.read + repair.write | — | `CreateRepairDetailDto` |
| `DELETE /api/v1/repair-details/{id}` | repair.read + repair.write | — | `—` |
| `GET /api/v1/repair-details/{id}` | repair.read | — | `—` |
| `PUT /api/v1/repair-details/{id}` | repair.read + repair.write | — | `UpdateRepairDetailDto` |

### RepairOrders

[Controller](../backend/PianoBeauty.API/Controllers/RepairOrdersController.cs)

| Method và path | Quyền attribute | Query | Body |
|---|---|---|---|
| `GET /api/v1/repair-orders` | repair.read | `instrumentId`, `technicianId`, `status` | `—` |
| `POST /api/v1/repair-orders` | repair.read + repair.write | — | `CreateRepairOrderDto` |
| `POST /api/v1/repair-orders/assignments` | repair.read + role ∈ {BUSINESS_OWNER} + repair.write | — | `RepairAssignmentDto` |
| `POST /api/v1/repair-orders/assignments/{id}/cancel` | repair.read + role ∈ {BUSINESS_OWNER} + repair.write | — | `CancelAssignmentInput` |
| `GET /api/v1/repair-orders/assignments/{id}/history` | repair.read + role ∈ {BUSINESS_OWNER,ADMIN} | — | `—` |
| `POST /api/v1/repair-orders/assignments/{id}/overdue-request` | repair.read + role ∈ {REPAIR_TECHNICIAN} + repair.write | — | `RepairOverdueRequestDto` |
| `POST /api/v1/repair-orders/assignments/{id}/overdue-resolution` | repair.read + role ∈ {BUSINESS_OWNER} + repair.write | — | `ResolveRepairOverdueDto` |
| `DELETE /api/v1/repair-orders/{id}` | repair.read + repair.write | — | `—` |
| `GET /api/v1/repair-orders/{id}` | repair.read | — | `—` |
| `PUT /api/v1/repair-orders/{id}` | repair.read + repair.write | — | `UpdateRepairOrderDto` |
| `POST /api/v1/repair-orders/{id}/complete` | repair.read + repair.complete | — | `CompleteRepairDto` |
| `GET /api/v1/repair-orders/{id}/history` | repair.read + role ∈ {BUSINESS_OWNER,ADMIN} | — | `—` |
| `POST /api/v1/repair-orders/{id}/repairable-report` | repair.read + role ∈ {REPAIR_TECHNICIAN,BUSINESS_OWNER,ADMIN} + repair.write | — | `RepairableReportDto` |

### RepairParts

[Controller](../backend/PianoBeauty.API/Controllers/RepairPartsController.cs)

| Method và path | Quyền attribute | Query | Body |
|---|---|---|---|
| `GET /api/v1/repair-parts` | repair.read | `repairDetailId`, `repairOrderId`, `instrumentId` | `—` |
| `POST /api/v1/repair-parts` | repair.read + repair.write | — | `CreateRepairPartDto` |
| `DELETE /api/v1/repair-parts/{id}` | repair.read + repair.write | — | `—` |
| `GET /api/v1/repair-parts/{id}` | repair.read | — | `—` |
| `PUT /api/v1/repair-parts/{id}` | repair.read + repair.write | — | `UpdateRepairPartDto` |

### Reports

[Controller](../backend/PianoBeauty.API/Controllers/ReportsController.cs)

| Method và path | Quyền attribute | Query | Body |
|---|---|---|---|
| `GET /api/v1/reports/inventory-summary` | JWT | `from`, `to`, `groupBy` | `—` |

### Roles

[Controller](../backend/PianoBeauty.API/Controllers/RolesController.cs)

| Method và path | Quyền attribute | Query | Body |
|---|---|---|---|
| `GET /api/v1/roles` | role.manage | — | `—` |
| `POST /api/v1/roles` | role.manage | — | `CreateRoleDto` |
| `DELETE /api/v1/roles/{id}` | role.manage | — | `—` |
| `GET /api/v1/roles/{id}` | role.manage | — | `—` |
| `PUT /api/v1/roles/{id}` | role.manage | — | `UpdateRoleDto` |
| `PATCH /api/v1/roles/{id}/permissions` | role.manage | — | `UpdateRolePermissionsDto` |

### SalesContracts

[Controller](../backend/PianoBeauty.API/Controllers/SalesContractsController.cs)

| Method và path | Quyền attribute | Query | Body |
|---|---|---|---|
| `GET /api/v1/sales-contracts` | sales-contract.read | — | `—` |
| `POST /api/v1/sales-contracts` | sales-contract.read + sales-contract.manage | — | `SalesContractDto` |
| `DELETE /api/v1/sales-contracts/test-data/workflow` | sales-contract.read + sales-contract.manage | — | `—` |
| `POST /api/v1/sales-contracts/validate-serials` | sales-contract.read + sales-contract.manage | — | `ContractSerialLine[]` |
| `DELETE /api/v1/sales-contracts/{id}` | sales-contract.read + sales-contract.manage | — | `—` |
| `GET /api/v1/sales-contracts/{id}` | sales-contract.read | — | `—` |
| `GET /api/v1/sales-contracts/{id}/original-pdf` | sales-contract.read | — | `—` |
| `POST /api/v1/sales-contracts/{id}/original-pdf` | sales-contract.read + sales-contract.manage | — | `multipart object` |
| `PUT /api/v1/sales-contracts/{id}/status` | sales-contract.read + sales-contract.manage | — | `StatusUpdateRequest` |

### SparePartNotes

[Controller](../backend/PianoBeauty.API/Controllers/SparePartNotesController.cs)

| Method và path | Quyền attribute | Query | Body |
|---|---|---|---|
| `GET /api/v1/spare-part-notes` | spare-part-note.manage | `status` | `—` |
| `POST /api/v1/spare-part-notes` | spare-part-note.manage | — | `CreateSparePartNoteDto` |
| `DELETE /api/v1/spare-part-notes/{id}` | spare-part-note.manage | — | `—` |
| `GET /api/v1/spare-part-notes/{id}` | spare-part-note.manage | — | `—` |
| `PUT /api/v1/spare-part-notes/{id}` | spare-part-note.manage | — | `UpdateSparePartNoteDto` |

### SparePartPurchases

[Controller](../backend/PianoBeauty.API/Controllers/SparePartPurchasesController.cs)

| Method và path | Quyền attribute | Query | Body |
|---|---|---|---|
| `GET /api/v1/spare-part-purchases` | role ∈ {BUSINESS_OWNER} | `receiptId` | `—` |
| `POST /api/v1/spare-part-purchases` | role ∈ {BUSINESS_OWNER} | — | `PurchaseInput` |
| `GET /api/v1/spare-part-purchases/count` | role ∈ {BUSINESS_OWNER} | — | `—` |
| `GET /api/v1/spare-part-purchases/lots` | role ∈ {BUSINESS_OWNER} | — | `—` |

### SpareParts

[Controller](../backend/PianoBeauty.API/Controllers/SparePartsController.cs)

| Method và path | Quyền attribute | Query | Body |
|---|---|---|---|
| `GET /api/v1/spare-parts` | master-data.read | `search`, `category`, `belowThreshold` | `—` |
| `POST /api/v1/spare-parts` | master-data.read + master-data.write | — | `CreateSparePartDto` |
| `DELETE /api/v1/spare-parts/{id}` | master-data.read + master-data.write | — | `—` |
| `GET /api/v1/spare-parts/{id}` | master-data.read | — | `—` |
| `PUT /api/v1/spare-parts/{id}` | master-data.read + master-data.write | — | `UpdateSparePartDto` |

### Suppliers

[Controller](../backend/PianoBeauty.API/Controllers/SuppliersController.cs)

| Method và path | Quyền attribute | Query | Body |
|---|---|---|---|
| `GET /api/v1/suppliers` | master-data.read | `status`, `search` | `—` |
| `POST /api/v1/suppliers` | master-data.read + master-data.write | — | `CreateSupplierDto` |
| `DELETE /api/v1/suppliers/{id}` | master-data.read + master-data.write | — | `—` |
| `GET /api/v1/suppliers/{id}` | master-data.read | — | `—` |
| `PUT /api/v1/suppliers/{id}` | master-data.read + master-data.write | — | `UpdateSupplierDto` |

### Users

[Controller](../backend/PianoBeauty.API/Controllers/UsersController.cs)

| Method và path | Quyền attribute | Query | Body |
|---|---|---|---|
| `GET /api/v1/users` | JWT | `status`, `role`, `q`, `page`, `pageSize` | `—` |
| `POST /api/v1/users` | user.manage | — | `CreateUserDto` |
| `GET /api/v1/users/password-reset-requests` | user.manage | — | `—` |
| `POST /api/v1/users/password-reset-requests/{id}/approve` | user.manage | — | `—` |
| `POST /api/v1/users/password-reset-requests/{id}/reject` | user.manage | — | `—` |
| `DELETE /api/v1/users/{id}` | user.manage | — | `—` |
| `GET /api/v1/users/{id}` | JWT | — | `—` |
| `PUT /api/v1/users/{id}` | user.manage | — | `UpdateUserDto` |
| `POST /api/v1/users/{id}/roles` | user.manage | — | `AssignUserRoleDto` |
| `POST /api/v1/users/{id}/unlock` | user.manage | — | `—` |

### WarehouseFloorPlan

[Controller](../backend/PianoBeauty.API/Controllers/WarehouseFloorPlanController.cs)

| Method và path | Quyền attribute | Query | Body |
|---|---|---|---|
| `GET /api/v1/warehouse-floor-plan` | master-data.read | — | `—` |
| `PUT /api/v1/warehouse-floor-plan` | master-data.read + master-data.write | — | `WarehouseFloorPlanDocument` |

### WarehouseLocations

[Controller](../backend/PianoBeauty.API/Controllers/WarehouseLocationsController.cs)

| Method và path | Quyền attribute | Query | Body |
|---|---|---|---|
| `GET /api/v1/warehouse-locations` | master-data.read | `locationType`, `isActive` | `—` |
| `POST /api/v1/warehouse-locations` | master-data.read + master-data.write | — | `CreateWarehouseLocationDto` |
| `POST /api/v1/warehouse-locations/deactivate` | master-data.read + master-data.write | — | `DeactivateLocationsRequest` |
| `GET /api/v1/warehouse-locations/options` | master-data.read | `locationType`, `warehouseId`, `emptyOnly` | `—` |
| `DELETE /api/v1/warehouse-locations/test-data/inventory` | master-data.read + master-data.write | — | `—` |
| `DELETE /api/v1/warehouse-locations/{id}` | master-data.read + master-data.write | — | `—` |
| `GET /api/v1/warehouse-locations/{id}` | master-data.read | — | `—` |
| `PUT /api/v1/warehouse-locations/{id}` | master-data.read + master-data.write | — | `UpdateWarehouseLocationDto` |
| `PUT /api/v1/warehouse-locations/{id}/labels` | master-data.read + master-data.write | — | `UpdateWarehouseLocationLabelsDto` |

### WarehouseTransferTasks

[Controller](../backend/PianoBeauty.API/Controllers/WarehouseTransferTasksController.cs)

| Method và path | Quyền attribute | Query | Body |
|---|---|---|---|
| `GET /api/v1/warehouse-transfer-tasks` | JWT | — | `—` |
| `POST /api/v1/warehouse-transfer-tasks` | JWT | — | `Assignment` |
| `POST /api/v1/warehouse-transfer-tasks/arrangement` | JWT | — | `ArrangementAssignment` |
| `GET /api/v1/warehouse-transfer-tasks/arrangement/options` | JWT | — | `—` |
| `POST /api/v1/warehouse-transfer-tasks/{taskId}/cancel` | JWT | — | `—` |
| `POST /api/v1/warehouse-transfer-tasks/{taskId}/complete` | JWT | — | `Completion` |

### Warehouses

[Controller](../backend/PianoBeauty.API/Controllers/WarehousesController.cs)

| Method và path | Quyền attribute | Query | Body |
|---|---|---|---|
| `GET /api/v1/warehouses` | master-data.read | `status` | `—` |
| `POST /api/v1/warehouses` | master-data.read + master-data.write | — | `CreateWarehouseDto` |
| `DELETE /api/v1/warehouses/{id}` | master-data.read + master-data.write | — | `—` |
| `GET /api/v1/warehouses/{id}` | master-data.read | — | `—` |
| `PUT /api/v1/warehouses/{id}` | master-data.read + master-data.write | — | `UpdateWarehouseDto` |

## Schema request

Các bảng sau phản ánh request body và các schema tham chiếu. Required theo OpenAPI chưa thay thế kiểm tra FluentValidation và handler. Kiểu JsonObject hoặc chuỗi chứa JSON cần theo nghiệp vụ tương ứng. Response động phải đối chiếu controller/repository và test của luồng.

### UpdateInvoiceStatusDto

`PianoBeauty.API.Controllers.InvoicesController.UpdateInvoiceStatusDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `status` | `string nullable` | — |
| `contractStatus` | `string nullable` | — |

### UpdatePaymentNoteDto

`PianoBeauty.API.Controllers.InvoicesController.UpdatePaymentNoteDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `paymentNoteJson` | `string nullable` | — |

### CancelHandoverRequest

`PianoBeauty.API.Controllers.OrderHandoversController.CancelHandoverRequest`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `reason` | `string nullable` | — |

### CancelMissingRequest

`PianoBeauty.API.Controllers.OutboundOrdersController.CancelMissingRequest`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `reason` | `string nullable` | — |

### CancelAssignmentInput

`PianoBeauty.API.Controllers.RepairOrdersController.CancelAssignmentInput`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `repairOrderId` | `integer (int64) nullable` | — |
| `reason` | `string nullable` | — |

### StatusUpdateRequest

`PianoBeauty.API.Controllers.StatusUpdateRequest`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `status` | `string nullable` | — |
| `shortageNotes` | `string nullable` | — |
| `totalAmount` | `number (double) nullable` | — |
| `totalUnits` | `integer (int32) nullable` | — |

### CashInput

`PianoBeauty.Application.Features.Accounting.CashInput`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `requestKey` | `string nullable` | — |
| `moneySourceId` | `integer (int64)` | — |
| `direction` | `string nullable` | — |
| `category` | `string nullable` | — |
| `amount` | `number (double)` | — |
| `occurredAt` | `string (date-time)` | — |
| `outboundOrderId` | `integer (int64) nullable` | — |
| `payrollEntryId` | `integer (int64) nullable` | — |
| `salesChannel` | `string nullable` | — |
| `notes` | `string nullable` | — |

### DeliveryInput

`PianoBeauty.Application.Features.Accounting.DeliveryInput`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `complete` | `boolean` | — |

### HistoricalOrderInput

`PianoBeauty.Application.Features.Accounting.HistoricalOrderInput`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `salesChannel` | `string nullable` | — |
| `deliveredAt` | `string (date-time)` | — |
| `items` | `HistoricalPriceLine[] nullable` | — |

### PayrollInput

`PianoBeauty.Application.Features.Accounting.PayrollInput`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `year` | `integer (int32)` | — |
| `month` | `integer (int32)` | — |

### SalaryInput

`PianoBeauty.Application.Features.Accounting.SalaryInput`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `userId` | `integer (int64)` | — |
| `amount` | `number (double)` | — |
| `effectiveFrom` | `string (date-time)` | — |

### SourceInput

`PianoBeauty.Application.Features.Accounting.SourceInput`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `name` | `string nullable` | — |
| `type` | `string nullable` | — |

### ChangeOwnPasswordDto

`PianoBeauty.Application.Features.Authentication.Commands.ChangeOwnPasswordDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `currentPassword` | `string nullable` | — |
| `newPassword` | `string nullable` | — |

### ResetPasswordDto

`PianoBeauty.Application.Features.Authentication.Commands.ResetPasswordDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `token` | `string nullable` | — |
| `newPassword` | `string nullable` | — |

### UpdateOwnProfileDto

`PianoBeauty.Application.Features.Authentication.Commands.UpdateOwnProfileDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `username` | `string nullable` | — |
| `email` | `string nullable` | — |
| `fullName` | `string nullable` | — |
| `phone` | `string nullable` | — |

### ForgotPasswordRequestDto

`PianoBeauty.Application.Features.Authentication.DTOs.ForgotPasswordRequestDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `email` | `string nullable` | — |

### LoginRequestDto

`PianoBeauty.Application.Features.Authentication.DTOs.LoginRequestDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `email` | `string nullable` | — |
| `password` | `string nullable` | — |

### CreateBrandDto

`PianoBeauty.Application.Features.Brands.DTOs.CreateBrandDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `brandName` | `string nullable` | — |
| `description` | `string nullable` | — |

### UpdateBrandDto

`PianoBeauty.Application.Features.Brands.DTOs.UpdateBrandDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `brandName` | `string nullable` | — |
| `description` | `string nullable` | — |
| `isActive` | `boolean` | — |

### CompleteInspectionDto

`PianoBeauty.Application.Features.Inspections.DTOs.CompleteInspectionDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `instrumentId` | `integer (int64)` | — |
| `inspectorId` | `integer (int64)` | — |
| `inspectionType` | `string nullable` | — |
| `result` | `string nullable` | — |
| `inspectionDate` | `string (date-time)` | — |
| `notes` | `string nullable` | — |
| `items` | `CompleteInspectionItemDto[] nullable` | — |

### CreateInspectionDto

`PianoBeauty.Application.Features.Inspections.DTOs.CreateInspectionDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `instrumentId` | `integer (int64)` | — |
| `inspectorId` | `integer (int64)` | — |
| `inspectionType` | `string nullable` | — |
| `result` | `string nullable` | — |
| `inspectionDate` | `string (date-time)` | — |
| `notes` | `string nullable` | — |

### CreateInspectionItemDto

`PianoBeauty.Application.Features.Inspections.DTOs.CreateInspectionItemDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `inspectionId` | `integer (int64)` | — |
| `criterion` | `string nullable` | — |
| `result` | `string nullable` | — |
| `notes` | `string nullable` | — |

### UpdateInspectionDto

`PianoBeauty.Application.Features.Inspections.DTOs.UpdateInspectionDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `inspectorId` | `integer (int64)` | — |
| `inspectionType` | `string nullable` | — |
| `result` | `string nullable` | — |
| `inspectionDate` | `string (date-time)` | — |
| `notes` | `string nullable` | — |

### UpdateInspectionItemDto

`PianoBeauty.Application.Features.Inspections.DTOs.UpdateInspectionItemDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `criterion` | `string nullable` | — |
| `result` | `string nullable` | — |
| `notes` | `string nullable` | — |

### CreateInstrumentModelDto

`PianoBeauty.Application.Features.InstrumentModels.DTOs.CreateInstrumentModelDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `brandId` | `integer (int64)` | — |
| `instrumentTypeId` | `integer (int64)` | — |
| `modelName` | `string nullable` | — |
| `description` | `string nullable` | — |

### UpdateInstrumentModelDto

`PianoBeauty.Application.Features.InstrumentModels.DTOs.UpdateInstrumentModelDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `brandId` | `integer (int64)` | — |
| `instrumentTypeId` | `integer (int64)` | — |
| `modelName` | `string nullable` | — |
| `description` | `string nullable` | — |
| `isActive` | `boolean` | — |

### InstrumentPriceInput

`PianoBeauty.Application.Features.InstrumentSellingPrices.InstrumentPriceInput`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `price` | `number (double) nullable` | — |

### PriceInput

`PianoBeauty.Application.Features.InstrumentSellingPrices.PriceInput`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `modelId` | `integer (int64)` | — |
| `condition` | `string nullable` | — |
| `price` | `number (double) nullable` | — |
| `brandId` | `integer (int64) nullable` | — |

### CreateInstrumentTypeDto

`PianoBeauty.Application.Features.InstrumentTypes.DTOs.CreateInstrumentTypeDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `typeName` | `string nullable` | — |
| `description` | `string nullable` | — |

### UpdateInstrumentTypeDto

`PianoBeauty.Application.Features.InstrumentTypes.DTOs.UpdateInstrumentTypeDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `typeName` | `string nullable` | — |
| `description` | `string nullable` | — |
| `isActive` | `boolean` | — |

### CreateInstrumentDto

`PianoBeauty.Application.Features.Instruments.DTOs.CreateInstrumentDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `inventoryNumber` | `string nullable` | — |
| `instrumentTypeId` | `integer (int64)` | — |
| `modelId` | `integer (int64)` | — |
| `serialNumber` | `string nullable` | — |
| `year` | `integer (int32) nullable` | — |
| `condition` | `string nullable` | — |
| `purchasePrice` | `number (double)` | — |
| `currentCostPrice` | `number (double)` | — |
| `locationId` | `integer (int64) nullable` | — |
| `notes` | `string nullable` | — |

### UpdateInstrumentDto

`PianoBeauty.Application.Features.Instruments.DTOs.UpdateInstrumentDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `instrumentTypeId` | `integer (int64)` | — |
| `modelId` | `integer (int64)` | — |
| `serialNumber` | `string nullable` | — |
| `year` | `integer (int32) nullable` | — |
| `condition` | `string nullable` | — |
| `purchasePrice` | `number (double)` | — |
| `currentCostPrice` | `number (double)` | — |
| `status` | `string nullable` | — |
| `locationId` | `integer (int64) nullable` | — |
| `notes` | `string nullable` | — |

### UpdateInstrumentNotesDto

`PianoBeauty.Application.Features.Instruments.DTOs.UpdateInstrumentNotesDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `notes` | `string nullable` | — |

### UpdateInstrumentStatusDto

`PianoBeauty.Application.Features.Instruments.DTOs.UpdateInstrumentStatusDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `status` | `string nullable` | — |

### ApplySmartArrangementDto

`PianoBeauty.Application.Features.Inventory.DTOs.ApplySmartArrangementDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `planId` | `string nullable` | — |

### AssignDispatchReturnDto

`PianoBeauty.Application.Features.Inventory.DTOs.AssignDispatchReturnDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `revision` | `integer (int32)` | — |
| `technicianId` | `integer (int64)` | — |
| `locationId` | `integer (int64)` | — |
| `items` | `DispatchReturnInspectionDto[] nullable` | — |
| `warehouseStaffId` | `integer (int64)` | — |

### ConfirmDispatchReturnArrivalDto

`PianoBeauty.Application.Features.Inventory.DTOs.ConfirmDispatchReturnArrivalDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `revision` | `integer (int32)` | — |

### CreateCustomerReturnDto

`PianoBeauty.Application.Features.Inventory.DTOs.CreateCustomerReturnDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `requestKey` | `string nullable` | — |
| `outboundOrderItemId` | `integer (int64)` | — |
| `reason` | `string nullable` | — |

### CreateDispatchWarrantyDto

`PianoBeauty.Application.Features.Inventory.DTOs.CreateDispatchWarrantyDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `revision` | `integer (int32)` | — |
| `instrumentId` | `integer (int64)` | — |
| `technicianId` | `integer (int64)` | — |
| `issueDescription` | `string nullable` | — |
| `instrumentIds` | `integer (int64)[] nullable` | — |

### CreateInstrumentAssessmentDto

`PianoBeauty.Application.Features.Inventory.DTOs.CreateInstrumentAssessmentDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `instrumentId` | `integer (int64)` | — |
| `repairOrderId` | `integer (int64) nullable` | — |
| `isUnrepairable` | `boolean` | — |
| `estimatedCost` | `number (double)` | — |
| `reason` | `string nullable` | — |

### CreateOrderHandoverDto

`PianoBeauty.Application.Features.Inventory.DTOs.CreateOrderHandoverDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `handoverCode` | `string nullable` | — |
| `customerName` | `string nullable` | — |
| `customerPhone` | `string nullable` | — |
| `deliveryAddress` | `string nullable` | — |
| `deliveryInfo` | `OrderHandoverDeliveryInfoDto` | — |
| `paymentDetails` | `OutboundOrderPaymentDetailsDto` | — |
| `salesChannel` | `string nullable` | — |
| `expectedDeliveryDate` | `string (date-time) nullable` | — |
| `notes` | `string nullable` | — |
| `items` | `CreateOrderHandoverItemDto[] nullable` | — |

### CreateOutboundOrderDto

`PianoBeauty.Application.Features.Inventory.DTOs.CreateOutboundOrderDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `salesChannel` | `string nullable` | — |
| `isLiquidation` | `boolean` | — |
| `instrumentIds` | `integer (int64)[] nullable` | — |
| `referenceDocument` | `string nullable` | — |
| `assignedTo` | `integer (int64)` | — |
| `handoverId` | `integer (int64) nullable` | — |
| `technicianId` | `integer (int64) nullable` | — |
| `handoverCode` | `string nullable` | — |
| `customerName` | `string nullable` | — |
| `customerPhone` | `string nullable` | — |
| `deliveryAddress` | `string nullable` | — |
| `deliveryInfo` | `OrderHandoverDeliveryInfoDto` | — |
| `paymentDetails` | `OutboundOrderPaymentDetailsDto` | — |
| `expectedDeliveryDate` | `string (date-time) nullable` | — |
| `notes` | `string nullable` | — |
| `items` | `CreateOrderHandoverItemDto[] nullable` | — |

### CreateOutboundTransactionDto

`PianoBeauty.Application.Features.Inventory.DTOs.CreateOutboundTransactionDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `instrumentIds` | `integer (int64)[] nullable` | — |
| `referenceDocument` | `string nullable` | — |

### CreateStockAdjustmentDto

`PianoBeauty.Application.Features.Inventory.DTOs.CreateStockAdjustmentDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `instrumentId` | `integer (int64)` | — |
| `adjustmentType` | `string nullable` | — |
| `quantity` | `integer (int32)` | — |
| `reason` | `string nullable` | — |

### CreateStocktakeDto

`PianoBeauty.Application.Features.Inventory.DTOs.CreateStocktakeDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `title` | `string nullable` | — |
| `assignedTo` | `integer (int64)` | — |
| `locationIds` | `integer (int64)[] nullable` | — |

### InspectCustomerReturnDto

`PianoBeauty.Application.Features.Inventory.DTOs.InspectCustomerReturnDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `result` | `string nullable` | — |

### InventoryAuditLegacyDataDto

`PianoBeauty.Application.Features.Inventory.DTOs.InventoryAuditLegacyDataDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `tasks` | `object[] nullable` | — |
| `reports` | `object[] nullable` | — |

### IssueRepairMaterialsDto

`PianoBeauty.Application.Features.Inventory.DTOs.IssueRepairMaterialsDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `picks` | `RepairMaterialPick[] nullable` | — |
| `overrideReason` | `string nullable` | — |

### ReceiveCustomerReturnDto

`PianoBeauty.Application.Features.Inventory.DTOs.ReceiveCustomerReturnDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `locationId` | `integer (int64)` | — |

### ReconcilePartLotDto

`PianoBeauty.Application.Features.Inventory.DTOs.ReconcilePartLotDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `sparePartId` | `integer (int64)` | — |
| `batchItemId` | `integer (int64)` | — |
| `containerName` | `string nullable` | — |
| `quantity` | `integer (int32)` | — |
| `locationId` | `integer (int64)` | — |
| `receivedAt` | `string (date-time)` | — |

### RejectStockAdjustmentDto

`PianoBeauty.Application.Features.Inventory.DTOs.RejectStockAdjustmentDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `rejectionReason` | `string nullable` | — |

### ReportDispatchWarrantyDto

`PianoBeauty.Application.Features.Inventory.DTOs.ReportDispatchWarrantyDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `revision` | `integer (int32)` | — |
| `result` | `string nullable` | — |
| `parts` | `DispatchWarrantyPartDto[] nullable` | — |

### ReviewBusinessInventoryDto

`PianoBeauty.Application.Features.Inventory.DTOs.ReviewBusinessInventoryDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `approve` | `boolean` | — |
| `notes` | `string nullable` | — |

### StocktakeCountDto

`PianoBeauty.Application.Features.Inventory.DTOs.StocktakeCountDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `stocktakeLineId` | `integer (int64)` | — |
| `countedQuantity` | `integer (int32)` | — |
| `isDamaged` | `boolean` | — |
| `notes` | `string nullable` | — |

### StoreDispatchReturnDto

`PianoBeauty.Application.Features.Inventory.DTOs.StoreDispatchReturnDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `revision` | `integer (int32)` | — |
| `items` | `DispatchReturnInspectionDto[] nullable` | — |
| `accessories` | `DispatchAccessoryReturnDto[] nullable` | — |

### StoreOnSiteFailureDto

`PianoBeauty.Application.Features.Inventory.DTOs.StoreOnSiteFailureDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `revision` | `integer (int32)` | — |
| `locationId` | `integer (int64)` | — |
| `accessories` | `DispatchAccessoryReturnDto[] nullable` | — |

### SwapOutboundOrderItemDto

`PianoBeauty.Application.Features.Inventory.DTOs.SwapOutboundOrderItemDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `targetItemId` | `integer (int64)` | — |
| `replacementInstrumentId` | `integer (int64)` | — |
| `reason` | `string nullable` | — |

### TransferInventoryDto

`PianoBeauty.Application.Features.Inventory.DTOs.TransferInventoryDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `instrumentId` | `integer (int64)` | — |
| `toLocationId` | `integer (int64)` | — |
| `notes` | `string nullable` | — |

### UpdateDispatchOrderDto

`PianoBeauty.Application.Features.Inventory.DTOs.UpdateDispatchOrderDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `revision` | `integer (int32)` | — |
| `status` | `string nullable` | — |
| `paymentStatus` | `string nullable` | — |
| `depositAmount` | `number (double) nullable` | — |
| `returnLocationId` | `integer (int64) nullable` | — |
| `returnCondition` | `string nullable` | — |
| `returnStatus` | `string nullable` | — |
| `deliveryInfo` | `string nullable` | — |
| `onSiteRepair` | `string nullable` | — |
| `directReturn` | `string nullable` | — |
| `receiveIntoLiquidation` | `boolean` | — |
| `cancelReturn` | `boolean` | — |
| `accessoryReturns` | `DispatchAccessoryReturnDto[] nullable` | — |
| `receiveReturnAccessoriesOnly` | `boolean` | — |
| `inspectionLocationId` | `integer (int64) nullable` | — |
| `returnInspectionTechnicianId` | `integer (int64) nullable` | — |
| `returnInspectionResults` | `DispatchReturnInspectionDto[] nullable` | — |
| `issueOnSiteParts` | `boolean` | — |

### UpdateMaterialUsageDto

`PianoBeauty.Application.Features.Inventory.DTOs.UpdateMaterialUsageDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `usedQuantity` | `integer (int32)` | — |

### UpdateOrderHandoverDto

`PianoBeauty.Application.Features.Inventory.DTOs.UpdateOrderHandoverDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `handoverCode` | `string nullable` | — |
| `customerName` | `string nullable` | — |
| `customerPhone` | `string nullable` | — |
| `deliveryAddress` | `string nullable` | — |
| `deliveryInfo` | `OrderHandoverDeliveryInfoDto` | — |
| `paymentDetails` | `OutboundOrderPaymentDetailsDto` | — |
| `salesChannel` | `string nullable` | — |
| `expectedDeliveryDate` | `string (date-time) nullable` | — |
| `notes` | `string nullable` | — |
| `items` | `CreateOrderHandoverItemDto[] nullable` | — |

### UpdateOutboundOrderDto

`PianoBeauty.Application.Features.Inventory.DTOs.UpdateOutboundOrderDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `orderCode` | `string nullable` | — |
| `outboundDate` | `string (date-time) nullable` | — |
| `expectedDeliveryDate` | `string (date-time) nullable` | — |
| `status` | `string nullable` | — |
| `assignedTo` | `integer (int64) nullable` | — |
| `technicianId` | `integer (int64) nullable` | — |
| `items` | `UpdateOutboundOrderItemDto[] nullable` | — |
| `accessoryItems` | `UpdateOutboundAccessoryItemDto[] nullable` | — |
| `instrumentIds` | `integer (int64)[] nullable` | — |
| `customerName` | `string nullable` | — |
| `customerPhone` | `string nullable` | — |
| `deliveryAddress` | `string nullable` | — |
| `deliveryInfo` | `OrderHandoverDeliveryInfoDto` | — |
| `paymentDetails` | `OutboundOrderPaymentDetailsDto` | — |
| `notes` | `string nullable` | — |
| `accessories` | `OutboundAccessoryItemDto[] nullable` | — |

### UpdateOutboundOrderPricesDto

`PianoBeauty.Application.Features.Inventory.DTOs.UpdateOutboundOrderPricesDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `salesChannel` | `string nullable` | — |
| `items` | `OutboundOrderPriceLineDto[] nullable` | — |

### UpdateSellingPriceDto

`PianoBeauty.Application.Features.Inventory.DTOs.UpdateSellingPriceDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `price` | `number (double)` | — |

### WarehouseFloorPlanDocument

`PianoBeauty.Application.Features.Inventory.DTOs.WarehouseFloorPlanDocument`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `revision` | `string nullable` | — |
| `width` | `number (double)` | — |
| `height` | `number (double)` | — |
| `showGrid` | `boolean` | — |
| `snapToGrid` | `boolean` | — |
| `gridSize` | `integer (int32)` | — |
| `walls` | `FloorWall[] nullable` | — |
| `tags` | `FloorTag[] nullable` | — |
| `areas` | `FloorArea[] nullable` | — |
| `rows` | `FloorRow[] nullable` | — |

### PermissionGroupRequest

`PianoBeauty.Application.Features.PermissionGroups.PermissionGroupRequest`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `groupCode` | `string nullable` | — |
| `groupName` | `string nullable` | — |
| `description` | `string nullable` | — |

### AssignPermissionGroupDto

`PianoBeauty.Application.Features.Permissions.Commands.AssignPermissionGroupDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `permissionIds` | `integer (int64)[] nullable` | — |

### CreatePermissionDto

`PianoBeauty.Application.Features.Permissions.DTOs.CreatePermissionDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `permissionCode` | `string nullable` | — |
| `permissionName` | `string nullable` | — |
| `description` | `string nullable` | — |

### UpdatePermissionDto

`PianoBeauty.Application.Features.Permissions.DTOs.UpdatePermissionDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `permissionCode` | `string nullable` | — |
| `permissionName` | `string nullable` | — |
| `description` | `string nullable` | — |

### AddReceivingInstrumentDto

`PianoBeauty.Application.Features.Receiving.DTOs.AddReceivingInstrumentDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `instrumentTypeId` | `integer (int64)` | — |
| `modelId` | `integer (int64)` | — |
| `serialNumber` | `string nullable` | — |
| `color` | `string nullable` | — |
| `size` | `string nullable` | — |
| `condition` | `string nullable` | — |
| `purchasePrice` | `number (double)` | — |
| `currentCostPrice` | `number (double)` | — |
| `notes` | `string nullable` | — |
| `isRepairable` | `boolean nullable` | — |
| `locationId` | `integer (int64) nullable` | — |
| `year` | `integer (int32) nullable` | — |
| `origin` | `string nullable` | — |

### AddReceivingQuantityEntryDto

`PianoBeauty.Application.Features.Receiving.DTOs.AddReceivingQuantityEntryDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `batchItemId` | `integer (int64) nullable` | — |
| `instrumentTypeId` | `integer (int64) nullable` | — |
| `instrumentTypeName` | `string nullable` | — |
| `modelId` | `integer (int64) nullable` | — |
| `locationId` | `integer (int64) nullable` | — |
| `modelName` | `string nullable` | — |
| `instrumentName` | `string nullable` | — |
| `containerName` | `string nullable` | — |
| `quantity` | `integer (int32)` | — |
| `items` | `ReceivingItemDetailDto[] nullable` | — |
| `notes` | `string nullable` | — |
| `receivedAt` | `string (date-time) nullable` | — |
| `isSparePart` | `boolean nullable` | — |
| `sparePartId` | `integer (int64) nullable` | — |
| `partName` | `string nullable` | — |
| `condition` | `string nullable` | — |
| `purchaseUnitPrice` | `number (double) nullable` | — |

### AssignReceivingTechnicianDto

`PianoBeauty.Application.Features.Receiving.DTOs.AssignReceivingTechnicianDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `technicianId` | `integer (int64) nullable` | — |

### CommercialInvoiceDto

`PianoBeauty.Application.Features.Receiving.DTOs.CommercialInvoiceDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `invoiceId` | `integer (int64)` | — |
| `invoiceNo` | `string nullable` | — |
| `contractNo` | `string nullable` | — |
| `contractId` | `integer (int64) nullable` | — |
| `invoiceDate` | `string (date-time) nullable` | — |
| `sellerName` | `string nullable` | — |
| `sellerAddress` | `string nullable` | — |
| `buyerName` | `string nullable` | — |
| `buyerAddress` | `string nullable` | — |
| `portOfLoading` | `string nullable` | — |
| `portOfDischarge` | `string nullable` | — |
| `totalUnits` | `integer (int32)` | — |
| `totalAmount` | `number (double)` | — |
| `currency` | `string nullable` | — |
| `reconciliationStatus` | `string nullable` | — |
| `reconciliationSummary` | `string nullable` | — |
| `status` | `string nullable` | — |
| `itemsJson` | `string nullable` | — |
| `paymentNoteJson` | `string nullable` | — |
| `finalTotalAmount` | `number (double) nullable` | — |
| `shortageResolution` | `string nullable` | — |
| `shortageDeductedAmount` | `number (double) nullable` | — |
| `exchangeRate` | `number (double) nullable` | — |
| `receivingRecordId` | `integer (int64) nullable` | — |
| `receivingCode` | `string nullable` | — |
| `compensationStatus` | `string nullable` | — |
| `compensationNote` | `string nullable` | — |
| `receivingRecordJson` | `string nullable` | — |
| `createdAt` | `string (date-time)` | — |
| `updatedAt` | `string (date-time)` | — |

### CreateAccessoryDto

`PianoBeauty.Application.Features.Receiving.DTOs.CreateAccessoryDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `accessoryCode` | `string nullable` | — |
| `accessoryName` | `string nullable` | — |
| `category` | `string nullable` | — |
| `brand` | `string nullable` | — |
| `unit` | `string nullable` | — |
| `stockQuantity` | `integer (int32)` | — |
| `purchasePrice` | `number (double)` | — |
| `unitPrice` | `number (double)` | — |
| `locationId` | `integer (int64) nullable` | — |
| `notes` | `string nullable` | — |

### CreateQuantityDiscrepancyDto

`PianoBeauty.Application.Features.Receiving.DTOs.CreateQuantityDiscrepancyDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `notes` | `string nullable` | — |

### CreateReceivingRecordDto

`PianoBeauty.Application.Features.Receiving.DTOs.CreateReceivingRecordDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `supplierId` | `integer (int64) nullable` | — |
| `batchId` | `integer (int64) nullable` | — |
| `invoiceNo` | `string nullable` | — |
| `contractNo` | `string nullable` | — |
| `notes` | `string nullable` | — |
| `receivedDate` | `string (date-time) nullable` | — |
| `assignedTechnicianId` | `integer (int64) nullable` | — |
| `portOfLoading` | `string nullable` | — |
| `portOfDischarge` | `string nullable` | — |
| `containerName` | `string nullable` | — |

### FinalizeInvoiceDto

`PianoBeauty.Application.Features.Receiving.DTOs.FinalizeInvoiceDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `invoiceNo` | `string nullable` | — |
| `receivedDate` | `string (date-time) nullable` | — |
| `notes` | `string nullable` | — |
| `resolution` | `string nullable` | — |
| `finalTotalAmount` | `number (double)` | — |
| `exchangeRate` | `number (double)` | — |
| `shortageDeductedAmount` | `number (double)` | — |
| `compensationNote` | `string nullable` | — |
| `extraItemsCount` | `integer (int32)` | — |
| `pendingCompensationItems` | `object[] nullable` | — |
| `instruments` | `AddReceivingQuantityEntryDto[] nullable` | — |
| `accessories` | `CreateAccessoryDto[] nullable` | — |
| `spareParts` | `CreateSparePartDto[] nullable` | — |
| `receivedInvoiceLineIndexes` | `integer (int32)[] nullable` | — |
| `extraPianoSerials` | `string[] nullable` | — |

### InspectReceivingRecordDto

`PianoBeauty.Application.Features.Receiving.DTOs.InspectReceivingRecordDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `result` | `string nullable` | — |
| `discrepancySummary` | `string nullable` | — |
| `notes` | `string nullable` | — |
| `skipBatchCompletion` | `boolean` | — |
| `skipMaterialisation` | `boolean` | — |
| `lineResults` | `ReceivingLineInspectionItemDto[] nullable` | — |

### ReportReceivingDiscrepancyDto

`PianoBeauty.Application.Features.Receiving.DTOs.ReportReceivingDiscrepancyDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `receivingInstrumentId` | `integer (int64)` | — |
| `discrepancyReason` | `string nullable` | — |
| `notes` | `string nullable` | — |

### SalesContractDto

`PianoBeauty.Application.Features.Receiving.DTOs.SalesContractDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `contractId` | `integer (int64)` | — |
| `contractNo` | `string nullable` | — |
| `contractDate` | `string (date-time) nullable` | — |
| `sellerName` | `string nullable` | — |
| `sellerAddress` | `string nullable` | — |
| `sellerPhone` | `string nullable` | — |
| `sellerFax` | `string nullable` | — |
| `buyerName` | `string nullable` | — |
| `buyerAddress` | `string nullable` | — |
| `buyerPhone` | `string nullable` | — |
| `buyerTaxCode` | `string nullable` | — |
| `portOfLoading` | `string nullable` | — |
| `portOfDischarge` | `string nullable` | — |
| `termsOfPayment` | `string nullable` | — |
| `dateOfShipment` | `string nullable` | — |
| `totalUnits` | `integer (int32)` | — |
| `totalAmount` | `number (double)` | — |
| `currency` | `string nullable` | — |
| `containerInfo` | `string nullable` | — |
| `status` | `string nullable` | — |
| `shortageNotes` | `string nullable` | — |
| `bankDetails` | `string nullable` | — |
| `itemsJson` | `string nullable` | — |
| `createdAt` | `string (date-time)` | — |
| `updatedAt` | `string (date-time)` | — |

### UpdateAccessoryDto

`PianoBeauty.Application.Features.Receiving.DTOs.UpdateAccessoryDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `accessoryCode` | `string nullable` | — |
| `accessoryName` | `string nullable` | — |
| `category` | `string nullable` | — |
| `brand` | `string nullable` | — |
| `unit` | `string nullable` | — |
| `stockQuantity` | `integer (int32) nullable` | — |
| `purchasePrice` | `number (double) nullable` | — |
| `unitPrice` | `number (double) nullable` | — |
| `locationId` | `integer (int64) nullable` | — |
| `notes` | `string nullable` | — |

### UpdateInvoiceDto

`PianoBeauty.Application.Features.Receiving.DTOs.UpdateInvoiceDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `status` | `string nullable` | — |
| `finalTotalAmount` | `number (double) nullable` | — |
| `shortageResolution` | `string nullable` | — |
| `shortageDeductedAmount` | `number (double) nullable` | — |
| `exchangeRate` | `number (double) nullable` | — |
| `receivingRecordId` | `integer (int64) nullable` | — |
| `receivingCode` | `string nullable` | — |
| `compensationStatus` | `string nullable` | — |
| `compensationNote` | `string nullable` | — |
| `receivingRecordJson` | `string nullable` | — |
| `paymentNoteJson` | `string nullable` | — |
| `contractStatus` | `string nullable` | — |

### UpdateReceivingQuantityEntryDto

`PianoBeauty.Application.Features.Receiving.DTOs.UpdateReceivingQuantityEntryDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `containerName` | `string nullable` | — |
| `quantity` | `integer (int32)` | — |
| `locationId` | `integer (int64) nullable` | — |
| `notes` | `string nullable` | — |
| `receivedAt` | `string (date-time) nullable` | — |
| `items` | `ReceivingItemDetailDto[] nullable` | — |
| `isSparePart` | `boolean nullable` | — |

### ValidateReceivingSerialsDto

`PianoBeauty.Application.Features.Receiving.DTOs.ValidateReceivingSerialsDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `serialNumbers` | `string[] nullable` | — |
| `currentEntryId` | `integer (int64) nullable` | — |

### ContractSerialLine

`PianoBeauty.Application.Features.Receiving.Queries.ContractSerialLine`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `lineNo` | `integer (int32)` | — |
| `serialNo` | `string nullable` | — |

### CompleteRepairDto

`PianoBeauty.Application.Features.Repairs.DTOs.CompleteRepairDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `completionDate` | `string (date-time) nullable` | — |
| `notes` | `string nullable` | — |

### CreateRepairDetailDto

`PianoBeauty.Application.Features.Repairs.DTOs.CreateRepairDetailDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `repairOrderId` | `integer (int64)` | — |
| `repairType` | `string nullable` | — |
| `description` | `string nullable` | — |
| `notes` | `string nullable` | — |

### CreateRepairOrderDto

`PianoBeauty.Application.Features.Repairs.DTOs.CreateRepairOrderDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `instrumentId` | `integer (int64)` | — |
| `technicianId` | `integer (int64)` | — |
| `notes` | `string nullable` | — |

### CreateRepairPartDto

`PianoBeauty.Application.Features.Repairs.DTOs.CreateRepairPartDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `repairDetailId` | `integer (int64)` | — |
| `sparePartId` | `integer (int64) nullable` | — |
| `partName` | `string nullable` | — |
| `quantity` | `number (double)` | — |
| `unitCost` | `number (double)` | — |
| `notes` | `string nullable` | — |

### RepairAssignmentDto

`PianoBeauty.Application.Features.Repairs.DTOs.RepairAssignmentDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `instrumentIds` | `integer (int64)[] nullable` | — |
| `technicianId` | `integer (int64)` | — |
| `deadline` | `string (date-time)` | — |
| `notes` | `string nullable` | — |

### RepairOverdueRequestDto

`PianoBeauty.Application.Features.Repairs.DTOs.RepairOverdueRequestDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `reason` | `string nullable` | — |

### RepairableReportDto

`PianoBeauty.Application.Features.Repairs.DTOs.RepairableReportDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `description` | `string nullable` | — |
| `notes` | `string nullable` | — |
| `items` | `RepairableReportPartDto[] nullable` | — |

### ResolveRepairOverdueDto

`PianoBeauty.Application.Features.Repairs.DTOs.ResolveRepairOverdueDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `action` | `string nullable` | — |
| `deadline` | `string (date-time) nullable` | — |
| `technicianId` | `integer (int64) nullable` | — |

### UpdateRepairDetailDto

`PianoBeauty.Application.Features.Repairs.DTOs.UpdateRepairDetailDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `repairType` | `string nullable` | — |
| `description` | `string nullable` | — |
| `status` | `string nullable` | — |
| `notes` | `string nullable` | — |

### UpdateRepairOrderDto

`PianoBeauty.Application.Features.Repairs.DTOs.UpdateRepairOrderDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `technicianId` | `integer (int64)` | — |
| `status` | `string nullable` | — |
| `startDate` | `string (date-time) nullable` | — |
| `completionDate` | `string (date-time) nullable` | — |
| `notes` | `string nullable` | — |

### UpdateRepairPartDto

`PianoBeauty.Application.Features.Repairs.DTOs.UpdateRepairPartDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `sparePartId` | `integer (int64) nullable` | — |
| `partName` | `string nullable` | — |
| `quantity` | `number (double)` | — |
| `unitCost` | `number (double)` | — |
| `notes` | `string nullable` | — |

### CreateRoleDto

`PianoBeauty.Application.Features.Roles.DTOs.CreateRoleDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `roleCode` | `string nullable` | — |
| `roleName` | `string nullable` | — |
| `description` | `string nullable` | — |

### UpdateRoleDto

`PianoBeauty.Application.Features.Roles.DTOs.UpdateRoleDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `roleCode` | `string nullable` | — |
| `roleName` | `string nullable` | — |
| `description` | `string nullable` | — |

### UpdateRolePermissionsDto

`PianoBeauty.Application.Features.Roles.DTOs.UpdateRolePermissionsDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `permissionIds` | `integer (int64)[] nullable` | — |

### CreateSparePartNoteDto

`PianoBeauty.Application.Features.SparePartNotes.DTOs.CreateSparePartNoteDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `title` | `string nullable` | — |
| `description` | `string nullable` | — |
| `preferredSupplierId` | `integer (int64) nullable` | — |
| `items` | `CreateSparePartNoteItemDto[] nullable` | — |

### UpdateSparePartNoteDto

`PianoBeauty.Application.Features.SparePartNotes.DTOs.UpdateSparePartNoteDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `title` | `string nullable` | — |
| `description` | `string nullable` | — |
| `preferredSupplierId` | `integer (int64) nullable` | — |
| `items` | `CreateSparePartNoteItemDto[] nullable` | — |

### PurchaseInput

`PianoBeauty.Application.Features.SparePartPurchases.PurchaseInput`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `requestId` | `string nullable` | — |
| `sourceName` | `string nullable` | — |
| `orderReference` | `string nullable` | — |
| `receivedAt` | `string (date-time)` | — |
| `shippingCost` | `number (double)` | — |
| `notes` | `string nullable` | — |
| `lines` | `LineInput[] nullable` | — |

### CreateSparePartDto

`PianoBeauty.Application.Features.SpareParts.DTOs.CreateSparePartDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `partCode` | `string nullable` | — |
| `partName` | `string nullable` | — |
| `description` | `string nullable` | — |
| `category` | `string nullable` | — |
| `unit` | `string nullable` | — |
| `stockQuantity` | `integer (int32)` | — |
| `minStockThreshold` | `integer (int32)` | — |
| `unitPrice` | `number (double)` | — |
| `locationId` | `integer (int64) nullable` | — |

### UpdateSparePartDto

`PianoBeauty.Application.Features.SpareParts.DTOs.UpdateSparePartDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `partCode` | `string nullable` | — |
| `partName` | `string nullable` | — |
| `description` | `string nullable` | — |
| `category` | `string nullable` | — |
| `unit` | `string nullable` | — |
| `minStockThreshold` | `integer (int32) nullable` | — |
| `unitPrice` | `number (double) nullable` | — |
| `locationId` | `integer (int64) nullable` | — |

### CreateSupplierDto

`PianoBeauty.Application.Features.Suppliers.DTOs.CreateSupplierDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `supplierCode` | `string nullable` | — |
| `supplierName` | `string nullable` | — |
| `phone` | `string nullable` | — |
| `email` | `string nullable` | — |
| `address` | `string nullable` | — |
| `status` | `string nullable` | — |

### UpdateSupplierDto

`PianoBeauty.Application.Features.Suppliers.DTOs.UpdateSupplierDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `supplierCode` | `string nullable` | — |
| `supplierName` | `string nullable` | — |
| `phone` | `string nullable` | — |
| `email` | `string nullable` | — |
| `address` | `string nullable` | — |
| `status` | `string nullable` | — |

### AssignUserRoleDto

`PianoBeauty.Application.Features.Users.DTOs.AssignUserRoleDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `roleId` | `integer (int64)` | — |

### CreateUserDto

`PianoBeauty.Application.Features.Users.DTOs.CreateUserDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `username` | `string nullable` | — |
| `email` | `string nullable` | — |
| `password` | `string nullable` | — |
| `fullName` | `string nullable` | — |
| `phone` | `string nullable` | — |
| `roleId` | `integer (int64)` | — |

### UpdateUserDto

`PianoBeauty.Application.Features.Users.DTOs.UpdateUserDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `username` | `string nullable` | — |
| `email` | `string nullable` | — |
| `fullName` | `string nullable` | — |
| `phone` | `string nullable` | — |
| `isActive` | `boolean` | — |

### CreateWarehouseLocationDto

`PianoBeauty.Application.Features.WarehouseLocations.DTOs.CreateWarehouseLocationDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `locationCode` | `string nullable` | — |
| `locationName` | `string nullable` | — |
| `description` | `string nullable` | — |
| `locationType` | `string nullable` | — |
| `zone` | `string nullable` | — |
| `aisle` | `string nullable` | — |
| `rack` | `string nullable` | — |
| `quantityBox` | `integer (int32) nullable` | — |

### UpdateWarehouseLocationDto

`PianoBeauty.Application.Features.WarehouseLocations.DTOs.UpdateWarehouseLocationDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `locationName` | `string nullable` | — |
| `description` | `string nullable` | — |
| `locationType` | `string nullable` | — |
| `zone` | `string nullable` | — |
| `aisle` | `string nullable` | — |
| `rack` | `string nullable` | — |
| `quantityBox` | `integer (int32) nullable` | — |
| `isActive` | `boolean` | — |

### UpdateWarehouseLocationLabelsDto

`PianoBeauty.Application.Features.WarehouseLocations.DTOs.UpdateWarehouseLocationLabelsDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `rack` | `string nullable` | — |
| `locationName` | `string nullable` | — |

### DeactivateLocationsRequest

`PianoBeauty.Application.Features.WarehouseLocations.DeactivateLocationsRequest`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `locationIds` | `integer (int64)[] nullable` | — |
| `areaName` | `string nullable` | — |

### ArrangementAssignment

`PianoBeauty.Application.Features.WarehouseTransferTasks.ArrangementAssignment`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `requestId` | `string (uuid)` | — |
| `mode` | `string nullable` | — |
| `assignedStaffId` | `integer (int64)` | — |
| `deadline` | `string (date-time)` | — |
| `moves` | `WarehouseArrangementRequestMove[] nullable` | — |

### Assignment

`PianoBeauty.Application.Features.WarehouseTransferTasks.Assignment`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `instrumentId` | `integer (int64)` | — |
| `toLocationId` | `integer (int64)` | — |
| `assignedStaffId` | `integer (int64)` | — |
| `notes` | `string nullable` | — |
| `taskId` | `string nullable` | — |

### Completion

`PianoBeauty.Application.Features.WarehouseTransferTasks.Completion`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `notes` | `string nullable` | — |

### CreateWarehouseDto

`PianoBeauty.Application.Features.Warehouses.DTOs.CreateWarehouseDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `warehouseCode` | `string nullable` | — |
| `warehouseName` | `string nullable` | — |
| `address` | `string nullable` | — |
| `status` | `string nullable` | — |

### UpdateWarehouseDto

`PianoBeauty.Application.Features.Warehouses.DTOs.UpdateWarehouseDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `address` | `string nullable` | — |
| `status` | `string nullable` | — |

### HistoricalPriceLine

`PianoBeauty.Application.Features.Accounting.HistoricalPriceLine`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `outboundOrderItemId` | `integer (int64)` | — |
| `salePrice` | `number (double)` | — |
| `costPrice` | `number (double)` | — |

### CompleteInspectionItemDto

`PianoBeauty.Application.Features.Inspections.DTOs.CompleteInspectionItemDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `criterion` | `string nullable` | — |
| `result` | `string nullable` | — |
| `notes` | `string nullable` | — |

### DispatchReturnInspectionDto

`PianoBeauty.Application.Features.Inventory.DTOs.DispatchReturnInspectionDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `instrumentId` | `integer (int64)` | — |
| `decision` | `string nullable` | — |
| `locationId` | `integer (int64)` | — |
| `notes` | `string nullable` | — |

### CreateOrderHandoverItemDto

`PianoBeauty.Application.Features.Inventory.DTOs.CreateOrderHandoverItemDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `instrumentId` | `integer (int64) nullable` | — |
| `accessoryId` | `integer (int64) nullable` | — |
| `quantity` | `integer (int32)` | — |
| `salePrice` | `number (double) nullable` | — |
| `notes` | `string nullable` | — |

### OrderHandoverDeliveryInfoDto

`PianoBeauty.Application.Features.Inventory.DTOs.OrderHandoverDeliveryInfoDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `carrierName` | `string nullable` | — |
| `recipientName` | `string nullable` | — |
| `recipientPhone` | `string nullable` | — |
| `recipientAddress` | `string nullable` | — |
| `taxOrCccd` | `string nullable` | — |
| `companyName` | `string nullable` | — |
| `recipientEmail` | `string nullable` | — |
| `deliveryNotes` | `string nullable` | — |
| `latitude` | `number (double) nullable` | — |
| `longitude` | `number (double) nullable` | — |
| `geocodedAddress` | `string nullable` | — |
| `addressDetails` | `string nullable` | — |

### OutboundOrderPaymentDetailsDto

`PianoBeauty.Application.Features.Inventory.DTOs.OutboundOrderPaymentDetailsDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `customerBankAccountNumber` | `string nullable` | — |
| `customerBankName` | `string nullable` | — |
| `paymentMethod` | `string nullable` | — |
| `taxRate` | `number (double) nullable` | — |
| `discountRate` | `number (double) nullable` | — |

### RepairMaterialPick

`PianoBeauty.Domain.Entities.RepairMaterialPick`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `repairPartId` | `integer (int64)` | — |
| `sparePartLotId` | `integer (int64) nullable` | — |
| `quantity` | `integer (int32)` | — |
| `legacySparePartId` | `integer (int64) nullable` | — |
| `locationId` | `integer (int64) nullable` | — |

### DispatchWarrantyPartDto

`PianoBeauty.Application.Features.Inventory.DTOs.DispatchWarrantyPartDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `sparePartId` | `integer (int64)` | — |
| `quantity` | `integer (int32)` | — |

### DispatchAccessoryReturnDto

`PianoBeauty.Application.Features.Inventory.DTOs.DispatchAccessoryReturnDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `orderHandoverItemId` | `integer (int64)` | — |
| `locationId` | `integer (int64)` | — |

### OutboundAccessoryItemDto

`PianoBeauty.Application.Features.Inventory.DTOs.OutboundAccessoryItemDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `accessoryId` | `integer (int64)` | — |
| `quantity` | `integer (int32)` | — |
| `salePrice` | `number (double) nullable` | — |
| `notes` | `string nullable` | — |

### UpdateOutboundAccessoryItemDto

`PianoBeauty.Application.Features.Inventory.DTOs.UpdateOutboundAccessoryItemDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `orderHandoverItemId` | `integer (int64)` | — |
| `status` | `string nullable` | — |
| `availableQuantity` | `integer (int32) nullable` | — |
| `notes` | `string nullable` | — |

### UpdateOutboundOrderItemDto

`PianoBeauty.Application.Features.Inventory.DTOs.UpdateOutboundOrderItemDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `outboundOrderItemId` | `integer (int64)` | — |
| `status` | `string nullable` | — |
| `notes` | `string nullable` | — |

### OutboundOrderPriceLineDto

`PianoBeauty.Application.Features.Inventory.DTOs.OutboundOrderPriceLineDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `outboundOrderItemId` | `integer (int64)` | — |
| `price` | `number (double)` | — |

### FloorArea

`PianoBeauty.Application.Features.Inventory.DTOs.FloorArea`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `id` | `string nullable` | — |
| `x` | `number (double)` | — |
| `y` | `number (double)` | — |
| `width` | `number (double)` | — |
| `height` | `number (double)` | — |
| `points` | `FloorPoint[] nullable` | — |
| `name` | `string nullable` | — |
| `category` | `string nullable` | — |

### FloorRow

`PianoBeauty.Application.Features.Inventory.DTOs.FloorRow`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `id` | `string nullable` | — |
| `x` | `number (double)` | — |
| `y` | `number (double)` | — |
| `width` | `number (double)` | — |
| `height` | `number (double)` | — |
| `name` | `string nullable` | — |
| `areaId` | `string nullable` | — |
| `locationIds` | `integer (int64)[] nullable` | — |
| `count` | `integer (int32)` | — |
| `capacity` | `integer (int32)` | — |
| `sourceType` | `string nullable` | — |

### FloorTag

`PianoBeauty.Application.Features.Inventory.DTOs.FloorTag`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `id` | `string nullable` | — |
| `kind` | `string nullable` | — |
| `label` | `string nullable` | — |
| `x` | `number (double)` | — |
| `y` | `number (double)` | — |

### FloorWall

`PianoBeauty.Application.Features.Inventory.DTOs.FloorWall`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `id` | `string nullable` | — |
| `x1` | `number (double)` | — |
| `y1` | `number (double)` | — |
| `x2` | `number (double)` | — |
| `y2` | `number (double)` | — |

### ReceivingItemDetailDto

`PianoBeauty.Application.Features.Receiving.DTOs.ReceivingItemDetailDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `serialNumber` | `string nullable` | — |
| `year` | `integer (int32) nullable` | — |
| `origin` | `string nullable` | — |
| `locationId` | `integer (int64) nullable` | — |
| `isRepairable` | `boolean nullable` | — |

### ReceivingLineInspectionItemDto

`PianoBeauty.Application.Features.Receiving.DTOs.ReceivingLineInspectionItemDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `receivingInstrumentId` | `integer (int64)` | — |
| `result` | `string nullable` | — |
| `discrepancyReason` | `string nullable` | — |

### RepairableReportPartDto

`PianoBeauty.Application.Features.Repairs.DTOs.RepairableReportPartDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `sparePartId` | `integer (int64)` | — |
| `quantity` | `integer (int32)` | — |

### CreateSparePartNoteItemDto

`PianoBeauty.Application.Features.SparePartNotes.DTOs.CreateSparePartNoteItemDto`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `sparePartId` | `integer (int64)` | — |
| `recommendedQuantity` | `integer (int32)` | — |
| `estimatedUnitPrice` | `number (double)` | — |
| `note` | `string nullable` | — |

### LineInput

`PianoBeauty.Application.Features.SparePartPurchases.LineInput`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `sparePartId` | `integer (int64) nullable` | — |
| `partName` | `string nullable` | — |
| `category` | `string nullable` | — |
| `unit` | `string nullable` | — |
| `boxes` | `BoxInput[] nullable` | — |
| `itemType` | `string nullable` | — |
| `accessoryId` | `integer (int64) nullable` | — |

### WarehouseArrangementRequestMove

`PianoBeauty.Application.Features.Inventory.DTOs.WarehouseArrangementRequestMove`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `instrumentId` | `integer (int64)` | — |
| `fromLocationId` | `integer (int64)` | — |
| `toLocationId` | `integer (int64)` | — |

### FloorPoint

`PianoBeauty.Application.Features.Inventory.DTOs.FloorPoint`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `x` | `number (double)` | — |
| `y` | `number (double)` | — |

### BoxInput

`PianoBeauty.Application.Features.SparePartPurchases.BoxInput`

| Trường | Kiểu | Required theo OpenAPI |
|---|---|---|
| `quantity` | `integer (int32)` | — |
| `purchasePrice` | `number (double)` | — |
| `locationId` | `integer (int64)` | — |
