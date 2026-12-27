using Godot;
using RandomForestGame.Scripts;
using System;

public partial class RatTrapBehavior : Node2D
{
	// Called when the node enters the scene tree for the first time.

	public EntityType EType { get; } = EntityType.Item;

	

	public override void _Ready()
	{
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
	}
}
