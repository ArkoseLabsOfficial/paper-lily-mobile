using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using LacieEngine.API;
using LacieEngine.Core;
using LacieEngine.UI;
using Newtonsoft.Json.Linq;

namespace LacieEngine.Mobile
{
	public static class MobileData
	{
		public static Vector2 VectorFromData(JToken value, Vector2 fallback)
		{
			if (value is JArray array && array.Count >= 2)
			{
				return new Vector2(array[0].Value<float>(), array[1].Value<float>());
			}
			return fallback;
		}

		public static float ScaleFromData(JObject data)
		{
			JToken value = data?["scale"];
			if (value is JArray array && array.Count > 0)
			{
				return array[0].Value<float>();
			}
			if (value != null && (value.Type == JTokenType.Integer || value.Type == JTokenType.Float))
			{
				return value.Value<float>();
			}
			return 1f;
		}

		public static string IdToString(JToken value)
		{
			if (value == null || value.Type == JTokenType.Null)
			{
				return "";
			}
			return value.ToString();
		}

		public static List<string> IdArray(JToken value)
		{
			List<string> result = new List<string>();
			if (value is JArray array)
			{
				foreach (JToken item in array)
				{
					result.Add(item.ToString());
				}
			}
			else if (value != null && value.Type != JTokenType.Null)
			{
				result.Add(value.ToString());
			}
			return result;
		}

		public static Color ParseColor(JToken value)
		{
			if (value == null || value.Type == JTokenType.Null)
			{
				return Colors.White;
			}
			string text = value.ToString().Trim();
			if (text.StartsWith("0x") || text.StartsWith("0X"))
			{
				text = text.Substring(2);
			}
			else if (text.StartsWith("#"))
			{
				text = text.Substring(1);
			}
			if (text.Length == 8 && IsHex(text))
			{
				byte a = Convert.ToByte(text.Substring(0, 2), 16);
				byte r = Convert.ToByte(text.Substring(2, 2), 16);
				byte g = Convert.ToByte(text.Substring(4, 2), 16);
				byte b = Convert.ToByte(text.Substring(6, 2), 16);
				return new Color(r / 255f, g / 255f, b / 255f, a / 255f);
			}
			if (text.Length == 6 && IsHex(text))
			{
				byte r = Convert.ToByte(text.Substring(0, 2), 16);
				byte g = Convert.ToByte(text.Substring(2, 2), 16);
				byte b = Convert.ToByte(text.Substring(4, 2), 16);
				return new Color(r / 255f, g / 255f, b / 255f, 1f);
			}
			return Colors.White;
		}

		private static bool IsHex(string text)
		{
			foreach (char c in text)
			{
				bool ok = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
				if (!ok)
				{
					return false;
				}
			}
			return text.Length > 0;
		}

		public static ImageTexture MakeHintTexture(int width, int height, Color color, float alpha)
		{
			int w = Mathf.Max(width, 1);
			int h = Mathf.Max(height, 1);
			Image image = new Image();
			image.Create(w, h, false, Image.Format.Rgba8);
			image.Fill(new Color(color.r, color.g, color.b, 0.25f * alpha));
			Color border = new Color(color.r, color.g, color.b, alpha);
			for (int x = 0; x < w; x++)
			{
				image.SetPixel(x, 0, border);
				image.SetPixel(x, h - 1, border);
			}
			for (int y = 0; y < h; y++)
			{
				image.SetPixel(0, y, border);
				image.SetPixel(w - 1, y, border);
			}
			ImageTexture texture = new ImageTexture();
			texture.CreateFromImage(image);
			return texture;
		}

		public static Rect2 FindSparrowFrame(string xml, string frameName)
		{
			RegEx tagRegex = new RegEx();
			tagRegex.Compile("<SubTexture\\s+([^>]*?)/?>");
			foreach (RegExMatch found in tagRegex.SearchAll(xml))
			{
				Dictionary<string, string> attributes = ParseAttributes(found.GetString(1));
				if (!attributes.TryGetValue("name", out string name) || name != frameName)
				{
					continue;
				}
				float x = FloatAttribute(attributes, "x");
				float y = FloatAttribute(attributes, "y");
				float w = FloatAttribute(attributes, "width");
				float h = FloatAttribute(attributes, "height");
				return new Rect2(x, y, w, h);
			}
			return new Rect2();
		}

		public static Dictionary<string, string> ParseAttributes(string text)
		{
			Dictionary<string, string> result = new Dictionary<string, string>();
			RegEx attrRegex = new RegEx();
			attrRegex.Compile("([A-Za-z0-9_]+)\\s*=\\s*\"([^\"]*)\"");
			foreach (RegExMatch found in attrRegex.SearchAll(text))
			{
				result[found.GetString(1)] = found.GetString(2);
			}
			return result;
		}

