# Bài 5 – Giao tiếp giữa các dịch vụ với gRPC

Sinh viên: **Đỗ Trọng Dũng – dtc245200730**

Thư mục `Bai5` gồm hai solution:

| Solution | Project | Cổng | Vai trò |
|---|---|---|---|
| `CalcGrpc` | `CalcGrpcService`, `CalcGrpcClient` | 5200 (gRPC) | Ví dụ cơ bản: viết `.proto`, sinh mã, gọi unary và server streaming, xử lý lỗi |
| `GrpcSubmissionSystem` | `Grading.GrpcService`, `Submission.GrpcApi`, `Submission.GrpcClient` | 5101 (gRPC), 5000 (REST) | EduSubmit: REST nhận bài ở cửa trước, gọi dịch vụ chấm bằng gRPC ở phía sau |

---

## Phần 1 – CalcGrpc

### Bước 1: solution hai project, mỗi phía một bộ gói gRPC

![calc-buoc1-build](anh/calc-buoc1-build.png)

```powershell
mkdir CalcGrpc; cd CalcGrpc
dotnet new sln -n CalcGrpc
dotnet new web -n CalcGrpcService -o src/CalcGrpcService
dotnet new console -n CalcGrpcClient -o src/CalcGrpcClient
dotnet sln add src/CalcGrpcService/CalcGrpcService.csproj
dotnet sln add src/CalcGrpcClient/CalcGrpcClient.csproj
dotnet add src/CalcGrpcService package Grpc.AspNetCore --version 2.85.0
dotnet add src/CalcGrpcClient package Google.Protobuf --version 3.36.2
dotnet add src/CalcGrpcClient package Grpc.Net.Client --version 2.85.0
dotnet add src/CalcGrpcClient package Grpc.Tools --version 2.86.0
dotnet new gitignore
dotnet build
```

Thấy: build 2 project, 0 lỗi. Giải thích: máy chủ chỉ cần một gói `Grpc.AspNetCore` vì gói này kéo theo cả Protobuf lẫn công cụ sinh mã. Máy khách là console nên phải cài rời ba gói: `Google.Protobuf` (đóng/mở gói thông điệp), `Grpc.Net.Client` (`GrpcChannel`), `Grpc.Tools` (biên dịch `.proto` thành C#, chỉ dùng lúc build). Dùng mẫu `web` thay cho mẫu `grpc` để không có sẵn `GreeterService`, tự thêm từng phần. Cổng 5200 đặt trong `launchSettings.json`.
