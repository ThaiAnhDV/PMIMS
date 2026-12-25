# Phạm vi sản phẩm PMIMS

Đối chiếu với code tại commit `d7c948a` trên `chore/frontend-unused`. Tài liệu mô tả chức năng hiện có. Các chỉ tiêu tốc độ, độ chính xác OCR và tải đồng thời cần phép đo riêng trước khi ghi nhận là kết quả đạt được.

## Mục tiêu

PMIMS là ứng dụng web nội bộ của PianoBeauty để quản lý từng cây đàn, nhập hàng, vị trí kho, bán và giao hàng, sửa chữa, hậu mãi và thu chi. Mỗi cây đàn có mã tồn kho, serial khi có, model, tình trạng, trạng thái và lịch sử nghiệp vụ.

## Người dùng

Code hỗ trợ năm mã vai trò đăng nhập `BUSINESS_OWNER`, `ADMIN`, `SALE_STAFF`, `WAREHOUSE_STAFF`, `REPAIR_TECHNICIAN`. Quyền cụ thể còn phụ thuộc permission của role và kiểm tra nghiệp vụ trong từng handler. [Vai trò và phân quyền](user-roles.md)

## Phạm vi đang có

| Nhóm | Chức năng |
|---|---|
| Danh mục | Hãng, loại đàn, model, nhà cung cấp, kho, vị trí, sơ đồ kho, phụ kiện và linh kiện |
| Nhập hàng | Import Sales Contract và Commercial Invoice, xem và sửa bản nháp, kiểm tra serial, lưu file gốc, nhận thực tế, xử lý thiếu bằng khấu trừ hoặc giao bù, chốt phiếu nhập |
| Tồn kho | Tra cứu từng đàn, điều chuyển, sắp xếp kho thủ công và xem trước/áp dụng đề xuất, lịch sử giao dịch, báo mất/hỏng và duyệt điều chỉnh |
| Bán và giao hàng | Chọn đàn theo điều kiện xuất/FIFO, giữ hàng, lấy hàng, sửa trước xuất, bàn giao và chốt xuất, theo dõi giao hàng và thanh toán |
| Sửa chữa | Phân công và hạn xử lý, báo cáo kỹ thuật, yêu cầu/xuất/sử dụng/trả linh kiện, duyệt kết quả, sửa lại và thanh lý |
| Hậu mãi | Sửa tận nơi, bảo hành, nhận hàng trả, sửa hàng trả và cất lại kho, xác nhận hoàn tiền theo nghiệp vụ |
| Kiểm kê | Giao nhiệm vụ, kiểm đếm, báo cáo, duyệt và cập nhật tồn kho, gia hạn nhiệm vụ |
| Thu chi | Nguồn tiền, cấu hình lương, bảng lương, khoản thu/chi và báo cáo liên quan đơn hàng |
| Tài khoản | Đăng nhập JWT, hồ sơ cá nhân, đổi/quên/đặt lại mật khẩu, quản lý user, role, permission và nhóm quyền |
| Thông báo | Socket.IO chuyển tín hiệu thay đổi từ backend tới các phiên trình duyệt đã xác thực |

## Ranh giới triển khai

- Luồng nhập hiện hành dựa trên Contract/Invoice. Các endpoint nguồn lô Batch/PO và giá bán theo phiên bản đã ngừng sử dụng trả `410`.
- Giá bán đang có màn hình và API theo model/tình trạng. Việc còn entity hoặc bảng lịch sử trong code không đồng nghĩa có một luồng giao diện đang sử dụng.
- Thu chi nội bộ được triển khai qua nhóm `accounting`. Phạm vi này chưa xác lập hệ thống sổ cái tổng hợp hay CRM đầy đủ.
- PDF.js, OCR Tesseract và rà soát bản nháp chạy ở frontend. OCR cung cấp dữ liệu để người dùng đối chiếu và chỉnh sửa trước khi lưu.
- Thông số benchmark cũ chỉ có giá trị trên bộ mẫu và môi trường ghi trong từng đặc tả OCR.

## Kiến trúc và vận hành hiện tại

Backend ASP.NET Core 8 tổ chức thành API, Application, Domain, Infrastructure. Application dùng MediatR; Infrastructure dùng EF Core/Pomelo và MySQL 8. Frontend React/Vite nằm trong `frontend/pianobeauty-web`. Dịch vụ Node Socket.IO chạy riêng.

Docker Compose chạy `db`, `api`, `realtime`, `web`. Cả bốn có healthcheck. API áp dụng migration trước khi nhận HTTP; web chờ API và realtime healthy. MySQL và file upload dùng named volume. Cấu hình Compose hiện bind cổng vào loopback và dùng URL frontend local. [Hướng dẫn chạy](../README.md)

## Nguồn đối chiếu

- [API hiện hành](api-contracts.md)
- [Chức năng và luồng nghiệp vụ](features.md)
- [Mô hình miền](domains.md)
- [Điểm vào backend](../backend/PianoBeauty.API/Program.cs)
- [Điều hướng frontend](../frontend/pianobeauty-web/src/App.jsx)
