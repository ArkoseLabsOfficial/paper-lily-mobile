using System;
using System.Collections.Generic;
using LacieEngine.API;
using LacieEngine.Core;
using LacieEngine.Translations;

namespace LacieEngine.StoryPlayer
{
	[Serializable]
	public class StoryPlayerChoiceCommand : StoryPlayerCommand
	{
		[Serializable]
		public class Choice
		{
			public string ChoiceText;

			public int GotoLine;

			public LogicStatement Condition;

			[NonSerialized]
			public string BaseChoiceText;

			[NonSerialized]
			public bool HasBaseChoiceText;
		}

		public string Text { get; set; }

		[NonSerialized]
		private string _baseText;

		[NonSerialized]
		private bool _hasBaseText;

		public List<Choice> Choices { get; set; } = new List<Choice>();

		public override void Execute(StoryPlayer storyPlayer)
		{
			List<Choice> visibleChoices = new List<Choice>();
			foreach (Choice choice in Choices)
			{
				if (choice.Condition == null || choice.Condition.Evaluate())
				{
					visibleChoices.Add(choice);
				}
			}
			if (visibleChoices.IsEmpty())
			{
				Log.Trace("Choice block: no choices are valid.");
				storyPlayer.SetNextBlockContinue();
				storyPlayer.Next();
				return;
			}
			if (visibleChoices.Count == 1)
			{
				Log.Trace("Choice block: only one choice is valid.");
				storyPlayer.SetNextBlockToLine(visibleChoices[0].GotoLine);
				storyPlayer.Next();
				return;
			}
			storyPlayer.UI.SetFramePosition();
			storyPlayer.UI.SetFrameType();
			storyPlayer.Text.SetText(Text);
			storyPlayer.UI.ShowDialogueBox();
			storyPlayer.Characters.HideAllCharacters();
			storyPlayer.Characters.ShowCharacter(null);
			foreach (Choice choice2 in visibleChoices)
			{
				storyPlayer.Choices.AddChoice(choice2.ChoiceText, choice2.GotoLine);
			}
			storyPlayer.AdvanceDisabled = false;
		}

		public override void FindCaptions(TranslatableMessages captions)
		{
			captions.Add(Text, ChoiceTextContext());
			foreach (Choice choice in Choices)
			{
				captions.Add(choice.ChoiceText, ChoiceOptionContext());
			}
		}

		public override void OverrideCaptions(ICaptionSet captions)
		{
			string context = ChoiceTextContext();
			string choiceContext = ChoiceOptionContext();
			if (!_hasBaseText)
			{
				_baseText = Text;
				_hasBaseText = true;
			}
			Text = ((captions != null && captions.ContainsKey(_baseText)) ? captions.Get(_baseText, context) : _baseText);
			foreach (Choice choice in Choices)
			{
				if (!choice.HasBaseChoiceText)
				{
					choice.BaseChoiceText = choice.ChoiceText;
					choice.HasBaseChoiceText = true;
				}
				choice.ChoiceText = ((captions != null && captions.ContainsKey(choice.BaseChoiceText)) ? captions.Get(choice.BaseChoiceText, choiceContext) : choice.BaseChoiceText);
			}
		}

		private string ChoiceTextContext()
		{
			return "events." + Event.Id + ".choice";
		}

		private string ChoiceOptionContext()
		{
			return "events." + Event.Id + ".choice." + Text;
		}
	}
}
