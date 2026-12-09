using Godot;
using System;

public partial class VictoryScreen : Control
{
	// Called when the node enters the scene tree for the first time.
	[Export]
	public string MainMenuPath { get; set; }
	private Button Finish;
	public override void _Ready()
	{
		Finish = GetNode<Button>("CanvasLayer/FinishButton");
		Finish.Pressed += () =>
		{
			GetTree().ChangeSceneToFile(MainMenuPath);
		};
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{

	}
}
