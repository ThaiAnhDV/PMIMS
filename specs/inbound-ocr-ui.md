# Giao diện rà soát PDF và OCR

Đối chiếu code tại `d7c948a`. Các điểm nhập Sales Contract, Invoice trực tiếp và Invoice từ Contract dùng ImportPianoReview cùng panel PDF.

## Thành phần giao diện

| Thành phần | Hành vi hiện có |
|---|---|
| ImportPdfPanel | Bật/tắt đối chiếu tài liệu gốc, cung cấp context cho panel và controls |
| ImportPdfViewer | Hiển thị PDF theo session, có xử lý mật khẩu |
| ImportPianoReview | Danh sách trang, trạng thái OCR, tiến độ và hủy, bảng/thẻ bản nháp, chỉnh ô và chọn ứng viên |
| Bộ chọn trang | Nhận dạng trang, nhận dạng lại và xử lý các trang cần kiểm tra |
| Sửa dòng | Sửa trường, thêm/bỏ dòng và tính lại phần dữ liệu liên quan |
| Xác nhận | Xác nhận trang/tổng lệch và điều kiện lưu tùy review/session của luồng nhập |
| Footer lưu | Gọi service lưu Contract hoặc Invoice, hiển thị kết quả/lỗi theo màn hình |

Nhãn bật tài liệu hiện dùng “Đối chiếu PDF gốc”/“Ẩn PDF gốc”, hoặc ảnh nếu file được chuẩn bị từ ảnh. Nút có aria-expanded và aria-controls. Icon và trạng thái nút được khai báo ở component/CSS dùng chung.

Contract dùng session mặc định confirmOnSave=true; hai đường Invoice đặt confirmOnSave=false. Vì vậy điều kiện trang OCR còn cần rà soát trước khi lưu phải theo needsPageReview, không áp một quy tắc xác nhận duy nhất cho cả ba màn.

## Vòng đời tương tác

Chọn tài liệu kích hoạt phân tích và OCR tự động theo session. Người dùng có thể mở bản gốc, chỉnh bản nháp, chạy lại trang và hủy công việc. Đổi file/đóng panel phải đi qua cơ chế hủy phiên của màn import. Panel mật khẩu xuất hiện khi PDF.js yêu cầu mở khóa.

## Nguồn và kiểm tra

- [ImportPianoReview](../frontend/pianobeauty-web/src/components/admin/ImportPianoReview.jsx)
- [ImportPdfPanel](../frontend/pianobeauty-web/src/components/admin/ImportPdfPanel.jsx)
- [CSS panel](../frontend/pianobeauty-web/src/components/admin/ImportPdfPanel.css)
- [Quyết định rà soát trang](../frontend/pianobeauty-web/src/services/pdfImportReview.js)

Bố cục, bàn phím/focus và tính tiếp cận cần kiểm tra trên viewport/file cụ thể. Bản chuẩn hóa này chưa thực hiện lại một lượt kiểm tra giao diện ở toàn bộ kích thước màn hình. [Luồng PDF](inbound-scanned-pdf.md) · [Mật khẩu PDF](inbound-pdf-password.md)