		private static float FloatAttribute(Dictionary<string, string> attributes, string key)
		{
			if (attributes.TryGetValue(key, out string value))
			{
				float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed);
				return parsed;
			}
			return 0f;
		}
	}

	public abstract class MobileInputHandler : Node2D
	{
		public string JsonName = "";
		public List<string> ActiveIDs = new List<string>();
		public List<string> LastActiveIDs = new List<string>();
		public List<int> IgnoredPointers = new List<int>();
		public bool Disabled;
		public bool DisableBright;
		public bool ShowBounds;
		public Vector2 SubOffset = Vector2.Zero;
		public float SubScale = 1f;
		public List<Rect2> DeadZones = new List<Rect2>();
		public Sprite BaseGraphic;
		public Sprite SubGraphic;
		public List<Rect2> HitboxRects = new List<Rect2>();
		public List<Polygon2D> HitboxVisuals = new List<Polygon2D>();
		public Color BaseColor = Colors.White;
		public Color SubColor = Colors.White;
		public int CurrentPointerID = -1;
		public bool WasPressed;

		protected Vector2 _baseSize = Vector2.One;
		protected MobileControls _manager;

		public void EnsureGraphics()
		{
			if (BaseGraphic != null)
			{
				return;
			}
			BaseGraphic = new Sprite { Name = "Base", Centered = false };
			AddChild(BaseGraphic);
			SubGraphic = new Sprite { Name = "Sub", Centered = false };
			AddChild(SubGraphic);
		}

		public virtual void Setup(JObject data)
		{
			EnsureGraphics();
			JsonName = MobileData.IdToString(data["name"]);
			if (!string.IsNullOrEmpty(JsonName))
			{
				Name = JsonName;
			}
			ShowBounds = data["showbounds"]?.Value<bool>() ?? false;
			Position = AdjustForViewport(MobileData.VectorFromData(data["position"], Vector2.Zero));
		}

		public static Vector2 CanvasSize()
		{
			return GDUtil.RenderBaseSize();
		}

		public static Vector2 AdjustForViewport(Vector2 design)
		{
			Vector2 baseRes = Game.Settings.BaseResolution;
			Vector2 canvas = CanvasSize();
			float x = design.x;
			if (design.x > baseRes.x * 0.4f)
			{
				x = canvas.x - (baseRes.x - design.x);
			}
			float y = design.y;
			if (design.y > baseRes.y * 0.5f)
			{
				y = canvas.y - (baseRes.y - design.y);
			}
			return new Vector2(x, y);
		}

		public void SetManager(MobileControls manager)
		{
			_manager = manager;
		}

		public MobileControls GetManager()
		{
			return _manager;
		}

		public void CaptureIgnoredPointers()
		{
			IgnoredPointers.Clear();
			if (_manager == null)
			{
				return;
			}
			foreach (int id in _manager.GetActivePointerIDs())
			{
				IgnoredPointers.Add(id);
			}
		}

		public void Tick()
		{
			if (Disabled)
			{
				return;
			}
			PruneIgnoredPointers();
			List<string> previous = LastActiveIDs;
			LastActiveIDs = ActiveIDs;
			ActiveIDs = previous;
			ActiveIDs.Clear();
			UpdateInputs();
		}

		public abstract void UpdateInputs();

		public bool CheckOverlap(Rect2 rect)
		{
			if (_manager == null)
			{
				return false;
			}
			foreach (MobileControls.PointerEntry entry in _manager.GetPointerEntries())
			{
				if (!entry.Pressed || IgnoredPointers.Contains(entry.Id) || InDeadZone(entry.Position))
				{
					continue;
				}
				if (rect.HasPoint(entry.Position - Position))
				{
					CurrentPointerID = entry.Id;
					return true;
				}
			}
			return false;
		}

		public virtual void ResetInputs()
		{
			ActiveIDs.Clear();
			LastActiveIDs.Clear();
			CurrentPointerID = -1;
			WasPressed = false;
			ApplyGraphicColors(1f);
			CenterSubGraphic();
			for (int i = 0; i < HitboxVisuals.Count; i++)
			{
				UpdateBoundBrightness(i, false);
			}
		}

		public void ApplyBrightness(bool isPressed)
		{
			if (DisableBright || WasPressed == isPressed)
			{
				return;
			}
			WasPressed = isPressed;
			ApplyGraphicColors(isPressed ? 0.7f : 1f);
		}

		public Rect2 BaseRect()
		{
			return new Rect2(Vector2.Zero, _baseSize);
		}

		public void CenterSubGraphic()
		{
			if (SubGraphic == null || BaseGraphic == null)
			{
				return;
			}
			if (SubGraphic.Texture == null)
			{
				SubGraphic.Visible = false;
				return;
			}
			SubGraphic.Visible = true;
			SubGraphic.Position = (BaseRect().Size - SpriteSize(SubGraphic)) * 0.5f + SubOffset;
		}

		public void CreateBoundHitbox(Rect2 rect)
		{
			HitboxRects.Add(rect);
			Polygon2D visual = new Polygon2D { Name = "Bound" + HitboxVisuals.Count };
			visual.Polygon = new Vector2[]
			{
				rect.Position,
				rect.Position + new Vector2(rect.Size.x, 0f),
				rect.Position + rect.Size,
				rect.Position + new Vector2(0f, rect.Size.y)
			};
			visual.Color = new Color(1f, 1f, 1f, 0.4f);
			visual.Visible = ShowBounds;
			AddChild(visual);
			HitboxVisuals.Add(visual);
		}

		public void UpdateBoundBrightness(int index, bool isPressed)
		{
			if (!ShowBounds || index < 0 || index >= HitboxVisuals.Count)
			{
				return;
			}
			Polygon2D visual = HitboxVisuals[index];
			if (visual != null)
			{
				visual.Color = isPressed ? new Color(0f, 1f, 0f, 0.8f) : new Color(1f, 1f, 1f, 0.4f);
			}
		}

		public void LoadElementGraphics(string gName, string sName, string sheet, List<string> paths, string hexColor, float scaleValue, string sHexColor = "")
		{
			EnsureGraphics();
			if (!string.IsNullOrEmpty(gName))
			{
				Texture baseTexture = LoadSheetFrame(gName, sheet, paths) ?? ResolveImage(gName, paths);
				BaseGraphic.Texture = baseTexture;
			}
			if (!string.IsNullOrEmpty(sName))
			{
				Texture subTexture = LoadSheetFrame(sName, sheet, paths) ?? ResolveImage(sName, paths);
				SubGraphic.Texture = subTexture;
				SubGraphic.Visible = subTexture != null;
			}
			else
			{
				SubGraphic.Visible = false;
			}
			BaseGraphic.Scale = new Vector2(scaleValue, scaleValue);
			SubGraphic.Scale = new Vector2(scaleValue * SubScale, scaleValue * SubScale);
			_baseSize = SpriteSize(BaseGraphic);
			BaseColor = MobileData.ParseColor(hexColor);
			SubColor = MobileData.ParseColor(sHexColor);
			ApplyGraphicColors(1f);
			CenterSubGraphic();
			WasPressed = false;
		}

		public (string Texture, string Color) ParseSubGraphic(JObject data)
		{
			string texture = "";
			string color = "";
			JToken sub = data["subgraphic"];
			if (sub == null || sub.Type == JTokenType.Null)
			{
				return (texture, color);
			}
			if (sub.Type == JTokenType.String)
			{
				return (sub.ToString(), color);
			}
			if (sub is JObject subData)
			{
				texture = MobileData.IdToString(subData["texture"]);
				JToken subColor = subData["color"];
				if (subColor != null && subColor.Type != JTokenType.Null)
				{
					color = subColor.ToString();
				}
				SubOffset = MobileData.VectorFromData(subData["position"], SubOffset);
				JToken subScale = subData["scale"];
				if (subScale != null && subScale.Type != JTokenType.Null)
				{
					SubScale = subScale.Value<float>();
				}
			}
			return (texture, color);
		}

		private void PruneIgnoredPointers()
		{
			if (_manager == null || IgnoredPointers.Count == 0)
			{
				return;
			}
			foreach (int id in new List<int>(IgnoredPointers))
			{
				if (id == -2)
				{
					if (!_manager.IsMousePressed())
					{
						IgnoredPointers.Remove(id);
					}
				}
				else if (!_manager.HasPointer(id))
				{
					IgnoredPointers.Remove(id);
				}
			}
		}

		protected bool InDeadZone(Vector2 point)
		{
			foreach (Rect2 zone in DeadZones)
			{
				if (zone.HasPoint(point))
				{
					return true;
				}
			}
			return false;
		}

		private void ApplyGraphicColors(float multiplier)
		{
			if (BaseGraphic != null)
			{
				BaseGraphic.Modulate = new Color(BaseColor.r * multiplier, BaseColor.g * multiplier, BaseColor.b * multiplier, BaseColor.a);
			}
			if (SubGraphic != null && SubGraphic.Visible)
			{
				SubGraphic.Modulate = new Color(SubColor.r * multiplier, SubColor.g * multiplier, SubColor.b * multiplier, SubColor.a);
			}
		}

		private static Vector2 SpriteSize(Sprite sprite)
		{
			if (sprite == null || sprite.Texture == null)
			{
				return Vector2.Zero;
			}
			return sprite.Texture.GetSize() * sprite.Scale.Abs();
		}

		private static Texture ResolveImage(string imageName, List<string> paths)
		{
			foreach (string path in paths)
			{
				if (string.IsNullOrEmpty(path))
				{
					continue;
				}
				Texture texture = GD.Load<Texture>(path + "/" + imageName + ".png");
				if (texture != null)
				{
					return texture;
				}
				texture = GD.Load<Texture>(path + "/" + imageName);
				if (texture != null)
				{
					return texture;
				}
			}
			return null;
		}

		private static Texture LoadSheetFrame(string frameName, string sheet, List<string> paths)
		{
			if (string.IsNullOrEmpty(sheet))
			{
				return null;
			}
			foreach (string path in paths)
			{
				if (string.IsNullOrEmpty(path))
				{
					continue;
				}
				string xmlPath = path + "/" + sheet + ".xml";
				string pngPath = path + "/" + sheet + ".png";
				if (!GDUtil.FileExists(xmlPath) || !GDUtil.FileExists(pngPath))
				{
					continue;
				}
				Rect2 region = MobileData.FindSparrowFrame(GDUtil.ReadTextFile(xmlPath), frameName);
				if (region.Size.x <= 0f || region.Size.y <= 0f)
				{
					continue;
				}
				Texture atlas = GD.Load<Texture>(pngPath);
				if (atlas == null)
				{
					continue;
				}
				return new AtlasTexture { Atlas = atlas, Region = region };
			}
			return null;
		}
	}

	public class MobileButton : MobileInputHandler
	{
		public string ControlID = "";

		public override void Setup(JObject data)
		{
			base.Setup(data);
			ControlID = MobileData.IdToString(data["id"]);
			(string texture, string color) = ParseSubGraphic(data);
			LoadElementGraphics(
				MobileData.IdToString(data["texture"]),
				texture,
				MobileData.IdToString(data["spritesheet"]),
				MobileControlConfig.GraphicsPathsFor(MobileControlConfig.KindButton),
				MobileData.IdToString(data["color"]),
				MobileData.ScaleFromData(data),
				color);
		}

		public override void UpdateInputs()
		{
			bool isPressed = CheckOverlap(BaseRect());
			if (isPressed)
			{
				ActiveIDs.Add(ControlID);
			}
			ApplyBrightness(isPressed);
		}
	}

	public class MobileDPad : MobileInputHandler
	{
		public List<string> ControlIDs = new List<string>();

		public override void Setup(JObject data)
		{
			base.Setup(data);
			ControlIDs = MobileData.IdArray(data["id"]);
			(string texture, string color) = ParseSubGraphic(data);
			LoadElementGraphics(
				MobileData.IdToString(data["texture"]),
				texture,
				MobileData.IdToString(data["spritesheet"]),
				MobileControlConfig.GraphicsPathsFor(MobileControlConfig.KindDPad),
				MobileData.IdToString(data["color"]),
				MobileData.ScaleFromData(data),
				color);
			BuildHitboxes(data["offset"], data["hitbox"]);
		}

		public override void UpdateInputs()
		{
			bool anyPressed = false;
			for (int i = 0; i < HitboxRects.Count; i++)
			{
				bool isPressed = CheckOverlap(HitboxRects[i]);
				if (isPressed)
				{
					if (i < ControlIDs.Count)
					{
						ActiveIDs.Add(ControlIDs[i]);
					}
					anyPressed = true;
				}
				UpdateBoundBrightness(i, isPressed);
			}
			ApplyBrightness(anyPressed);
		}

		private void BuildHitboxes(JToken offsetsValue, JToken sizesValue)
		{
			if (!(offsetsValue is JArray offsets) || !(sizesValue is JArray sizes))
			{
				return;
			}
			Vector2 baseMiddle = BaseRect().Size * 0.5f;
			int count = Mathf.Min(ControlIDs.Count, Mathf.Min(offsets.Count, sizes.Count));
			for (int i = 0; i < count; i++)
			{
				Vector2 offset = MobileData.VectorFromData(offsets[i], Vector2.Zero);
				Vector2 size = MobileData.VectorFromData(sizes[i], Vector2.Zero);
				CreateBoundHitbox(new Rect2(baseMiddle + offset - size * 0.5f, size));
			}
		}
	}

	public class MobileJoystick : MobileInputHandler
	{
		public List<string> ControlIDs = new List<string>();
		public float MaxRadius = 50f;

		private Rect2 _touchZoneRect = new Rect2();

		public override void Setup(JObject data)
		{
			base.Setup(data);
			ControlIDs = MobileData.IdArray(data["id"]);
			float scaleValue = MobileData.ScaleFromData(data);
			MaxRadius = (data["radius"]?.Value<float>() ?? MaxRadius) * scaleValue;
			(string texture, string color) = ParseSubGraphic(data);
			LoadElementGraphics(
				MobileData.IdToString(data["texture"]),
				texture,
				MobileData.IdToString(data["spritesheet"]),
				MobileControlConfig.GraphicsPathsFor(MobileControlConfig.KindJoystick),
				MobileData.IdToString(data["color"]),
				scaleValue,
				color);
			BuildTouchZone(data, scaleValue);
			BuildHitboxes(data["offset"], data["hitbox"]);
		}

		public override void UpdateInputs()
		{
			Vector2 baseMiddle = BaseRect().Size * 0.5f;
			List<MobileControls.PointerEntry> entries = _manager.GetPointerEntries();
			bool blockedByDeadZone = false;
			foreach (MobileControls.PointerEntry entry in entries)
			{
				if (InDeadZone(entry.Position))
				{
					blockedByDeadZone = true;
					break;
				}
			}

			if (CurrentPointerID == -1 && !blockedByDeadZone)
			{
				foreach (MobileControls.PointerEntry entry in entries)
				{
					if (!entry.Pressed || IgnoredPointers.Contains(entry.Id))
					{
						continue;
					}
					if (entry.JustPressed && (IsPointerInZone(entry.Position) || PointerHitsHitboxes(entry.Position)))
					{
						CurrentPointerID = entry.Id;
						break;
					}
				}
			}

			bool isTouching = false;
			Vector2 touchPoint = baseMiddle;
			if (CurrentPointerID != -1 && !blockedByDeadZone)
			{
				bool found = false;
				foreach (MobileControls.PointerEntry entry in entries)
				{
					if (entry.Id != CurrentPointerID)
					{
						continue;
					}
					if (entry.Pressed)
					{
						isTouching = true;
						touchPoint = entry.Position;
						found = true;
					}
					break;
				}
				if (!found)
				{
					CurrentPointerID = -1;
				}
			}

			if (blockedByDeadZone)
			{
				isTouching = false;
				CurrentPointerID = -1;
			}

			if (isTouching)
			{
				DragNub(touchPoint);
				ReportDirections();
			}
			else
			{
				CenterSubGraphic();
				ApplyBrightness(false);
				for (int i = 0; i < HitboxVisuals.Count; i++)
				{
					UpdateBoundBrightness(i, false);
				}
			}
		}

		public override void ResetInputs()
		{
			base.ResetInputs();
			CurrentPointerID = -1;
		}

		private void DragNub(Vector2 point)
		{
			Vector2 baseMiddle = BaseRect().Size * 0.5f;
			Vector2 delta = point - (Position + baseMiddle);
			if (delta.Length() > MaxRadius)
			{
				delta = delta.Normalized() * MaxRadius;
			}
			SubGraphic.Position = baseMiddle + delta - SubSize() * 0.5f + SubOffset;
		}

		private void ReportDirections()
		{
			bool anyPressed = false;
			for (int i = 0; i < HitboxRects.Count; i++)
			{
				bool isPressed = CheckOverlap(HitboxRects[i]);
				if (isPressed)
				{
					if (i < ControlIDs.Count)
					{
						ActiveIDs.Add(ControlIDs[i]);
					}
					anyPressed = true;
				}
				UpdateBoundBrightness(i, isPressed);
			}
			ApplyBrightness(anyPressed);
		}

		private void BuildTouchZone(JObject data, float scaleValue)
		{
			JToken border = data["border"];
			if (!(border is JArray borderArray) || borderArray.Count < 2)
			{
				_touchZoneRect = BaseRect();
				return;
			}
			Vector2 baseMiddle = BaseRect().Size * 0.5f;
			Vector2 size = new Vector2(borderArray[0].Value<float>() * scaleValue, borderArray[1].Value<float>() * scaleValue);
			_touchZoneRect = new Rect2(baseMiddle - size * 0.5f, size);
			if (data["showborder"]?.Value<bool>() ?? false)
			{
				Polygon2D visual = new Polygon2D { Name = "TouchZone" };
				visual.Polygon = new Vector2[]
				{
					_touchZoneRect.Position,
					_touchZoneRect.Position + new Vector2(_touchZoneRect.Size.x, 0f),
					_touchZoneRect.Position + _touchZoneRect.Size,
					_touchZoneRect.Position + new Vector2(0f, _touchZoneRect.Size.y)
				};
				visual.Color = new Color(1f, 1f, 1f, 0.15f);
				AddChild(visual);
				MoveChild(visual, 0);
			}
		}

		private void BuildHitboxes(JToken offsetsValue, JToken sizesValue)
		{
			if (!(offsetsValue is JArray offsets) || !(sizesValue is JArray sizes))
			{
				return;
			}
			Vector2 baseMiddle = BaseRect().Size * 0.5f;
			int count = Mathf.Min(ControlIDs.Count, Mathf.Min(offsets.Count, sizes.Count));
			for (int i = 0; i < count; i++)
			{
				Vector2 offset = MobileData.VectorFromData(offsets[i], Vector2.Zero);
				Vector2 size = MobileData.VectorFromData(sizes[i], Vector2.Zero);
				CreateBoundHitbox(new Rect2(baseMiddle + offset - size * 0.5f, size));
			}
		}

		private bool IsPointerInZone(Vector2 point)
		{
			return _touchZoneRect.HasPoint(point - Position);
		}

		private bool PointerHitsHitboxes(Vector2 point)
		{
			Vector2 localPoint = point - Position;
			foreach (Rect2 rect in HitboxRects)
			{
				if (rect.HasPoint(localPoint))
				{
					return true;
				}
			}
			return false;
		}

		private Vector2 SubSize()
		{
			if (SubGraphic == null || SubGraphic.Texture == null)
			{
				return Vector2.Zero;
			}
			return SubGraphic.Texture.GetSize() * SubGraphic.Scale.Abs();
		}
	}

	public class MobileHitbox : MobileInputHandler
	{
		public string ControlID = "";
		public float ShowAlpha = 1f;

		public override void Setup(JObject data)
		{
			base.Setup(data);
			ControlID = MobileData.IdToString(data["id"]);
			int width = 0;
			int height = 0;
			if (IsInsideTree())
			{
				Vector2 viewportSize = GetViewport().GetVisibleRect().Size;
				width = (int)(viewportSize.x / 4f);
				height = (int)viewportSize.y;
			}
			if (data["scale"] is JArray scaleArray && scaleArray.Count >= 2)
			{
				width = (int)scaleArray[0].Value<float>();
				height = (int)scaleArray[1].Value<float>();
			}
			Color color = MobileData.ParseColor(data["color"]);
			BaseGraphic.Texture = MobileData.MakeHintTexture(width, height, color, ShowAlpha);
			BaseGraphic.Centered = false;
			BaseGraphic.Visible = false;
			SubGraphic.Visible = false;
			_baseSize = new Vector2(width, height);
			DisableBright = true;
		}

		public override void UpdateInputs()
		{
			DisableBright = true;
			bool isPressed = CheckOverlap(BaseRect());
			if (isPressed)
			{
				ActiveIDs.Add(ControlID);
			}
			BaseGraphic.Visible = isPressed;
		}
	}

	public class MobileControls : Node2D
	{
		public class PointerEntry
		{
			public int Id;
			public Vector2 Position;
			public bool Pressed;
			public bool JustPressed;
		}

		public List<MobileInputHandler> Controls = new List<MobileInputHandler>();
		public List<MobileButton> Buttons = new List<MobileButton>();
		public List<MobileDPad> Dpads = new List<MobileDPad>();
		public List<MobileJoystick> Joysticks = new List<MobileJoystick>();
		public List<MobileHitbox> Hitboxes = new List<MobileHitbox>();

		private readonly Dictionary<int, Vector2> _touches = new Dictionary<int, Vector2>();
		private readonly List<int> _touchJustPressed = new List<int>();
		private readonly List<PointerEntry> _pointerEntries = new List<PointerEntry>();
		private readonly List<PointerEntry> _pointerEntriesPool = new List<PointerEntry>();
		private readonly List<int> _activePointerIds = new List<int>();
		private readonly HashSet<string> _currentActions = new HashSet<string>();
		private readonly List<string> _releaseBuffer = new List<string>();
		private readonly HashSet<string> _pressedActions = new HashSet<string>();
		private bool _mousePressed;
		private bool _prevMousePressed;
		private bool _mouseJustPressed;
		private Vector2 _mousePosition;

		public override void _Ready()
		{
			MobileControlConfig.Init();
		}

		public override void _Process(float delta)
		{
			if (Engine.IsEditorHint())
			{
				return;
			}
			_mouseJustPressed = _mousePressed && !_prevMousePressed;
			_prevMousePressed = _mousePressed;
			RefreshPointerEntries();
			foreach (MobileInputHandler control in Controls)
			{
				if (control != null && IsInstanceValid(control))
				{
					control.Tick();
				}
			}
			SyncInputActions();
			_touchJustPressed.Clear();
		}

		public override void _Input(InputEvent @event)
		{
			if (Engine.IsEditorHint())
			{
				return;
			}
			if (@event is InputEventScreenTouch touch)
			{
				if (touch.Pressed)
				{
					if (!_touches.ContainsKey(touch.Index))
					{
						_touchJustPressed.Add(touch.Index);
					}
					_touches[touch.Index] = LocalEventPosition(touch);
				}
				else
				{
					_touches.Remove(touch.Index);
				}
			}
			else if (@event is InputEventScreenDrag drag)
			{
				_touches[drag.Index] = LocalEventPosition(drag);
			}
			else if (@event is InputEventMouseMotion motion)
			{
				_mousePosition = LocalEventPosition(motion);
			}
			else if (@event is InputEventMouseButton mouseButton && mouseButton.ButtonIndex == (int)ButtonList.Left)
			{
				_mousePressed = mouseButton.Pressed;
				_mousePosition = LocalEventPosition(mouseButton);
			}
		}

		public void AddButton(string name)
		{
			if (Buttons.Count > 0)
			{
				RemoveButton();
			}
			JObject definition = DefinitionFor(MobileControlConfig.Buttons, name);
			if (definition?["buttons"] is JArray array)
			{
				foreach (JToken data in array)
				{
					if (data is JObject obj)
					{
						MobileButton button = new MobileButton();
						AddControl(button, obj);
						Buttons.Add(button);
					}
				}
			}
		}

		public void AddDPad(string name)
		{
			if (Dpads.Count > 0)
			{
				RemoveDPad();
			}
			JObject definition = DefinitionFor(MobileControlConfig.Dpads, name);
			if (definition?["dpads"] is JArray array)
			{
				foreach (JToken data in array)
				{
					if (data is JObject obj)
					{
						MobileDPad dpad = new MobileDPad();
						AddControl(dpad, obj);
						Dpads.Add(dpad);
					}
				}
			}
		}

		public void AddJoyStick(string name)
		{
			if (Joysticks.Count > 0)
			{
				RemoveJoyStick();
			}
			JObject definition = DefinitionFor(MobileControlConfig.Joysticks, name);
			if (definition?["joysticks"] is JArray array)
			{
				foreach (JToken data in array)
				{
					if (data is JObject obj)
					{
						MobileJoystick joystick = new MobileJoystick();
						AddControl(joystick, obj);
						Joysticks.Add(joystick);
					}
				}
			}
		}

		public void AddHitbox(string name)
		{
			if (Hitboxes.Count > 0)
			{
				RemoveHitbox();
			}
			JObject definition = DefinitionFor(MobileControlConfig.Hitboxes, name);
			if (definition?["hitboxes"] is JArray array)
			{
				foreach (JToken data in array)
				{
					if (data is JObject obj)
					{
						MobileHitbox hitbox = new MobileHitbox();
						AddControl(hitbox, obj);
						Hitboxes.Add(hitbox);
					}
				}
			}
		}

		public void RemoveButton()
		{
			foreach (MobileButton button in Buttons)
			{
				Controls.Remove(button);
				RemoveControl(button);
			}
			Buttons.Clear();
		}

		public void RemoveDPad()
		{
			foreach (MobileDPad dpad in Dpads)
			{
				Controls.Remove(dpad);
				RemoveControl(dpad);
			}
			Dpads.Clear();
		}

		public void RemoveJoyStick()
		{
			foreach (MobileJoystick joystick in Joysticks)
			{
				Controls.Remove(joystick);
				RemoveControl(joystick);
			}
			Joysticks.Clear();
		}

		public void RemoveHitbox()
		{
			foreach (MobileHitbox hitbox in Hitboxes)
			{
				Controls.Remove(hitbox);
				RemoveControl(hitbox);
			}
			Hitboxes.Clear();
		}

		public void ClearControls()
		{
			RemoveButton();
			RemoveDPad();
			RemoveJoyStick();
			RemoveHitbox();
			ResetAllInputs();
		}

		public void ResetAllInputs()
		{
			foreach (MobileInputHandler control in Controls)
			{
				if (control != null && IsInstanceValid(control))
				{
					control.ResetInputs();
				}
			}
			foreach (string id in new List<string>(_pressedActions))
			{
				ReleaseAction(id);
			}
			_pressedActions.Clear();
		}

		public List<PointerEntry> GetPointerEntries()
		{
			return _pointerEntries;
		}

		public List<int> GetActivePointerIDs()
		{
			List<int> ids = _activePointerIds;
			ids.Clear();
			foreach (int id in _touches.Keys)
			{
				ids.Add(id);
			}
			if (_mousePressed)
			{
				ids.Add(-2);
			}
			return ids;
		}

		public bool HasPointer(int id)
		{
			return id == -2 ? _mousePressed : _touches.ContainsKey(id);
		}

		public bool IsMousePressed()
		{
			return _mousePressed;
		}

		private void SyncInputActions()
		{
			HashSet<string> current = _currentActions;
			current.Clear();
			foreach (MobileInputHandler control in Controls)
			{
				if (control == null || !IsInstanceValid(control) || control.Disabled)
				{
					continue;
				}
				foreach (string id in control.ActiveIDs)
				{
					if (!string.IsNullOrEmpty(id))
					{
						current.Add(id);
					}
				}
			}
			foreach (string id in current)
			{
				if (!_pressedActions.Contains(id))
				{
					PressAction(id);
				}
			}
			_releaseBuffer.Clear();
			_releaseBuffer.AddRange(_pressedActions);
			foreach (string id in _releaseBuffer)
			{
				if (!current.Contains(id))
				{
					ReleaseAction(id);
				}
			}
			_pressedActions.Clear();
			foreach (string id in current)
			{
				_pressedActions.Add(id);
			}
		}

		private static string ResolveAction(string id)
		{
			if (InputMap.HasAction(id))
			{
				return id;
			}
			string prefixed = "input_" + id;
			if (InputMap.HasAction(prefixed))
			{
				return prefixed;
			}
			return null;
		}

		private void SetAction(string actionId, bool pressed)
		{
			string action = ResolveAction(actionId);
			if (action == null)
			{
				return;
			}
			bool dispatched = false;
			foreach (InputEvent mapped in InputMap.GetActionList(action))
			{
				if (mapped is InputEventKey keyEvent)
				{
					InputEventKey fake = new InputEventKey { Scancode = keyEvent.Scancode, Pressed = pressed };
					Input.ParseInputEvent(fake);
					dispatched = true;
					break;
				}
				if (mapped is InputEventJoypadButton buttonEvent)
				{
					InputEventJoypadButton fake = new InputEventJoypadButton
					{
						Device = buttonEvent.Device,
						ButtonIndex = buttonEvent.ButtonIndex,
						Pressed = pressed
					};
					Input.ParseInputEvent(fake);
					dispatched = true;
					break;
				}
				if (mapped is InputEventJoypadMotion axisEvent)
				{
					InputEventJoypadMotion fake = new InputEventJoypadMotion
					{
						Device = axisEvent.Device,
						Axis = axisEvent.Axis,
						AxisValue = pressed ? (axisEvent.AxisValue == 0f ? 1f : axisEvent.AxisValue) : 0f
					};
					Input.ParseInputEvent(fake);
					dispatched = true;
					break;
				}
			}
			if (!dispatched)
			{
				if (pressed)
				{
					Input.ActionPress(action);
				}
				else
				{
					Input.ActionRelease(action);
				}
				Input.ParseInputEvent(new InputEventAction { Action = action, Pressed = pressed });
			}
			Input.FlushBufferedEvents();
		}

		private void PressAction(string actionId)
		{
			SetAction(actionId, true);
		}

		private void ReleaseAction(string actionId)
		{
			SetAction(actionId, false);
		}

		private void AddControl(MobileInputHandler control, JObject data)
		{
			AddChild(control);
			control.SetManager(this);
			control.Setup(data);
			control.CaptureIgnoredPointers();
			Controls.Add(control);
		}

		private void RemoveControl(MobileInputHandler control)
		{
			if (control == null || !IsInstanceValid(control))
			{
				return;
			}
			RemoveChild(control);
			control.QueueFree();
		}

		private static JObject DefinitionFor(Dictionary<string, JObject> map, string name)
		{
			return map.TryGetValue(name, out JObject definition) ? definition : null;
		}

		private void RefreshPointerEntries()
		{
			_pointerEntries.Clear();
			int used = 0;
			foreach (KeyValuePair<int, Vector2> touch in _touches)
			{
				PointerEntry entry = PooledEntry(used++);
				entry.Id = touch.Key;
				entry.Position = touch.Value;
				entry.Pressed = true;
				entry.JustPressed = _touchJustPressed.Contains(touch.Key);
				_pointerEntries.Add(entry);
			}
			PointerEntry mouse = PooledEntry(used);
			mouse.Id = -2;
			mouse.Position = _mousePosition;
			mouse.Pressed = _mousePressed;
			mouse.JustPressed = _mouseJustPressed;
			_pointerEntries.Add(mouse);
		}

		private PointerEntry PooledEntry(int index)
		{
			while (_pointerEntriesPool.Count <= index)
			{
				_pointerEntriesPool.Add(new PointerEntry());
			}
			return _pointerEntriesPool[index];
		}

		private Vector2 LocalEventPosition(InputEvent @event)
		{
			InputEvent local = MakeInputLocal(@event);
			if (local is InputEventMouse mouse)
			{
				return mouse.Position;
			}
			if (local is InputEventScreenTouch touch)
			{
				return touch.Position;
			}
			if (local is InputEventScreenDrag drag)
			{
				return drag.Position;
			}
			return Vector2.Zero;
		}
	}

	public class MobileControlsLayer : Node
	{
		private const int ModeNone = -1;
		private const int ModeMenu = 0;
		private const int ModeGame = 1;
		private const int ModeDialogue = 2;
		private const int ModeTutorial = 3;
		private const int ModeInBush = 4;
		private const int ModePhone = 5;
		private const int ModeNotebook = 6;
		private const int ModeTimingBar = 7;
		private const int ModePointAndClick = 8;
		private const int ModeBoxPuzzle = 9;
		private const int ModeInputCombination = 10;

		private MobileControls _controls;
		private int _mode = ModeNone - 1;
		private bool _battleActive;
		private float _lastCanvasWidth = -1f;

		public override void _Ready()
		{
			if (OS.HasFeature("mobile"))
			{
				OS.ScreenOrientation = OS.ScreenOrientationEnum.SensorLandscape;
			}
			PauseMode = PauseModeEnum.Process;
			GetTree().QuitOnGoBack = false;
			_controls = new MobileControls { Name = "MobileControls" };
			if (Game.Screen is ScreenManager screenManager)
			{
				screenManager.AddUnderFade(_controls);
			}
			else
			{
				Game.Screen.AddToLayer(IScreenManager.Layer.HUD, _controls);
			}
			UpdateMode();
		}

		public override void _Notification(int what)
		{
			if (what == NotificationWmGoBackRequest)
			{
				InputEventAction menu = new InputEventAction { Action = Inputs.Menu, Pressed = true };
				Input.ParseInputEvent(menu);
				menu.Pressed = false;
				Input.ParseInputEvent(menu);
			}
		}

		public override void _Process(float delta)
		{
			UpdateMode();
			UpdateRoomLetterbox();
		}

		private void UpdateRoomLetterbox()
		{
			if (Game.Screen is ScreenManager screenManager)
			{
				screenManager.ShowRoomLetterbox(ShouldLetterboxRoom());
			}
		}

		private static bool ShouldLetterboxRoom()
		{
			if (Game.State == null)
			{
				return false;
			}
			string room = Game.State.Room;
			if (room == "Ch1_Cutscene_Meet_Sai")
			{
				return true;
			}
			var storyPlayer = Game.StoryPlayer;
			return room == "Ch1_Facility_B2F_Hallway_East" && storyPlayer != null && storyPlayer.Running;
		}

		public override void _Input(InputEvent @event)
		{
			if (_mode != ModeDialogue)
			{
				return;
			}
			var storyPlayer = Game.StoryPlayer;
			if (storyPlayer == null || !storyPlayer.Running)
			{
				return;
			}
			bool pressed = false;
			Vector2 position = Vector2.Zero;
			if (@event is InputEventScreenTouch touch && touch.Pressed)
			{
				pressed = true;
				position = touch.Position;
			}
			if (!pressed)
			{
				return;
			}
			if (storyPlayer.Choices.Visible)
			{
				storyPlayer.Choices.HandleTouch(position);
			}
			else if (!storyPlayer.AdvanceDisabled)
			{
				storyPlayer.Next();
			}
			GetTree().SetInputAsHandled();
		}

		private void UpdateMode()
		{
			float canvasWidth = GDUtil.RenderBaseSize().x;
			if (canvasWidth != _lastCanvasWidth)
			{
				_lastCanvasWidth = canvasWidth;
				_mode = ModeNone - 1;
			}
			int mode;
			if (Game.InputProcessor == Inputs.Processor.StoryPlayer)
			{
				mode = ModeDialogue;
			}
			else if (Game.InputProcessor == Inputs.Processor.Tutorial)
			{
				mode = ModeTutorial;
			}
			else if (Game.InputProcessor == Inputs.Processor.PlayerInObject && LacieEngine.Subgame.Chapter1.HidingBush.Current != null)
			{
				mode = ModeInBush;
			}
			else if (Game.InputProcessor == Inputs.Processor.Minigame && Game.Minigames?.Node is LacieEngine.Subgame.Chapter1.Ch1PncPhone)
			{
				mode = ModePhone;
			}
			else if (Game.InputProcessor == Inputs.Processor.Minigame && Game.Minigames?.Node is LacieEngine.Minigames.TimingBar)
			{
				mode = ModeTimingBar;
			}
			else if (Game.InputProcessor == Inputs.Processor.Minigame && Game.Minigames?.Node is LacieEngine.Minigames.PointAndClick)
			{
				mode = ModePointAndClick;
			}
			else if (Game.InputProcessor == Inputs.Processor.Minigame && Game.Minigames?.Node is LacieEngine.Minigames.BoxPuzzle)
			{
				mode = ModeBoxPuzzle;
			}
			else if (Game.InputProcessor == Inputs.Processor.Minigame && Game.Minigames?.Node is LacieEngine.Minigames.AlphanumericInput)
			{
				mode = ModeInputCombination;
			}
			else
			{
				switch (Game.InputProcessor)
				{
				case Inputs.Processor.Menu:
				case Inputs.Processor.Binding:
				case Inputs.Processor.Any:
				case Inputs.Processor.Manual:
					mode = ModeMenu;
					break;
				case Inputs.Processor.Player:
				case Inputs.Processor.PlayerInObject:
				case Inputs.Processor.Minigame:
					mode = ModeGame;
					break;
				default:
					mode = ModeNone;
					break;
				}
				if (mode == ModeMenu && Game.Screen is ScreenManager screenManager)
				{
					Node currentScreen = screenManager.GetCurrentScreen();
					if (currentScreen is LacieEngine.Rooms.DocumentsScreen)
					{
						mode = ModeNotebook;
					}
					else if (currentScreen is SimpleScreen || currentScreen is DeathScreen)
					{
						mode = ModeNone;
					}
				}
			}
			if (mode == _mode && _battleActive == IsBattleActive())
			{
				return;
			}
			_mode = mode;
			_battleActive = IsBattleActive();
			_controls.ClearControls();
			if (mode == ModeMenu)
			{
				_controls.AddButton("globalMenu");
				_controls.AddDPad("globalMenu");
			}
			else if (mode == ModeInBush)
			{
				_controls.AddButton("inBush");
			}
			else if (mode == ModePhone)
			{
				_controls.AddButton("phoneClose");
			}
			else if (mode == ModeNotebook)
			{
				_controls.AddButton("notebookClose");
			}
			else if (mode == ModeTimingBar)
			{
			}
			else if (mode == ModePointAndClick)
			{
				_controls.AddButton("pncClose");
			}
			else if (mode == ModeBoxPuzzle)
			{
				_controls.AddButton("boxPuzzle");
				_controls.AddDPad("globalGame");
			}
			else if (mode == ModeInputCombination)
			{
				_controls.AddButton("globalMenu");
				_controls.AddDPad("globalGame");
			}
			else if (mode == ModeGame)
			{
				if (!_battleActive)
				{
					_controls.AddButton("globalGame");
					AddMovementControl();
				}
			}
		}

		private void AddMovementControl()
		{
			if (Game.Settings.MobileDPad)
			{
				_controls.AddDPad("globalGame");
			}
			else
			{
				_controls.AddJoyStick("globalGame");
			}
		}

		private static bool IsBattleActive()
		{
			return Game.Minigames.Running && Game.Minigames.Node is LacieEngine.Minigames.Battle;
		}
	}
}
