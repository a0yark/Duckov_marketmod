using Newtonsoft.Json;

namespace DuckMarket.Network;

public class SteamTicketLoginResponse
{
	[JsonProperty("code")]
	public string code { get; set; }

	[JsonProperty("message")]
	public string message { get; set; }

	[JsonProperty("data")]
	public SteamTicketLoginData data { get; set; }
}
