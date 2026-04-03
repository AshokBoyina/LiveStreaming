using LivestreamingApp.Server.Models;

namespace LivestreamingApp.Server.Services;

public class StreamManager
{
    private readonly Dictionary<string, StreamSession> _activeStreams = new();
    private readonly Dictionary<string, WebRtcConnection> _connections = new();
    private readonly ILogger<StreamManager> _logger;

    public StreamManager(ILogger<StreamManager> logger)
    {
        _logger = logger;
    }

    public StreamSession CreateStream(string streamerId, string streamerName, string title, string userRole = "user")
    {
        var streamId = Guid.NewGuid().ToString();
        var streamKey = GenerateStreamKey();
        
        var session = new StreamSession
        {
            Id = streamId,
            StreamerId = streamerId,
            StreamerName = streamerName,
            Title = title,
            StartTime = DateTime.UtcNow,
            IsActive = true,
            StreamKey = streamKey,
            UserRole = userRole,
            RecordStream = userRole == "agent" // Auto-record for agents
        };

        _activeStreams[streamId] = session;
        _logger.LogInformation($"Stream created: {streamId} by {streamerName} ({userRole})");
        
        return session;
    }

    public StreamSession? GetStream(string streamId)
    {
        _activeStreams.TryGetValue(streamId, out var stream);
        return stream;
    }

    public IEnumerable<StreamSession> GetActiveStreams()
    {
        return _activeStreams.Values.Where(s => s.IsActive);
    }

    public bool JoinStream(string streamId, string viewerId, string viewerName)
    {
        if (_activeStreams.TryGetValue(streamId, out var stream))
        {
            if (!stream.ViewerIds.Contains(viewerId))
            {
                stream.ViewerIds.Add(viewerId);
                _logger.LogInformation($"Viewer {viewerName} joined stream {streamId}");
                return true;
            }
        }
        return false;
    }

    public bool LeaveStream(string streamId, string viewerId)
    {
        if (_activeStreams.TryGetValue(streamId, out var stream))
        {
            stream.ViewerIds.Remove(viewerId);
            _logger.LogInformation($"Viewer {viewerId} left stream {streamId}");
            return true;
        }
        return false;
    }

    public void EndStream(string streamId)
    {
        if (_activeStreams.TryGetValue(streamId, out var stream))
        {
            stream.IsActive = false;
            _logger.LogInformation($"Stream {streamId} ended");
        }
    }

    public void AddConnection(WebRtcConnection connection)
    {
        _connections[connection.ConnectionId] = connection;
    }

    public WebRtcConnection? GetConnection(string connectionId)
    {
        _connections.TryGetValue(connectionId, out var connection);
        return connection;
    }

    public IEnumerable<WebRtcConnection> GetStreamConnections(string streamId)
    {
        return _connections.Values.Where(c => c.StreamId == streamId);
    }

    public void RemoveConnection(string connectionId)
    {
        _connections.Remove(connectionId);
    }

    private string GenerateStreamKey()
    {
        return Guid.NewGuid().ToString("N")[..16];
    }

    public string GetDashManifestUrl(string streamId)
    {
        return $"/streams/{streamId}/manifest.mpd";
    }
}
