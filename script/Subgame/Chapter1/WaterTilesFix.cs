using Godot;
using LacieEngine.Core;

namespace LacieEngine.Subgame.Chapter1
{
	[Tool]
	public class WaterTilesFix : TileMap
	{
		public override void _Process(float _)
		{
			if (Material is ShaderMaterial shader)
			{
				shader.SetShaderParam("camera_matrix", GetViewport().CanvasTransform.AffineInverse());
			}
		}
	}
}
