class LivestreamingApp {
    constructor() {
        this.connection = null;
        this.signalingConnection = null;
        this.localStream = null;
        this.remoteStream = null;
        this.peerConnection = null;
        this.currentUser = null;
        this.currentStream = null;
        this.isStreaming = false;
        this.isScreenSharing = false;
        this.dashPlayer = null;
        
        this.configuration = {
            iceServers: [
                { urls: 'stun:stun.l.google.com:19302' },
                { urls: 'stun:stun1.l.google.com:19302' }
            ]
        };
    }

    async connectToServer() {
        const userName = document.getElementById('userName').value;
        const userEmail = document.getElementById('userEmail').value;
        const userRole = document.getElementById('userRole').value;

        if (!userName || !userEmail) {
            this.showNotification('Please enter your name and email', 'error');
            return;
        }

        this.currentUser = {
            id: this.generateId(),
            name: userName,
            email: userEmail,
            role: userRole
        };

        try {
            // Connect to livestream hub
            this.connection = new signalR.HubConnectionBuilder()
                .withUrl('/livestream')
                .configureLogging(signalR.LogLevel.Information)
                .build();

            // Connect to signaling hub
            this.signalingConnection = new signalR.HubConnectionBuilder()
                .withUrl('/signaling')
                .configureLogging(signalR.LogLevel.Information)
                .build();

            this.setupEventHandlers();
            this.setupSignalingHandlers();

            await this.connection.start();
            await this.signalingConnection.start();

            document.getElementById('authSection').style.display = 'none';
            document.getElementById('streamSection').style.display = 'block';

            this.showNotification('Connected to server successfully!', 'success');
            this.updateUIForRole();
            await this.loadActiveStreams();

        } catch (error) {
            console.error('Connection failed:', error);
            this.showNotification('Failed to connect to server', 'error');
        }
    }

    setupEventHandlers() {
        this.connection.on('StreamStarted', (stream) => {
            this.addStreamToList(stream);
            this.showNotification(`${stream.streamerName} started streaming: ${stream.title}`, 'success');
        });

        this.connection.on('StreamEnded', (data) => {
            this.removeStreamFromList(data.streamId);
            this.showNotification('Stream ended', 'info');
        });

        this.connection.on('ViewerJoined', (data) => {
            this.updateViewerCount(data.streamId, data.viewerCount);
            this.showNotification(`${data.viewerName} joined the stream`, 'info');
        });

        this.connection.on('ViewerLeft', (data) => {
            this.updateViewerCount(data.streamId, data.viewerCount);
        });

        this.connection.on('StreamJoined', (stream) => {
            this.currentStream = stream;
            this.showNotification(`Joined stream: ${stream.title}`, 'success');
            this.setupVideoPlayback(stream);
        });

        this.connection.on('Error', (message) => {
            this.showNotification(message, 'error');
        });
    }

    setupSignalingHandlers() {
        this.signalingConnection.on('ReceiveOffer', async (offer, fromConnectionId) => {
            if (this.peerConnection) {
                await this.handleOffer(offer, fromConnectionId);
            }
        });

        this.signalingConnection.on('ReceiveAnswer', async (answer, fromConnectionId) => {
            if (this.peerConnection) {
                await this.handleAnswer(answer);
            }
        });

        this.signalingConnection.on('ReceiveIceCandidate', async (candidate, fromConnectionId) => {
            if (this.peerConnection) {
                await this.handleIceCandidate(candidate);
            }
        });

        this.signalingConnection.on('ScreenShareStarted', (streamId) => {
            this.showNotification('Screen sharing started', 'info');
        });

        this.signalingConnection.on('ScreenShareStopped', (streamId) => {
            this.showNotification('Screen sharing stopped', 'info');
        });
    }

    updateUIForRole() {
        const streamerControls = document.getElementById('streamerControls');
        const viewerControls = document.getElementById('viewerControls');

        if (this.currentUser.role === 'user' || this.currentUser.role === 'agent') {
            streamerControls.classList.remove('hidden');
        } else {
            viewerControls.classList.remove('hidden');
        }
    }

