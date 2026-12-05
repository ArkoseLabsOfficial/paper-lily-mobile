using Godot;
using LacieEngine.API;

namespace LacieEngine.Core
{
	[Tool]
	[ExportType(icon = "invisible")]
	public class EditorOnlyVisibility : Node2D
	{
		public override void _EnterTree()
		{
			Visible = Engine.EditorHint;
		}
	}
}
