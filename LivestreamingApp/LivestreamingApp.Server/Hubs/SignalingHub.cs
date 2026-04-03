using Microsoft.AspNetCore.SignalR;
using LivestreamingApp.Server.Services;
using LivestreamingApp.Server.Models;

namespace LivestreamingApp.Server.Hubs;

public class SignalingHub : Hub
{
    private readonly StreamManager _streamManager;
    private readonly ILogger<SignalingHub> _logger;

    public SignalingHub(StreamManager streamManager, ILogger<SignalingHub> logger)
    {
        _streamManager = streamManager;
        _logger = logger;
    }

    public async Task JoinSignalingRoom(string streamId, string userRole = "viewer")
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"signaling_{streamId}");
        
        var connection = new WebRtcConnection
        {
            ConnectionId = Context.ConnectionId,
            UserId = Context.ConnectionId,
            StreamId = streamId,
            UserRole = userRole,
            ConnectedAt = DateTime.UtcNow
        };
        _streamManager.AddConnection(connection);

        await Clients.Caller.SendAsync("JoinedRoom", streamId);
        _logger.LogInformation($"User {Context.ConnectionId} joined signaling room for stream {streamId}");
    }

    public async Task SendOffer(string streamId, string offer, string targetUserId = "")
    {
        if (string.IsNullOrEmpty(targetUserId))
        {
            // Broadcast to all viewers in the stream (except sender)
            await Clients.OthersInGroup($"signaling_{streamId}").SendAsync("ReceiveOffer", offer, Context.ConnectionId);
        }
        else
        {
            // Send to specific user
            await Clients.Client(targetUserId).SendAsync("ReceiveOffer", offer, Context.ConnectionId);
        }
        
        _logger.LogInformation($"Offer sent for stream {streamId} from {Context.ConnectionId}");
    }

    public async Task SendAnswer(string streamId, string answer, string targetUserId)
    {
        await Clients.Client(targetUserId).SendAsync("ReceiveAnswer", answer, Context.ConnectionId);
        _logger.LogInformation($"Answer sent for stream {streamId} from {Context.ConnectionId} to {targetUserId}");
    }

    public async Task SendIceCandidate(string streamId, string candidate, string targetUserId)
    {
        await Clients.Client(targetUserId).SendAsync("ReceiveIceCandidate", candidate, Context.ConnectionId);
        _logger.LogInformation($"ICE candidate sent for stream {streamId} from {Context.ConnectionId} to {targetUserId}");
    }

    public async Task RequestStream(string streamId)
    {
        var stream = _streamManager.GetStream(streamId);
        if (stream != null && stream.IsActive)
        {
            // Notify the streamer that someone wants to join
            await Clients.Client(stream.StreamerId).SendAsync("StreamRequested", Context.ConnectionId);
        }
    }

    public async Task StartScreenShare(string streamId)
    {
        var stream = _streamManager.GetStream(streamId);
        if (stream != null && stream.StreamerId == Context.ConnectionId)
        {
            await Clients.OthersInGroup($"signaling_{streamId}").SendAsync("ScreenShareStarted", streamId);
            _logger.LogInformation($"Screen share started for stream {streamId}");
        }
    }

    public async Task StopScreenShare(string streamId)
    {
        var stream = _streamManager.GetStream(streamId);
        if (stream != null && stream.StreamerId == Context.ConnectionId)
        {
            await Clients.OthersInGroup($"signaling_{streamId}").SendAsync("ScreenShareStopped", streamId);
            _logger.LogInformation($"Screen share stopped for stream {streamId}");
        }
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var connection = _streamManager.GetConnection(Context.ConnectionId);
        if (connection != null)
        {
            await Clients.OthersInGroup($"signaling_{connection.StreamId}")
                .SendAsync("UserDisconnected", Context.ConnectionId);
            
            _streamManager.RemoveConnection(Context.ConnectionId);
        }

        await base.OnDisconnectedAsync(exception);
    }
}
