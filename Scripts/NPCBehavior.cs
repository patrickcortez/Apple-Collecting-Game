using ExportTooltips;
using Godot;
using RandomForestGame.Scripts.DialogueCore;
using System;
using System.Collections.Generic;

public partial class NPCBehavior : Node2D
{
	// Called when the node enters the scene tree for the first time.

	[Signal]
	public delegate void DialogueStartEventHandler(Dialogue dialogue);

	[Export]
	[ExportTooltip("Area2D to be used for input events")]
	public Area2D MyArea;

	[Export]
	[ExportTooltip("AnimatedSprite2D to be used for showing animated sprites")]
	public AnimatedSprite2D Anim;


	[Export]
    [ExportTooltip("A filepath for a dialogue (.json)")]
    public string Filepath { get; set; }

	public override void _Ready()
	{
		MyArea.MouseEntered += () =>
		{
			Input.SetDefaultCursorShape(Input.CursorShape.PointingHand);
		};


		

		

		MyArea.InputEvent += (node, inputEvent, _) => {

			if (inputEvent.IsActionPressed("MouseClick")){
				try
				{
					FileAccess file = FileAccess.Open(Filepath, FileAccess.ModeFlags.Read);
					Dialogue ginaDialogue = DialogueMaster.DeserializeDialogue(file.GetAsText());

					EmitSignal(SignalName.DialogueStart, ginaDialogue);
					GD.Print("Gina: Dialogue event triggered, sent: dialogue with ",ginaDialogue.Dialogues.Length," nodes");
				}catch(Exception ex)
				{
					GD.PrintErr(ex);
				}
            }
		
		};

		MyArea.MouseExited += () => {

			Input.SetDefaultCursorShape(Input.CursorShape.Arrow);
		
		};
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
	}
}
