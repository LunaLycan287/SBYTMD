using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using Newtonsoft.Json;

public class CPHInline {
    private Streamer.bot.Plugin.Interface.IInlineInvokeProxy CPH;
    
    private const string LogTag = "[SBYTMD-Command]: ";
    private const string ApiUrl = "http://127.0.0.1:9863/api/v1/";
    private const string ApiTokenVariable = "sbytmdToken_apiKey";
    
    public bool Play()
    {
        return SendCommand("play");
    }

    public bool Pause()
    {
        return SendCommand("pause");
    }

    public bool Mute()
    {
        return SendCommand("mute");
    }

    public bool UnMute()
    {
        return SendCommand("unmute");
    }

    public bool Skip()
    {
        return SendCommand("next");
    }

    public bool Previous()
    {
        return SendCommand("previous");
    }

    public bool Like()
    {
        return SendCommand("toggleLike");
    }

    public bool Dislike()
    {
        return SendCommand("toggleDislike");
    }

    public bool Shuffle() {
        return SendCommand("shuffle");
    }

    public bool SetVolume() {
        CPH.TryGetArg("newVolume", out string newVolume);
        if (newVolume != null && int.TryParse(newVolume, out int iNewVolume) && iNewVolume >= 0 && iNewVolume <= 100) {
            return SendCommand("setVolume",newVolume);
        }

        CPH.LogError($"{LogTag}Invalid volume: '{newVolume}'");
        return false;
    }

    public bool RepeatOff() {
        return SendCommand("repeatMode", "0");
    }
    
    public bool RepeatAll() {
        return SendCommand("repeatMode", "1");
    }

    public bool RepeatOne() {
        return SendCommand("repeatMode", "2");
    }


    private bool SendCommand(string command, string data = "")
    {
        string token = CPH.GetGlobalVar<string>(ApiTokenVariable);
        if (string.IsNullOrEmpty(token))
        {
            CPH.LogError($"{LogTag}Token not found. Did you run Setup?");
            return false;
        }
        
        try
        {
            using (HttpClient client = new HttpClient())
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(token);
                StringContent content = new StringContent(JsonConvert.SerializeObject(new {
                    command = command,
                    data = data
                }), Encoding.UTF8, "application/json");
                HttpResponseMessage response = client.PostAsync(ApiUrl + "command", content).Result;
                
                if (response.IsSuccessStatusCode)
                {
                    CPH.LogInfo($"{LogTag}Command '{command}' executed successfully.");
                    return true;
                }

                CPH.LogError($"{LogTag}Command '{command}' failed. Error: {response.StatusCode} - {response.ReasonPhrase}");
                return false;
            }
        }
        catch (Exception ex)
        {
            CPH.LogError($"{LogTag}Exception running command '{command}': {ex.Message}");
            return false;
        }
    }
}