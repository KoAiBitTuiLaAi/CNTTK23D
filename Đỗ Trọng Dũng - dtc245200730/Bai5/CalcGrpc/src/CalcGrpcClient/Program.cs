using CalcGrpc;
using Grpc.Core;
using Grpc.Net.Client;

var serverUrl = args.Length > 0 ? args[0] : "http://localhost:5200";

// 1. Kenh toi may chu (ForAddress chua ket noi ngay, den loi goi dau tien moi ket noi)
using var channel = GrpcChannel.ForAddress(serverUrl);
// 2. Client SINH tu calculator.proto
var client = new Calculator.CalculatorClient(channel);
Console.WriteLine($"Da tao kenh toi CalcGrpcService tai {serverUrl}.");
Console.WriteLine();

// 3. Goi nhu goi ham: khong tu viet URL, khong tu Serialize JSON
await CallAsync("Add(10, 20)", () => client.AddAsync(new CalcRequest { A = 10, B = 20 }));
await CallAsync("Subtract(10, 3)", () => client.SubtractAsync(new CalcRequest { A = 10, B = 3 }));
await CallAsync("Multiply(7, 8)", () => client.MultiplyAsync(new CalcRequest { A = 7, B = 8 }));
await CallAsync("Divide(100, 4)", () => client.DivideAsync(new CalcRequest { A = 100, B = 4 }));
Console.WriteLine();

// 4a. Loi nghiep vu: may chu nem RpcException(InvalidArgument)
await CallAsync("Divide(10, 0)", () => client.DivideAsync(new CalcRequest { A = 10, B = 0 }));

// 4b. Deadline: han chot da qua thi khong can cho may chu
await CallAsync("Add voi deadline qua khu", () => client.AddAsync(
    new CalcRequest { A = 1, B = 2 }, deadline: DateTime.UtcNow.AddMilliseconds(-1)));

// 4c. Huy: ben goi khong can ket qua nua
using var cts = new CancellationTokenSource();
cts.Cancel();
await CallAsync("Add bi huy", () => client.AddAsync(
    new CalcRequest { A = 3, B = 4 }, cancellationToken: cts.Token));

// Moi loi goi qua mang deu co the hong, nen boc chung mot cho: in ket qua hoac ma loi gRPC
static async Task CallAsync(string label, Func<AsyncUnaryCall<CalcReply>> call)
{
    try
    {
        var reply = await call();
        Console.WriteLine($"{label} = {reply.Result}");
    }
    catch (RpcException ex)
    {
        Console.WriteLine($"{label} -> Loi RPC: {ex.StatusCode} - {ex.Status.Detail}");
    }
}
