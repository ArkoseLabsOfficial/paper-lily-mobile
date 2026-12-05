using System.Collections.Generic;
using Godot;

namespace LacieEngine.Mobile
{
	public class MobileWaterUpdater : Node
	{
		private readonly List<ShaderMaterial> _materials;

		private bool _diagnosed;

		public MobileWaterUpdater(List<ShaderMaterial> materials)
		{
			_materials = materials;
		}

		public override void _Process(float delta)
		{
			if (!_diagnosed)
			{
				_diagnosed = true;
				WaterShaderFix.DiagnoseOnce(_materials);
			}
			Transform2D cameraMatrix = GetViewport().CanvasTransform.AffineInverse();
			foreach (ShaderMaterial material in _materials)
			{
				material.SetShaderParam("camera_matrix", cameraMatrix);
				WaterShaderFix.BindTextures(material);
			}
		}
	}
}