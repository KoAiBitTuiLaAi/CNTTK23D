using System.Collections.Concurrent;
using EduSubmit.Grpc;

namespace Grading.GrpcService.Services;

// Kho nho trong bo nho ghi lai moi lan cham (tat dich vu la mat).
// Dang ky Singleton: lop GradingService duoc tao moi cho tung loi goi nen khong tu giu du lieu duoc.
public sealed class GradeStore
{
    private readonly ConcurrentQueue<GradeRecord> _records = new();

    public void Add(GradeRecord record) => _records.Enqueue(record);

    public IReadOnlyList<GradeRecord> History(string studentId) =>
        _records.Where(r => r.StudentId == studentId).ToList();
}
