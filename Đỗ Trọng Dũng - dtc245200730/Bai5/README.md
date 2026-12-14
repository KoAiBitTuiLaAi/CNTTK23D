# Bài 5 – Giao tiếp giữa các dịch vụ với gRPC

Sinh viên: **Đỗ Trọng Dũng – dtc245200730**

Thư mục `Bai5` gồm hai solution:

| Solution | Project | Cổng | Vai trò |
|---|---|---|---|
| `CalcGrpc` | `CalcGrpcService`, `CalcGrpcClient` | 5200 (gRPC) | Ví dụ cơ bản: viết `.proto`, sinh mã, gọi unary và server streaming, xử lý lỗi |
| `GrpcSubmissionSystem` | `Grading.GrpcService`, `Submission.GrpcApi`, `Submission.GrpcClient` | 5101 (gRPC), 5000 (REST) | EduSubmit: REST nhận bài ở cửa trước, gọi dịch vụ chấm bằng gRPC ở phía sau |

```text
Bai5/
├── README.md                        (nhật ký – file này)
├── docs/bai5.md                     (tóm tắt tiến trình theo commit)
├── anh/                             (ảnh chụp kết quả từng bước)
├── CalcGrpc/
│   └── src/
│       ├── CalcGrpcService/         Protos/calculator.proto, Services/CalculatorService.cs, Program.cs
│       └── CalcGrpcClient/          Program.cs
└── GrpcSubmissionSystem/
    ├── requests.http                (10 ca REST ở cổng 5000)
    ├── kiem-tra-requests.ps1        (chạy lại các ca đó bằng curl, in mã thật)
    └── src/
        ├── Grading.GrpcService/     Protos/grading.proto, Services/GradingService.cs, Services/GradeStore.cs
        ├── Submission.GrpcApi/      Program.cs (REST vào, gRPC ra)
        └── Submission.GrpcClient/   Program.cs (gọi gRPC trực tiếp, đo byte, BT1)
```

### Cách chạy

```powershell
# CalcGrpc: 2 cửa sổ, đứng trong Bai5/CalcGrpc
dotnet run --project src/CalcGrpcService --urls http://localhost:5200
dotnet run --project src/CalcGrpcClient -- http://localhost:5200

# EduSubmit: 3 cửa sổ, đứng trong Bai5/GrpcSubmissionSystem
dotnet run --project src/Grading.GrpcService --urls http://localhost:5101    # cửa sổ 1: dịch vụ chấm (gRPC)
dotnet run --project src/Submission.GrpcApi --urls http://localhost:5000     # cửa sổ 2: API nộp bài (REST)
dotnet run --project src/Submission.GrpcClient -- http://localhost:5101       # cửa sổ 3: gọi gRPC trực tiếp, đo byte, BT1
.\kiem-tra-requests.ps1                                                      # 9 ca REST; tắt cửa sổ 1 rồi thêm -TatCham cho ca 503
# hoặc gửi tay một bài nộp:
Invoke-RestMethod -Method Post -Uri http://localhost:5000/api/submissions -ContentType "application/json" -Body '{"assignmentId":1,"studentId":"SV001","answerText":"gRPC dung hop dong .proto de tao client stub va server stub."}'
```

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

### Bước 8: server streaming, luyện tập A/B và phá thử

![calc-buoc8-streaming](anh/calc-buoc8-streaming.png)

```csharp
// Máy chủ: ghi từng dòng vào responseStream
await responseStream.WriteAsync(new TableRow { Step = i, Line = $"{request.Number} x {i} = {request.Number * i}" });
await Task.Delay(Math.Max(0, request.DelayMs), context.CancellationToken);

// Máy khách: đọc đến khi máy chủ kết thúc luồng
await foreach (var row in call.ResponseStream.ReadAllAsync()) Console.WriteLine(row.Line);
```

| Lời gọi | Kết quả thật |
|---|---|
| Bảng 7, mỗi dòng cách 200 ms | Nhận đủ 10 dòng, lần lượt |
| Bảng 9, deadline 700 ms | Nhận 4 dòng rồi `DeadlineExceeded` |
| Luyện tập A: `Sqrt(16)`, `Sqrt(-4)` | `4`; `InvalidArgument - So am khong co can bac hai.` |
| Luyện tập B: `Countdown(5)`, deadline 2,5 giây | Nhận 3 phần tử 5, 4, 3 rồi `DeadlineExceeded` |
| Luyện tập C (2): `Countdown(5)`, hủy sau 100 ms | Nhận 1 phần tử rồi `Cancelled` |

