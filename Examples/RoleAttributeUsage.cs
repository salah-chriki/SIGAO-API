using Microsoft.AspNetCore.Mvc;
using sigao.api.Attributes;

namespace sigao.api.Examples
{
    /// <summary>
    /// Example controller showing how to use the RequireRoleAttribute
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class ExampleController : ControllerBase
    {
        /// <summary>
        /// Endpoint that requires Admin role
        /// </summary>
        [HttpGet("admin-only")]
        [RequireRole("Admin")]
        public IActionResult AdminOnlyEndpoint()
        {
            return Ok(new { message = "This endpoint requires Admin role" });
        }

        /// <summary>
        /// Endpoint that requires either Admin or Manager role
        /// </summary>
        [HttpGet("admin-or-manager")]
        [RequireRole("Admin", "Manager")]
        public IActionResult AdminOrManagerEndpoint()
        {
            return Ok(new { message = "This endpoint requires Admin or Manager role" });
        }

        /// <summary>
        /// Endpoint that requires Supervisor role
        /// </summary>
        [HttpPost("supervisor-action")]
        [RequireRole("Supervisor")]
        public IActionResult SupervisorAction([FromBody] object data)
        {
            return Ok(new { message = "Action completed by supervisor", data });
        }

        /// <summary>
        /// Public endpoint - no role required
        /// </summary>
        [HttpGet("public")]
        public IActionResult PublicEndpoint()
        {
            return Ok(new { message = "This is a public endpoint" });
        }
    }
}