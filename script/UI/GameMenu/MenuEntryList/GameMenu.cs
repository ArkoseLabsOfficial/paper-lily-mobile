using System.Collections.Generic;
using Godot;
using LacieEngine.API;
using LacieEngine.Core;

namespace LacieEngine.UI
{
	public class GameMenu : SimpleVerticalMenu
	{
		private Control _submenuContainer;

		private Control _openContainer;

		public GameMenu(Control submenuContainer, IMenuEntryContainer container)
		{
			Container = container;
			Entries = new List<IMenuEntry>();
			Entries.Add(new SimpleMenuEntry("system.menu.inventory", () =>
			{
				Inventory();
			}, this));
			Entries.Add(new SimpleMenuEntry("system.menu.objectives", () =>
			{
				Objectives();
			}, this));
			Entries.Add(new SimpleMenuEntry("system.menu.settings", () =>
			{
				Settings();
			}, this));
			Entries.Add(new SimpleMenuEntry("system.menu.load", () =>
			{
				Load();
			}, this));
			Entries.Add(new SimpleMenuEntry("system.menu.quit", () =>
			{
				Quit();
			}, this));
			_submenuContainer = submenuContainer;
		}

		public void Settings()
		{
			Game.Audio.PlaySystemSound("res://assets/sfx/ui_start.ogg");
			IngameSettingsMenuContainer container = new IngameSettingsMenuContainer();
			container.OnClose = () =>
			{
				Close();
			};
			_submenuContainer.AddChild(container);
			_openContainer = container;
		}

		public void Load()
		{
			Game.Audio.PlaySystemSound("res://assets/sfx/ui_start.ogg");
			LoadMenuContainer container = new LoadMenuContainer();
			container.OnClose = () =>
			{
				Close();
			};
			_submenuContainer.AddChild(container);
			_openContainer = container;
		}

		public void Inventory()
		{
			Game.Audio.PlaySystemSound("res://assets/sfx/ui_start.ogg");
			InventoryMenuContainer container = new InventoryMenuContainer();
			container.OnClose = () =>
			{
				Close();
			};
			_submenuContainer.AddChild(container);
			_openContainer = container;
		}

		public void Objectives()
		{
			Game.Audio.PlaySystemSound("res://assets/sfx/ui_start.ogg");
			ObjectivesMenuContainer container = new ObjectivesMenuContainer();
			container.OnClose = () =>
			{
				Close();
			};
			_submenuContainer.AddChild(container);
			_openContainer = container;
		}

		public void Quit()
		{
			Game.Audio.PlaySystemSound("res://assets/sfx/ui_start.ogg");
			QuitMenuContainer container = new QuitMenuContainer();
			container.OnClose = () =>
			{
				Close();
			};
			Game.Screen.AddToLayer(IScreenManager.Layer.Screen, container);
			_openContainer = container;
		}

		public void Close()
		{
			_openContainer.Delete();
			_openContainer = null;
		}
	}
}
