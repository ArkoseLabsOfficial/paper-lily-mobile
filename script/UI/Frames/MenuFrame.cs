using Godot;
using LacieEngine.Core;

namespace LacieEngine.UI
{
	public class MenuFrame : Frame
	{
		private const string PatchTexture = "res://assets/img/ui/frame_menu_2.png";

		private const string BgMaskTexture = "res://assets/img/ui/frame_menu_2_mask.png";

		private const int PatchMargin = 50;

		private const int DefaultContentMarginX = 25;

		private const int DefaultContentMarginY = 15;

		private const float ScaleFactor = 0.25f;

		private static readonly Color BgModulate = UIUtil.MenuBgColor;

		public MenuFrame()
		{
			Name = "MenuFrame";
			ContentMarginLeft = 25;
			ContentMarginTop = 15;
			ContentMarginRight = 25;
			ContentMarginBottom = 15;
		}

		public override void _EnterTree()
		{
			SpecialNinePatch frame = GDUtil.MakeNode<SpecialNinePatch>("FrameTexture");
			frame.Texture = GD.Load<Texture>("res://assets/img/ui/frame_menu_2.png");
			frame.BgTexture = GD.Load<Texture>("res://assets/sprite/common/white.png");
			frame.BgMaskTexture = GD.Load<Texture>("res://assets/img/ui/frame_menu_2_mask.png");
			frame.PatchMarginLeft = 50;
			frame.PatchMarginTop = 50;
			frame.PatchMarginRight = 50;
			frame.PatchMarginBottom = 50;
			frame.ScaleFactor = 0.25f;
			frame.RectMinSize = MinimumSize;
			frame.BgModulate = BgModulate;
			if (DecorBgTexture != null)
			{
				frame.DecorBgTexture = GD.Load<Texture>(DecorBgTexture);
			}
			frame.DecorBgAlignment = DecorBgAlignment;
			AddChild(frame);
			Container.SetContainerMarginLeft(ContentMarginLeft);
			Container.SetContainerMarginTop(ContentMarginTop);
			Container.SetContainerMarginRight(ContentMarginRight);
			Container.SetContainerMarginBottom(ContentMarginBottom);
			AddChild(Container);
		}
	}
}
