# Điều phối OCR và benchmark

Đối chiếu code tại `d7c948a`. Session và hàng đợi OCR đã có trong frontend. Các phép đo phía dưới là số liệu lịch sử trên bộ mẫu được ghi nhận, chưa phải kết quả chạy lại ở bản đối chiếu này.

## Triển khai hiện tại

- createPdfSession mở và tái sử dụng tài liệu cho native extraction, viewer và OCR trong vòng đời phiên.
- processOcrQueue hỗ trợ một hoặc hai lane. Mỗi lane nhận số trang từ hàng đợi; kết quả đặt vào vị trí nguồn để giữ thứ tự khi hai lane hoàn tất khác nhau.
- Một phiên có autoOcr và confirmOnSave. Contract dùng giá trị mặc định true/true. Hai đường import Invoice truyền true/false.
- ImportPianoReview chọn trang cần OCR qua getAutomaticOcrPages. Có thao tác hủy, thử lại từng trang và nhận dạng các trang cần kiểm tra.
- pdfPageOcr triển khai các đường nhận dạng theo trang/cột/ô. Kết quả OCR được hợp nhất với bản nháp theo dấu vết trang và sửa tay.
- scripts/ocr-benchmark.js cung cấp công cụ benchmark. Các kỳ vọng về số worker, lượt gọi OCR, thời gian và bộ nhớ cần gắn với cấu hình/bộ mẫu cụ thể.

Không có file pdfOcrWorkerManager.js riêng trong bản hiện tại. Các yêu cầu nâng cấp pool và benchmark còn trong backlog phải được đánh giá như công việc tiếp theo.

[Batch processor](../frontend/pianobeauty-web/src/services/pdfOcrBatchProcessor.js) · [OCR service](../frontend/pianobeauty-web/src/services/pdfPageOcr.js) · [Backlog](../tasks/backlog/inbound-ocr-batch-benchmark.md)

## Số liệu baseline lịch sử

| Cấu hình trên Chrome máy phát triển | Dòng trang 1/2/3 | Số lượt OCR | Thời gian đầu cuối |
|---|---:|---:|---:|
| Baseline, 216 DPI, 1 worker, các đường nhận dạng từng ô hiện có | 32 / 38 / 28 | Chưa được ghi trong lượt baseline đầu | 89,3 giây |
| OCR cột theo lô, 1 worker | 32 / 50 / 28 | 681 | 43,7 giây |
| OCR cột theo lô, 2 worker | 32 / 50 / 28 | 681 | 36,6 giây |

Mẫu EP-260919 có 3 trang scan và đáp án tạm gồm 32/50/28 dòng, cả dòng piano bench cuối cùng. Bảng đáp án được nhập thủ công từ ảnh PDF và cần được người dùng rà lại trước khi coi là chuẩn vàng. Lượt 2 worker trong báo cáo cũ so với đáp án tạm được 59/110 dòng khớp đủ model, serial, quantity và price; số trường khớp là model 77/110, serial 87/110, quantity 110/110, price 105/110. Kết quả trả đủ số dòng, song chưa đạt chất lượng để tự chấp nhận. Tổng tính từ các giá OCR là 1.743.000 JPY trong khi PDF in 1.800.000 JPY. Hệ thống phải giữ cảnh báo chênh lệch và bắt người dùng rà soát.

Thời gian của hai worker ngắn hơn lượt baseline đầu khoảng 59%; một worker ngắn hơn khoảng 51%. Đây là một lượt mỗi cấu hình trên cùng Chrome, gồm khởi tạo và tải tài nguyên worker. Không đo bộ nhớ peak. Chưa so được chính xác thời gian baseline theo trang vì phiên baseline đầu không ghi timestamp từng trang. Con số này chỉ là tín hiệu benchmark ban đầu, không phải kết luận đạt mục tiêu 30%. Trước khi chấp nhận tối ưu cần chuẩn hóa đáp án model/serial/giá và đo ít nhất 5 lượt luân phiên theo giao thức bên dưới.

## Giao thức cho lần benchmark tiếp theo

