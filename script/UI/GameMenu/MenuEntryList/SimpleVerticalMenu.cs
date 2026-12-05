using System;
using System.Collections.Generic;
using Godot;
using LacieEngine.Core;

namespace LacieEngine.UI
{
	public abstract class SimpleVerticalMenu : IMenuEntryList
	{
		protected List<ColorRect> _selectBgs;

		public IMenuEntryContainer Container { get; set; }

		public IMenuEntryList Parent { get; set; }

		public List<IMenuEntry> Entries { get; protected set; }

		public int Selection { get; set; }

		public Action OnBack { get; set; }

		public virtual Control DrawContent()
		{
			return UIUtil.CreateVerticalEntryList(Entries, out _selectBgs);
		}

		public virtual void HandleInput(InputEvent @event)
		{
			UIUtil.HandleVerticalNavigationInput(this, @event);
		}

		public bool TryHandleTouch(Vector2 position)
		{
			if (_selectBgs == null)
			{
				return false;
			}
			for (int i = 0; i < _selectBgs.Count && i < Entries.Count; i++)
			{
				if (_selectBgs[i].IsValid() && _selectBgs[i].GetGlobalRect().HasPoint(position))
				{
					if (Selection != i)
					{
						Game.Audio.PlaySystemSound("res://assets/sfx/ui_navigation.ogg");
					}
					Selection = i;
					HighlightSelection();
					Entries[i].Accept();
					return true;
				}
			}
			return false;
		}

		public virtual void HighlightSelection()
		{
			foreach (ColorRect selectBg in _selectBgs)
			{
				selectBg.Color = Colors.Transparent;
			}
			if (Selection > -1)
			{
				_selectBgs[Selection].Color = UIUtil.SelectionColor;
			}
		}

		public void Root()
		{
			Container.Clear();
			Container.AddToFrame(DrawContent());
			Container.Menu = this;
			ResetSelection();
		}

		public virtual void Back()
		{
			if (OnBack != null)
			{
				OnBack();
			}
			else
			{
				Parent?.Root();
			}
		}

		public void ResetSelection()
		{
			Selection = 0;
			HighlightSelection();
		}
	}
}
