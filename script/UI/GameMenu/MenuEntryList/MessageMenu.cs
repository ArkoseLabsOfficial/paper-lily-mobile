using System.Collections.Generic;

namespace LacieEngine.UI
{
	public class MessageMenu : SimpleVerticalMenu
	{
		public MessageMenu(IMenuEntryContainer container)
		{
			Container = container;
			Entries = new List<IMenuEntry>();
			Entries.Add(new BackMenuEntry("system.common.ok", this));
		}
	}
}
