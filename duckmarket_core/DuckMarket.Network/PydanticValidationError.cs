using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace DuckMarket.Network;

[Serializable]
public class PydanticValidationError
{
	[JsonProperty("loc")]
	public List<string> loc { get; set; }

	[JsonProperty("msg")]
	public string msg { get; set; }

	[JsonProperty("type")]
	public string type { get; set; }

	[JsonProperty("ctx")]
	public Dictionary<string, object> ctx { get; set; }
}
