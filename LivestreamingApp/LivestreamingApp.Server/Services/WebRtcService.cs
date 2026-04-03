using System.Text.Json;
using LivestreamingApp.Server.Models;

namespace LivestreamingApp.Server.Services;

public class WebRtcService
{
    private readonly StreamManager _streamManager;
    private readonly ILogger<WebRtcService> _logger;

    public WebRtcService(StreamManager streamManager, ILogger<WebRtcService> logger)
    {
        _streamManager = streamManager;
        _logger = logger;
    }

    public async Task<bool> ProcessOfferAsync(string streamId, string offer, string fromConnectionId, IHubContext<SignalingHub> hubContext)
    {
        try
        {
            var stream = _streamManager.GetStream(streamId);
            if (stream == null || !stream.IsActive)
            {
                return false;
            }

            // Parse the offer to extract media information
            var offerData = JsonSerializer.Deserialize<JsonElement>(offer);
            
            // Forward the offer to all other participants in the stream
            var connections = _streamManager.GetStreamConnections(streamId)
                .Where(c => c.ConnectionId != fromConnectionId);

            foreach (var connection in connections)
            {
                await hubContext.Clients.Client(connection.ConnectionId)
                    .SendAsync("ReceiveOffer", offer, fromConnectionId);
            }

            _logger.LogInformation($"Processed offer for stream {streamId} from {fromConnectionId}");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error processing offer for stream {streamId}");
            return false;
        }
    }

    public async Task<bool> ProcessAnswerAsync(string streamId, string answer, string fromConnectionId, string toConnectionId, IHubContext<SignalingHub> hubContext)
    {
        try
        {
            var stream = _streamManager.GetStream(streamId);
            if (stream == null || !stream.IsActive)
            {
                return false;
            }

            await hubContext.Clients.Client(toConnectionId)
                .SendAsync("ReceiveAnswer", answer, fromConnectionId);

            _logger.LogInformation($"Processed answer for stream {streamId} from {fromConnectionId} to {toConnectionId}");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error processing answer for stream {streamId}");
            return false;
        }
    }

    public async Task<bool> ProcessIceCandidateAsync(string streamId, string candidate, string fromConnectionId, string toConnectionId, IHubContext<SignalingHub> hubContext)
    {
        try
        {
            var stream = _streamManager.GetStream(streamId);
            if (stream == null || !stream.IsActive)
            {
                return false;
            }

            await hubContext.Clients.Client(toConnectionId)
                .SendAsync("ReceiveIceCandidate", candidate, fromConnectionId);

            _logger.LogInformation($"Processed ICE candidate for stream {streamId} from {fromConnectionId} to {toConnectionId}");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error processing ICE candidate for stream {streamId}");
            return false;
        }
    }

    public async Task<bool> StartScreenShareAsync(string streamId, string connectionId, IHubContext<SignalingHub> hubContext)
    {
        try
        {
            var stream = _streamManager.GetStream(streamId);
            if (stream == null || !stream.IsActive || stream.StreamerId != connectionId)
            {
                return false;
            }

            await hubContext.Clients.OthersInGroup($"signaling_{streamId}")
                .SendAsync("ScreenShareStarted", streamId);

            _logger.LogInformation($"Screen share started for stream {streamId} by {connectionId}");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error starting screen share for stream {streamId}");
            return false;
        }
    }

    public async Task<bool> StopScreenShareAsync(string streamId, string connectionId, IHubContext<SignalingHub> hubContext)
    {
        try
        {
            var stream = _streamManager.GetStream(streamId);
            if (stream == null || stream.StreamerId != connectionId)
            {
                return false;
            }

            await hubContext.Clients.OthersInGroup($"signaling_{streamId}")
                .SendAsync("ScreenShareStopped", streamId);

            _logger.LogInformation($"Screen share stopped for stream {streamId} by {connectionId}");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error stopping screen share for stream {streamId}");
            return false;
        }
    }
}
