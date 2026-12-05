using Godot;
using LacieEngine.Core;

namespace LacieEngine.UI
{
	public class FullScreenOverlay : ColorRect
	{
		public override void _Ready()
		{
			SetAnchorsAndMarginsPreset(LayoutPreset.Wide);
			UpdateSize();
			if (IsInsideTree())
			{
				GetTree().Root.Connect("size_changed", this, nameof(UpdateSize));
			}
		}

		public void UpdateSize()
		{
			Vector2 size = GDUtil.RenderBaseSize();
			if (RectMinSize != size)
			{
				RectMinSize = size;
			}
		}
	}
}
