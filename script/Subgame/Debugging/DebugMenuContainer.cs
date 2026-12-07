using System;
using System.Collections.Generic;
using Godot;
using LacieEngine.Core;
using LacieEngine.UI;

namespace LacieEngine.Subgame.Debugging
{
	public class DebugMenuContainer : Control, IMenuEntryContainer
	{
		private class DebugMenu : SimpleVerticalMenu
		{
			public DebugMenu(IMenuEntryContainer container, List<IMenuEntry> entries)
			{
				base.Container = container;
				base.Entries = entries;
			}
		}

		private readonly DebugRoom _room;

		private readonly List<string> _stack = new List<string>();

		private TitledMenuFrame _frame;

		public Frame Control { get; private set; }

		public IMenuEntryList Menu { get; set; }

		public Action OnClose { get; set; }

		public DebugMenuContainer(DebugRoom room)
		{
			_room = room;
		}

		public override void _EnterTree()
		{
			Name = "DebugMenu";
			SetAnchorsAndMarginsPreset(LayoutPreset.Wide);
			AddChild(UIUtil.CreateDarkenerOverlay());
			_frame = new TitledMenuFrame();
			_frame.MinimumSize = new Vector2(220f, 0f);
			Control = _frame;
			CenterContainer center = GDUtil.MakeNode<CenterContainer>("Center");
			center.SetAnchorsAndMarginsPreset(LayoutPreset.Wide);
			center.AddChild(_frame);
			AddChild(center);
			_stack.Add("root");
			Refresh();
		}

		public void Navigate(string page)
		{
			_stack.Add(page);
			Refresh();
		}

		public void Replace(string page)
		{
			_stack[_stack.Count - 1] = page;
			Refresh();
		}

		public void GoBack()
		{
			if (_stack.Count > 1)
			{
				_stack.RemoveAt(_stack.Count - 1);
				Refresh();
			}
			else
			{
				OnClose?.Invoke();
			}
		}

		public void Refresh()
		{
			string page = _stack[_stack.Count - 1];
			_frame.TitleText = _room.PageTitle(page);
			DebugMenu menu = new DebugMenu(this, _room.BuildPage(page, this));
			menu.OnBack = GoBack;
			menu.Root();
		}

		public override void _Input(InputEvent @event)
		{
			if (Menu == null)
			{
				return;
			}
			if (@event is InputEventScreenTouch touch && touch.Pressed)
			{
				(Menu as SimpleVerticalMenu)?.TryHandleTouch(touch.Position);
				return;
			}
			Menu.HandleInput(@event);
		}
	}
}
