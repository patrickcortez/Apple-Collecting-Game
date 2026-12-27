using ExportTooltips;
using Godot;
using RandomForestGame.Scripts.DialogueCore;
using RandomForestGame.Scripts.QuestCore;
using System;
using System.Collections.Generic;
using System.Diagnostics.Contracts;
using System.Linq;
using System.Text;
using static System.Runtime.InteropServices.JavaScript.JSType;

public partial class DialogueWindow : Control
{
	// Called when the node enters the scene tree for the first time.

	private Panel myPanel;
	private HBoxContainer myHbox;
	private RichTextLabel myRTL;
	private Label myName;

	[Export]
	public Theme myButtonTheme { get; set; }
	private Dialogue dialogue;

	[Export]
	[ExportTooltip("The player character")]
	public Player player { get; set; }

	[Signal]
	public delegate void DialogueExitEventHandler();
	[Signal]
	public delegate void DialogueButtonPressedEventHandler(string ButtonName,string CharacterName);

	[Signal]
	public delegate void QuestRecievedEventHandler(Quest New);

	public void SetDialogue(Dialogue temp)
	{
		dialogue = temp;
	}

	public override void _Ready()
	{
		// --[Setup]--
		myPanel = GetNode<Panel>("Panel");
		myHbox = myPanel.GetNode<HBoxContainer>("Choices");
		myRTL = myPanel.GetNode<RichTextLabel>("DialogueBox");
		myName = myPanel.GetNode<Label>("Name");
		// --[/Setup]--


		// --[Setup Dialogue]--

		player.DialogueRecieved += (quest) => {

			GD.Print("Dialogue window quest path: ",quest);

			SetupDialogue(quest);
		
		};

		// --[/Setup Dialogue]--
		
	}
	// Words in which the player leaves the dialogue
	private string[] LeavingWords = [ "Leave", "Goodbye", "Ignore" ];

	private string FlattenContainer(IEnumerable<string> array)
	{
		StringBuilder sb = new();

		foreach(string elem in array)
		{
			sb.AppendLine(elem);
		}

		return sb.ToString();
	}

	private bool ResponsesEmpty(IEnumerable<string> Responses)
	{
		bool isEmpty = true;

        foreach (var item in Responses)
        {
            if(item.Length > 0)
			{
				isEmpty = false;
			}
        }

		return isEmpty;
    }

	private void PopChildrenHbox()
	{
		Node[] children = myHbox.GetChildren().ToArray();

		foreach(var item in children)
		{
			myHbox.RemoveChild(item);
		}
	}

	private string CurrentCharacter ="";

	private void SetupDialogue(string quest,string dialoguename="Start")
	{
		try
		{

			GD.Print("Setting up dialogue ",dialogue.Title);

			myName.RemoveThemeColorOverride("font_color");
			PopChildrenHbox();
			myRTL.Clear();
			DialogueNode starting = dialogue.Dialogues.FirstOrDefault(item => item.Name == dialoguename);
			myName.Text = dialogue.Name;
			CurrentCharacter = dialoguename;

			if (!string.IsNullOrEmpty(dialogue.Color))
			{
				
				myName.AddThemeColorOverride("font_color", Color.FromString(dialogue.Color,Color.Color8(0,0,0)));
			}

			StringBuilder builder = new();
			

			foreach (var item in starting.Lines)
			{
				builder.AppendLine(item);
			}

			myRTL.AppendText(builder.ToString());

			if (starting.GiveQuest)
			{

                if (player.CurrentQuest is not null)
                {
                    if (player.CurrentQuest.Name != quest && !player.CompletedQuests.Contains(quest))
                    {
                        GD.Print("Giving Quest: ", quest);
                        Quest New = QuestMaster.GetQuest(quest);
                        EmitSignal(SignalName.QuestRecieved, New);
                    }
                }else if(player.CurrentQuest is null)
				{
                    GD.Print("Giving Quest: ", quest);
                    Quest New = QuestMaster.GetQuest(quest);
                    EmitSignal(SignalName.QuestRecieved, New);
                }
            }



			if (starting.Responses.Length is 0) GD.PrintErr("There are 0 responses in this dialogue node");

			GD.Print("Adding ",starting.Responses.Length," Responses, with quest: ",quest);
			AddResponses(starting.Responses,quest);


		}catch(Exception ex)
		{
			GD.PrintErr(ex);
		} 
	}

