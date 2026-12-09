using Godot;
using System;

public partial class GnomeBehavior : CharacterBody2D
{
	[Export]
	public float Speed { get; set; } = 300.0f;

    public override void _Ready()
    {
        
    }

	public override void _PhysicsProcess(double delta)
	{
		Vector2 PlayerPosition = GlobalPosition;

		int offset = 4;

		Vector2 TargetPosition = new(PlayerPosition.X + (offset), PlayerPosition.Y);

		Vector2 Direction = PlayerPosition.DirectionTo(TargetPosition);
		float Distance = PlayerPosition.DistanceTo(TargetPosition);

		if (Distance > 0)
		{
			Velocity = Direction;
		}
		else {
			
			Velocity = Vector2.Zero;
		
		}



		MoveAndSlide();

	}
}
