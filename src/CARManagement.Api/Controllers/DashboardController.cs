using CARManagement.Application.Modules.CARs;
using Microsoft.AspNetCore.Mvc;

namespace CARManagement.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class DashboardController : ControllerBase
{
    private readonly ICARRepository _carRepository;
    public DashboardController(ICARRepository carRepository) => _carRepository = carRepository;

    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary(CancellationToken cancellationToken)
    {
        var totalRequests = await _carRepository.CountAsync(cancellationToken);
        return Ok(new
        {
            TotalRequests = totalRequests,
            PendingApprovals = 0,
            Approved = 0,
            Rejected = 0,
            Overdue = 0
        });
    }
}
