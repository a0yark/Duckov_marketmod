using Newtonsoft.Json;

namespace DuckMarket.Network;

public class LoginSessionStatusResponse
{
	[JsonProperty("status")]
	public string status { get; set; }

	[JsonProperty("message")]
	public string message { get; set; }

	[JsonProperty("error")]
	public string error { get; set; }

	[JsonProperty("access_token")]
	public string access_token { get; set; }

	[JsonProperty("refresh_token")]
	public string refresh_token { get; set; }

	[JsonProperty("user")]
	public LoginSessionUser user { get; set; }
}
