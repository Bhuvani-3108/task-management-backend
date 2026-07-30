using DigiTask.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace DigiTask.Api.Controllers
{
    [ApiController]
    [Route("api/test")]
    public class TestController : ControllerBase
    {
        private readonly IEmailService _emailService;

        public TestController(IEmailService emailService)
        {
            _emailService = emailService;
        }

        [HttpPost("email")]
        public async Task<IActionResult> SendTestEmail()
        {
            await _emailService.SendEmailAsync(
                "dc.bhuvaneshwari@gmail.com",   // Replace with your email
                "DigiTask Test Email",
                "Congratulations! Your email service is working successfully.");

            return Ok("Email sent successfully.");
        }
    }
}