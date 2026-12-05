using System.Collections.Generic;
using Godot;
using LacieEngine.Animation;
using LacieEngine.Core;
using LacieEngine.UI;

namespace LacieEngine.StoryPlayer
{
	public class CgDisplayManager
	{
		public enum CgLayer
		{
			CG,
			BG,
			FG
		}

		private const float DefaultFadeDuration = 0.25f;

		private const float DefaultPanDuration = 2f;

		private static readonly HashSet<string> NoLetterboxCg = new HashSet<string>
		{
			"ch1_todolist",
			"forest_ticket_1",
			"forest_ticket_2",
			"forest_ticket_3",
			"letter",
			"facility_map_1",
			"facility_map_2"
		};

		private readonly Color ColorNotVisible = UIUtil.Transparent;

		private readonly Color ColorVisible = Colors.White;

		private StoryPlayer storyPlayer;

		private Control mainCgNode;

		private Control altCgNode;

		private CgLayer curCgLayer;

		private Control curCg;

		private string curCgImage;

		private StoryPlayerCgCommand.CGPosition curCgPosition;

		private bool curCgScene;

		private TextureRect curCgImageNode;

		private Control curCgSceneNode;

		public CgDisplayManager(StoryPlayer storyPlayer)
		{
			this.storyPlayer = storyPlayer;
			mainCgNode = storyPlayer.nCg;
			altCgNode = storyPlayer.nCgAlt;
			curCgLayer = CgLayer.CG;
			curCg = null;
		}

		public void Reset()
		{
			mainCgNode.Clear();
			altCgNode.Clear();
			mainCgNode.Modulate = ColorNotVisible;
			altCgNode.Modulate = ColorNotVisible;
		}

		public void Execute(StoryPlayerCgCommand block)
		{
			if (block.Operation == StoryPlayerCgCommand.CGOperation.Show)
			{
				ShowCG(block.Image, block.Layer, block.Position, block.Time ?? 0.25f, block.Scene, block.Mini);
			}
			else if (block.Operation == StoryPlayerCgCommand.CGOperation.Hide)
			{
				StopInOutAnimations();
				Game.Screen.UndarkenScreen();
				Control control = mainCgNode;
				Color modulate = (altCgNode.Modulate = ColorNotVisible);
				control.Modulate = modulate;
				StoryPlayerCgCommand.TransitionType transition = ((block.Time == 0f) ? StoryPlayerCgCommand.TransitionType.Instant : StoryPlayerCgCommand.TransitionType.Fade);
				HideCG(curCg, transition, block.Time ?? 0.25f);
				curCg = null;
			}
			else
			{
				if (block.Operation != StoryPlayerCgCommand.CGOperation.Pan)
				{
					return;
				}
				StopPanningAnimations();
				TextureRect img = FindCgImage(curCg);
				if (curCg.IsEmpty() || img == null)
				{
					Log.Error("Attempt to PAN something that isn't a CG or no CG present");
					return;
				}
				Vector2 baseSize = Game.Settings.BaseResolution;
				float offsetX = (GDUtil.RenderBaseSize().x - baseSize.x) / 2f;
				float height = (float)img.Texture.GetHeight() * baseSize.x / (float)img.Texture.GetWidth();
				float startX = offsetX;
				float startY = 0f;
				float endX = offsetX;
				float endY = 0f;
				if (block.Direction == Direction.Up)
				{
					startY = 0f - height + baseSize.y;
				}
				else if (block.Direction == Direction.Down)
				{
					endY = 0f - height + baseSize.y;
				}
				Game.Animations.Play(new PanAnimationControl(img, new Vector2(startX, startY), new Vector2(endX, endY), block.Time ?? 2f));
			}
		}