	private void AddResponses(IEnumerable<string> Responses,string quest="")
	{
		try
		{
			List<Button> Buttons = new();
			foreach (var item in Responses)
			{
				if (item == "")
				{
					continue;
				}

				GD.Print("Response ", item, " adding to ",Name);
				//bool shouldAdd = true;

				Button myButton = new()
				{
					Name = item,
					Text = item,
					Theme = myButtonTheme
				};

				

				if (LeavingWords.Contains(item, StringComparer.OrdinalIgnoreCase))
				{
					GD.Print("Response", item, " is an exit node");
					myButton.Pressed += () =>
					{
						EmitSignal(SignalName.DialogueExit);
					};

				}
				else
				{
					GD.Print("Response ", item, " is a dialogue node");
					DialogueNode ztarget = dialogue.Dialogues.FirstOrDefault(elem => elem.Name == item);
					GD.Print("With ", (ztarget.Dependency.Required) ? " a dependency" : "with no dependency");

                    
                    if (ztarget.Dependency.Required)
					{
                        GD.Print("Node ", ztarget.Name, " dep status: ", ztarget.Dependency.Required,"with a type: ",ztarget.Dependency.Type);
						if (ztarget.Dependency.Type is RandomForestGame.Scripts.DialogueCore.Component.RequirementType.Task)
						{
                            GD.Print("Skipping dialogue node: ", item);
                            if (!player.CompletedTasks.Contains(ztarget.Dependency.Title))
							{
								continue;
							}
						}
						else if (ztarget.Dependency.Type is RandomForestGame.Scripts.DialogueCore.Component.RequirementType.Quest)
						{
                            if (ztarget.Dependency.onQuestComplete)
                            {
                                if (!player.CompletedTasks.Contains(ztarget.Dependency.Title))
                                {
                                    GD.Print("Skipping dialogue node: ", item);
                                    continue;
                                }
                            }
                            else
                            {
                                if (player.CurrentQuest is not null)
                                {
                                    if (player.CurrentQuest.Name != ztarget.Dependency.Title)
                                    {
                                        GD.Print("Skipping dialogue node: ", item);
                                        continue;
                                    }
                                }
                                else
                                {
                                    GD.Print("Skipping dialogue node: ", item);
                                    continue;
                                }
                            }

                        }


                    }

					myButton.Pressed += () =>
					{
						DialogueNode target = dialogue.Dialogues.FirstOrDefault(elem => elem.Name == item);

						if (target.GiveQuest)
						{

							if(player.CurrentQuest is not null)
							{
								if (player.CurrentQuest.Name != quest)
								{
									GD.Print("Giving Quest: ", quest);
									Quest New = QuestMaster.GetQuest(quest);
									EmitSignal(SignalName.QuestRecieved, New);
								}
							}
                            else if (player.CurrentQuest is null)
                            {
                                GD.Print("Giving Quest: ", quest);
                                Quest New = QuestMaster.GetQuest(quest);
                                EmitSignal(SignalName.QuestRecieved, New);
                            }

                        }

						myRTL.Clear();
						myRTL.AppendText(FlattenContainer(target.Lines));



						EmitSignal(SignalName.DialogueButtonPressed, item, CurrentCharacter);

						if (!ResponsesEmpty(target.Responses))
						{
							PopChildren(Buttons);
							AddResponses(target.Responses,quest);
						}

					};
				}

				if (Buttons.Contains(myButton)) continue;

				myHbox.AddChild(myButton);
				Buttons.Add(myButton);

			}
		}catch(Exception ex)
		{
			GD.PrintErr("Something went wrong while adding responses: ",ex);
		}
    }

	private void PopChildren(List<Button> buttons)
	{
        foreach (var item in buttons)
        {
			myHbox.RemoveChild(item);
        }
    }

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
	}
}
