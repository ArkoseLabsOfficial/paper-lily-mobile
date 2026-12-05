using LacieEngine.Core;

namespace LacieEngine.Settings
{
	public class ExperimentalFullscreenSetting : Setting<bool>
	{
		public ExperimentalFullscreenSetting()
		{
			Name = "system.settings.fullscreen_mobile";
			Path = "lacie_engine/video/mobile_fullscreen";
			Value = Game.Settings.MobileFullscreen;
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
			Game.Settings.SetMobileFullscreen(Value);
		}
	}
}