![calc-buoc8-luyentap](anh/calc-buoc8-luyentap.png)

Thấy: cửa sổ máy chủ in `[Server] da gui dong 4 cua bang 9` rồi dừng hẳn, kèm log `Service method 'MultiplicationTable' canceled`. Giải thích: dòng 1 gửi ở 0 ms, dòng 4 ở khoảng 600 ms, dòng 5 phải đợi đến 800 ms nên bị deadline 700 ms cắt. Deadline đi kèm lời gọi sang máy chủ, hết hạn thì `context.CancellationToken` báo hủy và `Task.Delay` dừng, nên máy chủ không làm việc thừa. Lỗi đến **giữa** luồng nhưng 4 dòng đã nhận vẫn dùng được, vì vậy `try/catch` phải bọc cả vòng `await foreach`.

#### Bảng phá thử CalcGrpc

| Thao tác | Dự đoán | Kết quả thật | Giải thích |
|---|---|---|---|
| Gọi `http://localhost:5200/` bằng HTTP/1.1 như trình duyệt | Không hiện "dang chay" | 400 `An HTTP/1.x request was sent to an HTTP/2 only endpoint.` | Kestrel bị ép chỉ nói HTTP/2 |
| Xóa khối `Kestrel` trong `appsettings.json` | Máy khách lỗi kết nối | `Internal` … `HTTP_1_1_REQUIRED` | Không có TLS nên Kestrel mặc định dùng HTTP/1.1, máy khách gRPC lại nói HTTP/2 |
| Tắt máy chủ rồi chạy máy khách | Mọi lời gọi báo `Unavailable` | `Unavailable - Error connecting to subchannel.`; riêng ca deadline quá khứ và ca hủy vẫn báo `DeadlineExceeded`, `Cancelled` | Hai ca đó máy khách tự dừng trước khi kết nối nên không biết máy chủ tắt |
| `.proto` máy khách đổi **số**: `a = 2; b = 1` | `Subtract` và `Divide` sai | `Subtract(10, 3) = -7`, `Divide(100, 4) = 0.04`, và `Divide(10, 0) = 0` **không báo lỗi** | Trên dây chỉ có số thứ tự nên máy chủ hiểu ngược `a`, `b`. Không có lỗi nào báo ra, kể cả phép chia cho 0 cũng thành `0 / 10` |
| `.proto` máy khách đổi **tên**: `so_thu_nhat = 1; so_thu_hai = 2` | Vẫn đúng | `Subtract(10, 3) = 7`, `Divide(100, 4) = 25` | Tên trường không đi trên dây |
| `MultiplicationTable` với `Number = 10` | `InvalidArgument` | `InvalidArgument`, 0 dòng, `So phai tu 1 den 9.` | Máy chủ kiểm tra dữ liệu trước khi ghi dòng đầu tiên |
| Đổi `rpc Add` thành `rpc Cong` | Lỗi build | `CS0115: no suitable method found to override` | Lệch hợp đồng lộ ra lúc biên dịch |
| `Countdown(5)`, máy khách hủy sau 100 ms | Nhận 1 phần tử rồi `Cancelled` | `Cancelled` sau 1 phần tử, `Call canceled by the client.` | Phần tử đầu gửi ngay ở 0 ms, phần tử thứ hai phải đợi 1 giây nên token hủy trước |
| Máy chủ chưa `override` `Sqrt` | `Unimplemented` | `Unimplemented`, phần mô tả rỗng | Lớp cơ sở sinh sẵn một bản ném `Unimplemented` |
| Máy chủ ném `Exception` thường thay cho `RpcException` | Máy khách vẫn thấy thông điệp | `Unknown - Exception was thrown by handler.` | gRPC giấu chi tiết lỗi lạ để không lộ thông tin nội bộ. Lỗi nghiệp vụ phải ném `RpcException` |

Bài học lớn nhất là dòng đổi số thứ tự: sai mà im lặng. Hợp đồng đã phát hành thì không đổi số, không đổi kiểu; cần thêm thì thêm trường mới với số mới.

---

## Phần 2 – EduSubmit gRPC (`GrpcSubmissionSystem`)

