using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using LacieEngine.API;
using LacieEngine.Mobile;
using LacieEngine.Settings;
using LacieEngine.UI;

namespace LacieEngine.Core
{
	public class Initializer : Node
	{
		public override void _Ready()
		{
			Log.Info("Initializing Lacie Engine...");
			System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
			CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
			CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;
			CallDeferred("Init");
		}

		public void Init()
		{
			Injector.Init();
			Log.Init();
			Log.Info("Dependency injector initialized!");
			TranslationServer.SetLocale(ProjectSettings.GetSetting("lacie_engine/core/translation_base_locale") as string);
			if (OS.HasFeature("mobile"))
			{
				Log.Info("Mobile build: translations are embedded in the app.");
			}
			else if (OS.HasFeature("editor"))
			{
				LoadExternalPacks("res://pack/");
			}
			else
			{
				LoadExternalPacks(OS.GetExecutablePath().GetBaseDir() + "/pack/");
			}
			foreach (string filename2 in GDUtil.ListFilesInPath("res://definitions/config/", ".cfg"))
			{
				Log.Debug("Processing external settings: ", filename2);
				ConfigFile configFile = new ConfigFile();
				configFile.Load(filename2);
				string[] sections = configFile.GetSections();
				foreach (string section in sections)
				{
					string[] sectionKeys = configFile.GetSectionKeys(section);
					foreach (string key in sectionKeys)
					{
						ProjectSettings.SetSetting(section + "/" + key, configFile.GetValue(section, key));
					}
				}
			}
			VisualServer.SetDefaultClearColor(Colors.Black);
			SettingsManager settings = new SettingsManager();
			settings.LoadSettings();
			if (OS.IsDebugBuild())
			{
				OS.SetWindowTitle(settings.ProductName + " v" + settings.ProductVersion);
			}
			else
			{
				OS.SetWindowTitle(settings.ProductName);
			}
			new Game(settings, GetTree());
			Log.Info("Initializing main screen...");
			Injector.Get<IScreenManager>().Init();
			PerformLoading();
		}

		private async void PerformLoading()
		{
			try
			{
				await GDUtil.DelayOneFrame();
				await Game.Screen.ShowLoadingScreenInstantly();
				await LoadingProc();
				await GDUtil.DelayOneFrame();
				await Game.Screen.HideLoadingScreen();
				if (OS.HasFeature("mobile"))
				{
					Log.Info("Enabling mobile touch controls...");
					Game.Root.AddChild(new MobileControlsLayer());
				}
				Log.Info(Game.Settings.ProductName, " ", Game.Settings.ProductVersion, ", Game start!");
				if (Game.Language.GetAvailableLanguages().Count > 1 && Game.Settings.TranslationSelected.IsNullOrEmpty())
				{
					ShowLanguageSelection();
				}
				else
				{
					ShowFirstScreen();
				}
			}
			catch (Exception exception)
			{
				Log.Exception(exception, "An error occurred while showing the first screen.");
			}
			this.Delete();
		}

		private async Task LoadingProc()
		{
			try
			{
				await RunLoadingStep("initializing the platform layer", () =>
				{
					Injector.Get<IPlatformInitializer>().Init();
					return Task.CompletedTask;
				});
				await RunLoadingStep("initializing the memory manager", () =>
				{
					Game.Memory.Init();
					return Task.CompletedTask;
				});
				await GDUtil.DelayOneFrame();
				if (OS.HasFeature("mobile"))
				{
					Log.Info("Mobile build: skipping system preload.");
					await RunLoadingStep("applying the mobile water shaders", ApplyMobileShaderQuality);
					await RunLoadingStep("preparing the save folder", () =>
					{
						GDUtil.EnsureFolderExists(GDUtil.SaveDirectory);
						return Task.CompletedTask;
					});
				}
				else
				{
					SystemPreload();
				}
				await GDUtil.DelayOneFrame();
				await RunLoadingStep("initializing inputs", () =>
				{
					Inputs.Init();
					return Task.CompletedTask;
				});
				await GDUtil.DelayOneFrame();
				await RunLoadingStep("initializing the persistent state", () =>
				{
					Game.Core.InitPersistentState();
					return Task.CompletedTask;
				});
				await GDUtil.DelayOneFrame();
				Log.Info("Initializing modules...");
				foreach (IModule module in Injector.GetAll<IModule>())
				{
					await RunLoadingStep("initializing the module " + module.GetType().Name, async () =>
					{
						if (module is IAsyncModule asyncModule)
						{
							await asyncModule.InitAsync();
						}
						else
						{
							module.Init();
						}
					});
					await GDUtil.DelayOneFrame();
				}
				Log.Info("Modules initialized!");
				await GDUtil.DelayOneFrame();
				Log.Info("Initializing language...");
				await RunLoadingStep("loading the language", () =>
				{
					Game.Language.LoadLanguage(Game.Settings.TranslationSelected);
					return Task.CompletedTask;
				});
				await GDUtil.DelayOneFrame();
				await RunLoadingStep("applying the settings", () =>
				{
					Game.Settings.ApplyAll();
					return Task.CompletedTask;
				});
			}
			catch (Exception exception)
			{
				Log.Exception(exception, "An error occurred while initializing the game.");
			}
		}

