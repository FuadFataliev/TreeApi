using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TreeApi.Data;
using TreeApi.DTO;
using TreeApi.Entities;
using TreeApi.Services;
using static TreeApi.Validation.InputValidator;

namespace TreeApi.Controllers;

[ApiController]
public class AuthController : ControllerBase
{
    private readonly IConfiguration _cfg;
    public AuthController(IConfiguration cfg) { _cfg = cfg; }

    /// <summary>
    /// Authenticates a user using provided code
    /// </summary>
    /// <param name="code">User code</param>
    /// <param name="db">Database context</param>
    /// <returns></returns>
    [HttpPost]
    [Route("/api/v1/user/auth")]
    public async Task<ActionResult<TokenInfo>> Authenticate([FromQuery] string code, [FromServices] AppDbContext db)
    {
        Validate(code, "User Code");

        var enabled = _cfg.GetValue<bool>("Jwt:Enabled");
        if (!enabled)
            return Ok(new TokenInfo { Token = "jwt-disabled" });

        var user = await db.Users.FirstOrDefaultAsync(u => u.Code == code);
        if (user == null)
        {
            user = new User { Code = code };
            db.Users.Add(user);
            await db.SaveChangesAsync();
        }

        var jwt = new JwtService(_cfg).Issue(user.Code);
        return Ok(new TokenInfo { Token = jwt });
    }
}
