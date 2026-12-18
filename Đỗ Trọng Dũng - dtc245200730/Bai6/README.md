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
