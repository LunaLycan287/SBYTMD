using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

public class CPHInline {

    private const string LogTag = "[SBYTMD-Info]: ";
    private const string ApiTokenVariable = "sbytmdToken_apiKey";
    private const string ApiUrl = "http://127.0.0.1:9863/api/v1/";
    
    public bool Execute() {
        CPH.LogDebug($"{LogTag}Getting Info...");
        HttpClient client = new HttpClient() {
            Timeout = TimeSpan.FromSeconds(30)
        };
        
        string token = CPH.GetGlobalVar<string>(ApiTokenVariable);
        if (!string.IsNullOrWhiteSpace(token)) {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(token);

            Task<HttpResponseMessage> task = client.GetAsync(ApiUrl + "state");
            task.Wait();
            HttpResponseMessage response = task.Result;
            
            if (response.StatusCode == HttpStatusCode.OK) {
                SBYTMD.StateResponse state = JsonConvert.DeserializeObject<SBYTMD.StateResponse>(response.Content.ReadAsStringAsync().Result);
                state.SaveToSB(CPH);
                return true;
            }
            CPH.LogError($"{LogTag}Could not get player State. Status Code: {response.StatusCode}");
            return false;
        }
        CPH.LogError($"{LogTag}Could not get Token. Did you run Setup?");
        return false;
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
