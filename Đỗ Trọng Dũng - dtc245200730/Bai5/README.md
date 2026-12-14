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

### Bước 2: viết hợp đồng `calculator.proto` trước khi viết dòng C# nào

```proto
service Calculator {
  rpc Add (CalcRequest) returns (CalcReply);
  rpc Subtract (CalcRequest) returns (CalcReply);
  rpc Multiply (CalcRequest) returns (CalcReply);
  rpc Divide (CalcRequest) returns (CalcReply);
  rpc MultiplicationTable (TableRequest) returns (stream TableRow);
}
message CalcRequest  { double a = 1; double b = 2; }
message CalcReply    { double result = 1; }
message TableRequest { int32 number = 1; int32 delay_ms = 2; }
message TableRow     { int32 step = 1; string line = 2; }
```

Hợp đồng có 5 thủ tục và 4 thông điệp. Bốn phép tính là **unary** và dùng chung một cặp `CalcRequest`/`CalcReply` vì cùng hình dạng vào/ra. `MultiplicationTable` có chữ `stream` ở phía `returns` nên là **server streaming**: một yêu cầu, máy chủ gửi về nhiều `TableRow`. `package calc` quyết định tên trên dây (`/calc.Calculator/Add`), còn `option csharp_namespace` chỉ quyết định namespace của mã C#. Số `= 1`, `= 2` không phải giá trị mặc định mà là **số thứ tự trường**: trên dây chỉ có số này, không có tên `a`, `b`.

### Bước 3: khai báo `<Protobuf>`, build và xem mã được sinh

![calc-buoc3-sinhma](anh/calc-buoc3-sinhma.png)

```xml
<!-- CalcGrpcService.csproj (máy chủ) -->
<Protobuf Include="Protos\calculator.proto" GrpcServices="Server" />

<!-- CalcGrpcClient.csproj (máy khách) – trỏ vào CÙNG tệp của máy chủ -->
<Protobuf Include="..\CalcGrpcService\Protos\calculator.proto" GrpcServices="Client" />
```

| Project | `GrpcServices` | Lớp sinh ra |
|---|---|---|
| `CalcGrpcService` | `Server` | `Calculator.CalculatorBase` – lớp trừu tượng để **kế thừa** |
| `CalcGrpcClient` | `Client` | `Calculator.CalculatorClient` – lớp để **gọi** |

Thấy: mỗi project có `Calculator.cs` (các lớp thông điệp và mã đóng gói) và `CalculatorGrpc.cs` (stub). Máy chủ không có `CalculatorClient`, máy khách không có `CalculatorBase`. Trên máy em, mã của máy chủ nằm ở `obj/Debug/net10.0/Protos/`, còn của máy khách nằm thẳng ở `obj/Debug/net10.0/` vì tệp `.proto` ở ngoài thư mục project. Giải thích: `Grpc.Tools` chạy `protoc` mỗi lần build. Chỉ có **một** bản `.proto`, sửa một chỗ thì cả hai phía build lại theo. Mã sinh nằm trong `obj/` nên không sửa tay và không commit.

### Bước 4: `CalculatorService` kế thừa lớp được sinh, chỉ điền phần tính toán

```csharp
public class CalculatorService : Calculator.CalculatorBase
{
    public override Task<CalcReply> Add(CalcRequest request, ServerCallContext context)
        => Task.FromResult(new CalcReply { Result = request.A + request.B });

    public override Task<CalcReply> Divide(CalcRequest request, ServerCallContext context)
    {
        if (request.B == 0)
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Khong the chia cho 0."));
        return Task.FromResult(new CalcReply { Result = request.A / request.B });
    }
}
```

Thử đổi `rpc Add` thành `rpc Cong` trong `.proto` rồi build:

```text
error CS0115: 'CalculatorService.Add(CalcRequest, ServerCallContext)': no suitable method found to override
```