```text
Máy khách ngoài ──REST/JSON──► Submission.GrpcApi (5000) ──gRPC/Protobuf──► Grading.GrpcService (5101)
                                     │  GradingServiceClient (sinh)              │  GradingServiceBase (sinh)
                                     └────────────── grading.proto ──────────────┘
```

### Thiết kế: trả lời 5 câu hỏi trước khi gõ code

| # | Câu hỏi | Trả lời cho EduSubmit |
|---|---|---|
| ① | Ranh giới | Người dùng chỉ thấy REST ở cổng 5000. Bên trong, `Submission.GrpcApi` gọi `Grading.GrpcService`. Sinh viên nộp xong cần thấy điểm ngay nên phải **chờ** kết quả: gọi RPC đồng bộ. |
| ② | Thủ tục | `GradeSubmission` là unary vì một bài nộp cho ra một kết quả. `GetSubmissionHistory` (BT1) cũng unary vì lịch sử đã có sẵn, trả một lần cả danh sách. |
| ③ | Thông điệp | Vào: `submission_id = 1`, `assignment_id = 2`, `student_id = 3`, `answer_text = 4`. Ra: `submission_id = 1`, `score = 2`, `feedback = 3`, `grader = 4`. |
| ④ | Lỗi và thời gian | Deadline 3 giây. Dịch vụ chấm tắt hoặc quá hạn thì API trả **503** kèm lý do, không để lộ 500. Dữ liệu thiếu thì API trả 400 và không gọi gRPC. Máy khách REST bỏ đi thì hủy luôn lời gọi gRPC. |
| ⑤ | Kết nối | Địa chỉ `http://localhost:5101` đọc từ `GradingUrl` trong `appsettings.json`. `Grading.GrpcService` giữ tệp `.proto` và khai báo `Server`; API và console trỏ vào cùng tệp đó, khai báo `Client`. |

### Bước 1: solution ba project, API là web nhưng cài gói máy khách gRPC

![edu-buoc1-build](anh/edu-buoc1-build.png)

```powershell
dotnet new sln -n GrpcSubmissionSystem
dotnet new web -n Grading.GrpcService -o src/Grading.GrpcService
dotnet new web -n Submission.GrpcApi -o src/Submission.GrpcApi
dotnet new console -n Submission.GrpcClient -o src/Submission.GrpcClient
dotnet add src/Grading.GrpcService package Grpc.AspNetCore --version 2.85.0
# Submission.GrpcApi và Submission.GrpcClient cùng cài 3 gói:
dotnet add src/Submission.GrpcApi package Google.Protobuf --version 3.36.2
dotnet add src/Submission.GrpcApi package Grpc.Net.Client --version 2.85.0
dotnet add src/Submission.GrpcApi package Grpc.Tools --version 2.86.0
```

Thấy: 3 project, build 0 lỗi. Giải thích: điểm mới so với CalcGrpc là `Submission.GrpcApi` đóng **hai vai**: máy chủ REST với bên ngoài và máy khách gRPC với bên trong, nên là project `web` nhưng cài bộ gói của máy khách.

### Bước 2: hợp đồng `grading.proto`, một tệp cho ba project

```proto
option csharp_namespace = "EduSubmit.Grpc";
package edusubmit.grading;

service GradingService {
  rpc GradeSubmission (GradeSubmissionRequest) returns (GradeSubmissionReply);
}
message GradeSubmissionRequest { int32 submission_id = 1; int32 assignment_id = 2; string student_id = 3; string answer_text = 4; }
message GradeSubmissionReply   { int32 submission_id = 1; int32 score = 2; string feedback = 3; string grader = 4; }
```

#### Vì sao bên này `Server`, bên kia `Client`?

| Project | Khai báo | Nhận được | Dùng để |
|---|---|---|---|
| `Grading.GrpcService` | `GrpcServices="Server"` | `GradingServiceBase` | Kế thừa, viết phần chấm điểm |
| `Submission.GrpcApi` | `GrpcServices="Client"` | `GradingServiceClient` | Gọi dịch vụ chấm |
| `Submission.GrpcClient` | `GrpcServices="Client"` | `GradingServiceClient` | Gọi thẳng để đo byte |

