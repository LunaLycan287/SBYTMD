using Newtonsoft.Json;
using Streamer.bot.Plugin.Interface;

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