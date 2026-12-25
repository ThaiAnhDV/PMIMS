# Vai trò và phân quyền

Đối chiếu code tại `d7c948a`. Mã vai trò và permission giữ nguyên cách viết trong backend.

## Vai trò đăng nhập

| Mã | Vai trò | Công việc trong các luồng hiện hành |
|---|---|---|
| `BUSINESS_OWNER` | Chủ doanh nghiệp | Quản lý nghiệp vụ, phân công, xét duyệt, nhập hàng, giá bán, thu chi và báo cáo |
| `ADMIN` | Quản trị | Quản lý tài khoản và quyền; tham gia các endpoint nghiệp vụ có liệt kê ADMIN |
| `SALE_STAFF` | Nhân viên bán hàng | Tạo và hoàn tất đơn xuất theo phân công, theo dõi giao hàng, yêu cầu bảo hành/hoàn hàng |
| `WAREHOUSE_STAFF` | Nhân viên kho | Lấy hàng, bàn giao/cất kho, nhiệm vụ kiểm kê và điều chuyển, xuất/nhận linh kiện theo nghiệp vụ |
| `REPAIR_TECHNICIAN` | Kỹ thuật viên | Nhiệm vụ sửa chữa, báo cáo và sử dụng/trả linh kiện, sửa tận nơi, báo cáo bảo hành |

`User` liên kết một `Role` qua `RoleId`. Role liên kết nhiều Permission qua `RolePermissions`. `WAREHOUSE_MANAGER` không thuộc danh sách vai trò đăng nhập được hỗ trợ. Mã `STAFF` còn được chấp nhận ở bước quản lý role, nhưng không nằm trong `RoleCodes.IsSupported` dùng khi đăng nhập và xác thực JWT. [RoleCodes](../backend/PianoBeauty.Domain/RoleCodes.cs) · [User](../backend/PianoBeauty.Domain/Entities/User.cs)

## Quy tắc áp dụng quyền

- API có fallback policy yêu cầu JWT hợp lệ. `[AllowAnonymous]` được áp dụng cho nhóm Auth ở cấp controller, các thao tác hồ sơ và đổi mật khẩu tự kiểm tra danh tính trong handler. Các endpoint login, forgot-password và reset-password hỗ trợ truy cập trước đăng nhập; `/health` cho phép anonymous.
- `[Authorize(Roles = "A,B")]` chấp nhận một trong các vai trò liệt kê. Nếu action và controller cùng khai báo role hoặc permission, các điều kiện đều phải được thỏa mãn.
- Permission được phân giải từ quan hệ role và permission trong database. Cấu hình database có thể thay đổi; tài liệu không coi mọi ADMIN tự động vượt qua tất cả permission.
- Sau kiểm tra ở controller, handler/repository còn kiểm tra người được giao việc, trạng thái chứng từ và dữ liệu liên quan. Quyền hiển thị nút ở frontend không thay thế điều kiện backend.
- Sale bị giới hạn nội dung kỹ thuật của báo cáo sửa tận nơi, lịch sử sửa tận nơi và hoàn hàng trong dữ liệu Dispatch.

[Danh mục endpoint và các attribute phân quyền](api-contracts.md) · [Controller](../backend/PianoBeauty.API/Controllers) · [Authorization](../backend/PianoBeauty.API/Authorization)

## Các permission được khai báo

| Nhóm | Mã |
|---|---|
| Danh mục | `master-data.read`, `master-data.write` |
| Tồn kho | `inventory.read`, `inventory.write`, `inventory.adjustment.approve` |
| Kiểm tra | `inspection.read`, `inspection.write` |
| Sửa chữa | `repair.read`, `repair.write`, `repair.complete` |
| Quản trị | `user.manage`, `role.manage`, `permission.manage` |
| Linh kiện | `spare-part-note.manage` |
| Hợp đồng | `sales-contract.read`, `sales-contract.manage` |

Nguồn là [PermissionCodes](../backend/PianoBeauty.Application/Common/Security/PermissionCodes.cs). Hạn mức tiền duyệt điều chỉnh và cơ chế tự động chuyển cấp theo hạn mức chưa được handler duyệt điều chỉnh triển khai.

## Đăng nhập và vòng đời tài khoản

`POST /api/v1/auth/login` nhận `email`, `password`. Response có `accessToken`, `expiresIn`, `tokenType` và `user` chứa một trường `role` cùng danh sách `permissions`. Thời hạn JWT lấy từ `Jwt:AccessTokenMinutes`; appsettings hiện cấu hình 300 phút, giá trị mặc định của lớp options là 15 phút. Token hết hạn theo thời gian phát hành, không có cơ chế gia hạn do hoạt động người dùng trong API đăng nhập.

Sai mật khẩu tăng bộ đếm. Lần sai thứ năm khóa 30 phút và trả `429`. Lần đăng nhập sau khi hết hạn khóa xóa trạng thái khóa; đăng nhập đúng xóa bộ đếm sai. Có thao tác mở khóa qua quản lý user. Tài khoản inactive và role không được hỗ trợ bị từ chối `403`; sai email/mật khẩu trả `401`.

API hiện có hồ sơ tại `/api/v1/auth/me`, đổi mật khẩu tại `/api/v1/auth/change-password`, cùng forgot/reset-password và quản lý yêu cầu đặt lại mật khẩu. Logout phía frontend xóa phiên đăng nhập. Controller Auth hiện chưa cung cấp endpoint refresh token hoặc logout server.

[Login handler](../backend/PianoBeauty.Application/Features/Authentication/Commands/LoginCommand.cs) · [Auth controller](../backend/PianoBeauty.API/Controllers/AuthController.cs) · [JWT options](../backend/PianoBeauty.Infrastructure/Identity/JwtOptions.cs)
