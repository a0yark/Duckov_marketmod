using System;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json;

namespace DuckMarket.Network;

public static class AuthenticationSigner
{
	public class SignedLoginRequest
	{
		public string SteamId { get; set; }

		public string Username { get; set; }

		public long Timestamp { get; set; }

		public string Nonce { get; set; }

		public string Signature { get; set; }
	}

	public class SignedListingRequest
	{
		public int UserId { get; set; }

		public int ItemTypeId { get; set; }

		public string ItemName { get; set; }

		public int Quantity { get; set; }

		public int PricePerUnit { get; set; }

		public int OriginalValue { get; set; }

		public int TaxFee { get; set; }

		public int SaveSlot { get; set; }

		public float? Durability { get; set; }

		public float? MaxDurability { get; set; }

		public float? DurabilityLoss { get; set; }

		public long Timestamp { get; set; }

		public string Nonce { get; set; }

		public string Signature { get; set; }
	}

	public class SignedSupplyRequest
	{
		public int UserId { get; set; }

		public int OrderId { get; set; }

		public int Quantity { get; set; }

		public int SaveSlot { get; set; }

		public long Timestamp { get; set; }

		public string Nonce { get; set; }

		public string Signature { get; set; }
	}

	public class SignedPurchaseOrderRequest
	{
		[JsonProperty("user_id")]
		public int UserId { get; set; }

		[JsonProperty("item_type_id")]
		public int ItemTypeId { get; set; }

		[JsonProperty("item_name")]
		public string ItemName { get; set; }

		[JsonProperty("quantity")]
		public int Quantity { get; set; }

		[JsonProperty("price_per_unit")]
		public int PricePerUnit { get; set; }

		[JsonProperty("durability_requirement")]
		public float DurabilityRequirement { get; set; }

		[JsonProperty("tax_fee")]
		public int TaxFee { get; set; }

		[JsonProperty("save_slot")]
		public int SaveSlot { get; set; }

		[JsonProperty("timestamp")]
		public long Timestamp { get; set; }

		[JsonProperty("nonce")]
		public string Nonce { get; set; }

		[JsonProperty("signature")]
		public string Signature { get; set; }
	}

	private static readonly string _authSalt = "mqeo8o5-MtH_77OeVsTwhL8yUuf5gdOBrzREc2uUWpU";

	private static string GenerateHmacSha256(string payload)
	{
		try
		{
			byte[] bytes = Encoding.UTF8.GetBytes(_authSalt);
			byte[] bytes2 = Encoding.UTF8.GetBytes(payload);
			using HMACSHA256 hMACSHA = new HMACSHA256(bytes);
			byte[] array = hMACSHA.ComputeHash(bytes2);
			StringBuilder stringBuilder = new StringBuilder(array.Length * 2);
			byte[] array2 = array;
			foreach (byte b in array2)
			{
				stringBuilder.AppendFormat("{0:x2}", b);
			}
			return stringBuilder.ToString();
		}
		catch (Exception ex)
		{
			Logger.Error("[AuthSigner] Signature generation failed: " + ex.Message);
			throw;
		}
	}

	public static long GetCurrentTimestamp()
	{
		try
		{
			string raw = HttpClientWrapper.GetRaw("https://acs.m.taobao.com/gw/mtop.common.getTimestamp/");
			if (!string.IsNullOrEmpty(raw))
			{
				Match match = Regex.Match(raw, "\"t\"\\s*:\\s*\"?(\\d+)\"?");
				if (match.Success && long.TryParse(match.Groups[1].Value, out var result))
				{
					if (result > 1000000000000L)
					{
						return result / 1000;
					}
					Logger.Info(string.Format("[AuthSigner] Remote timestamp obtained: {0}", result));
					return result;
				}
			}
		}
		catch (Exception ex)
		{
			Logger.Warning("[AuthSigner] Remote timestamp request error: " + ex.Message);
		}
		Logger.Warning("[AuthSigner] Using local UTC timestamp as fallback.");
		return DateTimeOffset.UtcNow.ToUnixTimeSeconds();
	}

	public static string GenerateNonce()
	{
		return Guid.NewGuid().ToString("N");
	}

	public static SignedLoginRequest CreateSignedLoginRequest(string steamId, string username)
	{
		long currentTimestamp = GetCurrentTimestamp();
		string nonce = GenerateNonce();
		string signature = GenerateHmacSha256(string.Format("{0}|{1}|{2}|{3}", steamId, username, currentTimestamp, nonce));
		Logger.Info("[AuthSigner] Login signature generated for " + steamId);
		return new SignedLoginRequest
		{
			SteamId = steamId,
			Username = username,
			Timestamp = currentTimestamp,
			Nonce = nonce,
			Signature = signature
		};
	}

