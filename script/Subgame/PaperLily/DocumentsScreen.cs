using System.Collections.Generic;
using Godot;
using LacieEngine.API;
using LacieEngine.Core;
using LacieEngine.UI;

namespace LacieEngine.Rooms
{
	public class DocumentsScreen : Control
	{
		[GetNode("Center")]
		private Control nContainer;

		private SimpleChoicesMenuContainer _menu;

		public override void _Ready()
		{
			Game.InputProcessor = Inputs.Processor.None;
			List<IMenuEntry> options = new List<IMenuEntry>();
			foreach (IItem item in Game.Items.GetOwnedItems())
			{
				if (item.Tags.Contains("document"))
				{
					options.Add(new SimpleMenuEntry(item.Name, () =>
					{
						ExecuteEvent(item.Event);
					}, null));
				}
			}
			SimpleChoicesMenuContainer documentsMenu = new SimpleChoicesMenuContainer(options);
			documentsMenu.OnClose = () =>
			{
				Close();
			};
			_menu = documentsMenu;
			nContainer.AddChild(documentsMenu);
			Game.InputProcessor = Inputs.Processor.Menu;
		}

		private static readonly string[] CloseInputs = new string[2] { "input_menu", "input_cancel" };

		public override void _Input(InputEvent @event)
		{
			if (@event is InputEventScreenTouch touch && touch.Pressed && _menu != null)
			{
				(_menu.Menu as SimpleVerticalMenu)?.TryHandleTouch(touch.Position);
				return;
			}
			if (_menu != null && Inputs.Handle(@event, Inputs.Processor.Menu, CloseInputs) == Inputs.Menu)
			{
				Close();
			}
		}

		private void ExecuteEvent(string @event)
		{
			this.Delete();
			Game.Events.PlayEvent(@event);
		}

		private void Close()
		{
			this.Delete();
			Game.Core.AssignInputProcessor();
		}
	}
}
