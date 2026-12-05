using System;

namespace LacieEngine.Settings
{
	internal class TranslationExtraEnabledSetting : Setting<bool>
	{
		private static readonly Lazy<TranslationExtraEnabledSetting> _lazyInstance = new Lazy<TranslationExtraEnabledSetting>(() => new TranslationExtraEnabledSetting());

		public static TranslationExtraEnabledSetting Instance => _lazyInstance.Value;

		private TranslationExtraEnabledSetting()
		{
			Path = "lacie_engine/core/translation_extra_enabled";
			Value = ReadValue();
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