		private void ShowCG(string image, CgLayer layer, StoryPlayerCgCommand.CGPosition position, float duration, bool scene, bool mini)
		{
			StopInOutAnimations();
			bool flag = curCg != null;
			Control newCgNode = (flag ? altCgNode : mainCgNode);
			if (flag && (curCgLayer == layer || layer == CgLayer.BG))
			{
				newCgNode.Modulate = ColorVisible;
			}
			else
			{
				newCgNode.Modulate = ColorNotVisible;
			}
			if (flag && curCgLayer == layer)
			{
				MoveUnderCurrentCgNode(newCgNode);
			}
			else
			{
				switch (layer)
				{
				case CgLayer.CG:
					MoveToCgPosition(newCgNode);
					break;
				case CgLayer.BG:
					MoveToBgPosition(newCgNode);
					break;
				case CgLayer.FG:
					MoveToFgPosition(newCgNode);
					break;
				}
			}
			if (mini)
			{
				Game.Screen.DarkenScreen();
			}
			newCgNode.Clear();
			curCgImage = image;
			curCgPosition = position;
			curCgScene = scene;
			curCgImageNode = null;
			curCgSceneNode = null;
			Vector2 baseSize = Game.Settings.BaseResolution;
			Vector2 canvasSize = GDUtil.RenderBaseSize();
			float offsetX = (canvasSize.x - baseSize.x) / 2f;
			if (offsetX > 0f && ShouldLetterbox(image))
			{
				AddBlackBar(newCgNode, new Rect2(0f, 0f, offsetX, canvasSize.y));
				AddBlackBar(newCgNode, new Rect2(offsetX + baseSize.x, 0f, offsetX, canvasSize.y));
			}
			if (scene)
			{
				Node scn = GDUtil.Instance<Node>("res://resources/nodes/cg/" + image + ".tscn");
				newCgNode.AddChild(scn);
				if (scn is Control cgRoot)
				{
					cgRoot.SetAnchorsAndMarginsPreset(Control.LayoutPreset.TopLeft);
					cgRoot.RectPosition = new Vector2(offsetX, 0f);
					cgRoot.RectSize = baseSize;
					curCgSceneNode = cgRoot;
				}
			}
			else
			{
				TextureRect img = GDUtil.MakeNode<TextureRect>("Image");
				img.Expand = true;
				img.StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered;
				img.Texture = GD.Load<Texture>("res://assets/img/cg/" + image + ".png");
				newCgNode.AddChild(img);
				PositionCgImage(img, position);
				curCgImageNode = img;
			}
			StoryPlayerCgCommand.TransitionType transition = ((!(duration > 0f)) ? StoryPlayerCgCommand.TransitionType.Instant : StoryPlayerCgCommand.TransitionType.Fade);
			if (flag && (curCgLayer == layer || layer == CgLayer.BG))
			{
				HideCG(mainCgNode, transition, duration);
			}
			else
			{
				ShowCG(newCgNode, transition, duration);
			}
			curCg = newCgNode;
			curCgLayer = layer;
			if (flag)
			{
				FlipIdentifiers();
			}
		}

		private static void AddBlackBar(Control parent, Rect2 rect)
		{
			ColorRect bar = GDUtil.MakeNode<ColorRect>("CgLetterbox");
			bar.Color = Colors.Black;
			bar.SetAnchorsAndMarginsPreset(Control.LayoutPreset.TopLeft);
			bar.RectPosition = rect.Position;
			bar.RectSize = rect.Size;
			parent.AddChild(bar);
		}

		private static void PositionCgImage(TextureRect img, StoryPlayerCgCommand.CGPosition position)
		{
			Vector2 baseSize = Game.Settings.BaseResolution;
			Vector2 canvasSize = GDUtil.RenderBaseSize();
			float offsetX = (canvasSize.x - baseSize.x) / 2f;
			switch (position)
			{
			case StoryPlayerCgCommand.CGPosition.Fill:
				img.RectSize = baseSize;
				img.RectPosition = new Vector2(offsetX, 0f);
				break;
			case StoryPlayerCgCommand.CGPosition.Top:
			case StoryPlayerCgCommand.CGPosition.Bottom:
			{
				float height = (float)img.Texture.GetHeight() * baseSize.x / (float)img.Texture.GetWidth();
				img.RectSize = new Vector2(baseSize.x, height);
				float vPos = ((position == StoryPlayerCgCommand.CGPosition.Top) ? 0f : (0f - height + baseSize.y));
				img.RectPosition = new Vector2(offsetX, vPos);
				break;
			}
			case StoryPlayerCgCommand.CGPosition.AboveText:
			{
				float scale = 0.8f;
				img.RectSize = new Vector2(baseSize.x * scale, baseSize.y * scale);
				img.RectPosition = new Vector2(offsetX + (1f - scale) * (baseSize.x / 2f), 0f);
				break;
			}
			}
		}