Thấy: hợp đồng và mã lệch nhau thì **không build được**, đổi lại `Add` thì hết lỗi. Giải thích: `override` buộc chữ ký phải khớp với lớp sinh từ `.proto`, nên lỗi lộ ra lúc biên dịch chứ không phải lúc chạy như JSON. Hàm gRPC luôn trả `Task<T>`; phép cộng không cần chờ gì nên bọc kết quả bằng `Task.FromResult`. Riêng `Divide` phải tự kiểm tra `B == 0`, vì `double` chia 0 trong C# ra `Infinity` chứ không ném lỗi. Ném `RpcException` kèm `StatusCode` thì máy khách nhận nguyên mã và thông điệp.

### Bước 5: `Program.cs` hai dòng gRPC và khai báo HTTP/2 cho Kestrel

![calc-buoc5-maychu](anh/calc-buoc5-maychu.png)

```csharp
builder.Services.AddGrpc();                 // đăng ký phần lõi gRPC
app.MapGrpcService<CalculatorService>();    // gắn dịch vụ vào tuyến /calc.Calculator/*
```

```json
"Kestrel": { "EndpointDefaults": { "Protocols": "Http2" } }
```

Thấy: máy chủ nghe ở `http://localhost:5200`; gọi `GET /` bằng HTTP/1.1 (giống trình duyệt) thì nhận **400** kèm thông báo máy chủ chỉ nói HTTP/2. Giải thích: gRPC cần HTTP/2. Với `https://` hai bên tự thỏa thuận phiên bản qua TLS, còn chạy `http://` thì không có bước đó nên phải ép Kestrel dùng `Http2`. Đổi lại, cổng này không phục vụ trình duyệt nữa, đúng với vai trò API nội bộ.

### Bước 6: máy khách tạo kênh, tạo client, gọi như gọi hàm

![calc-buoc6-unary](anh/calc-buoc6-unary.png)

```csharp
using var channel = GrpcChannel.ForAddress(serverUrl);          // 1. kênh
var client = new Calculator.CalculatorClient(channel);          // 2. client sinh từ .proto
var addReply = await client.AddAsync(new CalcRequest { A = 10, B = 20 });   // 3. gọi
```

```text
Add(10, 20) = 30
Subtract(10, 3) = 7
Multiply(7, 8) = 56
Divide(100, 4) = 25
```

Thấy: 4 phép tính đều đúng, máy khách in kết quả do tiến trình khác tính. Giải thích: so với `HttpClient` ở Bài 2, máy khách không tự viết URL, không tự `Serialize` JSON, không tự đọc mã trạng thái; client stub làm hết. `ForAddress` chỉ tạo đối tượng kênh, đến lời gọi đầu tiên mới thật sự kết nối. Mọi lời gọi qua mạng đều có hậu tố `Async`.

### Bước 7: ba cơ chế chống "treo": mã lỗi, deadline, hủy

![calc-buoc7-loi](anh/calc-buoc7-loi.png)

```csharp
// Deadline đã qua
client.AddAsync(new CalcRequest { A = 1, B = 2 }, deadline: DateTime.UtcNow.AddMilliseconds(-1));

// Hủy
using var cts = new CancellationTokenSource();
cts.Cancel();
client.AddAsync(new CalcRequest { A = 3, B = 4 }, cancellationToken: cts.Token);

// Bọc chung một chỗ: in kết quả hoặc mã lỗi
catch (RpcException ex) { Console.WriteLine($"{label} -> Loi RPC: {ex.StatusCode} - {ex.Status.Detail}"); }
```

```text
Divide(10, 0) -> Loi RPC: InvalidArgument - Khong the chia cho 0.
Add voi deadline qua khu -> Loi RPC: DeadlineExceeded -
Add bi huy -> Loi RPC: Cancelled - Call canceled by the client.
```

Thấy: ba lỗi, ba mã khác nhau. Cửa sổ máy chủ chỉ ghi log cho `InvalidArgument`; hai lỗi sau không để lại dấu vết gì ở máy chủ. Giải thích: chia cho 0 là lỗi **nghiệp vụ** do máy chủ ném, mã và thông điệp đến máy khách nguyên vẹn. Deadline đã qua và token đã hủy thì máy khách dừng ngay, chưa kịp gửi đi. Deadline là "tôi chỉ chờ đến lúc này", hủy là "tôi không cần kết quả nữa"; đặt cả hai thì điều kiện nào đến trước thắng.
