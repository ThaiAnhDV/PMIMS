# Nhập PDF có lớp chữ và PDF scan

Đối chiếu code tại `d7c948a`. Áp dụng cho Import Sales Contract, Invoice trực tiếp và Invoice từ Contract.

## Luồng đang chạy

1. Chọn file và chuẩn bị tài liệu PDF. PDF.js mở tài liệu qua session do màn import sở hữu. Tài liệu cần mật khẩu đi qua [panel mật khẩu](inbound-pdf-password.md).
2. Parser đọc chữ theo từng trang, tạo dòng hàng và thông tin cần rà soát. Trang thiếu dữ liệu có trạng thái riêng; kết quả gắn số trang nguồn.
3. `ImportPianoReview` tự gọi OCR cho các trang được chọn bởi `getAutomaticOcrPages` khi session bật autoOcr. Contract dùng mặc định autoOcr=true. Invoice trực tiếp và Invoice từ Contract hiện truyền autoOcr=true, confirmOnSave=false.
4. Người dùng mở bản gốc cạnh bản nháp, sửa trường, chọn ứng viên, thêm/bỏ dòng, nhận dạng lại trang và xử lý cảnh báo/tổng lệch. Lần chạy lại hợp nhất theo dữ liệu trang và dấu vết sửa tay của phiên.
5. Lưu chứng từ đi qua service của Contract/Invoice. Upload file gốc là thao tác API riêng sau khi có chứng từ. Mật khẩu mở PDF chỉ thuộc phiên frontend.

## Thành phần và nguồn dữ liệu

| Thành phần | Vai trò |
|---|---|
| pdfRuntime.js | Lazy-load PDF.js và worker dùng chung cho parser, viewer và OCR |
| pdfOcrBatchProcessor.js | Session PDF, xử lý mật khẩu/hủy và hàng đợi một hoặc hai lane |
| pdfImportReview.js | Phân tích trang, đánh dấu rà soát và quyết định trang cần OCR |
| pdfPageOcr.js | Điều phối nhận dạng, worker Tesseract và kết quả theo trang |
| pdfOcrGrid/Table/Dense/Header/Price | Phân tích bảng, tiêu đề, ô và chuẩn hóa giá |
| ImportPianoReview | Tiến độ, hủy, sửa bản nháp và hợp nhất kết quả |
| ImportPdfPanel/ImportPdfViewer | Đối chiếu bản gốc |

Các file service nằm trong [src/services](../frontend/pianobeauty-web/src/services). [ImportPianoReview](../frontend/pianobeauty-web/src/components/admin/ImportPianoReview.jsx) · [Định nghĩa asset OCR](../frontend/pianobeauty-web/scripts/ocrAssets.mjs)

## Dữ liệu và vòng đời

Mỗi lần chọn tài liệu tạo session. Đổi file hoặc đóng phiên hủy loading task và loại kết quả không thuộc phiên đang hoạt động. OCR giữ kết quả theo thứ tự trang nguồn. Parser/worker có thể cho kết quả sai hoặc thiếu dòng; ô cần rà soát và thao tác chỉnh sửa vẫn là một phần của luồng nhập.

Worker, mã WASM và dữ liệu tiếng Anh được đóng gói/serve cùng frontend qua ocr-assets. Bước xem trước/OCR xử lý tại trình duyệt. File gốc có thể được gửi về API trong bước lưu/upload chứng từ theo các service hiện có.

## Kiểm tra hồi quy

Các ca có test hiện hành bao gồm ghép trang, bảo toàn sửa tay, xử lý mật khẩu, giá OCR và parser Contract/Invoice. Các mẫu scan mờ, xoay, chữ sát mép, tài liệu thực tế và thao tác ở từng viewport cần được kiểm tra bằng file tương ứng; số test tự động chưa xác lập độ chính xác trên toàn bộ tài liệu nhà cung cấp.

[API lưu và upload](api-contracts.md) · [Chất lượng OCR](inbound-ocr-quality.md) · [Benchmark](inbound-ocr-batch-benchmark.md)
