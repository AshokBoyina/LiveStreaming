using FFMpegCore;
using FFMpegCore.Arguments;
using LivestreamingApp.Server.Models;
using System.Diagnostics;

namespace LivestreamingApp.Server.Services;

public class DashStreamingService
{
    private readonly StreamManager _streamManager;
    private readonly ILogger<DashStreamingService> _logger;
    private readonly string _outputDirectory;
    private readonly Dictionary<string, Process> _activeProcesses = new();

    public DashStreamingService(StreamManager streamManager, ILogger<DashStreamingService> logger, IWebHostEnvironment env)
    {
        _streamManager = streamManager;
        _logger = logger;
        _outputDirectory = Path.Combine(env.WebRootPath, "streams");
        
        if (!Directory.Exists(_outputDirectory))
        {
            Directory.CreateDirectory(_outputDirectory);
        }
    }

    public async Task<bool> StartDashStreamAsync(string streamId, string inputSource)
    {
        try
        {
            var stream = _streamManager.GetStream(streamId);
            if (stream == null)
            {
                return false;
            }

            var streamOutputDir = Path.Combine(_outputDirectory, streamId);
            Directory.CreateDirectory(streamOutputDir);

            var manifestPath = Path.Combine(streamOutputDir, "manifest.mpd");
            
            // FFmpeg command for DASH streaming
            var arguments = FFMpegArguments
                .FromUrlInput(new Uri(inputSource))
                .OutputToFile(manifestPath, false, options => options
                    .WithCustomArgument("-f dash")
                    .WithCustomArgument("-seg_duration 4")
                    .WithCustomArgument("-seg_start_number 0")
                    .WithCustomArgument("-window_size 5")
                    .WithCustomArgument("-extra_window_size 5")
                    .WithCustomArgument("-remove_at_exit 1")
                    .WithCustomArgument("-use_template 1")
                    .WithCustomArgument("-use_timeline 1")
                    .WithCustomArgument("-init_seg_name init_$RepresentationID$.mp4")
                    .WithCustomArgument("-media_seg_name segment_$RepresentationID$_$Number$.m4s")
                    .WithCustomArgument("-adaptation_sets \"id=0,streams=v id=1,streams=a\"")
                    .WithVideoCodec("libx264")
                    .WithVideoBitrate(2500)
                    .WithVideoFilters("scale=1280:720")
                    .WithAudioCodec("aac")
                    .WithAudioBitrate(128)
                    .WithFastStart()
                    .WithConstantRateFactor(23)
                );

            var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "ffmpeg",
                    Arguments = arguments.Arguments,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                }
            };

            process.Start();
            _activeProcesses[streamId] = process;

            // Update stream with manifest path
            stream.DashManifestPath = $"/streams/{streamId}/manifest.mpd";

            _logger.LogInformation($"DASH streaming started for stream {streamId}");
            
            // Monitor the process
            _ = Task.Run(async () =>
            {
                await process.WaitForExitAsync();
                _activeProcesses.Remove(streamId);
                _logger.LogInformation($"DASH streaming process ended for stream {streamId}");
            });

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error starting DASH stream for {streamId}");
            return false;
        }
    }

    public async Task<bool> StopDashStreamAsync(string streamId)
    {
        try
        {
            if (_activeProcesses.TryGetValue(streamId, out var process))
            {
                process.Kill();
                process.WaitForExit();
                _activeProcesses.Remove(streamId);
                
                _logger.LogInformation($"DASH streaming stopped for stream {streamId}");
                return true;
            }
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error stopping DASH stream for {streamId}");
            return false;
        }
    }

    public async Task<bool> RecordStreamAsync(string streamId, string outputFormat = "mp4")
    {
        try
        {
            var stream = _streamManager.GetStream(streamId);
            if (stream == null || !stream.RecordStream)
            {
                return false;
            }

            var recordingsDir = Path.Combine(_outputDirectory, "recordings");
            Directory.CreateDirectory(recordingsDir);

            var outputPath = Path.Combine(recordingsDir, $"{streamId}_{DateTime.UtcNow:yyyyMMdd_HHmmss}.{outputFormat}");

            var arguments = FFMpegArguments
                .FromUrlInput(new Uri($"rtmp://localhost/live/{streamId}"))
                .OutputToFile(outputPath, false, options => options
                    .WithVideoCodec("libx264")
                    .WithAudioCodec("aac")
                    .WithFastStart()
                );

            await FFMpegArguments
                .FromUrlInput(new Uri($"rtmp://localhost/live/{streamId}"))
                .OutputToFile(outputPath, false)
                .ProcessAsynchronously();

            _logger.LogInformation($"Recording started for stream {streamId} at {outputPath}");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error recording stream {streamId}");
            return false;
        }
    }

    public string GetStreamManifestUrl(string streamId)
    {
        var stream = _streamManager.GetStream(streamId);
        return stream?.DashManifestPath ?? "";
    }

    public async Task CleanupOldStreamsAsync()
    {
        try
        {
            var cutoffTime = DateTime.UtcNow.AddHours(-24);
            
            foreach (var directory in Directory.GetDirectories(_outputDirectory))
            {
                var dirInfo = new DirectoryInfo(directory);
                if (dirInfo.CreationTime < cutoffTime)
                {
                    Directory.Delete(directory, true);
                    _logger.LogInformation($"Cleaned up old stream directory: {directory}");
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during cleanup of old streams");
        }
    }
}