Vai trò này tính theo **lời gọi gRPC**, không theo việc project có phải web hay không. `Submission.GrpcApi` là máy chủ đối với người dùng nhưng là máy khách đối với dịch vụ chấm, nên khai báo `Client`. Cả ba đều có lớp thông điệp (`GradeSubmissionRequest`, …), chỉ khác phần stub. Sửa `.proto` một chỗ thì cả ba build lại theo.

### Bước 3: dịch vụ chấm bài kế thừa `GradingServiceBase`

![edu-buoc3-dichvucham](anh/edu-buoc3-dichvucham.png)

```csharp
public sealed class GradingService : EduSubmit.Grpc.GradingService.GradingServiceBase
{
    public override Task<GradeSubmissionReply> GradeSubmission(GradeSubmissionRequest request, ServerCallContext context)
    {
        var normalizedAnswer = request.AnswerText.Trim();
        var score = normalizedAnswer.Length switch { >= 80 => 10, >= 40 => 8, >= 12 => 6, _ => 3 };
        ...
```

| Độ dài câu trả lời sau `Trim()` | Điểm |
|---|---|
| từ 80 ký tự | 10 |
| từ 40 | 8 |
| từ 12 | 6 |
| còn lại | 3 |

Thấy: dịch vụ nghe ở `http://localhost:5101`; gọi kiểu trình duyệt thì nhận 400 vì cổng này chỉ nói HTTP/2. Giải thích: lớp của em trùng tên với lớp sinh từ `.proto` nên phải ghi đủ namespace `EduSubmit.Grpc.GradingService.GradingServiceBase`. `Trim()` trước khi đếm để khoảng trắng ở hai đầu không được tính điểm. `appsettings.json` có khối `Kestrel` → `Http2` như CalcGrpc.

### Bước 4: `Submission.GrpcApi` tạo kênh và đăng ký client gRPC vào DI

![edu-buoc4-api](anh/edu-buoc4-api.png)

```csharp
var gradingUrl = builder.Configuration["GradingUrl"] ?? "http://localhost:5101";
builder.Services.AddSingleton(_ => GrpcChannel.ForAddress(gradingUrl));
builder.Services.AddSingleton(provider =>
    new GradingService.GradingServiceClient(provider.GetRequiredService<GrpcChannel>()));
```

Thấy: `GET http://localhost:5000/` trả 200 dù dịch vụ chấm **chưa chạy**. Giải thích: kênh là `Singleton` vì nó giữ kết nối HTTP/2 dùng chung cho mọi yêu cầu, tạo lại mỗi lần thì phải bắt tay lại từ đầu. Kênh chỉ kết nối khi có lời gọi gRPC đầu tiên nên API khởi động không phụ thuộc dịch vụ chấm. `appsettings.json` của API **không** có khối `Kestrel` → `Http2`, vì cổng 5000 phải phục vụ HTTP/1.1 cho trình duyệt và REST Client.

### Bước 5: `POST /api/submissions` đổi JSON thành Protobuf, gọi gRPC, đổi kết quả về JSON

```csharp
app.MapPost("/api/submissions", async (SubmitAssignmentRequest request,
    GradingService.GradingServiceClient gradingClient, CancellationToken cancellationToken) =>
{
    try
    {
        var reply = await gradingClient.GradeSubmissionAsync(new GradeSubmissionRequest { ... },
            deadline: DateTime.UtcNow.AddSeconds(3), cancellationToken: cancellationToken);
        return Results.Ok(new SubmissionResult(submission.SubmissionId, reply.Score, reply.Feedback, reply.Grader));
    }
    catch (RpcException ex)
    {
        return Results.Problem(title: "Dich vu cham bai khong phan hoi",
            detail: $"gRPC {ex.StatusCode}: {ex.Status.Detail}", statusCode: 503);
    }
});
```

| Chặng | Định dạng | Ai làm |
|---|---|---|
| 1. Máy khách → API | JSON, HTTP/1.1 | ASP.NET Core đọc thành `SubmitAssignmentRequest` |
| 2. Trong API | record C# → `GradeSubmissionRequest` | Tự viết |
| 3. API → dịch vụ chấm | Protobuf, HTTP/2 | Client stub và server stub (sinh từ `.proto`) |
| 4. API → máy khách | `GradeSubmissionReply` → `SubmissionResult` → JSON | Tự viết, `Results.Ok` ghi JSON |

