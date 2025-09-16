using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

public class CPHInline {
    public Streamer.bot.Plugin.Interface.IInlineInvokeProxy CPH;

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