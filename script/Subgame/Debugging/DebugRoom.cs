using System;
using System.Collections.Generic;
using System.Reflection;
using Godot;
using LacieEngine.API;
using LacieEngine.Core;
using LacieEngine.Modules.Tutorials;
using LacieEngine.Rooms;
using LacieEngine.StoryPlayer;
using LacieEngine.UI;

namespace LacieEngine.Subgame.Debugging
{
	[Tool]
	public class DebugRoom : GameRoom
	{
		private const int ListPageSize = 7;

		private const string MinigameRoot = "res://resources/minigame/";
		private const string TutorialRoot = "res://resources/tutorials/";
		private const string RoomRoot = "res://resources/nodes/rooms/";

		private DebugMenuContainer _menu;

		private bool _opened;

		private bool _awaitingMinigame;

		private bool _minigameStarted;

		private float _minigameWait;

		private bool _awaitingEvent;

		private bool _awaitingTutorial;

		private List<KeyValuePair<string, StoryPlayerEvent[]>> _eventPacks;

		private List<string> _minigames;

		private List<string> _tutorials;

		private List<string> _categories;

		private Dictionary<string, List<string>> _roomsByCategory;

		private readonly Dictionary<string, List<string>> _spawnPointCache = new Dictionary<string, List<string>>();

		public override void _AfterFadeIn()
		{
			if (!_opened)
			{
				_opened = true;
				OpenMenuDeferred();
			}
		}

		public override void _RoomProcess(float delta)
		{
			if (_awaitingMinigame)
			{
				if (Game.Minigames.Running || Game.InputProcessor == Inputs.Processor.Minigame)
				{
					_minigameStarted = true;
				}
				else if (_minigameStarted)
				{
					_awaitingMinigame = false;
					_minigameStarted = false;
					OpenMenu();
				}
				else
				{
					_minigameWait += delta;
					if (_minigameWait > 10f)
					{
						Log.Warn("Debug room: minigame did not start; reopening menu.");
						_awaitingMinigame = false;
						OpenMenu();
					}
				}
			}
			else if (_awaitingEvent && !Game.StoryPlayer.Running)
			{
				_awaitingEvent = false;
				OpenMenu();
			}
			else if (_awaitingTutorial && Game.Screen.GetFromLayer(IScreenManager.Layer.UI, "Tutorial") == null)
			{
				_awaitingTutorial = false;
				OpenMenu();
			}
		}

		private async void OpenMenuDeferred()
		{
			await GDUtil.DelayOneFrame();
			OpenMenu();
		}

		public void OpenMenu()
		{
			if (_menu.IsValid())
			{
				_menu.Refresh();
				return;
			}
			_menu = new DebugMenuContainer(this);
			_menu.OnClose = QuitToTitle;
			Game.Screen.AddToLayer(IScreenManager.Layer.Screen, _menu);
			Game.InputProcessor = Inputs.Processor.Menu;
		}

		private void CloseMenu()
		{
			_menu.DeleteIfValid();
			_menu = null;
		}

		public void QuitToTitle()
		{
			CloseMenu();
			Game.Screen.CloseMenu();
			Game.Core.SwitchToScreen(Game.Settings.SceneProvider.TitleScreen);
		}


		public string PageTitle(string page)
		{
			string[] parts = page.Split(':');
			switch (parts[0])
			{
			case "minigames":
				EnsureMinigames();
				return PagedLabel("Minigames", _minigames.Count, ArgInt(parts, 1));
			case "screens":
				return "Screens";
			case "tutorials":
				EnsureTutorials();
				return PagedLabel("Tutorials", _tutorials.Count, ArgInt(parts, 1));
			case "rooms":
				EnsureRooms();
				return PagedLabel("Rooms", _categories.Count, ArgInt(parts, 1));
			case "rooms_cat":
			{
				EnsureRooms();
				int ci = ArgInt(parts, 1);
				string name = (ci >= 0 && ci < _categories.Count) ? _categories[ci] : "?";
				int count = (ci >= 0 && ci < _categories.Count) ? _roomsByCategory[name].Count : 0;
				return PagedLabel(name, count, ArgInt(parts, 2));
			}
			case "room_spawn":
			{
				string room = parts.Length > 1 ? parts[1] : "?";
				int count = 1 + GetSpawnPoints(room).Count;
				return PagedLabel("Spawn: " + Pretty(room), count, ArgInt(parts, 2));
			}
			case "events":
				EnsureEventPacks();
				return PagedLabel("Events", _eventPacks.Count, ArgInt(parts, 1));
			case "events_pack":
			{
				EnsureEventPacks();
				int pi = ArgInt(parts, 1);
				int count = (pi >= 0 && pi < _eventPacks.Count) ? _eventPacks[pi].Value.Length : 0;
				string name = (pi >= 0 && pi < _eventPacks.Count) ? Pretty(_eventPacks[pi].Key) : "?";
				return PagedLabel("Events: " + name, count, ArgInt(parts, 2));
			}
			case "video":
				return "Video & Input";
			default:
				return "Debug Room";
			}
		}


