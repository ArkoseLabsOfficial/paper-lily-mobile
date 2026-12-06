using LacieEngine.Core;

namespace LacieEngine.Settings
{
	public class MobileDPadSetting : Setting<bool>
	{
		public MobileDPadSetting()
		{
			Name = "system.settings.mobile_dpad";
			Path = "lacie_engine/input/mobile_dpad";
			Value = Game.Settings.MobileDPad;
		}

		public override string ValueLabel()
		{
			return Value ? "system.common.yes" : "system.common.no";
		}

		public override void Increment()
		{
			Value = !Value;
		}

		public override void Decrement()
		{
			Value = !Value;
		}

		public override void Apply()
		{
			Game.Settings.SetMobileDPad(Value);
		}
	}
}
