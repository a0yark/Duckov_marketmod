using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Cysharp.Threading.Tasks;
using DuckMarket.Core;
using Newtonsoft.Json;

namespace DuckMarket.Network;

public static class HttpClientWrapper
{
	private class ErrorResponse
	{
		public string? detail { get; set; }
	}

	private static readonly HttpClient _httpClient = CreateHttpClient();

	private static HttpClient CreateHttpClient()
	{
		HttpClient result = new HttpClient(new HttpClientHandler
		{
			AutomaticDecompression = (DecompressionMethods.GZip | DecompressionMethods.Deflate),
			ServerCertificateCustomValidationCallback = (HttpRequestMessage message, X509Certificate2 cert, X509Chain chain, SslPolicyErrors errors) => true
		})
		{
			Timeout = TimeSpan.FromSeconds(10.0),
			DefaultRequestHeaders = 
			{
				{
					"User-Agent",
					ModVersion.UserAgent
				},
				{
					"Accept-Encoding",
					"gzip, deflate"
				}
			}
		};
		Logger.Info("✅ HttpClient initialized with connection pooling");
		Logger.Info("  - User-Agent: " + ModVersion.UserAgent);
		Logger.Info("  - Protocol: HTTP/1.1 with Keep-Alive");
		Logger.Info("  - Connection pooling: Enabled");
		Logger.Info("  - Compression: gzip, deflate");
		Logger.Info("  - Note: HTTP/2 requires .NET 5.0+ or SocketsHttpHandler");
		return result;
	}

	public static async UniTask<(T? result, int statusCode, string? errorMessage)> GetAsyncWithStatus<T>(string url, string? authToken = null)
	{

		try
		{
			HttpRequestMessage httpRequestMessage = new HttpRequestMessage(HttpMethod.Get, url);
			if (!string.IsNullOrEmpty(authToken))
			{
				httpRequestMessage.Headers.Authorization = new AuthenticationHeaderValue("Bearer", authToken);
			}
			HttpResponseMessage response = await _httpClient.SendAsync(httpRequestMessage);
			int statusCode = (int)response.StatusCode;
			if (response.IsSuccessStatusCode)
			{
				T item = JsonConvert.DeserializeObject<T>(await response.Content.ReadAsStringAsync());
				return (item, statusCode, null);
			}
			string errorMessage = await response.Content.ReadAsStringAsync();
			Logger.Error(string.Format("GET request failed: {0} - {1}", statusCode, response.ReasonPhrase));
			Logger.Error("Error message: " + errorMessage);
			return (default(T), statusCode, errorMessage);
		}
		catch (Exception ex)
		{
			Logger.Error("GET request error: " + ex.Message);
			return (default(T), 0, ex.Message);
		}
	}

