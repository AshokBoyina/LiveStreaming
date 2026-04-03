using Microsoft.AspNetCore.Mvc;
using LivestreamingApp.Server.Services;

namespace LivestreamingApp.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DashController : ControllerBase
{
    private readonly DashStreamingService _dashService;
    private readonly ILogger<DashController> _logger;

    public DashController(DashStreamingService dashService, ILogger<DashController> logger)
    {
        _dashService = dashService;
        _logger = logger;
    }

    [HttpPost("start/{streamId}")]
    public async Task<IActionResult> StartDashStream(string streamId, [FromBody] string inputSource)
    {
        try
        {
            var success = await _dashService.StartDashStreamAsync(streamId, inputSource);
            if (success)
            {
                return Ok(new { Message = "DASH stream started successfully" });
            }
            return BadRequest(new { Message = "Failed to start DASH stream" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error starting DASH stream for {streamId}");
            return StatusCode(500, new { Message = "Internal server error" });
        }
    }

    [HttpPost("stop/{streamId}")]
    public async Task<IActionResult> StopDashStream(string streamId)
    {
        try
        {
            var success = await _dashService.StopDashStreamAsync(streamId);
            if (success)
            {
                return Ok(new { Message = "DASH stream stopped successfully" });
            }
            return BadRequest(new { Message = "Failed to stop DASH stream" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error stopping DASH stream for {streamId}");
            return StatusCode(500, new { Message = "Internal server error" });
        }
    }

    [HttpPost("record/{streamId}")]
    public async Task<IActionResult> RecordStream(string streamId, [FromBody] string format = "mp4")
    {
        try
        {
            var success = await _dashService.RecordStreamAsync(streamId, format);
            if (success)
            {
                return Ok(new { Message = "Stream recording started" });
            }
            return BadRequest(new { Message = "Failed to start recording" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error recording stream {streamId}");
            return StatusCode(500, new { Message = "Internal server error" });
        }
    }

    [HttpGet("manifest/{streamId}")]
    public IActionResult GetManifestUrl(string streamId)
    {
        try
        {
            var manifestUrl = _dashService.GetStreamManifestUrl(streamId);
            if (string.IsNullOrEmpty(manifestUrl))
            {
                return NotFound(new { Message = "Manifest not found" });
            }
            return Ok(new { ManifestUrl = manifestUrl });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error getting manifest URL for {streamId}");
            return StatusCode(500, new { Message = "Internal server error" });
        }
    }
}
