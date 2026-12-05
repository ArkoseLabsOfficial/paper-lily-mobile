using System.Collections.Generic;
using Godot;
using LacieEngine.API;
using LacieEngine.Core;

namespace LacieEngine.UI
{
	public class QuitMenu : SimpleVerticalMenu
	{
		public QuitMenu(IMenuEntryContainer container)
		{
			Container = container;
			Entries = new List<IMenuEntry>();
			if (OS.IsDebugBuild() && Game.Settings.HasDebugRoom)
			{
				Entries.Add(new SimpleMenuEntry("system.menu.quit.debugroom", () =>
				{
					GoToDebugRoom();
				}, this));
			}
			Entries.Add(new SimpleMenuEntry("system.menu.quit.mainmenu", () =>
			{
				QuitToTitle();
			}, this));
			Entries.Add(new SimpleMenuEntry("system.menu.quit.desktop", () =>
			{
				QuitToDesktop();
			}, this));
		}

		private void GoToDebugRoom()
		{
			Game.Audio.PlaySystemSound("res://assets/sfx/ui_start.ogg");
			AreYouSureContainer areYouSure = new AreYouSureContainer();
			areYouSure.OnYes = () =>
			{
				Game.Core.StartGameFromRoom(Game.Settings.DebugRoom, null, Vector2.Zero, "down");
			};
			areYouSure.OnClose = () =>
			{
				areYouSure.Delete();
			};
			areYouSure.Text = "system.menu.quit.areyousure";
			Game.Screen.AddToLayer(IScreenManager.Layer.Screen, areYouSure);
		}

		private void QuitToTitle()
		{
			Game.Audio.PlaySystemSound("res://assets/sfx/ui_start.ogg");
			AreYouSureContainer areYouSure = new AreYouSureContainer();
			areYouSure.OnYes = () =>
			{
				ReallyQuitToTitle();
			};
			areYouSure.OnClose = () =>
			{
				areYouSure.Delete();
			};
			areYouSure.Text = "system.menu.quit.areyousure";
			Game.Screen.AddToLayer(IScreenManager.Layer.Screen, areYouSure);
		}

		private void ReallyQuitToTitle()
		{
			GameState.Delete("retrysave");
			Game.Core.SwitchToScreen(Game.Settings.SceneProvider.TitleScreen);
		}

		private void QuitToDesktop()
		{
			Game.Audio.PlaySystemSound("res://assets/sfx/ui_start.ogg");
			AreYouSureContainer areYouSure = new AreYouSureContainer();
			areYouSure.OnYes = () =>
			{
				ReallyQuitToDesktop();
			};
			areYouSure.OnClose = () =>
			{
				areYouSure.Delete();
			};
			areYouSure.Text = "system.menu.quit.areyousure";
			Game.Screen.AddToLayer(IScreenManager.Layer.Screen, areYouSure);
		}

		private void ReallyQuitToDesktop()
		{
			GameState.Delete("retrysave");
			Game.Tree.Quit();
		}
	}
}
