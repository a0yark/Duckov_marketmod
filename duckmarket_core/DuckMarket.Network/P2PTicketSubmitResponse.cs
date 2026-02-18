using Newtonsoft.Json;

namespace DuckMarket.Network;

public class P2PTicketSubmitResponse
{
	[JsonProperty("code")]
	public string code { get; set; }

	[JsonProperty("message")]
	public string message { get; set; }

	[JsonProperty("data")]
	public P2PTicketSubmitData data { get; set; }
}
