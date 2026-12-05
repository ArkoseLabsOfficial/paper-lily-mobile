using System;

namespace LacieEngine.Settings
{
	internal class ShowSkipOnDeathSetting : Setting<bool>
	{
		private static readonly Lazy<ShowSkipOnDeathSetting> _lazyInstance = new Lazy<ShowSkipOnDeathSetting>(() => new ShowSkipOnDeathSetting());

		public static ShowSkipOnDeathSetting Instance => _lazyInstance.Value;

		private ShowSkipOnDeathSetting()
		{
			Name = "system.settings.game.showskipoption";
			Path = "lacie_engine/game/show_skip_option";
			Value = ReadValue();
		}

		public override string ValueLabel()
		{
			if (!Value)
			{
				return "system.common.no";
			}
			return "system.common.yes";
		}

		public override void Decrement()
		{
			Value = !Value;
		}

		public override void Increment()
		{
			Value = !Value;
		}

		public override void Apply()
		{
		}
	}
}
