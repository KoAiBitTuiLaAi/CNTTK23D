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

### Bước 2: lược đồ SDL mô tả hợp đồng, `record Book` là cài đặt, 5 cuốn sách trong bộ nhớ

![book-buoc2-dulieu](anh/book-buoc2-dulieu.png)

Lược đồ (SDL) – hợp đồng, ghi ở đầu `Program.cs`:

```graphql
type Book {
  id: ID!
  title: String!
  author: String!
  year: Int
  genre: String
}

type Query {
  books: [Book!]!
}
```

Cài đặt C#:

```csharp
var books = new List<Book>
{
    new(1, "C# in Depth", "Jon Skeet", 2019, "Programming"),
    new(2, "Designing Data-Intensive Applications", "Martin Kleppmann", 2017, "Architecture"),
    new(3, "Clean Code", "Robert C. Martin", 2008, "Programming"),
    new(4, "RESTful Web APIs", "Leonard Richardson", 2013, "Web"),
    new(5, "Learning GraphQL", "Eve Porcello", 2018, "Web")
};

record Book(int Id, string Title, string Author, int Year, string Genre);
```

| SDL | C# |
|---|---|
| `id: ID!` | `int Id` |
| `title: String!` | `string Title` |
| `author: String!` | `string Author` |
| `year: Int` | `int Year` |
| `genre: String` | `string Genre` |
| `books: [Book!]!` | `List<Book> books` |

```text
info: BookGraphql.Api[0]
      Da nap 5 cuon sach vao bo nho.
info: Microsoft.Hosting.Lifetime[14]
      Now listening on: http://localhost:5200
```

Thấy: máy chủ chạy cổng 5200, log báo đã nạp 5 cuốn sách. Giải thích: SDL là hợp đồng độc lập ngôn ngữ (`!` = không rỗng, `[Book!]!` = danh sách không null, phần tử cũng không null, có thể rỗng); `record Book` là cài đặt phía máy chủ. Tên trường trong truy vấn viết camelCase (`title`), thuộc tính C# viết PascalCase (`Title`) – bước 6 sẽ nối hai bên bằng `switch`. `List<Book>` trong bộ nhớ thay cho CSDL. `type Query` là cửa vào duy nhất cho thao tác đọc: máy khách chỉ hỏi được `books`.
