using System;
using Newtonsoft.Json;

namespace DuckMarket.Models;

[Serializable]
public class PurchaseOrdersResponse
{
	[JsonProperty("code")]
	public string Code { get; set; } = "";

	[JsonProperty("message")]
	public string Message { get; set; } = "";

	[JsonProperty("data")]
	public PurchaseOrdersData Data { get; set; } = new PurchaseOrdersData();
}
