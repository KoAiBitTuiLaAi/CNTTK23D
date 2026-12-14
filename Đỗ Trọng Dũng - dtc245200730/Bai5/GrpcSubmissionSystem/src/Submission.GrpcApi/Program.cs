using EduSubmit.Grpc;
using Grpc.Core;
using Grpc.Net.Client;

var builder = WebApplication.CreateBuilder(args);

// Dia chi dich vu cham doc tu cau hinh, khong ghi cung trong code
var gradingUrl = builder.Configuration["GradingUrl"] ?? "http://localhost:5101";

// Mot kenh dung chung cho ca ung dung: kenh giu ket noi HTTP/2, tao lai moi yeu cau la lang phi
builder.Services.AddSingleton(_ => GrpcChannel.ForAddress(gradingUrl));
builder.Services.AddSingleton(provider =>
    new GradingService.GradingServiceClient(provider.GetRequiredService<GrpcChannel>()));

var app = builder.Build();

var lastSubmissionId = 1000;    // ma bai nop tang dan 1001, 1002, ...

app.MapGet("/", () =>
    $"Submission.GrpcApi dang chay. POST /api/submissions -> gRPC {gradingUrl}");

// REST o ngoai, gRPC o trong: JSON -> record C# -> Protobuf -> gRPC -> JSON
app.MapPost("/api/submissions", async (
    SubmitAssignmentRequest request,
    GradingService.GradingServiceClient gradingClient,
    CancellationToken cancellationToken) =>
{
    // Kiem tra o cua truoc: thieu truong thi tra 400, khong goi gRPC.
    // Chuoi Protobuf khong nhan null, gan null se nem ArgumentNullException -> 500.
    var errors = new Dictionary<string, string[]>();
    if (request.AssignmentId <= 0) errors["assignmentId"] = ["assignmentId phai lon hon 0."];
    if (string.IsNullOrWhiteSpace(request.StudentId)) errors["studentId"] = ["Thieu studentId."];
    if (request.AnswerText is null) errors["answerText"] = ["Thieu answerText."];
    if (errors.Count > 0)
        return Results.ValidationProblem(errors, title: "Bai nop khong hop le");

    var submission = new StoredSubmission(Interlocked.Increment(ref lastSubmissionId),
        request.AssignmentId, request.StudentId!, request.AnswerText!);

    try
    {
        var reply = await gradingClient.GradeSubmissionAsync(
            new GradeSubmissionRequest
            {
                SubmissionId = submission.SubmissionId,
                AssignmentId = submission.AssignmentId,
                StudentId = submission.StudentId,
                AnswerText = submission.AnswerText
            },
            deadline: DateTime.UtcNow.AddSeconds(3),    // loi goi noi bo khong duoc cho vo han
            cancellationToken: cancellationToken);      // may khach REST bo di thi huy luon loi goi gRPC

        return Results.Ok(new SubmissionResult(
            submission.SubmissionId, reply.Score, reply.Feedback, reply.Grader));
    }
    catch (RpcException ex)
    {
        return Results.Problem(
            title: "Dich vu cham bai khong phan hoi",
            detail: $"gRPC {ex.StatusCode}: {ex.Status.Detail}",
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});

app.Run();

// JSON vao tu may khach: truong nao cung co the thieu nen kieu chuoi la string?
record SubmitAssignmentRequest(int AssignmentId, string? StudentId, string? AnswerText);

// Bai nop ben trong API
record StoredSubmission(int SubmissionId, int AssignmentId, string StudentId, string AnswerText);

// JSON tra ve may khach
record SubmissionResult(int SubmissionId, int Score, string Feedback, string Grader);
