using CampusLibrary.Services;
using Microsoft.AspNetCore.Mvc;

namespace CampusLibrary.Controllers;

public class DashboardController : AppController
{
    private readonly StatsService _stats;
    public DashboardController(StatsService stats) => _stats = stats;

    [HttpGet("/")]
    public IActionResult Root() => LocalRedirect("/dashboard");

    [HttpGet("dashboard")]
    public async Task<IActionResult> Index() => View(await _stats.BuildAsync(UserId, IsLibrarian));
}
