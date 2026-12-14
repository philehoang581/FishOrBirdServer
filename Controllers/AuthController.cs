using FishOrBirdServer.Models;
using FishOrBirdServer.Services;
using Microsoft.AspNetCore.Mvc;

namespace FishOrBirdServer.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(UserStore userStore) : ControllerBase
{
    [HttpPost("login")]
    public ActionResult<LoginResponse> Login([FromBody] LoginRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Username))
            return BadRequest("Username không được trống.");

        var user = userStore.LoginOrCreate(req.Username);

        // Thay "127.0.0.1" bằng IP LAN hoặc IP VPS khi kết nối từ thiết bị khác
        return Ok(new LoginResponse(
            user.Username,
            user.PlayCount,
            user.SocketToken,
            "127.0.0.1",
            7777
        ));
    }

    [HttpPost("increment-play")]
    public ActionResult<IncrementPlayResponse> IncrementPlay([FromBody] LoginRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Username))
            return BadRequest("Username không được trống.");

        var count = userStore.IncrementPlayCount(req.Username);
        return Ok(new IncrementPlayResponse(req.Username.Trim(), count));
    }
}
