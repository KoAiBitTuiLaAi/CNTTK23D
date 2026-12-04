# Bài 4 – Các kiểu API phía máy khách: REST và GraphQL

Sinh viên: **Đỗ Trọng Dũng – dtc245200730**

Thư mục `Bai4` gồm hai solution, không dùng gói NuGet GraphQL nào (tự viết 5 bước của máy chủ GraphQL để thấy cơ chế):

| Solution | Project | Cổng | Vai trò |
|---|---|---|---|
| `BookGraphql` | `BookGraphql.Api`, `BookGraphql.Client` | 5200 | Ví dụ cơ bản: `POST /graphql`, truy vấn `books { ... }` chọn trường |

```text
Bai4/
├── README.md                     (nhật ký – file này)
├── anh/                          (ảnh chụp kết quả từng bước)
└── BookGraphql/
    ├── BookGraphql.slnx
    └── src/BookGraphql.Api, src/BookGraphql.Client
```

---

## Phần 1 – BookGraphql

### Bước 1: tạo solution hai project, không cần gói NuGet nào

![book-buoc1-build](anh/book-buoc1-build.png)

```powershell
mkdir BookGraphql; cd BookGraphql
dotnet new sln -n BookGraphql
dotnet new web -n BookGraphql.Api -o src/BookGraphql.Api
dotnet new console -n BookGraphql.Client -o src/BookGraphql.Client
dotnet sln add src/BookGraphql.Api/BookGraphql.Api.csproj
dotnet sln add src/BookGraphql.Client/BookGraphql.Client.csproj
dotnet new gitignore
dotnet build
```

```text
Build succeeded.
    0 Warning(s)
    0 Error(s)
```

Thấy: build 2 project không lỗi. Giải thích: `dotnet new web` là mẫu ASP.NET Core rỗng, có sẵn `WebApplication`, `MapGet`, `MapPost` nên không cần thêm gói GraphQL; `dotnet new console` là máy khách dòng lệnh dùng `HttpClient` có sẵn trong .NET. Hai project là hai tiến trình chạy ở hai terminal, nói chuyện qua HTTP (phân tán – Bài 1). `dotnet new gitignore` chặn `bin/`, `obj/`, `.vs/` trước commit đầu tiên. Cổng máy chủ đặt 5200 trong `Properties/launchSettings.json`.
