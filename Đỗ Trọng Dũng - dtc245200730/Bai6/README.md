# Bài 6 – Xử lý bất đồng bộ với hàng đợi RabbitMQ và Worker Service

Sinh viên: **Đỗ Trọng Dũng – dtc245200730**

| Solution | Project | Vai trò |
|---|---|---|
| `TaskQueueDemo` | `Messaging.Contracts`, `MessageSender`, `TaskProcessor` | Ví dụ cơ bản: gửi việc vào hàng đợi `demo.task.queue`, Worker Service nhận, ack/nack |
| `AsyncQueueSubmissionSystem` | `EduSubmit.Contracts`, `Submission.Api` (cổng 5000), `Grading.Worker` | EduSubmit: API nhận bài trả 202 ngay, worker chấm ở nền qua hàng đợi `edusubmit.grading.jobs` |

RabbitMQ chạy trong **WSL Ubuntu** (máy em không có Docker Desktop): cổng AMQP 5672, trang quản trị http://localhost:15672 (guest / guest).

---

## Phần 1 – TaskQueueDemo

### Bước 1: bật RabbitMQ, mở trang quản trị

Slide dùng `docker run ... rabbitmq:3-management`. Máy em không có Docker nên cài RabbitMQ trong Ubuntu WSL có sẵn, cùng cổng và cùng trang quản trị:

```powershell
wsl -d Ubuntu -u root -- apt-get install -y rabbitmq-server
wsl -d Ubuntu -u root -- rabbitmq-plugins enable rabbitmq_management
wsl -d Ubuntu -u root -- systemctl start rabbitmq-server    # tắt: systemctl stop rabbitmq-server
```

![tq-buoc1-rabbitmq](anh/tq-buoc1-rabbitmq.png)

Thấy: dịch vụ `rabbitmq-server` đang `active`, plugin `rabbitmq_management` đã bật, Windows nghe ở cổng 5672 (AMQP) và 15672 (trang quản trị); đăng nhập `guest / guest` thấy tab Overview, chưa có hàng đợi nào. Giải thích: RabbitMQ là **broker** (bưu điện) đứng giữa bên gửi và bên nhận. WSL 2 tự chuyển cổng của Ubuntu ra `localhost` của Windows nên ứng dụng .NET chạy trên Windows nối `localhost:5672` như khi dùng Docker.

### Bước 2: solution ba project, bên nhận tạo bằng mẫu `worker`

![tq-buoc2-solution](anh/tq-buoc2-solution.png)

```powershell
dotnet new sln -n TaskQueueDemo --format slnx
dotnet new classlib -n Messaging.Contracts -o src/Messaging.Contracts
dotnet new console -n MessageSender -o src/MessageSender
dotnet new worker -n TaskProcessor -o src/TaskProcessor
dotnet sln add src/Messaging.Contracts src/MessageSender src/TaskProcessor
dotnet add src/MessageSender reference src/Messaging.Contracts
dotnet add src/TaskProcessor reference src/Messaging.Contracts
dotnet add src/MessageSender package RabbitMQ.Client --version 7.2.2
dotnet add src/TaskProcessor package RabbitMQ.Client --version 7.2.2
```

Thấy: 3 project, build 0 lỗi. Giải thích: `Messaging.Contracts` là thư viện hợp đồng dùng chung (giống tệp `.proto` ở Bài 5), `MessageSender` là bên gửi (console), `TaskProcessor` là bên nhận tạo bằng mẫu `worker` (Worker Service: chạy nền lâu dài, không có cổng HTTP). Cả hai bên cùng tham chiếu hợp đồng và cùng dùng gói `RabbitMQ.Client` 7.2.2.

### Bước 3: hợp đồng dùng chung – một hằng số tên hàng đợi, một record thông điệp

![tq-buoc3-hopdong](anh/tq-buoc3-hopdong.png)

```csharp
public static class QueueNames { public const string TaskQueue = "demo.task.queue"; }
public sealed record TaskMessage(string TaskId, string TaskName, int Priority, DateTimeOffset CreatedAt);
```

