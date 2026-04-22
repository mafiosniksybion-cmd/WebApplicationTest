using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Collections.Concurrent;
using WebApplicationTest.DTo;
using WebApplicationTest.Models;
using WebApplicationTest.Services;

namespace WebApplicationTest.Controllers
{
    [ApiController]
    [Route("api/[controller]")]

    public class AuthorizationController : ControllerBase
    {
        private static readonly ConcurrentDictionary<string, string> PendingEmailCodes = new();
        private readonly schooltestContext _schooltestContext;
        private readonly IAuthService _authService;

        public AuthorizationController(schooltestContext schooltestContext, IAuthService authService)
        {
            _schooltestContext = schooltestContext;
            _authService = authService;
        }

        [HttpPost("login")]
        public async Task<ActionResult<LoginResponceDTo>> Login([FromBody] LoginDTo loginDTo)
        {
            var userCheck = await _schooltestContext.Users
                .Include(x => x.role)
                .FirstOrDefaultAsync(x => x.userlogin == loginDTo.Login && x.userpassword == loginDTo.Password);
            if (userCheck == null)
            {
                return Unauthorized("Пользователь не найден");
            }

            if (!userCheck.userapproved)
            {
                return Unauthorized("Аккаунт ещё не подтверждён администратором");
            }

            var token = _authService.GenerateJwtToken(userCheck);

            return Ok(new LoginResponceDTo
            {
                Token = token,
                Login = userCheck.userlogin,
                UserId = userCheck.userid,
                Role = userCheck.role.rolename,
            });
        }

        [HttpPost("newAccount")]
        public async Task<ActionResult> Registrations([FromBody] RegDTo regDTo)
        {
            var userByLogin = await _schooltestContext.Users.FirstOrDefaultAsync(x => x.userlogin == regDTo.UserLogin);
            if (userByLogin != null)
            {
                return Conflict("Пользователь с таким логином уже существует");
            }

            var userByEmail = await _schooltestContext.Users.FirstOrDefaultAsync(x => x.email == regDTo.Email);
            if (userByEmail != null)
            {
                return Conflict("Пользователь с таким email уже существует");
            }

            if (regDTo.RoleId != 1 && regDTo.RoleId != 2)
            {
                return BadRequest("Разрешена регистрация только студента или преподавателя");
            }

            if (string.IsNullOrWhiteSpace(regDTo.VerificationCode))
            {
                var newCode = Random.Shared.Next(100000, 999999).ToString();
                PendingEmailCodes[regDTo.Email.ToLowerInvariant()] = newCode;
                return Ok(new
                {
                    NeedVerification = true,
                    Message = "Код подтверждения отправлен на email",
                    DebugCode = newCode
                });
            }

            if (!PendingEmailCodes.TryGetValue(regDTo.Email.ToLowerInvariant(), out var expectedCode) || expectedCode != regDTo.VerificationCode)
            {
                return BadRequest("Неверный код подтверждения");
            }

            var newUser = new User
            {
                email = regDTo.Email,
                userlogin = regDTo.UserLogin,
                userpassword = regDTo.Password,
                firstname = regDTo.FirstName,
                lastname = regDTo.LastName,
                roleid = regDTo.RoleId,
                groupid = regDTo.GroupId,
                emailsubscription = regDTo.EmailSubscriprion,
                userapproved = false,
            };

            _schooltestContext.Users.Add(newUser);
            await _schooltestContext.SaveChangesAsync();
            PendingEmailCodes.TryRemove(regDTo.Email.ToLowerInvariant(), out _);

            return Ok("Регистрация завершена. Ожидайте подтверждение администратора");
        }

        [HttpGet("check")]
        public ActionResult CheckAuth()
        {
            if (User.Identity.IsAuthenticated)
            {
                return Ok(new
                {
                    isAuthenticated = true,
                    username = User.Identity.Name
                });

            }

            return Unauthorized("не авторизаван");
        }
    }
}
