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
// Tam thoi tra lai chinh yeu cau de kiem tra model binding; buoc 5 thay bang ExecuteQuery.
app.MapPost("/graphql", (GraphqlRequest request) => Results.Ok(request));

app.Run();

// Hop dong than yeu cau: { "query": "..." } (khoa "query" khop thuoc tinh Query, khong phan biet hoa thuong)
record GraphqlRequest(string Query);

// Kieu du lieu C# - cai dat cua type Book trong SDL
// id: ID! -> int Id, title: String! -> string Title, author: String! -> string Author,
// year: Int -> int Year, genre: String -> string Genre
record Book(int Id, string Title, string Author, int Year, string Genre);
