using Godot;
using System;
using static Godot.TextServer;

public partial class Mouse : Path2D
{
    // Called when the node enters the scene tree for the first time.

    PathFollow2D Follower;
    Area2D MyArea;
    Sprite2D MySprite;
    [Export]
    AudioStreamPlayer2D MyAudio;

    private Vector2 GetDirection()
    {
        Vector2 localPosition = ToLocal(Follower.GlobalPosition);

        float currentOffset = Curve.GetClosestOffset(localPosition);

        Vector2 NextPoint = Curve.SampleBaked(currentOffset + 5.0f);
        Vector2 Direction = localPosition.DirectionTo(NextPoint);

        return Direction;
    }

    public override void _Ready()
	{
        Follower = GetNode<PathFollow2D>("PathFollow2D");
        MyArea = GetNode<Area2D>("PathFollow2D/Area2D");
        MySprite = GetNode<Sprite2D>("PathFollow2D/Area2D/Sprite2D");

        MyArea.BodyEntered += (body) =>
        {
            if(body.Name == "Body")
            {
                MyAudio.Play();
            }
        };

        MyArea.BodyExited += (body) => {

            // Possible future code


        };

    }

    [Export]
    public float speed { get; set; } = 0.1f;

    private bool isAlive = true;

    // Called every frame. 'delta' is the elapsed time since the previous frame.
    public override void _Process(double delta)
	{
        Follower.ProgressRatio += (float)delta * speed;

        Vector2 Direction = GetDirection();

        if (isAlive)
        {

            if (Math.Abs(Direction.X) >= Math.Abs(Direction.Y))
            {
                if (Direction.X > 0)
                {
                    MySprite.Texture = GD.Load<Texture2D>("res://Assets/Mouse-Right.png");
                }
                else if (Direction.X < 0)
                {
                    MySprite.Texture = GD.Load<Texture2D>("res://Assets/Mouse-Left.png");
                }
            }
            else
            {
                if (Direction.Y > 0)
                {
                    MySprite.Texture = GD.Load<Texture2D>("res://Assets/Mouse-Forward.png");
                }
                else if (Direction.Y < 0)
                {
                    MySprite.Texture = GD.Load<Texture2D>("res://Assets/Mouse-Backward.png");
                }
            }
        }

    }
}