		public List<IMenuEntry> BuildPage(string page, DebugMenuContainer menu)
		{
			List<IMenuEntry> entries = new List<IMenuEntry>();
			string[] parts = page.Split(':');
			switch (parts[0])
			{
			case "root":
				AddRoot(entries, menu);
				break;
			case "minigames":
				EnsureMinigames();
				BuildListPage(entries, menu, _minigames, "minigames", ArgInt(parts, 1), StartMinigame);
				break;
			case "screens":
				AddScreens(entries);
				break;
			case "tutorials":
				EnsureTutorials();
				BuildListPage(entries, menu, _tutorials, "tutorials", ArgInt(parts, 1), ShowTutorial);
				break;
			case "rooms":
				BuildRoomCategoryPage(entries, menu, ArgInt(parts, 1));
				break;
			case "rooms_cat":
				BuildRoomListPage(entries, menu, ArgInt(parts, 1), ArgInt(parts, 2));
				break;
			case "room_spawn":
				BuildRoomSpawnPage(entries, menu, parts, ArgInt(parts, 2));
				break;
			case "events":
				BuildEventIndexPage(entries, menu, ArgInt(parts, 1));
				break;
			case "events_pack":
				BuildEventPackPage(entries, menu, ArgInt(parts, 1), ArgInt(parts, 2));
				break;
			case "video":
				AddVideo(entries, menu);
				break;
			}
			return entries;
		}

		private void AddRoot(List<IMenuEntry> entries, DebugMenuContainer menu)
		{
			entries.Add(SubEntry("Minigames", menu, "minigames"));
			entries.Add(SubEntry("Screens", menu, "screens"));
			entries.Add(SubEntry("Tutorials", menu, "tutorials"));
			entries.Add(SubEntry("Rooms", menu, "rooms"));
			entries.Add(SubEntry("Events", menu, "events"));
			entries.Add(SubEntry("Video & Input", menu, "video"));
			entries.Add(Entry("Toggle FPS meter", () => Game.Screen.ToggleFpsMeter()));
			entries.Add(Entry("Dump event list to file", DumpEventList));
			entries.Add(Entry("Quit to title", QuitToTitle));
		}

		private void AddScreens(List<IMenuEntry> entries)
		{
			entries.Add(Entry("Title screen", () => ShowScreen(Game.Settings.SceneProvider.TitleScreen)));
			entries.Add(Entry("Logo screen", () => ShowScreen(Game.Settings.SceneProvider.FirstScreen)));
			entries.Add(Entry("Credits 1", () => ShowScreen(LoadScene("res://resources/nodes/paper_lily_demo/CreditsScreen1.tscn"))));
			entries.Add(Entry("Credits 2", () => ShowScreen(LoadScene("res://resources/nodes/paper_lily_demo/CreditsScreen2.tscn"))));
			entries.Add(Entry("Credits 3", () => ShowScreen(LoadScene("res://resources/nodes/paper_lily_demo/CreditsScreen3.tscn"))));
			entries.Add(Entry("Notebook (documents)", () => ShowScreen(LoadScene("res://resources/nodes/paper_lily_demo/DocumentsScreen.tscn"))));
			entries.Add(Entry("Message from the devs", () => ShowScreen(LoadScene("res://resources/nodes/paper_lily_demo/FinalNoteScreen.tscn"))));
			entries.Add(Entry("Death screen", () => ShowScreen(Game.Settings.SceneProvider.DeathScreen)));
		}

		private void AddVideo(List<IMenuEntry> entries, DebugMenuContainer menu)
		{
			entries.Add(Entry(ToggleLabel("Experimental fullscreen", Game.Settings.MobileFullscreen), () =>
			{
				Game.Settings.SetMobileFullscreen(!Game.Settings.MobileFullscreen);
				menu.Refresh();
			}));
			entries.Add(Entry(ToggleLabel("On-screen D-pad", Game.Settings.MobileDPad), () =>
			{
				Game.Settings.SetMobileDPad(!Game.Settings.MobileDPad);
				menu.Refresh();
			}));
			entries.Add(Entry(ToggleLabel("Fullscreen", Game.Settings.FullScreen), () =>
			{
				Game.Settings.SetFullScreen(!Game.Settings.FullScreen);
				menu.Refresh();
			}));
			entries.Add(Entry("Toggle FPS meter", () => Game.Screen.ToggleFpsMeter()));
		}


