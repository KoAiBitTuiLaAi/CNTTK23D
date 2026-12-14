using CalcGrpc;
using Grpc.Core;

namespace CalcGrpcService.Services;

// Ke thua lop co so SINH tu calculator.proto, chi dien phan tinh toan
public class CalculatorService : Calculator.CalculatorBase
{
    public override Task<CalcReply> Add(CalcRequest request, ServerCallContext context)
        => Task.FromResult(new CalcReply { Result = request.A + request.B });

    public override Task<CalcReply> Subtract(CalcRequest request, ServerCallContext context)
        => Task.FromResult(new CalcReply { Result = request.A - request.B });

    public override Task<CalcReply> Multiply(CalcRequest request, ServerCallContext context)
        => Task.FromResult(new CalcReply { Result = request.A * request.B });

    public override Task<CalcReply> Divide(CalcRequest request, ServerCallContext context)
    {
        // double chia 0 trong C# ra Infinity chu khong nem loi, nen phai tu kiem tra
        if (request.B == 0)
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Khong the chia cho 0."));

        return Task.FromResult(new CalcReply { Result = request.A / request.B });
    }

    // Server streaming: khong tra ve doi tuong ma GHI tung dong vao responseStream
    public override async Task MultiplicationTable(TableRequest request,
        IServerStreamWriter<TableRow> responseStream, ServerCallContext context)
    {
        if (request.Number is < 1 or > 9)
            throw new RpcException(new Status(StatusCode.InvalidArgument, "So phai tu 1 den 9."));

        for (var i = 1; i <= 10; i++)
        {
            await responseStream.WriteAsync(new TableRow
            {
                Step = i,
                Line = $"{request.Number} x {i} = {request.Number * i}"
            });
            Console.WriteLine($"[Server] da gui dong {i} cua bang {request.Number}");

            // Token nay bao huy khi may khach huy HOAC khi het deadline -> may chu dung som
            await Task.Delay(Math.Max(0, request.DelayMs), context.CancellationToken);
        }
    }

    // Luyen tap A
    public override Task<CalcReply> Sqrt(SqrtRequest request, ServerCallContext context)
    {
        if (request.Value < 0)
            throw new RpcException(new Status(StatusCode.InvalidArgument, "So am khong co can bac hai."));

        return Task.FromResult(new CalcReply { Result = Math.Sqrt(request.Value) });
    }

    // Luyen tap B: dem nguoc tu N ve 0, moi giay mot phan tu
    public override async Task Countdown(CountdownRequest request,
        IServerStreamWriter<CountdownTick> responseStream, ServerCallContext context)
    {
        for (var i = request.From; i >= 0; i--)
        {
            await responseStream.WriteAsync(new CountdownTick { Value = i });
            if (i > 0)
                await Task.Delay(1000, context.CancellationToken);
        }
    }
}
