using Newtonsoft.Json;
using SocketIO.Serializer.Core;
using SocketIO.Serializer.NewtonsoftJson;
using SocketIOClient;
using SocketIOClient.Transport;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

public class CPHInline {
   
    private const string LogTag = "[SBYTMD-Socket]: ";
    private const string VarSocket = "sbytmd_Socket";
    private const string ApiTokenVariable = "sbytmdToken_apiKey";
    
    private const string SocketUrl = "http://127.0.0.1:9863/api/v1/realtime";

    private static readonly Trigger SongChanged = new Trigger("Song Changed", "Basic");
    private static readonly Trigger PlaylistChanged = new Trigger("Playlist Changed");
    private static readonly Trigger PlayStart = new Trigger("Playing Started", "Basic");
    private static readonly Trigger PlayPause = new Trigger("Playing Paused", "Basic");
    private static readonly Trigger PlayStateChanged = new Trigger("Playing Changed");
    private static readonly Trigger VolumeChanged = new Trigger("Volume Changed", "Volume");
    private static readonly Trigger Mute = new Trigger("Muted", "Volume");
    private static readonly Trigger UnMute = new Trigger("UnMuted", "Volume");
    private static readonly Trigger AdPlaying = new Trigger("Ad Playing");
    private static readonly Trigger AdStopped = new Trigger("Ad Stopped");

    private bool _shutdown = false;
    private Task _task = null;
    private SocketIOClient.SocketIO _client = null;
    private SBYTMD.StateResponse lastState = new SBYTMD.StateResponse();

    public void Init() {
        CPH.LogDebug($"{LogTag}Registering Triggers");
        Trigger[] triggers = {
            SongChanged,
            PlaylistChanged,
            PlayStart,
            PlayPause,
            PlayStateChanged,
            VolumeChanged,
            Mute,
            UnMute,
            AdPlaying,
            AdStopped,
        };
        foreach (Trigger t in triggers) {
            CPH.RegisterCustomTrigger(t.Name, t.Event, new [] { "YT Music", t.Category });
        }
    }
    
    public bool Execute() {
        CPH.LogDebug($"{LogTag}Execute");
        _shutdown = false;
        bool keepAlive = CPH.GetGlobalVar<bool>(VarSocket);
        if (!keepAlive) {
            return false;
        }
        
        string tokenValue = CPH.GetGlobalVar<string>(ApiTokenVariable);
        if (string.IsNullOrWhiteSpace(tokenValue)) {
            CPH.LogDebug($"{LogTag}API token is empty. Did you run setup?");
            return false;
        }

        _client?.DisconnectAsync();
        _client?.Dispose();
        _client = new SocketIOClient.SocketIO(SocketUrl, new SocketIOOptions() {
            Transport = TransportProtocol.WebSocket,
            Auth = new {
                token = tokenValue
            }
        });
        _client.Serializer = new NewtonsoftJsonSerializer();
        
        _client.OnAny((eventName, response) => {
            if(eventName != "state-update")
                CPH.LogDebug($"{LogTag} {eventName} : { response + Environment.NewLine + Environment.NewLine + Environment.NewLine}");
        });
        
        _client.On("state-update", response => {
            SBYTMD.StateResponse state = response.GetValue<SBYTMD.StateResponse>();
            Dictionary<Trigger, string> triggered = new Dictionary<Trigger, string>();
            if (lastState.Player.TrackState != state.Player.TrackState) {
                int newTrackState = state.Player.TrackState;
                string payload = JsonConvert.SerializeObject(new {
                    trackstate = newTrackState
                });
                switch (newTrackState) {
                    case 1:
                        triggered[PlayStart] = payload;
                        break;
                    case 0:
                        triggered[PlayPause] = payload;
                        break;
                }
                triggered[PlayStateChanged] = payload;
            }

            if (lastState.Player.Muted != state.Player.Muted) {
                triggered[state.Player.Muted ? Mute : UnMute] = JsonConvert.SerializeObject(new { muted = state.Player.Muted });
            }

            if (lastState.Player.AdPlaying != state.Player.AdPlaying) {
                triggered[state.Player.AdPlaying ? AdPlaying : AdStopped] = JsonConvert.SerializeObject(new { adPlaying = state.Player.Muted });
            }

            if (lastState.Player.Volume != state.Player.Volume) {
                triggered[VolumeChanged] = JsonConvert.SerializeObject(new { volume = state.Player.Volume });
            }

            if (lastState.Video.Id != state.Video.Id) {
                triggered[SongChanged] = JsonConvert.SerializeObject(state.Video);
            }

            if (lastState.PlaylistId != state.PlaylistId) {
                triggered[PlaylistChanged] = JsonConvert.SerializeObject(new { playlistId = state.PlaylistId, playlistUrl = state.PlaylistUrl});
            }
            
            lastState = state;
            if (triggered.Count <= 0) return;
            state.SaveToSB(CPH);
            foreach (KeyValuePair<Trigger, string> t in triggered) {
                CPH.LogDebug($"{LogTag}Triggered: {t.Key.Name} WITH: {t.Value}");
                CPH.TriggerCodeEvent(t.Key.Event,t.Value);
            }
        });

        _client.OnConnected += (object sender, EventArgs e) => {
            CPH.ShowToastNotification("SBYTMD Socket", "Socket Connected.");
        };
        
        _client.ConnectAsync();



        _task = Task.Run(async () => {
            while (keepAlive && !_shutdown) {
                CPH.LogInfo($"{LogTag}Keep Alive: {_client.Connected}");
                await Task.Delay(1000);
                if (!_client.Connected) {
                    CPH.LogWarn($"{LogTag}Socket disconnected unexpectedly.");
                    CPH.ShowToastNotification("SBYTMD Socket", "ERROR: Socket disconnected unexpectedly.");
                }
                keepAlive = CPH.GetGlobalVar<bool>(VarSocket);
            }
            CPH.LogDebug($"{LogTag}Exiting");
            _client?.DisconnectAsync();
            _client?.Dispose();
        });
        _task.Wait();
        return true;
    }
    