		private void BuildListPage(List<IMenuEntry> entries, DebugMenuContainer menu, List<string> items, string basePage, int pageNo, Action<string> action)
		{
			pageNo = Mathf.Clamp(pageNo, 0, PageCount(items.Count) - 1);
			int start = pageNo * ListPageSize;
			int end = Mathf.Min(start + ListPageSize, items.Count);
			for (int i = start; i < end; i++)
			{
				string item = items[i];
				entries.Add(Entry(Pretty(item), () => action(item)));
			}
			AddPager(entries, menu, basePage, pageNo, PageCount(items.Count));
		}

		private void BuildRoomCategoryPage(List<IMenuEntry> entries, DebugMenuContainer menu, int pageNo)
		{
			EnsureRooms();
			pageNo = Mathf.Clamp(pageNo, 0, PageCount(_categories.Count) - 1);
			int start = pageNo * ListPageSize;
			int end = Mathf.Min(start + ListPageSize, _categories.Count);
			for (int i = start; i < end; i++)
			{
				int index = i;
				string category = _categories[i];
				entries.Add(Entry(category + "  (" + _roomsByCategory[category].Count + ")", () => menu.Navigate("rooms_cat:" + index + ":0")));
			}
			AddPager(entries, menu, "rooms", pageNo, PageCount(_categories.Count));
		}

		private void BuildRoomListPage(List<IMenuEntry> entries, DebugMenuContainer menu, int categoryIndex, int pageNo)
		{
			EnsureRooms();
			if (categoryIndex < 0 || categoryIndex >= _categories.Count)
			{
				entries.Add(Entry("(invalid category)", () => { }));
				return;
			}
			List<string> rooms = _roomsByCategory[_categories[categoryIndex]];
			pageNo = Mathf.Clamp(pageNo, 0, PageCount(rooms.Count) - 1);
			int start = pageNo * ListPageSize;
			int end = Mathf.Min(start + ListPageSize, rooms.Count);
			for (int i = start; i < end; i++)
			{
				string room = rooms[i];
				entries.Add(Entry(Pretty(room), () => menu.Navigate("room_spawn:" + room + ":0")));
			}
			AddPager(entries, menu, "rooms_cat:" + categoryIndex, pageNo, PageCount(rooms.Count));
		}

		private void BuildRoomSpawnPage(List<IMenuEntry> entries, DebugMenuContainer menu, string[] parts, int pageNo)
		{
			if (parts.Length < 2 || parts[1].IsNullOrEmpty())
			{
				entries.Add(Entry("(invalid room)", () => { }));
				return;
			}
			string room = parts[1];
			List<string> points = GetSpawnPoints(room);

			int total = points.Count + 1;
			pageNo = Mathf.Clamp(pageNo, 0, PageCount(total) - 1);
			int start = pageNo * ListPageSize;
			int end = Mathf.Min(start + ListPageSize, total);
			for (int i = start; i < end; i++)
			{
				if (i == 0)
				{
					entries.Add(Entry("None (default position)", () => StartRoom(room, null)));
					continue;
				}
				string point = points[i - 1];
				entries.Add(Entry(Pretty(point), () => StartRoom(room, point)));
			}
			AddPager(entries, menu, "room_spawn:" + room, pageNo, PageCount(total));
		}

		private void BuildEventIndexPage(List<IMenuEntry> entries, DebugMenuContainer menu, int pageNo)
		{
			EnsureEventPacks();
			pageNo = Mathf.Clamp(pageNo, 0, PageCount(_eventPacks.Count) - 1);
			int start = pageNo * ListPageSize;
			int end = Mathf.Min(start + ListPageSize, _eventPacks.Count);
			for (int i = start; i < end; i++)
			{
				int index = i;
				string label = Pretty(_eventPacks[i].Key) + "  (" + _eventPacks[i].Value.Length + ")";
				entries.Add(Entry(label, () => menu.Navigate("events_pack:" + index + ":0")));
			}
			AddPager(entries, menu, "events", pageNo, PageCount(_eventPacks.Count));
		}

