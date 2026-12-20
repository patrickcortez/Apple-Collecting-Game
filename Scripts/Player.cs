using ExportTooltips;
using Godot;
using Godot.Collections;
using RandomForestGame.Scripts.QuestCore;
using RandomForestGame.Scripts.Resources;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

public partial class Player : CharacterBody2D
{
	// Called when the node enters the scene tree for the first time.

	[Signal]
	public delegate void PickedUpAppleEventHandler();

	[Export]
	[ExportTooltip("Dialogue Window to be used in dialogues")]
	public DialogueWindow window;

	[Signal]
	public delegate void QuestFinishedEventHandler(string Title);

	private Node[] npcs;

	private bool shouldMove = true;

	[Signal]
	public delegate void DialogueRecievedEventHandler(string QuestPaths);

	[Export]
	public HBoxContainer myHbox;

	[Export]
	public InventorySlot[] Slots;

	[Export]
	public QuestBox QuestMaster { get; set; }

	public List<string> CompletedQuests { get; set; }


	private Quest CurrentQuest = null;

	public void UpdateQuest(Quest New)
	{
		CurrentQuest = New;
	}

	private string CurrentNPC = "";

	private bool DialogueExit = true;

    public List<string> CompletedTasks = new();

    public override void _Ready()
	{
		// get all apples in the scene tree
		Score = 0;
		CompletedQuests = new();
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

					behave.DialogueStart += (dialogue,quest) =>
					{
						CurrentNPC = behave.DisplayedName;
						DialogueExit = false;
						try
						{
							if (dialogue.Dialogues.Length is 0) GD.Print("There are no dialogue nodes");

							GD.Print(DisplayedName,": Dialogue Recieved, with ", dialogue.Dialogues.Length, " nodes, Quest Recieved: ", quest[0]);

							window.Visible = true;
							window.SetDialogue(dialogue);
							window.DialogueExit += () => {

								window.Visible = false;
								shouldMove = true;
								myHbox.Visible = true;
								CurrentNPC = "";
								DialogueExit = true;

								if(CurrentQuest is not null && behave.DisplayedName==dialogue.Name)
								{
									if (dialogue.hasNextNode)
									{
										behave.UpdateDialogue(dialogue.NextNode);
									}
								}
							
							};

							myHbox.Visible = false;

							window.DialogueButtonPressed += (buttonName,characterName) => {

							
							};

							window.QuestRecieved += (New) =>
							{
								CompletedTasks.Clear();
								CurrentQuest = New;
								UpdateQuestBox();
                                CurrentTasksDone = 0;
								
                            };

							shouldMove = false;
							EmitSignal(SignalName.DialogueRecieved, quest[behave.QPTR]);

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

	private void UpdateQuestBox()
	{
		int iter = 0;
		foreach(Task task in CurrentQuest.Tasks)
		{
			if (iter is 0) { 
				QuestMaster.AddTask(task.Title, CurrentQuest.Name,task.HasDependency);
			}
			else
			{
                QuestMaster.AddTask(task.Title, "", task.HasDependency);
            }

			iter++;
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
			if(node is AppleBehavior AppleR)
			{
                AppleR.HoverOnApple += () =>
                {
                    GD.Print("Player Cursor changed to Pointer");
                    Input.SetDefaultCursorShape(Input.CursorShape.PointingHand);
                };

                AppleR.LeftApple += () =>
                {
					GD.Print("Player Cursor changed to Arrow");
                    Input.SetDefaultCursorShape(Input.CursorShape.Arrow);
                };

				AppleR.AppleClicked += () =>
				{
                    EmitSignal(SignalName.PickedUpApple);
                    Score++;

					Input.SetDefaultCursorShape(Input.CursorShape.Arrow);
					ShouldStop = true;

					foreach(var Slot in Slots)
					{
						if(Slot.CurrentItem is null)
						{
							Slot.ChangeCurrentItem(AppleR.InnerItem);
							break;
						}
						else
						{
							if(Slot.CurrentItem.Name == AppleR.InnerItem.Name)
							{
								Slot.UpdateCount(1);
								break;
							}
							else
							{
								continue;
							}
						}
					}

				};
			}
			else
			{
				GD.Print($"Node name: {node.Name}");
			}
		}
	}


	private Task GetDependency(Task[] tasks,string DName)
	{
		foreach(Task task in tasks)
		{
			if (task.Title == DName)
			{
				return task;
			}
		}

		return null;
	}

	private void HandleItemQuest(Task item)
	{
        try
        {
            if (item.HasDependency)
            {
                item.Dependency = GetDependency(CurrentQuest.Tasks, item.DependencyName);

                if (item.Dependency.Finished)
                {
                    QuestMaster.ToggleTaskVisibility(item.Title);
                }
                else
                {
                    return;
                }
            }
        }
        catch (Exception ex)
        {
            GD.PrintErr("Dependency Checking Error: ", ex);
        }

        try
        {
            Item target = Slots.FirstOrDefault(slot => slot.CurrentItem.Name == item.ItemName).CurrentItem;
            //GD.Print(target.Name, " amount:", target.Count);

            if (target.Count == item.Amount)
            {
                CurrentTasksDone++;
                GD.Print("Amount Reached! Checking off task, Current Tasks Done: ",CurrentTasksDone);
				CompletedTasks.Add(item.Title);
                item.Finished = true;
                QuestMaster.CheckOffTask(item.Title);
				//CurrentQuest.Tasks[CurrentQuest.Tasks.ToList().IndexOf(item)] = item;
            }
        }
        catch (Exception)
        {
            GD.Print("Skipping Check: Item not in Inventory");
        }
    }

	private int CurrentTasksDone = 0;

	private void HandleNpcQuest(Task item)
	{
		try
		{

            if (item.HasDependency)
            {
				//GD.Print("Task has Dependency: ", item.Title);
				if (item.Dependency is null)
				{
					item.Dependency = GetDependency(CurrentQuest.Tasks, item.DependencyName);
				}

				//GD.Print("Dependency name: ", item.Dependency.Title," and is ",(item.Dependency.Finished)? "Finished":"Incomplete");

                if (item.Dependency.Finished)
                {
					//GD.Print("Toggling Task Visibility of: ",item.Title);
                    QuestMaster.ToggleTaskVisibility(item.Title);
                }
            }


        }
        catch(Exception ex)
		{
            GD.PrintErr("Dependency Checking Error: ", ex);
        }

		try
		{

			if (CurrentNPC == item.EntityName)
			{
				if (item.HasDependency)
				{
					if (!item.Dependency.Finished) return;
				}

				item.Finished = true ;
				CurrentTasksDone++;
                CompletedTasks.Add(item.Title);
                QuestMaster.CheckOffTask(item.Title);
                //CurrentQuest.Tasks[CurrentQuest.Tasks.ToList().IndexOf(item)] = item;
            }
			else
			{
				return;
			}


		}
		catch(Exception ex)
		{
			GD.PrintErr("Something went wrong while handling: ",ex);
		}
	}

	public void ListenForQuest()
	{
		try
		{
			if (CurrentQuest is not null && !CurrentQuest.Finished)
			{
				Task[] tasks = CurrentQuest.Tasks;

				foreach (Task item in tasks)
				{
					if (item.Finished) continue;

					if (item.Type is TaskType.Item)
					{
						HandleItemQuest(item);
					}
					else if (item.Type is TaskType.NPC)
					{
						HandleNpcQuest(item);
					}
				}

				if (CurrentTasksDone == CurrentQuest.Tasks.Length)
				{
					CurrentQuest.Finished = true;
				}
			}
			else if (CurrentQuest is not null && CurrentQuest.Finished)
			{
				if (CurrentQuest.Finished && DialogueExit)
				{
                    GD.Print("Emitting: ", CurrentQuest.Name);
                    EmitSignal(SignalName.QuestFinished, CurrentQuest.Name);
                    CompletedQuests.Add(CurrentQuest.Name);
                    CurrentQuest = null;
					UpdateQuestPointer(CurrentNPC);
                    QuestMaster.Clear();
				}

			}
		}catch(Exception ex)
		{
			GD.PrintErr("Something went wrong while listening for quest: ",ex);
		}
	}

	private void UpdateQuestPointer(string npcName)
	{
		foreach(var npc in npcs)
		{
			if(npc is Node2D Nodepc)
			{
				if(Nodepc is NPCBehavior behavioral)
				{
					if(behavioral.DisplayedName == npcName)
					{
						behavioral.QPTR++;
					}
				}
			}
		}
	}

	public override void _Process(double delta)
	{

		UpdateScoreLabel();
		ListenForQuest();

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
