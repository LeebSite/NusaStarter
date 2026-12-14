using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NusaStarter.Application.Common.Interfaces;

namespace NusaStarter.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class JobsController : ControllerBase
{
    private readonly IBackgroundJobQueue _queue;
    private readonly ILogger<JobsController> _logger;

    public JobsController(IBackgroundJobQueue queue, ILogger<JobsController> logger)
    {
        _queue = queue;
        _logger = logger;
    }

    // Contoh pemakaian antrean job. Ganti isi job dengan pekerjaan
    // nyata, misalnya kirim email atau buat laporan.
    [HttpPost("example")]
    public async Task<IActionResult> EnqueueExample(CancellationToken ct)
    {
        await _queue.EnqueueAsync(async token =>
        {
            await Task.Delay(100, token);
            _logger.LogInformation("Contoh background job selesai dijalankan.");
        }, ct);
        return Accepted(new { message = "Job masuk antrean." });
    }
}
