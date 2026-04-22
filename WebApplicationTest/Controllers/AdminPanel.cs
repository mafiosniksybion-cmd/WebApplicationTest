using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplicationTest.DTo;
using WebApplicationTest.Models;

namespace WebApplicationTest.Controllers
{
    //админ
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "admin")]
    public class AdminPanel : ControllerBase
    {
        private readonly schooltestContext _schooltestContext;

        public AdminPanel(schooltestContext schooltestContexts)
        {
            _schooltestContext = schooltestContexts;
        }

        [HttpGet("userNoApprove")]
        public async Task<ActionResult> ListUserNoApprove()
        {
            var result = await _schooltestContext.Users
                .Where(x => x.userapproved == false)
                .Select(x => new ListUserDTo
                {
                    Id = x.userid,
                    Loggin = x.userlogin,
                    UserApproved = x.userapproved
                })
                .ToListAsync();
            return Ok(result);
        }

        [HttpPost("StatusUserApprove/{id}")]
        public async Task<ActionResult> IsApproveUser(int id)
        {
            var UserCheck = await _schooltestContext.Users.FirstOrDefaultAsync(x => x.userid == id);
            if (UserCheck == null)
            {
                return BadRequest("Пользователь не найден");
            }
            if (UserCheck.userapproved == true)
            {
                return BadRequest("Пользователь уже подтвержден");
            }
            UserCheck.userapproved = true;
            await _schooltestContext.SaveChangesAsync();
            return Ok("Пользователь подтвержден");
        }

        [AllowAnonymous]
        [HttpGet("groups")]
        public async Task<ActionResult> Groups()
        {
            var groups = await _schooltestContext.Groups
                .Select(x => new { Id = x.groupid, Name = x.groupname })
                .ToListAsync();
            return Ok(groups);
        }
    }
}
