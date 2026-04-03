using Microsoft.AspNetCore.Mvc;
using LivestreamingApp.Server.Services;
using LivestreamingApp.Server.Models;

namespace LivestreamingApp.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class StreamController : ControllerBase
{
    private readonly StreamManager _streamManager;
    private readonly ILogger<StreamController> _logger;

    public StreamController(StreamManager streamManager, ILogger<StreamController> logger)
    {
        _streamManager = streamManager;
        _logger = logger;
    }

    [HttpGet("active")]
    public IActionResult GetActiveStreams()
    {
        var streams = _streamManager.GetActiveStreams();
        return Ok(streams);
    }

    [HttpGet("{streamId}")]
    public IActionResult GetStream(string streamId)
    {
        var stream = _streamManager.GetStream(streamId);
        if (stream == null)
        {
            return NotFound();
        }
        return Ok(stream);
    }

    [HttpGet("{streamId}/manifest.mpd")]
    public IActionResult GetDashManifest(string streamId)
    {
        var stream = _streamManager.GetStream(streamId);
        if (stream == null || !stream.IsActive)
        {
            return NotFound();
        }

        var manifest = GenerateDashManifest(streamId);
        return Content(manifest, "application/dash+xml");
    }

    [HttpPost("{streamId}/record")]
    public IActionResult ToggleRecording(string streamId, [FromBody] bool record)
    {
        var stream = _streamManager.GetStream(streamId);
        if (stream == null)
        {
            return NotFound();
        }

        stream.RecordStream = record;
        _logger.LogInformation($"Recording {(record ? "started" : "stopped")} for stream {streamId}");
        
        return Ok(new { Recording = record });
    }

    [HttpGet("{streamId}/viewers")]
    public IActionResult GetStreamViewers(string streamId)
    {
        var stream = _streamManager.GetStream(streamId);
        if (stream == null)
        {
            return NotFound();
        }

        var connections = _streamManager.GetStreamConnections(streamId)
            .Where(c => c.UserRole != "streamer")
            .Select(c => new
            {
                c.ConnectionId,
                c.UserRole,
                c.ConnectedAt
            });

        return Ok(connections);
    }

    private string GenerateDashManifest(string streamId)
    {
        return $@"<?xml version=""1.0"" encoding=""UTF-8""?>
<MPD xmlns=""urn:mpeg:dash:schema:mpd:2011"" 
     mediaPresentationDuration=""PT0H0M0.0S"" 
     minBufferTime=""PT1.5S"" 
     profiles=""urn:mpeg:dash:profile:isoff-live:2011"" 
     type=""dynamic"">
  <Period id=""1"">
    <AdaptationSet mimeType=""video/mp4"" segmentAlignment=""true"">
      <Representation id=""1"" bandwidth=""2500000"" codecs=""avc1.42c01f"" height=""720"" width=""1280"">
        <SegmentTemplate timescale=""90000"" 
                        media=""segment_$Number$.m4s"" 
                        initialization=""init.mp4"" 
                        startNumber=""1"">
          <SegmentTimeline>
            <S t=""0"" d=""90000"" />
          </SegmentTimeline>
        </SegmentTemplate>
      </Representation>
    </AdaptationSet>
    <AdaptationSet mimeType=""audio/mp4"" segmentAlignment=""true"">
      <Representation id=""2"" bandwidth=""128000"" codecs=""mp4a.40.2"">
        <SegmentTemplate timescale=""48000"" 
                        media=""segment_audio_$Number$.m4s"" 
                        initialization=""init_audio.mp4"" 
                        startNumber=""1"">
          <SegmentTimeline>
            <S t=""0"" d=""48000"" />
          </SegmentTimeline>
        </SegmentTemplate>
      </Representation>
    </AdaptationSet>
  </Period>
</MPD>";
    }
}
