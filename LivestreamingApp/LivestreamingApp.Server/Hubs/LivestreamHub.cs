using Microsoft.AspNetCore.SignalR;
using LivestreamingApp.Server.Services;
using LivestreamingApp.Server.Models;

namespace LivestreamingApp.Server.Hubs;

public class LivestreamHub : Hub
{
    private readonly StreamManager _streamManager;
    private readonly ILogger<LivestreamHub> _logger;

    public LivestreamHub(StreamManager streamManager, ILogger<LivestreamHub> logger)
    {
        _streamManager = streamManager;
        _logger = logger;
    }

    public async Task<string> StartStream(string title, string streamerName, string userRole = "user")
    {
        var stream = _streamManager.CreateStream(Context.ConnectionId, streamerName, title, userRole);
        
        await Groups.AddToGroupAsync(Context.ConnectionId, $"stream_{stream.Id}");
        
        await Clients.All.SendAsync("StreamStarted", new
        {
            stream.Id,
            stream.Title,
            stream.StreamerName,
            stream.StartTime,
            stream.UserRole,
            ViewerCount = 0
        });

        _logger.LogInformation($"Stream started: {stream.Id} by {streamerName}");
        return stream.Id;
    }

    public async Task JoinStream(string streamId, string viewerName, string userRole = "viewer")
    {
        var stream = _streamManager.GetStream(streamId);
        if (stream == null || !stream.IsActive)
        {
            await Clients.Caller.SendAsync("Error", "Stream not found or not active");
            return;
        }

        if (_streamManager.JoinStream(streamId, Context.ConnectionId, viewerName))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"stream_{streamId}");
            
            var connection = new WebRtcConnection
            {
                ConnectionId = Context.ConnectionId,
                UserId = Context.ConnectionId,
                StreamId = streamId,
                UserRole = userRole,
                ConnectedAt = DateTime.UtcNow
            };
            _streamManager.AddConnection(connection);

            await Clients.Group($"stream_{streamId}").SendAsync("ViewerJoined", new
            {
                ViewerName = viewerName,
                ViewerCount = stream.ViewerIds.Count,
                UserRole = userRole
            });

            await Clients.Caller.SendAsync("StreamJoined", new
            {
                stream.Id,
                stream.Title,
                stream.StreamerName,
                stream.StartTime,
                stream.UserRole,
                ViewerCount = stream.ViewerIds.Count,
                DashManifestUrl = _streamManager.GetDashManifestUrl(streamId)
            });

            _logger.LogInformation($"Viewer {viewerName} joined stream {streamId}");
        }
    }

    public async Task LeaveStream(string streamId)
    {
        if (_streamManager.LeaveStream(streamId, Context.ConnectionId))
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"stream_{streamId}");
            _streamManager.RemoveConnection(Context.ConnectionId);

            var stream = _streamManager.GetStream(streamId);
            if (stream != null)
            {
                await Clients.Group($"stream_{streamId}").SendAsync("ViewerLeft", new
                {
                    ViewerCount = stream.ViewerIds.Count
                });
            }

            _logger.LogInformation($"Viewer left stream {streamId}");
        }
    }

    public async Task EndStream(string streamId)
    {
        var stream = _streamManager.GetStream(streamId);
        if (stream != null && stream.StreamerId == Context.ConnectionId)
        {
            _streamManager.EndStream(streamId);
            
            await Clients.Group($"stream_{streamId}").SendAsync("StreamEnded", new
            {
                streamId
            });

            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"stream_{streamId}");
            
            _logger.LogInformation($"Stream ended: {streamId}");
        }
    }

    public async Task<IEnumerable<StreamSession>> GetActiveStreams()
    {
        return _streamManager.GetActiveStreams();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var connection = _streamManager.GetConnection(Context.ConnectionId);
        if (connection != null)
        {
            await LeaveStream(connection.StreamId);
        }

        await base.OnDisconnectedAsync(exception);
    }
}
