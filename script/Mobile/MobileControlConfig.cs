using System.Collections.Generic;
using LacieEngine.Core;
using Newtonsoft.Json.Linq;

namespace LacieEngine.Mobile
{
	public static class MobileControlConfig
	{
		public const string DefaultRoot = "res://assets/mobile";

		public const string KindButton = "button";
		public const string KindDPad = "dpad";
		public const string KindJoystick = "joystick";
		public const string KindHitbox = "hitbox";

		private static readonly Dictionary<string, List<string>> _roots = new Dictionary<string, List<string>>();
		private static readonly Dictionary<string, List<string>> _extraDefinitions = new Dictionary<string, List<string>>();
		private static readonly Dictionary<string, List<string>> _extraGraphics = new Dictionary<string, List<string>>();

		public static readonly Dictionary<string, JObject> Buttons = new Dictionary<string, JObject>();
		public static readonly Dictionary<string, JObject> Dpads = new Dictionary<string, JObject>();
		public static readonly Dictionary<string, JObject> Joysticks = new Dictionary<string, JObject>();
		public static readonly Dictionary<string, JObject> Hitboxes = new Dictionary<string, JObject>();

		private static bool _initialized;

		static MobileControlConfig()
		{
			_roots[KindButton] = new List<string> { DefaultRoot + "/Button" };
			_roots[KindDPad] = new List<string> { DefaultRoot + "/DPad" };
			_roots[KindJoystick] = new List<string> { DefaultRoot + "/JoyStick" };
			_roots[KindHitbox] = new List<string> { DefaultRoot + "/Hitbox" };
		}

		public static void Init(bool force = false)
		{
			if (_initialized && !force)
			{
				return;
			}
			_initialized = true;
			Buttons.Clear();
			Dpads.Clear();
			Joysticks.Clear();
			Hitboxes.Clear();
			LoadDefinitions(KindButton, Buttons);
			LoadDefinitions(KindDPad, Dpads);
			LoadDefinitions(KindJoystick, Joysticks);
			LoadDefinitions(KindHitbox, Hitboxes);
		}

		public static void AddPath(string kind, string path)
		{
			string key = NormalizeKind(kind);
			string cleaned = CleanFolder(path);
			if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(cleaned))
			{
				return;
			}
			if (!_roots.TryGetValue(key, out List<string> list))
			{
				list = new List<string>();
				_roots[key] = list;
			}
			list.Remove(cleaned);
			list.Insert(0, cleaned);
			_initialized = false;
		}

		public static void AddDefinitionPath(string kind, string path)
		{
			AddExtra(_extraDefinitions, kind, path);
		}

		public static void AddGraphicsPath(string kind, string path)
		{
			AddExtra(_extraGraphics, kind, path);
		}

		public static List<string> DefinitionPathsFor(string kind)
		{
			string key = NormalizeKind(kind);
			List<string> result = new List<string>();
			if (_extraDefinitions.TryGetValue(key, out List<string> extra))
			{
				result.AddRange(extra);
			}
			if (_roots.TryGetValue(key, out List<string> roots))
			{
				result.AddRange(roots);
			}
			return result;
		}

		public static List<string> GraphicsPathsFor(string kind)
		{
			string key = NormalizeKind(kind);
			List<string> result = new List<string>();
			if (_extraGraphics.TryGetValue(key, out List<string> extra))
			{
				result.AddRange(extra);
			}
			if (_roots.TryGetValue(key, out List<string> roots))
			{
				foreach (string root in roots)
				{
					result.Add(root + "/images");
					result.Add(root);
				}
			}
			return result;
		}

		public static string NormalizeKind(string kind)
		{
			string key = (kind ?? "").Trim().ToLower();
			switch (key)
			{
			case "buttons":
				return KindButton;
			case "dpads":
				return KindDPad;
			case "joysticks":
				return KindJoystick;
			case "hitboxes":
				return KindHitbox;
			default:
				return key;
			}
		}

		public static string CleanFolder(string path)
		{
			string result = (path ?? "").Trim().Replace("\\", "/");
			while (result.EndsWith("/"))
			{
				result = result.Substring(0, result.Length - 1);
			}
			return result;
		}

		public static JObject LoadDefinition(string path)
		{
			string content = GDUtil.ReadTextFile(path);
			if (string.IsNullOrEmpty(content) || string.IsNullOrEmpty(content.Trim()))
			{
				return null;
			}
			try
			{
				return JObject.Parse(content);
			}
			catch
			{
				return null;
			}
		}

		private static void AddExtra(Dictionary<string, List<string>> target, string kind, string path)
		{
			string key = NormalizeKind(kind);
			string cleaned = CleanFolder(path);
			if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(cleaned))
			{
				return;
			}
			if (!target.TryGetValue(key, out List<string> list))
			{
				list = new List<string>();
				target[key] = list;
			}
			list.Remove(cleaned);
			list.Insert(0, cleaned);
			_initialized = false;
		}

		private static void LoadDefinitions(string kind, Dictionary<string, JObject> map)
		{
			foreach (string path in DefinitionPathsFor(kind))
			{
				LoadIntoMap(path, map);
			}
		}

		private static void LoadIntoMap(string path, Dictionary<string, JObject> map)
		{
			if (string.IsNullOrEmpty(path) || !GDUtil.FolderExists(path))
			{
				return;
			}
			foreach (string file in GDUtil.ListFilesInPath(path, null, ".json", fullPath: false))
			{
				if (!file.ToLower().EndsWith(".json"))
				{
					continue;
				}
				string key = file.Substring(0, file.Length - ".json".Length);
				if (map.ContainsKey(key))
				{
					continue;
				}
				JObject parsed = LoadDefinition(path + "/" + file);
				if (parsed != null)
				{
					map[key] = parsed;
				}
			}
		}
	}
}