	public static string GenerateListingSignature(int userId, int itemTypeId, int quantity, int pricePerUnit, long timestamp, string nonce)
	{
		try
		{
			string result = GenerateHmacSha256(string.Format("{0}|{1}|{2}|{3}|{4}|{5}", userId, itemTypeId, quantity, pricePerUnit, timestamp, nonce));
			Logger.Info(string.Format("[AuthSigner] Listing signature generated for item {0}", itemTypeId));
			return result;
		}
		catch (Exception ex)
		{
			Logger.Error("[AuthSigner] Listing signature generation failed: " + ex.Message);
			throw;
		}
	}

	public static SignedListingRequest CreateSignedListingRequest(int userId, int itemTypeId, string itemName, int quantity, int pricePerUnit, int originalValue, int taxFee, int saveSlot, float? durability = null, float? maxDurability = null, float? durabilityLoss = null)
	{
		long currentTimestamp = GetCurrentTimestamp();
		string nonce = GenerateNonce();
		string signature = GenerateListingSignature(userId, itemTypeId, quantity, pricePerUnit, currentTimestamp, nonce);
		return new SignedListingRequest
		{
			UserId = userId,
			ItemTypeId = itemTypeId,
			ItemName = itemName,
			Quantity = quantity,
			PricePerUnit = pricePerUnit,
			OriginalValue = originalValue,
			TaxFee = taxFee,
			SaveSlot = saveSlot,
			Durability = durability,
			MaxDurability = maxDurability,
			DurabilityLoss = durabilityLoss,
			Timestamp = currentTimestamp,
			Nonce = nonce,
			Signature = signature
		};
	}

	public static string GenerateSupplySignature(int userId, int orderId, int quantity, int saveSlot, long timestamp, string nonce)
	{
		try
		{
			string signaturePayload = string.Format("{0}|{1}|{2}|{3}|{4}", userId, orderId, quantity, timestamp, nonce);
			string signature = GenerateHmacSha256(signaturePayload);
			Logger.Info("[AuthSigner] Supply signature payload: " + signaturePayload);
			Logger.Info(string.Format("[AuthSigner] Supply signature generated: {0}... for order {1}", signature.Substring(0, 8), orderId));
			return signature;
		}
		catch (Exception ex)
		{
			Logger.Error("[AuthSigner] Supply signature generation failed: " + ex.Message);
			throw;
		}
	}

	public static SignedSupplyRequest CreateSignedSupplyRequest(int userId, int orderId, int quantity, int saveSlot)
	{
		long currentTimestamp = GetCurrentTimestamp();
		string nonce = GenerateNonce();
		string signature = GenerateSupplySignature(userId, orderId, quantity, saveSlot, currentTimestamp, nonce);
		return new SignedSupplyRequest
		{
			UserId = userId,
			OrderId = orderId,
			Quantity = quantity,
			SaveSlot = saveSlot,
			Timestamp = currentTimestamp,
			Nonce = nonce,
			Signature = signature
		};
	}

	public static string GeneratePurchaseOrderSignature(int userId, int itemTypeId, int quantity, int pricePerUnit, float durabilityRequirement, int taxFee, int saveSlot, long timestamp, string nonce)
	{
		try
		{
			string result = GenerateHmacSha256(string.Format("{0}|{1}|{2}|{3}|{4:F2}|{5}|{6}|{7}|{8}", userId, itemTypeId, quantity, pricePerUnit, durabilityRequirement, taxFee, saveSlot, timestamp, nonce));
			Logger.Info(string.Format("[AuthSigner] Purchase order signature generated for item {0}", itemTypeId));
			return result;
		}
		catch (Exception ex)
		{
			Logger.Error("[AuthSigner] Purchase order signature generation failed: " + ex.Message);
			throw;
		}
	}

	public static SignedPurchaseOrderRequest CreateSignedPurchaseOrderRequest(int userId, int itemTypeId, string itemName, int quantity, int pricePerUnit, float durabilityRequirement, int taxFee, int saveSlot)
	{
		long currentTimestamp = GetCurrentTimestamp();
		string nonce = GenerateNonce();
		string signature = GeneratePurchaseOrderSignature(userId, itemTypeId, quantity, pricePerUnit, durabilityRequirement, taxFee, saveSlot, currentTimestamp, nonce);
		return new SignedPurchaseOrderRequest
		{
			UserId = userId,
			ItemTypeId = itemTypeId,
			ItemName = itemName,
			Quantity = quantity,
			PricePerUnit = pricePerUnit,
			DurabilityRequirement = durabilityRequirement,
			TaxFee = taxFee,
			SaveSlot = saveSlot,
			Timestamp = currentTimestamp,
			Nonce = nonce,
			Signature = signature
		};
	}
}