    public void Dispose() {
        CPH.LogDebug($"{LogTag}Disposing");
        _shutdown = true;
        _task?.Wait();
        _task?.Dispose();
        _client?.DisconnectAsync();
        _client?.Dispose();
    }

    private class Trigger {
        internal string Name { get; }
        internal string Event { get; }
        internal string Category { get;  }

        internal Trigger(string name, string category = "Other") {
            Name = name;
            Event = "sbytmd_" + name.Replace(" ", "");
            Category = category;
        }
    }
}

namespace SBYTMD {
    public class Player {
        
        [JsonProperty("trackState")]
        public int TrackState { get; set; }
        
        [JsonProperty("videoProgress")]
        public float VideoProgress { get; set; }
        
        [JsonProperty("volume")]
        public int Volume { get; set; }
        [JsonProperty("muted")]
        public bool Muted { get; set; }
        [JsonProperty("adPlaying")]
        public bool AdPlaying { get; set; }

        public string TrackStateString {
            get {
                switch (TrackState) {
                    case 0:
                        return "Paused";
                    case 1:
                        return "Playing";
                    case 2:
                        return "Buffering";
                    case -1:
                    default:
                        return "Unknown";
                }
            }
        }
    }
}

namespace SBYTMD {
    public class StateResponse {
        private const string VarPlaying = "sbytmd_playing";
        private const string VarVolume = "sbytmd_volume";
        private const string VarMute = "sbytmd_mute";
        private const string VarSong = "sbytmd_song";
        private const string VarArtist = "sbytmd_artist";
        private const string VarAlbum = "sbytmd_album";
        private const string VarDuration = "sbytmd_duration";
        private const string VarUrl = "sbytmd_url";
        private const string VarPlaylist = "sbytmd_playlisturl";

        [JsonProperty("player")]
        public Player Player { get; set; } = new Player();

        [JsonProperty("video")]
        public Video Video { get; set; } = new Video();

        [JsonProperty("playlistId")]
        public string PlaylistId { get; set; }
        
        public string PlaylistUrl {
            get {
                // Liked music should not be shown.
                // Still need to figure out how to block personal Mixes and starting a random video.
                if (PlaylistId == "LM") {
                    return "";
                }
                return $"https://www.youtube.com/playlist?list={PlaylistId}";
            }
        }

        public void SaveToSB(IInlineInvokeProxy cph) {
            cph.SetGlobalVar(VarSong, Video.Title);
            cph.SetGlobalVar(VarArtist, Video.Author);
            cph.SetGlobalVar(VarAlbum, Video.Album);
            cph.SetGlobalVar(VarDuration, Video.Duration);
            cph.SetGlobalVar(VarUrl, Video.Url);
        
            cph.SetGlobalVar(VarVolume, Player.Volume);
            cph.SetGlobalVar(VarMute, Player.Muted);
            cph.SetGlobalVar(VarPlaying, Player.TrackState);
            cph.SetGlobalVar(VarPlaylist, PlaylistUrl);
            cph.LogDebug("[SBYTMD-Api]: Updating song data.");
        }
    }
}

namespace SBYTMD {
    public class Video {
        [JsonProperty("id")]
        public string Id { get; set; }
        
        [JsonProperty("author")]
        public string Author { get; set; }
        
        [JsonProperty("title")]
        public string Title { get; set; }
        
        [JsonProperty("album")]
        public string Album { get; set; }
        
        [JsonProperty("duration")]
        public int Duration { get; set; }

        [JsonProperty("url")]
        public string Url => $"https://music.youtube.com/watch?v={Id}";
    }
}
