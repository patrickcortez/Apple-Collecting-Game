using Godot;
using System;

public partial class PlacementBehavior : Node2D
{
	// Called when the node enters the scene tree for the first time.

	private Area2D myArea2D;
	[Signal]
	public delegate void ItemPlacedEventHandler();

	public override void _Ready()
	{
		myArea2D = GetNode<Area2D>("Area2D");


		myArea2D.MouseEntered += () =>
		{

			Input.SetDefaultCursorShape(Input.CursorShape.PointingHand);

		};

		myArea2D.InputEvent += (viewport, input, _) =>
		{

			if (input.IsActionPressed("MouseClick"))
			{
				Visible = false;
				EmitSignal(SignalName.ItemPlaced);
			}

		};

		myArea2D.MouseExited += () =>
		{
			Input.SetDefaultCursorShape(Input.CursorShape.Arrow);
		};
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
	}
}
