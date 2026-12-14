# Nhật ký Bài 5 – gRPC (Đỗ Trọng Dũng – dtc245200730)

Nhật ký đầy đủ (lệnh, kết quả, ảnh, giải thích, bảng phá thử) ở [../README.md](../README.md). File này tóm tắt tiến trình theo commit.

| Phần | Bước | Commit | Việc | Kết quả thấy được |
|---|---|---|---|---|
| CalcGrpc | 1 | `buoc 1` | Solution, 2 project, gói gRPC | Build 0 lỗi |
| CalcGrpc | 2 | `buoc 2` | `calculator.proto` | 5 rpc, 4 message |
| CalcGrpc | 3 | `buoc 3` | `<Protobuf>` Server/Client | Sinh `CalculatorBase`, `CalculatorClient` |
| CalcGrpc | 4 | `buoc 4` | `CalculatorService` | Đổi `Add` thành `Cong` → lỗi build CS0115 |
| CalcGrpc | 5 | `buoc 5` | `AddGrpc`, `MapGrpcService`, Kestrel `Http2` | Nghe cổng 5200; HTTP/1.1 → 400 |
| CalcGrpc | 6 | `buoc 6` | Máy khách gọi 4 phép tính | 30, 7, 56, 25 |
| CalcGrpc | 7 | `buoc 7` | Mã lỗi, deadline, hủy | `InvalidArgument`, `DeadlineExceeded`, `Cancelled` |
| CalcGrpc | 8 | `buoc 8` | Server streaming, `Sqrt`, `Countdown`, phá thử | Bảng 7 đủ 10 dòng; deadline 700 ms → 4 dòng |
| EduSubmit | 1 | `buoc 1` | Solution 3 project, 5 câu hỏi thiết kế | Build 0 lỗi |
| EduSubmit | 2 | `buoc 2` | `grading.proto` dùng chung | Sinh `GradingServiceBase`, `GradingServiceClient` |
| EduSubmit | 3 | `buoc 3` | `GradingService` chấm theo độ dài | Nghe cổng 5101 |
| EduSubmit | 4 | `buoc 4` | Kênh và client gRPC trong DI | `GET :5000/` → 200 |
| EduSubmit | 5 | `buoc 5` | `POST /api/submissions` gọi gRPC | JSON → Protobuf → JSON |
| EduSubmit | 6 | `buoc 6` | Chạy 3 cửa sổ | Điểm 8, 3, 10; cửa sổ 1 in `[Grading]` |
| EduSubmit | 7 | `buoc 7` | Đo JSON và Protobuf | Yêu cầu 134 so với 79 byte |
| EduSubmit | 8 | `buoc 8` | BT1, sửa lỗi 500, `requests.http`, phá thử | 10/10 ca đạt |
