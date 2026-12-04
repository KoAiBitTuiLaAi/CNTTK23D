using System.Text.Json.Serialization;

// Bo thuc thi GraphQL toi gian cho EduSubmit: tao mot lan, dung lai cho moi yeu cau; du lieu nam trong executor.
sealed class SimpleGraphqlExecutor
{
    private readonly IReadOnlyList<Assignment> _assignments;

    public SimpleGraphqlExecutor(IReadOnlyList<Assignment> assignments)
    {
        _assignments = assignments;
    }

    public GraphqlResponse Execute(string? query)
    {
        // Tam thoi: buoc 4 them 3 nac kiem tra, buoc 5 them ShapeAssignment
        return GraphqlResponse.FromError("Bo thuc thi GraphQL chua duoc cai dat.");
    }
}

// Than yeu cau: { "query": "..." }
record GraphqlRequest(string? Query);

// Phan hoi GraphQL: co data khi thanh cong hoac errors khi that bai
sealed record GraphqlResponse(Dictionary<string, object?>? Data, string[]? Errors)
{
    // Chi dung trong may chu de chon 200/400, khong dua vao JSON (khong thuoc chuan GraphQL)
    [JsonIgnore]
    public bool HasErrors => Errors is { Length: > 0 };

    public static GraphqlResponse FromData(Dictionary<string, object?> data) => new(data, null);

    public static GraphqlResponse FromError(string message) => new(null, [message]);
}
