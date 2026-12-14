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
Console.WriteLine();

// 5. Server streaming: mot yeu cau, doc nhieu dong
await StreamAsync("Bang cuu chuong 7",
    client.MultiplicationTable(new TableRequest { Number = 7, DelayMs = 200 }), row => row.Line);
await StreamAsync("Bang 9, deadline 700 ms, moi dong 200 ms",
    client.MultiplicationTable(new TableRequest { Number = 9, DelayMs = 200 },
        deadline: DateTime.UtcNow.AddMilliseconds(700)), row => row.Line);
await StreamAsync("Bang 10 (ngoai 1..9)",
    client.MultiplicationTable(new TableRequest { Number = 10 }), row => row.Line);

// 6. Luyen tap A va B
await CallAsync("Sqrt(16)", () => client.SqrtAsync(new SqrtRequest { Value = 16 }));
await CallAsync("Sqrt(-4)", () => client.SqrtAsync(new SqrtRequest { Value = -4 }));
await StreamAsync("Countdown(5), deadline 2,5 giay",
    client.Countdown(new CountdownRequest { From = 5 }, deadline: DateTime.UtcNow.AddSeconds(2.5)),
    tick => tick.Value.ToString());

// 7. Luyen tap C (2): huy giua luong, token tu bat sau 100 ms
using var streamCts = new CancellationTokenSource();
streamCts.CancelAfter(100);
await StreamAsync("Countdown(5), huy sau 100 ms",
    client.Countdown(new CountdownRequest { From = 5 }, cancellationToken: streamCts.Token),
    tick => tick.Value.ToString());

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

// Loi co the den GIUA luong: cac dong da nhan truoc do van dung duoc
static async Task StreamAsync<T>(string label, AsyncServerStreamingCall<T> streamingCall, Func<T, string> format)
{
    Console.WriteLine(label);
    var count = 0;
    using (streamingCall)
    {
        try
        {
            await foreach (var item in streamingCall.ResponseStream.ReadAllAsync())
                Console.WriteLine($"   nhan dong {++count}: {format(item)}");
            Console.WriteLine($"   -> ket thuc luong, nhan {count} dong");
        }
        catch (RpcException ex)
        {
            Console.WriteLine($"   -> Loi RPC: {ex.StatusCode} sau {count} dong {ex.Status.Detail}");
        }
    }
}
