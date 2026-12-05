namespace LacieEngine.StoryPlayer
{
	public class StoryPlayerErrorCommand : StoryPlayerNoopCommand
	{
		public string Message { get; set; }

		public StoryPlayerErrorCommand(string message)
		{
			Message = message;
		}

		public StoryPlayerErrorCommand(StoryPlayerCommand block, string message)
		{
			IndentLv = block.IndentLv;
			RawCommand = block.RawCommand;
			Index = block.Index;
			Event = block.Event;
			Message = message;
		}
	}
}
