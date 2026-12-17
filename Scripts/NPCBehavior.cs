using ExportTooltips;
using Godot;
using RandomForestGame.Scripts.DialogueCore;
using System;
using System.Collections.Generic;

public partial class NPCBehavior : Node2D
{
	// Called when the node enters the scene tree for the first time.

	[Signal]
	public delegate void DialogueStartEventHandler(Dialogue dialogue,string QuestPath);

	[Export]
	[ExportTooltip("Area2D to be used for input events")]
	public Area2D MyArea;

	[Export]
	public string DisplayedName { get; set; }

	//[Export]
	//[ExportTooltip("AnimatedSprite2D to be used for showing animated sprites")]
	//public AnimatedSprite2D Anim;


	[Export(PropertyHint.File, "*.json")]
    [ExportTooltip("A filepath for a dialogue (.json)")]
    public string Filepath { get; set; }

    [Export(PropertyHint.File,"*.json")]
    public string QuestFile { get; set; }

	private Dialogue NPCDialogue = new();

	[Signal]
	public delegate void DialogueChangedEventHandler(string DialogueTitle);

	public void UpdateDialogue(Dialogue New)
	{
		// NPC dialogue change
		NPCDialogue = New;
		EmitSignal(SignalName.DialogueChanged, New.Name); // future use
	}

    public override void _Ready()
	{
		try
		{
			// Setup dialogue
			using (FileAccess file = FileAccess.Open(Filepath, FileAccess.ModeFlags.Read))
			{
				NPCDialogue = DialogueMaster.DeserializeDialogue(file.GetAsText());
			}


			MyArea.MouseEntered += () =>
			{
				Input.SetDefaultCursorShape(Input.CursorShape.PointingHand);
			};

			MyArea.InputEvent += (node, inputEvent, _) =>
			{

				if (inputEvent.IsActionPressed("MouseClick"))
				{
					try
					{
						EmitSignal(SignalName.DialogueStart, NPCDialogue,QuestFile);
						GD.Print(NPCDialogue.Name, ": Dialogue event triggered, sent: dialogue with ", NPCDialogue.Dialogues.Length, " nodes and a QuestFile: ", QuestFile);
					}
					catch (Exception ex)
					{
						GD.PrintErr(ex);
					}
				}

			};

			MyArea.MouseExited += () =>
			{

				Input.SetDefaultCursorShape(Input.CursorShape.Arrow);

			};
		}catch(Exception ex)
		{
			GD.PrintErr(ex);
		}
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
	}
}
