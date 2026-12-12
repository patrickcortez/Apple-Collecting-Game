using ExportTooltips;
using Godot;
using RandomForestGame.Scripts.DialogueCore;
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

		player.DialogueRecieved += () => {

			SetupDialogue();
		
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

	private void SetupDialogue(string dialoguename="Start")
	{
		try
		{
			PopChildrenHbox();
			myRTL.Clear();
			DialogueNode starting = dialogue.Dialogues.FirstOrDefault(item => item.Name == dialoguename);
			myName.Text = dialogue.Name;
			CurrentCharacter = dialoguename;

			StringBuilder builder = new();
			Node tmp = new();
			

			foreach (var item in starting.Lines)
			{
				builder.AppendLine(item);
			}

			myRTL.AppendText(builder.ToString());



			if (starting.Responses.Length is 0) GD.PrintErr("There are 0 responses in this dialogue node");

			AddResponses(starting.Responses);


		}catch(Exception ex)
		{
			GD.PrintErr(ex);
		} 
	}

	private void AddResponses(IEnumerable<string> Responses)
	{
        List<Button> Buttons = new();
        foreach (var item in Responses)
        {
            if (item == "")
            {
                continue;
            }

            Button myButton = new()
            {
                Name = item,
                Text = item,
                Theme = myButtonTheme
            };

            if (LeavingWords.Contains(item, StringComparer.OrdinalIgnoreCase))
            {
                myButton.Pressed += () =>
                {
                    EmitSignal(SignalName.DialogueExit);
                };

            }
            else
            {
                myButton.Pressed += () =>
                {
                    DialogueNode target = dialogue.Dialogues.FirstOrDefault(elem => elem.Name == item);
                    myRTL.Clear();
                    myRTL.AppendText(FlattenContainer(target.Lines));

					EmitSignal(SignalName.DialogueButtonPressed, item, CurrentCharacter);

                    if (!ResponsesEmpty(target.Responses))
                    {
                        PopChildren(Buttons);
						AddResponses(target.Responses);
                    }

                };
            }

            myHbox.AddChild(myButton);
            Buttons.Add(myButton);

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