Giải thích: API tách hai kiểu dữ liệu, record C# cho bên ngoài và thông điệp Protobuf cho bên trong, nên đổi hợp đồng nội bộ không làm vỡ máy khách REST. `cancellationToken` là `HttpContext.RequestAborted`: người dùng đóng trang thì lời gọi gRPC bị hủy theo. `RpcException` đổi thành 503 vì lỗi nằm ở dịch vụ phía sau, không phải do người gửi (400) hay do mã của API (500). Mã bài nộp tạm cố định 1001 như giáo trình, bước 8 sẽ cho tăng dần.

### Bước 6: chạy thật ba cửa sổ, quan sát lời gọi nội bộ

![edu-buoc6-bacuaso](anh/edu-buoc6-bacuaso.png)

| Câu trả lời gửi lên | Điểm | Cửa sổ 1 in ra |
|---|---|---|
| 60 ký tự (câu mẫu) | 8 | `[Grading] cham bai 1001 cua SV001: 8 diem` |
| `"ok"` | 3 | `[Grading] cham bai 1001 cua SV001: 3 diem` |
| 80 chữ `a` | 10 | `[Grading] cham bai 1001 cua SV002: 10 diem` |

Thấy: cửa sổ 3 chỉ gửi và nhận JSON, không biết gì về gRPC. Hai bằng chứng cho thấy lời gọi nội bộ đã diễn ra: trường `grader` là `Grading.GrpcService`, và cửa sổ 1 in dòng `[Grading]`. Cửa sổ 2 không in gì vì API chỉ chuyển tiếp.

#### API bên ngoài và API bên trong

| | `Submission.GrpcApi` (bên ngoài) | `Grading.GrpcService` (bên trong) |
|---|---|---|
| Ai gọi | Trình duyệt, điện thoại, REST Client | Chỉ các dịch vụ trong hệ thống |
| Giao thức, định dạng | HTTP/1.1, JSON người đọc được | HTTP/2, Protobuf nhị phân |
| Hợp đồng | URI và mã HTTP | `grading.proto`, kiểm tra lúc biên dịch |
| Ưu tiên | Dễ gọi, dễ thử, tương thích | Gọn, kiểu chặt, có deadline và streaming |
| Nếu hỏng | Trả 503 rõ lý do | Không lộ lỗi ra ngoài |

Trình duyệt không gọi thẳng dịch vụ chấm vì nó không nói được gRPC qua HTTP/2 kiểu này (nhận 400), và cũng không nên: nếu lộ cổng 5101 thì ai cũng tự chấm điểm được mà không qua bước kiểm tra của API.

### Bước 7: gọi gRPC trực tiếp và đo JSON so với Protobuf

![edu-buoc7-dobyte](anh/edu-buoc7-dobyte.png)

```csharp
int requestJson  = Encoding.UTF8.GetByteCount(json);
int requestProto = request.CalculateSize() + 5;      // 5 byte khung gRPC: 1 cờ nén + 4 độ dài
```

| Nội dung gói tin | JSON | Protobuf (cả 5 byte khung) | Protobuf so với JSON |
|---|---|---|---|
| Yêu cầu | 134 byte | 79 byte | 59% |
| Phản hồi | 127 byte | 84 byte | 66% |
| Tổng | 261 byte | 163 byte | 62% |

Đọc thử chuỗi hex `08E907 1001 1A055356303031 223C67…`:

| Byte | Nghĩa |
|---|---|
| `08 E9 07` | trường 1 (`submission_id`) = 1001 |
| `10 01` | trường 2 (`assignment_id`) = 1 |
| `1A 05 53 56 30 30 31` | trường 3 (`student_id`), dài 5: `SV001` |
| `22 3C 67 …` | trường 4 (`answer_text`), dài 60 (`3C`) |

Giải thích: JSON gửi lại cả tên `"submissionId"`, `"assignmentId"`, `"studentId"`, `"answerText"` cùng dấu ngoặc trong mỗi gói, Protobuf chỉ gửi số thứ tự trường (1 byte) và giá trị. Phần câu trả lời 60 ký tự thì hai bên tốn như nhau, nên thông điệp càng nhiều trường ngắn thì Protobuf càng lợi, càng nhiều chữ dài thì khoảng cách càng hẹp.

