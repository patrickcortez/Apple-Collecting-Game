using Godot;
using RandomForestGame.Scripts;
using RandomForestGame.Scripts.Resources;
using System;

public partial class ItemBehavior : Node2D
{
	// Called when the node enters the scene tree for the first time.

	public EntityType EType { get; } = EntityType.Item;

	[Export]
	private Item InnerItem { get; set; }

	private Area2D myArea2D;

	[Signal]
	public delegate void PlayerClickedEventHandler(Item SentItem);


	private Sprite2D mySprite;

	public override void _Ready()
	{
		try
		{
			myArea2D = GetNode<Area2D>("Area2D");
			mySprite = GetNode<Sprite2D>("Sprite2D");

			if (myArea2D is null) GD.PrintErr("Area2D wasn't found");

			mySprite.Texture = InnerItem.Icon;

			myArea2D.MouseEntered += () =>
			{

				Input.SetDefaultCursorShape(Input.CursorShape.PointingHand);

			};

			myArea2D.InputEvent += (viewport, input, _) =>
			{
				if (input.IsActionPressed("MouseClick"))
				{
					GD.Print("Player Clicked! Emtting Signal!");
					EmitSignal(SignalName.PlayerClicked, InnerItem);
                    Visible = false;
                }

			};

			myArea2D.MouseExited += () =>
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
