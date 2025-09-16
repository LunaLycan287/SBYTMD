using Newtonsoft.Json;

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