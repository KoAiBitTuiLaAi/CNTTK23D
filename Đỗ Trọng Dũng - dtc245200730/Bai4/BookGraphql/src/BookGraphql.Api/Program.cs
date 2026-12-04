using System.Text.RegularExpressions;

// Luoc do (SDL) - hop dong giua may khach va may chu:
//
// type Book {
//   id: ID!
//   title: String!
//   author: String!
//   year: Int
//   genre: String
// }
//
// type Query {
//   books: [Book!]!
// }

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// Du lieu mau trong bo nho (thay cho CSDL); books: [Book!]! <-> List<Book>
var books = new List<Book>
{
    new(1, "C# in Depth", "Jon Skeet", 2019, "Programming"),
    new(2, "Designing Data-Intensive Applications", "Martin Kleppmann", 2017, "Architecture"),
    new(3, "Clean Code", "Robert C. Martin", 2008, "Programming"),
    new(4, "RESTful Web APIs", "Leonard Richardson", 2013, "Web"),
    new(5, "Learning GraphQL", "Eve Porcello", 2018, "Web")
};

app.Logger.LogInformation("Da nap {Count} cuon sach vao bo nho.", books.Count);

app.MapGet("/", () => Results.Ok(new
{
    service = "BookGraphqlApi",
    graphqlEndpoint = "/graphql"
}));

// Mot diem cuoi duy nhat cho moi truy van (khong co /api/books, /api/books/{id}...)
// Tam thoi tra ve danh sach truong doc duoc de kiem tra ParseBookFields; buoc 5 thay bang ExecuteQuery.
app.MapPost("/graphql", (GraphqlRequest request) =>
    Results.Ok(new { fields = ParseBookFields(request.Query ?? "") }));

app.Run();

// Doc danh sach truong trong "books { ... }".
// Ban hoc tap: khong hieu truy van long, argument, alias (he thong that dung parser cua thu vien).
static List<string> ParseBookFields(string query)
{
    // Gop moi khoang trang (xuong dong, tab, nhieu dau cach) thanh 1 dau cach
    var normalized = Regex.Replace(query, @"\s+", " ");

    // books \s* \{ \s* (?<fields> chu cai va khoang trang, it nhat 1) \s* \}
    var match = Regex.Match(normalized,
        @"books\s*\{\s*(?<fields>[A-Za-z\s]+?)\s*\}",
        RegexOptions.IgnoreCase);

    if (!match.Success)
        return [];

    return match.Groups["fields"].Value
        .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Distinct(StringComparer.Ordinal)
        .ToList();
}

// Hop dong than yeu cau: { "query": "..." } (khoa "query" khop thuoc tinh Query, khong phan biet hoa thuong)
record GraphqlRequest(string Query);

// Kieu du lieu C# - cai dat cua type Book trong SDL
// id: ID! -> int Id, title: String! -> string Title, author: String! -> string Author,
// year: Int -> int Year, genre: String -> string Genre
record Book(int Id, string Title, string Author, int Year, string Genre);
