using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DuckMarket;

public static class Logger
{
	private const string ModPrefix = "[鸭鸭市场]";

	public static LogLevel CurrentLevel { get; set; } = LogLevel.Info;

	public static void Info(string message)
	{
		if (CurrentLevel >= LogLevel.Info)
		{
			Debug.Log((object)("[鸭鸭市场] " + message));
		}
	}

	public static void Verbose(string message)
	{
		if (CurrentLevel >= LogLevel.Verbose)
		{
			Debug.Log((object)("[鸭鸭市场] [VERBOSE] " + message));
		}
	}

	public static void Warning(string message)
	{
		if (CurrentLevel >= LogLevel.Warning)
		{
			Debug.LogWarning((object)("[鸭鸭市场] " + message));
		}
	}

	public static void Error(string message)
	{
		Debug.LogError((object)("[鸭鸭市场] " + message));
	}

	public static void Exception(Exception ex)
	{
		Debug.LogException(ex);
	}

	public static void DebugLog(string message)
	{
	}
}


