using Newtonsoft.Json;

namespace DuckMarket.Network;

public class P2PTicketStatusResponse
{
	[JsonProperty("code")]
	public string code { get; set; }

	[JsonProperty("message")]
	public string message { get; set; }

	[JsonProperty("data")]
	public P2PTicketStatusData data { get; set; }
}
