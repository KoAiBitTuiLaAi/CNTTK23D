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

app.MapGet("/", () =>
    $"Submission.GrpcApi dang chay. POST /api/submissions -> gRPC {gradingUrl}");

// REST o ngoai, gRPC o trong: JSON -> record C# -> Protobuf -> gRPC -> JSON
app.MapPost("/api/submissions", async (
    SubmitAssignmentRequest request,
    GradingService.GradingServiceClient gradingClient,
    CancellationToken cancellationToken) =>
{
    var submission = new StoredSubmission(1001, request.AssignmentId, request.StudentId, request.AnswerText);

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

// JSON vao tu may khach
record SubmitAssignmentRequest(int AssignmentId, string StudentId, string AnswerText);

// Bai nop ben trong API
record StoredSubmission(int SubmissionId, int AssignmentId, string StudentId, string AnswerText);

// JSON tra ve may khach
record SubmissionResult(int SubmissionId, int Score, string Feedback, string Grader);