Giải thích: hai bên không gọi nhau trực tiếp, điểm hẹn duy nhất là **tên hàng đợi** và **hình dạng thông điệp**. Gõ sai tên hàng đợi không báo lỗi gì (khai báo một tên lạ là tạo hàng đợi mới), nên tên được đặt thành hằng số để trình biên dịch bắt lỗi gõ sai.

### Bước 4: `MessageSender` – connection, channel, khai báo hàng đợi, publish

![tq-buoc4-sender](anh/tq-buoc4-sender.png)

```text
[09:05:08.394] Da gui TASK-0005: Cham bai 5 (107 byte)
Xong. Da dua 5 cong viec vao 'demo.task.queue' tai localhost. Khong cho ai xu ly!

rabbitmqctl list_queues name messages_ready messages_unacknowledged durable
demo.task.queue  5  0  true
```

Thấy: gửi 5 việc khi **chưa có bên nhận**, mỗi thông điệp 107 byte, tab Queues hiện `demo.task.queue` Ready = 5, Unacked = 0. Giải thích: connection là một đường dây TCP tới broker (đắt, mở một lần), channel là cuộc hội thoại trên đường dây đó (rẻ). `QueueDeclareAsync` là idempotent nên bên gửi hay bên nhận chạy trước đều được. Gửi qua default exchange `""` với `routingKey` = tên hàng đợi là gửi thẳng vào một hàng đợi. `Persistent = true` ghi thông điệp xuống đĩa. Gửi xong là thoát, không chờ ai xử lý: đây là "put không chặn", việc nằm chờ trong hàng đợi.

### Bước 5: Worker Service – Host quản lý vòng đời, connection là singleton

Host khởi động `QueueWorker` qua `AddHostedService`, hủy `stoppingToken` khi dừng. Receiver dùng một connection do DI quản lý và một channel của riêng worker. Worker chạy nền, không mở cổng HTTP.

### Bước 6: nhận việc trong `BackgroundService`

`AsyncEventingBasicConsumer` đăng ký qua `BasicConsumeAsync`. RabbitMQ gọi `ReceivedAsync` khi có việc. Worker đọc JSON trực tiếp trong callback, xử lý xong mới xác nhận. `autoAck: false` giữ thông điệp ở Unacked cho đến lúc có xác nhận.


### Bước 7: ack, nack và prefetch

Worker đặt prefetch bằng 1. Khi đang làm một việc, worker phải xác nhận việc đó trước khi nhận thêm. Chạy hai worker với tên khác nhau để quan sát chúng chia việc.

- Thành công: `BasicAckAsync`, RabbitMQ bỏ thông điệp khỏi hàng đợi.
- Lỗi tạm: gửi `1 tam-thoi`. Lần nhận đầu worker gửi nack với `requeue: true`. Khi nhận lại có cờ `Redelivered`, worker xử lý và ack.
- JSON hỏng: gửi `hong`. Worker gửi nack với `requeue: false` để thông điệp hỏng không quay lại hàng đợi.

### Bước 8: cấu hình và vòng đời

Cấu hình mặc định trong `TaskProcessor/appsettings.json`. Có thể đặt `RabbitMQ__HostName` hoặc `RabbitMQ__VirtualHost` trong môi trường. Mỗi worker giữ một connection và một channel, có tự phục hồi sau khi đã kết nối thành công. Dừng bằng Ctrl+C để đóng channel và trả việc chưa xác nhận về hàng đợi.

Chạy từ thư mục `Bai6/TaskQueueDemo`:

```powershell
dotnet run --project src/MessageSender -- 5
dotnet run --project src/TaskProcessor                             # Cửa sổ W1
dotnet run --project src/TaskProcessor -- --Worker:Name=W2         # Cửa sổ W2
dotnet run --project src/MessageSender -- 1 tam-thoi
dotnet run --project src/MessageSender -- hong
dotnet run --project src/MessageSender -- 3 gap 3
```

Ở bài luyện tập, việc ưu tiên 3 dùng thời gian xử lý 1 giây. Khi dừng worker, log ghi số việc xong và số lần nack.
