# Livestreaming App

A comprehensive livestreaming application built with .NET Core, SignalR, WebRTC, and MPEG-DASH that supports real-time video streaming with join later functionality and role-based access.

## Features

- **Real-time Streaming**: WebRTC-based peer-to-peer video streaming
- **MPEG-DASH Support**: Adaptive bitrate streaming using MPEG-DASH
- **SignalR Integration**: Real-time communication between clients and server
- **Join Later Feature**: Users can request to join streams that are full or not available
- **Role-Based Access**: Support for users, agents, and viewers with different permissions
- **Screen Sharing**: Built-in screen sharing capabilities
- **Auto-Recording**: Automatic recording for agent streams
- **Live Chat**: Real-time chat during streams (extensible)

## Architecture

### Backend (.NET Core)
- **SignalR Hubs**: Real-time communication
  - `LivestreamHub`: Stream management
  - `SignalingHub`: WebRTC signaling
- **Services**: Core business logic
  - `StreamManager`: Manages active streams
  - `WebRtcService`: WebRTC peer connection handling
  - `DashStreamingService`: MPEG-DASH streaming
  - `JoinLaterService`: Join later functionality
- **Controllers**: REST API endpoints
  - Stream management
  - DASH manifest serving
  - Join later requests

### Frontend (HTML/JavaScript)
- **WebRTC Client**: Direct peer-to-peer streaming
- **DASH Player**: Adaptive bitrate playback
- **SignalR Client**: Real-time communication
- **Responsive UI**: Modern, mobile-friendly interface

## Installation

### Prerequisites
- .NET 8.0 SDK
- FFmpeg (for DASH streaming)
- Node.js (for client development)

### Server Setup

1. Clone the repository
2. Navigate to the server directory:
   ```bash
   cd LivestreamingApp.Server
   ```
3. Install dependencies:
   ```bash
   dotnet restore
   ```
4. Run the server:
   ```bash
   dotnet run
   ```

The server will start on `https://localhost:5001` and `http://localhost:5000`.

### Client Setup

1. Navigate to the client directory:
   ```bash
   cd Client
   ```
2. Install dependencies:
   ```bash
   npm install
   ```
3. For development:
   ```bash
   npm run dev
   ```
4. For production:
   ```bash
   npm run build
   ```

## Usage

### Starting a Stream

1. Open the application in your browser
2. Enter your name, email, and select your role (User/Agent for streaming)
3. Click "Connect"
4. Enter a stream title and click "Start Stream"
5. Grant camera/microphone permissions when prompted

### Joining a Stream

1. Connect to the server with your credentials
2. Browse active streams in the list
3. Click "Join Stream" on any active stream
4. The stream will start playing automatically

### Join Later Feature

If a stream is full or not available:
1. Click "Request to Join Later"
2. Enter your details
3. You'll be notified when the stream becomes available

### Screen Sharing

Streamers can:
1. Click "Toggle Screen Share" during an active stream
2. Select the screen/window to share
3. Viewers will see the shared content automatically

## Role-Based Features

### Viewer
- Watch active streams
- Request to join streams later
- Participate in chat (if enabled)

### User
- All viewer features
- Start personal streams
- Screen sharing
- Manual recording control

### Agent
- All user features
- Automatic recording enabled
- Priority access to streams
- Advanced stream management

## Configuration

### Server Configuration (appsettings.json)

```json
{
  "StreamSettings": {
    "MaxStreamDuration": "04:00:00",
    "MaxViewersPerStream": 100,
    "RecordingEnabled": true,
    "AutoRecordAgents": true,
    "DashSegmentDuration": 4,
    "DashWindowSize": 5
  }
}
```

### FFmpeg Configuration

The application uses FFmpeg for DASH streaming. Ensure FFmpeg is installed and accessible in your system PATH.

## API Endpoints

### Stream Management
- `GET /api/stream/active` - Get all active streams
- `GET /api/stream/{streamId}` - Get specific stream details
- `POST /api/stream/{streamId}/record` - Toggle recording

### DASH Streaming
- `POST /api/dash/start/{streamId}` - Start DASH stream
- `POST /api/dash/stop/{streamId}` - Stop DASH stream
- `GET /api/dash/manifest/{streamId}` - Get DASH manifest URL

### Join Later
- `POST /api/joinlater/request` - Submit join request
- `GET /api/joinlater/pending/{streamId}` - Get pending requests
- `POST /api/joinlater/approve/{streamId}/{requestId}` - Approve request
- `POST /api/joinlater/reject/{streamId}/{requestId}` - Reject request

## SignalR Hub Methods

### LivestreamHub
- `StartStream(title, streamerName, userRole)` - Start a new stream
- `JoinStream(streamId, viewerName, userRole)` - Join an existing stream
- `LeaveStream(streamId)` - Leave a stream
- `EndStream(streamId)` - End a stream
- `GetActiveStreams()` - Get all active streams

### SignalingHub
- `JoinSignalingRoom(streamId, userRole)` - Join WebRTC signaling
- `SendOffer(streamId, offer, targetUserId)` - Send WebRTC offer
- `SendAnswer(streamId, answer, targetUserId)` - Send WebRTC answer
- `SendIceCandidate(streamId, candidate, targetUserId)` - Send ICE candidate
- `StartScreenShare(streamId)` - Start screen sharing
- `StopScreenShare(streamId)` - Stop screen sharing

## Security Considerations

- HTTPS is required for WebRTC to work properly
- Implement authentication and authorization in production
- Validate all input parameters
- Use secure TURN servers for NAT traversal
- Implement rate limiting for API endpoints

## Troubleshooting

### Common Issues

1. **WebRTC Connection Failed**
   - Check HTTPS configuration
   - Verify STUN/TURN server configuration
   - Check firewall settings

2. **DASH Streaming Not Working**
   - Ensure FFmpeg is installed and accessible
   - Check output directory permissions
   - Verify stream input source

3. **SignalR Connection Issues**
   - Check CORS configuration
   - Verify hub endpoints
   - Check network connectivity

## Contributing

1. Fork the repository
2. Create a feature branch
3. Make your changes
4. Add tests if applicable
5. Submit a pull request

## License

This project is licensed under the MIT License - see the LICENSE file for details.

## Support

For issues and questions:
1. Check the troubleshooting section
2. Review the API documentation
3. Create an issue in the repository

## Future Enhancements

- [ ] User authentication system
- [ ] Cloud storage integration for recordings
- [ ] Advanced analytics and reporting
- [ ] Mobile app support
- [ ] Multi-language support
- [ ] Advanced moderation tools
- [ ] Monetization features