		public void RefreshLayout()
		{
			if (!curCg.IsValid() || curCgImage.IsNullOrEmpty())
			{
				return;
			}
			Vector2 baseSize = Game.Settings.BaseResolution;
			Vector2 canvasSize = GDUtil.RenderBaseSize();
			float offsetX = (canvasSize.x - baseSize.x) / 2f;
			List<ColorRect> bars = new List<ColorRect>();
			foreach (Node child in curCg.GetChildren())
			{
				if (child is ColorRect bar && bar.Name == "CgLetterbox")
				{
					bars.Add(bar);
				}
			}
			bool wantBars = offsetX > 0f && ShouldLetterbox(curCgImage);
			if (wantBars)
			{
				while (bars.Count < 2)
				{
					ColorRect bar = GDUtil.MakeNode<ColorRect>("CgLetterbox");
					bar.Color = Colors.Black;
					bar.SetAnchorsAndMarginsPreset(Control.LayoutPreset.TopLeft);
					curCg.AddChild(bar);
					curCg.MoveChild(bar, 0);
					bars.Add(bar);
				}
				bars[0].RectPosition = new Vector2(0f, 0f);
				bars[0].RectSize = new Vector2(offsetX, canvasSize.y);
				bars[1].RectPosition = new Vector2(offsetX + baseSize.x, 0f);
				bars[1].RectSize = new Vector2(offsetX, canvasSize.y);
			}
			else
			{
				foreach (ColorRect bar in bars)
				{
					bar.Delete();
				}
			}
			if (curCgScene)
			{
				if (curCgSceneNode.IsValid())
				{
					curCgSceneNode.SetAnchorsAndMarginsPreset(Control.LayoutPreset.TopLeft);
					curCgSceneNode.RectPosition = new Vector2(offsetX, 0f);
					curCgSceneNode.RectSize = baseSize;
				}
			}
			else if (curCgImageNode.IsValid())
			{
				PositionCgImage(curCgImageNode, curCgPosition);
			}
		}

		private static bool ShouldLetterbox(string image)
		{
			string name = image ?? "";
			int slash = name.LastIndexOf('/');
			if (slash >= 0)
			{
				name = name.Substring(slash + 1);
			}
			return !NoLetterboxCg.Contains(name);
		}

		private static TextureRect FindCgImage(Node node)
		{
			if (node == null)
			{
				return null;
			}
			foreach (Node child in node.GetChildren())
			{
				if (child is TextureRect textureRect)
				{
					return textureRect;
				}
				TextureRect found = FindCgImage(child);
				if (found != null)
				{
					return found;
				}
			}
			return null;
		}

		private void StopInOutAnimations()
		{
			Game.Animations.StopAnimations<FadeAnimation>(mainCgNode);
			Game.Animations.StopAnimations<FadeAnimation>(altCgNode);
		}

		private void StopPanningAnimations()
		{
			Game.Animations.StopAnimations<PanAnimationControl>(mainCgNode);
			Game.Animations.StopAnimations<PanAnimationControl>(altCgNode);
		}

		private void MoveToCgPosition(Node node)
		{
			storyPlayer.MoveChild(node, storyPlayer.nCharRight.GetIndex() + 1);
		}

		private void MoveToBgPosition(Node node)
		{
			storyPlayer.MoveChild(node, 0);
		}

		private void MoveToFgPosition(Node node)
		{
			storyPlayer.MoveChild(node, storyPlayer.GetChildren().Count - 1);
		}

		public void MoveUnderCurrentCgNode(Node node)
		{
			storyPlayer.MoveChild(node, mainCgNode.GetIndex());
		}

		private void FlipIdentifiers()
		{
			Control control = mainCgNode;
			Control control2 = altCgNode;
			altCgNode = control;
			mainCgNode = control2;
		}

		private void ShowCG(Control img, StoryPlayerCgCommand.TransitionType mode, float duration)
		{
			if (mode == StoryPlayerCgCommand.TransitionType.Fade)
			{
				Game.Animations.Play(new FadeInAnimation(img, duration));
			}
			else
			{
				img.Modulate = ColorVisible;
			}
		}

		private void HideCG(Control img, StoryPlayerCgCommand.TransitionType mode, float duration)
		{
			if (!img.IsValid())
			{
				Log.Warn("Attempted to hide a CG when no CG is being shown.");
			}
			else if (mode == StoryPlayerCgCommand.TransitionType.Fade)
			{
				Game.Animations.Play(new FadeOutAnimation(img, duration));
			}
			else
			{
				img.Modulate = ColorNotVisible;
			}
		}
	}
}