    async startStream() {
        const title = document.getElementById('streamTitle').value;
        if (!title) {
            this.showNotification('Please enter a stream title', 'error');
            return;
        }

        try {
            // Get local media stream
            this.localStream = await navigator.mediaDevices.getUserMedia({
                video: true,
                audio: true
            });

            const localVideo = document.getElementById('localVideo');
            localVideo.srcObject = this.localStream;
            localVideo.classList.remove('hidden');

            // Start the stream
            const streamId = await this.connection.invoke('StartStream', title, this.currentUser.name, this.currentUser.role);
            
            // Join signaling room
            await this.signalingConnection.invoke('JoinSignalingRoom', streamId, 'streamer');
            
            // Create peer connection
            await this.createPeerConnection();
            
            // Add local stream to peer connection
            this.localStream.getTracks().forEach(track => {
                this.peerConnection.addTrack(track, this.localStream);
            });

            this.isStreaming = true;
            this.showNotification('Stream started successfully!', 'success');

        } catch (error) {
            console.error('Failed to start stream:', error);
            this.showNotification('Failed to start stream', 'error');
        }
    }

    async endStream() {
        if (this.currentStream) {
            await this.connection.invoke('EndStream', this.currentStream.id);
        }

        if (this.localStream) {
            this.localStream.getTracks().forEach(track => track.stop());
            this.localStream = null;
        }

        if (this.peerConnection) {
            this.peerConnection.close();
            this.peerConnection = null;
        }

        document.getElementById('localVideo').classList.add('hidden');
        this.isStreaming = false;
        this.currentStream = null;
        this.showNotification('Stream ended', 'info');
    }

    async joinStream(streamId) {
        try {
            await this.connection.invoke('JoinStream', streamId, this.currentUser.name, this.currentUser.role);
            await this.signalingConnection.invoke('JoinSignalingRoom', streamId, 'viewer');
            
            // Create peer connection for receiving stream
            await this.createPeerConnection();
            
            // Request stream from streamer
            await this.signalingConnection.invoke('RequestStream', streamId);

        } catch (error) {
            console.error('Failed to join stream:', error);
            this.showNotification('Failed to join stream', 'error');
        }
    }

    async createPeerConnection() {
        this.peerConnection = new RTCPeerConnection(this.configuration);

        this.peerConnection.onicecandidate = (event) => {
            if (event.candidate && this.currentStream) {
                this.signalingConnection.invoke('SendIceCandidate', 
                    this.currentStream.id, 
                    JSON.stringify(event.candidate), 
                    this.getStreamerConnectionId());
            }
        };

        this.peerConnection.ontrack = (event) => {
            const remoteVideo = document.getElementById('remoteVideo');
            remoteVideo.srcObject = event.streams[0];
            remoteVideo.classList.remove('hidden');
            document.getElementById('videoPlaceholder').style.display = 'none';
        };

        this.peerConnection.onconnectionstatechange = () => {
            console.log('Connection state:', this.peerConnection.connectionState);
        };
    }

    async handleOffer(offer, fromConnectionId) {
        try {
            await this.peerConnection.setRemoteDescription(new RTCSessionDescription(JSON.parse(offer)));
            
            const answer = await this.peerConnection.createAnswer();
            await this.peerConnection.setLocalDescription(answer);

            this.signalingConnection.invoke('SendAnswer', 
                this.currentStream.id, 
                JSON.stringify(answer), 
                fromConnectionId);

        } catch (error) {
            console.error('Error handling offer:', error);
        }
    }

    async handleAnswer(answer) {
        try {
            await this.peerConnection.setRemoteDescription(new RTCSessionDescription(JSON.parse(answer)));
        } catch (error) {
            console.error('Error handling answer:', error);
        }
    }

    async handleIceCandidate(candidate) {
        try {
            await this.peerConnection.addIceCandidate(new RTCIceCandidate(JSON.parse(candidate)));
        } catch (error) {
            console.error('Error handling ICE candidate:', error);
        }
    }

    setupVideoPlayback(stream) {
        // Try DASH playback first
        if (stream.dashManifestUrl) {
            this.setupDashPlayer(stream.dashManifestUrl);
        }
    }

    setupDashPlayer(manifestUrl) {
        const video = document.getElementById('dashVideo');
        video.classList.remove('hidden');
        document.getElementById('videoPlaceholder').style.display = 'none';

        this.dashPlayer = dashjs.MediaPlayer().create();
        this.dashPlayer.initialize(video, manifestUrl, true);
    }

