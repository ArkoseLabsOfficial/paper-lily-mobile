using System;
using Godot;
using LacieEngine.API;
using LacieEngine.Core;

namespace LacieEngine.UI
{
	public class TitleScreen : Control, IMenuEntryContainer
	{
		[Export(PropertyHint.None, "")]
		public AudioStream Bgm;

		[GetNode("MenuContainer")]
		private Control nMenuContainer;

		[GetNode("InfoMargin/InfoVBox/VersionInfo")]
		private Label nVersionInfo;

		[GetNode("InfoMargin/InfoVBox/ExtraInfo")]
		private Label nExtraInfo;

		private static readonly Vector2 FrameSize = new Vector2(120f, 0f);

		private bool _layoutCaptured;

		private float _logoMarginLeft0;

		private float _logoMarginRight0;

		private float _menuMarginLeft0;

		private float _menuMarginRight0;

		public Frame Control { get; private set; }

		public IMenuEntryList Menu { get; set; }

		public Action OnClose { get; set; }

		public override void _EnterTree()
		{
			Menu = new TitleMenu(this);
		}

		public override void _Ready()
		{
			nVersionInfo.Text = "v" + Game.Settings.ProductVersion + (OS.IsDebugBuild() ? " Debug" : "") + " © " + Game.Settings.ProductCopyright;
			nExtraInfo.Text = Game.Language.GetTranslatorCredit();
			Control = Game.Settings.UiProvider.MakeDefaultFrame();
			Control.MinimumSize = FrameSize;
			Control.AddToFrame(Menu.DrawContent());
			nMenuContainer.AddChild(Control);
			CaptureDesignMargins();
			ApplyViewportComposition();
			GetTree().Root.Connect("size_changed", this, nameof(OnRootSizeChanged));
			Game.Audio.PlayBgm(Bgm);
			Game.Audio.StopAmbiance();
			Menu.ResetSelection();
		}

		public override void _Input(InputEvent @event)
		{
			Menu.HandleInput(@event);
		}

		public override void _Notification(int what)
		{
			if (what == NotificationResized && _layoutCaptured)
			{
				ApplyViewportComposition();
			}
		}

		public void OnRootSizeChanged()
		{
			ApplyViewportComposition();
		}

		private void CaptureDesignMargins()
		{
			if (_layoutCaptured)
			{
				return;
			}
			_layoutCaptured = true;
			Control logo = GetNodeOrNull<Control>("Logo");
			if (logo != null)
			{
				_logoMarginLeft0 = logo.MarginLeft;
				_logoMarginRight0 = logo.MarginRight;
			}
			_menuMarginLeft0 = nMenuContainer.MarginLeft;
			_menuMarginRight0 = nMenuContainer.MarginRight;
		}

		private void ApplyViewportComposition()
		{
			if (!_layoutCaptured)
			{
				return;
			}
			Vector2 renderBase = GDUtil.RenderBaseSize();
			float extra = (renderBase.x - Game.Settings.BaseResolution.x) / 2f;
			if (extra < 0f)
			{
				extra = 0f;
			}
			Control logo = GetNodeOrNull<Control>("Logo");
			if (logo == null)
			{
				return;
			}
			logo.MarginLeft = _logoMarginLeft0 + extra;
			logo.MarginRight = _logoMarginRight0 + extra;
			float logoWidth = renderBase.x + logo.MarginRight - logo.MarginLeft;
			float logoCenter = logo.MarginLeft + 0.5f * logoWidth * logo.RectScale.x;
			float menuHalfWidth = (_menuMarginRight0 - _menuMarginLeft0) / 2f;
			nMenuContainer.MarginLeft = logoCenter - menuHalfWidth;
			nMenuContainer.MarginRight = logoCenter + menuHalfWidth;
		}

		public void UpdateExtraInfo()
		{
			nExtraInfo.SetDefaultFontAndColor();
			nExtraInfo.Text = Game.Language.GetTranslatorCredit();
		}
	}
}
