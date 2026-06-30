using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UniManage.Services;

namespace UniManage.Controllers.Api
{
    [Route("api/admin/dashboard")]
    [ApiController]
    [Authorize(Roles = "Administrator")]
    public class AdminDashboardApiController : ControllerBase
    {
        private readonly DashboardService _dashboardService;

        public AdminDashboardApiController(DashboardService dashboardService)
        {
            _dashboardService = dashboardService;
        }

        [HttpGet]
        public async Task<IActionResult> GetDashboard()
        {
            var data = await _dashboardService.GetAdminDashboardAsync();
            return Ok(data);
        }
    }
}