		private void BuildEventPackPage(List<IMenuEntry> entries, DebugMenuContainer menu, int packIndex, int pageNo)
		{
			EnsureEventPacks();
			if (packIndex < 0 || packIndex >= _eventPacks.Count)
			{
				entries.Add(Entry("(no events)", () => { }));
				return;
			}
			StoryPlayerEvent[] events = _eventPacks[packIndex].Value;
			pageNo = Mathf.Clamp(pageNo, 0, PageCount(events.Length) - 1);
			int start = pageNo * ListPageSize;
			int end = Mathf.Min(start + ListPageSize, events.Length);
			for (int i = start; i < end; i++)
			{
				StoryPlayerEvent evt = events[i];
				entries.Add(Entry(evt.Name, () => PlayEvent(evt)));
			}
			AddPager(entries, menu, "events_pack:" + packIndex, pageNo, PageCount(events.Length));
		}

		private static void AddPager(List<IMenuEntry> entries, DebugMenuContainer menu, string basePage, int pageNo, int pageCount)
		{
			if (pageCount <= 1)
			{
				return;
			}
			if (pageNo > 0)
			{
				int target = pageNo - 1;
				entries.Add(Entry("< Previous (" + (target + 1) + "/" + pageCount + ")", () => menu.Replace(basePage + ":" + target)));
			}
			if (pageNo < pageCount - 1)
			{
				int target = pageNo + 1;
				entries.Add(Entry("Next (" + (target + 1) + "/" + pageCount + ") >", () => menu.Replace(basePage + ":" + target)));
			}
		}


		public void StartMinigame(string id)
		{
			CloseMenu();
			_minigameStarted = false;
			_minigameWait = 0f;
			Game.Minigames.Start(id);
			_awaitingMinigame = true;
		}

		public void ShowScreen(PackedScene scene)
		{
			if (scene == null)
			{
				Log.Warn("Debug room: screen scene is null.");
				return;
			}
			CloseMenu();
			Game.Core.SwitchToScreen(scene);
		}

		public void ShowTutorial(string id)
		{
			CloseMenu();
			Injector.Get<ITutorialManager>().ShowTutorial(id);
			_awaitingTutorial = true;
		}

		public void StartRoom(string room, string point)
		{
			CloseMenu();
			Game.Core.StartGameFromRoom(room, point.IsNullOrEmpty() ? null : point, Vector2.Zero, "down");
		}

		public void PlayEvent(StoryPlayerEvent evt)
		{
			CloseMenu();
			Game.Screen.CloseMenu();
			Game.StoryPlayer.Play(evt);
			_awaitingEvent = true;
		}

		public void DumpEventList()
		{
			EnsureEventPacks();
			System.Text.StringBuilder builder = new System.Text.StringBuilder();
			foreach (KeyValuePair<string, StoryPlayerEvent[]> pack in _eventPacks)
			{
				builder.AppendLine("# " + pack.Key);
				foreach (StoryPlayerEvent evt in pack.Value)
				{
					builder.AppendLine(evt.Id);
				}
			}
			string content = builder.ToString();
			GDUtil.SaveTextFile(content, "user://events_dump.txt");
			try
			{
				if (GDUtil.FolderExists("/storage/emulated/0/.PaperLily/"))
				{
					GDUtil.SaveTextFile(content, "/storage/emulated/0/.PaperLily/events_dump.txt");
				}
			}
			catch (Exception e)
			{
				Log.Warn("Could not write event dump to shared storage: ", e.Message);
			}
			Log.Info("Debug room: dumped ", _eventPacks.Count, " event packs to user://events_dump.txt");
			Game.Audio.PlaySystemSound("res://assets/sfx/ui_objective.ogg");
		}


		private void EnsureMinigames()
		{
			_minigames ??= ScanResourceNames(MinigameRoot);
		}

		private void EnsureTutorials()
		{
			_tutorials ??= ScanResourceNames(TutorialRoot);
		}

		private void EnsureRooms()
		{
			if (_categories != null)
			{
				return;
			}
			_roomsByCategory = new Dictionary<string, List<string>>();
			foreach (string path in GDUtil.ListFilesInPath(RoomRoot, ".tscn"))
			{
				string name = path.Substring(path.LastIndexOf('/') + 1).StripSuffix(".tscn");
				if (name == "Debug_Room")
				{
					continue;
				}
				string category = CategoryOf(name);
				if (!_roomsByCategory.TryGetValue(category, out List<string> list))
				{
					list = new List<string>();
					_roomsByCategory[category] = list;
				}
				list.Add(name);
			}
			_categories = new List<string>(_roomsByCategory.Keys);
			_categories.Sort(StringComparer.OrdinalIgnoreCase);
			foreach (List<string> rooms in _roomsByCategory.Values)
			{
				rooms.Sort(StringComparer.OrdinalIgnoreCase);
			}
		}

