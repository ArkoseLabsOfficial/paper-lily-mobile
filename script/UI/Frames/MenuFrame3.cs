using Godot;
using LacieEngine.Core;

namespace LacieEngine.UI
{
	public class MenuFrame3 : Frame
	{
		private const string PatchTexture = "res://assets/img/ui/frame_menu_3.png";

		private const string BgMaskTexture = "res://assets/img/ui/frame_menu_2_mask.png";

		private const int PatchMargin = 50;

		private const int DefaultContentMargin = 10;

		private const float ScaleFactor = 0.25f;

		private static readonly Color BgModulate = UIUtil.MenuBgColor;

		public MenuFrame3()
		{
			ContentMarginLeft = 10;
			ContentMarginTop = 10;
			ContentMarginRight = 10;
			ContentMarginBottom = 10;
		}

		public override void _EnterTree()
		{
			SpecialNinePatch frame = GDUtil.MakeNode<SpecialNinePatch>("FrameTexture");
			frame.Texture = GD.Load<Texture>("res://assets/img/ui/frame_menu_3.png");
			frame.BgTexture = GD.Load<Texture>("res://assets/sprite/common/white.png");
			frame.BgMaskTexture = GD.Load<Texture>("res://assets/img/ui/frame_menu_2_mask.png");
			frame.PatchMarginLeft = 50;
			frame.PatchMarginTop = 50;
			frame.PatchMarginRight = 50;
			frame.PatchMarginBottom = 50;
			frame.ScaleFactor = 0.25f;
			frame.RectMinSize = MinimumSize;
			frame.BgModulate = BgModulate;
			AddChild(frame);
			Container.SetContainerMarginLeft(ContentMarginLeft);
			Container.SetContainerMarginTop(ContentMarginTop);
			Container.SetContainerMarginRight(ContentMarginRight);
			Container.SetContainerMarginBottom(ContentMarginBottom);
			AddChild(Container);
		}
	}
}
