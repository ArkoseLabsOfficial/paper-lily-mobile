using LacieEngine.Core;

namespace LacieEngine.Settings
{
	internal class VolumeTextSetting : Setting<decimal>
	{
		private const decimal Max = 1m;

		private const decimal Min = 0m;

		private const decimal Step = 0.05m;

		private decimal value;

		public VolumeTextSetting()
		{
			Name = "system.settings.volume.text";
			OwnSound = true;
			value = Game.Settings.VolumeText;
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
			Game.Settings.SetVolumeText(value);
			Game.Audio.PlayTextBeepSound();
		}
	}
}