		private void EnsureEventPacks()
		{
			if (_eventPacks != null)
			{
				return;
			}
			_eventPacks = new List<KeyValuePair<string, StoryPlayerEvent[]>>();
			try
			{
				IEventProvider provider = Injector.Get<IEventProvider>();
				FieldInfo field = provider.GetType().GetField("_events", BindingFlags.NonPublic | BindingFlags.Instance);
				if (field?.GetValue(provider) is Dictionary<string, StoryPlayerEvent[]> events)
				{
					foreach (KeyValuePair<string, StoryPlayerEvent[]> pack in events)
					{
						Array.Sort(pack.Value, (a, b) => string.CompareOrdinal(a.Name, b.Name));
						_eventPacks.Add(pack);
					}
					_eventPacks.Sort((a, b) => string.CompareOrdinal(a.Key, b.Key));
				}
			}
			catch (Exception e)
			{
				Log.Exception(e, "Debug room: failed to enumerate story events.");
			}
		}

		private List<string> GetSpawnPoints(string room)
		{
			if (_spawnPointCache.TryGetValue(room, out List<string> cached))
			{
				return cached;
			}
			List<string> points = new List<string>();
			PackedScene scene = GD.Load<PackedScene>("res://resources/nodes/rooms/" + room + ".tscn");
			if (scene != null)
			{
				SceneState state = scene.GetState();
				if (state != null)
				{
					for (int i = 0; i < state.GetNodeCount(); i++)
					{
						int propCount = state.GetNodePropertyCount(i);
						for (int p = 0; p < propCount; p++)
						{
							if (state.GetNodePropertyName(i, p) != "script")
							{
								continue;
							}
							if (state.GetNodePropertyValue(i, p) is Script script &&
								script.ResourcePath == "res://script/Nodes/SpawnPoint.cs")
							{
								points.Add(state.GetNodeName(i));
							}
						}
					}
				}
			}
			points.Sort(StringComparer.OrdinalIgnoreCase);
			_spawnPointCache[room] = points;
			return points;
		}


		private static List<string> ScanResourceNames(string folder)
		{
			List<string> names = new List<string>();
			foreach (string path in GDUtil.ListFilesInPath(folder, ".tres"))
			{
				names.Add(path.Substring(path.LastIndexOf('/') + 1).StripSuffix(".tres"));
			}
			names.Sort(StringComparer.OrdinalIgnoreCase);
			return names;
		}

		private static string CategoryOf(string room)
		{
			string[] parts = room.Split('_');
			if (parts.Length >= 2 && (parts[0] == "Ch1" || parts[0] == "Ch2" || parts[0] == "Ch3" || parts[0] == "Ch4" || parts[0] == "Ch5"))
			{
				return parts[1];
			}
			return (parts.Length > 0 && !parts[0].IsNullOrEmpty()) ? parts[0] : "Other";
		}

		private static int PageCount(int count)
		{
			return Mathf.Max(1, Mathf.CeilToInt((float)count / ListPageSize));
		}

		private static int ArgInt(string[] parts, int index, int fallback = 0)
		{
			return (parts.Length > index && int.TryParse(parts[index], out int value)) ? value : fallback;
		}

		private static string PagedLabel(string label, int count, int pageNo)
		{
			int pageCount = PageCount(count);
			if (pageCount <= 1)
			{
				return label;
			}
			int page = Mathf.Clamp(pageNo, 0, pageCount - 1);
			return label + " (" + (page + 1) + "/" + pageCount + ")";
		}

		private static PackedScene LoadScene(string path)
		{
			return GD.Load<PackedScene>(path);
		}

		private static string ToggleLabel(string label, bool value)
		{
			return label + ": " + (value ? "ON" : "OFF");
		}

		private static string Pretty(string id)
		{
			if (id.IsNullOrEmpty())
			{
				return "?";
			}
			return char.ToUpperInvariant(id[0]) + id.Substring(1).Replace('_', ' ');
		}

		private static SimpleMenuEntry Entry(string caption, Action action)
		{
			return new SimpleMenuEntry(caption, action, null);
		}

		private static SimpleMenuEntry SubEntry(string caption, DebugMenuContainer menu, string page)
		{
			return new SimpleMenuEntry(caption, () => menu.Navigate(page), null);
		}
	}
}
