using LacieEngine.Core;

namespace LacieEngine.Settings
{
	internal class VolumeSystemSetting : Setting<decimal>
	{
		private const decimal Max = 1m;

		private const decimal Min = 0m;

		private const decimal Step = 0.05m;

		private decimal value;

		public VolumeSystemSetting()
		{
			Name = "system.settings.volume.system";
			OwnSound = true;
			value = Game.Settings.VolumeSystem;
		}

		public override string ValueLabel()
		{
			return (int)(value * 100m) + "%";
		}

		public override void Decrement()
		{
			value -= 0.05m;
			if (value < 0m)
			{
				value = 0m;
			}
		}

		public override void Increment()
		{
			value += 0.05m;
			if (value > 1m)
			{
				value = 1m;
			}
		}

		public override void Apply()
		{
			Game.Settings.SetVolumeSystem(value);
			Game.Audio.PlaySystemSound("res://assets/sfx/ui_navigation.ogg");
		}
	}
}
