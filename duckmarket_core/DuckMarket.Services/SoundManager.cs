using System;
using System.IO;
using System.Reflection;
using FMOD;
using FMOD.Studio;
using FMODUnity;

namespace DuckMarket.Services;

public static class SoundManager
{
	private static Sound? _soldSound;

	private static Sound? _errorSound;

	private static Sound? _successSound;

	private static bool _initialized;

	private static string _errorMessage = "";

	public static void Initialize()
	{
		Logger.Info("[SoundManager] ========== Initialize() called ==========");
		if (_initialized)
		{
			Logger.Info("[SoundManager] Already initialized");
			return;
		}
		try
		{
			Logger.Info("[SoundManager] Starting initialization...");
			string location = Assembly.GetExecutingAssembly().Location;
			string directoryName = Path.GetDirectoryName(location);
			Logger.Info("[SoundManager] Assembly location: " + location);
			Logger.Info("[SoundManager] Mod directory: " + directoryName);
			string soldSoundPath = null;
			string[] array = new string[2]
			{
				Path.Combine(directoryName, "resources", "sold.wav"),
				Path.Combine(directoryName, "sold.wav")
			};
			foreach (string candidatePath in array)
			{
				Logger.Info("[SoundManager] Checking path: " + candidatePath);
				if (File.Exists(candidatePath))
				{
					soldSoundPath = candidatePath;
					Logger.Info("[SoundManager] ✅ Found sold.wav at: " + candidatePath);
					break;
				}
				Logger.Warning("[SoundManager] ❌ Not found at: " + candidatePath);
			}
			FMOD.System coreSystem;
			if (soldSoundPath != null)
			{
				Logger.Info("[SoundManager] Loading sold sound from: " + soldSoundPath);
				coreSystem = RuntimeManager.CoreSystem;
				Sound value = default(Sound);
				RESULT val = coreSystem.createSound(soldSoundPath, (MODE)9, out value);
				if ((int)val == 0)
				{
					_soldSound = value;
					Logger.Info("[SoundManager] ✅ Loaded sold.wav successfully");
				}
				else
				{
					Logger.Error(string.Format("[SoundManager] FMOD failed to create sold sound: {0}", val));
				}
			}
			else
			{
				Logger.Warning("[SoundManager] sold.wav not found, sold sound will be unavailable");
			}
			string errorSoundPath = null;
			array = new string[2]
			{
				Path.Combine(directoryName, "resources", "error.wav"),
				Path.Combine(directoryName, "error.wav")
			};
			foreach (string candidatePath in array)
			{
				Logger.Info("[SoundManager] Checking path: " + candidatePath);
				if (File.Exists(candidatePath))
				{
					errorSoundPath = candidatePath;
					Logger.Info("[SoundManager] ✅ Found error.wav at: " + candidatePath);
					break;
				}
				Logger.Warning("[SoundManager] ❌ Not found at: " + candidatePath);
			}
			if (errorSoundPath != null)
			{
				Logger.Info("[SoundManager] Loading error sound from: " + errorSoundPath);
				coreSystem = RuntimeManager.CoreSystem;
				Sound value2 = default(Sound);
				RESULT val2 = coreSystem.createSound(errorSoundPath, (MODE)9, out value2);
				if ((int)val2 == 0)
				{
					_errorSound = value2;
					Logger.Info("[SoundManager] ✅ Loaded error.wav successfully");
				}
				else
				{
					Logger.Error(string.Format("[SoundManager] FMOD failed to create error sound: {0}", val2));
				}
			}
			else
			{
				Logger.Warning("[SoundManager] error.wav not found, error sound will be unavailable");
			}
			string successSoundPath = null;
			array = new string[2]
			{
				Path.Combine(directoryName, "resources", "success.wav"),
				Path.Combine(directoryName, "success.wav")
			};
			foreach (string candidatePath in array)
			{
				Logger.Info("[SoundManager] Checking path: " + candidatePath);
				if (File.Exists(candidatePath))
				{
					successSoundPath = candidatePath;
					Logger.Info("[SoundManager] ✅ Found success.wav at: " + candidatePath);
					break;
				}
				Logger.Warning("[SoundManager] ❌ Not found at: " + candidatePath);
			}
			if (successSoundPath != null)
			{
				Logger.Info("[SoundManager] Loading success sound from: " + successSoundPath);
				coreSystem = RuntimeManager.CoreSystem;
				Sound value3 = default(Sound);
				RESULT val3 = coreSystem.createSound(successSoundPath, (MODE)9, out value3);
				if ((int)val3 == 0)
				{
					_successSound = value3;
					Logger.Info("[SoundManager] ✅ Loaded success.wav successfully");
				}
				else
				{
					Logger.Error(string.Format("[SoundManager] FMOD failed to create success sound: {0}", val3));
				}
			}
			else
			{
				Logger.Warning("[SoundManager] success.wav not found, success sound will be unavailable");
			}
			_initialized = true;
			Logger.Info("[SoundManager] ✅ Initialized successfully");
		}
		catch (Exception ex)
		{
			_errorMessage = "Exception during initialization: " + ex.Message + " " + ex.StackTrace;
			Logger.Error("[SoundManager] " + _errorMessage);
			_initialized = true;
		}
	}

