using System;
using System.Collections.Generic;
using LacieEngine.Core;

namespace LacieEngine.UI
{
	public class AreYouSureMenu : SimpleVerticalMenu
	{
		private Action _yesAction;

		public AreYouSureMenu(Action yesAction, IMenuEntryContainer container)
		{
			Container = container;
			_yesAction = yesAction;
			Entries = new List<IMenuEntry>();
			Entries.Add(new SimpleMenuEntry("system.common.yes", () =>
			{
				Yes();
			}, this));
			Entries.Add(new SimpleMenuEntry("system.common.no", () =>
			{
				No();
			}, this));
		}

		private void Yes()
		{
			Game.Audio.PlaySystemSound("res://assets/sfx/ui_start.ogg");
			_yesAction();
			base.Back();
		}

		private void No()
		{
			Game.Audio.PlaySystemSound("res://assets/sfx/ui_navigation2.ogg");
			base.Back();
		}
	}
}
