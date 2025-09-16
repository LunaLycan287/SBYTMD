using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

public class CPHInline {
    public Streamer.bot.Plugin.Interface.IInlineInvokeProxy CPH;

    private const string LogTag = "[SBYTMD-Setup]: ";
    private const string AppId = "streamerbot-bridge-lunalycan";
    private const string AppName = "Streamerbot Bridge (by LunaLycan)";
    private const string AppVersion = "0.1.0";
    private const string ApiUrl = "http://127.0.0.1:9863/api/v1/";
    private const string ApiTokenVariable = "sbytmdToken_apiKey";

    public bool Execute() {
        CPH.LogDebug($"{LogTag}Execute");
        HttpClient client = new HttpClient() {
            Timeout = TimeSpan.FromSeconds(30)
        };
        
        string token = CPH.GetGlobalVar<string>(ApiTokenVariable);
        if (!string.IsNullOrWhiteSpace(token)) {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(token);
            if (IsConnected(client)) {
                CPH.LogDebug($"{LogTag}Token already set and connected.");
                CPH.ShowToastNotification("SBYTMD Setup", "Connected successfully.");
                return true;
            }
            CPH.LogWarn($"{LogTag}Token set but could not connect.");
        }
        
        Task.Run(() => DoAuthorize(client)).Wait();
        return true;
    }

    private bool IsConnected(HttpClient client) {
        CPH.LogDebug($"{LogTag}Checking if connected.");
        Task<HttpResponseMessage> task = client.GetAsync(ApiUrl + "state");
        task.Wait(TimeSpan.FromSeconds(30));
        HttpResponseMessage response = task.Result;
        return response.StatusCode == HttpStatusCode.OK;
    }

    private async Task<string> DoAuthorize(HttpClient client) {
        CPH.LogDebug($"{LogTag}Doing Authorize...");
        HttpResponseMessage authResponse;
        int retries = 30;
        while (!(authResponse = await GetAuthCode(client)).IsSuccessStatusCode) {
            if (authResponse.StatusCode == (HttpStatusCode)429 /* Missing: HttpStatusCode.TooManyRequests */) {
                CPH.LogWarn($"{LogTag}{authResponse.StatusCode} Too Many Requests");
                CPH.ShowToastNotification("SBYTMD Setup", "ERROR: Too Many Requests. Retrying in 1 minute.");
                await Task.Delay(60000);
            }
            else {
                CPH.LogWarn($"{LogTag}{authResponse.StatusCode} Could not get auth code. {authResponse.Content.ReadAsStringAsync().Result}");
                JObject json = JObject.Parse(authResponse.Content.ReadAsStringAsync().Result);
                string error = "Unknown Error";
                if (json.TryGetValue("error", out JToken errorValue)) {
                    error = errorValue.ToString();
                }

                string message = "";
                if (json.TryGetValue("message", out JToken messageValue)) {
                    message = messageValue.ToString();
                }

                CPH.ShowToastNotification("SBYTMD Setup", $"Could not get auth code: {error}.{Environment.NewLine} {message}");
                await Task.Delay(10000);
            }

            retries--;
            if (retries > 0) continue;
            CPH.ShowToastNotification("SBYTMD Setup", "Aborting! Could not get auth code after 30 retries.");
            return string.Empty;
        }

        string authJson = authResponse.Content.ReadAsStringAsync().Result;
        string authCode = string.Empty;
        if (JObject.Parse(authJson).TryGetValue("code", out JToken codeJToken)) {
            authCode = codeJToken.ToString();
        }

        CPH.ShowToastNotification("SBYTMD Setup", $"Auth Code: '{authCode}'. Click Allow on the Youtube Music Desktop Dialog");

        string tokenJson = await GetAuthToken(client, authCode);
        string token = string.Empty;
        if (tokenJson != string.Empty && JObject.Parse(tokenJson).TryGetValue("token", out JToken tokenJToken)) {
            token = tokenJToken.ToString();
        }

        CPH.SetGlobalVar(ApiTokenVariable, token);
        return token;
    }

    private async Task<HttpResponseMessage> GetAuthCode(HttpClient client) {
        CPH.LogDebug($"{LogTag}Getting Auth Code...");
        string json = JsonConvert.SerializeObject(new {
            appId = AppId,
            appName = AppName,
            appVersion = AppVersion
        });
        HttpResponseMessage response = await client.PostAsync(ApiUrl + "auth/requestcode", new StringContent(json, Encoding.UTF8, "application/json"));
        return response;
    }

    private async Task<string> GetAuthToken(HttpClient client, string authCode) {
        CPH.LogDebug($"{LogTag}Getting Auth Token...");
        string json = JsonConvert.SerializeObject(new {
            appId = AppId,
            code = authCode
        });
        HttpResponseMessage response = await client.PostAsync(ApiUrl + "auth/request", new StringContent(json, Encoding.UTF8, "application/json"));
        return response.IsSuccessStatusCode ? response.Content.ReadAsStringAsync().Result : string.Empty;
    }
}