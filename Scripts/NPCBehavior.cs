using ExportTooltips;
using Godot;
using RandomForestGame.Scripts;
using RandomForestGame.Scripts.DialogueCore;
using RandomForestGame.Scripts.QuestCore;
using System;
using System.Collections.Generic;
using System.Linq;
/*
 
	Npc disposition are driven by:
	- Tasks
	- Dialogue

	thats it, fuck quest driven disposition(probably if i'm making a game that i'm into). 
	this game is simple ffs.
	this game is just a practice game 4 me.

 */

public partial class NPCBehavior : Node2D
{
	// Called when the node enters the scene tree for the first time.

	[Signal]
	public delegate void DialogueStartEventHandler(Dialogue dialogue,string[] Quests);

	[Export]
	[ExportTooltip("Area2D to be used for input events")]
	public Area2D MyArea;

	[Export]
	public string DisplayedName { get; set; }

	//[Export]
	//[ExportTooltip("AnimatedSprite2D to be used for showing animated sprites")]
	//public AnimatedSprite2D Anim;


	[Export(PropertyHint.File, "4/13:*.json")]
	[ExportTooltip("A filepath for a dialogue (.json)")]
	public string[] DialoguePaths { get; set; } = [];

	[Export(PropertyHint.ArrayType, "4/13:*.json")]
	public string[] QuestFiles { get; set; } = [];

	private Dialogue CurrentDialogue = new Dialogue();

	private Quest QuestCollection = new();

	public EntityType EType { get; } = EntityType.NPC;


	private List<Dialogue> Dialogues = new(24);

	[Signal]
	public delegate void DialogueChangedEventHandler(string DialogueTitle);

	/// <summary>
	/// Quest Pointer, because quests are stored inside a list/array or to be clear inside a IEnumerable or Container.
	/// </summary>
	public int QPTR { get; set; } = 0;

	/// <summary>
	/// Over all state of the NPC like: Rel to player + health/well-being
	/// </summary>
	[Export]
	public SByte Disposition
	{
		get;
		set
		{

			if (value <= -90) isAlive = false; //dead if desp is lesser than -90.

			if (value > 100) field = 100;
			else if (value < -100) field = -100; // clamp down to +/- 100 at all times.

			
		}
	} = 0;

	private bool isAlive = true;

	public void UpdateDialogue(string Title)
	{
		// NPC dialogue change
		try
		{
            GD.Print("Changing dialogue to ",Title);
			CurrentDialogue = Dialogues.FirstOrDefault(dialogue => dialogue.Title == Title) ?? throw new Exception("Dialogue name not found!");
		}catch(Exception ex)
		{
			GD.PrintErr("Encountered An Error While updating dialogue",ex);
			
		}
		finally
		{
            EmitSignal(SignalName.DialogueChanged, Title); // future use
        }
	}

    public override void _Ready()
	{
		try
		{
			// Setup dialogue
			foreach(string filex in DialoguePaths)
			{
				GD.Print("Processing Dialogue: ", filex);
                using (FileAccess file = FileAccess.Open(filex, FileAccess.ModeFlags.Read))
                {
                     Dialogues.Add(DialogueMaster.DeserializeDialogue(file.GetAsText()));
                }
            }

			CurrentDialogue = Dialogues[0];

			// ---

			// Player Input Setup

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
						GD.Print("Dialogue name:", CurrentDialogue.Name);

						if(QuestFiles is null)
						{

						}


						EmitSignal(SignalName.DialogueStart, CurrentDialogue,(QuestFiles.Length > 0)? QuestFiles : []); // always send out first quest
						GD.Print(CurrentDialogue.Name, ": Dialogue event triggered, sent: dialogue with ", CurrentDialogue.Dialogues.Length, " nodes and a No. of Files: ", (QuestFiles.Length > 0) ? QuestFiles.Length : 0);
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