    async toggleScreenShare() {
        if (!this.isScreenSharing) {
            try {
                const screenStream = await navigator.mediaDevices.getDisplayMedia({
                    video: true,
                    audio: true
                });

                // Replace video track in peer connection
                const videoTrack = screenStream.getVideoTracks()[0];
                const sender = this.peerConnection.getSenders().find(s => 
                    s.track && s.track.kind === 'video'
                );

                if (sender) {
                    await sender.replaceTrack(videoTrack);
                }

                this.isScreenSharing = true;
                this.showNotification('Screen sharing started', 'success');

                // Handle screen share end
                videoTrack.onended = () => {
                    this.stopScreenShare();
                };

            } catch (error) {
                console.error('Failed to start screen share:', error);
                this.showNotification('Failed to start screen sharing', 'error');
            }
        } else {
            this.stopScreenShare();
        }
    }

    async stopScreenShare() {
        // Switch back to camera
        try {
            const cameraStream = await navigator.mediaDevices.getUserMedia({
                video: true,
                audio: true
            });

            const videoTrack = cameraStream.getVideoTracks()[0];
            const sender = this.peerConnection.getSenders().find(s => 
                s.track && s.track.kind === 'video'
            );

            if (sender) {
                await sender.replaceTrack(videoTrack);
            }

            this.isScreenSharing = false;
            this.showNotification('Screen sharing stopped', 'info');

        } catch (error) {
            console.error('Failed to stop screen share:', error);
        }
    }

    async loadActiveStreams() {
        try {
            const streams = await this.connection.invoke('GetActiveStreams');
            this.displayStreams(streams);
        } catch (error) {
            console.error('Failed to load streams:', error);
        }
    }

    displayStreams(streams) {
        const streamsList = document.getElementById('streamsList');
        streamsList.innerHTML = '';

        streams.forEach(stream => {
            const streamItem = document.createElement('div');
            streamItem.className = 'stream-item';
            streamItem.innerHTML = `
                <h4>${stream.title}</h4>
                <p>Streamer: ${stream.streamerName}</p>
                <p>Viewers: ${stream.viewerIds?.length || 0}</p>
                <p>Started: ${new Date(stream.startTime).toLocaleString()}</p>
                <p>Role: ${stream.userRole}</p>
                ${stream.recordStream ? '<p>🔴 Recording</p>' : ''}
                <button onclick="app.joinStream('${stream.id}')">Join Stream</button>
            `;
            
            if (this.currentStream && this.currentStream.id === stream.id) {
                streamItem.classList.add('active');
            }
            
            streamsList.appendChild(streamItem);
        });
    }

    addStreamToList(stream) {
        this.loadActiveStreams(); // Refresh the list
    }

    removeStreamFromList(streamId) {
        this.loadActiveStreams(); // Refresh the list
    }

    updateViewerCount(streamId, count) {
        // Update the UI with new viewer count
        this.loadActiveStreams();
    }

    async requestToJoinLater(streamId) {
        try {
            const response = await fetch('/api/joinlater/request', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json'
                },
                body: JSON.stringify({
                    streamId: streamId,
                    userId: this.currentUser.id,
                    userName: this.currentUser.name,
                    userEmail: this.currentUser.email,
                    userRole: this.currentUser.role
                })
            });

            if (response.ok) {
                this.showNotification('Join later request submitted successfully!', 'success');
            } else {
                this.showNotification('Failed to submit join later request', 'error');
            }
        } catch (error) {
            console.error('Error submitting join later request:', error);
            this.showNotification('Error submitting join later request', 'error');
        }
    }

    showNotification(message, type = 'info') {
        const notifications = document.getElementById('notifications');
        const notification = document.createElement('div');
        notification.className = type;
        notification.textContent = message;
        
        notifications.appendChild(notification);
        
        setTimeout(() => {
            notification.remove();
        }, 5000);
    }

    generateId() {
        return Math.random().toString(36).substr(2, 9);
    }

    getStreamerConnectionId() {
        // This would need to be tracked properly in a real implementation
        return 'streamer_connection_id';
    }

    async refreshStreams() {
        await this.loadActiveStreams();
    }
}

// Initialize the app
const app = new LivestreamingApp();

// Global functions for HTML onclick handlers
window.connectToServer = () => app.connectToServer();
window.startStream = () => app.startStream();
window.endStream = () => app.endStream();
window.toggleScreenShare = () => app.toggleScreenShare();
window.refreshStreams = () => app.refreshStreams();