Đây chỉ là **kích thước nội dung**, chưa tính header HTTP, và gọn hơn không có nghĩa là luôn nhanh hơn. Theo số đo trong slide, 100 lần gọi trên cùng một máy thì tổng byte còn 81% nhưng thời gian gRPC không tốt hơn REST. Lợi thế tốc độ chỉ rõ khi đi qua mạng thật, gọi song song nhiều, hoặc dùng streaming. Em chưa tự đo phần 100 lần này.

### Bước 8: BT1 `GetSubmissionHistory`, sửa lỗi thiếu `answerText`, `requests.http` và phá thử

#### BT1 – `GetSubmissionHistory`

![edu-buoc8-bt1](anh/edu-buoc8-bt1.png)

```proto
rpc GetSubmissionHistory (HistoryRequest) returns (HistoryReply);

message HistoryRequest { string student_id = 1; }
message HistoryReply   { string student_id = 1; repeated GradeRecord records = 2; }
message GradeRecord    { int32 submission_id = 1; int32 assignment_id = 2; string student_id = 3;
                         int32 score = 4; string feedback = 5; string graded_at = 6; }
```

```csharp
if (string.IsNullOrWhiteSpace(request.StudentId))
    throw new RpcException(new Status(StatusCode.InvalidArgument, "Thieu student_id."));
var reply = new HistoryReply { StudentId = request.StudentId };
reply.Records.AddRange(store.History(request.StudentId));
```

Thấy: SV001 có 2 lần chấm; `student_id` rỗng thì nhận `InvalidArgument - Thieu student_id.`. Giải thích: hai lần chấm trong ảnh là một lần gọi gRPC trực tiếp (máy khách tự đặt mã 1001) và một lần đi qua REST (API cấp mã, bắt đầu từ 1001), nên trùng mã; các bài nộp qua API thì mã tăng dần 1001, 1002, 1003 (xem ảnh `requests.http` bên dưới). Đối tượng `GradingService` được tạo mới cho từng lời gọi nên không tự giữ lịch sử được, phải đưa dữ liệu ra `GradeStore` đăng ký `Singleton`. Nhiều lời gọi chạy cùng lúc nên dùng `ConcurrentQueue`. Dữ liệu nằm trong bộ nhớ, tắt dịch vụ là mất.

#### Sửa lỗi thật của code giáo trình: thiếu `answerText`

Gửi `{"assignmentId":1,"studentId":"SV001"}` vào code của bước 7:

```text
System.ArgumentNullException: Value cannot be null. (Parameter 'value')
   at Google.Protobuf.ProtoPreconditions.CheckNotNull[T](T value, String name)
   at EduSubmit.Grpc.GradeSubmissionRequest.set_AnswerText(String value)
=> HTTP 500
```

Chuỗi trong Protobuf không nhận `null` (không có giá trị thì phải là chuỗi rỗng), còn `System.Text.Json` lại gán `null` cho trường thiếu. Em chọn trả **400** thay vì `?? ""`, vì thiếu câu trả lời là lỗi của người gửi, nếu đổi ngầm thành chuỗi rỗng thì sinh viên nhận 3 điểm mà không biết mình gửi thiếu:

```csharp
if (request.AssignmentId <= 0) errors["assignmentId"] = ["assignmentId phai lon hon 0."];
if (string.IsNullOrWhiteSpace(request.StudentId)) errors["studentId"] = ["Thieu studentId."];
if (request.AnswerText is null) errors["answerText"] = ["Thieu answerText."];
if (errors.Count > 0) return Results.ValidationProblem(errors, title: "Bai nop khong hop le");
```

#### `requests.http` – 10 ca REST

![edu-buoc8-requests](anh/edu-buoc8-requests.png)

`kiem-tra-requests.ps1` gửi lại các ca đó bằng curl và so mã thật với mã mong đợi:

| # | Ca | Mong đợi | Thật |
|---|---|---|---|
| 1 | `GET /` | 200 | 200 `Submission.GrpcApi dang chay. POST /api/submissions -> gRPC http://localhost:5101` |
| 2 | Nộp bài đúng, 60 ký tự | 200 | 200, `score` 8, mã 1001 |
| 3 | Câu trả lời `"ok"` | 200 | 200, `score` 3, mã 1002 |
| 4 | Câu trả lời từ 80 ký tự | 200 | 200, `score` 10, mã 1003 |
| 5 | Thiếu `answerText` | 400 | 400 `Thieu answerText.` |
| 6 | Thiếu `studentId` | 400 | 400 `Thieu studentId.` |
| 7 | JSON hỏng | 400 | 400 |
| 8 | Thiếu `Content-Type` | 415 | 415 |
| 9 | `GET /api/submissions` | 405 | 405 |
| 10 | Tắt dịch vụ chấm rồi nộp bài | 503 | 503 `Dich vu cham bai khong phan hoi` |

