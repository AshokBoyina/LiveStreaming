using Microsoft.AspNetCore.Mvc;
using LivestreamingApp.Server.Services;

namespace LivestreamingApp.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class JoinLaterController : ControllerBase
{
    private readonly JoinLaterService _joinLaterService;
    private readonly ILogger<JoinLaterController> _logger;

    public JoinLaterController(JoinLaterService joinLaterService, ILogger<JoinLaterController> logger)
    {
        _joinLaterService = joinLaterService;
        _logger = logger;
    }

    [HttpPost("request")]
    public async Task<IActionResult> RequestToJoinLater([FromBody] JoinLaterRequest request)
    {
        try
        {
            var success = await _joinLaterService.RequestToJoinLaterAsync(
                request.StreamId, 
                request.UserId, 
                request.UserName, 
                request.UserEmail, 
                request.UserRole);

            if (success)
            {
                return Ok(new { Message = "Join later request submitted successfully" });
            }
            return BadRequest(new { Message = "Failed to submit join later request" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing join later request");
            return StatusCode(500, new { Message = "Internal server error" });
        }
    }

    [HttpGet("pending/{streamId}")]
    public async Task<IActionResult> GetPendingJoinRequests(string streamId)
    {
        try
        {
            var requests = await _joinLaterService.GetPendingJoinRequestsAsync(streamId);
            return Ok(requests);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error getting pending join requests for stream {streamId}");
            return StatusCode(500, new { Message = "Internal server error" });
        }
    }

    [HttpPost("approve/{streamId}/{requestId}")]
    public async Task<IActionResult> ApproveJoinRequest(string streamId, string requestId)
    {
        try
        {
            var success = await _joinLaterService.ApproveJoinRequestAsync(streamId, requestId);
            if (success)
            {
                return Ok(new { Message = "Join request approved" });
            }
            return BadRequest(new { Message = "Failed to approve join request" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error approving join request {requestId}");
            return StatusCode(500, new { Message = "Internal server error" });
        }
    }

    [HttpPost("reject/{streamId}/{requestId}")]
    public async Task<IActionResult> RejectJoinRequest(string streamId, string requestId)
    {
        try
        {
            var success = await _joinLaterService.RejectJoinRequestAsync(streamId, requestId);
            if (success)
            {
                return Ok(new { Message = "Join request rejected" });
            }
            return BadRequest(new { Message = "Failed to reject join request" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error rejecting join request {requestId}");
            return StatusCode(500, new { Message = "Internal server error" });
        }
    }

    [HttpGet("user/{userId}")]
    public async Task<IActionResult> GetUserJoinRequests(string userId)
    {
        try
        {
            var requests = await _joinLaterService.GetUserJoinRequestsAsync(userId);
            return Ok(requests);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error getting join requests for user {userId}");
            return StatusCode(500, new { Message = "Internal server error" });
        }
    }

    [HttpPost("notify/{requestId}")]
    public async Task<IActionResult> NotifyUser(string requestId, [FromBody] NotificationRequest notification)
    {
        try
        {
            await _joinLaterService.NotifyUserAsync(requestId, notification.Type, notification.Message);
            return Ok(new { Message = "Notification sent successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error sending notification for request {requestId}");
            return StatusCode(500, new { Message = "Internal server error" });
        }
    }
}

public class JoinLaterRequest
{
    public string StreamId { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;
    public string UserRole { get; set; } = "viewer";
}

public class NotificationRequest
{
    public string Type { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}
