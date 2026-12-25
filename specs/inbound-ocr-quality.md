# Chuẩn hóa và rà soát chất lượng OCR

Đối chiếu code tại `d7c948a`. Tài liệu mô tả parser và cơ chế rà soát đang có. Những số liệu từ benchmark cũ được giữ để truy vết bộ mẫu.

## Chuẩn hóa giá

parseOcrPrice giữ khác biệt giữa số nguyên JPY và số có phần thập phân của tiền tệ khác. Khi nhận ký hiệu ¥/￥/Y hoặc ngữ cảnh JPY không có ký hiệu $, parser chấp nhận số nguyên hay nhóm ba chữ số phân cách bởi dấu chấm/phẩy. ¥14.000 và ¥14,000 đều thành 14000. Chuỗi không khớp mẫu trả null. Đường tiền tệ khác chấp nhận dấu phẩy nhóm nghìn và dấu chấm thập phân, nên $14.50 được giữ là 14.5.

Giá 0 là giá trị hợp lệ khi chuỗi khớp mẫu. Chuỗi trống và nhóm chữ số sai trả null. Đây là quy tắc của parser giá OCR; parser Excel/native có đường xử lý riêng trong service Contract/Invoice.

## Đối chiếu kết quả

ImportPianoReview có ô chỉnh sửa, ứng viên OCR/model, nguồn trang, tổng tạm tính và cảnh báo. Các mô-đun dense/grid/table và merge giữ dữ liệu cần rà soát giữa lần đọc và lần sửa. Số điểm confidence hoặc tổng tiền khớp chưa đảm bảo serial/model đúng trên tài liệu thực tế.

Serial được xử lý như chuỗi để giữ số 0 đầu. Kiểm tra trùng serial ở backend là bước độc lập với nhận dạng OCR và vẫn được chạy trước khi lưu/nhập kho theo từng luồng.

[Parser giá](../frontend/pianobeauty-web/src/services/pdfOcrPrice.js) · [Bảng rà soát](../frontend/pianobeauty-web/src/components/admin/ImportPianoReview.jsx) · [Test OCR/merge](../frontend/pianobeauty-web/src/services)

## Phạm vi xác minh

Bản cập nhật đặc tả này đối chiếu code và các test hiện có. Chưa chạy lại benchmark trên PDF thực tế EP-260919/EP-260926. Yêu cầu tăng tỷ lệ nhận dạng, phát hiện mọi dòng thiếu và hiệu chỉnh mọi ngưỡng confidence cần có tập chuẩn/phép đo riêng.

## Số liệu đối chiếu lịch sử

Đáp án là dữ liệu đọc từ lớp chữ của bản chuẩn do người dùng chỉ định. Ghép theo số trang và vị trí vật lý trên trang. STT do OCR đọc cũng là một trường cần chấm. Các số dưới đây là kết quả trước khi người dùng sửa.

| Chỉ số | EP-260919 so với EP-260918 | EP-260926 so với EP-260925 |
|---|---:|---:|
| Dòng hàng theo trang, gồm cả ghế | 32 / 50 / 28 | 32 / 50 / 27 |
| Dòng đúng cả model, serial, số lượng và đơn giá | 59/110 | 39/109 |
| Model đúng nguyên chuỗi | 77/110 | 74/109 |
| Serial đúng nguyên chuỗi | 87/110 | 80/109 |
| Số lượng đúng | 110/110 | 104/109 |
| Đơn giá đúng | 105/110 | 86/109 |
| Đơn giá trống / có giá trị nhưng sai | 5 / 0 | 21 / 2 |
| Tổng các dòng OCR đủ lượng và giá / tổng chuẩn (JPY) | 1.743.000 / 1.800.000 | 1.407.038 / 1.750.000 |

Hai báo cáo lưu từng ô lệch cùng lần đọc chính và phụ. Chúng là bằng chứng lỗi, chỉ chứa các ô sai của lần chạy trước. Bộ chấm cần dùng **toàn bộ bảng chuẩn** để phát hiện cả ô trước đúng, sau sai. Các báo cáo đối chiếu EP-260919 và EP-260926 được giữ trong thư mục outputs của máy benchmark vì có serial và giá hợp đồng.