		private static async Task RunLoadingStep(string description, Func<Task> step)
		{
			try
			{
				await step();
			}
			catch (Exception exception)
			{
				Log.Exception(exception, "An error occurred while " + description + ".");
			}
		}

		private static void LoadExternalPacks(string packPath)
		{
			List<string> list = GDUtil.ListFilesInPath(packPath, null, ".pck", fullPath: false);
			list.Sort();
			foreach (string filename in list)
			{
				Log.Info("Loading PCK file: ", filename);
				ProjectSettings.LoadResourcePack(packPath + filename);
			}
		}

		private static async Task ApplyMobileShaderQuality()
		{
			foreach (string materialPath in GDUtil.ListFilesInPath("res://resources/material/", ".tres"))
			{
				if (!materialPath.ToLower().Contains("water"))
				{
					continue;
				}
				ShaderMaterial material = GD.Load<ShaderMaterial>(materialPath);
				if (material == null)
				{
					continue;
				}
				if (WaterShaderFix.Apply(material))
				{
					await GDUtil.DelayOneFrame();
				}
			}
		}

		private void SystemPreload()
		{
			Log.Info("Loading fonts...");
			foreach (string filename in GDUtil.ListFilesInPath("res://resources/font/", ".tres"))
			{
				Game.Memory.SystemCache(filename);
			}
			Log.Info("Loading materials...");
			foreach (string filename2 in GDUtil.ListFilesInPath("res://resources/material/", ".tres"))
			{
				Game.Memory.SystemCache(filename2);
			}
			Log.Info("Loading graphics...");
			foreach (string filename3 in GDUtil.ListFilesInPath("res://assets/img/ui/", ".png"))
			{
				Game.Memory.SystemCache(filename3);
			}
			foreach (string filename4 in GDUtil.ListFilesInPath("res://assets/img/ui/input/", ".png"))
			{
				Game.Memory.SystemCache(filename4);
			}
			Log.Info("Loading sounds...");
			foreach (string filename5 in GDUtil.ListFilesInPath("res://assets/sfx/", "ui_", ".ogg"))
			{
				Game.Memory.SystemCache(filename5);
			}
			Log.Info("Loading animations...");
			foreach (string filename6 in GDUtil.ListFilesInPath("res://resources/animation/", ".tres"))
			{
				Game.Memory.SystemCache(filename6);
			}
			Log.Info("Loading system nodes...");
			Game.Memory.SystemCache("res://resources/nodes/common/Player.tscn");
			Game.Memory.SystemCache("res://resources/nodes/common/PlayerSidescroller.tscn");
			Game.Memory.SystemCache("res://resources/nodes/common/StoryPlayer.tscn");
		}

		private static void ShowLanguageSelection()
		{
			Game.Settings.SetTranslationLocale(Game.Settings.TranslationBaseLocale);
			TitleLanguageMenuContainer languageSelector = GDUtil.MakeNode<TitleLanguageMenuContainer>("LanguageSelector");
			languageSelector.OnClose = () =>
			{
				ShowFirstScreen();
			};
			Game.Screen.AddToLayer(IScreenManager.Layer.Screen, languageSelector);
			languageSelector.Menu.ResetSelection();
			Game.InputProcessor = Inputs.Processor.Menu;
		}

		private static void ShowFirstScreen()
		{
			if (OS.IsDebugBuild() && Game.Settings.DebugQuickstartOn)
			{
				Game.Core.StartGameFromRoom(Game.Settings.DebugQuickstartRoom.IsNullOrEmpty() ? Game.Settings.DebugRoom : Game.Settings.DebugQuickstartRoom, Game.Settings.DebugQuickstartPoint.IsNullOrEmpty() ? null : Game.Settings.DebugQuickstartPoint, Vector2.Zero, null);
			}
			else
			{
				PackedScene firstScreen = Game.Settings.SceneProvider.FirstScreen;
				if (firstScreen == null)
				{
					Log.Error("SceneProvider.FirstScreen is null; cannot open the title screen.");
					return;
				}
				Game.Core.SwitchToScreen(firstScreen);
			}
		}
	}
}
