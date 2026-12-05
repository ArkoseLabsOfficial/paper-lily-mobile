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
			LimitLeft = Game.CurrentRoom.CameraLimitLeft;
			LimitTop = Game.CurrentRoom.CameraLimitTop;
			LimitRight = Game.CurrentRoom.CameraLimitRight;
			LimitBottom = Game.CurrentRoom.CameraLimitBottom;
			ZoomLevel = Game.CurrentRoom.CameraZoom;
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
