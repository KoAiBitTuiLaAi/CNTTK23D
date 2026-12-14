using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using EduSubmit.Grpc;
using Google.Protobuf;
using Grpc.Core;
using Grpc.Net.Client;

var gradingUrl = args.Length > 0 ? args[0] : "http://localhost:5101";
var apiUrl = args.Length > 1 ? args[1] : "http://localhost:5000";

const string answer = "gRPC dung hop dong .proto de tao client stub va server stub.";

using var channel = GrpcChannel.ForAddress(gradingUrl);
var grading = new GradingService.GradingServiceClient(channel);

try
{
    // (1) Goi thang dich vu cham bang gRPC, khong qua API
    Console.WriteLine($"(1) gRPC truc tiep {gradingUrl}");
    var request = new GradeSubmissionRequest
    {
        SubmissionId = 1001, AssignmentId = 1, StudentId = "SV001", AnswerText = answer
    };
    var reply = await grading.GradeSubmissionAsync(request, deadline: DateTime.UtcNow.AddSeconds(3));
    Console.WriteLine($"    bai {reply.SubmissionId}: {reply.Score} diem - {reply.Feedback} ({reply.Grader})");
    Console.WriteLine();

    // (2) Cung bai nop do, di qua cua truoc REST
    await CallRestAsync();

    // (3) Cung du lieu, so kich thuoc noi dung goi tin
    var json = JsonSerializer.Serialize(new
    {
        submissionId = request.SubmissionId, assignmentId = request.AssignmentId,
        studentId = request.StudentId, answerText = request.AnswerText
    });
    var jsonReply = JsonSerializer.Serialize(new
    {
        submissionId = reply.SubmissionId, score = reply.Score,
        feedback = reply.Feedback, grader = reply.Grader
    });
    const int grpcFrame = 5;    // moi thong diep gRPC co 5 byte khung: 1 co nen + 4 do dai
    int requestJson = Encoding.UTF8.GetByteCount(json), requestProto = request.CalculateSize() + grpcFrame;
    int replyJson = Encoding.UTF8.GetByteCount(jsonReply), replyProto = reply.CalculateSize() + grpcFrame;

    Console.WriteLine("(3) So kich thuoc noi dung goi tin (byte)");
    PrintSize("Yeu cau", requestJson, requestProto);
    PrintSize("Phan hoi", replyJson, replyProto);
    PrintSize("Tong", requestJson + replyJson, requestProto + replyProto);
    Console.WriteLine($"    JSON          : {json}");
    Console.WriteLine($"    Protobuf (hex): {Convert.ToHexString(request.ToByteArray())}");
    Console.WriteLine();

    // (4) BT1: lich su cham cua SV001
    Console.WriteLine("(4) BT1 - GetSubmissionHistory");
    var history = await grading.GetSubmissionHistoryAsync(
        new HistoryRequest { StudentId = "SV001" }, deadline: DateTime.UtcNow.AddSeconds(3));
    Console.WriteLine($"    {history.StudentId}: {history.Records.Count} lan cham");
    foreach (var record in history.Records)
        Console.WriteLine($"    - bai {record.SubmissionId} (bai tap {record.AssignmentId}): {record.Score} diem luc {record.GradedAt}");
    await PrintHistoryErrorAsync();
}
catch (RpcException ex)
{
    Console.WriteLine($"    Loi RPC: {ex.StatusCode} - {ex.Status.Detail}");
    return 1;
}
return 0;

static void PrintSize(string label, int json, int proto) =>
    Console.WriteLine($"    {label,-8} : JSON {json,3} | Protobuf {proto,3}  ({100.0 * proto / json:0}%)");

// student_id rong: dich vu cham phai bao InvalidArgument
async Task PrintHistoryErrorAsync()
{
    try
    {
        await grading.GetSubmissionHistoryAsync(new HistoryRequest(), deadline: DateTime.UtcNow.AddSeconds(3));
    }
    catch (RpcException ex) when (ex.StatusCode == StatusCode.InvalidArgument)
    {
        Console.WriteLine($"    student_id rong -> Loi RPC: {ex.StatusCode} - {ex.Status.Detail}");
    }
}

// API co the chua chay: bao ro roi lam tiep phan con lai
async Task CallRestAsync()
{
    Console.WriteLine($"(2) REST qua {apiUrl}/api/submissions");
    using var http = new HttpClient { BaseAddress = new Uri(apiUrl) };
    try
    {
        var response = await http.PostAsJsonAsync("/api/submissions",
            new { assignmentId = 1, studentId = "SV001", answerText = answer });
        Console.WriteLine($"    {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
    }
    catch (HttpRequestException ex)
    {
        Console.WriteLine($"    Khong goi duoc API: {ex.Message}");
    }
    Console.WriteLine();
}