	public static void PlaySoldSound()
	{
		if (!_initialized)
		{
			Logger.Warning("[SoundManager] Not initialized, initializing now...");
			Initialize();
		}
		if (!_soldSound.HasValue)
		{
			Logger.Warning("[SoundManager] Sold sound not loaded, cannot play");
			return;
		}
		try
		{
			Bus bus = RuntimeManager.GetBus("bus:/Master/SFX");
			ChannelGroup val = default(ChannelGroup);
			bus.getChannelGroup(out val);
			FMOD.System coreSystem = RuntimeManager.CoreSystem;
			Channel val3 = default(Channel);
			RESULT val2 = coreSystem.playSound(_soldSound.Value, val, false, out val3);
			if ((int)val2 != 0)
			{
				Logger.Error(string.Format("[SoundManager] FMOD failed to play sold sound: {0}", val2));
			}
			else
			{
				Logger.Info("[SoundManager] 🔊 Played sold sound");
			}
		}
		catch (Exception ex)
		{
			Logger.Error("[SoundManager] Error playing sold sound: " + ex.Message);
		}
	}

	public static void PlayErrorSound()
	{
		if (!_initialized)
		{
			Logger.Warning("[SoundManager] Not initialized, initializing now...");
			Initialize();
		}
		if (!_errorSound.HasValue)
		{
			Logger.Warning("[SoundManager] Error sound not loaded, cannot play");
			return;
		}
		try
		{
			Bus bus = RuntimeManager.GetBus("bus:/Master/SFX");
			ChannelGroup val = default(ChannelGroup);
			bus.getChannelGroup(out val);
			FMOD.System coreSystem = RuntimeManager.CoreSystem;
			Channel val3 = default(Channel);
			RESULT val2 = coreSystem.playSound(_errorSound.Value, val, false, out val3);
			if ((int)val2 != 0)
			{
				Logger.Error(string.Format("[SoundManager] FMOD failed to play error sound: {0}", val2));
			}
			else
			{
				Logger.Info("[SoundManager] 🔊 Played error sound");
			}
		}
		catch (Exception ex)
		{
			Logger.Error("[SoundManager] Error playing error sound: " + ex.Message);
		}
	}

	public static void PlaySuccessSound()
	{
		if (!_initialized)
		{
			Logger.Warning("[SoundManager] Not initialized, initializing now...");
			Initialize();
		}
		if (!_successSound.HasValue)
		{
			Logger.Warning("[SoundManager] Success sound not loaded, cannot play");
			return;
		}
		try
		{
			Bus bus = RuntimeManager.GetBus("bus:/Master/SFX");
			ChannelGroup val = default(ChannelGroup);
			bus.getChannelGroup(out val);
			FMOD.System coreSystem = RuntimeManager.CoreSystem;
			Channel val3 = default(Channel);
			RESULT val2 = coreSystem.playSound(_successSound.Value, val, false, out val3);
			if ((int)val2 != 0)
			{
				Logger.Error(string.Format("[SoundManager] FMOD failed to play success sound: {0}", val2));
			}
			else
			{
				Logger.Info("[SoundManager] 🔊 Played success sound");
			}
		}
		catch (Exception ex)
		{
			Logger.Error("[SoundManager] Error playing success sound: " + ex.Message);
		}
	}

	public static void Cleanup()
	{
		try
		{
			Sound value;
			if (_soldSound.HasValue)
			{
				value = _soldSound.Value;
				value.release();
				_soldSound = null;
				Logger.Info("[SoundManager] Released sold sound");
			}
			if (_errorSound.HasValue)
			{
				value = _errorSound.Value;
				value.release();
				_errorSound = null;
				Logger.Info("[SoundManager] Released error sound");
			}
			_initialized = false;
			Logger.Info("[SoundManager] Cleanup completed");
		}
		catch (Exception ex)
		{
			Logger.Error("[SoundManager] Error during cleanup: " + ex.Message);
		}
	}

	public static string GetErrorMessage()
	{
		return _errorMessage;
	}

	public static bool IsReady()
	{
		if (_initialized)
		{
			return _soldSound.HasValue;
		}
		return false;
	}
}