	public static async UniTask<T?> GetAsync<T>(string url, string? authToken = null)
	{

		try
		{
			HttpRequestMessage httpRequestMessage = new HttpRequestMessage(HttpMethod.Get, url);
			if (!string.IsNullOrEmpty(authToken))
			{
				httpRequestMessage.Headers.Authorization = new AuthenticationHeaderValue("Bearer", authToken);
			}
			HttpResponseMessage httpResponseMessage = await _httpClient.SendAsync(httpRequestMessage);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				return JsonConvert.DeserializeObject<T>(await httpResponseMessage.Content.ReadAsStringAsync());
			}
			Logger.Error(string.Format("GET request failed: {0} - {1}", httpResponseMessage.StatusCode, httpResponseMessage.ReasonPhrase));
			return default(T);
		}
		catch (Exception ex)
		{
			Logger.Error("GET request error: " + ex.Message);
			return default(T);
		}
	}

	public static async UniTask<T?> PostAsync<T>(string url, object? data, string? authToken = null)
	{

		try
		{
			StringContent content = new StringContent((data != null) ? JsonConvert.SerializeObject(data) : "{}", Encoding.UTF8, "application/json");
			HttpRequestMessage httpRequestMessage = new HttpRequestMessage(HttpMethod.Post, url)
			{
				Content = content
			};
			if (!string.IsNullOrEmpty(authToken))
			{
				httpRequestMessage.Headers.Authorization = new AuthenticationHeaderValue("Bearer", authToken);
			}
			HttpResponseMessage response = await _httpClient.SendAsync(httpRequestMessage);
			if (response.IsSuccessStatusCode)
			{
				return JsonConvert.DeserializeObject<T>(await response.Content.ReadAsStringAsync());
			}
			string errorDetails = await response.Content.ReadAsStringAsync();
			Logger.Error(string.Format("POST request failed: {0} - {1}", response.StatusCode, response.ReasonPhrase));
			Logger.Error("Error details: " + errorDetails);
			return default(T);
		}
		catch (Exception ex)
		{
			Logger.Error("POST request error: " + ex.Message);
			return default(T);
		}
	}

	public static async UniTask<(T? result, int statusCode, string? errorMessage)> PostFormAsyncWithStatus<T>(string url, Dictionary<string, string> formData, string? authToken = null)
	{

		try
		{
			FormUrlEncodedContent content = new FormUrlEncodedContent(formData);
			HttpRequestMessage httpRequestMessage = new HttpRequestMessage(HttpMethod.Post, url)
			{
				Content = content
			};
			if (!string.IsNullOrEmpty(authToken))
			{
				httpRequestMessage.Headers.Authorization = new AuthenticationHeaderValue("Bearer", authToken);
			}
			HttpResponseMessage response = await _httpClient.SendAsync(httpRequestMessage);
			int statusCode = (int)response.StatusCode;
			if (response.IsSuccessStatusCode)
			{
				T item = JsonConvert.DeserializeObject<T>(await response.Content.ReadAsStringAsync());
				return (item, statusCode, null);
			}
			string errorMessage = await response.Content.ReadAsStringAsync();
			Logger.Error(string.Format("POST Form request failed: {0} - {1}", statusCode, response.ReasonPhrase));
			Logger.Error("Error message: " + errorMessage);
			return (default(T), statusCode, errorMessage);
		}
		catch (Exception ex)
		{
			Logger.Error("POST Form request error: " + ex.Message);
			return (default(T), 0, ex.Message);
		}
	}

	public static async UniTask<(T? result, int statusCode, string? errorMessage)> PostAsyncWithStatus<T>(string url, object? data, string? authToken = null)
	{

		try
		{
			StringContent content = new StringContent((data != null) ? JsonConvert.SerializeObject(data) : "{}", Encoding.UTF8, "application/json");
			HttpRequestMessage httpRequestMessage = new HttpRequestMessage(HttpMethod.Post, url)
			{
				Content = content
			};
			if (!string.IsNullOrEmpty(authToken))
			{
				httpRequestMessage.Headers.Authorization = new AuthenticationHeaderValue("Bearer", authToken);
			}
			HttpResponseMessage response = await _httpClient.SendAsync(httpRequestMessage);
			int statusCode = (int)response.StatusCode;
			if (response.IsSuccessStatusCode)
			{
				T item = JsonConvert.DeserializeObject<T>(await response.Content.ReadAsStringAsync());
				return (item, statusCode, null);
			}
			string rawErrorBody = await response.Content.ReadAsStringAsync();
			string errorMessage;
			try
			{
				errorMessage = JsonConvert.DeserializeObject<ErrorResponse>(rawErrorBody)?.detail ?? rawErrorBody;
			}
			catch
			{
				errorMessage = rawErrorBody;
			}
			Logger.Error(string.Format("POST request failed: {0} - {1}", statusCode, response.ReasonPhrase));
			Logger.Error("Error message: " + errorMessage);
			return (default(T), statusCode, errorMessage);
		}
		catch (Exception ex)
		{
			Logger.Error("POST request error: " + ex.Message);
			return (default(T), 0, ex.Message);
		}
	}

	public static async UniTask<T?> PutAsync<T>(string url, object? data, string? authToken = null)
	{

		try
		{
			StringContent content = new StringContent((data != null) ? JsonConvert.SerializeObject(data) : "{}", Encoding.UTF8, "application/json");
			HttpRequestMessage httpRequestMessage = new HttpRequestMessage(HttpMethod.Put, url)
			{
				Content = content
			};
			if (!string.IsNullOrEmpty(authToken))
			{
				httpRequestMessage.Headers.Authorization = new AuthenticationHeaderValue("Bearer", authToken);
			}
			HttpResponseMessage httpResponseMessage = await _httpClient.SendAsync(httpRequestMessage);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				return JsonConvert.DeserializeObject<T>(await httpResponseMessage.Content.ReadAsStringAsync());
			}
			Logger.Error(string.Format("PUT request failed: {0} - {1}", httpResponseMessage.StatusCode, httpResponseMessage.ReasonPhrase));
			return default(T);
		}
		catch (Exception ex)
		{
			Logger.Error("PUT request error: " + ex.Message);
			return default(T);
		}
	}

	public static async UniTask<T?> DeleteAsync<T>(string url, string? authToken = null)
	{

		try
		{
			HttpRequestMessage httpRequestMessage = new HttpRequestMessage(HttpMethod.Delete, url);
			if (!string.IsNullOrEmpty(authToken))
			{
				httpRequestMessage.Headers.Authorization = new AuthenticationHeaderValue("Bearer", authToken);
			}
			HttpResponseMessage httpResponseMessage = await _httpClient.SendAsync(httpRequestMessage);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				return JsonConvert.DeserializeObject<T>(await httpResponseMessage.Content.ReadAsStringAsync());
			}
			Logger.Error(string.Format("DELETE request failed: {0} - {1}", httpResponseMessage.StatusCode, httpResponseMessage.ReasonPhrase));
			return default(T);
		}
		catch (Exception ex)
		{
			Logger.Error("DELETE request error: " + ex.Message);
			return default(T);
		}
	}

	public static string GetConnectionStats()
	{
		return "HttpClient configured for HTTP/2 with connection pooling enabled";
	}

	public static string GetRaw(string url, string? authToken = null)
	{
		try
		{
			HttpRequestMessage httpRequestMessage = new HttpRequestMessage(HttpMethod.Get, url);
			if (!string.IsNullOrEmpty(authToken))
			{
				httpRequestMessage.Headers.Authorization = new AuthenticationHeaderValue("Bearer", authToken);
			}
			HttpResponseMessage result = _httpClient.SendAsync(httpRequestMessage).GetAwaiter().GetResult();
			if (result.IsSuccessStatusCode)
			{
				return result.Content.ReadAsStringAsync().GetAwaiter().GetResult();
			}
			Logger.Error(string.Format("GET raw request failed: {0} - {1}", (int)result.StatusCode, result.ReasonPhrase));
			Logger.Error("Response body: " + result.Content.ReadAsStringAsync().GetAwaiter().GetResult());
			return null;
		}
		catch (Exception ex)
		{
			Logger.Error("GET raw request error: " + ex.Message);
			return null;
		}
	}
}



