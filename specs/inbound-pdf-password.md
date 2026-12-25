# Mật khẩu mở PDF

Đối chiếu code tại `d7c948a`. Đã có xử lý password session cho Sales Contract và cả hai đường import Invoice.

## Hành vi hiện hành

`createPdfSession` nối callback `loadingTask.onPassword` của PDF.js. Callback gửi về file, cờ incorrect và hàm submit mật khẩu cho cùng loading task. Mã reason=2 được ánh xạ thành incorrect. Phiên chờ mở thành công hoặc bị hủy trước khi tiếp tục đọc/OCR.

Màn import dùng hook/component panel chung để nhập mật khẩu, báo sai và cho thử lại. Mật khẩu được chuyển cho PDF.js trong phiên frontend. Nó không phải trường trong DTO lưu Contract/Invoice và không được ghép vào URL tải file.

`dispose()` đánh dấu phiên đã đóng, reject yêu cầu chờ bằng AbortError và destroy loading task nếu có. Đổi tài liệu dùng session mới. Các thao tác hủy cần giữ kết quả của file cũ khỏi bản nháp file mới.

Viewer có thể tạo session riêng với autoOcr=false và confirmOnSave=false. Mở bản gốc bằng trình đọc độc lập có thể cần nhập lại mật khẩu. File gốc vẫn có API upload riêng trong luồng lưu chứng từ.

## Nguồn và kiểm tra

- [Session PDF](../frontend/pianobeauty-web/src/services/pdfOcrBatchProcessor.js)
- [Test password](../frontend/pianobeauty-web/src/services/pdfPassword.test.js)
- [Import viewer](../frontend/pianobeauty-web/src/components/admin/ImportPdfViewer.jsx)
- [Contract](../frontend/pianobeauty-web/src/components/admin/SalesContractManagement.jsx)
- [Invoice](../frontend/pianobeauty-web/src/components/admin/InvoiceManagement.jsx)

Test tự động bao phủ cơ chế callback và hủy phiên. Kiểm tra giao diện với file mã hóa cụ thể vẫn cần tài liệu đầu vào tương ứng. [Luồng PDF](inbound-scanned-pdf.md)
