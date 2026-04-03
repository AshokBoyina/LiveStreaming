using LivestreamingApp.Server.Models;
using System.Text.Json;

namespace LivestreamingApp.Server.Services;

public class JoinLaterService
{
    private readonly StreamManager _streamManager;
    private readonly ILogger<JoinLaterService> _logger;
    private readonly Dictionary<string, List<JoinRequest>> _pendingJoinRequests = new();
    private readonly string _storagePath;

    public JoinLaterService(StreamManager streamManager, ILogger<JoinLaterService> logger, IWebHostEnvironment env)
    {
        _streamManager = streamManager;
        _logger = logger;
        _storagePath = Path.Combine(env.ContentRootPath, "Data", "JoinLaterRequests");
        
        if (!Directory.Exists(_storagePath))
        {
            Directory.CreateDirectory(_storagePath);
        }
        
        LoadPendingRequests();
    }

    public async Task<bool> RequestToJoinLaterAsync(string streamId, string userId, string userName, string userEmail, string userRole = "viewer")
    {
        try
        {
            var stream = _streamManager.GetStream(streamId);
            if (stream == null)
            {
                return false;
            }

            var joinRequest = new JoinRequest
            {
                Id = Guid.NewGuid().ToString(),
                StreamId = streamId,
                UserId = userId,
                UserName = userName,
                UserEmail = userEmail,
                UserRole = userRole,
                RequestTime = DateTime.UtcNow,
                Status = "pending"
            };

            if (!_pendingJoinRequests.ContainsKey(streamId))
            {
                _pendingJoinRequests[streamId] = new List<JoinRequest>();
            }

            _pendingJoinRequests[streamId].Add(joinRequest);
            await SaveJoinRequestsAsync(streamId);

            _logger.LogInformation($"Join later request received for stream {streamId} from user {userName}");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error processing join later request for stream {streamId}");
            return false;
        }
    }

    public async Task<List<JoinRequest>> GetPendingJoinRequestsAsync(string streamId)
    {
        try
        {
            if (_pendingJoinRequests.TryGetValue(streamId, out var requests))
            {
                return requests.Where(r => r.Status == "pending").ToList();
            }
            return new List<JoinRequest>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error getting pending join requests for stream {streamId}");
            return new List<JoinRequest>();
        }
    }

    public async Task<bool> ApproveJoinRequestAsync(string streamId, string requestId)
    {
        try
        {
            if (_pendingJoinRequests.TryGetValue(streamId, out var requests))
            {
                var request = requests.FirstOrDefault(r => r.Id == requestId);
                if (request != null)
                {
                    request.Status = "approved";
                    request.ProcessedTime = DateTime.UtcNow;
                    await SaveJoinRequestsAsync(streamId);

                    _logger.LogInformation($"Join request {requestId} approved for stream {streamId}");
                    return true;
                }
            }
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error approving join request {requestId} for stream {streamId}");
            return false;
        }
    }

    public async Task<bool> RejectJoinRequestAsync(string streamId, string requestId)
    {
        try
        {
            if (_pendingJoinRequests.TryGetValue(streamId, out var requests))
            {
                var request = requests.FirstOrDefault(r => r.Id == requestId);
                if (request != null)
                {
                    request.Status = "rejected";
                    request.ProcessedTime = DateTime.UtcNow;
                    await SaveJoinRequestsAsync(streamId);

                    _logger.LogInformation($"Join request {requestId} rejected for stream {streamId}");
                    return true;
                }
            }
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error rejecting join request {requestId} for stream {streamId}");
            return false;
        }
    }

    public async Task<List<JoinRequest>> GetUserJoinRequestsAsync(string userId)
    {
        try
        {
            var userRequests = new List<JoinRequest>();
            
            foreach (var streamRequests in _pendingJoinRequests.Values)
            {
                userRequests.AddRange(streamRequests.Where(r => r.UserId == userId));
            }

            return userRequests.OrderByDescending(r => r.RequestTime).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error getting join requests for user {userId}");
            return new List<JoinRequest>();
        }
    }

    public async Task NotifyUserAsync(string requestId, string notificationType, string message)
    {
        try
        {
            var request = _pendingJoinRequests.Values
                .SelectMany(r => r)
                .FirstOrDefault(r => r.Id == requestId);

            if (request != null)
            {
                request.NotificationType = notificationType;
                request.NotificationMessage = message;
                request.NotificationSentTime = DateTime.UtcNow;

                await SaveJoinRequestsAsync(request.StreamId);

                _logger.LogInformation($"Notification sent to user {request.UserId} for request {requestId}");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error sending notification for request {requestId}");
        }
    }

    public async Task CleanupOldRequestsAsync()
    {
        try
        {
            var cutoffTime = DateTime.UtcNow.AddDays(-7); // Clean up requests older than 7 days

            foreach (var kvp in _pendingJoinRequests.ToList())
            {
                var streamId = kvp.Key;
                var requests = kvp.Value;
                
                var oldRequests = requests.Where(r => r.RequestTime < cutoffTime).ToList();
                foreach (var oldRequest in oldRequests)
                {
                    requests.Remove(oldRequest);
                }

                if (requests.Count == 0)
                {
                    _pendingJoinRequests.Remove(streamId);
                }
                else
                {
                    await SaveJoinRequestsAsync(streamId);
                }
            }

            _logger.LogInformation("Cleanup of old join requests completed");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during cleanup of old join requests");
        }
    }

    private void LoadPendingRequests()
    {
        try
        {
            var files = Directory.GetFiles(_storagePath, "*.json");
            
            foreach (var file in files)
            {
                var streamId = Path.GetFileNameWithoutExtension(file);
                var json = File.ReadAllText(file);
                var requests = JsonSerializer.Deserialize<List<JoinRequest>>(json);
                
                if (requests != null)
                {
                    _pendingJoinRequests[streamId] = requests;
                }
            }

            _logger.LogInformation($"Loaded join requests for {_pendingJoinRequests.Count} streams");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading pending join requests");
        }
    }

    private async Task SaveJoinRequestsAsync(string streamId)
    {
        try
        {
            if (_pendingJoinRequests.TryGetValue(streamId, out var requests))
            {
                var filePath = Path.Combine(_storagePath, $"{streamId}.json");
                var json = JsonSerializer.Serialize(requests, new JsonSerializerOptions { WriteIndented = true });
                await File.WriteAllTextAsync(filePath, json);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error saving join requests for stream {streamId}");
        }
    }
}

public class JoinRequest
{
    public string Id { get; set; } = string.Empty;
    public string StreamId { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;
    public string UserRole { get; set; } = "viewer";
    public DateTime RequestTime { get; set; }
    public string Status { get; set; } = "pending"; // pending, approved, rejected
    public DateTime? ProcessedTime { get; set; }
    public string? NotificationType { get; set; }
    public string? NotificationMessage { get; set; }
    public DateTime? NotificationSentTime { get; set; }
}
