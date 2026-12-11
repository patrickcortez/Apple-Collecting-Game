using Godot;
using System;

public partial class GnomeTest : Path2D
{
	// Called when the node enters the scene tree for the first time.
	PathFollow2D Follower;
	Area2D MyArea;
	public override void _Ready()
	{
		Follower = GetNode<PathFollow2D>("PathFollow2D");
		MyArea = GetNode<Area2D>("PathFollow2D/Area2D");

		MyArea.BodyEntered += (body) =>
		{
			if(body.Name == "Body")
			{
				GD.Print("Gnome: I just Collided w/ player, +",0.01f," speed for me");
				speed += 0.01f;
				return;
			};
            GD.Print("Gnome: I Collided w/ ",body.Name);
        };
	}

	[Export]
	float speed = 0.1f;

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
		Follower.ProgressRatio += (float)delta * speed;
	}
}
