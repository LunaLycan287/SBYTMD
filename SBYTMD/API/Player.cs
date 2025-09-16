using Newtonsoft.Json;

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