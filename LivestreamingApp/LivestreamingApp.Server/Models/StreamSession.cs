namespace LivestreamingApp.Server.Models;

public class StreamSession
{
    public string Id { get; set; } = string.Empty;
    public string StreamerId { get; set; } = string.Empty;
    public string StreamerName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public bool IsActive { get; set; }
    public string StreamKey { get; set; } = string.Empty;
    public List<string> ViewerIds { get; set; } = new();
    public string? DashManifestPath { get; set; }
    public bool RecordStream { get; set; }
    public string UserRole { get; set; } = "user"; // "user" or "agent"
}

public class ViewerInfo
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string UserRole { get; set; } = "viewer";
    public DateTime JoinedAt { get; set; }
}

public class WebRtcConnection
{
    public string ConnectionId { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string StreamId { get; set; } = string.Empty;
    public string UserRole { get; set; } = string.Empty;
    public DateTime ConnectedAt { get; set; }
}
