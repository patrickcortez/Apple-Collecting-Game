using ExportTooltips;
using Godot;
using Godot.Collections;
using System;
using System.Linq;

public partial class Player : CharacterBody2D
{
	// Called when the node enters the scene tree for the first time.

	[Signal]
	public delegate void PickedUpAppleEventHandler();

	[Export]
	[ExportTooltip("Dialogue Window to be used in dialogues")]
	public DialogueWindow window;

	private Node[] npcs;

	private bool shouldMove = true;

	[Signal]
	public delegate void DialogueRecievedEventHandler();

	public override void _Ready()
	{
		// get all apples in the scene tree
		Score = 0;
		Apples = GetTree().GetNodesInGroup("Apples");
		LastKnownMouse = GlobalPosition;
		ThisSprite = GetNode<AnimatedSprite2D>("SpriteAnim");
		ThisLabel = GetNode<Label>("CanvasLayer/Counter");
		ThisLabel.Text = $"Score: {Score}";
		Score = 0;
		ShouldStop = false;
		window.Visible = false;
        ListenToApples();

		npcs = GetTree().GetNodesInGroup("Npcs").ToArray();

		if (npcs.Length is 0) GD.PrintErr("No npcs detected");
		else GD.Print("Npc amount: ", npcs.Length);

		foreach(Node node in npcs)
		{
			GD.Print("Node name: ",node.Name);
			if(node is Node2D n2d)
			{
				GD.Print(n2d.Name, " is Node2d");
				if(n2d is NPCBehavior behave)
				{
					GD.Print(n2d.Name, " is NPCBehavior!");

					behave.DialogueStart += (dialogue) =>
					{
						try
						{
							if (dialogue.Dialogues.Length is 0) GD.Print("There are no dialogue nodes");

							GD.Print("Dialogue Recieved, with ", dialogue.Dialogues.Length, " nodes");

							window.Visible = true;
							window.SetDialogue(dialogue);
							window.DialogueExit += () => {

								window.Visible = false;
								shouldMove = true;
							
							};

							window.DialogueButtonPressed += (buttonName,characterName) => {


								if (characterName.Equals("Gina", StringComparison.OrdinalIgnoreCase))
								{
									if(buttonName is "Help")
									{

									}
								}

							
							};
							shouldMove = false;
							EmitSignal(SignalName.DialogueRecieved);

						}catch(Exception ex)
						{
							GD.PrintErr(ex);
						}
					};
					
				}
				else
				{
					continue;
				}
			}
			else
			{
				GD.PrintErr(node.Name, " is not Node2D");
				continue;
			}
		}




    }

	

	private int Score = 0;
	[Export]
	public float MovementSpeed { get; set; } =100.0f;
	
	// list of apples in the map
	private Array<Node> Apples;

	private Vector2 LastKnownMouse;
	private Vector2 LastKnownDirection;

	// textures
	private Texture2D left { get; } = GD.Load<Texture2D>("res://Assets/Seymor-Left.png");
    private Texture2D right { get; } = GD.Load<Texture2D>("res://Assets/Seymor-Right.png");


	public string DisplayedName { get; set; } = "Seymore";

    
	//components
	private AnimatedSprite2D ThisSprite;
	private Label ThisLabel;
	

	[Export]
	public float ArrivalThreshold { get; set; } = 1f;

	// Called every frame. 'delta' is the elapsed time since the previous frame.

	private void UpdateSprite()
	{
		if(LastKnownDirection == Vector2.Zero)
		{
            ThisSprite.Play("default_idle");
			return;
        }

		if(Math.Abs(LastKnownDirection.X) >= Math.Abs(LastKnownDirection.Y))
		{
			if (LastKnownDirection.X > 0) 
			{ 
				ThisSprite.Play("walking-right"); 
			} 
			else 
			{ 
				ThisSprite.Play("walking-left"); 
			}
		}
		else
		{
            if (LastKnownDirection.Y > 0)
            {
                ThisSprite.Play("walking-up");
            }
            else
            {
                ThisSprite.Play("walking-down");
            }
        }
    }

	private void UpdateScoreLabel()
	{
        ThisLabel.Text = $"Score: {Score}";
    }

	private bool ShouldStop;

	private void ListenToApples()
	{
		foreach(Node node in Apples) // invalid cast exception, ffs
		{
			if(node is AppleBehavior Apple)
			{
                Apple.HoverOnApple += () =>
                {
                    GD.Print("Player Cursor changed to Pointer");
                    Input.SetDefaultCursorShape(Input.CursorShape.PointingHand);
                };

                Apple.LeftApple += () =>
                {
					GD.Print("Player Cursor changed to Arrow");
                    Input.SetDefaultCursorShape(Input.CursorShape.Arrow);
                };

				Apple.AppleClicked += () =>
				{
                    EmitSignal(SignalName.PickedUpApple);
                    Score++;

					Input.SetDefaultCursorShape(Input.CursorShape.Arrow);
					ShouldStop = true;

				};
			}
			else
			{
				GD.Print($"Node name: {node.Name}");
			}
		}
	}

	public override void _Process(double delta)
	{

		UpdateScoreLabel();

        if (ShouldStop)
        {
			Velocity = Vector2.Zero;
            LastKnownMouse = GlobalPosition;

			if (!Input.IsMouseButtonPressed(MouseButton.Left))
			{
				ShouldStop = false;
			}

            return;
        }

        if (Input.IsMouseButtonPressed(MouseButton.Left) && !ShouldStop)
		{



            Vector2 MousePosition = GetGlobalMousePosition();
			LastKnownMouse = MousePosition;
			float distanceToPos = GlobalPosition.DistanceTo(MousePosition);

		//	GD.Print($"Distance of player to target: {distanceToPos}");

			if (distanceToPos > ArrivalThreshold)
			{
				Vector2 Direction = GlobalPosition.DirectionTo(MousePosition);
				LastKnownDirection = Direction;
                UpdateSprite();


                Velocity = Direction * MovementSpeed;

			
			}
			else
			{
				Velocity = Vector2.Zero;
				
			}
			

		}else if(this.GlobalPosition != LastKnownMouse)
		{

			UpdateSprite();

			if(GlobalPosition.DistanceTo(LastKnownMouse) > ArrivalThreshold)
			{
				Velocity = LastKnownDirection * MovementSpeed;
			}
			else
			{
				Velocity = Vector2.Zero;
				LastKnownDirection = Vector2.Zero;

            }

        }
		//else
		//{
		//	Velocity = Vector2.Zero;
		//}

		if (shouldMove)
		{
            MoveAndSlide();
		}
		else
		{
			return;
		}



    }
}
