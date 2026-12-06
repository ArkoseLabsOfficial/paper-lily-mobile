using System;
using Godot;
using LacieEngine.API;
using LacieEngine.Core;

namespace LacieEngine.Nodes
{
	public class GameCamera : Camera2D, IGameCamera
	{
		private const int DEFAULT_CAMERA_LIMIT = 10000000;

		private const float DEFAULT_SHAKE_POWER = 8f;

		private const float DEFAULT_SHAKE_TIME = 0.2f;

		private static Random _rnd = new Random();

		private float _baseZoom;

		private bool _shaking;

		private float _shakePower;

		private float _shakeTime;

		private Vector2 _shakeInitialPos;

		private float _shakeElapsedTime;

		public Camera2D Node => this;

		public float ZoomLevel
		{
			get
			{
				return _baseZoom;
			}
			set
			{
				_baseZoom = value;
				RefreshZoom();
			}
		}

		public override void _EnterTree()
		{
			Name = "GameCamera";
		}

		public override void _Process(float delta)
		{
			if (_shaking)
			{
				ExecuteShake(delta);
			}
		}

		public void Shake(float time, float power)
		{
			_shakeInitialPos = Offset;
			_shakeElapsedTime = 0f;
			_shakeTime = time;
			_shakePower = power;
			_shaking = true;
		}

		public void Shake(float time)
		{
			Shake(time, 8f);
		}

		public void Shake()
		{
			Shake(0.2f, 8f);
		}

		public void ApplyRoomSettings()
		{
			int left = Game.CurrentRoom.CameraLimitLeft;
			int top = Game.CurrentRoom.CameraLimitTop;
			int right = Game.CurrentRoom.CameraLimitRight;
			int bottom = Game.CurrentRoom.CameraLimitBottom;
			ZoomLevel = Game.CurrentRoom.CameraZoom;

			if (Game.Settings.MobileFullscreen)
			{
				Vector2 view = GDUtil.RenderBaseSize() * Zoom;
				if (left > -10000000 && right < 10000000)
				{
					ExpandToViewport(ref left, ref right, view.x);
				}
				if (top > -10000000 && bottom < 10000000)
				{
					ExpandToViewport(ref top, ref bottom, view.y);
				}
			}

			LimitLeft = left;
			LimitTop = top;
			LimitRight = right;
			LimitBottom = bottom;
		}

		private static void ExpandToViewport(ref int min, ref int max, float view)
		{
			float size = max - min;
			if (size > 0f && view > size)
			{
				int extra = Mathf.CeilToInt((view - size) / 2f);
				min -= extra;
				max += extra;
			}
		}

		public void TrackNode(Node2D node)
		{
			Position = Vector2.Zero;
			if (node is IPhysicsInterpolated nodePi)
			{
				this.Reparent(nodePi.VisualNode);
			}
			else
			{
				this.Reparent(node);
			}
		}

		public void TrackPlayer()
		{
			TrackNode(Game.Player.Node);
		}

		public void Unlock()
		{
			Vector2 curPos = GetCameraScreenCenter();
			this.Reparent(Game.CurrentRoom);
			Position = curPos;
			LimitLeft = -10000000;
			LimitTop = -10000000;
			LimitRight = 10000000;
			LimitBottom = 10000000;
		}

		public void RefreshZoom()
		{
			float zoomFactor = _baseZoom / (float)Game.Settings.ResolutionScalePixel;
			Zoom = new Vector2(zoomFactor, zoomFactor);
		}

		private void ExecuteShake(float delta)
		{
			_shakeElapsedTime += delta;
			if (_shakeElapsedTime < _shakeTime)
			{
				Offset = _rnd.NextVector2() * _shakePower;
				return;
			}
			_shaking = false;
			_shakeElapsedTime = 0f;
			Offset = _shakeInitialPos;
		}
	}
}
