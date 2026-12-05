using System.Collections.Generic;
using Godot;
using LacieEngine.API;
using LacieEngine.Core;

namespace LacieEngine.UI
{
	public class DeathScreen : Control
	{
		[GetNode("MenuContainer")]
		private Control nMenuContainer;

		private SimpleChoicesMenuContainer _retryMenu;

		public override void _Ready()
		{
			ShowMenu();
		}

		public async void ShowMenu()
		{
			await DrkieUtil.DelaySeconds(1.0);
			SimpleChoicesMenuContainer retryMenu = new SimpleChoicesMenuContainer(new List<IMenuEntry>
			{
				new SimpleMenuEntry(Game.Language.GetCaption("system.screen.death.retry"), Retry, null),
				new SimpleMenuEntry(Game.Language.GetCaption("system.screen.death.giveup"), GiveUp, null)
			});
			_retryMenu = retryMenu;
			nMenuContainer.AddChild(retryMenu);
			Game.InputProcessor = Inputs.Processor.Menu;
		}

		public override void _Input(InputEvent @event)
		{
			if (@event is InputEventScreenTouch touch && touch.Pressed && _retryMenu != null)
			{
				(_retryMenu.Menu as SimpleVerticalMenu)?.TryHandleTouch(touch.Position);
			}
		}

		public void Retry()
		{
			if (SaveFileInformation.CanLoadRetrySave())
			{
				Game.InputProcessor = Inputs.Processor.None;
				Game.Core.StartGameFromSave("retrysave");
			}
			else
			{
				Game.Audio.PlaySystemSound("res://assets/sfx/ui_bad.ogg");
			}
		}

		public void GiveUp()
		{
			GameState.Delete("retrysave");
			Game.Core.SwitchToScreen(Game.Settings.SceneProvider.TitleScreen);
		}
	}
}
