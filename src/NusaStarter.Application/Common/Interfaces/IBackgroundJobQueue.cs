namespace NusaStarter.Application.Common.Interfaces;

// Antrean job ringan di dalam proses yang sama.
// Untuk kebutuhan yang lebih berat, ganti implementasinya
// dengan Hangfire atau Quartz tanpa mengubah pemanggil.
public interface IBackgroundJobQueue
{
    ValueTask EnqueueAsync(Func<CancellationToken, Task> job, CancellationToken cancellationToken = default);
}