Cửa sổ 1 chỉ in 3 dòng `[Grading]` cho ca 2, 3, 4: các ca sai bị chặn ngay ở API, không tốn lời gọi nội bộ. Stack trace ở cửa sổ 2 là của ca 7 và 8, do chạy ở môi trường Development.

#### Phá thử: tắt dịch vụ chấm

![edu-buoc8-tatcham](anh/edu-buoc8-tatcham.png)

#### Bảng phá thử EduSubmit gRPC

| Thao tác | Dự đoán | Kết quả thật | Giải thích |
|---|---|---|---|
| Tắt cửa sổ 1 rồi nộp bài | 503 `Unavailable` | 503, nhưng lần đầu là **`DeadlineExceeded`** sau 3,1 giây, lần hai mới là `Unavailable: Error connecting to subchannel.` sau 1,1 giây | Trên Windows, thử nối tới cổng `localhost` đang đóng mất vài giây mới bị từ chối, lâu hơn deadline 3 giây. Lần sau kênh đã biết kết nối hỏng nên báo nhanh hơn. Cả hai đều là `RpcException` nên đều thành 503 |
| Bật lại dịch vụ chấm, nộp ngay | 200 | **503** ở lần đầu, khoảng 3 giây sau thì 200 | Sau khi nối hỏng, kênh chờ một lúc rồi mới thử lại. Không cần khởi động lại API |
| Đổi `GradingUrl` thành cổng 5999 | 503 | 503 `gRPC DeadlineExceeded` | Với API, sai địa chỉ và dịch vụ tắt trông giống nhau |
| JSON thiếu `answerText` (code giáo trình) | 400 | **500** `ArgumentNullException` | Chuỗi Protobuf không nhận `null`. Đã sửa thành 400 |
| JSON hỏng / thiếu `Content-Type` / `GET /api/submissions` | 400 / 415 / 405 | 400 / 415 / 405 | Phần REST giống Bài 2, bị chặn trước khi tới gRPC |
| Gọi `http://localhost:5101/` bằng HTTP/1.1 như trình duyệt | 400 | 400 `An HTTP/1.x request was sent to an HTTP/2 only endpoint.` | Dịch vụ nội bộ không phục vụ trình duyệt |
| Xóa khối `Kestrel` của `Grading.GrpcService` | 503 | 503 `gRPC Internal … HTTP_1_1_REQUIRED` | Thiếu `Http2`. Dịch vụ vẫn chạy, chỉ là hai bên nói khác giao thức |
| Đổi thành `GrpcServices="Server"` trong API | Lỗi build | `CS0426: The type name 'GradingServiceClient' does not exist in the type 'GradingService'` | `Server` chỉ sinh lớp cơ sở để kế thừa, không sinh lớp để gọi |

#### Trả lời ba câu hỏi đầu giờ

1. **Gọi hàm ở máy khác vẫn chỉ một dòng?** Được: `await client.GradeSubmissionAsync(req, deadline: …)`. Nhưng phải bọc `try/catch (RpcException)` và đặt deadline, vì mạng và dịch vụ kia có thể hỏng còn hàm cục bộ thì không.
2. **Vì sao trình duyệt không gọi thẳng dịch vụ chấm?** Cổng 5101 chỉ nói HTTP/2 và Protobuf nên trình duyệt nhận 400. Quan trọng hơn, đó là API nội bộ: kiểm tra dữ liệu và chuyển lỗi thành mã HTTP dễ hiểu là việc của API ở cửa trước.
3. **JSON hay Protobuf nhỏ hơn?** Protobuf, 79 so với 134 byte cho một yêu cầu (nhỏ hơn 41%), vì không gửi tên trường.

#### Bài tập cuối chương

| Bài | Trạng thái |
|---|---|
| BT1 `GetSubmissionHistory` (bắt buộc) | Đã làm |
| BT2 `WatchSubmissions`, BT3 đo 100 lần, BT4 `notification.proto` | Chưa làm |