1. **Đóng băng đối chứng.** Ghi commit và diff của working tree vì nhánh đọc bảng dày đang có thay đổi. Ghi máy, RAM, CPU, trình duyệt, phiên bản PDF.js/Tesseract, cấu hình và mã băm PDF. Đối chứng là pipeline hiện tại ở 216 DPI, một worker, gồm cả bước đọc chữ rồi OCR các trang cần thiết. Harness kích hoạt thao tác OCR ngay để loại thời gian chờ người bấm khỏi cả hai bên.
2. **Đáp án độc lập.** Dùng EP-260919 làm ca hồi quy đầu tiên. Theo đối chiếu trực quan ban đầu, ba trang có 32/50/28 dòng hàng, trong đó có dòng ghế; tổng in là 1.800.000 JPY. Kiểm lại đáp án model, serial, lượng, giá, tiền tệ và từng dòng trước khi dùng để chấm. Giữ nguyên khác biệt giữa tổng in và tổng tính nếu chứng từ thực sự có chênh lệch. Bổ sung Sales Contract 200007.pdf, PDF native, mixed, scan mờ và Invoice. Tách file hiệu chỉnh khỏi file giữ lại để nghiệm thu. Chứng từ thật và ảnh riêng tư ở máy thử.
3. **Đo cùng biên thời gian.** Từ lúc nhận File tới khi bản nháp trang cuối sẵn sàng rà soát. Ghi riêng phân tích, khởi tạo worker, render, OCR từng trang, merge và thời gian tới trang đầu. Ghi số worker, số lần render và số `recognize()` theo trang/cột/ô, số ô phải sửa hoặc cảnh báo. Tác vụ song song có thời gian chồng lấp nên thời gian tổng lấy từ đồng hồ đầu cuối.
4. **So sánh lặp lại.** Đo riêng lượt tải tài nguyên lần đầu và lượt đã có cache. Đề xuất ít nhất 5 lượt mỗi cấu hình ở điều kiện cache ấm, luân phiên bản cũ/mới trên cùng máy. Báo số lượt, median và khoảng min–max. Ghi peak bộ nhớ process trình duyệt/worker bằng cùng phương pháp, thêm số canvas và tổng pixel cực đại. Nếu công cụ chỉ đo được JS heap, ghi rõ phạm vi và đánh dấu thiếu số liệu WASM/canvas.
5. **Chấm độ đúng.** Ghép đáp án theo trang và vị trí vật lý trước khi so STT. Báo thiếu, thừa, trùng, sai thứ tự và tỷ lệ dòng đúng đủ chín trường. Model và serial chấm khớp nguyên chuỗi; lượng/giá so giá trị số và giá so cùng tiền tệ. Dòng thiếu hoặc ô bỏ trống trong khi đáp án có giá trị phải tính sai. Báo riêng ô sai nhưng được chấp nhận và ô được gắn cờ. Không lấy tổng tiền khớp thay cho kiểm tra từng đơn giá.
6. **Ma trận tối ưu.** Chạy từng thay đổi riêng: dùng chung tài liệu → tận dụng từ và bbox → OCR lại ô có bằng chứng nghi ngờ → thử 150/180/200/216 DPI → thử pool 1/2 worker. Thử grayscale, cân bằng nền bằng ngưỡng cục bộ, deskew, lọc nhiễu và tăng tương phản trên nhóm ảnh có triệu chứng tương ứng. Ghi rõ tham số và thời gian. Mỗi lượt đọc lại phải ghi lý do: thiếu vùng, ký tự mơ hồ, xung đột giữa các lượt hoặc kiểm tra nghiệp vụ thất bại. Giữ nhánh đọc từng ô khi thử nghiệm chứng minh cần thiết.
7. **Điều kiện chấp nhận.** Trên tập scan/mixed nghiệm thu, tính thời gian một lượt toàn tập bằng tổng thời gian đầu cuối các tài liệu; so median giữa các lượt. Mục tiêu giảm ít nhất 30% theo `1 − T_mới/T_đối_chứng`. Báo riêng từng file và nhóm native. Chỉ chấp nhận nếu số dòng thiếu/thừa/trùng, tỷ lệ đúng model, serial, lượng, giá và tỷ lệ đúng cả dòng đều tương đương hoặc tốt hơn trên tập giữ lại; kiểm tra riêng EP-260919 để tránh che khuất hồi quy. PDF toàn native phải đi qua luồng 0 OCR. Dữ liệu sửa tay, hủy, retry, đổi file và đóng modal phải vượt kiểm thử. Nếu chưa đạt, ghi kết quả và giữ cấu hình đã chứng minh tốt hơn.

Báo cáo bàn giao gồm cấu hình, bộ đáp án, số liệu từng lần chạy, bảng so sánh chất lượng/thời gian/bộ nhớ, ví dụ sai còn lại và quyết định dùng cấu hình nào. **30% là mục tiêu; chưa có kết quả đo cho thiết kế này.**
