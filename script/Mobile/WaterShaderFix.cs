using System.Collections.Generic;
using Godot;
using LacieEngine.Core;

namespace LacieEngine.Mobile
{
	internal static class WaterShaderFix
	{
		private const string DesktopShader = "res://resources/shader/sfx_water.gdshader";
		private const string DesktopSeamfixShader = "res://resources/shader/sfx_water_seamfix.gdshader";
		private const string MobileShader = "res://resources/shader/sfx_water_mobile.gdshader";
		private const string MobileSeamfixShader = "res://resources/shader/sfx_water_seamfix_mobile.gdshader";

		private static readonly string[] ShaderParams =
		{
			"water_color",
			"water_shine_color",
			"water_transparency",
			"manual_time_enabled",
			"manual_time",
			"water_flow_direction_rad",
			"water_flow_speed",
			"water_chaos_speed",
			"water_still",
			"sparkle_amount",
			"sparkle_speed",
			"fps_limit",
			"blob_noise",
			"sparkle_texture",
			"random_noise",
			"cel_scale",
			"camera_matrix",
		};

		private static readonly Dictionary<string, string> TextureDefaults = new Dictionary<string, string>
		{
			{ "blob_noise", "res://assets/sprite/common/sfx/noise_2.png" },
			{ "sparkle_texture", "res://assets/sprite/common/sfx/water_sparkle.png" },
			{ "random_noise", "res://assets/sprite/common/sfx/noise_1.png" },
			{ "cel_scale", "res://assets/sprite/common/sfx/water_cel_scale.png" },
		};

		private static readonly Dictionary<string, Texture> TextureCache = new Dictionary<string, Texture>();

		private static bool diagnosed;

		public static bool Apply(ShaderMaterial material)
		{
			if (material == null)
			{
				return false;
			}
			string shaderPath = material.Shader?.ResourcePath;
			string targetPath = null;
			if (shaderPath == DesktopShader)
			{
				targetPath = MobileShader;
			}
			else if (shaderPath == DesktopSeamfixShader)
			{
				targetPath = MobileSeamfixShader;
			}
			if (targetPath == null)
			{
				return false;
			}

			Dictionary<string, object> saved = new Dictionary<string, object>();
			foreach (string name in ShaderParams)
			{
				saved[name] = material.GetShaderParam(name);
			}

			material.Shader = GD.Load<Shader>(targetPath);

			foreach (KeyValuePair<string, object> pair in saved)
			{
				material.SetShaderParam(pair.Key, pair.Value);
			}

			BindTextures(material);

			if (material.GetShaderParam("camera_matrix") == null)
			{
				material.SetShaderParam("camera_matrix", Transform2D.Identity);
			}
			return true;
		}

		public static void BindTextures(ShaderMaterial material)
		{
			if (material == null)
			{
				return;
			}
			foreach (KeyValuePair<string, string> pair in TextureDefaults)
			{
				material.SetShaderParam(pair.Key, DefaultTexture(pair.Key));
			}
		}

		public static void DiagnoseOnce(IEnumerable<ShaderMaterial> materials)
		{
			if (diagnosed)
			{
				return;
			}
			diagnosed = true;
			int index = 0;
			foreach (ShaderMaterial material in materials)
			{
				index++;
				if (material == null)
				{
					Log.Info("[WATERDIAG] ", index, " material=null");
					continue;
				}
				Log.Info("[WATERDIAG] ", index,
					" shader=", material.Shader?.ResourcePath,
					" water_color=", material.GetShaderParam("water_color"),
					" shine=", material.GetShaderParam("water_shine_color"),
					" transparency=", material.GetShaderParam("water_transparency"),
					" mobile=", material.GetShaderParam("mobile"),
					" coord_mode=", material.GetShaderParam("coord_mode"));
				foreach (KeyValuePair<string, string> pair in TextureDefaults)
				{
					object value = material.GetShaderParam(pair.Key);
					string info = "null";
					if (value is Texture texture)
					{
						info = $"path={texture.ResourcePath} size={texture.GetSize()}";
						Image img = texture.GetData();
						if (img != null && img.GetWidth() > 0 && img.GetHeight() > 0)
						{
							int x0 = Mathf.Min(10, img.GetWidth() - 1);
							int x1 = Mathf.Min(100, img.GetWidth() - 1);
							int y1 = img.GetHeight() > 1 ? 1 : 0;
							img.Lock();
							info += $" px10={img.GetPixel(x0, 0)} px100={img.GetPixel(x1, y1)}";
							img.Unlock();
						}
						else
						{
							info += " img=null";
						}
					}
					else if (value != null)
					{
						info = value.GetType().FullName + " " + value;
					}
					Log.Info("[WATERDIAG] ", index, " ", pair.Key, " ", info);
				}
			}
		}

		private static Texture DefaultTexture(string name)
		{
			if (!TextureCache.TryGetValue(name, out Texture texture) || texture == null)
			{
				texture = GD.Load<Texture>(TextureDefaults[name]);
				TextureCache[name] = texture;
			}
			return texture;
		}
	}
}